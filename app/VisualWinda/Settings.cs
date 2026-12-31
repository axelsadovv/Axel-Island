using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace VisualWinda;

public sealed class Settings
{
	public static Settings Current { get; private set; } = new Settings();


	public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VisualWinda");

	private static string FilePath => Path.Combine(Dir, "settings.json");

	public string Theme { get; set; } = "midnight";


	public string Glow { get; set; } = "none";


	public bool EdgeStyle { get; set; }

	public double Scale { get; set; } = 1.0;


	public bool ExpandOnHover { get; set; }

	public bool PullToMouse { get; set; } = true;


	public bool UnderWindows { get; set; }

	public bool HideInFullscreen { get; set; }

	public bool ShowCapsLock { get; set; } = true;


	public bool ShowLayout { get; set; } = true;


	public bool ShowDownloads { get; set; } = true;


	public bool LyricsInPill { get; set; } = true;


	public bool WeatherInPill { get; set; } = true;


	public bool LauncherHotkey { get; set; } = true;


	public bool Autostart { get; set; } = true;


	public int AutostartVersion { get; set; }

	public bool HideFromCapture { get; set; }

	public string City { get; set; } = "";


	public string AutoCity { get; set; } = "";


	public double AutoLat { get; set; }

	public double AutoLon { get; set; }

	public bool VpnCityHintShown { get; set; }

	public List<string> HiddenApps { get; set; } = new List<string>();


	public List<string> FavoriteApps { get; set; } = new List<string>();


	public string VpnApp { get; set; } = "";


	public string Character { get; set; } = "eyes";


	public double HudX { get; set; } = -1.0;


	public double HudY { get; set; } = -1.0;


	public string HudCorner { get; set; } = "";


	public double HudScale { get; set; } = 1.0;


	public string HudScreen { get; set; } = "";


	public string SubsScreen { get; set; } = "";


	public string GameMode { get; set; } = "corner";


	public int GameModeVersion { get; set; }

	public string EcoMode { get; set; } = "auto";


	public int TaskbarCleanupVersion { get; set; }

	public int SettingsCleanupVersion { get; set; }

	public bool KeysInGame { get; set; }

	public double KeysOverlayX { get; set; } = -1.0;


	public List<int> KeysLayout { get; set; }

	public bool NoStickyKeys { get; set; } = true;


	public bool AutoTheme { get; set; }

	public bool AutoWindowsTheme { get; set; }

	public bool WarmEvening { get; set; }

	public int WarmLevel { get; set; } = 2;


	public double KeysOverlayY { get; set; } = -1.0;


	public bool PendingGlass { get; set; }

	public bool AppNotifications { get; set; } = true;


	public bool CallIsland { get; set; } = true;


	public bool PauseOnCall { get; set; } = true;


	public bool DictateCtrlWin { get; set; } = true;


	public bool PingInGame { get; set; } = true;


	public bool PingAlerts { get; set; } = true;


	public string WallMode { get; set; } = "off";


	public string WallPath { get; set; } = "";


	public string WallEvery { get; set; } = "day";


	public bool WallShuffle { get; set; } = true;


	public int WallIndex { get; set; }

	public DateTime WallChanged { get; set; }

	public string WallStyle { get; set; } = "glow";


	public string WallPalette { get; set; } = "";


	public string WallVideo { get; set; } = "";


	public bool WallVideoBattery { get; set; } = true;


	public bool WallBackupDone { get; set; }

	public string WallBackup { get; set; } = "";


	public string WallBackupStyle { get; set; } = "";


	public string TbColor { get; set; } = "windows";


	public string TbBackup { get; set; } = "";


	public bool TtbOurs { get; set; }

	public List<string> MutedApps { get; set; } = new List<string>();


	public DateTime DndUntil { get; set; } = DateTime.MinValue;


	public string CalendarIcs { get; set; } = "";


	public bool ClaudeConnected { get; set; }

	public bool MusicReactive { get; set; } = true;


	public bool VolumeOsd { get; set; } = true;


	public bool DeviceNotify { get; set; } = true;


	public bool PetWalk { get; set; }

	public bool PetFlee { get; set; } = true;


	public int PetDefaultVersion { get; set; }

	public int MonitorIndex { get; set; }

	public string MirrorScreens { get; set; } = "";


	public double IslandPosXGame { get; set; } = -9.0;


	public double IslandPosX { get; set; }

	public bool IslandLocked { get; set; }

	public bool AutoLayout { get; set; } = true;


	public string LastWeekCard { get; set; } = "";


	public List<string> LayoutExceptions { get; set; } = new List<string>();


	public DateTime FpsHintShown { get; set; } = DateTime.MinValue;


	public DateTime ScreenHintShown { get; set; }

	public string StandByBg { get; set; } = "aurora";


	public string StandByPhoto { get; set; } = "";


	public bool StandByWeather { get; set; } = true;


	public bool StandByMusic { get; set; } = true;


	public bool StandByEvent { get; set; } = true;


	public int StandByMinutes { get; set; } = 10;


	public bool VoiceEnabled { get; set; } = true;


	public bool WakeWord { get; set; }

	public string WakeName { get; set; } = "vinda";


	public List<MyCommand> MyCommands { get; set; } = new List<MyCommand>();


	public string MicId { get; set; } = "";


	public int GameHighScore { get; set; }

	public bool LiquidEdge { get; set; } = true;


	public bool LiquidGlass { get; set; }

	public string HolidayMode { get; set; } = "dates";


	public bool SnowUnderIsland { get; set; } = true;


	public bool SnowCap { get; set; } = true;


	public bool ScreenSnow { get; set; } = true;


	public bool SnowPiles { get; set; } = true;


	public bool SnowTractors { get; set; } = true;


	public bool SnowDrift { get; set; }

	public bool SnowmanMaking { get; set; } = true;


	public bool SnowmanHintShown { get; set; }

	public bool SantaHat { get; set; } = true;


	public bool NewYearFireworks { get; set; } = true;


	public int HolidayVersion { get; set; }

	public string Garland { get; set; } = "blink";


	public string GarlandStyle { get; set; } = "sag";


	public string GarlandColors { get; set; } = "warm";


	public int SnowAmount { get; set; } = 100;


	public bool ScreenshotEditor { get; set; } = true;


	public string TranslateTo { get; set; } = "";


	public bool TranslateToSet { get; set; }

	public string ToLang
	{
		get
		{
			if (!string.IsNullOrEmpty(TranslateTo))
			{
				return TranslateTo;
			}
			if (!Loc.En)
			{
				if (!Loc.Uk)
				{
					return "ru";
				}
				return "uk";
			}
			return "en";
		}
	}

	public bool MatchStats { get; set; } = true;


	public string MatchStatsToken { get; set; } = "";


	public List<string> MatchHistory { get; set; } = new List<string>();


	public bool SubsTranslate { get; set; } = true;


	public bool SubsOriginal { get; set; } = true;


	public bool SubsWhisper { get; set; }

	public double SubsX { get; set; } = 0.5;


	public double SubsY { get; set; } = 0.9;


	public bool QuickTranslate { get; set; } = true;


	public string AiService { get; set; } = "";


	public int HideCursorSec { get; set; }

	public string MusicPillMode { get; set; } = "lyrics";


	public string PlayerSource { get; set; } = "";


	public bool CoverMirror { get; set; } = true;


	public List<string> HomeBlocks { get; set; } = new List<string> { "greeting", "toggles", "actions", "player", "volume", "recent", "shortcuts" };


	public int HomeLayout { get; set; }

	public string IslandColor { get; set; } = "";


	public string TextColor { get; set; } = "";


	public string LastDarkTheme { get; set; } = "midnight";


	public string LastDarkColor { get; set; } = "";


	public string LastLightColor { get; set; } = "";


	public string ProTheme { get; set; } = "";


	public string RecordAudio { get; set; } = "system";


	public string ShotScreen { get; set; } = "all";


	public string RecordScreen { get; set; } = "main";


	public bool PillSeconds { get; set; }

	public bool PillDate { get; set; }

	public bool PillLayout { get; set; }

	public string Language { get; set; } = "";


	public string TaskbarGlass { get; set; } = "off";


	public List<string> NoteTabs { get; set; } = new List<string> { "Личное", "Работа", "Идеи" };


	public bool ShowDesktopNumber { get; set; } = true;


	public bool RevealInFullscreen { get; set; } = true;


	public bool HideOnFullscreenVideo { get; set; } = true;


	public bool ShowInFullscreen { get; set; }

	public int IslandOpacity { get; set; } = 100;


	public int WidgetBgOpacity { get; set; } = 100;


	public string WidgetBgColor { get; set; } = "";


	public bool HideWhenMaximized { get; set; }

	public string FriendsLogin { get; set; } = "";


	public Dictionary<string, string> FriendFilesSaved { get; set; } = new Dictionary<string, string>();


	public Dictionary<string, string> FriendFileSecrets { get; set; } = new Dictionary<string, string>();


	public string FriendsToken { get; set; } = "";


	public bool SnowBehindBar { get; set; }

	public string RemoteWeb { get; set; } = "";


	public string RemoteKey { get; set; } = "";


	public string ProDevice { get; set; } = "";


	public string ProDeviceMachine { get; set; } = "";


	public Dictionary<string, string> FriendsPending { get; set; } = new Dictionary<string, string>();


	public int FriendsAgreeV { get; set; }

	public bool FriendsAgreeSent { get; set; }

	public int TermsV { get; set; }

	public bool? FriendsWantInvisible { get; set; }

	public bool FriendsGameAlerts { get; set; } = true;


	public bool FriendsShareGame { get; set; } = true;


	public string FriendsLastGame { get; set; }

	public int FriendsLastApp { get; set; }

	public Dictionary<string, long> SeenGames { get; set; } = new Dictionary<string, long>();


	public bool BrowserHideNear { get; set; }

	public bool HideInBrowser { get; set; } = true;


	public Dictionary<string, string> Hotkeys { get; set; } = new Dictionary<string, string>();


	public bool CopiedToast { get; set; } = true;


	public List<string> WeatherCities { get; set; } = new List<string>();


	public bool NotchMode { get; set; }

	public string AiChat { get; set; } = "gemini";


	public int HoverDelayMs { get; set; } = 320;


	public string OpenOnExpand { get; set; } = "music";


	public bool MusicInPill { get; set; } = true;


	public bool WheelVolume { get; set; }

	public bool WheelSwitch { get; set; } = true;


	public int FpsLimit { get; set; }

	public double ToastSeconds { get; set; } = 1.8;


	public bool BatteryNotify { get; set; } = true;


	public bool DeviceBatteryNotify { get; set; } = true;


	public bool ScreenTime { get; set; } = true;


	public bool SteamDownloads { get; set; } = true;


	public bool BrightnessOsd { get; set; } = true;


	public bool MatchFoundAlert { get; set; } = true;


	public int SoftBrightness { get; set; } = 100;


	public string DdcBrokenFor { get; set; } = "";


	public bool CopyActions { get; set; } = true;


	public bool BeatCircles { get; set; }

	public double RadioVolume { get; set; } = 0.6;


	public string RadioStation { get; set; } = "groovesalad";


	public string MusicService { get; set; } = "ytmusic";


	public bool BrowserMusic { get; set; }

	public bool MiniIsland { get; set; }

	public bool WelcomeDone { get; set; }

	public string InstallId { get; set; } = "";


	public string LastPingDay { get; set; } = "";


	public string LastPingVer { get; set; } = "";


	public string UpdateTried { get; set; } = "";


	public string UpdateVersion { get; set; } = "";


	public string UpdateNotes { get; set; } = "";


	public string WhatsNewFor { get; set; } = "";


	public string LastNotes { get; set; } = "";


	public bool GpuRender { get; set; } = true;


	public string PerchPet { get; set; } = "none";


	public string PerchPlace { get; set; } = "under";


	public int PerchSize { get; set; } = 100;


	public bool Dnd => DndUntil > DateTime.Now;

	public static event Action Changed;

	private static void PanelByDefault(Settings s)
	{
		if (s.GameModeVersion < 2)
		{
			s.GameMode = "corner";
			s.GameModeVersion = 2;
		}
	}

	public static void Load()
	{
		try
		{
			KeepBroken();
			Current = SafeFile.Load<Settings>(FilePath) ?? new Settings();
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			Current = new Settings();
		}
		Current.Scale = Math.Clamp(Current.Scale, 0.8, 1.3);
		Current.HideInFullscreen = false;
		PanelByDefault(Current);
		if (Current.HolidayVersion < 1)
		{
			Current.ScreenSnow = true;
			Current.SantaHat = true;
			Current.HolidayVersion = 1;
		}
		if (Current.PetDefaultVersion < 1)
		{
			Current.PetWalk = false;
			Current.PetDefaultVersion = 1;
		}
		if (Current.AutostartVersion < 1)
		{
			Current.Autostart = true;
			Current.AutostartVersion = 1;
		}
		if (Current.SettingsCleanupVersion < 1)
		{
			Settings current = Current;
			current.HoverDelayMs = 320;
			current.WheelSwitch = true;
			current.ShowDesktopNumber = true;
			current.ShowDownloads = true;
			current.CoverMirror = true;
			current.ToastSeconds = 1.8;
			current.NoStickyKeys = true;
			current.SnowCap = true;
			current.WallShuffle = true;
			current.WallVideoBattery = true;
			current.HideOnFullscreenVideo = true;
			current.RevealInFullscreen = true;
			current.SettingsCleanupVersion = 1;
		}
		if (Current.SettingsCleanupVersion < 2)
		{
			Settings current2 = Current;
			bool volumeOsd = (current2.BrightnessOsd = current2.VolumeOsd && current2.BrightnessOsd);
			current2.VolumeOsd = volumeOsd;
			volumeOsd = (current2.DeviceBatteryNotify = current2.BatteryNotify && current2.DeviceBatteryNotify);
			current2.BatteryNotify = volumeOsd;
			volumeOsd = (current2.CopyActions = current2.CopiedToast && current2.CopyActions);
			current2.CopiedToast = volumeOsd;
			volumeOsd = (current2.ShowCapsLock = current2.ShowLayout && current2.ShowCapsLock);
			current2.ShowLayout = volumeOsd;
			volumeOsd = (current2.PingAlerts = current2.PingInGame && current2.PingAlerts);
			current2.PingInGame = volumeOsd;
			current2.SettingsCleanupVersion = 2;
		}
		if (!Current.TranslateToSet && Current.TranslateTo == "ru")
		{
			Current.TranslateTo = "";
		}
		Settings current3 = Current;
		if (current3.HiddenApps == null)
		{
			List<string> list2 = (current3.HiddenApps = new List<string>());
		}
		current3 = Current;
		if (current3.FavoriteApps == null)
		{
			List<string> list2 = (current3.FavoriteApps = new List<string>());
		}
		current3 = Current;
		if (current3.MyCommands == null)
		{
			List<MyCommand> list5 = (current3.MyCommands = new List<MyCommand>());
		}
		Current.MyCommands.RemoveAll((MyCommand c) => c == null || string.IsNullOrWhiteSpace(c.Phrase) || c.Steps == null);
		foreach (MyCommand myCommand2 in Current.MyCommands)
		{
			MyCommand current4;
			MyCommand myCommand = (current4 = myCommand2);
			if (current4.Phrase == null)
			{
				string text2 = (current4.Phrase = "");
			}
			current4 = myCommand;
			if (current4.Steps == null)
			{
				List<MyStep> list7 = (current4.Steps = new List<MyStep>());
			}
			myCommand.Steps.RemoveAll((MyStep x) => x == null || x.Target == null);
			foreach (MyStep step in myCommand.Steps)
			{
				MyStep myStep = step;
				if (myStep.Name == null)
				{
					string text2 = (myStep.Name = step.Target);
				}
			}
		}
		current3 = Current;
		if (current3.MutedApps == null)
		{
			List<string> list2 = (current3.MutedApps = new List<string>());
		}
		current3 = Current;
		if (current3.HomeBlocks == null)
		{
			Settings settings = current3;
			List<string> obj = new List<string> { "greeting", "toggles", "actions", "player", "volume", "recent", "shortcuts" };
			List<string> list2 = obj;
			settings.HomeBlocks = obj;
		}
		if (Current.HomeLayout < 2)
		{
			if (!Current.HomeBlocks.Contains("toggles"))
			{
				Current.HomeBlocks.Insert(Math.Min(1, Current.HomeBlocks.Count), "toggles");
			}
			Current.HomeLayout = 2;
		}
		current3 = Current;
		if (current3.WeatherCities == null)
		{
			List<string> list2 = (current3.WeatherCities = new List<string>());
		}
		current3 = Current;
		if (current3.NoteTabs == null)
		{
			Settings settings2 = current3;
			List<string> obj2 = new List<string> { "Личное", "Работа", "Идеи" };
			List<string> list2 = obj2;
			settings2.NoteTabs = obj2;
		}
		current3 = Current;
		if (current3.Hotkeys == null)
		{
			Dictionary<string, string> dictionary2 = (current3.Hotkeys = new Dictionary<string, string>());
		}
		current3 = Current;
		if (current3.LayoutExceptions == null)
		{
			List<string> list2 = (current3.LayoutExceptions = new List<string>());
		}
		if (!Current.LyricsInPill && Current.MusicPillMode == "lyrics")
		{
			Current.MusicPillMode = "title";
		}
	}

	private static void KeepBroken()
	{
		try
		{
			if (App.TestMode || !File.Exists(FilePath))
			{
				return;
			}
			try
			{
				if (JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath), SafeFile.Json) != null)
				{
					return;
				}
			}
			catch (Exception ex)
			{
				Log.Write("settings broken: " + ex.Message);
			}
			string text = Path.Combine(Dir, "settings.broken-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".json");
			File.Copy(FilePath, text, overwrite: false);
			Log.Write("битый settings.json сохранён: " + Path.GetFileName(text));
		}
		catch (Exception ex2)
		{
			Log.Write(ex2);
		}
	}

	public static void RaiseChanged()
	{
		Action changed = Settings.Changed;
		if (changed == null)
		{
			return;
		}
		Delegate[] invocationList = changed.GetInvocationList();
		for (int i = 0; i < invocationList.Length; i++)
		{
			Action action = (Action)invocationList[i];
			try
			{
				action();
			}
			catch (Exception ex)
			{
				Log.Write(ex);
			}
		}
	}

	public static void Save()
	{
		SaveQuiet();
		RaiseChanged();
	}

	public static void SaveQuiet()
	{
		if (App.TestMode)
		{
			return;
		}
		try
		{
			Directory.CreateDirectory(Dir);
			SafeFile.Write(FilePath, JsonSerializer.Serialize(Current, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	public static void Reset()
	{
		Settings current = Current;
		Current = new Settings
		{
			FavoriteApps = current.FavoriteApps,
			MyCommands = current.MyCommands,
			NoteTabs = current.NoteTabs,
			Language = current.Language,
			FriendsLogin = current.FriendsLogin,
			FriendsToken = current.FriendsToken,
			FriendsPending = current.FriendsPending,
			FriendsAgreeV = current.FriendsAgreeV,
			FriendsAgreeSent = current.FriendsAgreeSent,
			TermsV = current.TermsV,
			FriendsWantInvisible = current.FriendsWantInvisible,
			FriendFilesSaved = current.FriendFilesSaved,
			FriendFileSecrets = current.FriendFileSecrets,
			RemoteKey = current.RemoteKey,
			ProDevice = current.ProDevice,
			ProDeviceMachine = current.ProDeviceMachine,
			FriendsLastGame = current.FriendsLastGame,
			FriendsLastApp = current.FriendsLastApp,
			SeenGames = current.SeenGames,
			FriendsShareGame = current.FriendsShareGame,
			FriendsGameAlerts = current.FriendsGameAlerts,
			WeatherCities = current.WeatherCities,
			MatchHistory = current.MatchHistory,
			MatchStatsToken = current.MatchStatsToken,
			GameHighScore = current.GameHighScore,
			LayoutExceptions = current.LayoutExceptions,
			CalendarIcs = current.CalendarIcs,
			InstallId = current.InstallId,
			LastPingDay = current.LastPingDay,
			LastPingVer = current.LastPingVer,
			LastWeekCard = current.LastWeekCard,
			UpdateVersion = current.UpdateVersion,
			UpdateTried = current.UpdateTried,
			UpdateNotes = current.UpdateNotes,
			WhatsNewFor = current.WhatsNewFor,
			LastNotes = current.LastNotes,
			WelcomeDone = true,
			VpnCityHintShown = current.VpnCityHintShown,
			FpsHintShown = current.FpsHintShown,
			SnowmanHintShown = current.SnowmanHintShown,
			DdcBrokenFor = current.DdcBrokenFor,
			WallBackupDone = current.WallBackupDone,
			WallBackup = current.WallBackup,
			WallBackupStyle = current.WallBackupStyle,
			TbBackup = current.TbBackup,
			GameModeVersion = current.GameModeVersion,
			HolidayVersion = current.HolidayVersion,
			PetDefaultVersion = current.PetDefaultVersion,
			AutostartVersion = current.AutostartVersion,
			TaskbarCleanupVersion = current.TaskbarCleanupVersion,
			SettingsCleanupVersion = current.SettingsCleanupVersion,
			HomeLayout = 2
		};
		Save();
	}
}
