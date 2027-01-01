using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace AxelIsland;

public sealed class PhoneShare
{
	private TcpListener _listener;

	private CancellationTokenSource _cts;

	private string _token;

	private string[] _files = Array.Empty<string>();

	private DateTime _expires;

	private static readonly string[] VpnWords = new string[14]
	{
		"tap", "tun", "wintun", "wireguard", "vpn", "amnezia", "happ", "sing", "virtual", "vmware",
		"hyper-v", "vethernet", "loopback", "bluetooth"
	};

	public string Url { get; private set; }

	public static string InboxDir
	{
		get
		{
			string text = Path.Combine(Native.DownloadsFolder(), "С телефона");
			Directory.CreateDirectory(text);
			return text;
		}
	}

	public event Action<string> Status;

	public static IPAddress LocalIp()
	{
		IPAddress iPAddress = null;
		NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
		foreach (NetworkInterface networkInterface in allNetworkInterfaces)
		{
			if (networkInterface.OperationalStatus != OperationalStatus.Up || (networkInterface.NetworkInterfaceType != NetworkInterfaceType.Ethernet && networkInterface.NetworkInterfaceType != NetworkInterfaceType.Wireless80211 && networkInterface.NetworkInterfaceType != NetworkInterfaceType.GigabitEthernet))
			{
				continue;
			}
			string d = (networkInterface.Name + " " + networkInterface.Description).ToLowerInvariant();
			if (VpnWords.Any((string w) => d.Contains(w)))
			{
				continue;
			}
			IPInterfaceProperties iPProperties = networkInterface.GetIPProperties();
			if (!iPProperties.GatewayAddresses.Any((GatewayIPAddressInformation g) => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)))
			{
				continue;
			}
			foreach (UnicastIPAddressInformation unicastAddress in iPProperties.UnicastAddresses)
			{
				if (unicastAddress.Address.AddressFamily != AddressFamily.InterNetwork)
				{
					continue;
				}
				byte[] addressBytes = unicastAddress.Address.GetAddressBytes();
				if (addressBytes[0] == 10 || (addressBytes[0] == 192 && addressBytes[1] == 168) || (addressBytes[0] == 172 && addressBytes[1] >= 16 && addressBytes[1] <= 31))
				{
					if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
					{
						return unicastAddress.Address;
					}
					if (iPAddress == null)
					{
						iPAddress = unicastAddress.Address;
					}
				}
			}
		}
		return iPAddress;
	}

	public string Start(string[] files)
	{
		Stop();
		IPAddress iPAddress = LocalIp();
		if (iPAddress == null)
		{
			return null;
		}
		_files = (files ?? Array.Empty<string>()).Where(File.Exists).ToArray();
		_token = Guid.NewGuid().ToString("N").Substring(0, 10);
		_expires = DateTime.Now.AddMinutes(15.0);
		int value = 0;
		int[] array = new int[4] { 48123, 48124, 48125, 0 };
		foreach (int port in array)
		{
			try
			{
				_listener = new TcpListener(iPAddress, port);
				_listener.Start();
				value = ((IPEndPoint)_listener.LocalEndpoint).Port;
			}
			catch
			{
				_listener = null;
				continue;
			}
			break;
		}
		if (_listener == null)
		{
			return null;
		}
		_cts = new CancellationTokenSource(TimeSpan.FromMinutes(15));
		CancellationToken ct = _cts.Token;
		TcpListener listener = _listener;
		Task.Run(() => AcceptLoop(listener, ct));
		Url = $"http://{iPAddress}:{value}/{_token}/";
		Report("waiting");
		return Url;
	}

	public void Stop()
	{
		CancellationTokenSource cancellation = _cts;
		_cts = null;
		TcpListener listener = _listener;
		_listener = null;
		cancellation?.Cancel();
		cancellation?.Dispose();
		listener?.Stop();
		Url = null;
	}

	private void Report(string s)
	{
		Application.Current?.Dispatcher.InvokeAsync(delegate
		{
			this.Status?.Invoke(s);
		});
	}

	private async Task AcceptLoop(TcpListener listener, CancellationToken ct)
	{
		using var stopListener = ct.Register(listener.Stop);
		while (!ct.IsCancellationRequested)
		{
			TcpClient c;
			try
			{
				c = await listener.AcceptTcpClientAsync(ct);
			}
			catch
			{
				break;
			}
			if (DateTime.Now > _expires)
			{
				c.Close();
				listener.Stop();
				Report("expired");
				break;
			}
			Task.Run(() => Handle(c, ct));
		}
		if (ReferenceEquals(_listener, listener) && ct.IsCancellationRequested)
		{
			Report("expired");
		}
	}

	private static async Task<(string line, Dictionary<string, string> headers)> ReadHead(Stream s, CancellationToken ct)
	{
		List<byte> buf = new List<byte>(1024);
		byte[] one = new byte[1];
		while (buf.Count < 16384)
		{
			if (await s.ReadAsync(one, ct) <= 0)
			{
				return (line: null, headers: null);
			}
			buf.Add(one[0]);
			int count = buf.Count;
			if (count >= 4 && buf[count - 4] == 13 && buf[count - 3] == 10 && buf[count - 2] == 13 && buf[count - 1] == 10)
			{
				break;
			}
		}
		string[] array = Encoding.UTF8.GetString(buf.ToArray()).Split("\r\n");
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (string item in array.Skip(1))
		{
			int num = item.IndexOf(':');
			if (num > 0)
			{
				dictionary[item.Substring(0, num).Trim()] = item.Substring(num + 1).Trim();
			}
		}
		return (line: array[0], headers: dictionary);
	}

	private async Task Handle(TcpClient c, CancellationToken ct)
	{
		using (c)
		{
			_ = 10;
			try
			{
				c.NoDelay = true;
				NetworkStream s = c.GetStream();
				var (text, dictionary) = await ReadHead(s, ct);
				if (text == null)
				{
					return;
				}
				string[] array = text.Split(' ');
				string text2 = array[0].ToUpperInvariant();
				string text3 = ((array.Length > 1) ? array[1] : "/");
				string text4 = "";
				int num = text3.IndexOf('?');
				if (num >= 0)
				{
					text4 = text3.Substring(num + 1);
					text3 = text3.Substring(0, num);
				}
				string text5 = Uri.UnescapeDataString(text3);
				string text6 = "/" + _token + "/";
				if (!text5.StartsWith(text6))
				{
					await Text(s, 404, "text/plain", "Ссылка устарела");
					return;
				}
				string text7 = text5.Substring(text6.Length);
				string value;
				long result;
				long len = ((dictionary.TryGetValue("Content-Length", out value) && long.TryParse(value, out result)) ? result : 0);
				if (text2 == "POST" && text7 == "u")
				{
					string name2 = "файл";
					string[] array2 = text4.Split('&');
					foreach (string text8 in array2)
					{
						if (text8.StartsWith("name="))
						{
							name2 = Uri.UnescapeDataString(text8.Substring(5).Replace('+', ' '));
						}
					}
					name2 = string.Concat(from ch in Path.GetFileName(name2)
						select (!((ReadOnlySpan<char>)Path.GetInvalidFileNameChars()).Contains(ch)) ? ch : '_');
					if (string.IsNullOrWhiteSpace(name2))
					{
						name2 = "файл";
					}
					string part = Path.Combine(InboxDir, name2 + "." + Guid.NewGuid().ToString("N").Substring(0, 6) + ".part");
					try
					{
						using FileStream fs = new FileStream(part, FileMode.CreateNew, FileAccess.Write);
						byte[] buf = new byte[262144];
						long got = 0L;
						int lastPct = -1;
						while (got < len)
						{
							int i = await s.ReadAsync(buf.AsMemory(0, (int)Math.Min(buf.Length, len - got)), ct);
							if (i <= 0)
							{
								break;
							}
							await fs.WriteAsync(buf.AsMemory(0, i), ct);
							got += i;
							int num2 = (int)((len == 0L) ? 100 : (got * 100 / len));
							if (num2 / 10 != lastPct / 10)
							{
								lastPct = num2;
								Report("uploading:" + num2 + ":" + name2);
							}
						}
						if (got < len)
						{
							throw new IOException("обрыв: " + got + " из " + len);
						}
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
						Report("recvfail:" + name2);
						throw;
					}
					string text9 = Unique(Path.Combine(InboxDir, name2));
					File.Move(part, text9);
					Report("recv:" + text9);
					await Text(s, 200, "text/plain", "ok");
					return;
				}
				if (text2 == "POST" && text7 == "t")
				{
					byte[] buf = new byte[Math.Min(len, 200000L)];
					int lastPct;
					int num3;
					for (lastPct = 0; lastPct < buf.Length; lastPct += num3)
					{
						num3 = await s.ReadAsync(buf.AsMemory(lastPct), ct);
						if (num3 <= 0)
						{
							break;
						}
					}
					string @string = Encoding.UTF8.GetString(buf, 0, lastPct);
					if (!string.IsNullOrWhiteSpace(@string))
					{
						Report("text:" + @string);
					}
					await Text(s, 200, "text/plain", "ok");
					return;
				}
				if (text7 == "" || text7 == "index.html")
				{
					Report("opened");
					await Text(s, 200, "text/html", Page());
					return;
				}
				if (text7.StartsWith("f/") && int.TryParse(text7.Substring(2), out var result2) && result2 >= 0 && result2 < _files.Length)
				{
					await SendFile(s, _files[result2], ct, preview: false);
					return;
				}
				if (text7.StartsWith("p/") && int.TryParse(text7.Substring(2), out var result3) && result3 >= 0 && result3 < _files.Length)
				{
					await SendFile(s, _files[result3], ct, preview: true);
					return;
				}
				await Text(s, 404, "text/plain", "Не найдено");
			}
			catch (Exception ex)
			{
				Log.Write("share: " + ex.Message);
			}
		}
	}

	internal static string Unique(string path)
	{
		if (!File.Exists(path))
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

	private static async Task Text(Stream s, int code, string type, string body)
	{
		byte[] b = Encoding.UTF8.GetBytes(body);
		string s2 = $"HTTP/1.1 {code} {((code == 200) ? "OK" : "Not Found")}\r\nContent-Type: {type}; charset=utf-8\r\nContent-Length: {b.Length}\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n";
		byte[] bytes = Encoding.ASCII.GetBytes(s2);
		await s.WriteAsync(bytes);
		await s.WriteAsync(b);
	}

	private async Task SendFile(Stream s, string path, CancellationToken ct, bool preview)
	{
		FileInfo fi = new FileInfo(path);
		string name = fi.Name;
		string value = new string(name.Select((char ch) => (ch >= '\u0080' || ch == '"') ? '_' : ch).ToArray());
		string s2 = "HTTP/1.1 200 OK\r\nContent-Type: " + Mime(fi.Extension) + "\r\n" + $"Content-Length: {fi.Length}\r\n" + $"Content-Disposition: {(preview ? "inline" : "attachment")}; filename=\"{value}\"; filename*=UTF-8''{Uri.EscapeDataString(name)}\r\n" + "Connection: close\r\n\r\n";
		await s.WriteAsync(Encoding.ASCII.GetBytes(s2), ct);
		using FileStream f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
		byte[] buf = new byte[262144];
		long sent = 0L;
		int lastPct = -1;
		while (true)
		{
			int num;
			int i = (num = await f.ReadAsync(buf, ct));
			if (num <= 0)
			{
				break;
			}
			await s.WriteAsync(buf.AsMemory(0, i), ct);
			sent += i;
			int num2 = (int)((fi.Length == 0L) ? 100 : (sent * 100 / fi.Length));
			if (!preview && num2 / 5 != lastPct / 5)
			{
				lastPct = num2;
				Report("progress:" + num2 + ":" + name);
			}
		}
		if (!preview)
		{
			Report("done:" + name);
		}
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

	private string Page()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("<!doctype html><html lang=ru><head><meta charset=utf-8><meta name=viewport content='width=device-width,initial-scale=1'><title>Axel Island</title><style>");
		stringBuilder.Append("body{margin:0;font-family:-apple-system,Segoe UI,Roboto,sans-serif;background:radial-gradient(circle at 30% 0%,#2a2340,#0b0b0e 60%);color:#fff;min-height:100vh;display:flex;flex-direction:column;align-items:center;padding:36px 18px;box-sizing:border-box}");
		stringBuilder.Append(".pill{background:#000;border-radius:30px;padding:10px 18px;display:flex;gap:10px;align-items:center;font-weight:600;margin-bottom:26px;box-shadow:0 10px 30px #0008}.eye{width:9px;height:12px;background:#fff;border-radius:50%}");
		stringBuilder.Append(".card{width:100%;max-width:440px;background:#17171b;border:1px solid #ffffff14;border-radius:26px;padding:18px;margin-bottom:14px;box-sizing:border-box}");
		stringBuilder.Append(".name{font-size:17px;font-weight:600;word-break:break-all}.size{color:#ffffff8c;font-size:13px;margin:4px 0 14px}img{width:100%;border-radius:16px;margin-bottom:12px}");
		stringBuilder.Append("a.btn,label.btn{display:block;cursor:pointer;text-align:center;background:#fff;color:#000;text-decoration:none;font-weight:700;padding:15px;border-radius:18px;font-size:16px}.foot{color:#ffffff59;font-size:12px;margin-top:18px}</style></head><body>");
		stringBuilder.Append("<div class=pill><div class=eye></div><div class=eye></div>&nbsp;Axel Island</div>");
		for (int i = 0; i < _files.Length; i++)
		{
			FileInfo fileInfo = new FileInfo(_files[i]);
			string text = fileInfo.Extension.ToLowerInvariant();
			stringBuilder.Append("<div class=card>");
			bool flag;
			switch (text)
			{
			case ".jpg":
			case ".jpeg":
			case ".png":
			case ".gif":
			case ".webp":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			StringBuilder stringBuilder2;
			StringBuilder.AppendInterpolatedStringHandler handler;
			if (flag)
			{
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder3 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(21, 1, stringBuilder2);
				handler.AppendLiteral("<img src='p/");
				handler.AppendFormatted(i);
				handler.AppendLiteral("' alt=''>");
				stringBuilder3.Append(ref handler);
			}
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder4 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(44, 2, stringBuilder2);
			handler.AppendLiteral("<div class=name>");
			handler.AppendFormatted(WebUtility.HtmlEncode(fileInfo.Name));
			handler.AppendLiteral("</div><div class=size>");
			handler.AppendFormatted(Fmt.Size(fileInfo.Length));
			handler.AppendLiteral("</div>");
			stringBuilder4.Append(ref handler);
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder5 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(49, 1, stringBuilder2);
			handler.AppendLiteral("<a class=btn href='f/");
			handler.AppendFormatted(i);
			handler.AppendLiteral("' download>Скачать</a></div>");
			stringBuilder5.Append(ref handler);
		}
		stringBuilder.Append("<div class=card><div class=name>\ud83d\udce4 На компьютер</div><div class=size>Фото, видео, файлы или текст — сразу окажутся на компьютере</div>");
		stringBuilder.Append("<label class=btn style='margin-bottom:10px'>Выбрать фото или файлы<input id=f type=file multiple hidden></label>");
		stringBuilder.Append("<textarea id=t placeholder='Или вставьте текст — он скопируется на компьютере' style='width:100%;box-sizing:border-box;min-height:70px;border-radius:14px;border:1px solid #ffffff22;background:#0f0f12;color:#fff;padding:12px;font:inherit;margin-bottom:10px'></textarea>");
		stringBuilder.Append("<a class=btn id=st href='#'>Отправить текст</a><div id=log class=size style='margin-top:12px'></div></div>");
		stringBuilder.Append("<script>const L=document.getElementById('log');function up(i,fs){if(i>=fs.length){L.textContent='Готово! Всё на компьютере ✓';return}const f=fs[i];const x=new XMLHttpRequest();x.open('POST','u?name='+encodeURIComponent(f.name));x.upload.onprogress=e=>{if(e.lengthComputable)L.textContent=(fs.length>1?(i+1)+' из '+fs.length+' · ':'')+f.name+' — '+Math.round(e.loaded*100/e.total)+'%'};x.onload=()=>up(i+1,fs);x.onerror=()=>L.textContent='Не получилось. Проверьте Wi-Fi';x.send(f)}");
		stringBuilder.Append("document.getElementById('f').onchange=e=>up(0,[...e.target.files]);");
		stringBuilder.Append("document.getElementById('st').onclick=e=>{e.preventDefault();const v=document.getElementById('t').value;if(!v.trim())return;fetch('t',{method:'POST',body:v}).then(()=>{L.textContent='Текст скопирован на компьютере ✓';document.getElementById('t').value=''}).catch(()=>L.textContent='Не получилось')}</script>");
		stringBuilder.Append("<div class=foot>Всё передаётся напрямую по Wi-Fi, без облака</div></body></html>");
		return stringBuilder.ToString();
	}
}
