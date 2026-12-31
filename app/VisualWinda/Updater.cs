using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Win32;

namespace VisualWinda;

public static class Updater
{
	public sealed class Manifest
	{
		public string version { get; set; }

		public string url { get; set; }

		public string sha256 { get; set; }

		public long size { get; set; }

		public string[] notes { get; set; }
	}

	private const string UninstallKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\VisualWinda";

	public static string ManifestUrl = "https://visual-winda-bot.visualwinda.workers.dev/latest";

	private static HttpClient _http;

	private static bool _busy;

	public const string ReleasesUrl = "https://github.com/ankrivtpleytop/visual-winda/releases/latest";

	private static string _found;

	private static DateTime _readySince = DateTime.MaxValue;

	private const long Useful = 524288L;

	private static string Folder
	{
		get
		{
			if (!App.TestMode)
			{
				return Path.Combine(Settings.Dir, "update");
			}
			return Path.Combine(Path.GetTempPath(), "vw_update_test");
		}
	}

	public static string Full => (Attribute.GetCustomAttribute(typeof(App).Assembly, typeof(AssemblyInformationalVersionAttribute)) as AssemblyInformationalVersionAttribute)?.InformationalVersion ?? Current;

	public static string Current => typeof(App).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

	public static string Status { get; private set; } = "";


	public static bool Failed { get; private set; }

	public static string Ready
	{
		get
		{
			string updateVersion = Settings.Current.UpdateVersion;
			if (string.IsNullOrEmpty(updateVersion) || !(updateVersion != Settings.Current.UpdateTried) || !Newer(updateVersion, Current) || !File.Exists(FileFor(updateVersion)))
			{
				return null;
			}
			return updateVersion;
		}
	}

	public static string Found
	{
		get
		{
			if (_found == null || !(_found != Settings.Current.UpdateTried) || !Newer(_found, Current))
			{
				return null;
			}
			return _found;
		}
	}

	private static bool CanReplace
	{
		get
		{
			string text = Environment.ProcessPath ?? "";
			if (text.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
			{
				return !File.Exists(Path.Combine(Path.GetDirectoryName(text) ?? "", "VisualWinda.dll"));
			}
			return false;
		}
	}

	public static string FirstNote => (Settings.Current.UpdateNotes ?? "").Split('\n').FirstOrDefault((string x) => x.Trim().Length > 0) ?? Loc.T("Исправления и улучшения");

	public static event Action Changed;

	private static string FileFor(string v)
	{
		return Path.Combine(Folder, "VisualWinda-" + v + ".exe");
	}

	private static bool Newer(string a, string b)
	{
		if (Version.TryParse(a, out Version result) && Version.TryParse(b, out Version result2))
		{
			return result > result2;
		}
		return false;
	}

	public static void Start()
	{
		if (!App.TestMode)
		{
			Cleanup();
			ShowWhatsNew();
			DispatcherTimer first = new DispatcherTimer
			{
				Interval = TimeSpan.FromMinutes(1.5)
			};
			first.Tick += delegate
			{
				first.Stop();
				CheckAsync(manual: false);
			};
			first.Start();
			DispatcherTimer dispatcherTimer = new DispatcherTimer();
			dispatcherTimer.Interval = TimeSpan.FromHours(1);
			dispatcherTimer.Tick += delegate
			{
				Hourly();
			};
			dispatcherTimer.Start();
			DispatcherTimer dispatcherTimer2 = new DispatcherTimer();
			dispatcherTimer2.Interval = TimeSpan.FromMinutes(1L);
			dispatcherTimer2.Tick += delegate
			{
				TryQuietApply();
			};
			dispatcherTimer2.Start();
		}
	}

	private static async Task Hourly()
	{
		string was = Ready;
		await CheckAsync(manual: false);
		if (was != null && Ready == was)
		{
			Offer();
		}
	}

	private static void TryQuietApply()
	{
		try
		{
			if (Ready == null || !CanReplace)
			{
				_readySince = DateTime.MaxValue;
				return;
			}
			if (_readySince == DateTime.MaxValue)
			{
				_readySince = DateTime.Now;
				return;
			}
			TimeSpan timeSpan = DateTime.Now - _readySince;
			if (!(timeSpan.TotalMinutes < 15.0) && Hub.Island != null && Hub.Island.QuietForUpdate && !IslandRadio.Playing && (!(IdleWatcher.IdleSeconds() < 120.0) || !(timeSpan.TotalHours < 6.0)))
			{
				Log.Write("update: ставлю сам, пока компьютер не занят");
				Apply();
			}
		}
		catch (Exception ex)
		{
			Log.Write("update quiet: " + ex.Message);
		}
	}

	public static bool ApplyAtStartup()
	{
		try
		{
			return Ready != null && CanReplace && Apply();
		}
		catch (Exception ex)
		{
			Log.Write("update at start: " + ex.Message);
			return false;
		}
	}

	public static async Task<string> CheckAsync(bool manual)
	{
		string ready = Ready;
		if (_busy)
		{
			return Status;
		}
		_busy = true;
		bool found = false;
		try
		{
			Failed = false;
			Set(Loc.T("Проверяю…"));
			if (_http == null)
			{
				_http = UsageStats.Client(TimeSpan.FromMinutes(30L));
			}
			Manifest i = await LoadManifestAsync();
			_found = i?.version;
			if (ready != null && (string.IsNullOrEmpty(i?.version) || !Newer(i.version, ready) || i.version == Settings.Current.UpdateTried))
			{
				return Old();
			}
			if (i == null || string.IsNullOrEmpty(i.version) || !Newer(i.version, Current) || i.version == Settings.Current.UpdateTried)
			{
				return Set(Loc.T("У вас последняя версия"));
			}
			if (!CanReplace)
			{
				return Set(Loc.T("Вышла версия") + " " + i.version);
			}
			found = true;
			Set(Loc.T("Скачиваю версию") + " " + i.version + "…");
			Directory.CreateDirectory(Folder);
			string part = FileFor(i.version) + ".part";
			await DownloadAsync(i, part);
			long len = new FileInfo(part).Length;
			FileStream f = File.OpenRead(part);
			string hash;
			try
			{
				hash = Convert.ToHexString(await SHA256.HashDataAsync(f));
			}
			finally
			{
				if (f != null)
				{
					await f.DisposeAsync();
				}
			}
			if ((i.size > 0 && len != i.size) || !string.Equals(hash, i.sha256, StringComparison.OrdinalIgnoreCase))
			{
				try
				{
					File.Delete(part);
				}
				catch
				{
				}
				Log.Write($"update: файл не прошёл проверку ({len} байт)");
				return (ready != null) ? Old() : Set(Loc.T("Не получилось скачать, попробую позже"));
			}
			File.Move(part, FileFor(i.version), overwrite: true);
			Settings.Current.UpdateVersion = i.version;
			Settings.Current.UpdateNotes = string.Join("\n", i.notes ?? Array.Empty<string>());
			Settings.SaveQuiet();
			Offer();
			return Set(Loc.T("Готова версия") + " " + i.version);
		}
		catch (Exception ex)
		{
			Log.Write("update: " + ex.Message);
			if (ready != null)
			{
				return Old();
			}
			Failed = manual;
			return Set((!manual) ? "" : (found ? Loc.T("Новая версия есть, но файл не скачался. Можно скачать вручную") : Loc.T("Не удалось проверить, нет связи с сервером")));
		}
		finally
		{
			_busy = false;
		}
		string Old()
		{
			Failed = false;
			if (manual)
			{
				Offer();
			}
			return Set(Loc.T("Готова версия") + " " + ready);
		}
	}

	private static async Task DownloadAsync(Manifest m, string part)
	{
		string[] links = new string[2] { m.url, "https://visual-winda-bot.visualwinda.workers.dev/dl" };
		DateTime deadline = DateTime.Now.AddMinutes(40.0);
		long have = (File.Exists(part) ? new FileInfo(part).Length : 0);
		if (m.size > 0 && have > m.size)
		{
			File.Delete(part);
			have = 0L;
		}
		Exception last = null;
		int fails = 0;
		int shown = -1;
		while (DateTime.Now < deadline && fails < 6)
		{
			if (m.size > 0 && have >= m.size)
			{
				return;
			}
			string link = links[fails % links.Length];
			long before = have;
			try
			{
				using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(15L));
				using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, link);
				if (have > 0)
				{
					req.Headers.Range = new RangeHeaderValue(have, null);
				}
				using HttpResponseMessage r = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token);
				r.EnsureSuccessStatusCode();
				if (have > 0 && r.StatusCode != HttpStatusCode.PartialContent)
				{
					have = 0L;
				}
				Stream src = await r.Content.ReadAsStreamAsync(cts.Token);
				try
				{
					FileStream dst = new FileStream(part, (have > 0) ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read);
					try
					{
						byte[] buf = new byte[81920];
						while (true)
						{
							cts.CancelAfter(TimeSpan.FromSeconds(15L));
							int i = await src.ReadAsync(buf, cts.Token);
							if (i == 0)
							{
								break;
							}
							await dst.WriteAsync(buf.AsMemory(0, i));
							have += i;
							int num = (int)((m.size > 0) ? (have * 100 / m.size) : (-1));
							if (num >= 0 && num / 5 != shown)
							{
								shown = num / 5;
								Set($"{Loc.T("Скачиваю версию")} {m.version}: {num}%…");
							}
						}
						if (m.size > 0 && have < m.size)
						{
							fails = ((have - before < 524288) ? (fails + 1) : 0);
							Log.Write($"update: {link} оборвалось на {have} из {m.size} байт, докачиваю");
							continue;
						}
					}
					finally
					{
						if (dst != null)
						{
							await dst.DisposeAsync();
						}
					}
					return;
				}
				finally
				{
					if (src != null)
					{
						await src.DisposeAsync();
					}
				}
			}
			catch (Exception ex)
			{
				last = ex;
				fails = ((have - before < 524288) ? (fails + 1) : 0);
				Log.Write($"update: {link} на {have} из {m.size} байт: {ex.GetType().Name}: {ex.Message}");
				try
				{
					have = (File.Exists(part) ? new FileInfo(part).Length : 0);
				}
				catch
				{
				}
				await Task.Delay(1500);
			}
		}
		throw last ?? new IOException("файл не докачался");
	}

	private static async Task<Manifest> LoadManifestAsync()
	{
		CancellationToken ct;
		using (CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(15L)))
		{
			ct = cts.Token;
			List<(string name, Task<Manifest> task)> run = new List<(string, Task<Manifest>)> { ("наш сервер", Read(ManifestUrl + "?v=" + Current, 0)) };
			if (ManifestUrl.Contains("visual-winda-bot.visualwinda.workers.dev"))
			{
				run.Add(("latest.json с GitHub", Read("https://github.com/ankrivtpleytop/visual-winda/releases/latest/download/latest.json", 2000)));
				run.Add(("GitHub API", FromGitHubAsync(4000, ct)));
			}
			bool answered = false;
			Exception last = null;
			while (run.Count > 0)
			{
				Task<Manifest> done = await Task.WhenAny(run.Select(((string name, Task<Manifest> task) x) => x.task));
				(string name, Task<Manifest> task) one = run.First(((string name, Task<Manifest> task) x) => x.task == done);
				run.Remove(one);
				try
				{
					Manifest manifest = await done;
					if (!string.IsNullOrEmpty(manifest?.version) && !string.IsNullOrEmpty(manifest.url) && !string.IsNullOrEmpty(manifest.sha256))
					{
						cts.Cancel();
						foreach (var item in run)
						{
							item.task.ContinueWith((Task<Manifest> x) => x.Exception);
						}
						return manifest;
					}
					answered |= one.name == "наш сервер";
				}
				catch (Exception ex)
				{
					last = ex;
					Log.Write($"update: {one.name}: {ex.GetType().Name} {ex.Message}");
				}
			}
			if (answered)
			{
				return null;
			}
			throw last ?? new IOException("никто не ответил");
		}
		async Task<Manifest> Read(string url, int wait)
		{
			if (wait > 0)
			{
				await Task.Delay(wait, ct);
			}
			return JsonSerializer.Deserialize<Manifest>(await _http.GetStringAsync(url, ct));
		}
	}

	public static async Task<Manifest> FromGitHubAsync(int wait = 0, CancellationToken ct = default(CancellationToken))
	{
		if (wait > 0)
		{
			await Task.Delay(wait, ct);
		}
		using HttpClient gh = new HttpClient
		{
			Timeout = TimeSpan.FromSeconds(30L)
		};
		gh.DefaultRequestHeaders.UserAgent.ParseAdd("VisualWinda/" + Current);
		gh.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
		using JsonDocument jsonDocument = JsonDocument.Parse(await gh.GetStringAsync("https://api.github.com/repos/ankrivtpleytop/visual-winda/releases/latest", ct));
		JsonElement rootElement = jsonDocument.RootElement;
		string version = rootElement.GetProperty("tag_name").GetString()?.TrimStart('v', 'V');
		foreach (JsonElement item in rootElement.GetProperty("assets").EnumerateArray())
		{
			if (!(item.GetProperty("name").GetString() ?? "").EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			JsonElement value;
			string text = (item.TryGetProperty("digest", out value) ? (value.GetString() ?? "") : "");
			if (text.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
			{
				JsonElement value2;
				string text2 = (rootElement.TryGetProperty("body", out value2) ? (value2.GetString() ?? "") : "");
				return new Manifest
				{
					version = version,
					url = item.GetProperty("browser_download_url").GetString(),
					size = item.GetProperty("size").GetInt64(),
					sha256 = text.Substring(7),
					notes = (from x in text2.Split('\n')
						select x.Trim().TrimStart('-', '•', '*').Trim() into x
						where x.Length > 0
						select x).Take(6).ToArray()
				};
			}
		}
		return null;
	}

	public static async Task<string> TestAsync(string manifest)
	{
		ManifestUrl = manifest;
		string text = await CheckAsync(manual: true);
		try
		{
			return text + " | ready=" + Ready + " | applied=" + Apply();
		}
		catch (Exception ex)
		{
			return text + " | apply error: " + ex.Message;
		}
	}

	private static string Set(string s)
	{
		Status = s;
		Updater.Changed?.Invoke();
		return s;
	}

	public static void Offer()
	{
		string ready = Ready;
		if (ready == null)
		{
			return;
		}
		Hub.Island?.ShowActivity("\ue896", "#30D158", Loc.T("Вышла версия") + " " + ready, FirstNote, null, 14.0, force: false, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[1] { (Loc.T("Обновить"), delegate
		{
			try
			{
				Apply();
			}
			catch (Exception ex)
			{
				Log.Write("update: " + ex.Message);
			}
		}, false) });
	}

	public static bool Apply()
	{
		string ready = Ready;
		if (ready == null || !CanReplace)
		{
			return false;
		}
		ScreenRecorder recorder = Hub.Recorder;
		if (recorder != null && (recorder.Recording || recorder.Busy))
		{
			Hub.Island?.ShowActivity("\ue714", "#FF9F0A", "Сначала остановите запись экрана", "Потом нажмите «Обновить» ещё раз", null, 4.0, force: true);
			return false;
		}
		string processPath = Environment.ProcessPath;
		string text = processPath + ".old";
		try
		{
			if (File.Exists(text))
			{
				File.Delete(text);
			}
		}
		catch
		{
		}
		string text2 = processPath + ".new";
		File.Copy(FileFor(ready), text2, overwrite: true);
		using (FileStream fileStream = new FileStream(text2, FileMode.Open, FileAccess.ReadWrite))
		{
			fileStream.Flush(flushToDisk: true);
		}
		if (new FileInfo(text2).Length != new FileInfo(FileFor(ready)).Length)
		{
			throw new IOException("новый файл скопировался не целиком");
		}
		LoadParts();
		string whatsNewFor = Settings.Current.WhatsNewFor;
		string updateTried = Settings.Current.UpdateTried;
		string wasTried = updateTried;
		string wasNew = whatsNewFor;
		Settings.Current.WhatsNewFor = ready;
		Settings.Current.UpdateTried = ready;
		Settings.SaveQuiet();
		try
		{
			File.Move(processPath, text);
		}
		catch
		{
			Undo();
			throw;
		}
		try
		{
			File.Move(text2, processPath);
		}
		catch
		{
			File.Move(text, processPath);
			Undo();
			throw;
		}
		try
		{
			File.Delete(processPath + ":Zone.Identifier");
		}
		catch
		{
		}
		if (!App.TestMode)
		{
			try
			{
				using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\VisualWinda", writable: true);
				registryKey?.SetValue("DisplayVersion", ready);
			}
			catch
			{
			}
		}
		Log.Write("update: " + Current + " → " + ready);
		if (App.TestMode)
		{
			return true;
		}
		App.Restart();
		return true;
		void Undo()
		{
			Settings.Current.WhatsNewFor = wasNew;
			Settings.Current.UpdateTried = wasTried;
			Settings.SaveQuiet();
		}
	}

	private static void LoadParts()
	{
		HashSet<string> hashSet = new HashSet<string>();
		Queue<Assembly> queue = new Queue<Assembly>();
		queue.Enqueue(typeof(App).Assembly);
		while (queue.Count > 0)
		{
			AssemblyName[] referencedAssemblies = queue.Dequeue().GetReferencedAssemblies();
			foreach (AssemblyName assemblyName in referencedAssemblies)
			{
				if (hashSet.Add(assemblyName.Name))
				{
					try
					{
						queue.Enqueue(Assembly.Load(assemblyName));
					}
					catch
					{
					}
				}
			}
		}
	}

	private static void Cleanup()
	{
		try
		{
			string path = Environment.ProcessPath + ".old";
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch
		{
		}
		try
		{
			string path2 = Environment.ProcessPath + ".new";
			if (File.Exists(path2))
			{
				File.Delete(path2);
			}
		}
		catch
		{
		}
		try
		{
			if (!Directory.Exists(Folder))
			{
				return;
			}
			string b = ((Ready != null) ? FileFor(Ready) : null);
			string[] files = Directory.GetFiles(Folder);
			foreach (string text in files)
			{
				if (!string.Equals(text, b, StringComparison.OrdinalIgnoreCase))
				{
					try
					{
						File.Delete(text);
					}
					catch
					{
					}
				}
			}
		}
		catch
		{
		}
	}

	public static void DebugWhatsNew()
	{
		Settings.Current.WhatsNewFor = Current;
		Settings.Current.UpdateNotes = "Автообновление: новые версии ставятся сами\nПитомцы стали живее\nИсправлены вылеты";
		ShowWhatsNew();
	}

	private static void ShowWhatsNew()
	{
		Settings current = Settings.Current;
		if (string.IsNullOrEmpty(current.WhatsNewFor) || current.WhatsNewFor != Current)
		{
			return;
		}
		string[] notes = (from x in (current.UpdateNotes ?? "").Split('\n')
			where x.Trim().Length > 0 && !x.TrimStart().StartsWith("Нажмите «Обновить»")
			select x).ToArray();
		current.LastNotes = string.Join("\n", notes);
		current.WhatsNewFor = "";
		current.UpdateVersion = "";
		current.UpdateNotes = "";
		Settings.SaveQuiet();
		DispatcherTimer t = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(4L)
		};
		t.Tick += delegate
		{
			t.Stop();
			Hub.Island?.ShowActivity("\ue930", "#30D158", Loc.T("Обновлено до") + " " + Current, (notes.Length != 0) ? string.Join(" · ", notes.Take(3)) : Loc.T("Исправления и улучшения"), delegate
			{
				Hub.Island?.OpenSettings("system");
			}, 12.0, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[1] { (Loc.T("Подробнее"), delegate
			{
				Hub.Island?.OpenSettings("system");
			}, false) });
		};
		t.Start();
	}
}
