using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;

namespace VisualWinda;

public static class Pro
{
	public sealed class Pass
	{
		public string Raw;

		public string D;

		public string Plan = "none";

		public string Mode = "enforce";

		public bool Pro;

		public long Until = -1L;

		public long Gift;

		public long Now;

		public long Exp;

		public long Launch;
	}

	public sealed record PromoInfo(string Code, int Off, int[] Rub, int[] Old, long From, long To, long Start, long Till);

	public const string PublicKey = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAE2n2iG7cJdjSfp11MuNZB194L6ve3sYT6yFDaQgMwQ6i5T015C3G+rA7FIFindtdU90lQVRTp41rqj2xCDFHtZg==";

	public const string Bot = "HelperWindaCHat_bot";

	private static readonly bool ForceLite = LiteBuild("true");

	private static readonly bool BuyTest = LiteBuild("buy");

	public static readonly long DefaultLaunchMs = new DateTimeOffset(2026, 12, 25, 0, 0, 0, TimeSpan.FromHours(3)).ToUnixTimeMilliseconds();

	public static readonly long GiftStartMs = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.FromHours(3)).ToUnixTimeMilliseconds();

	public static readonly long GiftEndMs = new DateTimeOffset(2027, 1, 7, 0, 0, 0, TimeSpan.FromHours(3)).ToUnixTimeMilliseconds();

	private const int IdleHours = 1;

	private const int FastSec = 3;

	private const int SlowWatchSec = 30;

	private const int FastMinutes = 15;

	private const int WatchMinutes = 60;

	private static readonly int[] FailMinutes = new int[5] { 1, 2, 5, 10, 30 };

	private static readonly HttpClient Http = UsageStats.Client(TimeSpan.FromSeconds(40L));

	private static readonly object Gate = new object();

	private static Pass _pass;

	private static long _passTick;

	private static long _seenMs;

	private static bool _loaded;

	private static bool _lastHas;

	private static long _fastUntil;

	private static long _watchStart;

	private static long _lastAttemptTick;

	private static long _lastAttemptMs = long.MinValue;

	private static int _fails;

	private static CancellationTokenSource _cts;

	private static readonly SemaphoreSlim _wake = new SemaphoreSlim(0, 1);

	private static string _mh;

	private static volatile bool _mhRead;

	public static readonly HashSet<string> FreeThemes = new HashSet<string> { "midnight", "graphite", "light" };

	private static string _filePassDevice;

	private static bool _fileBeforeLaunch;

	private static Timer _clock;

	private static bool? _lastLaunched;

	private static int _laterPending;

	private static readonly long Jitter = Random.Shared.Next(0, 60000);

	private static readonly SemaphoreSlim _one = new SemaphoreSlim(1, 1);

	private static string _lastError;

	private static HashSet<string> _noticed;

	public static bool Launched
	{
		get
		{
			if (!ForceLite && !BuyTest)
			{
				return NowMs() >= LaunchMs;
			}
			return true;
		}
	}

	public static long LaunchMs
	{
		get
		{
			Pass pass = _pass;
			long num = LaunchOf(pass);
			if (pass == null || num <= DefaultLaunchMs)
			{
				return num;
			}
			long num2 = NowMs();
			if (num <= num2 || pass.Exp > num2)
			{
				return num;
			}
			return DefaultLaunchMs;
		}
	}

	private static string FilePath => Path.Combine(Settings.Dir, "pro.txt");

	public static DateTime? LastOk { get; private set; }

	public static bool Failing { get; private set; }

	public static bool Watching => Environment.TickCount64 < _fastUntil;

	public static string Device
	{
		get
		{
			Settings current = Settings.Current;
			if (IsDevice(current.ProDevice) && SameMachine(current.ProDeviceMachine))
			{
				RememberMachine(current);
				return current.ProDevice;
			}
			lock (Gate)
			{
				if (IsDevice(current.ProDevice) && SameMachine(current.ProDeviceMachine))
				{
					RememberMachine(current);
					return current.ProDevice;
				}
				EnsureLoaded();
				bool num = IsDevice(current.ProDevice);
				current.ProDevice = (IsDevice(_filePassDevice) ? _filePassDevice : RandomNumberGenerator.GetHexString(32, lowercase: true));
				current.ProDeviceMachine = MachineHash ?? "";
				Settings.SaveQuiet();
				if (_pass != null && _pass.D != current.ProDevice)
				{
					_pass = null;
					_passTick = 0L;
					_lastHas = HasNoLoad();
				}
				Log.Write(num ? "pro: settings from another computer, new device" : "pro: device ready");
				return current.ProDevice;
			}
		}
	}

	private static string MachineHash
	{
		get
		{
			if (_mhRead)
			{
				return _mh;
			}
			try
			{
				using RegistryKey registryKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
				using RegistryKey registryKey2 = registryKey.OpenSubKey("SOFTWARE\\Microsoft\\Cryptography");
				if (registryKey2?.GetValue("MachineGuid") is string text && text.Trim().Length > 0)
				{
					_mh = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("visualwinda-pro:" + text.Trim().ToLowerInvariant()))).Substring(0, 24).ToLowerInvariant();
				}
			}
			catch (Exception ex)
			{
				Log.Write("pro machine: " + ex.Message);
			}
			_mhRead = true;
			return _mh;
		}
	}

	public static string BuyUrl => $"https://t.me/{"HelperWindaCHat_bot"}?start={((PromoOn != null) ? "ny_" : "pro_")}{Device}";

	public static bool Has
	{
		get
		{
			if (ForceLite)
			{
				return false;
			}
			EnsureLoaded();
			return HasNoLoad();
		}
	}

	private static Pass Live
	{
		get
		{
			EnsureLoaded();
			Pass pass = _pass;
			if (pass == null || pass.Exp <= NowMs())
			{
				return null;
			}
			return pass;
		}
	}

	public static string Plan => Live?.Plan ?? "";

	public static bool Forever
	{
		get
		{
			Pass live = Live;
			if (live != null && live.Pro)
			{
				if (!(live.Plan == "forever"))
				{
					if (live.Until == 0L && live.Plan != "gift")
					{
						return live.Plan != "open";
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	public static DateTime? Until
	{
		get
		{
			Pass live = Live;
			if (live == null || !live.Pro)
			{
				return null;
			}
			long num = ((live.Plan == "gift" && live.Gift > 0) ? live.Gift : live.Until);
			if (num <= 0)
			{
				return null;
			}
			return DateTimeOffset.FromUnixTimeMilliseconds(num).LocalDateTime;
		}
	}

	public static bool Unconfirmed
	{
		get
		{
			if (Has)
			{
				return false;
			}
			Pass pass = _pass;
			bool flag = pass?.Pro ?? false;
			if (flag)
			{
				string plan = pass.Plan;
				bool flag2 = ((plan == "open" || plan == "gift") ? true : false);
				flag = !flag2;
			}
			if (flag && pass.Exp <= NowMs())
			{
				if (!Failing)
				{
					return !LastOk.HasValue;
				}
				return true;
			}
			return false;
		}
	}

	public static string StatusText
	{
		get
		{
			if (Unconfirmed)
			{
				return Loc.T("Pro не подтверждён: нет связи с сервером");
			}
			if (!Has)
			{
				return "Lite";
			}
			Pass live = Live;
			if (live == null || live.Plan == "open")
			{
				return Loc.T("Pro открыт для всех");
			}
			if (Forever)
			{
				return Loc.T("Pro навсегда");
			}
			DateTime? until = Until;
			if (live.Plan == "gift")
			{
				if (until.HasValue)
				{
					DateTime valueOrDefault = until.GetValueOrDefault();
					return string.Format(Loc.T("Подарок до {0}"), DateText(valueOrDefault));
				}
				return Loc.T("Pro в подарок");
			}
			if (until.HasValue)
			{
				DateTime valueOrDefault2 = until.GetValueOrDefault();
				return string.Format(Loc.T("Pro до {0}"), DateText(valueOrDefault2));
			}
			return "Pro";
		}
	}

	public static bool Paid
	{
		get
		{
			Pass live = default(Pass);
			int num;
			if (Has)
			{
				live = Live;
				num = ((live != null) ? 1 : 0);
			}
			else
			{
				num = 0;
			}
			bool flag = (byte)num != 0;
			if (flag)
			{
				bool flag2;
				switch (live.Plan)
				{
				case "open":
				case "gift":
				case "none":
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				flag = !flag2;
			}
			return flag;
		}
	}

	public static int[] Prices { get; private set; } = new int[3] { 199, 449, 599 };


	public static int[] OldPrices { get; private set; }

	public static string SaleEnd { get; private set; } = "";


	public static PromoInfo Promo { get; private set; }

	public static PromoInfo PromoOn
	{
		get
		{
			PromoInfo promo = Promo;
			if ((object)promo == null || WallNow < promo.Start || WallNow > promo.Till || Now < promo.From || Now >= promo.To)
			{
				return null;
			}
			return promo;
		}
	}

	public static long Now => NowMs();

	public static string PromoUrl => "https://t.me/HelperWindaCHat_bot?start=" + Promo?.Code.ToLowerInvariant();

	public static int[] PricesNow => PromoOn?.Rub ?? Prices;

	public static int[] OldNow => PromoOn?.Old ?? OldPrices;

	public static long WallNow => (long)(DateTime.Now - DateTime.UnixEpoch).TotalMilliseconds;

	private static string PromoKey => "promo-" + Promo?.Code;

	public static string IslandColor
	{
		get
		{
			if (!Has)
			{
				return "";
			}
			return Settings.Current.IslandColor ?? "";
		}
	}

	public static string TextColor
	{
		get
		{
			if (!Has)
			{
				return "";
			}
			return Settings.Current.TextColor ?? "";
		}
	}

	public static bool LiquidGlass
	{
		get
		{
			if (Settings.Current.LiquidGlass)
			{
				return Has;
			}
			return false;
		}
	}

	public static string GameMode
	{
		get
		{
			if (!Has)
			{
				return "hide";
			}
			return Settings.Current.GameMode;
		}
	}

	public static bool KeysInGame
	{
		get
		{
			if (Settings.Current.KeysInGame)
			{
				return Has;
			}
			return false;
		}
	}

	public static bool PetWalk
	{
		get
		{
			if (Settings.Current.PetWalk)
			{
				return Has;
			}
			return false;
		}
	}

	public static string PerchPet
	{
		get
		{
			if (!Has)
			{
				return "none";
			}
			return Settings.Current.PerchPet ?? "none";
		}
	}

	public static bool MatchStatsOn
	{
		get
		{
			if (Settings.Current.MatchStats)
			{
				return Has;
			}
			return false;
		}
	}

	public static bool PingInGameOn
	{
		get
		{
			if (Settings.Current.PingInGame)
			{
				return Has;
			}
			return false;
		}
	}

	public static bool PingAlertsOn
	{
		get
		{
			if (Settings.Current.PingAlerts)
			{
				return Has;
			}
			return false;
		}
	}

	public static bool MatchFoundOn
	{
		get
		{
			if (Settings.Current.MatchFoundAlert)
			{
				return Has;
			}
			return false;
		}
	}

	public static bool SteamDownloadsOn
	{
		get
		{
			if (Settings.Current.SteamDownloads)
			{
				return Has;
			}
			return false;
		}
	}

	public static bool AutoLayoutOn
	{
		get
		{
			if (Settings.Current.AutoLayout)
			{
				return Has;
			}
			return false;
		}
	}

	public static bool ScreenshotEditorOn
	{
		get
		{
			if (Settings.Current.ScreenshotEditor)
			{
				return Has;
			}
			return false;
		}
	}

	public static bool ThemeWallsOn
	{
		get
		{
			if (Settings.Current.WallMode == "theme")
			{
				return Has;
			}
			return false;
		}
	}

	private static string NoticePath => Path.Combine(Settings.Dir, "pro-notice.txt");

	public static event Action Changed;

	public static event Action HasChanged;

	public static event Action LaunchedChanged;

	public static event Action Bought;

	public static event Action PricesChanged;

	private static bool LiteBuild(string kind)
	{
		return typeof(Pro).Assembly.GetCustomAttributes(typeof(AssemblyMetadataAttribute), inherit: false).Any((object a) => ((AssemblyMetadataAttribute)a).Key == "ForceLite" && ((AssemblyMetadataAttribute)a).Value == kind);
	}

	private static long LaunchOf(Pass p)
	{
		if (p == null || p.Launch <= 0)
		{
			return DefaultLaunchMs;
		}
		return p.Launch;
	}

	private static void RememberMachine(Settings s)
	{
		string machineHash = MachineHash;
		if (machineHash != null && s.ProDeviceMachine != machineHash)
		{
			s.ProDeviceMachine = machineHash;
			Settings.SaveQuiet();
		}
	}

	private static bool SameMachine(string h)
	{
		if (!string.IsNullOrEmpty(h) && MachineHash != null)
		{
			return h == MachineHash;
		}
		return true;
	}

	private static bool IsDevice(string d)
	{
		if (d == null || d.Length != 32)
		{
			return false;
		}
		foreach (char c in d)
		{
			if ((c < '0' || c > '9') && (c < 'a' || c > 'f'))
			{
				return false;
			}
		}
		return true;
	}

	private static string DateText(DateTime d)
	{
		return d.ToString("dd.MM.yyyy");
	}

	public static bool Require(string feature = null)
	{
		if (Has)
		{
			return true;
		}
		if (Environment.TickCount64 - _lastAttemptTick > 120000)
		{
			Wake();
		}
		Ui(delegate
		{
			Hub.Island?.ShowActivity("\ue72e", "#FF9F0A", "Это в Pro", string.IsNullOrEmpty(feature) ? "Visual Winda Pro" : feature, OpenSettings, 6.0, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[1] { (Loc.T("Купить"), OpenSettings, true) });
		});
		return false;
	}

	public static void Buy()
	{
		try
		{
			Process.Start(new ProcessStartInfo(BuyUrl)
			{
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			Log.Write("pro buy: " + ex.Message);
		}
		StartBuyWatch();
	}

	private static void OpenSettings()
	{
		Hub.Island?.OpenSettings("pro");
	}

	private static async Task<JsonNode> Ask(string path, JsonObject body = null)
	{
		HttpResponseMessage httpResponseMessage = ((body != null) ? (await Http.PostAsync("https://visual-winda-bot.visualwinda.workers.dev" + path, new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"))) : (await Http.GetAsync("https://visual-winda-bot.visualwinda.workers.dev" + path)));
		using HttpResponseMessage r = httpResponseMessage;
		return JsonNode.Parse(await r.Content.ReadAsStringAsync());
	}

	private static int[] Three(JsonNode n)
	{
		if (!(n is JsonArray { Count: 3 } jsonArray))
		{
			return null;
		}
		int[] array = new int[3]
		{
			(int)jsonArray[0],
			(int)jsonArray[1],
			(int)jsonArray[2]
		};
		if (array[0] <= 0 || array[1] <= 0 || array[2] <= 0)
		{
			return null;
		}
		return array;
	}

	public static string DayText(long ms)
	{
		return DayText(DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().DateTime);
	}

	public static string WallText(long ms)
	{
		return DayText(DateTime.UnixEpoch.AddMilliseconds(ms));
	}

	private static string DayText(DateTime t)
	{
		return t.ToString((Loc.Culture.TwoLetterISOLanguageName == "en") ? "MMMM d, HH:mm" : "d MMMM, HH:mm", Loc.Culture);
	}

	public static bool IsPromo(string s)
	{
		s = Regex.Replace(s ?? "", "[\\s«»\"'.!-]", "").ToUpperInvariant();
		if (s.StartsWith("ВИНДА") || s.StartsWith("ЦШТВФ"))
		{
			s = "WINDA" + s.Substring(5);
		}
		if (!(s == "WINDA27"))
		{
			if (Promo != null)
			{
				return s == Promo.Code;
			}
			return false;
		}
		return true;
	}

	private static void TakePromo(JsonNode n)
	{
		int[] array = Three(n?["rub"]);
		int[] array2 = Three(n?["old"]);
		string text = (string?)n?["code"];
		PromoInfo promo = Promo;
		Promo = ((array == null || array2 == null || string.IsNullOrEmpty(text) || text.Length > 20) ? null : new PromoInfo(text, (int)n["off"], array, array2, (long)n["from"], (long)n["to"], (long)n["start"], (long)n["till"]));
		if (promo?.Till == Promo?.Till)
		{
			int? num = (((object)promo != null) ? new int?(promo.Rub[0]) : null);
			PromoInfo promo2 = Promo;
			if (num == (((object)promo2 != null) ? new int?(promo2.Rub[0]) : null))
			{
				return;
			}
		}
		Ui(delegate
		{
			Pro.PricesChanged?.Invoke();
		});
	}

	public static bool ShowPromo()
	{
		IslandWindow island = Hub.Island;
		if (island == null || PromoOn == null || Has || Unconfirmed || island.InGame || island.FullscreenNow || island.IsHiddenMode || GameGuard.Anywhere)
		{
			return false;
		}
		Mark(PromoKey);
		Pro.PricesChanged?.Invoke();
		island.Expand(island.PromoP, activate: false);
		return true;
	}

	private static void TakePrices(JsonNode o)
	{
		try
		{
			if (Three(o?["rub"]) != null)
			{
				TakePromo(o["promo"]);
			}
			int[] array = Three(o?["rub"]);
			if (array == null)
			{
				return;
			}
			int[] array2 = Three(o["old"]);
			object obj;
			if (array2 != null)
			{
				long? num = (long?)o["saleTo"];
				if (num.HasValue)
				{
					long valueOrDefault = num.GetValueOrDefault();
					obj = DayText(valueOrDefault);
					goto IL_008d;
				}
			}
			obj = "";
			goto IL_008d;
			IL_008d:
			string text = (string)obj;
			if (!((ReadOnlySpan<int>)array.AsSpan()).SequenceEqual((ReadOnlySpan<int>)Prices) || !((ReadOnlySpan<int>)array2.AsSpan()).SequenceEqual((ReadOnlySpan<int>)OldPrices) || !(text == SaleEnd))
			{
				Prices = array;
				OldPrices = array2;
				SaleEnd = text;
				Ui(delegate
				{
					Pro.PricesChanged?.Invoke();
				});
			}
		}
		catch (Exception ex)
		{
			Log.Write("pro prices: " + ex.Message);
		}
	}

	public static void RefreshPrices()
	{
		if (!App.TestMode && Environment.TickCount64 - _lastAttemptTick > 60000)
		{
			CheckNow();
		}
	}

	public static async Task<(string id, string url, string error)> Order(string plan, int rub, string mail)
	{
		if (App.TestMode)
		{
			return (id: null, url: null, error: "net");
		}
		try
		{
			JsonNode jsonNode = await Ask("/pro/buy", new JsonObject
			{
				["d"] = Device,
				["plan"] = plan,
				["rub"] = rub,
				["mail"] = mail,
				["promo"] = PromoOn?.Code,
				["en"] = Loc.Culture.TwoLetterISOLanguageName == "en"
			});
			if ((string?)jsonNode?["error"] == "price")
			{
				TakePrices(jsonNode);
				Ui(delegate
				{
					Pro.PricesChanged?.Invoke();
				});
				return (id: null, url: null, error: "price");
			}
			string text = (string?)jsonNode?["id"];
			string text2 = (string?)jsonNode?["url"];
			if (text == null || !PayPage(text2))
			{
				return (id: null, url: null, error: ((string?)jsonNode?["error"]) ?? "pay");
			}
			StartBuyWatch();
			return (id: text, url: text2, error: null);
		}
		catch (Exception ex)
		{
			Log.Write("pro order: " + ex.Message);
			return (id: null, url: null, error: "net");
		}
	}

	private static bool PayPage(string url)
	{
		Uri result;
		bool flag = Uri.TryCreate(url, UriKind.Absolute, out result) && result.Scheme == Uri.UriSchemeHttps;
		if (flag)
		{
			string host = result.Host;
			bool flag2 = ((host == "yoomoney.ru" || host == "yookassa.ru") ? true : false);
			flag = flag2 || result.Host.EndsWith(".yoomoney.ru") || result.Host.EndsWith(".yookassa.ru");
		}
		return flag;
	}

	public static void OpenPay(string url)
	{
		if (!PayPage(url))
		{
			return;
		}
		try
		{
			Process.Start(new ProcessStartInfo(url)
			{
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			Log.Write("pro pay page: " + ex.Message);
		}
	}

	public static async Task<string> OrderState(string id)
	{
		try
		{
			return (string?)(await Ask("/pro/order?id=" + Uri.EscapeDataString(id) + "&d=" + Device))?["s"];
		}
		catch
		{
			return null;
		}
	}

	public static void StopBuyWatch()
	{
		_fastUntil = 0L;
	}

	public static async Task<string> Activate(string code)
	{
		if (App.TestMode)
		{
			return "net";
		}
		try
		{
			JsonNode jsonNode = await Ask("/pro/activate", new JsonObject
			{
				["d"] = Device,
				["code"] = code
			});
			if (!((bool?)jsonNode?["ok"]).GetValueOrDefault())
			{
				return ((string?)jsonNode?["error"]) ?? "net";
			}
			StartBuyWatch();
			await CheckNow();
			return null;
		}
		catch (Exception ex)
		{
			Log.Write("pro code: " + ex.Message);
			return "net";
		}
	}

	public static async Task<(string code, bool tg)> Code()
	{
		if (App.TestMode)
		{
			return (code: null, tg: false);
		}
		try
		{
			JsonNode jsonNode = await Ask("/pro/code?d=" + Device);
			return (code: (string?)jsonNode?["code"], tg: ((bool?)jsonNode?["tg"]).GetValueOrDefault());
		}
		catch
		{
			return (code: null, tg: false);
		}
	}

	public static bool ThemeFree(string id)
	{
		return FreeThemes.Contains(id ?? "");
	}

	public static string Theme(string id)
	{
		if (!Has && !ThemeFree(id))
		{
			return "midnight";
		}
		return id;
	}

	public static void PickTheme(string id, bool light)
	{
		Settings current = Settings.Current;
		if (Has)
		{
			current.ProTheme = "";
		}
		else
		{
			if (Theme(current.Theme) == id)
			{
				return;
			}
			if (!ThemeFree(current.Theme))
			{
				current.ProTheme = current.Theme;
			}
		}
		current.Theme = id;
		if (!light)
		{
			current.LastDarkTheme = id;
		}
		if (Has)
		{
			if (light)
			{
				current.LastLightColor = "";
			}
			else
			{
				current.LastDarkColor = "";
			}
		}
		if (Has)
		{
			current.IslandColor = "";
		}
	}

	public static void SwapColor(bool toLight)
	{
		Settings current = Settings.Current;
		string text = (toLight ? current.LastLightColor : current.LastDarkColor) ?? "";
		if (Has)
		{
			if (toLight)
			{
				current.LastDarkColor = current.IslandColor ?? "";
			}
			else
			{
				current.LastLightColor = current.IslandColor ?? "";
			}
		}
		else if (!string.IsNullOrEmpty(current.IslandColor) || text == "")
		{
			return;
		}
		current.IslandColor = text;
		if (toLight)
		{
			current.LastLightColor = "";
		}
		else
		{
			current.LastDarkColor = "";
		}
	}

	public static void RestoreLook()
	{
		Settings current = Settings.Current;
		if (Has && !string.IsNullOrEmpty(current.ProTheme))
		{
			string theme = (current.LastDarkTheme = current.ProTheme);
			current.Theme = theme;
			current.ProTheme = "";
			Settings.Save();
		}
	}

	private static long NowMs()
	{
		Pass pass = _pass;
		long passTick = _passTick;
		if (pass != null && passTick != 0L)
		{
			return pass.Now + (Environment.TickCount64 - passTick);
		}
		long val = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
		if (pass != null)
		{
			val = Math.Max(val, pass.Now);
		}
		return Math.Max(Math.Max(val, _seenMs), DefaultLaunchMs);
	}

	public static bool VerifyPass(string pass, string publicKeyB64, out string payloadJson)
	{
		payloadJson = null;
		try
		{
			if (string.IsNullOrEmpty(pass) || pass.Length > 8192)
			{
				return false;
			}
			int num = pass.IndexOf('.');
			if (num <= 0 || num != pass.LastIndexOf('.') || num == pass.Length - 1)
			{
				return false;
			}
			string s = pass.Substring(0, num);
			byte[] array = FromB64Url(pass.Substring(num + 1));
			if (array == null || array.Length != 64)
			{
				return false;
			}
			using ECDsa eCDsa = ECDsa.Create();
			eCDsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKeyB64), out var _);
			if (eCDsa.KeySize != 256)
			{
				return false;
			}
			if (!eCDsa.VerifyData(Encoding.ASCII.GetBytes(s), array, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
			{
				return false;
			}
			byte[] array2 = FromB64Url(s);
			if (array2 == null)
			{
				return false;
			}
			payloadJson = Encoding.UTF8.GetString(array2);
			return true;
		}
		catch
		{
			return false;
		}
	}

	public static byte[] FromB64Url(string s)
	{
		if (s == null)
		{
			return null;
		}
		foreach (char c in s)
		{
			if ((c < 'A' || c > 'Z') && (c < 'a' || c > 'z') && (c < '0' || c > '9') && c != '-' && c != '_')
			{
				return null;
			}
		}
		string text = s.Replace('-', '+').Replace('_', '/');
		switch (text.Length % 4)
		{
		case 2:
			text += "==";
			break;
		case 3:
			text += "=";
			break;
		case 1:
			return null;
		}
		try
		{
			return Convert.FromBase64String(text);
		}
		catch
		{
			return null;
		}
	}

	public static Pass Parse(string raw, string device)
	{
		if (!VerifyPass(raw, "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAE2n2iG7cJdjSfp11MuNZB194L6ve3sYT6yFDaQgMwQ6i5T015C3G+rA7FIFindtdU90lQVRTp41rqj2xCDFHtZg==", out var payloadJson))
		{
			return null;
		}
		try
		{
			if (!(JsonNode.Parse(payloadJson) is JsonObject jsonObject))
			{
				return null;
			}
			bool value = default(bool);
			Pass pass = new Pass
			{
				Raw = raw,
				D = (string?)jsonObject["d"],
				Pro = (jsonObject["pro"] is JsonValue jsonValue && jsonValue.TryGetValue<bool>(out value) && value),
				Until = L(jsonObject["until"], -1L),
				Plan = (((string?)jsonObject["plan"]) ?? "none"),
				Mode = (((string?)jsonObject["mode"]) ?? "enforce"),
				Gift = L(jsonObject["gift"], 0L),
				Now = L(jsonObject["now"], 0L),
				Exp = L(jsonObject["exp"], 0L),
				Launch = L(jsonObject["launch"], 0L)
			};
			if (device != null && pass.D != device)
			{
				return null;
			}
			return pass;
		}
		catch
		{
			return null;
		}
	}

	private static long L(JsonNode n, long def)
	{
		if (!(n is JsonValue jsonValue))
		{
			return def;
		}
		if (jsonValue.TryGetValue<long>(out var value))
		{
			return value;
		}
		if (jsonValue.TryGetValue<double>(out var value2) && !double.IsNaN(value2) && !double.IsInfinity(value2))
		{
			return (long)value2;
		}
		return def;
	}

	private static void EnsureLoaded()
	{
		if (_loaded)
		{
			return;
		}
		lock (Gate)
		{
			if (_loaded)
			{
				return;
			}
			_loaded = true;
			string[] array = new string[2]
			{
				FilePath,
				FilePath + ".bak"
			};
			foreach (string path in array)
			{
				try
				{
					if (!File.Exists(path))
					{
						continue;
					}
					string[] array2 = File.ReadAllLines(path);
					if (array2.Length == 0)
					{
						continue;
					}
					Pass pass = Parse(array2[0].Trim(), null);
					if (pass == null)
					{
						continue;
					}
					if (!SameMachine((array2.Length > 2) ? array2[2].Trim() : ""))
					{
						Log.Write("pro: pro.txt from another computer ignored");
						break;
					}
					_filePassDevice = pass.D;
					if (array2.Length > 1 && long.TryParse(array2[1].Trim(), out var result))
					{
						_seenMs = Math.Max(_seenMs, result);
					}
					_fileBeforeLaunch = pass.Now < LaunchOf(pass);
					Settings current = Settings.Current;
					if (!IsDevice(current.ProDevice) || !SameMachine(current.ProDeviceMachine) || current.ProDevice == pass.D)
					{
						_pass = pass;
						_seenMs = Math.Max(_seenMs, pass.Now);
					}
					break;
				}
				catch (Exception ex)
				{
					Log.Write("pro load: " + ex.Message);
				}
			}
			_lastHas = HasNoLoad();
		}
	}

	private static bool HasNoLoad()
	{
		if (ForceLite)
		{
			return false;
		}
		Pass pass = _pass;
		long num = NowMs();
		if (BuyTest)
		{
			bool flag = pass != null && pass.Exp > num && pass.Pro;
			if (flag)
			{
				string plan = pass.Plan;
				bool flag2 = ((plan == "open" || plan == "gift") ? true : false);
				flag = !flag2;
			}
			return flag;
		}
		if (pass != null && pass.Exp > num)
		{
			return pass.Pro;
		}
		return false;
	}

	private static void Save()
	{
		if (App.TestMode)
		{
			return;
		}
		try
		{
			Pass pass = _pass;
			if (pass != null)
			{
				Directory.CreateDirectory(Settings.Dir);
				SafeFile.Write(FilePath, pass.Raw + "\n" + NowMs() + "\n" + MachineHash + "\n");
			}
		}
		catch (Exception ex)
		{
			Log.Write("pro save: " + ex.Message);
		}
	}

	public static void Start()
	{
		EnsureLoaded();
		_ = Device;
		if (!App.TestMode)
		{
			Ui(MarkVeteran);
		}
		Run();
		if (_clock != null || App.TestMode)
		{
			return;
		}
		_clock = new Timer(delegate
		{
			Recheck();
		}, null, 20000, 20000);
		NetworkChange.NetworkAddressChanged += delegate
		{
			WakeLater(15000);
		};
		SystemEvents.PowerModeChanged += delegate(object s, PowerModeChangedEventArgs e)
		{
			if (e.Mode == PowerModes.Resume)
			{
				WakeLater(15000);
			}
		};
	}

	private static void WakeLater(int ms)
	{
		if (Interlocked.Exchange(ref _laterPending, 1) != 1)
		{
			Task.Delay(ms).ContinueWith(delegate
			{
				Interlocked.Exchange(ref _laterPending, 0);
				Wake();
			});
		}
	}

	private static void Recheck()
	{
		long num = NowMs();
		Pass pass = _pass;
		bool flag = pass != null;
		if (flag)
		{
			string plan = pass.Plan;
			bool flag2 = ((plan == "open" || plan == "gift") ? true : false);
			flag = flag2;
		}
		long num2 = (flag ? Jitter : 0);
		if (pass != null && pass.Exp + num2 <= num && _lastAttemptMs < pass.Exp)
		{
			Wake();
		}
		long[] array = new long[2] { LaunchMs, GiftStartMs };
		foreach (long num3 in array)
		{
			if (num >= num3 + Jitter && _lastAttemptMs < num3 && (pass == null || pass.Now < num3))
			{
				Wake();
			}
		}
		bool launched = Launched;
		bool? lastLaunched = _lastLaunched;
		if (lastLaunched.HasValue)
		{
			bool valueOrDefault = lastLaunched.GetValueOrDefault();
			if (valueOrDefault != launched)
			{
				Ui(delegate
				{
					Pro.LaunchedChanged?.Invoke();
					Pro.Changed?.Invoke();
				});
			}
		}
		_lastLaunched = launched;
		Ui(Notices);
		bool flag3;
		lock (Gate)
		{
			flag3 = HasNoLoad();
			if (flag3 == _lastHas)
			{
				return;
			}
			_lastHas = flag3;
		}
		Log.Write("pro: " + (flag3 ? "on" : "off") + " by time");
		Ui(delegate
		{
			Pro.HasChanged?.Invoke();
			Pro.Changed?.Invoke();
		});
	}

	private static void Run()
	{
		if (!App.TestMode)
		{
			CancellationTokenSource cts2 = _cts;
			try
			{
				cts2?.Cancel();
			}
			catch
			{
			}
			CancellationTokenSource cts = (_cts = new CancellationTokenSource());
			Task.Run(() => Loop(cts.Token));
		}
	}

	public static void StartBuyWatch()
	{
		_watchStart = Environment.TickCount64;
		_fastUntil = _watchStart + 3600000;
		if (_cts == null)
		{
			Run();
		}
		else
		{
			Wake();
		}
	}

	private static void Wake()
	{
		try
		{
			_wake.Release();
		}
		catch (SemaphoreFullException)
		{
		}
	}

	public static Task<bool> CheckNow()
	{
		return Check(CancellationToken.None);
	}

	private static async Task Loop(CancellationToken ct)
	{
		while (!ct.IsCancellationRequested)
		{
			long num = ((await Check(ct)) ? 3600000 : ((long)FailMinutes[Math.Clamp(_fails - 1, 0, FailMinutes.Length - 1)] * 60000L));
			if (Watching)
			{
				bool flag = Environment.TickCount64 - _watchStart < 900000;
				num = Math.Min(num, (long)(flag ? 3 : 30) * 1000L);
			}
			try
			{
				await _wake.WaitAsync(TimeSpan.FromMilliseconds(num), ct);
			}
			catch
			{
			}
		}
	}

	private static async Task<bool> Check(CancellationToken ct)
	{
		if (App.TestMode)
		{
			return false;
		}
		await _one.WaitAsync(ct);
		try
		{
			_lastAttemptTick = Environment.TickCount64;
			_lastAttemptMs = NowMs();
			string dev = Device;
			using HttpResponseMessage r = await Http.GetAsync("https://visual-winda-bot.visualwinda.workers.dev/pro/status?d=" + dev, ct);
			if (!r.IsSuccessStatusCode)
			{
				return Fail("http " + (int)r.StatusCode);
			}
			JsonNode jsonNode = JsonNode.Parse(await r.Content.ReadAsStringAsync(ct));
			Pass pass = Parse((string?)jsonNode?["pass"], dev);
			if (pass == null)
			{
				return Fail("bad pass");
			}
			TakePrices(jsonNode);
			Accept(pass);
			return true;
		}
		catch (OperationCanceledException) when (ct.IsCancellationRequested)
		{
			return false;
		}
		catch (Exception ex2)
		{
			return Fail(ex2.Message);
		}
		finally
		{
			_one.Release();
		}
	}

	private static bool Fail(string why)
	{
		Failing = true;
		_fails++;
		if (why != _lastError)
		{
			_lastError = why;
			Log.Write("pro: " + why);
		}
		Ui(delegate
		{
			Pro.Changed?.Invoke();
		});
		return false;
	}

	private static void Accept(Pass p)
	{
		Pass pass;
		bool was;
		bool now;
		lock (Gate)
		{
			pass = _pass;
			if (pass != null && p.Now + 300000 < pass.Now)
			{
				Log.Write("pro: older pass ignored");
				return;
			}
			was = _lastHas;
			_pass = p;
			_passTick = Environment.TickCount64;
			_seenMs = Math.Max(_seenMs, p.Now);
			now = (_lastHas = HasNoLoad());
		}
		Save();
		if (p.Launch > p.Now)
		{
			Ui(MarkVeteran);
		}
		LastOk = DateTime.Now;
		Failing = false;
		_lastError = null;
		_fails = 0;
		if (was != now)
		{
			Log.Write("pro: " + (now ? "on" : "off") + " (" + p.Plan + ")");
		}
		bool flag = Watching && now && (!was || pass == null || pass.Until != p.Until || pass.Plan != p.Plan);
		if (flag)
		{
			string plan = p.Plan;
			bool flag2 = ((plan == "open" || plan == "none") ? true : false);
			flag = !flag2;
		}
		bool bought = flag;
		if (bought)
		{
			_fastUntil = 0L;
		}
		Ui(delegate
		{
			if (was != now)
			{
				Pro.HasChanged?.Invoke();
			}
			Pro.Changed?.Invoke();
			if (bought)
			{
				Pro.Bought?.Invoke();
			}
			if (bought && !NewYearMidnight.Busy)
			{
				try
				{
					FireworksWindow.Launch(8.0);
				}
				catch (Exception ex)
				{
					Log.Write(ex);
				}
			}
			if (bought)
			{
				Hub.Island?.ShowActivity("\ue734", "#30D158", "Pro включён, спасибо!", StatusText, OpenSettings, 6.0, force: true);
			}
		});
	}

	private static bool Noticed(string key)
	{
		if (_noticed == null)
		{
			_noticed = new HashSet<string>();
			try
			{
				if (File.Exists(NoticePath))
				{
					string[] array = File.ReadAllLines(NoticePath);
					foreach (string text in array)
					{
						if (text.Trim().Length > 0)
						{
							_noticed.Add(text.Trim());
						}
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("pro notice: " + ex.Message);
			}
		}
		return _noticed.Contains(key);
	}

	private static void Mark(params string[] keys)
	{
		bool flag = false;
		foreach (string text in keys)
		{
			if (!Noticed(text))
			{
				_noticed.Add(text);
				flag = true;
			}
		}
		if (!flag || App.TestMode || BuyTest)
		{
			return;
		}
		try
		{
			Directory.CreateDirectory(Settings.Dir);
			SafeFile.Write(NoticePath, string.Join("\n", _noticed) + "\n");
		}
		catch (Exception ex)
		{
			Log.Write("pro notice: " + ex.Message);
		}
	}

	private static void MarkVeteran()
	{
		try
		{
			if (!Noticed("old"))
			{
				bool flag = NowMs() < LaunchMs || _fileBeforeLaunch;
				if (!flag && Directory.Exists(Settings.Dir))
				{
					flag = new DateTimeOffset(Directory.GetCreationTimeUtc(Settings.Dir)).ToUnixTimeMilliseconds() < LaunchMs;
				}
				if (flag)
				{
					Mark("old");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private static void Notices()
	{
		if (App.TestMode)
		{
			return;
		}
		IslandWindow island = Hub.Island;
		if (island == null || island.InGame || island.HiddenInGame || island.FullscreenNow || island.UrgentBusy || island.IsExpandedNow || island.IsHiddenMode)
		{
			return;
		}
		Pass pass = _pass;
		long num = NowMs();
		bool has = Has;
		if (!has)
		{
			PromoInfo promoOn = PromoOn;
			if ((object)promoOn != null && !NewYearMidnight.Showing && !Unconfirmed && !Noticed(PromoKey))
			{
				Mark(PromoKey);
				island.ShowActivity("\uf133", "#FF5A7A", "Новогодний подарок", "−" + promoOn.Off + "% " + Loc.T("на Pro"), delegate
				{
					ShowPromo();
				}, 12.0, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[1] { (Loc.T("Показать"), delegate
				{
					ShowPromo();
				}, true) });
				return;
			}
		}
		bool flag = has && pass != null;
		if (flag)
		{
			bool flag2;
			switch (pass.Plan)
			{
			case "m1":
			case "m3":
			case "forever":
			case "admin":
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = flag2;
		}
		if (flag)
		{
			Mark("lite", "gift", "giftend");
		}
		else if (Launched && has && pass?.Plan == "gift" && num >= GiftStartMs && num < GiftEndMs)
		{
			if (!Noticed("gift"))
			{
				Mark("gift");
				island.ShowActivity("\ue734", "#FF9F0A", "Новогодний подарок: Pro у всех", "До 6 января включительно", OpenSettings, 10.0, force: true);
			}
		}
		else
		{
			if (has || !Launched || pass == null || _passTick == 0L || pass.Pro || pass.Now < LaunchMs)
			{
				return;
			}
			if (pass.Now >= GiftEndMs && Noticed("gift"))
			{
				if (!Noticed("giftend"))
				{
					Mark("giftend", "lite");
					island.ShowActivity("\ue946", "#0A84FF", "Подарок закончился", "Спасибо, что попробовали Pro", OpenSettings, 10.0, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[1] { (Loc.T("Что в Pro"), OpenSettings, true) });
				}
			}
			else if (!Noticed("lite") && Noticed("old"))
			{
				Mark("lite");
				island.ShowActivity("\ue946", "#0A84FF", "Теперь бесплатная версия, настройки сохранены", "Снег, питомец и темы в Pro. Музыка, погода, буфер остаются", OpenSettings, 12.0, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[1] { (Loc.T("Что в Pro"), OpenSettings, true) });
			}
		}
	}

	private static void Ui(Action a)
	{
		(Application.Current?.Dispatcher)?.BeginInvoke((Action)delegate
		{
			try
			{
				a();
			}
			catch (Exception ex)
			{
				Log.Write(ex);
			}
		});
	}
}
