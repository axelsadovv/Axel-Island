using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Security;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace VisualWinda;

public static class UsageStats
{
	public const string Host = "visual-winda-bot.visualwinda.workers.dev";

	private static readonly string[] FallbackIps = new string[3] { "188.114.97.12", "188.114.96.12", "104.21.0.10" };

	private static volatile IPAddress _good;

	private static HttpClient _http;

	private static HttpClient _doh;

	private static bool _busy;

	private static bool _logged;

	public static void Start()
	{
		if (!App.TestMode)
		{
			DispatcherTimer first = new DispatcherTimer
			{
				Interval = TimeSpan.FromSeconds(40L)
			};
			first.Tick += delegate
			{
				first.Stop();
				PingAsync();
			};
			first.Start();
			DispatcherTimer dispatcherTimer = new DispatcherTimer();
			dispatcherTimer.Interval = TimeSpan.FromHours(1);
			dispatcherTimer.Tick += delegate
			{
				PingAsync();
			};
			dispatcherTimer.Start();
		}
	}

	public static async Task<string> TestAsync()
	{
		try
		{
			if (_http == null)
			{
				_http = Create();
			}
			Stopwatch sw = Stopwatch.StartNew();
			using HttpResponseMessage httpResponseMessage = await _http.GetAsync($"https://{"visual-winda-bot.visualwinda.workers.dev"}/ping?id={new string('0', 32)}&v=0.0.0");
			return $"{httpResponseMessage.StatusCode} за {sw.ElapsedMilliseconds} мс";
		}
		catch (Exception ex)
		{
			return "ошибка: " + ex.Message;
		}
	}

	private static string Today()
	{
		return DateTime.UtcNow.AddHours(3.0).ToString("yyyy-MM-dd");
	}

	private static async Task PingAsync()
	{
		Settings s = Settings.Current;
		string day = Today();
		string text = typeof(App).Assembly.GetName().Version?.ToString(3) ?? "0";
		if (_busy || (s.LastPingDay == day && s.LastPingVer == text))
		{
			return;
		}
		_busy = true;
		try
		{
			if (string.IsNullOrEmpty(s.InstallId))
			{
				s.InstallId = Guid.NewGuid().ToString("N");
				Settings.SaveQuiet();
			}
			string v = text;
			if (_http == null)
			{
				_http = Create();
			}
			using HttpResponseMessage httpResponseMessage = await _http.GetAsync($"https://{"visual-winda-bot.visualwinda.workers.dev"}/ping?id={s.InstallId}&v={v}");
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				s.LastPingDay = day;
				s.LastPingVer = v;
				Settings.SaveQuiet();
			}
		}
		catch (Exception ex)
		{
			if (!_logged)
			{
				_logged = true;
				Log.Write("stats: " + ex.Message);
			}
		}
		finally
		{
			_busy = false;
		}
	}

	private static HttpClient Create()
	{
		return Client(TimeSpan.FromSeconds(40L));
	}

	public static HttpClient Client(TimeSpan timeout)
	{
		return new HttpClient(Handler())
		{
			Timeout = timeout
		};
	}

	public static SocketsHttpHandler Handler()
	{
		return new SocketsHttpHandler
		{
			ConnectCallback = async delegate(SocketsHttpConnectionContext ctx, CancellationToken ct)
			{
				string host = ctx.DnsEndPoint.Host;
				string text = ctx.InitialRequestMessage.RequestUri?.Scheme;
				bool tls = text == "https" || text == "wss";
				Exception last = null;
				HashSet<IPAddress> tried = new HashSet<IPAddress>();
				bool[] array = new bool[2] { false, true };
				foreach (bool deep in array)
				{
					List<IPAddress> list = (await Candidates(host, deep, ct)).Where(tried.Add).ToList();
					if (list.Count != 0)
					{
						try
						{
							return await Race(list, host, ctx.DnsEndPoint.Port, tls, ct);
						}
						catch (Exception ex) when (!ct.IsCancellationRequested)
						{
							last = ex;
						}
						if (host != "visual-winda-bot.visualwinda.workers.dev")
						{
							break;
						}
					}
				}
				throw new HttpRequestException("сервер недоступен: " + last?.Message, last);
			}
		};
	}

	private static async Task<Stream> Race(List<IPAddress> ips, string host, int port, bool tls, CancellationToken ct)
	{
		using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
		List<Task<Stream>> run = new List<Task<Stream>>();
		Exception last = null;
		int next = 0;
		while (next < ips.Count || run.Count > 0)
		{
			if (next < ips.Count)
			{
				run.Add(Open(ips[next++], host, port, tls, cts.Token));
			}
			while (run.Count > 0)
			{
				List<Task> list = new List<Task>(run);
				if (next < ips.Count)
				{
					list.Add(Task.Delay(1000, cts.Token));
				}
				if (!(await Task.WhenAny(list) is Task<Stream> task))
				{
					break;
				}
				run.Remove(task);
				if (task.IsCompletedSuccessfully)
				{
					cts.Cancel();
					foreach (Task<Stream> item in run)
					{
						item.ContinueWith(delegate(Task<Stream> x)
						{
							if (x.IsCompletedSuccessfully)
							{
								x.Result.Dispose();
							}
							else
							{
								_ = x.Exception;
							}
						});
					}
					return task.Result;
				}
				last = task.Exception?.GetBaseException() ?? last;
				if (next < ips.Count)
				{
					break;
				}
			}
			ct.ThrowIfCancellationRequested();
		}
		throw last ?? new HttpRequestException("нет ответа");
	}

	private static async Task<Stream> Open(IPAddress ip, string host, int port, bool tls, CancellationToken ct)
	{
		Socket sock = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
		{
			NoDelay = true
		};
		try
		{
			using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
			cts.CancelAfter(8000);
			await sock.ConnectAsync(ip, port, cts.Token);
			Stream stream = new NetworkStream(sock, ownsSocket: true);
			if (tls)
			{
				SslStream ssl = new SslStream(stream);
				try
				{
					await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
					{
						TargetHost = host
					}, cts.Token);
				}
				catch
				{
					ssl.Dispose();
					throw;
				}
				stream = ssl;
			}
			if (host == "visual-winda-bot.visualwinda.workers.dev")
			{
				_good = ip;
			}
			return stream;
		}
		catch
		{
			sock.Dispose();
			throw;
		}
	}

	private static async Task<List<IPAddress>> Candidates(string host, bool deep, CancellationToken ct)
	{
		List<IPAddress> list = new List<IPAddress>();
		if (!deep && host == "visual-winda-bot.visualwinda.workers.dev")
		{
			IPAddress good = _good;
			if (good != null)
			{
				list.Add(good);
			}
		}
		if (!deep)
		{
			try
			{
				using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
				cts.CancelAfter(3000);
				if (Environment.GetEnvironmentVariable("VW_NODNS") == null || host != "visual-winda-bot.visualwinda.workers.dev")
				{
					List<IPAddress> list2 = list;
					list2.AddRange((await Dns.GetHostAddressesAsync(host, cts.Token)).Where((IPAddress a) => a.AddressFamily == AddressFamily.InterNetwork));
				}
			}
			catch
			{
			}
		}
		if (!deep && host == "visual-winda-bot.visualwinda.workers.dev")
		{
			string[] fallbackIps = FallbackIps;
			foreach (string ipString in fallbackIps)
			{
				list.Add(IPAddress.Parse(ipString));
			}
		}
		if (deep && host == "visual-winda-bot.visualwinda.workers.dev")
		{
			if (_doh == null)
			{
				_doh = new HttpClient
				{
					Timeout = TimeSpan.FromSeconds(6L)
				};
			}
			string[] array = new string[2]
			{
				"https://dns.google/resolve?name=" + host + "&type=A",
				"https://1.1.1.1/dns-query?name=" + host + "&type=A"
			};
			foreach (string requestUri in array)
			{
				try
				{
					using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, requestUri))
					{
						req.Headers.TryAddWithoutValidation("Accept", "application/dns-json");
						using HttpResponseMessage r = await _doh.SendAsync(req, ct);
						foreach (Match item in Regex.Matches(await r.Content.ReadAsStringAsync(ct), "\"data\"\\s*:\\s*\"(\\d+\\.\\d+\\.\\d+\\.\\d+)\""))
						{
							if (IPAddress.TryParse(item.Groups[1].Value, out IPAddress address))
							{
								list.Add(address);
							}
						}
						if (list.Count > 0)
						{
							break;
						}
					}
					continue;
				}
				catch
				{
					continue;
				}
			}
		}
		return list.Distinct().ToList();
	}
}
