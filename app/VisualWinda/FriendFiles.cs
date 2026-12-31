using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows;

namespace VisualWinda;

public static class FriendFiles
{
	public const long MaxBytes = 104857600L;

	private const int Chunk = 1048576;

	private static readonly HttpClient Http = UsageStats.Client(TimeSpan.FromSeconds(60L));

	public static readonly Dictionary<string, int> Sending = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	private static readonly HashSet<string> _busy = new HashSet<string>();

	private static readonly HashSet<string> OpenSafe = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp", ".heic", ".mp4", ".mov", ".mkv",
		".avi", ".webm", ".mp3", ".wav", ".ogg", ".m4a", ".flac", ".pdf", ".txt", ".docx",
		".xlsx", ".pptx", ".rtf", ".zip", ".rar", ".7z"
	};

	public static string SaveDir => Path.Combine(Native.DownloadsFolder(), "Visual Winda");

	public static event Action Progress;

	public static async Task<string> Send(string login, string[] paths)
	{
		string[] files = (paths ?? Array.Empty<string>()).Where(File.Exists).Take(20).ToArray();
		if (files.Length == 0)
		{
			return (paths?.Any(Directory.Exists) ?? false) ? "Папки пока нельзя, только файлы" : "Нечего отправлять";
		}
		long total = files.Sum((string f) => new FileInfo(f).Length);
		if (total > 104857600)
		{
			return "Больше 100 МБ за раз нельзя";
		}
		if (Sending.ContainsKey(login))
		{
			return "Подождите, прошлые файлы ещё отправляются";
		}
		Sending[login] = 0;
		Raise();
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsync("https://visual-winda-bot.visualwinda.workers.dev/d/new?day=1", new StringContent(""));
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				return (httpResponseMessage.StatusCode == HttpStatusCode.TooManyRequests) ? "Слишком много отправок, попробуйте через час" : "Нет связи с сервером";
			}
			JsonNode jsonNode = JsonNode.Parse(await httpResponseMessage.Content.ReadAsStringAsync());
			string id = (string?)jsonNode["id"];
			string secret = (string?)jsonNode["secret"];
			byte[] key = RandomNumberGenerator.GetBytes(32);
			string bas = "https://visual-winda-bot.visualwinda.workers.dev/d/" + id;
			Settings current = Settings.Current;
			if (current.FriendFileSecrets == null)
			{
				current.FriendFileSecrets = new Dictionary<string, string>();
			}
			Settings.Current.FriendFileSecrets[id] = secret;
			while (Settings.Current.FriendFileSecrets.Count > 100)
			{
				Settings.Current.FriendFileSecrets.Remove(Settings.Current.FriendFileSecrets.Keys.First());
			}
			Settings.SaveQuiet();
			long sent = 0L;
			int num = default(int);
			for (int i = 0; i < files.Length; i++)
			{
				using FileStream fileStream = new FileStream(files[i], FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
				byte[] buf = new byte[1048576];
				int j = 0;
				while (true)
				{
					int k = 0;
					while (true)
					{
						bool flag = k < 1048576;
						if (flag)
						{
							flag = (num = await fileStream.ReadAsync(buf.AsMemory(k, 1048576 - k))) > 0;
						}
						if (!flag)
						{
							break;
						}
						k += num;
					}
					if (k == 0 && j > 0)
					{
						break;
					}
					await Put(bas + "/c/f" + i + "." + j, secret, Encrypt(key, buf.AsSpan(0, k).ToArray()));
					sent += k;
					Sending[login] = (int)((total == 0L) ? 100 : (sent * 100 / total));
					Raise();
					if (k >= 1048576)
					{
						j++;
						continue;
					}
					break;
				}
			}
			return await Friends.Request(new JsonObject
			{
				["t"] = "send",
				["login"] = login,
				["kind"] = "file",
				["drop"] = id,
				["key"] = B64(key),
				["files"] = new JsonArray(((IEnumerable<string>)files).Select((Func<string, JsonNode>)((string p) => new JsonObject
				{
					["name"] = Path.GetFileName(p),
					["size"] = new FileInfo(p).Length
				})).ToArray())
			});
		}
		catch (Exception ex)
		{
			Log.Write("friend files: " + ex.Message);
			return "Не получилось отправить, проверьте интернет";
		}
		finally
		{
			Sending.Remove(login);
			Raise();
		}
	}

	public static async Task<string> DebugRoundtrip(string path)
	{
		Stopwatch sw = Stopwatch.StartNew();
		JsonNode jsonNode = JsonNode.Parse(await (await Http.PostAsync("https://visual-winda-bot.visualwinda.workers.dev/d/new?day=1", new StringContent(""))).Content.ReadAsStringAsync());
		string id = (string?)jsonNode["id"];
		string secret = (string?)jsonNode["secret"];
		byte[] key = RandomNumberGenerator.GetBytes(32);
		string bas = "https://visual-winda-bot.visualwinda.workers.dev/d/" + id;
		byte[] data = await File.ReadAllBytesAsync(path);
		int parts = Math.Max(1, (data.Length + 1048576 - 1) / 1048576);
		for (int i = 0; i < parts; i++)
		{
			await Put(bas + "/c/f0." + i, secret, Encrypt(key, data.AsSpan(i * 1048576, Math.Min(1048576, data.Length - i * 1048576)).ToArray()));
		}
		long up = sw.ElapsedMilliseconds;
		var (saved, text) = await Save(new FriendMsg
		{
			From = "test",
			Drop = id,
			Key = B64(key),
			Files = new List<(string, long)> { (Path.GetFileName(path), data.Length) }
		});
		if (text != null)
		{
			return "download error: " + text;
		}
		byte[] source = await File.ReadAllBytesAsync(saved);
		bool same = Convert.ToHexString(SHA256.HashData(data)) == Convert.ToHexString(SHA256.HashData(source));
		Settings.Current.FriendFilesSaved.Remove(id);
		try
		{
			File.Delete(saved);
		}
		catch
		{
		}
		HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Delete, bas);
		httpRequestMessage.Headers.Add("X-Secret", secret);
		await Http.SendAsync(httpRequestMessage);
		return $"size {data.Length} parts {parts} upload {up} ms total {sw.ElapsedMilliseconds} ms same={same}";
	}

	public static async Task Wipe(string drop)
	{
		if (string.IsNullOrEmpty(drop) || Settings.Current.FriendFileSecrets == null || !Settings.Current.FriendFileSecrets.TryGetValue(drop, out var value))
		{
			return;
		}
		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Delete, "https://visual-winda-bot.visualwinda.workers.dev/d/" + drop);
			httpRequestMessage.Headers.Add("X-Secret", value);
			await Http.SendAsync(httpRequestMessage);
			Settings.Current.FriendFileSecrets.Remove(drop);
			Settings.SaveQuiet();
		}
		catch (Exception ex)
		{
			Log.Write("friend files wipe: " + ex.Message);
		}
	}

	private static void Raise()
	{
		Application.Current?.Dispatcher.InvokeAsync(delegate
		{
			FriendFiles.Progress?.Invoke();
		});
	}

	public static string Saved(FriendMsg m)
	{
		if (Settings.Current.FriendFilesSaved == null || !Settings.Current.FriendFilesSaved.TryGetValue(m.Drop ?? "", out var value) || (!File.Exists(value) && !Directory.Exists(value)))
		{
			return null;
		}
		return value;
	}

	public static async Task<(string path, string error)> Save(FriendMsg m, IProgress<int> progress = null)
	{
		string text = Saved(m);
		if (text != null)
		{
			return (path: text, error: null);
		}
		if (m.Files.Count == 0 || string.IsNullOrEmpty(m.Drop))
		{
			return (path: null, error: "Файл не найден");
		}
		if (!_busy.Add(m.Drop))
		{
			return (path: null, error: "Уже скачиваю");
		}
		List<string> made = new List<string>();
		try
		{
			byte[] key = FromB64(m.Key);
			string bas = "https://visual-winda-bot.visualwinda.workers.dev/d/" + m.Drop;
			long total = Math.Max(1L, m.Files.Sum(((string name, long size) f) => f.size));
			long got = 0L;
			string dir = SaveDir;
			if (m.Files.Count > 1)
			{
				dir = Path.Combine(dir, Clean(m.From + " " + DateTime.Now.ToString("dd.MM HH-mm")));
			}
			Directory.CreateDirectory(dir);
			for (int i = 0; i < m.Files.Count; i++)
			{
				(string name, long size) tuple = m.Files[i];
				string item = tuple.name;
				long item2 = tuple.size;
				string text2 = Unique(Path.Combine(dir, Clean(item)));
				made.Add(text2);
				using FileStream outf = new FileStream(text2, FileMode.CreateNew, FileAccess.Write);
				int parts = Math.Max(1, (int)((item2 + 1048576 - 1) / 1048576));
				for (int j = 0; j < parts; j++)
				{
					HttpResponseMessage httpResponseMessage = await Http.GetAsync(bas + "/c/f" + i + "." + j);
					if (httpResponseMessage.StatusCode == HttpStatusCode.Gone || httpResponseMessage.StatusCode == HttpStatusCode.NotFound)
					{
						throw new FileNotFoundException();
					}
					httpResponseMessage.EnsureSuccessStatusCode();
					byte[] key2 = key;
					byte[] plain = Decrypt(key2, await httpResponseMessage.Content.ReadAsByteArrayAsync());
					await outf.WriteAsync(plain);
					got += plain.Length;
					progress?.Report((int)Math.Min(100L, got * 100 / total));
				}
			}
			string text3 = ((m.Files.Count == 1) ? made[0] : dir);
			Settings current = Settings.Current;
			if (current.FriendFilesSaved == null)
			{
				current.FriendFilesSaved = new Dictionary<string, string>();
			}
			Settings.Current.FriendFilesSaved[m.Drop] = text3;
			while (Settings.Current.FriendFilesSaved.Count > 200)
			{
				Settings.Current.FriendFilesSaved.Remove(Settings.Current.FriendFilesSaved.Keys.First());
			}
			Settings.SaveQuiet();
			return (path: text3, error: null);
		}
		catch (Exception ex)
		{
			foreach (string item3 in made)
			{
				try
				{
					File.Delete(item3);
				}
				catch
				{
				}
			}
			if (ex is FileNotFoundException)
			{
				return (path: null, error: "Файл уже удалён: он хранится сутки");
			}
			if (ex is CryptographicException)
			{
				return (path: null, error: "Файл повреждён");
			}
			Log.Write("friend files get: " + ex.Message);
			return (path: null, error: "Не получилось скачать, проверьте интернет");
		}
		finally
		{
			_busy.Remove(m.Drop);
		}
	}

	public static async Task SaveAndShow(FriendMsg m)
	{
		IslandWindow isl = Hub.Island;
		var (path, text) = await Save(m);
		if (text != null)
		{
			isl?.ShowActivity("", "#FF453A", "Не скачалось", text, null, 4.0, force: true);
		}
		else
		{
			Reveal(path);
		}
	}

	public static void Reveal(string path)
	{
		if (path != null)
		{
			if (Directory.Exists(path) || OpenSafe.Contains(Path.GetExtension(path)))
			{
				ScreenTools.Open(path);
			}
			else
			{
				ScreenTools.Open("explorer.exe /select,\"" + path + "\"");
			}
		}
	}

	public static string Describe(FriendMsg m)
	{
		if (m.Files.Count == 0)
		{
			return "Файл";
		}
		long bytes = m.Files.Sum(((string name, long size) f) => f.size);
		if (m.Files.Count != 1)
		{
			return Loc.Count(m.Files.Count, "файл", "файла", "файлов", "file") + " · " + Fmt.Size(bytes);
		}
		return m.Files[0].name + " · " + Fmt.Size(bytes);
	}

	private static string Clean(string name)
	{
		char[] invalidFileNameChars = Path.GetInvalidFileNameChars();
		foreach (char oldChar in invalidFileNameChars)
		{
			name = name.Replace(oldChar, '_');
		}
		name = name.Trim().TrimEnd('.');
		if (!string.IsNullOrEmpty(name))
		{
			return name;
		}
		return "файл";
	}

	private static string Unique(string path)
	{
		if (!File.Exists(path) && !Directory.Exists(path))
		{
			return path;
		}
		string directoryName = Path.GetDirectoryName(path);
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
		string extension = Path.GetExtension(path);
		int num = 2;
		string text;
		while (true)
		{
			text = Path.Combine(directoryName, $"{fileNameWithoutExtension} ({num}){extension}");
			if (!File.Exists(text))
			{
				break;
			}
			num++;
		}
		return text;
	}

	private static async Task Put(string url, string secret, byte[] data)
	{
		int a = 0;
		while (true)
		{
			try
			{
				HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Put, url)
				{
					Content = new ByteArrayContent(data)
				};
				httpRequestMessage.Headers.Add("X-Secret", secret);
				HttpResponseMessage httpResponseMessage = await Http.SendAsync(httpRequestMessage);
				if (httpResponseMessage.IsSuccessStatusCode)
				{
					break;
				}
				if (httpResponseMessage.StatusCode < HttpStatusCode.InternalServerError || a >= 3)
				{
					throw new Exception("put " + (int)httpResponseMessage.StatusCode);
				}
			}
			catch (HttpRequestException) when (a < 3)
			{
			}
			await Task.Delay(800 * (a + 1));
			a++;
		}
	}

	private static byte[] Encrypt(byte[] key, byte[] plain)
	{
		byte[] bytes = RandomNumberGenerator.GetBytes(12);
		byte[] array = new byte[12 + plain.Length + 16];
		Buffer.BlockCopy(bytes, 0, array, 0, 12);
		using AesGcm aesGcm = new AesGcm(key, 16);
		aesGcm.Encrypt(bytes, plain, array.AsSpan(12, plain.Length), array.AsSpan(12 + plain.Length, 16));
		return array;
	}

	private static byte[] Decrypt(byte[] key, byte[] data)
	{
		if (data.Length < 28)
		{
			throw new CryptographicException();
		}
		byte[] array = new byte[data.Length - 28];
		using AesGcm aesGcm = new AesGcm(key, 16);
		aesGcm.Decrypt(data.AsSpan(0, 12), data.AsSpan(12, array.Length), data.AsSpan(12 + array.Length, 16), array);
		return array;
	}

	private static string B64(byte[] b)
	{
		return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-')
			.Replace('/', '_');
	}

	private static byte[] FromB64(string s)
	{
		s = (s ?? "").Replace('-', '+').Replace('_', '/');
		return Convert.FromBase64String(s + new string('=', (4 - s.Length % 4) % 4));
	}
}
