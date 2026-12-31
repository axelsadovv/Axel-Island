using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace VisualWinda;

public static class PhoneRemote
{
	private const int IdleSec = 45;

	private const int ActiveSec = 3;

	private const int FastSec = 600;

	private static readonly int[] FailSec = new int[3] { 8, 15, 60 };

	private const long MaxAgeMs = 120000L;

	private const long SleepMaxAgeMs = 20000L;

	private const long RunWithinMs = 10000L;

	private const long WsPowerWindowMs = 60000L;

	private static readonly HashSet<string> PowerCmds = new HashSet<string> { "sleep", "lock", "off", "restart" };

	private static long _wokeTick;

	public const int CountdownSec = 45;

	public const int Caps = 4;

	private const long ShotMaxAgeMs = 30000L;

	private const long DarkMaxAgeMs = 30000L;

	private static readonly HttpClient Http = UsageStats.Client(TimeSpan.FromSeconds(15L));

	private static CancellationTokenSource _cts;

	private static string _httpErr;

	private static string _wsErr;

	private static bool _httpFail;

	private static int _pollFails;

	private static readonly SemaphoreSlim _pollWake = new SemaphoreSlim(0, 1);

	private static readonly Dictionary<string, long> _wsPowerAt = new Dictionary<string, long>();

	private static int _vol;

	private static bool _muted;

	private static long _volAt;

	private static ClientWebSocket _ws;

	private static bool _wsPhone;

	private static bool _httpPhone;

	private static long _wsIn;

	private static readonly SemaphoreSlim _wsLock = new SemaphoreSlim(1, 1);

	private static readonly HttpMessageInvoker WsInvoker = new HttpMessageInvoker(UsageStats.Handler());

	private static string _stSent;

	private static long _stAt;

	private static long _stEnd;

	private static object _wsArt;

	private static string _wsCv;

	private static readonly Queue<string> _cmdIds = new Queue<string>();

	private static readonly string[] Pets = new string[6] { "none", "coal", "ginger", "snow", "dog", "monkey" };

	private static int[][] _mons;

	private static long _monsAt;

	private static bool _monsHooked;

	private static object _artSent;

	private static object _coverArt;

	private static string _coverCv;

	private static long _shotTick;

	private static int _shotNo = -1;

	private static int _shotSeq;

	private static readonly (int W, long Q)[] ShotTiers = new(int, long)[3]
	{
		(1280, 62L),
		(960, 40L),
		(720, 26L)
	};

	private static int _shotTier;

	private static long _shotTierAt;

	public static DateTime? LastOk { get; private set; }

	public static bool Failing
	{
		get
		{
			if (_httpFail)
			{
				return !Fast;
			}
			return false;
		}
	}

	public static bool ServerBusy
	{
		get
		{
			if (_httpFail && _httpErr != null)
			{
				return _httpErr.StartsWith("http ");
			}
			return false;
		}
	}

	public static bool PhoneActive
	{
		get
		{
			if (!_wsPhone)
			{
				return _httpPhone;
			}
			return true;
		}
	}

	public static bool Paired => !string.IsNullOrEmpty(Settings.Current.RemoteKey);

	public static string Url
	{
		get
		{
			if (!Paired)
			{
				return null;
			}
			return (GoodWeb(Settings.Current.RemoteWeb) ?? "https://visual-winda-bot.visualwinda.workers.dev") + "/r#" + Settings.Current.RemoteKey;
		}
	}

	public static bool Fast
	{
		get
		{
			ClientWebSocket ws = _ws;
			if (ws == null)
			{
				return false;
			}
			return ws.State == WebSocketState.Open;
		}
	}

	public static event Action Changed;

	private static string GoodWeb(string s)
	{
		if (string.IsNullOrEmpty(s) || s.Length >= 200 || !Uri.TryCreate(s, UriKind.Absolute, out Uri result) || !(result.Scheme == Uri.UriSchemeHttps) || !(result.AbsolutePath == "/") || !(result.Query == "") || !(result.Fragment == "") || !(result.UserInfo == ""))
		{
			return null;
		}
		return result.GetLeftPart(UriPartial.Authority);
	}

	public static void Start()
	{
		if (Paired)
		{
			Run();
		}
	}

	private static void Run()
	{
		Stop();
		if (Pro.Has && !App.TestMode)
		{
			CancellationTokenSource cts = (_cts = new CancellationTokenSource());
			Task.Run(() => Loop(cts.Token));
			Task.Run(() => WsLoop(cts.Token));
		}
	}

	public static void Stop()
	{
		CancellationTokenSource cts = _cts;
		_cts = null;
		try
		{
			cts?.Cancel();
		}
		catch
		{
		}
		try
		{
			_ws?.Abort();
		}
		catch
		{
		}
		_ws = null;
		_wsPhone = false;
		_httpPhone = false;
		PhoneLive.Stop();
		PhoneRemote.Changed?.Invoke();
	}

	private static string NewKey()
	{
		return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-')
			.Replace('/', '_');
	}

	public static async Task<string> Pair()
	{
		if (!Pro.Has || App.TestMode)
		{
			return null;
		}
		bool fresh = !Paired;
		string key = (fresh ? NewKey() : Settings.Current.RemoteKey);
		if (!(await Poll(CancellationToken.None, key)))
		{
			return null;
		}
		if (fresh)
		{
			if (Paired)
			{
				return Url;
			}
			Settings.Current.RemoteKey = key;
		}
		Settings.SaveQuiet();
		if (_cts == null && Pro.Has && !App.TestMode)
		{
			Run();
		}
		return Url;
	}

	public static void Unpair()
	{
		string key = Settings.Current.RemoteKey;
		Stop();
		Settings.Current.RemoteKey = "";
		Settings.SaveQuiet();
		LastOk = null;
		_httpPhone = false;
		_httpFail = false;
		_artSent = null;
		_coverArt = null;
		_coverCv = null;
		Log.Write("remote: unpaired");
		if (!string.IsNullOrEmpty(key))
		{
			Task.Run(async delegate
			{
				try
				{
					using (await Http.PostAsync("https://visual-winda-bot.visualwinda.workers.dev/r/bye", Body(new JsonObject { ["k"] = key })))
					{
					}
				}
				catch (Exception ex)
				{
					Log.Write("remote bye: " + ex.Message);
				}
			});
		}
		PhoneRemote.Changed?.Invoke();
	}

	private static StringContent Body(JsonObject o)
	{
		return new StringContent(o.ToJsonString(), Encoding.UTF8, "application/json");
	}

	private static void WakePoll()
	{
		try
		{
			_pollWake.Release();
		}
		catch (SemaphoreFullException)
		{
		}
	}

	private static async Task Loop(CancellationToken ct)
	{
		try
		{
			await _pollWake.WaitAsync(3000, ct);
		}
		catch
		{
			return;
		}
		while (!ct.IsCancellationRequested)
		{
			bool ok = await Poll(ct);
			_pollFails = ((!ok) ? (_pollFails + 1) : 0);
			long last = Environment.TickCount64;
			while (!ct.IsCancellationRequested)
			{
				int num = ((!ok) ? ((Fast && _pollFails >= FailSec.Length) ? 600 : FailSec[Math.Min(_pollFails - 1, FailSec.Length - 1)]) : ((!_httpPhone || _wsPhone) ? (Fast ? 600 : 45) : 3));
				long num2 = last + (long)num * 1000L - Environment.TickCount64;
				if (num2 <= 0)
				{
					break;
				}
				bool flag;
				try
				{
					flag = await _pollWake.WaitAsync((int)Math.Min(num2, 5000L), ct);
				}
				catch
				{
					return;
				}
				if (flag)
				{
					break;
				}
			}
		}
	}

	private static bool RecentWsPower(string name)
	{
		lock (_wsPowerAt)
		{
			long value;
			return _wsPowerAt.TryGetValue(name, out value) && Environment.TickCount64 - value < 60000;
		}
	}

	private static async Task<bool> Poll(CancellationToken ct, string pairKey = null)
	{
		string key = pairKey ?? Settings.Current.RemoteKey;
		if (string.IsNullOrEmpty(key))
		{
			return false;
		}
		try
		{
			using HttpResponseMessage r = await Http.PostAsync("https://visual-winda-bot.visualwinda.workers.dev/r/pc", Body(new JsonObject
			{
				["k"] = key,
				["info"] = Info()
			}), ct);
			if (!r.IsSuccessStatusCode)
			{
				Fail("http " + (int)r.StatusCode);
				return false;
			}
			JsonNode jsonNode = JsonNode.Parse(await r.Content.ReadAsStringAsync(ct));
			if (pairKey == null && key != Settings.Current.RemoteKey)
			{
				return false;
			}
			bool httpFail = _httpFail;
			_httpPhone = ((bool?)jsonNode?["phone"]).GetValueOrDefault();
			JsonNode jsonNode2 = jsonNode?["web"];
			if (jsonNode2 != null)
			{
				string text = GoodWeb((string?)jsonNode2);
				if ((text ?? "") != (Settings.Current.RemoteWeb ?? ""))
				{
					Settings.Current.RemoteWeb = text ?? "";
					Settings.SaveQuiet();
				}
			}
			LastOk = DateTime.Now;
			_httpFail = false;
			_httpErr = null;
			if (httpFail)
			{
				Log.Write("remote: back online");
			}
			if (jsonNode?["cmds"] is JsonArray jsonArray)
			{
				long got = Environment.TickCount64;
				int num = -1;
				for (int i = 0; i < jsonArray.Count; i++)
				{
					if (PowerCmds.Contains(((string?)jsonArray[i]?["c"]) ?? ""))
					{
						num = i;
					}
				}
				for (int j = 0; j < jsonArray.Count; j++)
				{
					JsonNode jsonNode3 = jsonArray[j];
					string name = (string?)jsonNode3?["c"];
					long valueOrDefault = ((long?)jsonNode3?["age"]).GetValueOrDefault(long.MaxValue);
					if (name == null || valueOrDefault > 120000)
					{
						continue;
					}
					string text2 = jsonNode3?["id"]?.ToString();
					if (!string.IsNullOrEmpty(text2) && !SeenCmd(text2))
					{
						Log.Write("remote: skipped repeat " + name.Split(':')[0]);
					}
					else
					{
						if (PowerCmds.Contains(name) && j != num)
						{
							continue;
						}
						if (PowerCmds.Contains(name) && RecentWsPower(name))
						{
							Log.Write("remote: skipped repeat " + name);
						}
						else
						{
							if ((name == "sleep" && valueOrDefault > 20000) || (name.StartsWith("shot") && valueOrDefault > 30000) || (name == "dark" && valueOrDefault > 30000))
							{
								continue;
							}
							System.Windows.Application.Current?.Dispatcher.InvokeAsync(delegate
							{
								if (Environment.TickCount64 - got > 10000)
								{
									Log.Write("remote: skipped late " + name.Split(':')[0]);
								}
								else
								{
									Exec(name);
								}
							});
						}
					}
				}
			}
			if (_httpPhone && !_wsPhone && pairKey == null)
			{
				System.Windows.Application.Current?.Dispatcher.InvokeAsync(delegate
				{
					SendCover(key);
				});
			}
			PhoneRemote.Changed?.Invoke();
			return true;
		}
		catch (OperationCanceledException) when (ct.IsCancellationRequested)
		{
			return false;
		}
		catch (Exception ex2)
		{
			Fail(ex2.Message);
			return false;
		}
	}

	private static void Fail(string why)
	{
		_httpFail = true;
		if (why != _httpErr)
		{
			_httpErr = why;
			Log.Write("remote: " + why);
		}
		PhoneRemote.Changed?.Invoke();
	}

	private static JsonObject Info()
	{
		JsonObject jsonObject = new JsonObject { ["cap"] = 4 };
		if (!PhoneActive)
		{
			return jsonObject;
		}
		jsonObject["lk"] = Look();
		try
		{
			(int v, bool muted) tuple = Volume();
			int item = tuple.v;
			bool item2 = tuple.muted;
			jsonObject["vol"] = item;
			jsonObject["muted"] = item2;
			MediaService media = Hub.Media;
			jsonObject["playing"] = IslandRadio.Active || (media != null && media.HasMedia && media.IsPlaying);
			if (PowerTimer.Active)
			{
				jsonObject["pend"] = PowerTimer.Mode;
				jsonObject["left"] = (int)PowerTimer.Remaining.TotalSeconds;
			}
			if (media != null && media.HasMedia)
			{
				jsonObject["t"] = Cut(media.Title, 80);
				if (!string.IsNullOrWhiteSpace(media.Artist))
				{
					jsonObject["a"] = Cut(media.Artist, 60);
				}
				if (_wsPhone)
				{
					if (_wsCv != null && media.Art != null && media.Art == _wsArt)
					{
						jsonObject["cv"] = _wsCv;
					}
				}
				else if (_coverCv != null && media.Art != null && media.Art == _coverArt)
				{
					jsonObject["cv"] = _coverCv;
				}
			}
			JsonArray jsonArray = Monitors();
			if (jsonArray.Count > 0)
			{
				jsonObject["mon"] = jsonArray;
			}
		}
		catch
		{
		}
		return jsonObject;
	}

	private static (int v, bool muted) Volume()
	{
		long tickCount = Environment.TickCount64;
		if (_volAt == 0L || tickCount - _volAt >= 1000)
		{
			(double v, bool muted) tuple = AudioDevices.VolumeMute();
			double item = tuple.v;
			bool item2 = tuple.muted;
			_vol = (int)Math.Round(item * 100.0);
			_muted = item2;
			_volAt = tickCount;
		}
		return (v: _vol, muted: _muted);
	}

	private static async Task WsLoop(CancellationToken ct)
	{
		int fails = 0;
		int kicks = 0;
		while (!ct.IsCancellationRequested)
		{
			string key = Settings.Current.RemoteKey;
			if (string.IsNullOrEmpty(key))
			{
				break;
			}
			ClientWebSocket ws = new ClientWebSocket();
			ws.Options.SetRequestHeader("X-VW-Key", key);
			ws.Options.SetRequestHeader("X-VW-Role", "pc");
			ws.Options.SetRequestHeader("X-VW-Got", "1");
			ws.Options.KeepAliveInterval = TimeSpan.Zero;
			long upAt = 0L;
			try
			{
				using (CancellationTokenSource c = CancellationTokenSource.CreateLinkedTokenSource(ct))
				{
					c.CancelAfter(20000);
					await ws.ConnectAsync(new Uri("https://visual-winda-bot.visualwinda.workers.dev".Replace("https://", "wss://") + "/r/ws"), WsInvoker, c.Token);
				}
				_ws = ws;
				upAt = (_wsIn = Environment.TickCount64);
				LastOk = DateTime.Now;
				_wsErr = null;
				Log.Write("remote: fast link up");
				PhoneRemote.Changed?.Invoke();
				WakePoll();
				await WsSend(new JsonObject
				{
					["t"] = "st",
					["st"] = Info()
				}.ToJsonString(), ws);
				WsPing(ws, ct);
				WsPush(ws, key, ct);
				await WsReceive(ws, ct);
			}
			catch (Exception ex) when (!ct.IsCancellationRequested)
			{
				string message = ex.GetBaseException().Message;
				if (message != _wsErr)
				{
					_wsErr = message;
					Log.Write("remote ws: " + message);
				}
			}
			catch
			{
			}
			bool flag = false;
			try
			{
				flag = ((int?)ws.CloseStatus).GetValueOrDefault() == 4001;
			}
			catch
			{
			}
			if (_ws == ws)
			{
				_ws = null;
			}
			_wsPhone = false;
			try
			{
				ws.Dispose();
			}
			catch
			{
			}
			PhoneRemote.Changed?.Invoke();
			if (ct.IsCancellationRequested)
			{
				break;
			}
			if (upAt != 0L && Environment.TickCount64 - upAt > 60000)
			{
				fails = 0;
				kicks = 0;
			}
			if (flag && kicks < 3)
			{
				kicks++;
				Log.Write("remote: fast link closed by server (slow reply), reconnecting");
				try
				{
					await Task.Delay(1000, ct);
				}
				catch
				{
					break;
				}
				continue;
			}
			fails++;
			int delay = (new int[5] { 2, 5, 15, 60, 300 })[Math.Min(fails - 1, 4)];
			for (int i = 0; i < delay && (i < 10 || !_httpPhone); i++)
			{
				try
				{
					await Task.Delay(1000, ct);
				}
				catch
				{
					return;
				}
			}
		}
	}

	private static async Task WsPing(ClientWebSocket ws, CancellationToken ct)
	{
		while (!ct.IsCancellationRequested && ws.State == WebSocketState.Open)
		{
			long from = Environment.TickCount64;
			while (Environment.TickCount64 - from < (_wsPhone ? 6000 : 40000))
			{
				try
				{
					await Task.Delay(1000, ct);
				}
				catch
				{
					return;
				}
			}
			if (ws.State != WebSocketState.Open)
			{
				break;
			}
			long sent = Environment.TickCount64;
			await WsSend("ping", ws);
			try
			{
				await Task.Delay(_wsPhone ? 4000 : 15000, ct);
			}
			catch
			{
				break;
			}
			if (_wsIn < sent && ws.State == WebSocketState.Open)
			{
				Log.Write("remote: fast link frozen, reconnecting");
				try
				{
					ws.Abort();
					break;
				}
				catch
				{
					break;
				}
			}
		}
	}

	private static async Task WsReceive(ClientWebSocket ws, CancellationToken ct)
	{
		byte[] buf = new byte[8192];
		MemoryStream ms = new MemoryStream();
		while (ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
		{
			WebSocketReceiveResult webSocketReceiveResult = await ws.ReceiveAsync(buf, ct);
			_wsIn = Environment.TickCount64;
			if (webSocketReceiveResult.MessageType == WebSocketMessageType.Close)
			{
				break;
			}
			ms.Write(buf, 0, webSocketReceiveResult.Count);
			if (!webSocketReceiveResult.EndOfMessage)
			{
				if (ms.Length > 64000)
				{
					break;
				}
				continue;
			}
			string @string = Encoding.UTF8.GetString(ms.ToArray());
			ms.SetLength(0L);
			if (@string == "pong")
			{
				LastOk = DateTime.Now;
				PhoneRemote.Changed?.Invoke();
				continue;
			}
			try
			{
				JsonObject jsonObject = JsonNode.Parse(@string) as JsonObject;
				switch ((string?)jsonObject?["t"])
				{
				case "phone":
				{
					bool valueOrDefault = ((bool?)jsonObject["on"]).GetValueOrDefault();
					if (valueOrDefault)
					{
						_stSent = null;
						_wsArt = null;
						_wsCv = null;
					}
					if (!valueOrDefault)
					{
						PhoneLive.Stop();
					}
					if (valueOrDefault != _wsPhone)
					{
						_wsPhone = valueOrDefault;
						PhoneRemote.Changed?.Invoke();
					}
					break;
				}
				case "lv":
					PhoneLive.Take(jsonObject);
					break;
				case "cmd":
				{
					string name = (string?)jsonObject["c"];
					string text = jsonObject["id"]?.ToString();
					bool fresh = string.IsNullOrEmpty(text) || SeenCmd(text);
					if (!string.IsNullOrEmpty(text))
					{
						await WsSend("{\"t\":\"got\",\"id\":" + JsonValue.Create(text).ToJsonString() + "}", ws);
					}
					if (!fresh)
					{
						Log.Write("remote: skipped repeat " + (name ?? "").Split(':')[0]);
					}
					else
					{
						if (string.IsNullOrEmpty(name))
						{
							break;
						}
						if (PowerCmds.Contains(name))
						{
							lock (_wsPowerAt)
							{
								_wsPowerAt[name] = Environment.TickCount64;
							}
						}
						System.Windows.Application.Current?.Dispatcher.InvokeAsync(delegate
						{
							Exec(name);
						});
					}
					break;
				}
				}
			}
			catch (Exception ex)
			{
				Log.Write("remote ws: " + ex.Message);
			}
		}
	}

	private static bool SeenCmd(string id)
	{
		lock (_cmdIds)
		{
			if (_cmdIds.Contains(id))
			{
				return false;
			}
			_cmdIds.Enqueue(id);
			while (_cmdIds.Count > 64)
			{
				_cmdIds.Dequeue();
			}
			return true;
		}
	}

	private static Task<bool> WsSend(string s, ClientWebSocket ws = null)
	{
		return WsSend(Encoding.UTF8.GetBytes(s), WebSocketMessageType.Text, ws);
	}

	private static async Task<bool> WsSend(byte[] s, WebSocketMessageType type, ClientWebSocket ws)
	{
		if (ws == null)
		{
			ws = _ws;
		}
		if (ws == null || ws.State != WebSocketState.Open)
		{
			return false;
		}
		using CancellationTokenSource cts = new CancellationTokenSource(10000);
		try
		{
			await _wsLock.WaitAsync(cts.Token);
		}
		catch (OperationCanceledException)
		{
			Log.Write("remote: fast link send stuck, reconnecting");
			try
			{
				ws.Abort();
			}
			catch
			{
			}
			return false;
		}
		try
		{
			await ws.SendAsync(s, type, endOfMessage: true, cts.Token);
			return true;
		}
		catch (OperationCanceledException)
		{
			Log.Write("remote: fast link send stuck, reconnecting");
			try
			{
				ws.Abort();
			}
			catch
			{
			}
			return false;
		}
		catch
		{
			return false;
		}
		finally
		{
			_wsLock.Release();
		}
	}

	internal static bool LiveSend(byte[] frame)
	{
		string remoteKey = Settings.Current.RemoteKey;
		if (!string.IsNullOrEmpty(remoteKey))
		{
			return WsSend(SealBytes(frame, remoteKey), WebSocketMessageType.Binary, null).GetAwaiter().GetResult();
		}
		return false;
	}

	internal static void LiveSay(string why)
	{
		WsSend("{\"t\":\"lv\",\"err\":\"" + why + "\"}");
	}

	internal static Rectangle ScreenOf(int no)
	{
		return (((no > 0) ? Array.Find(Screen.AllScreens, (Screen s) => DisplayNo(s) == no) : null) ?? Screen.PrimaryScreen).Bounds;
	}

	private static string Look()
	{
		Settings current = Settings.Current;
		return current.Theme + "|" + (current.IslandColor ?? "").TrimStart('#') + "|" + (current.PerchPet ?? "none");
	}

	private static bool SetLook(string c)
	{
		Settings current = Settings.Current;
		string v = c.Substring(3);
		if (c.StartsWith("th."))
		{
			ThemeDef themeDef = Array.Find(ThemeManager.Themes, (ThemeDef t) => t.Id == v);
			if ((object)themeDef != null)
			{
				current.Theme = v;
				if (!themeDef.Light)
				{
					current.LastDarkTheme = v;
				}
				if (themeDef.Light)
				{
					current.LastLightColor = "";
				}
				else
				{
					current.LastDarkColor = "";
				}
				current.IslandColor = "";
				goto IL_014f;
			}
		}
		if (c.StartsWith("cl.") && (v == "" || (v.Length == 6 && v.All(Uri.IsHexDigit))))
		{
			current.IslandColor = ((v == "") ? "" : ("#" + v.ToUpperInvariant()));
		}
		else
		{
			if (!c.StartsWith("pt.") || !((ReadOnlySpan<string>)Pets).Contains(v))
			{
				return false;
			}
			current.PerchPet = v;
		}
		goto IL_014f;
		IL_014f:
		ThemeManager.Apply();
		Settings.Save();
		return true;
	}

	private static async Task WsPush(ClientWebSocket ws, string key, CancellationToken ct)
	{
		while (!ct.IsCancellationRequested && ws.State == WebSocketState.Open)
		{
			try
			{
				await Task.Delay(_wsPhone ? 350 : 1000, ct);
			}
			catch
			{
				break;
			}
			if (!_wsPhone)
			{
				continue;
			}
			try
			{
				string text = await CoverForWs();
				if (text != null)
				{
					await WsSend(text, ws);
				}
				JsonObject jsonObject = Info();
				JsonNode jsonNode = jsonObject["left"];
				jsonObject.Remove("left");
				string s = jsonObject.ToJsonString();
				long now = Environment.TickCount64;
				long end = ((jsonNode != null) ? (now + (long)(int)jsonNode * 1000L) : 0);
				bool flag = jsonNode != null && Math.Abs(end - _stEnd) > 3000;
				if (!(s == _stSent) || flag || (jsonNode != null && now - _stAt > 30000))
				{
					if (jsonNode != null)
					{
						jsonObject["left"] = (int)jsonNode;
					}
					if (await WsSend(new JsonObject
					{
						["t"] = "st",
						["st"] = jsonObject
					}.ToJsonString(), ws))
					{
						_stSent = s;
						_stAt = now;
						_stEnd = end;
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("remote push: " + ex.Message);
			}
		}
	}

	private static async Task<string> CoverForWs()
	{
		Dispatcher dispatcher = System.Windows.Application.Current?.Dispatcher;
		if (dispatcher == null)
		{
			return null;
		}
		return await dispatcher.InvokeAsync(delegate
		{
			MediaService media = Hub.Media;
			BitmapImage bitmapImage = ((media != null && media.HasMedia) ? media.Art : null);
			if (bitmapImage == null || bitmapImage == _wsArt)
			{
				return (string)null;
			}
			_wsArt = bitmapImage;
			_wsCv = null;
			byte[] array = Jpeg(bitmapImage, 200, 80);
			if (array == null || array.Length > 70000)
			{
				return (string)null;
			}
			_wsCv = Convert.ToHexString(SHA256.HashData(array), 0, 6).ToLowerInvariant();
			return new JsonObject
			{
				["t"] = "cover",
				["cv"] = _wsCv,
				["d"] = Convert.ToBase64String(array)
			}.ToJsonString();
		});
	}

	private static JsonArray Monitors()
	{
		if (!_monsHooked)
		{
			_monsHooked = true;
			try
			{
				SystemEvents.DisplaySettingsChanged += delegate
				{
					_mons = null;
				};
			}
			catch
			{
			}
		}
		long tickCount = Environment.TickCount64;
		int[][] array = _mons;
		if (array == null || tickCount - _monsAt > 60000)
		{
			try
			{
				array = Screen.AllScreens.Select((Screen s) => new int[6]
				{
					s.Bounds.X,
					s.Bounds.Y,
					s.Bounds.Width,
					s.Bounds.Height,
					DisplayNo(s),
					s.Primary ? 1 : 0
				}).ToArray();
			}
			catch
			{
				array = Array.Empty<int[]>();
			}
			_mons = array;
			_monsAt = tickCount;
		}
		JsonArray jsonArray = new JsonArray();
		int[][] array2 = array;
		foreach (int[] source in array2)
		{
			jsonArray.Add(new JsonArray(((IEnumerable<int>)source).Select((Func<int, JsonNode>)((int n) => n)).ToArray()));
		}
		return jsonArray;
	}

	private static int DisplayNo(Screen s)
	{
		string text = s.DeviceName ?? "";
		int num = text.Length;
		while (num > 0 && char.IsDigit(text[num - 1]))
		{
			num--;
		}
		if (!int.TryParse(text.Substring(num), out var result))
		{
			return 0;
		}
		return result;
	}

	private static string Cut(string s, int n)
	{
		s = (s ?? "").Trim();
		if (s.Length <= n)
		{
			return s;
		}
		return s.Substring(0, n);
	}

	private static void Exec(string c)
	{
		if (!Pro.Has || App.TestMode)
		{
			return;
		}
		int num = c.IndexOf(':');
		string b = ((num > 0) ? c.Substring(num + 1) : null);
		if (num > 0)
		{
			c = c.Substring(0, num);
		}
		Log.Write("remote: command " + c);
		try
		{
			switch (c)
			{
			case "next":
			case "prev":
				MediaKey(c);
				return;
			case "dark":
			{
				Window window = System.Windows.Application.Current?.MainWindow;
				IntPtr own = ((window != null) ? new WindowInteropHelper(window).Handle : IntPtr.Zero);
				ScreenFade.Run(delegate
				{
					SystemControl.MonitorOff(own);
				});
				return;
			}
			case "t120":
			case "t30":
			case "t60":
				TimerFromPhone((c == "t30") ? 30 : ((c == "t60") ? 60 : 120));
				return;
			case "shot":
				Shot(0);
				return;
			case "clip":
			case "open":
				Received(c, Unseal(b));
				return;
			case "off":
			case "restart":
				PowerTimer.StartSeconds(45, c, Loc.T("Команда с телефона"));
				return;
			case "sleep":
				if (_wokeTick != 0L && Environment.TickCount64 - _wokeTick < 15000)
				{
					Log.Write("remote: sleep right after wake, skipped");
					return;
				}
				SystemControl.Sleep();
				_wokeTick = Environment.TickCount64;
				return;
			case "lock":
				SystemControl.Lock();
				return;
			case "vol+":
				if (AudioDevices.IsMuted)
				{
					AudioDevices.ToggleMute();
				}
				AudioVolume.Set01(AudioVolume.Get01() + 0.06);
				_volAt = 0L;
				return;
			case "vol-":
				AudioVolume.Set01(AudioVolume.Get01() - 0.06);
				_volAt = 0L;
				return;
			case "mute":
				AudioDevices.ToggleMute();
				_volAt = 0L;
				return;
			case "play":
				MediaKey(c);
				return;
			case "cancel":
				if (PowerTimer.Active)
				{
					PowerTimer.Cancel();
					Hub.Island?.ShowActivity("\ue73e", "#30D158", Loc.T("Отменено с телефона"), null, null, 3.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
				}
				return;
			}
			int result;
			int result2;
			if (c.Length > 2 && c[2] == '.')
			{
				SetLook(c);
			}
			else if (c.StartsWith("tm") && int.TryParse(c.AsSpan(2), out result) && result >= 5 && result <= 240)
			{
				TimerFromPhone(result);
			}
			else if (c.StartsWith("shot") && int.TryParse(c.AsSpan(4), out result2) && result2 > 0)
			{
				Shot(result2);
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	public static void MediaKey(string c)
	{
		MediaService media = Hub.Media;
		bool flag = media?.HasMedia ?? false;
		if (c == "play")
		{
			if (IslandRadio.Active && (!flag || !media.IsPlaying))
			{
				IslandRadio.Toggle();
			}
			else if (flag)
			{
				media.PlayPause();
			}
			else
			{
				WebMusic.PlayPause();
			}
		}
		else if (flag)
		{
			if (c == "next")
			{
				media.Next();
			}
			else
			{
				media.Previous();
			}
		}
		else if (c == "next")
		{
			WebMusic.Next();
		}
		else
		{
			WebMusic.Previous();
		}
	}

	private static void SendCover(string key)
	{
		try
		{
			MediaService media = Hub.Media;
			BitmapImage art = ((media != null && media.HasMedia) ? media.Art : null);
			if (art == null || art == _artSent)
			{
				return;
			}
			_artSent = art;
			byte[] jpg = Jpeg(art, 200, 80);
			if (jpg == null || jpg.Length > 70000)
			{
				return;
			}
			string cv = Convert.ToHexString(SHA256.HashData(jpg), 0, 6).ToLowerInvariant();
			Task.Run(async delegate
			{
				try
				{
					using HttpResponseMessage httpResponseMessage = await Http.PostAsync("https://visual-winda-bot.visualwinda.workers.dev/r/media", Body(new JsonObject
					{
						["k"] = key,
						["cv"] = cv,
						["d"] = Convert.ToBase64String(jpg)
					}));
					if (httpResponseMessage.IsSuccessStatusCode)
					{
						_coverArt = art;
						_coverCv = cv;
					}
					else if (_artSent == art)
					{
						_artSent = null;
					}
				}
				catch (Exception ex2)
				{
					if (_artSent == art)
					{
						_artSent = null;
					}
					Log.Write("remote cover: " + ex2.Message);
				}
			});
		}
		catch (Exception ex)
		{
			Log.Write("remote cover: " + ex.Message);
		}
	}

	private static byte[] Jpeg(BitmapSource src, int max, int quality)
	{
		if (src == null || src.PixelWidth <= 0 || src.PixelHeight <= 0)
		{
			return null;
		}
		double num = Math.Min(1.0, (double)max / (double)Math.Max(src.PixelWidth, src.PixelHeight));
		BitmapSource source = ((num < 1.0) ? new TransformedBitmap(src, new ScaleTransform(num, num)) : src);
		JpegBitmapEncoder jpegBitmapEncoder = new JpegBitmapEncoder
		{
			QualityLevel = quality
		};
		jpegBitmapEncoder.Frames.Add(BitmapFrame.Create(source));
		using MemoryStream memoryStream = new MemoryStream();
		jpegBitmapEncoder.Save(memoryStream);
		return memoryStream.ToArray();
	}

	private static void TimerFromPhone(int min)
	{
		if (PowerTimer.From != null)
		{
			PowerTimer.Cancel();
		}
		PowerTimer.Start(min, "off", once: true);
		DateTime? at = PowerTimer.At;
		if (at.HasValue)
		{
			DateTime valueOrDefault = at.GetValueOrDefault();
			Hub.Island?.ShowActivity("\ue7e8", "#FF9F0A", Loc.T("Выключение в") + " " + valueOrDefault.ToString("HH:mm"), Loc.T("Таймер с телефона"), null, 5.0, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[1] { (Loc.T("Отмена"), delegate
			{
				PowerTimer.Cancel();
				Hub.Island?.ShowActivity("\ue73e", "#30D158", Loc.T("Таймер отменён"), null, null, 2.5, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			}, true) }, startled: false, urgent: true);
		}
	}

	private static void Shot(int no)
	{
		string key = Settings.Current.RemoteKey;
		if (string.IsNullOrEmpty(key) || (_shotTick != 0L && no == _shotNo && Environment.TickCount64 - _shotTick < 1200))
		{
			return;
		}
		_shotTick = Environment.TickCount64;
		_shotNo = no;
		int seq = Interlocked.Increment(ref _shotSeq);
		Bitmap full;
		try
		{
			Rectangle bounds = (((no > 0) ? Array.Find(Screen.AllScreens, (Screen s) => DisplayNo(s) == no) : null) ?? Screen.PrimaryScreen).Bounds;
			full = new Bitmap(bounds.Width, bounds.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
			using Graphics graphics = Graphics.FromImage(full);
			graphics.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size);
		}
		catch (Exception ex)
		{
			Log.Write("remote shot: " + ex.Message);
			WsSend("{\"t\":\"shot\",\"err\":\"locked\"}");
			return;
		}
		Hub.Island?.ShowActivity("\ue7f4", "#0A84FF", Loc.T("Телефон посмотрел экран"), null, null, 6.0, force: true);
		Task.Run(async delegate
		{
			_ = 2;
			try
			{
				using (full)
				{
					if (_shotTier > 0 && Environment.TickCount64 - _shotTierAt > 600000)
					{
						_shotTier--;
						_shotTierAt = Environment.TickCount64;
					}
					for (int tier = _shotTier; tier < ShotTiers.Length; tier++)
					{
						string d = Seal(ShotJpeg(full, tier), key);
						if (seq != Volatile.Read(ref _shotSeq))
						{
							return;
						}
						try
						{
							using CancellationTokenSource cut = new CancellationTokenSource(12000);
							using HttpResponseMessage res = await Http.PostAsync("https://visual-winda-bot.visualwinda.workers.dev/r/shot", Body(new JsonObject
							{
								["k"] = key,
								["d"] = d
							}), cut.Token);
							if (!res.IsSuccessStatusCode)
							{
								Log.Write("remote shot: http " + (int)res.StatusCode);
							}
							else
							{
								if (tier != _shotTier)
								{
									_shotTier = tier;
									_shotTierAt = Environment.TickCount64;
								}
								await WsSend("{\"t\":\"shot\",\"n\":" + no + "}");
							}
							return;
						}
						catch (Exception ex2) when (((ex2 is HttpRequestException || ex2 is OperationCanceledException || ex2 is IOException) ? 1 : 0) != 0)
						{
							Log.Write($"remote shot: {d.Length / 1024} КБ не ушло ({ex2.GetBaseException().Message})");
						}
					}
					if (seq == Volatile.Read(ref _shotSeq))
					{
						await WsSend("{\"t\":\"shot\",\"err\":\"net\"}");
					}
				}
			}
			catch (Exception ex3)
			{
				Log.Write("remote shot: " + ex3.Message);
			}
		});
	}

	private static byte[] ShotJpeg(Bitmap src, int tier = 0)
	{
		int num = Math.Min(ShotTiers[tier].W, src.Width);
		int height = Math.Max(1, (int)Math.Round((double)src.Height * ((double)num / (double)src.Width)));
		Bitmap bmp = new Bitmap(num, height, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
		ImageCodecInfo codec;
		try
		{
			using (Graphics graphics = Graphics.FromImage(bmp))
			{
				graphics.InterpolationMode = InterpolationMode.HighQualityBilinear;
				graphics.DrawImage(src, 0, 0, num, height);
			}
			codec = Array.Find(ImageCodecInfo.GetImageEncoders(), (ImageCodecInfo c) => c.MimeType == "image/jpeg");
			byte[] array = Save(ShotTiers[tier].Q);
			if (array.Length > 1000000)
			{
				array = Save(45L);
			}
			if (array.Length > 1350000)
			{
				array = Save(25L);
			}
			return array;
		}
		finally
		{
			if (bmp != null)
			{
				((IDisposable)bmp).Dispose();
			}
		}
		byte[] Save(long q)
		{
			using MemoryStream memoryStream = new MemoryStream();
			using EncoderParameters encoderParameters = new EncoderParameters(1);
			encoderParameters.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, q);
			bmp.Save(memoryStream, codec, encoderParameters);
			return memoryStream.ToArray();
		}
	}

	private static byte[] E2eKey(string key)
	{
		return SHA256.HashData(Encoding.UTF8.GetBytes("vw-remote-e2e:" + key));
	}

	private static string Seal(byte[] plain, string key)
	{
		return Convert.ToBase64String(SealBytes(plain, key));
	}

	private static byte[] SealBytes(byte[] plain, string key)
	{
		byte[] bytes = RandomNumberGenerator.GetBytes(12);
		byte[] array = new byte[12 + plain.Length + 16];
		using (AesGcm aesGcm = new AesGcm(E2eKey(key), 16))
		{
			aesGcm.Encrypt(bytes, plain, array.AsSpan(12, plain.Length), array.AsSpan(12 + plain.Length, 16));
		}
		bytes.CopyTo(array, 0);
		return array;
	}

	private static string Unseal(string b64)
	{
		try
		{
			string remoteKey = Settings.Current.RemoteKey;
			if (string.IsNullOrEmpty(b64) || string.IsNullOrEmpty(remoteKey))
			{
				return null;
			}
			byte[] array = Convert.FromBase64String(b64);
			if (array.Length < 29)
			{
				return null;
			}
			byte[] array2 = new byte[array.Length - 28];
			using (AesGcm aesGcm = new AesGcm(E2eKey(remoteKey), 16))
			{
				aesGcm.Decrypt(array.AsSpan(0, 12), array.AsSpan(12, array2.Length), array.AsSpan(array.Length - 16, 16), array2);
			}
			return Encoding.UTF8.GetString(array2);
		}
		catch (Exception ex)
		{
			Log.Write("remote text: " + ex.GetType().Name);
			return null;
		}
	}

	private static void Received(string kind, string text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return;
		}
		if (text.Length > 4000)
		{
			text = text.Substring(0, 4000);
		}
		if (kind == "clip")
		{
			Hub.Clipboard?.SetText(text);
			Hub.Island?.ShowActivity("\ue8c8", "#30D158", Loc.T("Текст с телефона в буфере"), Loc.T("Вставить: Ctrl + V"), null, 3.0, force: true);
			return;
		}
		string text2 = text.Trim();
		if (!Uri.TryCreate(text2, UriKind.Absolute, out Uri result) || (result.Scheme != Uri.UriSchemeHttp && result.Scheme != Uri.UriSchemeHttps) || text2.Any(char.IsWhiteSpace))
		{
			Log.Write("remote: link refused");
			Hub.Island?.ShowActivity("\ue783", "#FF9F0A", Loc.T("Ссылку с телефона не открыть"), Loc.T("Подходят только ссылки http и https"), null, 4.0, force: true);
			return;
		}
		try
		{
			Process.Start(new ProcessStartInfo(result.AbsoluteUri)
			{
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			Log.Write("remote open: " + ex.Message);
			return;
		}
		Hub.Island?.ShowActivity("\ue774", "#0A84FF", Loc.T("Открыта ссылка с телефона"), Loc.Raw(result.IdnHost), null, 3.0, force: true);
	}
}
