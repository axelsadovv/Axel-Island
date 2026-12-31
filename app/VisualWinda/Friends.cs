using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.WebSockets;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace VisualWinda;

public static class Friends
{
	public const string Base = "https://visual-winda-bot.visualwinda.workers.dev";

	private static readonly HttpClient Http = UsageStats.Client(TimeSpan.FromSeconds(20L));

	private static readonly HttpMessageInvoker WsInvoker = new HttpMessageInvoker(UsageStats.Handler());

	private static DateTime _offSince;

	private static DateTime _lastIn;

	private static string _lastErr;

	public static string OpenChat;

	private static ClientWebSocket _ws;

	private static CancellationTokenSource _cts;

	private static readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);

	private static int _rq;

	private static readonly Dictionary<int, TaskCompletionSource<JsonObject>> _wait = new Dictionary<int, TaskCompletionSource<JsonObject>>();

	private static string _myGame;

	private static int _myApp;

	private static long _mySince;

	private static DispatcherTimer _gameTimer;

	private static bool _greeted;

	private static string _sentGames;

	private static int _gamesTick;

	private static List<GameRef> _myGamesCache;

	private static DateTime _myGamesAt;

	private static readonly string[] NotGameApps = new string[17]
	{
		"wallpaper", "soundpad", "steamvr", "lossless scaling", "dedicated server", "sdk", "benchmark", "redistributable", "proton", "steam linux",
		"obs studio", "spacewar", "3dmark", "aseprite", "blender", "rpg maker", "voicemod"
	};

	private static readonly string[] NotGameWords = new string[36]
	{
		"snipping", "screenclipping", "screensketch", "ножницы", "набросок", "explorer", "проводник", "applicationframehost", "gamebar", "xbox game bar",
		"sharex", "lightshot", "greenshot", "obs", "nvidia", "overlay", "steamwebhelper", "steam", "chrome", "msedge",
		"firefox", "opera", "yandex", "browser", "discord", "telegram", "visualwinda", "visual winda", "searchhost", "shellexperiencehost",
		"startmenuexperiencehost", "lockapp", "logonui", "taskmgr", "диспетчер задач", "windows"
	};

	private static bool _leaving;

	private static readonly Dictionary<string, ImageSource> _avas = new Dictionary<string, ImageSource>();

	private static readonly HashSet<string> _loading = new HashSet<string>();

	public static string Me => Settings.Current.FriendsLogin ?? "";

	private static bool Stored
	{
		get
		{
			if (!string.IsNullOrEmpty(Settings.Current.FriendsToken))
			{
				return !string.IsNullOrEmpty(Settings.Current.FriendsLogin);
			}
			return false;
		}
	}

	public static bool NeedAgree
	{
		get
		{
			if (Stored && Settings.Current.FriendsToken != "demo")
			{
				return Settings.Current.FriendsAgreeV < 1;
			}
			return false;
		}
	}

	public static bool HasProfile
	{
		get
		{
			if (Stored)
			{
				return !NeedAgree;
			}
			return false;
		}
	}

	public static bool Connected { get; private set; }

	public static bool AuthLost { get; private set; }

	public static double OfflineFor
	{
		get
		{
			if (!Connected && !(_offSince == default(DateTime)))
			{
				return (DateTime.Now - _offSince).TotalSeconds;
			}
			return 0.0;
		}
	}

	public static bool HasState { get; private set; }

	public static bool Invisible { get; private set; }

	public static int MyAva { get; private set; }

	public static List<FriendInfo> List { get; private set; } = new List<FriendInfo>();


	public static List<(string login, int ava)> Incoming { get; private set; } = new List<(string, int)>();


	public static List<(string login, int ava)> Outgoing { get; private set; } = new List<(string, int)>();


	public static int UnreadTotal => List.Sum((FriendInfo f) => f.Unread);

	public static bool Registering { get; private set; }

	public static event Action Changed;

	public static event Action<FriendMsg> Message;

	public static event Action<long> Unsent;

	public static event Action<string> RegisterStep;

	public static async Task<string> Unsend(FriendMsg m)
	{
		if (Settings.Current.FriendsToken == "demo")
		{
			Friends.Unsent?.Invoke(m.Id);
			return null;
		}
		string obj = await Request(new JsonObject
		{
			["t"] = "unsend",
			["id"] = m.Id
		});
		if (obj == null && m.Kind == "file" && m.Mine)
		{
			FriendFiles.Wipe(m.Drop);
		}
		return obj;
	}

	public static void Start()
	{
		if (_gameTimer == null)
		{
			_gameTimer = new DispatcherTimer
			{
				Interval = TimeSpan.FromSeconds(10L)
			};
			_gameTimer.Tick += delegate
			{
				CheckGame();
			};
			_gameTimer.Start();
		}
		if (Stored && (!NeedAgree || _leaving) && _cts == null)
		{
			_cts = new CancellationTokenSource();
			_offSince = DateTime.Now;
			AuthLost = false;
			Loop(_cts.Token);
		}
	}

	private static void Stop()
	{
		_cts?.Cancel();
		_cts = null;
		try
		{
			_ws?.Abort();
		}
		catch
		{
		}
		_ws = null;
		Connected = false;
	}

	private static async Task Loop(CancellationToken ct)
	{
		int fails = 0;
		while (!ct.IsCancellationRequested)
		{
			ClientWebSocket ws = new ClientWebSocket();
			DateTime upAt = DateTime.MaxValue;
			ws.Options.SetRequestHeader("Authorization", "Bearer " + Settings.Current.FriendsToken);
			ws.Options.KeepAliveInterval = TimeSpan.Zero;
			try
			{
				using (CancellationTokenSource c = CancellationTokenSource.CreateLinkedTokenSource(ct))
				{
					c.CancelAfter(20000);
					await ws.ConnectAsync(new Uri("https://visual-winda-bot.visualwinda.workers.dev".Replace("https://", "wss://") + "/f/ws"), WsInvoker, c.Token);
				}
				_ws = ws;
				Connected = true;
				upAt = (_lastIn = DateTime.Now);
				_offSince = default(DateTime);
				AuthLost = false;
				_lastErr = null;
				Ui(delegate
				{
					Friends.Changed?.Invoke();
				});
				if (!Settings.Current.FriendsAgreeSent && !NeedAgree)
				{
					SendAgree();
				}
				SendRaw(StatusJson());
				KeepAlive(ws, ct);
				await Receive(ws, ct);
			}
			catch (Exception ex) when (!ct.IsCancellationRequested)
			{
				AuthLost = ex.Message.Contains("401");
				string message = ex.GetBaseException().Message;
				if (message != _lastErr)
				{
					_lastErr = message;
					Log.Write("friends: нет связи: " + ex.Message + " / " + message);
				}
			}
			catch
			{
			}
			Connected = false;
			_ws = null;
			if (_offSince == default(DateTime))
			{
				_offSince = DateTime.Now;
			}
			if (ws.CloseStatus.GetValueOrDefault() == (WebSocketCloseStatus)4001)
			{
				Ui(Forget);
				break;
			}
			try
			{
				ws.Dispose();
			}
			catch
			{
			}
			Ui(delegate
			{
				Friends.Changed?.Invoke();
			});
			if (ct.IsCancellationRequested)
			{
				break;
			}
			if (upAt != DateTime.MaxValue && (DateTime.Now - upAt).TotalSeconds > 60.0)
			{
				fails = 0;
			}
			fails++;
			int num = (AuthLost ? 300 : (new int[5] { 2, 5, 10, 30, 60 })[Math.Min(fails - 1, 4)]);
			try
			{
				await Task.Delay(TimeSpan.FromSeconds(num), ct);
			}
			catch
			{
				break;
			}
		}
	}

	private static async Task KeepAlive(ClientWebSocket ws, CancellationToken ct)
	{
		while (!ct.IsCancellationRequested && ws.State == WebSocketState.Open)
		{
			try
			{
				await Task.Delay(40000, ct);
			}
			catch
			{
				break;
			}
			DateTime sent = DateTime.Now;
			await SendRaw("ping", ws);
			try
			{
				await Task.Delay(15000, ct);
			}
			catch
			{
				break;
			}
			if (_lastIn < sent && ws.State == WebSocketState.Open)
			{
				Log.Write("friends: связь замерла, подключаюсь заново");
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

	private static async Task Receive(ClientWebSocket ws, CancellationToken ct)
	{
		byte[] buf = new byte[16384];
		MemoryStream ms = new MemoryStream();
		while (ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
		{
			WebSocketReceiveResult webSocketReceiveResult = await ws.ReceiveAsync(buf, ct);
			_lastIn = DateTime.Now;
			if (webSocketReceiveResult.MessageType == WebSocketMessageType.Close)
			{
				break;
			}
			ms.Write(buf, 0, webSocketReceiveResult.Count);
			if (!webSocketReceiveResult.EndOfMessage)
			{
				continue;
			}
			string @string = Encoding.UTF8.GetString(ms.ToArray());
			ms.SetLength(0L);
			if (@string == "pong")
			{
				continue;
			}
			try
			{
				JsonObject o = JsonNode.Parse(@string) as JsonObject;
				if (o != null)
				{
					Ui(delegate
					{
						Handle(o);
					});
				}
			}
			catch (Exception ex)
			{
				Log.Write("friends: " + ex.Message);
			}
		}
	}

	private static void Handle(JsonObject o)
	{
		string text = (string?)o["t"];
		TLog("<- " + text + " " + o.ToJsonString().Substring(0, Math.Min(160, o.ToJsonString().Length)));
		if (text == null)
		{
			return;
		}
		switch (text.Length)
		{
		case 5:
			switch (text[0])
			{
			case 's':
			{
				if (!(text == "state"))
				{
					break;
				}
				JsonObject obj = o["me"] as JsonObject;
				Invisible = ((bool?)obj?["invisible"]).GetValueOrDefault();
				bool? friendsWantInvisible = Settings.Current.FriendsWantInvisible;
				if (friendsWantInvisible.HasValue)
				{
					bool valueOrDefault4 = friendsWantInvisible.GetValueOrDefault();
					if (valueOrDefault4 != Invisible)
					{
						SetInvisible(valueOrDefault4);
					}
					Settings.Current.FriendsWantInvisible = null;
					Settings.SaveQuiet();
				}
				MyAva = ((int?)obj?["ava"]).GetValueOrDefault();
				List = ((o["friends"] as JsonArray) ?? new JsonArray()).OfType<JsonObject>().Select(ParseFriend).ToList();
				Incoming = Pairs(o["inc"]);
				Outgoing = Pairs(o["out"]);
				HasState = true;
				Friends.Changed?.Invoke();
				if (!_greeted)
				{
					_greeted = true;
					GreetMissed();
				}
				break;
			}
			case 'r':
				if (text == "reply")
				{
					int valueOrDefault3 = ((int?)o["rq"]).GetValueOrDefault();
					if (_wait.Remove(valueOrDefault3, out var value3))
					{
						value3.TrySetResult(o);
					}
				}
				break;
			}
			break;
		case 8:
			switch (text[0])
			{
			case 'p':
			{
				if (!(text == "presence"))
				{
					break;
				}
				FriendInfo nf = ParseFriend(o["f"] as JsonObject);
				FriendInfo friendInfo2 = List.FirstOrDefault((FriendInfo f) => Same(f.Login, nf.Login));
				if (friendInfo2 == null)
				{
					break;
				}
				bool num = nf.Game != null && nf.Game != friendInfo2.Game;
				int index = List.IndexOf(friendInfo2);
				nf.Unread = friendInfo2.Unread;
				nf.FF = friendInfo2.FF;
				List[index] = nf;
				Friends.Changed?.Invoke();
				if (!num || !Settings.Current.FriendsGameAlerts)
				{
					break;
				}
				IslandWindow island = Hub.Island;
				if ((island == null || !island.InGame) && !FriendsView.PageNote(nf.Login + " " + Loc.T("играет") + ": " + nf.Game))
				{
					Hub.Island?.ShowActivity("\ue7fc", "#30D158", nf.Login + " играет", nf.Game, delegate
					{
						OpenChat = nf.Login;
						Hub.Island.Expand(Hub.Island.FriendsP);
					}, 4.0, force: true, null, eyes: false, AvatarOf(nf.Login, nf.Ava), round: true);
				}
				break;
			}
			case 'a':
				if (text == "accepted")
				{
					Hub.Island?.ShowActivity("\ue8fa", "#30D158", (string?)o["login"], "теперь ваш друг", delegate
					{
						Hub.Island.Expand(Hub.Island.FriendsP);
					}, 4.0, force: true);
				}
				break;
			}
			break;
		case 6:
			switch (text[0])
			{
			case 'a':
				if (text == "avatar")
				{
					string login = (string?)o["login"];
					int valueOrDefault2 = ((int?)o["v"]).GetValueOrDefault();
					if (Same(login, Me))
					{
						MyAva = valueOrDefault2;
					}
					FriendInfo friendInfo3 = List.FirstOrDefault((FriendInfo x) => Same(x.Login, login));
					if (friendInfo3 != null)
					{
						friendInfo3.Ava = valueOrDefault2;
					}
					Friends.Changed?.Invoke();
				}
				break;
			case 'u':
				if (text == "unsent")
				{
					Friends.Unsent?.Invoke(((long?)o["id"]).GetValueOrDefault());
				}
				break;
			}
			break;
		case 7:
			switch (text[0])
			{
			case 'r':
				if (text == "request")
				{
					string login2 = (string?)o["login"];
					Hub.Island?.ShowActivity("\ue8fa", "#0A84FF", login2, "хочет добавить вас в друзья", OpenMailbox, 8.0, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[2]
					{
						("Принять", delegate
						{
							Request(new JsonObject
							{
								["t"] = "accept",
								["login"] = login2
							});
						}, true),
						("Все заявки", OpenMailbox, false)
					});
				}
				break;
			case 'h':
				if (text == "history")
				{
					int valueOrDefault = ((int?)o["rq"]).GetValueOrDefault();
					if (_wait.Remove(valueOrDefault, out var value2))
					{
						value2.TrySetResult(o);
					}
				}
				break;
			}
			break;
		case 3:
		{
			if (!(text == "msg"))
			{
				break;
			}
			if (o["rq"] != null && _wait.Remove(((int?)o["rq"]).GetValueOrDefault(), out var value))
			{
				value.TrySetResult(new JsonObject { ["ok"] = true });
			}
			FriendMsg i = ParseMsg(o["m"] as JsonObject);
			if (!i.Mine)
			{
				FriendInfo friendInfo = List.FirstOrDefault((FriendInfo x) => Same(x.Login, i.From));
				bool flag = FriendsView.ChatShownFor(i.From) && (SettingsWindow.IsShown || (Hub.Island?.IsActive ?? false));
				if (friendInfo != null && !flag)
				{
					friendInfo.Unread++;
				}
				if (flag)
				{
					MarkRead(i.From);
				}
				if (!flag)
				{
					ShowIncoming(i, friendInfo?.Ava ?? 0);
				}
			}
			Friends.Message?.Invoke(i);
			Friends.Changed?.Invoke();
			break;
		}
		case 4:
			break;
		}
	}

	public static async Task<string> NetCheck()
	{
		StringBuilder sb = new StringBuilder();
		try
		{
			using HttpResponseMessage httpResponseMessage = await Http.GetAsync("https://visual-winda-bot.visualwinda.workers.dev/f/ava/zzz_none");
			sb.AppendLine("http: " + (int)httpResponseMessage.StatusCode);
		}
		catch (Exception ex)
		{
			sb.AppendLine("http: " + ex.Message);
		}
		try
		{
			using ClientWebSocket ws = new ClientWebSocket();
			using CancellationTokenSource c = new CancellationTokenSource(15000);
			await ws.ConnectAsync(new Uri("https://visual-winda-bot.visualwinda.workers.dev".Replace("https://", "wss://") + "/f/ws"), WsInvoker, c.Token);
			sb.AppendLine("ws: подключился");
		}
		catch (Exception ex2)
		{
			sb.AppendLine("ws: " + ex2.Message);
		}
		return sb.ToString();
	}

	public static void OpenMailbox()
	{
		FriendsView.OpenMail = true;
		Hub.Island?.Expand(Hub.Island.FriendsP);
		FriendsView.ConsumeOpenMail();
	}

	private static void GreetMissed()
	{
		int count = Incoming.Count;
		int unreadTotal = UnreadTotal;
		if (count == 0 && unreadTotal == 0)
		{
			return;
		}
		List<string> from = (from f in List
			where f.Unread > 0
			select f.Login).ToList();
		string sub = ((count > 0 && unreadTotal > 0) ? $"Заявки в друзья: {count}, новые сообщения: {unreadTotal}" : ((count <= 0) ? ((from.Count == 1) ? (from[0] + " написал(а) вам") : $"Новые сообщения: {unreadTotal}") : ((count == 1) ? (Incoming[0].login + " хочет добавить вас в друзья") : $"Заявки в друзья: {count}")));
		Action open = ((count > 0) ? new Action(OpenMailbox) : ((Action)delegate
		{
			if (from.Count == 1)
			{
				OpenChat = from[0];
			}
			Hub.Island?.Expand(Hub.Island.FriendsP);
		}));
		DispatcherTimer tm = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(3L)
		};
		tm.Tick += delegate
		{
			tm.Stop();
			Hub.Island?.ShowActivity("\ue8fa", "#0A84FF", "Сообщество", sub, open, 8.0, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[1] { ("Открыть", open, true) });
		};
		tm.Start();
	}

	private static void ShowIncoming(FriendMsg m, int ava)
	{
		IslandWindow isl = Hub.Island;
		if (isl == null || (isl.IsActive && FriendsView.Notice((m.Kind == "file") ? string.Format(Loc.T("{0} прислал файл"), m.From) : ((m.Kind == "invite") ? string.Format(Loc.T("{0} зовёт в {1}"), m.From, string.IsNullOrEmpty(m.Game) ? Loc.T("игру") : m.Game) : Loc.Raw(m.From + ": " + m.Text)))))
		{
			return;
		}
		ImageSource thumb = AvatarOf(m.From, ava);
		if (m.Kind == "file")
		{
			if (!isl.InGame)
			{
				isl.ShowActivity("", "#0A84FF", string.Format(Loc.T((m.Files.Count > 1) ? "{0} прислал файлы" : "{0} прислал файл"), m.From), FriendFiles.Describe(m), delegate
				{
					OpenChat = m.From;
					isl.Expand(isl.FriendsP);
				}, 12.0, force: true, null, eyes: false, thumb, round: true, claude: false, new(string, Action, bool)[2]
				{
					("Сохранить", delegate
					{
						FriendFiles.SaveAndShow(m);
					}, true),
					("Потом", delegate
					{
					}, false)
				});
			}
		}
		else if (m.Kind == "invite")
		{
			string arg = (string.IsNullOrEmpty(m.Game) ? Loc.T("игру") : m.Game);
			isl.ShowActivity("\ue7fc", "#30D158", string.Format(Loc.T("{0} зовёт в {1}"), m.From, arg), (m.App > 0) ? "Нажмите «Иду», и игра откроется сама" : "Нажмите «Иду», чтобы ответить", delegate
			{
				OpenChat = m.From;
				isl.Expand(isl.FriendsP);
			}, 15.0, force: true, null, eyes: false, thumb, round: true, claude: false, new(string, Action, bool)[2]
			{
				("Иду", delegate
				{
					Send(m.From, "Иду \ud83d\udc4d");
					if (m.App > 0)
					{
						ScreenTools.Open("steam://rungameid/" + m.App);
					}
				}, true),
				("Не сейчас", delegate
				{
					Send(m.From, "Сейчас не могу");
				}, false)
			});
		}
		else if (!isl.InGame)
		{
			isl.ShowActivity("\ue8bd", "#0A84FF", m.From, Loc.Raw(m.Text), delegate
			{
				OpenChat = m.From;
				isl.Expand(isl.FriendsP);
			}, 5.0, force: true, null, eyes: false, thumb, round: true, claude: false, new(string, Action, bool)[1] { ("Ответить", delegate
			{
				OpenChat = m.From;
				isl.Expand(isl.FriendsP);
			}, true) });
		}
	}

	public static string CleanLogin(string raw)
	{
		return Regex.Replace((raw ?? "").Replace("\r", "").Replace("\n", "").Trim(), "^(https?://)?(t\\.me|telegram\\.me)/", "", RegexOptions.IgnoreCase).TrimStart('@').Trim();
	}

	public static string CheckLogin(string login, out string hint)
	{
		hint = null;
		if (login.Length == 0)
		{
			return Loc.T("Введите логин");
		}
		char c2 = login.FirstOrDefault(delegate(char c)
		{
			bool flag;
			switch (c)
			{
			case '.':
			case '0':
			case '1':
			case '2':
			case '3':
			case '4':
			case '5':
			case '6':
			case '7':
			case '8':
			case '9':
			case 'A':
			case 'B':
			case 'C':
			case 'D':
			case 'E':
			case 'F':
			case 'G':
			case 'H':
			case 'I':
			case 'J':
			case 'K':
			case 'L':
			case 'M':
			case 'N':
			case 'O':
			case 'P':
			case 'Q':
			case 'R':
			case 'S':
			case 'T':
			case 'U':
			case 'V':
			case 'W':
			case 'X':
			case 'Y':
			case 'Z':
			case '_':
			case 'a':
			case 'b':
			case 'c':
			case 'd':
			case 'e':
			case 'f':
			case 'g':
			case 'h':
			case 'i':
			case 'j':
			case 'k':
			case 'l':
			case 'm':
			case 'n':
			case 'o':
			case 'p':
			case 'q':
			case 'r':
			case 's':
			case 't':
			case 'u':
			case 'v':
			case 'w':
			case 'x':
			case 'y':
			case 'z':
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			return !flag;
		});
		if (c2 != 0)
		{
			hint = Similar(login);
			if (login.Any(delegate(char c)
			{
				switch (c)
				{
				case 'Ё':
				case 'А':
				case 'Б':
				case 'В':
				case 'Г':
				case 'Д':
				case 'Е':
				case 'Ж':
				case 'З':
				case 'И':
				case 'Й':
				case 'К':
				case 'Л':
				case 'М':
				case 'Н':
				case 'О':
				case 'П':
				case 'Р':
				case 'С':
				case 'Т':
				case 'У':
				case 'Ф':
				case 'Х':
				case 'Ц':
				case 'Ч':
				case 'Ш':
				case 'Щ':
				case 'Ъ':
				case 'Ы':
				case 'Ь':
				case 'Э':
				case 'Ю':
				case 'Я':
				case 'а':
				case 'б':
				case 'в':
				case 'г':
				case 'д':
				case 'е':
				case 'ж':
				case 'з':
				case 'и':
				case 'й':
				case 'к':
				case 'л':
				case 'м':
				case 'н':
				case 'о':
				case 'п':
				case 'р':
				case 'с':
				case 'т':
				case 'у':
				case 'ф':
				case 'х':
				case 'ц':
				case 'ч':
				case 'ш':
				case 'щ':
				case 'ъ':
				case 'ы':
				case 'ь':
				case 'э':
				case 'ю':
				case 'я':
				case 'ё':
					return true;
				default:
					return false;
				}
			}))
			{
				return Loc.T("Логин пишется английскими буквами. Переключите раскладку");
			}
			if (c2 == ' ')
			{
				return Loc.T("Без пробелов: вместо них можно поставить _");
			}
			return Loc.T("Этот знак нельзя:") + " " + (char.IsSurrogate(c2) ? Loc.T("эмодзи") : c2.ToString()) + ". " + Loc.T("Подходят английские буквы, цифры, точка и _");
		}
		if (login.Length < 3)
		{
			return Loc.T("Слишком коротко: нужно хотя бы 3 знака");
		}
		if (login.Length > 16)
		{
			hint = login.Substring(0, 16).TrimEnd('_', '.');
			return Loc.T("Слишком длинно: можно до 16 знаков");
		}
		return null;
	}

	private static string Similar(string s)
	{
		string[] array = new string[33]
		{
			"a", "b", "v", "g", "d", "e", "e", "zh", "z", "i",
			"y", "k", "l", "m", "n", "o", "p", "r", "s", "t",
			"u", "f", "h", "c", "ch", "sh", "sch", "", "y", "",
			"e", "yu", "ya"
		};
		StringBuilder stringBuilder = new StringBuilder();
		string text = (s.Contains('@') ? s.Substring(0, s.IndexOf('@')) : s);
		foreach (char c in text)
		{
			int num = "абвгдеёжзийклмнопрстуфхцчшщъыьэюя".IndexOf(char.ToLowerInvariant(c));
			if (num >= 0)
			{
				stringBuilder.Append(array[num]);
				continue;
			}
			bool flag;
			switch (c)
			{
			case '.':
			case '0':
			case '1':
			case '2':
			case '3':
			case '4':
			case '5':
			case '6':
			case '7':
			case '8':
			case '9':
			case 'A':
			case 'B':
			case 'C':
			case 'D':
			case 'E':
			case 'F':
			case 'G':
			case 'H':
			case 'I':
			case 'J':
			case 'K':
			case 'L':
			case 'M':
			case 'N':
			case 'O':
			case 'P':
			case 'Q':
			case 'R':
			case 'S':
			case 'T':
			case 'U':
			case 'V':
			case 'W':
			case 'X':
			case 'Y':
			case 'Z':
			case '_':
			case 'a':
			case 'b':
			case 'c':
			case 'd':
			case 'e':
			case 'f':
			case 'g':
			case 'h':
			case 'i':
			case 'j':
			case 'k':
			case 'l':
			case 'm':
			case 'n':
			case 'o':
			case 'p':
			case 'q':
			case 'r':
			case 's':
			case 't':
			case 'u':
			case 'v':
			case 'w':
			case 'x':
			case 'y':
			case 'z':
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				stringBuilder.Append(c);
			}
			else if ((c == ' ' || c == '-') ? true : false)
			{
				stringBuilder.Append('_');
			}
		}
		string text2 = stringBuilder.ToString().Trim('_');
		if (text2.Length > 16)
		{
			text2 = text2.Substring(0, 16);
		}
		if (text2.Length < 3)
		{
			return null;
		}
		return text2;
	}

	public static Task<string> Register(string login)
	{
		return Register(login, null);
	}

	public static Task<string> SignIn(string login, string code)
	{
		string text = new string((code ?? "").Where(Uri.IsHexDigit).ToArray()).ToLowerInvariant();
		if (text.Length != 48)
		{
			return Task.FromResult(Loc.T("Код скопирован не целиком: в нём 48 знаков"));
		}
		return Register(login, text);
	}

	private static async Task<string> Register(string login, string code)
	{
		if (Registering)
		{
			return Loc.T("Подождите, уже создаю…");
		}
		Registering = true;
		bool signIn = code != null;
		Settings s = Settings.Current;
		string id = login.ToLowerInvariant();
		try
		{
			Settings settings = s;
			if (settings.FriendsPending == null)
			{
				settings.FriendsPending = new Dictionary<string, string>();
			}
			if (code == null && !s.FriendsPending.TryGetValue(id, out code))
			{
				code = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
				if (s.FriendsPending.Count >= 20)
				{
					s.FriendsPending.Remove(s.FriendsPending.Keys.First());
				}
				s.FriendsPending[id] = code;
				Settings.SaveQuiet();
			}
			Stopwatch sw = Stopwatch.StartNew();
			string text = null;
			for (int i = 0; i < 4; i++)
			{
				if (i > 0)
				{
					if (sw.Elapsed.TotalSeconds > 25.0)
					{
						break;
					}
					Step(Loc.T("Сервер не отвечает, пробую ещё раз…"));
					await Task.Delay(1500);
				}
				try
				{
					using CancellationTokenSource one = new CancellationTokenSource(15000);
					using HttpResponseMessage r = await Http.PostAsync("https://visual-winda-bot.visualwinda.workers.dev/f/register", new StringContent(JsonSerializer.Serialize(new
					{
						login = login,
						token = code,
						signin = signIn,
						agree = ((!signIn) ? 1 : 0)
					}), Encoding.UTF8, "application/json"), one.Token);
					string text2 = await r.Content.ReadAsStringAsync();
					JsonObject jsonObject = null;
					try
					{
						jsonObject = JsonNode.Parse(text2) as JsonObject;
					}
					catch
					{
					}
					if (signIn && jsonObject != null && r.StatusCode == HttpStatusCode.InternalServerError)
					{
						return Loc.T("Код не подошёл к этому логину");
					}
					if (jsonObject == null || r.StatusCode >= HttpStatusCode.InternalServerError)
					{
						Log.Write($"friends register: {r.StatusCode} {text2.Substring(0, Math.Min(120, text2.Length))}");
						text = ((text2.Contains("<html", StringComparison.OrdinalIgnoreCase) && r.StatusCode < HttpStatusCode.InternalServerError) ? Loc.T("Вместо сервера ответила чужая страница: похоже, провайдер или антивирус не пускает к нему. Попробуйте другой интернет, например с телефона") : (Loc.T("На сервере сбой, попробуйте через несколько минут. Код:") + " " + (int)r.StatusCode));
						continue;
					}
					string text3 = (string?)jsonObject["token"];
					if (string.IsNullOrEmpty(text3))
					{
						if (r.StatusCode == HttpStatusCode.Conflict && signIn)
						{
							return Loc.T("Код не подошёл к этому логину");
						}
						if (r.StatusCode == HttpStatusCode.Conflict)
						{
							s.FriendsPending.Remove(id);
							Settings.SaveQuiet();
						}
						return Loc.T(((string?)jsonObject["error"]) ?? "Не получилось, попробуйте ещё раз");
					}
					Stop();
					s = Settings.Current;
					s.FriendsLogin = (string?)jsonObject["login"];
					s.FriendsToken = text3;
					s.FriendsPending?.Remove(id);
					s.FriendsAgreeV = 1;
					s.FriendsAgreeSent = !signIn;
					Settings.SaveQuiet();
					Start();
					return null;
				}
				catch (Exception ex)
				{
					text = null;
					Log.Write("friends register: " + ex.GetType().Name + " " + ex.Message + " " + ex.InnerException?.Message);
				}
			}
			return text ?? Loc.T("Не достучались до сервера. Возможно, его не пускает провайдер: попробуйте другой интернет, например с телефона. Логин за вами сохранится");
		}
		catch (Exception ex2)
		{
			Log.Write(ex2);
			return Loc.T("Не получилось, попробуйте ещё раз");
		}
		finally
		{
			Registering = false;
		}
	}

	private static void Step(string text)
	{
		Ui(delegate
		{
			Friends.RegisterStep?.Invoke(text);
		});
	}

	public static async Task<string> Request(JsonObject msg)
	{
		if (App.TestMode && Settings.Current.FriendsToken == "demo")
		{
			return DemoRequest(msg);
		}
		JsonObject jsonObject = await Ask(msg);
		if (jsonObject == null)
		{
			return "Нет связи с сервером";
		}
		return ((bool?)jsonObject["ok"]).GetValueOrDefault() ? null : (((string?)jsonObject["error"]) ?? "Не получилось");
	}

	private static async Task<JsonObject> Ask(JsonObject msg)
	{
		if (_ws == null || !Connected)
		{
			return null;
		}
		int rq = Interlocked.Increment(ref _rq);
		msg["rq"] = rq;
		TaskCompletionSource<JsonObject> tcs = new TaskCompletionSource<JsonObject>(TaskCreationOptions.RunContinuationsAsynchronously);
		_wait[rq] = tcs;
		await SendRaw(msg.ToJsonString());
		Task obj = await Task.WhenAny(tcs.Task, Task.Delay(10000));
		_wait.Remove(rq);
		return (obj == tcs.Task) ? tcs.Task.Result : null;
	}

	public static Task<string> Add(string login)
	{
		return Request(new JsonObject
		{
			["t"] = "add",
			["login"] = login.Trim()
		});
	}

	public static Task<string> Accept(string login)
	{
		return Request(new JsonObject
		{
			["t"] = "accept",
			["login"] = login
		});
	}

	public static Task<string> Decline(string login)
	{
		return Request(new JsonObject
		{
			["t"] = "decline",
			["login"] = login
		});
	}

	public static Task<string> Cancel(string login)
	{
		return Request(new JsonObject
		{
			["t"] = "cancel",
			["login"] = login
		});
	}

	public static Task<string> Remove(string login)
	{
		return Request(new JsonObject
		{
			["t"] = "remove",
			["login"] = login
		});
	}

	public static Task<string> Send(string login, string text)
	{
		return Request(new JsonObject
		{
			["t"] = "send",
			["login"] = login,
			["body"] = text
		});
	}

	public static List<GameRef> MyGames()
	{
		if (_myGamesCache != null && (DateTime.Now - _myGamesAt).TotalMinutes < 5.0)
		{
			return _myGamesCache;
		}
		Dictionary<string, GameRef> all = new Dictionary<string, GameRef>();
		try
		{
			string text = Registry.GetValue("HKEY_CURRENT_USER\\Software\\Valve\\Steam", "SteamPath", null) as string;
			if (!string.IsNullOrEmpty(text))
			{
				List<string> list = new List<string> { Path.Combine(text.Replace('/', '\\'), "steamapps") };
				string path = Path.Combine(list[0], "libraryfolders.vdf");
				if (File.Exists(path))
				{
					foreach (Match item in Regex.Matches(File.ReadAllText(path), "\"path\"\\s+\"([^\"]+)\""))
					{
						list.Add(Path.Combine(item.Groups[1].Value.Replace("\\\\", "\\"), "steamapps"));
					}
				}
				foreach (string item2 in list.Distinct<string>(StringComparer.OrdinalIgnoreCase))
				{
					if (!Directory.Exists(item2))
					{
						continue;
					}
					foreach (string item3 in Directory.EnumerateFiles(item2, "appmanifest_*.acf"))
					{
						try
						{
							string txt = File.ReadAllText(item3);
							int.TryParse(V("appid"), out var result);
							long.TryParse(V("LastPlayed"), out var result2);
							if (result != 228980)
							{
								Put(new GameRef(V("name"), result, result2));
							}
							string V(string k)
							{
								return Regex.Match(txt, "\"" + k + "\"\\s+\"([^\"]*)\"").Groups[1].Value;
							}
						}
						catch
						{
						}
					}
				}
			}
		}
		catch
		{
		}
		try
		{
			InlineArray5<string> buffer = default(InlineArray5<string>);
			buffer[0] = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
			buffer[1] = "Epic";
			buffer[2] = "EpicGamesLauncher";
			buffer[3] = "Data";
			buffer[4] = "Manifests";
			string path2 = Path.Combine(buffer);
			if (Directory.Exists(path2))
			{
				foreach (string item4 in Directory.EnumerateFiles(path2, "*.item"))
				{
					try
					{
						using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(item4));
						Put(new GameRef(jsonDocument.RootElement.TryGetProperty("DisplayName", out var value) ? value.GetString() : null, 0, 0L));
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
		foreach (KeyValuePair<string, long> item5 in Settings.Current.SeenGames ?? new Dictionary<string, long>())
		{
			Put(new GameRef(item5.Key, 0, item5.Value));
		}
		_myGamesCache = (from g in all.Values
			orderby g.Last descending, g.Name
			select g).Take(30).ToList();
		_myGamesAt = DateTime.Now;
		return _myGamesCache;
		void Put(GameRef g)
		{
			if (!(g == null) && !string.IsNullOrWhiteSpace(g.Name) && !NotAGame(g.Name))
			{
				string low = g.Name.ToLowerInvariant();
				if (!NotGameApps.Any((string w) => low.Contains(w)))
				{
					string text2 = Key(g.Name);
					if (text2.Length >= 2 && (!all.TryGetValue(text2, out var value2) || g.Last > value2.Last))
					{
						all[text2] = ((value2 == null || g.App != 0) ? g : g with
						{
							App = value2.App
						});
					}
				}
			}
		}
	}

	public static string Key(string name)
	{
		return new string((name ?? "").ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
	}

	private static void SendGamesIfChanged()
	{
		if (!Connected)
		{
			return;
		}
		_myGamesCache = null;
		JsonArray jsonArray = new JsonArray();
		foreach (GameRef item in MyGames())
		{
			InlineArray3<JsonNode> buffer = default(InlineArray3<JsonNode>);
			buffer[0] = ((item.Name.Length > 40) ? item.Name.Substring(0, 40) : item.Name);
			buffer[1] = item.App;
			buffer[2] = item.Last;
			jsonArray.Add(new JsonArray(buffer));
		}
		string text = new JsonObject
		{
			["t"] = "games",
			["list"] = jsonArray
		}.ToJsonString();
		if (!(text == _sentGames))
		{
			_sentGames = text;
			SendRaw(text);
		}
	}

	public static List<GameRef> InviteChoices(string login)
	{
		List<GameRef> list = MyGames();
		FriendInfo friendInfo = List.FirstOrDefault((FriendInfo x) => Same(x.Login, login));
		List<GameRef> list2 = new List<GameRef>();
		if (friendInfo != null && friendInfo.Games.Count > 0)
		{
			foreach (GameRef g2 in list)
			{
				GameRef gameRef = friendInfo.Games.FirstOrDefault((GameRef x) => (g2.App != 0 && x.App == g2.App) || Key(x.Name) == Key(g2.Name));
				if (gameRef != null)
				{
					list2.Add(g2 with
					{
						App = ((g2.App != 0) ? g2.App : gameRef.App),
						Last = Math.Max(g2.Last, gameRef.Last)
					});
				}
			}
			list2 = list2.OrderByDescending((GameRef g) => g.Last).ToList();
		}
		if (list2.Count == 0)
		{
			list2 = list.Where((GameRef g) => g.Last > 0).Take(6).ToList();
		}
		if (_myGame != null && !NotAGame(_myGame))
		{
			list2.RemoveAll((GameRef g) => Key(g.Name) == Key(_myGame));
			list2.Insert(0, new GameRef(_myGame, _myApp, DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
		}
		return list2.Take(8).ToList();
	}

	public static bool FriendHas(string login, GameRef g)
	{
		return List.FirstOrDefault((FriendInfo x) => Same(x.Login, login))?.Games.Any((GameRef x) => (g.App != 0 && x.App == g.App) || Key(x.Name) == Key(g.Name)) ?? false;
	}

	public static Task<string> Invite(string login, GameRef g)
	{
		JsonObject jsonObject = new JsonObject
		{
			["t"] = "send",
			["login"] = login,
			["kind"] = "invite"
		};
		if (g != null)
		{
			jsonObject["game"] = g.Name;
			jsonObject["app"] = g.App;
		}
		return Request(jsonObject);
	}

	public static Task<string> Invite(string login)
	{
		(string game, int app) tuple = InviteGame();
		string item = tuple.game;
		int item2 = tuple.app;
		JsonObject jsonObject = new JsonObject
		{
			["t"] = "send",
			["login"] = login,
			["kind"] = "invite"
		};
		if (item != null)
		{
			jsonObject["game"] = item;
			jsonObject["app"] = item2;
		}
		return Request(jsonObject);
	}

	public static (string game, int app) InviteGame()
	{
		if (_myGame != null)
		{
			return (game: _myGame, app: _myApp);
		}
		string friendsLastGame = Settings.Current.FriendsLastGame;
		string text = MatchFound.NiceName(friendsLastGame);
		if (text != null)
		{
			return (game: text, app: Settings.Current.FriendsLastApp);
		}
		friendsLastGame = CleanGameName(friendsLastGame);
		if (friendsLastGame != null && !NotAGame(friendsLastGame))
		{
			return (game: friendsLastGame, app: Settings.Current.FriendsLastApp);
		}
		return (game: null, app: 0);
	}

	public static bool NotAGame(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return true;
		}
		string i = name.Trim().ToLowerInvariant();
		return NotGameWords.Any((string w) => i == w || i.StartsWith(w + " ") || i.StartsWith(w + ".") || (i.Contains(w) && w.Length >= 6));
	}

	public static string CleanGameName(string n)
	{
		if (string.IsNullOrWhiteSpace(n))
		{
			return null;
		}
		n = n.Trim();
		if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
		{
			string text = n;
			n = text.Substring(0, text.Length - 4);
		}
		n = Regex.Replace(n, "[-_ ]?(Win64|Win32|x64|x86|DX11|DX12|Vulkan|Shipping|_BE|_EAC|EAC)\\b", "", RegexOptions.IgnoreCase);
		n = Regex.Replace(n, "(?<=\\w)Client$", "");
		n = n.Replace("™", "").Replace("®", "").Replace("(TM)", "")
			.Replace("(R)", "");
		if (!n.Contains(' ') && (n.Contains('-') || n.Contains('_')))
		{
			n = n.Replace('-', ' ').Replace('_', ' ');
		}
		n = Regex.Replace(n, "\\s+", " ").Trim(' ', '-', '_', ':');
		if (n.Length >= 2 && n.Length <= 40)
		{
			return n;
		}
		return null;
	}

	public static async Task<List<FriendMsg>> History(string login)
	{
		if (Settings.Current.FriendsToken == "demo")
		{
			long num = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
			return new List<FriendMsg>
			{
				new FriendMsg
				{
					Id = 1L,
					From = login,
					To = Me,
					Text = "ты дома?",
					At = num - 600000
				},
				new FriendMsg
				{
					Id = 2L,
					From = Me,
					To = login,
					Text = "да, через 10 минут буду",
					At = num - 540000
				},
				new FriendMsg
				{
					Id = 3L,
					From = login,
					To = Me,
					Text = "го катку, ждём только тебя",
					At = num - 60000
				},
				new FriendMsg
				{
					Id = 4L,
					From = login,
					To = Me,
					Kind = "file",
					Drop = "demo",
					Key = "demo",
					Files = new List<(string, long)> { ("клатч эйс.mp4", 48300000L) },
					At = num - 40000,
					Exp = num + 86000000
				},
				new FriendMsg
				{
					Id = 6L,
					From = Me,
					To = login,
					Kind = "file",
					Drop = "demo2",
					Key = "demo",
					Files = new List<(string, long)> { ("скрин катки.png", 1840000L) },
					At = num - 20000,
					Exp = num + 86000000
				}
			};
		}
		JsonObject jsonObject = await Ask(new JsonObject
		{
			["t"] = "history",
			["login"] = login
		});
		if (jsonObject == null)
		{
			return null;
		}
		return ((jsonObject["msgs"] as JsonArray) ?? new JsonArray()).OfType<JsonObject>().Select(ParseMsg).ToList();
	}

	public static void MarkRead(string login)
	{
		FriendInfo friendInfo = List.FirstOrDefault((FriendInfo x) => Same(x.Login, login));
		if (friendInfo != null && friendInfo.Unread > 0)
		{
			friendInfo.Unread = 0;
			Friends.Changed?.Invoke();
		}
		SendRaw(new JsonObject
		{
			["t"] = "read",
			["login"] = login
		}.ToJsonString());
	}

	public static void SetInvisible(bool on)
	{
		Invisible = on;
		if (!Connected)
		{
			Settings.Current.FriendsWantInvisible = on;
			Settings.SaveQuiet();
		}
		SendRaw(new JsonObject
		{
			["t"] = "invisible",
			["on"] = on
		}.ToJsonString());
		Friends.Changed?.Invoke();
	}

	public static async Task<string> DeleteProfile()
	{
		string text = await Request(new JsonObject { ["t"] = "delete" });
		if (text != null)
		{
			return text;
		}
		Forget();
		return null;
	}

	public static void Agree()
	{
		Settings.Current.FriendsAgreeV = 1;
		Settings.Current.FriendsAgreeSent = false;
		Settings.SaveQuiet();
		Reconnect();
	}

	private static async Task SendAgree()
	{
		if (await Request(new JsonObject
		{
			["t"] = "agree",
			["v"] = 1
		}) == null)
		{
			Settings.Current.FriendsAgreeSent = true;
			Settings.SaveQuiet();
		}
	}

	public static async Task<string> DeleteWithoutAgree()
	{
		_leaving = true;
		try
		{
			Start();
			for (int i = 0; i < 100; i++)
			{
				if (Connected)
				{
					break;
				}
				await Task.Delay(150);
			}
			return await DeleteProfile();
		}
		finally
		{
			_leaving = false;
			if (NeedAgree)
			{
				Stop();
			}
		}
	}

	private static void Forget()
	{
		Stop();
		Settings.Current.FriendsToken = "";
		Settings.Current.FriendsLogin = "";
		Settings.Current.FriendsAgreeV = 0;
		Settings.Current.FriendsAgreeSent = false;
		Settings.SaveQuiet();
		List = new List<FriendInfo>();
		Incoming = new List<(string, int)>();
		Outgoing = new List<(string, int)>();
		MyAva = 0;
		HasState = false;
		AuthLost = false;
		_avas.Clear();
		_loading.Clear();
		Friends.Changed?.Invoke();
	}

	public static void SignOut()
	{
		Forget();
	}

	public static void Reconnect()
	{
		Stop();
		Start();
		Friends.Changed?.Invoke();
	}

	private static async Task SendRaw(string s, ClientWebSocket ws = null)
	{
		if (ws == null)
		{
			ws = _ws;
		}
		if (ws == null || ws.State != WebSocketState.Open)
		{
			return;
		}
		await _sendLock.WaitAsync();
		try
		{
			await ws.SendAsync(Encoding.UTF8.GetBytes(s), WebSocketMessageType.Text, endOfMessage: true, CancellationToken.None);
		}
		catch
		{
		}
		finally
		{
			_sendLock.Release();
		}
	}

	private static void CheckGame()
	{
		if (!HasProfile)
		{
			return;
		}
		string text = null;
		int num = 0;
		if (Settings.Current.FriendsShareGame)
		{
			try
			{
				num = ((Registry.GetValue("HKEY_CURRENT_USER\\Software\\Valve\\Steam", "RunningAppID", 0) is int num2) ? num2 : 0);
				if (num > 0)
				{
					text = SteamWatch.AppName(num);
				}
			}
			catch
			{
			}
			if (text == null)
			{
				IslandWindow island = Hub.Island;
				if (island != null && island.InGame)
				{
					text = Hub.Island.GameTitle();
				}
			}
			if (text == null)
			{
				num = 0;
			}
			if (text == null && _myGame != null && _myApp == 0)
			{
				IslandWindow island2 = Hub.Island;
				if (island2 != null && island2.GameRunning)
				{
					text = _myGame;
				}
			}
		}
		if (!(text == _myGame))
		{
			_myGame = text;
			_myApp = num;
			_mySince = ((text != null) ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : 0);
			if (text != null)
			{
				Settings.Current.FriendsLastGame = text;
				Settings.Current.FriendsLastApp = num;
				Settings.SaveQuiet();
			}
			SendRaw(StatusJson());
		}
	}

	private static string StatusJson()
	{
		return new JsonObject
		{
			["t"] = "status",
			["game"] = _myGame,
			["app"] = _myApp,
			["since"] = _mySince
		}.ToJsonString();
	}

	public static ImageSource AvatarOf(string login, int v)
	{
		if (string.IsNullOrEmpty(login) || v <= 0)
		{
			return null;
		}
		string text = login.ToLowerInvariant() + "|" + v;
		if (_avas.TryGetValue(text, out var value))
		{
			return value;
		}
		if (_loading.Add(text))
		{
			LoadAvatar(login, v, text);
		}
		return null;
	}

	private static async Task LoadAvatar(string login, int v, string key)
	{
		try
		{
			byte[] bytes = await Http.GetByteArrayAsync("https://visual-winda-bot.visualwinda.workers.dev/f/ava/" + Uri.EscapeDataString(login.ToLowerInvariant()) + "?v=" + v);
			Ui(delegate
			{
				try
				{
					BitmapImage bitmapImage = new BitmapImage();
					bitmapImage.BeginInit();
					bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
					bitmapImage.StreamSource = new MemoryStream(bytes);
					bitmapImage.EndInit();
					bitmapImage.Freeze();
					_avas[key] = bitmapImage;
					Friends.Changed?.Invoke();
				}
				catch
				{
				}
			});
		}
		catch
		{
		}
	}

	public static async Task<string> UploadAvatar(string path)
	{
		byte[] array;
		try
		{
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
			bitmapImage.UriSource = new Uri(path);
			bitmapImage.DecodePixelWidth = 0;
			bitmapImage.EndInit();
			int num = Math.Min(bitmapImage.PixelWidth, bitmapImage.PixelHeight);
			TransformedBitmap source = new TransformedBitmap(new CroppedBitmap(bitmapImage, new Int32Rect((bitmapImage.PixelWidth - num) / 2, (bitmapImage.PixelHeight - num) / 2, num, num)), new ScaleTransform(160.0 / (double)num, 160.0 / (double)num));
			array = null;
			int[] array2 = new int[4] { 88, 75, 60, 45 };
			foreach (int qualityLevel in array2)
			{
				JpegBitmapEncoder jpegBitmapEncoder = new JpegBitmapEncoder
				{
					QualityLevel = qualityLevel
				};
				jpegBitmapEncoder.Frames.Add(BitmapFrame.Create(source));
				using MemoryStream memoryStream = new MemoryStream();
				jpegBitmapEncoder.Save(memoryStream);
				array = memoryStream.ToArray();
				if (array.Length < 70000)
				{
					break;
				}
			}
		}
		catch
		{
			return "Не получилось открыть картинку";
		}
		return await PostAvatar(array);
	}

	public static Task<string> RemoveAvatar()
	{
		return PostAvatar(Array.Empty<byte>());
	}

	private static async Task<string> PostAvatar(byte[] data)
	{
		_ = 1;
		try
		{
			using HttpRequestMessage rq = new HttpRequestMessage(HttpMethod.Post, "https://visual-winda-bot.visualwinda.workers.dev/f/ava")
			{
				Content = new ByteArrayContent(data)
			};
			rq.Headers.TryAddWithoutValidation("Authorization", "Bearer " + Settings.Current.FriendsToken);
			HttpResponseMessage r = await Http.SendAsync(rq);
			JsonObject jsonObject = JsonNode.Parse(await r.Content.ReadAsStringAsync()) as JsonObject;
			if (!r.IsSuccessStatusCode)
			{
				return ((string?)jsonObject?["error"]) ?? "Не получилось";
			}
			MyAva = ((int?)jsonObject?["v"]) ?? MyAva;
			Ui(delegate
			{
				Friends.Changed?.Invoke();
			});
			return null;
		}
		catch
		{
			return "Нет связи с сервером";
		}
	}

	public static void DebugDemo()
	{
		Settings.Current.FriendsLogin = ((Environment.GetEnvironmentVariable("VW_DEMO_VIDEO") != null) ? "Ты" : "Ankrivt");
		Settings.Current.FriendsToken = "demo";
		_cts = new CancellationTokenSource();
		Connected = true;
		long num = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
		List = new List<FriendInfo>
		{
			new FriendInfo
			{
				Login = "Dimon",
				Online = true,
				Game = "Counter-Strike 2",
				App = 730,
				Since = num - 2460000,
				Unread = 2,
				Games = (from g in MyGames().Skip(1).Take(3)
					select g with
					{
						Last = g.Last - 3600
					}).Append(new GameRef("Rust", 252490, 1L)).ToList()
			},
			new FriendInfo
			{
				Login = "Sasha_K",
				Online = true,
				Game = "Dota 2",
				App = 570,
				Since = num - 720000
			},
			new FriendInfo
			{
				Login = "lera",
				Online = true
			},
			new FriendInfo
			{
				Login = "Bublik",
				Online = true
			},
			new FriendInfo
			{
				Login = "Vova228",
				Online = false,
				Seen = num - 10800000
			},
			new FriendInfo
			{
				Login = "nastya.m",
				Online = false,
				Seen = num - 93600000
			},
			new FriendInfo
			{
				Login = "Kirill",
				Online = false,
				Seen = num - 3000000
			}
		};
		Incoming = new List<(string, int)> { ("Max_Pro", 0) };
		Outgoing = new List<(string, int)> { ("timur", 0) };
		HasState = true;
		if (Environment.GetEnvironmentVariable("VW_OPENMAIL") != null)
		{
			FriendsView.OpenMail = true;
		}
		Settings.Current.FriendsLastGame = "Counter-Strike 2";
		Settings.Current.FriendsLastApp = 730;
		bool flag = Environment.GetEnvironmentVariable("VW_DEMO_FEW") != null;
		if (flag)
		{
			long num2 = num / 1000;
			_myGamesCache = new List<GameRef>
			{
				new GameRef("Counter-Strike 2", 730, num2),
				new GameRef("Dota 2", 570, num2 - 3600),
				new GameRef("Rust", 252490, num2 - 7200)
			};
			_myGamesAt = DateTime.Now.AddDays(1.0);
			List = List.Take(3).ToList();
			List[0].Games = _myGamesCache.ToList();
			Incoming = new List<(string, int)>();
			Outgoing = new List<(string, int)>();
		}
		DispatcherTimer t = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(6L)
		};
		t.Tick += delegate
		{
			t.Stop();
			List = List.Append(new FriendInfo
			{
				Login = "Max_Pro",
				Online = true
			}).ToList();
			Incoming = new List<(string, int)>();
			Friends.Changed?.Invoke();
		};
		if (Environment.GetEnvironmentVariable("VW_DEMO_VIDEO") != null)
		{
			long num3 = num / 1000;
			_myGamesCache = new List<GameRef>
			{
				new GameRef("Counter-Strike 2", 730, num3),
				new GameRef("Dota 2", 570, num3 - 3600)
			};
			_myGamesAt = DateTime.Now.AddDays(1.0);
			List = new List<FriendInfo>
			{
				new FriendInfo
				{
					Login = "Dimon",
					Online = true,
					Game = "Counter-Strike 2",
					App = 730,
					Since = num - 2460000,
					Unread = 1
				},
				new FriendInfo
				{
					Login = "Lera",
					Online = true,
					Game = "Dota 2",
					App = 570,
					Since = num - 720000
				}
			};
			Incoming = new List<(string, int)>();
			Outgoing = new List<(string, int)>();
			Friends.Changed?.Invoke();
		}
		else
		{
			if (Environment.GetEnvironmentVariable("VW_KEEPINC") == null && !flag)
			{
				t.Start();
			}
			DispatcherTimer t2 = new DispatcherTimer
			{
				Interval = TimeSpan.FromSeconds(3L)
			};
			t2.Tick += delegate
			{
				t2.Stop();
				Outgoing = Outgoing.Append(("Lexa_K", 0)).ToList();
				Friends.Changed?.Invoke();
			};
			t2.Start();
		}
	}

	private static string DemoRequest(JsonObject msg)
	{
		string text = (string?)msg["t"];
		string login = ((string?)msg["login"]) ?? "";
		long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
		if (text == "add" && login.Length > 0)
		{
			Outgoing = Outgoing.Append((login, 0)).ToList();
			Friends.Changed?.Invoke();
			Task.Delay(2600).ContinueWith(delegate
			{
				Ui(delegate
				{
					Outgoing = Outgoing.Where(((string login, int ava) o) => !Same(o.login, login)).ToList();
					List = List.Append(new FriendInfo
					{
						Login = login,
						Online = true
					}).ToList();
					Friends.Changed?.Invoke();
				});
			});
		}
		else if (text == "send")
		{
			Friends.Message?.Invoke(new FriendMsg
			{
				From = Me,
				To = login,
				Text = (string?)msg["body"],
				At = now
			});
			string reply = Environment.GetEnvironmentVariable("VW_DEMO_REPLY") ?? "го, жду в лобби";
			Task.Delay(1600).ContinueWith(delegate
			{
				Ui(delegate
				{
					Friends.Message?.Invoke(new FriendMsg
					{
						From = login,
						To = Me,
						Text = reply,
						At = now + 1600
					});
				});
			});
		}
		return null;
	}

	public static async Task DebugReal()
	{
		string login = "vwt_i" + Guid.NewGuid().ToString("N").Substring(0, 6);
		string text = login;
		TLog("register " + text + ": " + ((await Register(login)) ?? "ok"));
		for (int i = 0; i < 30; i++)
		{
			if (Connected)
			{
				break;
			}
			await Task.Delay(500);
		}
		TLog("connected " + Connected);
		string add = Environment.GetEnvironmentVariable("VW_FRIEND_ADD");
		if (!string.IsNullOrEmpty(add))
		{
			text = add;
			TLog("add " + text + ": " + ((await Add(add)) ?? "ok"));
		}
		await Task.Delay(30000);
		TLog("send: " + ((await Send(add ?? login, "привет из острова")) ?? "ok"));
		TLog("invite: " + ((await Invite(add ?? login)) ?? "ok"));
		await Task.Delay(4000);
		TLog("delete: " + ((await DeleteProfile()) ?? "ok"));
	}

	private static void TLog(string s)
	{
		if (!App.TestMode)
		{
			return;
		}
		try
		{
			File.AppendAllText(Path.Combine(Path.GetTempPath(), "vw_friends.txt"), DateTime.Now.ToString("HH:mm:ss ") + s + Environment.NewLine);
		}
		catch
		{
		}
	}

	private static FriendInfo ParseFriend(JsonObject f)
	{
		if (f != null)
		{
			return new FriendInfo
			{
				Login = (((string?)f["login"]) ?? ""),
				Ava = ((int?)f["ava"]).GetValueOrDefault(),
				Online = ((bool?)f["online"]).GetValueOrDefault(),
				Game = (string?)f["game"],
				App = ((int?)f["app"]).GetValueOrDefault(),
				Since = ((long?)f["since"]).GetValueOrDefault(),
				Seen = ((long?)f["seen"]).GetValueOrDefault(),
				Unread = ((int?)f["unread"]).GetValueOrDefault(),
				FF = Pairs(f["ff"]),
				Games = (from g in (from g in ((f["games"] as JsonArray) ?? new JsonArray()).OfType<JsonArray>()
						where g.Count >= 3
						select g).Select(delegate(JsonArray g)
					{
						try
						{
							return new GameRef(((string?)g[0]) ?? "", ((int?)g[1]).GetValueOrDefault(), ((long?)g[2]).GetValueOrDefault());
						}
						catch
						{
							return (GameRef)null;
						}
					})
					where g != null && g.Name != ""
					select g).ToList()
			};
		}
		return new FriendInfo();
	}

	private static FriendMsg ParseMsg(JsonObject m)
	{
		if (m != null)
		{
			return new FriendMsg
			{
				Id = ((long?)m["id"]).GetValueOrDefault(),
				From = (((string?)m["from"]) ?? ""),
				To = (((string?)m["to"]) ?? ""),
				Kind = (((string?)m["kind"]) ?? "msg"),
				Text = (string?)m["text"],
				Game = (string?)m["game"],
				App = ((int?)m["app"]).GetValueOrDefault(),
				At = ((long?)m["at"]).GetValueOrDefault(),
				Drop = (string?)m["drop"],
				Key = (string?)m["key"],
				Exp = ((long?)m["exp"]).GetValueOrDefault(),
				Files = (from x in ((m["files"] as JsonArray) ?? new JsonArray()).OfType<JsonObject>()
					select (((string?)x["name"]) ?? "файл", ((long?)x["size"]).GetValueOrDefault())).ToList()
			};
		}
		return new FriendMsg();
	}

	private static List<(string, int)> Pairs(JsonNode n)
	{
		return (from x in ((n as JsonArray) ?? new JsonArray()).OfType<JsonObject>()
			select (((string?)x["login"]) ?? "", ((int?)x["ava"]).GetValueOrDefault())).ToList();
	}

	public static bool Same(string a, string b)
	{
		return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
	}

	private static void Ui(Action a)
	{
		Dispatcher dispatcher = Application.Current?.Dispatcher;
		if (dispatcher != null)
		{
			if (dispatcher.CheckAccess())
			{
				a();
			}
			else
			{
				dispatcher.BeginInvoke(a);
			}
		}
	}

	public static string Ago(long ms)
	{
		if (ms <= 0)
		{
			return "";
		}
		TimeSpan timeSpan = DateTimeOffset.UtcNow - DateTimeOffset.FromUnixTimeMilliseconds(ms);
		if (timeSpan.TotalMinutes < 1.0)
		{
			return "только что";
		}
		if (timeSpan.TotalMinutes < 60.0)
		{
			return (int)timeSpan.TotalMinutes + " мин";
		}
		if (timeSpan.TotalHours < 24.0)
		{
			return (int)timeSpan.TotalHours + " ч";
		}
		return (int)timeSpan.TotalDays + " дн";
	}
}
