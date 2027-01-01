using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace AxelIsland;

public static class NetPing
{
	private static readonly string[] Hosts = new string[2] { "1.1.1.1", "8.8.8.8" };

	private static readonly List<int> _session = new List<int>();

	private static readonly Queue<int?> _hist = new Queue<int?>();

	private static CancellationTokenSource _cts;

	private static DateTime _lastAlert = DateTime.MinValue;

	private static bool _bad;

	private static bool _alertedLost;

	private static bool _gwAnswers;

	private static long _lastBytes;

	private static DateTime _lastBytesAt;

	private static readonly (string Host, int Port)[] TcpHosts = new(string, int)[3]
	{
		("1.1.1.1", 443),
		("8.8.8.8", 443),
		("www.msftconnecttest.com", 80)
	};

	private static long _aliveAt;

	private static readonly string[] VpnWords = new string[13]
	{
		"vpn", "wireguard", "wintun", "tap-", "tun", "amnezia", "outline", "hiddify", "happ", "openvpn",
		"nekoray", "v2ray", "clash"
	};

	public static bool Running { get; private set; }

	public static int? Ms { get; private set; }

	public static int Usual { get; private set; }

	public static bool Lost { get; private set; }

	public static double DownBps { get; private set; }

	public static int Lags { get; private set; }

	public static event Action Changed;

	public static void Start()
	{
		if (!Running)
		{
			Running = true;
			_bad = false;
			_alertedLost = false;
			Lost = false;
			Ms = null;
			_hist.Clear();
			_cts = new CancellationTokenSource();
			CancellationToken tok = _cts.Token;
			Task.Run(async () => _gwAnswers = (await PingGatewayRaw()).HasValue);
			Task.Run(() => Loop(tok));
		}
	}

	public static void NewSession()
	{
		lock (_session)
		{
			_session.Clear();
		}
		Lags = 0;
	}

	public static void Stop()
	{
		if (Running)
		{
			Running = false;
			_cts?.Cancel();
			Ms = null;
			Lost = false;
			Raise();
		}
	}

	private static void Raise()
	{
		Hub.Island?.Dispatcher.BeginInvoke((Action)delegate
		{
			NetPing.Changed?.Invoke();
		});
	}

	private static async Task Loop(CancellationToken tok)
	{
		while (!tok.IsCancellationRequested)
		{
			DateTime t0 = DateTime.Now;
			try
			{
				await Tick();
			}
			catch (Exception ex)
			{
				Log.Write("ping: " + ex.Message);
			}
			int val = 2000 - (int)(DateTime.Now - t0).TotalMilliseconds;
			try
			{
				await Task.Delay(Math.Max(200, val), tok);
			}
			catch
			{
				break;
			}
		}
	}

	private static async Task Tick()
	{
		int? item = (Ms = await PingAny(1000));
		_hist.Enqueue(item);
		while (_hist.Count > 60)
		{
			_hist.Dequeue();
		}
		List<int> list = (from v in _hist
			where v.HasValue
			select v.Value into v
			orderby v
			select v).ToList();
		if (list.Count >= 5)
		{
			Usual = list[list.Count / 5];
		}
		if (item.HasValue)
		{
			int valueOrDefault = item.GetValueOrDefault();
			lock (_session)
			{
				_session.Add(valueOrDefault);
			}
		}
		MeasureDownload();
		List<int?> last = _hist.Reverse().Take(3).ToList();
		bool lost = last.Count == 3 && last.All((int? v) => !v.HasValue);
		bool flag = lost;
		if (flag)
		{
			flag = await Alive();
		}
		if (flag)
		{
			lost = false;
		}
		int lagAt = Math.Max(90, Math.Max(Usual + 60, (int)((double)Usual * 2.5)));
		bool flag2 = !lost && Usual > 0 && last.Count == 3 && last.All((int? v) => !v.HasValue || v > lagAt) && last.Any((int? v) => v.HasValue);
		if (lost != Lost)
		{
			Lost = lost;
			if (!lost && _alertedLost)
			{
				_alertedLost = false;
				Alert("\ue701", "#30D158", Loc.T("Интернет вернулся"), null);
			}
		}
		if ((lost || flag2) && !_bad)
		{
			_bad = true;
			if (flag2)
			{
				Lags++;
			}
			if (Settings.Current.PingAlerts && (DateTime.Now - _lastAlert).TotalSeconds > 60.0)
			{
				_lastAlert = DateTime.Now;
				int? gw = await PingGateway();
				if (lost)
				{
					_alertedLost = true;
					Alert("\ueb55", "#FF453A", Loc.T("Пропал интернет"), (!_gwAnswers) ? Loc.T("Скажу, когда вернётся") : (gw.HasValue ? Loc.T("Роутер на связи, дальше нет: похоже, проблема у провайдера") : Loc.T("Нет связи с роутером: проверьте Wi-Fi или кабель")));
				}
				else
				{
					Alert("\ue7ba", "#FF9F0A", Loc.T("Интернет лагает") + " · " + Ms + " " + Loc.T("мс"), Why(gw));
				}
			}
		}
		else if (!lost && !flag2)
		{
			_bad = false;
		}
		Raise();
	}

	private static string Why(int? gw)
	{
		List<string> list = new List<string>();
		list.Add(Loc.T("обычно") + " " + Usual + " " + Loc.T("мс"));
		List<string> list2 = list;
		if (DownBps > 1572864.0)
		{
			list2.Add(Loc.T("что-то качает") + " " + Fmt.Size((long)DownBps) + "/" + Loc.T("с"));
		}
		else if (_gwAnswers && (!gw.HasValue || gw > 30))
		{
			list2.Add(Loc.T("тормозит Wi-Fi или роутер"));
		}
		else if (_gwAnswers)
		{
			list2.Add(Loc.T("дома всё в порядке, тормозит провайдер или сервер игры"));
		}
		else if (Vpn() != null)
		{
			list2.Add(Loc.T("включён VPN, он тоже добавляет пинг"));
		}
		else
		{
			list2.Add(Loc.T("тормозит сеть или сервер игры"));
		}
		return string.Join(" · ", list2);
	}

	private static void Alert(string glyph, string color, string title, string sub)
	{
		Hub.Island?.Dispatcher.BeginInvoke((Action)delegate
		{
			Hub.Island.ShowActivity(glyph, color, title, sub, null, 5.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, Hub.Island.InGame && !Hub.Island.UrgentBusy);
		});
	}

	private static async Task<int?> PingAny(int timeout)
	{
		string[] hosts = Hosts;
		for (int i = 0; i < hosts.Length; i++)
		{
			int? result = await PingOnce(hosts[i], timeout);
			if (result.HasValue)
			{
				return result;
			}
		}
		return null;
	}

	private static async Task<bool> Alive()
	{
		if (_aliveAt != 0L && Environment.TickCount64 - _aliveAt < 6000)
		{
			return true;
		}
		CancellationTokenSource cts = new CancellationTokenSource(1500);
		try
		{
			List<Task<bool>> run = TcpHosts.Select(async delegate((string Host, int Port) h)
			{
				try
				{
					using TcpClient c = new TcpClient();
					await c.ConnectAsync(h.Host, h.Port, cts.Token);
					return true;
				}
				catch
				{
					return false;
				}
			}).ToList();
			while (run.Count > 0)
			{
				Task<bool> task = await Task.WhenAny(run);
				run.Remove(task);
				if (task.Result)
				{
					_aliveAt = Environment.TickCount64;
					cts.Cancel();
					return true;
				}
			}
			return false;
		}
		finally
		{
			if (cts != null)
			{
				((IDisposable)cts).Dispose();
			}
		}
	}

	private static async Task<int?> PingOnce(string host, int timeout)
	{
		try
		{
			using Ping p = new Ping();
			PingReply pingReply = await p.SendPingAsync(host, timeout);
			return (pingReply.Status == IPStatus.Success) ? new int?((int)Math.Max(1L, pingReply.RoundtripTime)) : null;
		}
		catch
		{
			return null;
		}
	}

	private static IPAddress Gateway()
	{
		try
		{
			return (from g in (from n in NetworkInterface.GetAllNetworkInterfaces()
					where n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback
					select n).SelectMany((NetworkInterface n) => n.GetIPProperties().GatewayAddresses)
				select g.Address).FirstOrDefault((IPAddress a) => a.AddressFamily == AddressFamily.InterNetwork && !a.Equals(IPAddress.Any));
		}
		catch
		{
			return null;
		}
	}

	private static async Task<int?> PingGateway()
	{
		return (!_gwAnswers) ? null : (await PingGatewayRaw());
	}

	private static async Task<int?> PingGatewayRaw()
	{
		IPAddress iPAddress = Gateway();
		return (iPAddress != null) ? (await PingOnce(iPAddress.ToString(), 600)) : null;
	}

	public static string Vpn()
	{
		try
		{
			NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
			foreach (NetworkInterface networkInterface in allNetworkInterfaces)
			{
				if (networkInterface.OperationalStatus == OperationalStatus.Up)
				{
					string t = (networkInterface.Name + " " + networkInterface.Description).ToLowerInvariant();
					if (VpnWords.Any((string w) => t.Contains(w)))
					{
						return networkInterface.Name;
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static void MeasureDownload()
	{
		long num = 0L;
		try
		{
			NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
			foreach (NetworkInterface networkInterface in allNetworkInterfaces)
			{
				if (networkInterface.OperationalStatus == OperationalStatus.Up && networkInterface.NetworkInterfaceType != NetworkInterfaceType.Loopback)
				{
					num += networkInterface.GetIPStatistics().BytesReceived;
				}
			}
		}
		catch
		{
			return;
		}
		DateTime now = DateTime.Now;
		if (_lastBytes > 0 && num >= _lastBytes)
		{
			DownBps = (double)(num - _lastBytes) / Math.Max(0.5, (now - _lastBytesAt).TotalSeconds);
		}
		_lastBytes = num;
		_lastBytesAt = now;
	}

	public static async void DebugLag()
	{
		Usual = 24;
		Ms = 186;
		Lags = 2;
		lock (_session)
		{
			_session.Clear();
			for (int i = 0; i < 20; i++)
			{
				_session.Add(24 + i % 9);
			}
		}
		int? gw = await PingGateway();
		Alert("\ue7ba", "#FF9F0A", Loc.T("Интернет лагает") + " · " + Ms + " " + Loc.T("мс"), Why(gw));
		File.WriteAllText(Path.Combine(Path.GetTempPath(), "axelisland_pinglag.txt"), "Интернет лагает · " + Ms + " мс | " + Why(gw) + " | итоги: " + SessionText());
	}

	public static string SessionText()
	{
		List<int> list;
		lock (_session)
		{
			list = _session.ToList();
		}
		if (list.Count < 10)
		{
			return null;
		}
		list.Sort();
		string text = Loc.T("пинг") + " ~" + list[list.Count / 2] + " " + Loc.T("мс");
		if (Lags > 0)
		{
			text = text + " · " + Loc.T("лагало") + " " + Lags + " " + Plural(Lags);
		}
		return text;
	}

	private static string Plural(int n)
	{
		if (!Loc.En)
		{
			if (!Loc.Uk)
			{
				if (n % 10 != 1 || n % 100 == 11)
				{
					if (n % 10 < 2 || n % 10 > 4 || (n % 100 >= 10 && n % 100 < 20))
					{
						return Loc.T("раз");
					}
					return Loc.T("раза");
				}
				return Loc.T("раз");
			}
			if (n % 10 != 1 || n % 100 == 11)
			{
				if (n % 10 < 2 || n % 10 > 4 || (n % 100 >= 10 && n % 100 < 20))
				{
					return "разів";
				}
				return "рази";
			}
			return "раз";
		}
		if (n != 1)
		{
			return "times";
		}
		return "time";
	}

	public static async Task<string> Check()
	{
		List<int?> r = new List<int?>();
		for (int i = 0; i < 5; i++)
		{
			List<int?> list = r;
			list.Add(await PingAny(1000));
			await Task.Delay(300);
		}
		MeasureDownload();
		await Task.Delay(700);
		MeasureDownload();
		int? gw = await PingGatewayRaw();
		List<int> ok = (from v in r
			where v.HasValue
			select v.Value into v
			orderby v
			select v).ToList();
		string vpn = Vpn();
		bool flag = ok.Count == 0;
		if (flag)
		{
			flag = await Alive();
		}
		if (flag)
		{
			return Loc.T("Интернет есть, но на пинг никто не отвечает: так бывает с VPN и у некоторых провайдеров. Измерить пинг не получится.");
		}
		if (ok.Count == 0)
		{
			return (vpn != null) ? (Loc.T("Интернета нет. Включён VPN") + " (" + vpn + "): " + Loc.T("попробуйте его переподключить.")) : (gw.HasValue ? Loc.T("Интернета нет, но роутер отвечает: похоже, проблема у провайдера.") : Loc.T("Интернета нет и роутер не отвечает: проверьте Wi-Fi или кабель."));
		}
		int num = ok[ok.Count / 2];
		int num2 = r.Count((int? v) => !v.HasValue);
		string value = ((num < 40) ? Loc.T("отлично для игр") : ((num < 80) ? Loc.T("нормально") : ((num < 150) ? Loc.T("высоковато, в шутерах будет чувствоваться") : Loc.T("плохо, игры будут лагать"))));
		string text = $"{Loc.T("Пинг")} {num} {Loc.T("мс")}, {value}. " + ((num2 == 0) ? Loc.T("Потерь нет.") : $"{Loc.T("Потеряно")} {num2} {Loc.T("из")} 5.");
		if (gw.HasValue)
		{
			string[] obj = new string[9]
			{
				text,
				" ",
				Loc.T("До роутера"),
				" ",
				null,
				null,
				null,
				null,
				null
			};
			int? num3 = gw;
			obj[4] = num3.ToString();
			obj[5] = " ";
			obj[6] = Loc.T("мс");
			obj[7] = ((gw > 30) ? (" — " + Loc.T("многовато, Wi-Fi слабый")) : "");
			obj[8] = ".";
			text = string.Concat(obj);
		}
		if (vpn != null)
		{
			text = text + " " + Loc.T("Включён VPN") + " (" + vpn + "), " + Loc.T("с ним пинг обычно выше.");
		}
		if (DownBps > 524288.0)
		{
			text = text + " " + Loc.T("Сейчас что-то качает") + " " + Fmt.Size((long)DownBps) + "/" + Loc.T("с") + ".";
		}
		return text;
	}
}
