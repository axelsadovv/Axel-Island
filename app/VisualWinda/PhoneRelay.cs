using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace VisualWinda;

public sealed class PhoneRelay
{
	public const long MaxBytes = 104857600L;

	private const int Chunk = 1048576;

	private static readonly HttpClient Http = UsageStats.Client(TimeSpan.FromSeconds(60L));

	private CancellationTokenSource _cts;

	private string _id;

	private string _secret;

	private string _base;

	private byte[] _key;

	public event Action<string> Status;

	private void Report(string s)
	{
		Application.Current?.Dispatcher.InvokeAsync(delegate
		{
			this.Status?.Invoke(s);
		});
	}

	public async Task<string> Start(string[] files, string localUrl)
	{
		Stop();
		files = (files ?? Array.Empty<string>()).Where(File.Exists).ToArray();
		long total = files.Sum((string f) => new FileInfo(f).Length);
		if (total > 104857600)
		{
			return null;
		}
		CancellationToken ct = (_cts = new CancellationTokenSource()).Token;
		try
		{
			using CancellationTokenSource c = CancellationTokenSource.CreateLinkedTokenSource(ct);
			c.CancelAfter(15000);
			HttpResponseMessage httpResponseMessage = await Http.PostAsync("https://visual-winda-bot.visualwinda.workers.dev/d/new", new StringContent(""), c.Token);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				return null;
			}
			JsonNode o = JsonNode.Parse(await httpResponseMessage.Content.ReadAsStringAsync(ct));
			_id = (string?)o["id"];
			_secret = (string?)o["secret"];
			_base = "https://visual-winda-bot.visualwinda.workers.dev/d/" + _id;
			_key = RandomNumberGenerator.GetBytes(32);
			JsonObject jsonObject = new JsonObject
			{
				["files"] = new JsonArray(((IEnumerable<string>)files).Select((Func<string, JsonNode>)delegate(string f)
				{
					FileInfo fileInfo = new FileInfo(f);
					return new JsonObject
					{
						["name"] = fileInfo.Name,
						["size"] = fileInfo.Length,
						["n"] = Math.Max(1, (int)((fileInfo.Length + 1048576 - 1) / 1048576)),
						["type"] = Mime(fileInfo.Extension)
					};
				}).ToArray()),
				["local"] = localUrl,
				["big"] = total > 20971520,
				["recv"] = true
			};
			await Put("m", Encrypt(Encoding.UTF8.GetBytes(jsonObject.ToJsonString())), c.Token);
			string result = (string?)o["page"] + "#" + Convert.ToBase64String(_key).TrimEnd('=').Replace('+', '-')
				.Replace('/', '_');
			Task.Run(() => Upload(files, total, ct));
			Task.Run(() => Watch(ct));
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("relay: " + ex.Message);
			return null;
		}
	}

	public void Stop()
	{
		CancellationTokenSource cts = _cts;
		_cts = null;
		if (cts == null)
		{
			return;
		}
		try
		{
			cts.Cancel();
		}
		catch
		{
		}
		if (_id != null)
		{
			string @base = _base;
			string secret = _secret;
			string s = secret;
			string b = @base;
			Task.Run(async delegate
			{
				try
				{
					HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Delete, b)
					{
						Headers = { { "X-Secret", s } }
					};
					await Http.SendAsync(request);
				}
				catch
				{
				}
			});
		}
		_id = null;
	}

	private async Task Upload(string[] files, long total, CancellationToken ct)
	{
		long sent = 0L;
		int last = -1;
		try
		{
			for (int i = 0; i < files.Length; i++)
			{
				using FileStream f = new FileStream(files[i], FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
				byte[] buf = new byte[1048576];
				int j = 0;
				int k;
				int num = 0;
				do
				{
					k = 0;
					while (true)
					{
						bool flag = k < 1048576;
						if (flag)
						{
							flag = (num = await f.ReadAsync(buf.AsMemory(k, 1048576 - k), ct)) > 0;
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
					await Put($"f{i}.{j}", Encrypt(buf.AsSpan(0, k).ToArray()), ct);
					sent += k;
					j++;
					int num2 = (int)((total == 0L) ? 100 : (sent * 100 / total));
					if (num2 / 10 != last / 10)
					{
						last = num2;
						Report("webup:" + num2);
					}
				}
				while (k >= 1048576);
			}
			Report("webup:100");
		}
		catch (OperationCanceledException) when (ct.IsCancellationRequested)
		{
		}
		catch (Exception ex2)
		{
			Log.Write("relay up: " + ex2.Message);
			Report("weberr");
		}
	}

	private async Task Watch(CancellationToken ct)
	{
		bool opened = false;
		long gotAt = 0L;
		int lastDl = -1;
		int items = 0;
		DateTime from = DateTime.Now;
		DateTime until = from.AddMinutes(16.0);
		int fails = 0;
		while (!ct.IsCancellationRequested && DateTime.Now < until)
		{
			try
			{
				await Task.Delay(((DateTime.Now - from).TotalMinutes < 2.0) ? 1500 : 5000, ct);
				using CancellationTokenSource pc = CancellationTokenSource.CreateLinkedTokenSource(ct);
				pc.CancelAfter(8000);
				if (!(JsonNode.Parse(await Http.GetStringAsync(_base + "/s", pc.Token))["ph"] is JsonObject jsonObject))
				{
					continue;
				}
				if (!opened && jsonObject["opened"] != null)
				{
					opened = true;
					Report("opened");
				}
				int valueOrDefault = ((int?)jsonObject["dl"]).GetValueOrDefault(-1);
				if (valueOrDefault != lastDl && valueOrDefault >= 0 && valueOrDefault < 100)
				{
					lastDl = valueOrDefault;
					Report("progress:" + valueOrDefault + ":" + (string?)jsonObject["name"]);
				}
				long valueOrDefault2 = ((long?)jsonObject["at"]).GetValueOrDefault();
				if (valueOrDefault2 != 0L && valueOrDefault2 != gotAt)
				{
					gotAt = valueOrDefault2;
					lastDl = -1;
					Report("done:" + (string?)jsonObject["got"]);
				}
				int have = ((int?)jsonObject["items"]).GetValueOrDefault();
				while (true)
				{
					if (items < have)
					{
						try
						{
							await Receive(items, ct);
							items++;
							fails = 0;
						}
						catch (Exception) when (!ct.IsCancellationRequested && ++fails >= 5)
						{
							items++;
							fails = 0;
							Report("recvfail:");
						}
						continue;
					}
					goto end_IL_011d;
				}
				end_IL_011d:;
			}
			catch (OperationCanceledException) when (ct.IsCancellationRequested)
			{
				break;
			}
			catch (HttpRequestException ex3) when (ex3.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
			{
				break;
			}
			catch (Exception ex4)
			{
				Log.Write("relay watch: " + ex4.Message);
			}
		}
		if (!ct.IsCancellationRequested)
		{
			Report("expired");
		}
	}

	private async Task Receive(int n, CancellationToken ct)
	{
		Encoding uTF = Encoding.UTF8;
		JsonNode jsonNode = JsonNode.Parse(uTF.GetString(Decrypt(await Get("i" + n, ct))));
		int parts = ((int?)jsonNode["n"]).GetValueOrDefault(1);
		if ((string?)jsonNode["type"] == "text")
		{
			uTF = Encoding.UTF8;
			string @string = uTF.GetString(Decrypt(await Get($"i{n}.0", ct)));
			if (!string.IsNullOrWhiteSpace(@string))
			{
				Report("text:" + @string);
			}
			return;
		}
		string name = string.Concat(from ch in Path.GetFileName(((string?)jsonNode["name"]) ?? "файл")
			select (!((ReadOnlySpan<char>)Path.GetInvalidFileNameChars()).Contains(ch)) ? ch : '_');
		if (string.IsNullOrWhiteSpace(name))
		{
			name = "файл";
		}
		string part = Path.Combine(PhoneShare.InboxDir, name + "." + Guid.NewGuid().ToString("N").Substring(0, 6) + ".part");
		try
		{
			using (FileStream fs = new FileStream(part, FileMode.CreateNew, FileAccess.Write))
			{
				for (int i = 0; i < parts; i++)
				{
					byte[] array = Decrypt(await Get($"i{n}.{i}", ct));
					await fs.WriteAsync(array, ct);
					Report("uploading:" + (i + 1) * 100 / parts + ":" + name);
				}
			}
			string text = PhoneShare.Unique(Path.Combine(PhoneShare.InboxDir, name));
			File.Move(part, text);
			Report("recv:" + text);
		}
		catch
		{
			try
			{
				File.Delete(part);
			}
			catch
			{
			}
			throw;
		}
	}

	private async Task Put(string k, byte[] data, CancellationToken ct)
	{
		int a = 0;
		while (true)
		{
			try
			{
				HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Put, _base + "/c/" + k)
				{
					Content = new ByteArrayContent(data)
				};
				httpRequestMessage.Headers.Add("X-Secret", _secret);
				HttpResponseMessage httpResponseMessage = await Http.SendAsync(httpRequestMessage, ct);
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
			await Task.Delay(800 * (a + 1), ct);
			a++;
		}
	}

	private async Task<byte[]> Get(string k, CancellationToken ct)
	{
		int a = 0;
		HttpResponseMessage httpResponseMessage;
		while (true)
		{
			httpResponseMessage = await Http.GetAsync(_base + "/c/" + k, ct);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return await httpResponseMessage.Content.ReadAsByteArrayAsync(ct);
			}
			if (a >= 20)
			{
				break;
			}
			await Task.Delay(700, ct);
			a++;
		}
		throw new Exception("get " + (int)httpResponseMessage.StatusCode);
	}

	private byte[] Encrypt(byte[] plain)
	{
		byte[] bytes = RandomNumberGenerator.GetBytes(12);
		byte[] array = new byte[12 + plain.Length + 16];
		Buffer.BlockCopy(bytes, 0, array, 0, 12);
		using AesGcm aesGcm = new AesGcm(_key, 16);
		aesGcm.Encrypt(bytes, plain, array.AsSpan(12, plain.Length), array.AsSpan(12 + plain.Length, 16));
		return array;
	}

	private byte[] Decrypt(byte[] data)
	{
		byte[] array = new byte[data.Length - 28];
		using AesGcm aesGcm = new AesGcm(_key, 16);
		aesGcm.Decrypt(data.AsSpan(0, 12), data.AsSpan(12, array.Length), data.AsSpan(data.Length - 16, 16), array);
		return array;
	}

	private static string Mime(string ext)
	{
		string text = ext.ToLowerInvariant();
		if (text != null)
		{
			int length = text.Length;
			if (length != 4)
			{
				if (length == 5)
				{
					char c = text[1];
					if (c != 'j')
					{
						if (c == 'w' && text == ".webp")
						{
							return "image/webp";
						}
					}
					else if (text == ".jpeg")
					{
						goto IL_0150;
					}
				}
			}
			else
			{
				char c = text[3];
				if ((uint)c <= 102u)
				{
					switch (c)
					{
					case 'f':
						if (!(text == ".gif"))
						{
							if (!(text == ".pdf"))
							{
								break;
							}
							return "application/pdf";
						}
						return "image/gif";
					case '4':
						if (!(text == ".mp4"))
						{
							break;
						}
						return "video/mp4";
					case '3':
						if (!(text == ".mp3"))
						{
							break;
						}
						return "audio/mpeg";
					}
				}
				else if ((uint)c <= 112u)
				{
					if (c != 'g')
					{
						if (c == 'p' && text == ".zip")
						{
							return "application/zip";
						}
					}
					else
					{
						if (text == ".jpg")
						{
							goto IL_0150;
						}
						if (text == ".png")
						{
							return "image/png";
						}
					}
				}
				else
				{
					switch (c)
					{
					case 'v':
						if (!(text == ".mov"))
						{
							break;
						}
						return "video/quicktime";
					case 't':
						if (!(text == ".txt"))
						{
							break;
						}
						return "text/plain";
					}
				}
			}
		}
		return "application/octet-stream";
		IL_0150:
		return "image/jpeg";
	}
}
