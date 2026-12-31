using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Media;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace VisualWinda;

public partial class IslandWindow : Window
{
	private enum Mode
	{
		Collapsed,
		Activity,
		Expanded,
		Hidden,
		Drop
	}

	private sealed class GameSession
	{
		public int Pid;

		public string Name;

		public string Path;

		public DateTime Start;

		public List<int> Fps = new List<int>();

		public double MaxCpu;

		public double MaxGpu = -1.0;
	}

	[Serializable]
	[CompilerGenerated]
	private sealed class _003C_003Ec
	{
		public static readonly _003C_003Ec _003C_003E9 = new _003C_003Ec();

		public static Func<Screen, bool> _003C_003E9__8_0;

		public static Action _003C_003E9__108_25;

		public static EventHandler _003C_003E9__116_0;

		public static EventHandler _003C_003E9__116_1;

		public static Func<double, double> _003C_003E9__116_4;

		public static Func<double, bool> _003C_003E9__116_6;

		public static Action _003C_003E9__174_1;

		public static Func<Spring, bool> _003C_003E9__178_0;

		public static Action _003C_003E9__219_1;

		public static Action _003C_003E9__219_2;

		public static Action _003C_003E9__256_0;

		public static Func<Screen, int> _003C_003E9__297_0;

		public static Func<Screen, int> _003C_003E9__297_1;

		public static Action _003C_003E9__313_3;

		public static Action _003C_003E9__313_6;

		public static Action _003C_003E9__313_4;

		public static Func<GlowDef, bool> _003C_003E9__392_0;

		internal bool _003Cget_HereScreen_003Eb__8_0(Screen x)
		{
			return x.DeviceName == _borrowed;
		}

		internal void _003COnLoaded_003Eb__108_25()
		{
		}

		internal void _003CDebugOpenTest_003Eb__116_0(object? s, EventArgs e)
		{
		}

		internal void _003CDebugOpenTest_003Eb__116_1(object? s, EventArgs e)
		{
		}

		internal double _003CDebugOpenTest_003Eb__116_4(double x)
		{
			return x;
		}

		internal bool _003CDebugOpenTest_003Eb__116_6(double x)
		{
			return x > 20.0;
		}

		internal void _003CTellLite_003Eb__174_1()
		{
		}

		internal bool _003CStartAnim_003Eb__178_0(Spring s)
		{
			return Math.Abs(s.Target - s.Value) > 3.0;
		}

		internal void _003CDebugSwitchBench_003Eb__219_1()
		{
		}

		internal void _003CDebugSwitchBench_003Eb__219_2()
		{
		}

		internal void _003CFolded_003Eb__256_0()
		{
		}

		internal int _003Cget_IslandScreen_003Eb__297_0(Screen x)
		{
			return x.Bounds.X;
		}

		internal int _003Cget_IslandScreen_003Eb__297_1(Screen x)
		{
			return x.Bounds.Y;
		}

		internal void _003CShowIslandMenu_003Eb__313_3()
		{
			Settings.Current.IslandLocked = !Settings.Current.IslandLocked;
			Settings.Save();
		}

		internal void _003CShowIslandMenu_003Eb__313_6()
		{
		}

		internal void _003CShowIslandMenu_003Eb__313_4()
		{
			((App)System.Windows.Application.Current).Quit();
		}

		internal bool _003CApplyGlow_003Eb__392_0(GlowDef x)
		{
			return x.Id == Settings.Current.Glow;
		}
	}

	private static string _borrowed;

	private bool _homeLater;

	private Mode _mode;

	private readonly Spring _w = new Spring(200.0);

	private readonly Spring _h = new Spring(36.0);

	private readonly Spring _r = new Spring(18.0);

	private readonly Spring _x = new Spring(0.0);

	private bool _rendering;

	private TimeSpan _lastFrame;

	private IntPtr _hwnd;

	private bool _bigFrame;

	private bool _frameReady;

	private bool _autoHidden;

	private double _pullX;

	private double _pullW;

	private double _pullH;

	private double _actW = 300.0;

	private double _actH = 52.0;

	private Action _actClick;

	private readonly DispatcherTimer _actTimer = new DispatcherTimer();

	private readonly List<IIslandPage> _pages = new List<IIslandPage>();

	private IIslandPage _page;

	public HomePage Home;

	public MusicPage Music;

	public WeatherPage WeatherP;

	public TimerPage TimerP;

	public ClipboardPage ClipP;

	public NotesPage NotesP;

	public SettingsPage SettingsP;

	public LauncherPage Launcher;

	public FileDropPage DropP;

	public OcrPage OcrP;

	public QrPage QrP;

	public PromoPage PromoP;

	public CalendarPage CalendarP;

	public ControlPage ControlP;

	public ClaudePage ClaudeP;

	public WidgetsPage WidgetsP;

	public PhonePage PhoneP;

	public GamePage GameP;

	public FriendsPage FriendsP;

	public AiPage AiP;

	private NotificationWatcher _notes;

	private CallWatcher _calls;

	private readonly GameMonitor _game = new GameMonitor();

	private bool _pressOnMascot;

	private readonly AudioPulse _pulse = new AudioPulse();

	private AudioWatch _audio;

	private readonly DispatcherTimer _fxTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(33L)
	};

	private double _fxLevel;

	private double _fxAvg;

	private double _fxBeat;

	private int _fxTicks;

	private System.Windows.Media.Color? _artColor;

	private object _artRef;

	private bool _reactive;

	private bool _levelShown;

	private double _wavePhase;

	private double _waveBeat;

	private bool _alarm;

	private readonly DispatcherTimer _alarmTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(33L)
	};

	private readonly DispatcherTimer _alarmSound = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(2.4)
	};

	private DateTime _alarmStarted;

	private bool _miniShown;

	private Native.POINT _restAt;

	private long _restSince;

	private readonly DispatcherTimer _cursorTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(33L)
	};

	private readonly DispatcherTimer _lyricTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(200L)
	};

	private readonly DispatcherTimer _dragLeaveTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(160L)
	};

	private DateTime _hoverSince = DateTime.MaxValue;

	private bool _hoverExpanded;

	private DateTime _leftAt = DateTime.MaxValue;

	private System.Windows.Point? _pressAt;

	private SystemWatchers _watch;

	private PowerWatch _power;

	public static bool Gpu;

	public static string DebugOff = "";

	public static List<Rect> DebugRects;

	public static List<double> DebugFrames;

	public static double DebugGeo;

	public static double DebugRgn;

	public static double DebugLayout;

	public static int DebugRgnCount;

	private double _scaleTarget;

	private double _frameH;

	private const double FrameW = 920.0;

	private bool _frameLater;

	private bool _underGame;

	private bool _showLater;

	private bool _under;

	private IntPtr _ownerWas;

	private bool _deskOwned;

	private int _winCx;

	private double _shift;

	private bool _dragging;

	private double _dragFrom;

	private int _dragStartX;

	private Effect[] _fxKeep;

	private LiquidGlass _glass;

	private readonly DispatcherTimer _calmTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(2L)
	};

	private TimeSpan _rawFrame;

	private static readonly bool DebugLag = Environment.GetEnvironmentVariable("VW_FAKELAG") != null;

	private int[] _rgnLast;

	private List<Rect> _rgnRects;

	private bool _rgnSuppressed;

	private bool _rgnTight;

	private bool _rgnSet;

	private bool _rgnLater;

	private bool _miniMode;

	private bool _sideWanted;

	private bool _sideShown;

	private Grid _side;

	private StackPanel _sideContent;

	private ScaleTransform _sideScale;

	private TranslateTransform _sideShift;

	private Border _sideArt;

	private TextBlock _sideGlyph;

	private TextBlock _sideText;

	private IIslandPage _sidePage;

	private bool _captureHidden;

	private DateTime _lastTrim = DateTime.MinValue;

	private DateTime _lastUse = DateTime.Now;

	private IIslandPage _lastPage;

	private DispatcherTimer _cacheTimer;

	private HolidayLayer _holiday;

	private PerchLayer _perch;

	private bool _snowLater;

	private bool _peeking;

	private DateTime? _peekStart;

	private DateTime? _peekLeave;

	private int _maxTick;

	private bool _maxHidden;

	private static readonly HashSet<string> Browsers = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"chrome", "msedge", "firefox", "opera", "opera_gx", "browser", "yandex", "brave", "vivaldi", "arc",
		"chromium", "librewolf", "waterfox", "floorp", "zen", "thorium", "iexplore", "maxthon", "palemoon", "seamonkey",
		"whale", "comet", "dia", "sidekick", "catsxp", "slimjet", "torch", "ucbrowser", "duckduckgo"
	};

	private bool _browserHidden;

	private bool _toastPeek;

	private bool _hideAfterToast;

	private bool _urgentToast;

	private bool _hold;

	private readonly List<Action> _afterHold = new List<Action>();

	private DateTime _clickAt;

	public Action AfterGame;

	private DateTime _afterGameAt;

	private bool _inGame;

	private int _gamePid;

	private string _gameProc;

	public static DateTime OpacityPreviewUntil = DateTime.MinValue;

	private bool _clickThrough;

	private string _levelTitle;

	private bool _hoverBlocked;

	private string _pillForce;

	private DateTime _lastWheel;

	private int _wheelRest;

	private string _lastCenter;

	private string _pillTrack;

	private DateTime _lastPlaying = DateTime.MinValue;

	private static readonly string[] VideoApps = new string[21]
	{
		"chrome", "msedge", "firefox", "opera", "opera_gx", "browser", "brave", "vivaldi", "yandex", "vlc",
		"mpc-hc64", "mpc-hc", "mpc-be64", "potplayermini64", "potplayer", "wmplayer", "video.ui", "microsoft.media.player", "powerpnt", "photos",
		"microsoft.photos"
	};

	private static readonly string[] NotGames = new string[95]
	{
		"chrome", "msedge", "firefox", "opera", "opera_gx", "browser", "brave", "vivaldi", "yandex", "vlc",
		"mpc-hc64", "mpc-hc", "mpc-be64", "potplayermini64", "potplayer", "wmplayer", "video.ui", "microsoft.media.player", "powerpnt", "telegram",
		"discord", "explorer", "applicationframehost", "photos", "microsoft.photos", "claude", "code", "winword", "excel", "outlook",
		"olk", "onenote", "msaccess", "mspub", "visio", "soffice.bin", "acrobat", "acrord32", "foxitpdfreader", "foxitpdfeditor",
		"sumatrapdf", "photoshop", "illustrator", "indesign", "afterfx", "adobe premiere pro", "lightroom", "figma", "blender", "resolve",
		"capcut", "krita", "gimp", "paintdotnet", "mspaint", "devenv", "cursor", "idea64", "pycharm64", "webstorm64",
		"rider64", "sublime_text", "notepad", "notepad++", "windowsterminal", "notion", "obsidian", "teams", "ms-teams", "zoom",
		"slack", "skype", "whatsapp", "whatsapp.root", "viber", "vk", "spotify", "yandexmusic", "steamwebhelper", "epicgameslauncher",
		"obs64", "obs32", "mstsc", "anydesk", "teamviewer", "vmware", "virtualboxvm", "snippingtool", "lockapp", "taskmgr",
		"systemsettings", "thorium", "zen", "arc", "ankrbrowser"
	};

	private GameSession _gs;

	private DispatcherTimer _gsTimer;

	private bool _pausedForCall;

	private static readonly string[] CallApps = new string[7] { "Discord", "Telegram", "Zoom", "Teams", "Skype", "WhatsApp", "Viber" };

	private bool _radioPausedForCall;

	private KeysOverlayWindow _keysOverlay;

	private DateTime _gameFsAt;

	private bool _gameExcl;

	private const double TabSlot = 34.0;

	private readonly List<(Border hit, TextBlock icon)> _tabs = new List<(Border, TextBlock)>();

	private int _tabIdx = -1;

	private static readonly int[] GroupStarts = new int[4] { 1, 3, 5, 7 };

	private const double GroupGap = 10.0;

	private bool _updating;

	private readonly RotateTransform _glowRot = new RotateTransform(0.0, 0.5, 0.5);

	public static string BorrowedScreen => _borrowed;

	private static Screen HereScreen => ((_borrowed != null) ? Screen.AllScreens.FirstOrDefault((Screen x) => x.DeviceName == _borrowed) : null) ?? IslandScreen;

	public bool IsExpandedNow => _mode == Mode.Expanded;

	public MediaUse CallNow => _calls?.Current;

	public List<MediaUse> CallsAll => _calls?.All;

	public bool QuietForUpdate
	{
		get
		{
			if (_mode == Mode.Collapsed && !_autoHidden && !_game.Active && !_watch.Fullscreen && CallNow == null && !_alarm && !PowerTimer.Active)
			{
				TimerService timer = Hub.Timer;
				if (timer == null || !timer.Active)
				{
					StopwatchService stopwatch = Hub.Stopwatch;
					if (stopwatch == null || !stopwatch.Active)
					{
						ScreenRecorder recorder = Hub.Recorder;
						if (recorder == null || !recorder.Recording)
						{
							return !(Hub.Voice?.Listening ?? false);
						}
					}
				}
			}
			return false;
		}
	}

	private double WinOpacity
	{
		get
		{
			if (!Gpu)
			{
				return base.Opacity;
			}
			return Root.Opacity;
		}
		set
		{
			if (Gpu)
			{
				Root.Opacity = value;
			}
			else
			{
				base.Opacity = value;
			}
		}
	}

	private double BigFrameH => Math.Max(600.0, double.IsNaN(ExpandedView.Height) ? 0.0 : (ExpandedView.Height + 40.0)) + PerchLayer.Below;

	private static double SmallFrameH => Math.Max(150.0, 78.0 + PerchLayer.Below);

	private bool WantUnder
	{
		get
		{
			if (Settings.Current.UnderWindows && (_mode == Mode.Collapsed || _mode == Mode.Hidden) && !_toastPeek && !_dragging)
			{
				return !_inGame;
			}
			return false;
		}
	}

	private bool GamePos
	{
		get
		{
			if (_inGame && Pro.GameMode == "fps")
			{
				return _borrowed == null;
			}
			return false;
		}
	}

	private double PosX
	{
		get
		{
			if (!GamePos || !(Settings.Current.IslandPosXGame > -2.0))
			{
				return Settings.Current.IslandPosX;
			}
			return Settings.Current.IslandPosXGame;
		}
		set
		{
			if (GamePos)
			{
				Settings.Current.IslandPosXGame = value;
			}
			else
			{
				Settings.Current.IslandPosX = value;
			}
		}
	}

	private static bool CtrlDown => (Native.GetAsyncKeyState(17) & 0x8000) != 0;

	public bool IslandMoved => Math.Abs(Settings.Current.IslandPosX) > 0.001;

	private double Inset => (Settings.Current.EdgeStyle && _mode != Mode.Hidden) ? 22 : 0;

	public bool DebugShadow => Island.Effect != null;

	public DependencyObject CurrentPageElement => _page as DependencyObject;

	public bool IsHiddenMode => _mode == Mode.Hidden;

	public bool UrgentBusy
	{
		get
		{
			if (_hold)
			{
				return _mode == Mode.Activity;
			}
			return false;
		}
	}

	public bool HiddenInGame
	{
		get
		{
			if (_inGame)
			{
				return _autoHidden;
			}
			return false;
		}
	}

	public bool AlarmRinging => _alarm;

	public bool IsOpen => _mode == Mode.Expanded;

	public double MusicLevel => _fxLevel;

	public static Screen IslandScreen
	{
		get
		{
			Screen[] array = (from x in Screen.AllScreens
				orderby x.Bounds.X, x.Bounds.Y
				select x).ToArray();
			int monitorIndex = Settings.Current.MonitorIndex;
			if (monitorIndex <= 0 || monitorIndex > array.Length)
			{
				return Screen.PrimaryScreen;
			}
			return array[monitorIndex - 1];
		}
	}

	public bool InGame => _inGame;

	public bool GameRunning
	{
		get
		{
			if (_gamePid == 0)
			{
				return false;
			}
			try
			{
				using Process process = Process.GetProcessById(_gamePid);
				return process.ProcessName == _gameProc;
			}
			catch
			{
				return false;
			}
		}
	}

	public bool FullscreenNow => _watch?.Fullscreen ?? false;

	public double EffectiveScale
	{
		get
		{
			double scale = Settings.Current.Scale;
			try
			{
				DpiScale dpi = VisualTreeHelper.GetDpi(this);
				System.Drawing.Rectangle workingArea = HereScreen.WorkingArea;
				double num = (double)workingArea.Height / dpi.DpiScaleY;
				double val2 = Math.Min(val2: ((double)workingArea.Width / dpi.DpiScaleX - 16.0) / 920.0, val1: (num - 16.0) / 600.0);
				return Math.Max(0.6, Math.Min(scale, val2));
			}
			catch
			{
				return scale;
			}
		}
	}

	public event Action MirrorRefresh;

	private void RaiseMirror()
	{
		this.MirrorRefresh?.Invoke();
	}

	internal MirrorPillState MirrorState()
	{
		MirrorPillState mirrorPillState = new MirrorPillState
		{
			Text = (PillCenter.Text ?? ""),
			Lyric = (PillCenter.FontWeight == FontWeights.Medium),
			Eyes = (PillEyes.Visibility == Visibility.Visible && PillEyes.Opacity > 0.5 && Settings.Current.Character == "eyes")
		};
		if (PillRec.Visibility == Visibility.Visible)
		{
			mirrorPillState.Rec = true;
		}
		else if (PillGame.Visibility == Visibility.Visible)
		{
			mirrorPillState.Glyph = "\ue7fc";
			mirrorPillState.GlyphBrush = PillGame.Foreground;
		}
		else if (PillArt.Visibility == Visibility.Visible && PillArtBrush.ImageSource != null)
		{
			mirrorPillState.Art = PillArtBrush.ImageSource;
		}
		else if (PillTimerIcon.Visibility == Visibility.Visible)
		{
			mirrorPillState.Glyph = "\ue916";
			mirrorPillState.GlyphBrush = PillTimerIcon.Foreground;
		}
		else if (PillDl.Visibility == Visibility.Visible)
		{
			mirrorPillState.Glyph = "\ue896";
			mirrorPillState.GlyphBrush = PillDl.Foreground;
		}
		else if (PillEq.Visibility == Visibility.Visible)
		{
			mirrorPillState.Glyph = "\ue8d6";
		}
		mirrorPillState.Ring = PillRing.Visibility == Visibility.Visible;
		mirrorPillState.RingProgress = PillRing.Progress;
		mirrorPillState.Weather = PillWeather.Visibility == Visibility.Visible;
		mirrorPillState.WeatherKind = PillWeatherIcon.Kind;
		mirrorPillState.Temp = PillTemp.Text;
		return mirrorPillState;
	}

	internal int MirrorLook(IntPtr mon, System.Drawing.Rectangle pill, bool cursorNear)
	{
		if (_hwnd == IntPtr.Zero || _watch == null)
		{
			return 0;
		}
		if (_mode == Mode.Hidden)
		{
			return 0;
		}
		Settings current = Settings.Current;
		IntPtr foregroundWindow = Native.GetForegroundWindow();
		if (foregroundWindow != IntPtr.Zero && _watch.Fullscreen && _watch.FgHiddenApp)
		{
			GetWindowThreadProcessId(foregroundWindow, out var pid);
			if (_watch.FgPid == (int)pid)
			{
				return 0;
			}
		}
		if (foregroundWindow == IntPtr.Zero || Native.MonitorFromWindow(foregroundWindow, 2u) != mon)
		{
			return 1;
		}
		GetWindowThreadProcessId(foregroundWindow, out var pid2);
		if (pid2 == Environment.ProcessId)
		{
			return 1;
		}
		bool flag;
		switch (Native.ClassName(foregroundWindow))
		{
		case "Progman":
		case "WorkerW":
		case "Shell_TrayWnd":
		case "Shell_SecondaryTrayWnd":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return 1;
		}
		if (_watch.FgPid != (int)pid2)
		{
			return -1;
		}
		string value = (_watch.FgName ?? "").ToLowerInvariant();
		if (_watch.Fullscreen)
		{
			if (Native.ExclusiveGame)
			{
				return 0;
			}
			if (_watch.FgHiddenApp)
			{
				return 0;
			}
			bool showInFullscreen = current.ShowInFullscreen;
			if (!((ReadOnlySpan<string>)NotGames).Contains(value))
			{
				if (!(Pro.GameMode == "fps" || showInFullscreen))
				{
					return 0;
				}
				return 2;
			}
			if (!showInFullscreen && (current.HideInFullscreen || (current.HideOnFullscreenVideo && ((ReadOnlySpan<string>)VideoApps).Contains(value))))
			{
				return 0;
			}
			return 1;
		}
		if (current.HideInBrowser && Browsers.Contains(_watch.FgName ?? "") && Native.GetWindowRect(foregroundWindow, out var r) && r.Top < pill.Bottom && r.Bottom > pill.Top && r.Left < pill.Right && r.Right > pill.Left && (!current.BrowserHideNear || cursorNear))
		{
			return 0;
		}
		if (current.HideWhenMaximized && IsZoomed(foregroundWindow))
		{
			return 0;
		}
		return 1;
	}

	internal void OpenOnScreen(string device, double fx)
	{
		if (_hwnd == IntPtr.Zero || _watch == null)
		{
			return;
		}
		_borrowed = ((device == IslandScreen.DeviceName) ? null : device);
		_frameReady = false;
		FitScale();
		SetFrame(_bigFrame, force: true);
		if (_autoHidden)
		{
			_peeking = true;
			_peekLeave = null;
			_peekStart = null;
			SetAutoHidden(hide: false);
		}
		bool flag = Hub.Media.IsPlaying && Hub.Media.HasMedia;
		bool flag2 = Hub.Timer.Active || Hub.Stopwatch.Active;
		IIslandPage page;
		if (!(flag2 && flag))
		{
			if (!flag2)
			{
				page = DefaultPage();
			}
			else
			{
				IIslandPage timerP = TimerP;
				page = timerP;
			}
		}
		else if (!(fx < 0.3))
		{
			IIslandPage timerP = TimerP;
			page = timerP;
		}
		else
		{
			IIslandPage timerP = Music;
			page = timerP;
		}
		Expand(page);
		RaiseMirror();
	}

	private void FitScale()
	{
		RootScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
		RootScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
		ScaleTransform rootScale = RootScale;
		double scaleX = (RootScale.ScaleY = (_scaleTarget = EffectiveScale));
		rootScale.ScaleX = scaleX;
		_rgnLast = null;
	}

	private bool ReturnHome()
	{
		if (_borrowed == null || (_mode != 0 && _mode != Mode.Hidden))
		{
			return false;
		}
		if (GameGuard.Anywhere && FgOnHomeScreen())
		{
			_homeLater = true;
			return false;
		}
		_homeLater = false;
		_borrowed = null;
		FitScale();
		SetFrame(big: false, force: true);
		UpdateTargets();
		bool peeking = _peeking;
		_peeking = false;
		_peekLeave = null;
		_peekStart = null;
		RecheckFullscreenHide();
		if (peeking && _maxHidden && !_autoHidden)
		{
			SetAutoHidden(hide: true);
		}
		RaiseMirror();
		return true;
	}

	private bool FgOnHomeScreen()
	{
		IntPtr foregroundWindow = Native.GetForegroundWindow();
		if (foregroundWindow != IntPtr.Zero)
		{
			return Screen.FromHandle(foregroundWindow).DeviceName == IslandScreen.DeviceName;
		}
		return false;
	}

	private void RecheckFullscreenHide()
	{
		if (_watch == null)
		{
			return;
		}
		Settings current = Settings.Current;
		bool flag = false;
		if (_watch.Fullscreen && !_peeking)
		{
			string value = (_watch.FgName ?? "").ToLowerInvariant();
			bool flag2 = _watch.FgHiddenApp || ((ReadOnlySpan<string>)NotGames).Contains(value);
			bool showInFullscreen = current.ShowInFullscreen;
			if (flag2 || (Pro.GameMode != "fps" && !showInFullscreen))
			{
				flag = _watch.FgHiddenApp || (FgOnIslandScreen() && !showInFullscreen && (current.HideInFullscreen || ((!flag2) ? (Pro.GameMode != "fps") : (current.HideOnFullscreenVideo && ((ReadOnlySpan<string>)VideoApps).Contains(value)))));
			}
		}
		if (flag || !_maxHidden)
		{
			SetAutoHidden(flag);
		}
		UpdateScreenSnow();
	}

	public bool CloseActivity(string prefix)
	{
		if (string.IsNullOrEmpty(prefix) || _mode != Mode.Activity || _levelShown || !(ActTitle.Text ?? "").StartsWith(prefix, StringComparison.Ordinal))
		{
			return false;
		}
		_hold = false;
		_actTimer.Stop();
		GoCollapsed();
		return true;
	}

	private void PaceCursor()
	{
		if (!Perf.Eco && Native.GetCursorPos(out var p))
		{
			long tickCount = Environment.TickCount64;
			if (p.X != _restAt.X || p.Y != _restAt.Y)
			{
				_restAt = p;
				_restSince = tickCount;
			}
			int num = ((tickCount - _restSince > 2000) ? 100 : 33);
			if (_cursorTimer.Interval.TotalMilliseconds != (double)num)
			{
				_cursorTimer.Interval = TimeSpan.FromMilliseconds(num);
			}
		}
	}

	public IslandWindow()
	{
		InitializeComponent();
		if (Gpu)
		{
			base.AllowsTransparency = false;
		}
		base.SourceInitialized += OnSourceInitialized;
		base.Loaded += delegate(object s, RoutedEventArgs e)
		{
			try
			{
				OnLoaded(s, e);
			}
			catch (Exception ex)
			{
				Log.Write(ex);
				App.IslandFailed(ex);
			}
		};
	}

	private void OnSourceInitialized(object sender, EventArgs e)
	{
		_hwnd = new WindowInteropHelper(this).Handle;
		long num = (long)Native.GetWindowLongPtr(_hwnd, -20);
		num = (num | 0x80) & -262145;
		Native.SetWindowLongPtr(_hwnd, -20, new IntPtr(num));
		if (Gpu)
		{
			Perf.GpuTransparent(_hwnd);
		}
		HwndSource.FromHwnd(_hwnd)?.AddHook(WndProc);
		MatchFound.Init(_hwnd);
		SetFrame(big: false, force: true);
	}

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		Hub.Clipboard.Attach(_hwnd);
		base.Dispatcher.BeginInvoke(new Action(HookAdminDrop), DispatcherPriority.Background);
		Hub.Screen = new ScreenTools();
		Home = new HomePage();
		Music = new MusicPage();
		WeatherP = new WeatherPage();
		TimerP = new TimerPage();
		ClipP = new ClipboardPage();
		NotesP = new NotesPage();
		SettingsP = new SettingsPage();
		Launcher = new LauncherPage();
		DropP = new FileDropPage();
		OcrP = new OcrPage();
		QrP = new QrPage();
		PromoP = new PromoPage();
		CalendarP = new CalendarPage();
		ControlP = new ControlPage();
		ClaudeP = new ClaudePage();
		WidgetsP = new WidgetsPage();
		PhoneP = new PhonePage();
		GameP = new GamePage();
		FriendsP = new FriendsPage();
		AiP = new AiPage();
		_pages.AddRange(new IIslandPage[8] { Home, Music, WeatherP, ClipP, AiP, ControlP, WidgetsP, FriendsP });
		BuildDots();
		_actTimer.Tick += delegate
		{
			_actTimer.Stop();
			if (_mode == Mode.Activity)
			{
				GoCollapsed();
			}
		};
		_cursorTimer.Tick += delegate
		{
			TrackCursor();
			PaceCursor();
		};
		if (Perf.Eco)
		{
			_cursorTimer.Interval = TimeSpan.FromMilliseconds(90L);
		}
		if (!DebugOff.Contains("cursor"))
		{
			_cursorTimer.Start();
		}
		try
		{
			_glass = new LiquidGlass(Island, MiniBg, ContentClip);
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			LiquidGlass.Publish(null, null);
		}
		ApplyEffects();
		Perf.LiteChanged += delegate
		{
			base.Dispatcher.BeginInvoke(new Action(OnLiteChanged));
		};
		_calmTimer.Tick += delegate
		{
			if (!_rendering)
			{
				_calmTimer.Stop();
				Perf.SetFullSpeed(on: false);
			}
		};
		if (Perf.Eco)
		{
			Spring[] array = new Spring[4] { _w, _h, _r, _x };
			foreach (Spring obj in array)
			{
				obj.Stiffness = 700.0;
				obj.Damping = 46.0;
			}
		}
		if (DebugOff.Contains("clip"))
		{
			ContentClip.Clip = null;
		}
		DispatcherTimer trim = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(20L)
		};
		trim.Tick += delegate
		{
			trim.Stop();
			Perf.Trim();
		};
		trim.Start();
		_lyricTimer.Tick += delegate
		{
			UpdatePill();
		};
		_dragLeaveTimer.Tick += delegate
		{
			_dragLeaveTimer.Stop();
			if (_mode == Mode.Drop)
			{
				GoCollapsed();
			}
		};
		DispatcherTimer dispatcherTimer = new DispatcherTimer();
		dispatcherTimer.Interval = TimeSpan.FromSeconds(1L);
		dispatcherTimer.Tick += delegate
		{
			if (!App.TestMode)
			{
				bool flag = StartGuard.Asked();
				if (!ConfigShare.CheckInbox() && flag)
				{
					ShowYourself();
				}
			}
			HeaderClock.Text = DateTime.Now.ToString("HH:mm");
			if (!_lyricTimer.IsEnabled)
			{
				UpdatePill();
			}
		};
		dispatcherTimer.Start();
		HeaderClock.Text = DateTime.Now.ToString("HH:mm");
		DispatcherTimer dispatcherTimer2 = new DispatcherTimer();
		dispatcherTimer2.Interval = TimeSpan.FromSeconds(2.5);
		dispatcherTimer2.Tick += delegate
		{
			TopTick();
		};
		dispatcherTimer2.Start();
		Hub.Media.Changed += OnMediaChanged;
		IslandRadio.Changed += UpdatePill;
		IslandRadio.Attach();
		base.PreviewMouseDown += delegate
		{
			_clickAt = DateTime.Now;
		};
		base.PreviewKeyDown += delegate(object s, System.Windows.Input.KeyEventArgs a)
		{
			if (a.Key == Key.Return)
			{
				_clickAt = DateTime.Now;
			}
		};
		Hub.Media.LyricsChanged += UpdatePill;
		Hub.Weather.Changed += UpdatePill;
		Hub.Timer.Changed += UpdatePill;
		Hub.Stopwatch.Changed += UpdatePill;
		Hub.Recorder.Changed += UpdatePill;
		Hub.Timer.Changed += delegate
		{
			if (_alarm && Hub.Timer.Active)
			{
				StopAlarm();
			}
		};
		Hub.Timer.Finished += delegate
		{
			ShowAlarm(Hub.Timer.LastTotal);
			PulseGlow();
		};
		_watch = new SystemWatchers(_hwnd);
		_watch.CapsChanged += delegate(bool on)
		{
			if (Settings.Current.ShowCapsLock)
			{
				ShowActivity(null, on ? "#FF9F0A" : "#636366", on ? "Caps Lock включён" : "Caps Lock выключен", on ? "БОЛЬШИЕ БУКВЫ" : "маленькие буквы", null, 1.6, force: false, on ? "A" : "a");
			}
		};
		_watch.LayoutChanged += delegate(string code, string name)
		{
			if (Settings.Current.ShowLayout)
			{
				ShowActivity(null, "#0A84FF", code, name, null, 1.4, force: false, code);
			}
		};
		_watch.DownloadFinished += delegate(string name, string path)
		{
			if (Settings.Current.ShowDownloads)
			{
				ShowActivity("\ue896", "#0A84FF", "Загрузка завершена", name, delegate
				{
					ScreenTools.Open("explorer.exe /select,\"" + path + "\"");
				}, 3.5);
			}
		};
		_watch.FullscreenChanged += OnFullscreen;
		_watch.DownloadProgress += UpdatePill;
		SteamWatch.Changed += UpdatePill;
		SteamWatch.Finished += delegate(string name, string id, bool fresh)
		{
			if (Pro.SteamDownloadsOn)
			{
				ShowActivity("\ue7fc", "#66C0F4", fresh ? "Игра скачалась" : "Обновление установлено", name, Play, 5.0, force: false, null, eyes: false, null, round: false, claude: false, _inGame ? null : new(string, Action, bool)[1] { ("Играть", Play, false) });
			}
			void Play()
			{
				Collapse();
				ScreenTools.Open("steam://rungameid/" + id);
			}
		};
		DeviceBattery.Low += delegate(DeviceBattery.Item it)
		{
			if (Settings.Current.DeviceBatteryNotify && !_autoHidden)
			{
				ShowActivity(it.Glyph, (it.Percent <= 10) ? "#FF453A" : "#FF9F0A", string.Format(Loc.T("{0} садится"), it.Name), string.Format(Loc.T("Осталось {0}%. Пора зарядить"), it.Percent), delegate
				{
					Expand(ControlP);
				}, 4.0);
			}
		};
		_watch.DesktopChanged += delegate(int num, int count)
		{
			UpdatePill();
			if (num > 0 && Settings.Current.ShowDesktopNumber)
			{
				ShowActivity("\ue7f4", "#5E5CE6", string.Format(Loc.T("Рабочий стол {0}"), num), string.Format(Loc.T("из {0}"), count), null, 1.4, force: false, num.ToString());
			}
		};
		Hub.Clipboard.Copied += delegate(ClipItem item)
		{
			if (Settings.Current.CopiedToast && _mode != Mode.Expanded)
			{
				(string, Action, bool)[] array2 = (Settings.Current.CopyActions ? CopyButtons(item) : null);
				double seconds = ((array2 != null) ? Math.Max(3.5, Settings.Current.ToastSeconds + 1.5) : 1.6);
				if (item.IsImage)
				{
					ShowActivity(null, "#30D158", "Скопировано", "Картинка в буфере", delegate
					{
						Expand(ClipP);
					}, seconds, force: false, null, eyes: false, item.Image, round: false, claude: false, array2);
				}
				else
				{
					ShowActivity("\ue8c8", "#30D158", "Скопировано", Loc.Raw((item.Preview.Length > 60) ? (item.Preview.Substring(0, 60) + "…") : item.Preview), delegate
					{
						Expand(ClipP);
					}, seconds, force: false, null, eyes: false, null, round: false, claude: false, array2);
				}
			}
		};
		DispatcherTimer dispatcherTimer3 = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(100L)
		};
		dispatcherTimer3.Tick += delegate
		{
			PeekTick();
			if (++_maxTick % 6 == 0 || (Settings.Current.HideInBrowser && Settings.Current.BrowserHideNear))
			{
				MaximizedTick();
			}
			if (_maxTick % 300 == 0)
			{
				IdleTrim();
			}
		};
		if (!DebugOff.Contains("peek"))
		{
			dispatcherTimer3.Start();
		}
		_game.Changed += UpdatePill;
		NetPing.Changed += UpdatePill;
		_notes = new NotificationWatcher();
		Hub.Notifications = _notes;
		_notes.Received += delegate(AppNotification n)
		{
			if (!Settings.Current.Dnd)
			{
				Action onClick = delegate
				{
					AppEntry appEntry = Hub.Apps.Search(n.App).FirstOrDefault();
					if (appEntry != null)
					{
						AppIndex.Launch(appEntry.Path);
					}
				};
				ShowActivity(null, n.Color, Loc.Raw(n.Title), Loc.Raw(n.Text), onClick, 4.5, force: false, (n.Avatar == null) ? n.App.Substring(0, 1) : null, eyes: false, n.Avatar, round: true);
			}
		};
		GameHud.Source = GameParts;
		_calls = new CallWatcher();
		_calls.Changed += UpdateMini;
		_calls.Changed += PauseForCall;
		KeepAwake.Changed += UpdatePill;
		Mini.MouseLeftButtonUp += delegate
		{
			Expand(ControlP);
		};
		Mini.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs a)
		{
			a.Handled = true;
			System.Windows.Controls.ContextMenu obj2 = new System.Windows.Controls.ContextMenu
			{
				PlacementTarget = Mini,
				Placement = PlacementMode.Bottom
			};
			System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
			{
				Header = "Не показывать островок звонка"
			};
			menuItem.Click += delegate
			{
				Settings.Current.CallIsland = false;
				Settings.Save();
				UpdateMini();
				ShowActivity("", "#8E8E93", "Островок звонка выключен", "Вернуть: Настройки › Уведомления › Звонки и микрофон", null, 4.0, force: true);
			};
			obj2.Items.Add(menuItem);
			obj2.IsOpen = true;
		};
		Hub.Claude.Changed += UpdatePill;
		Hub.Claude.PermissionAsked += delegate(ClaudeRequest r)
		{
			SystemSounds.Asterisk.Play();
			if (ClaudeP.Enqueue(r) || _page != ClaudeP || _mode != Mode.Expanded)
			{
				Expand(ClaudeP, activate: false);
			}
		};
		Hub.Calendar.Changed += delegate
		{
		};
		_fxTimer.Tick += delegate
		{
			FxTick();
		};
		_audio = new AudioWatch();
		Hub.Audio = _audio;
		_audio.VolumeChanged += delegate(double v, bool muted)
		{
			if (_mode == Mode.Expanded)
			{
				if (_page == Music)
				{
					Music.ShowVolume();
				}
				else if (_page == Home)
				{
					Home.UpdateVolume();
				}
			}
			if (Settings.Current.VolumeOsd)
			{
				ShowLevel((muted || v < 0.005) ? "\ue74f" : ((v < 0.34) ? "\ue993" : ((v < 0.67) ? "\ue994" : "\ue995")), muted ? "Без звука" : "Громкость", muted ? 0.0 : v, muted ? "" : (Math.Round(v * 100.0) + "%"));
			}
		};
		_audio.OutputChanged += delegate(string name, bool phones)
		{
			if (Settings.Current.DeviceNotify)
			{
				ShowActivity(phones ? "\ue7f6" : "\ue7f5", phones ? "#0A84FF" : "#636366", phones ? "Наушники подключены" : "Звук переключён", name, null, 3.5);
				if (phones)
				{
					PillEyes.Emote(Emotion.Happy);
				}
			}
		};
		_power = new PowerWatch();
		_power.Start();
		Hub.Widgets = new WidgetManager();
		Hub.Widgets.Start();
		Hub.Voice = new VoiceService();
		Hub.Idle = new IdleWatcher();
		Hub.Idle.Blocked = () => _autoHidden || _watch.Fullscreen || Hub.Recorder.Recording || Hub.Voice.Listening || (_mode == Mode.Expanded && _page == GameP);
		Hub.Idle.Shown += delegate(bool on)
		{
			Hub.Pet?.SetIdle(on);
			if (on && _mode == Mode.Expanded)
			{
				GoCollapsed();
			}
		};
		_holiday = new HolidayLayer(IslandHost, Island)
		{
			MusicLevel = () => _fxLevel
		};
		NewYearMidnight.Start();
		Root.Children.Add(_holiday);
		bool hol = Holiday.Active;
		DispatcherTimer dispatcherTimer4 = new DispatcherTimer();
		dispatcherTimer4.Interval = TimeSpan.FromMinutes(10L);
		dispatcherTimer4.Tick += delegate
		{
			if (Holiday.Active != hol)
			{
				hol = Holiday.Active;
				_holiday.Refresh();
				UpdateScreenSnow();
			}
		};
		dispatcherTimer4.Start();
		_perch = new PerchLayer(IslandHost)
		{
			Collapsed = () => _mode == Mode.Collapsed,
			Downloading = () => PillDl.Visibility == Visibility.Visible,
			Hover = () => IslandHost.IsMouseOver,
			MusicLevel = () => _fxLevel
		};
		_perch.DrawnChanged += UpdateRegion;
		_perch.PillAnchor = () => (!PillEyes.IsVisible || !(PillEyes.ActualWidth > 0.0)) ? null : new System.Windows.Point?(PillEyes.TranslatePoint(new System.Windows.Point(PillEyes.ActualWidth / 2.0, PillEyes.ActualHeight / 2.0), _perch));
		Root.Children.Add(_perch);
		Settings.Changed += ApplySettings;
		Pro.HasChanged += OnProChanged;
		IslandHost.MouseRightButtonUp += delegate(object s0, MouseButtonEventArgs e0)
		{
			if (_mode != Mode.Expanded)
			{
				ShowIslandMenu();
				e0.Handled = true;
			}
		};
		base.DpiChanged += delegate
		{
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				FitScale();
				SetFrame(_bigFrame, force: true);
			});
		};
		ScreenGuard.Settled += delegate
		{
			ApplySettings();
			DesktopSnowWindow.ScreenChanged();
			MonitorBrightness.ScreensChanged();
		};
		ScreenGuard.Start(delegate
		{
			_watch?.PollNow();
			return FullscreenNow;
		}, delegate
		{
			if (!_autoHidden)
			{
				SetFrame(_bigFrame, force: true);
				UpdateTargets();
			}
		});
		ApplySettings();
		UpdatePill();
		ApplyGeometry();
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			if (StartGuard.SafeMode)
			{
				ShowActivity(null, "#FF9F0A", "Прошлый запуск не удался", "Пока без виджетов и снега, при следующем запуске вернутся", null, 8.0, force: false, null, eyes: true);
			}
			else
			{
				ShowActivity(null, "#30D158", "Visual Winda", "Нажмите на остров, чтобы открыть", null, 2.8, force: false, null, eyes: true);
			}
			if (!App.TestMode && !Settings.Current.WelcomeDone)
			{
				DispatcherTimer wt = new DispatcherTimer
				{
					Interval = TimeSpan.FromSeconds(1.5)
				};
				wt.Tick += delegate
				{
					wt.Stop();
					WelcomeWindow.ShowIfFirstRun();
				};
				wt.Start();
			}
		}, DispatcherPriority.ApplicationIdle);
	}

	private void ApplySettings()
	{
		Settings current = Settings.Current;
		ScaleTransform rootScale = RootScale;
		double scaleX = (RootScale.ScaleY = (_scaleTarget = EffectiveScale));
		rootScale.ScaleX = scaleX;
		SetFrame(_bigFrame, force: true);
		UpdateTargets();
		ApplyGlow();
		UpdateReactive();
		SyncLyricTimer();
		if (_reactive)
		{
			SetReactiveBrush();
		}
		if (Pro.PetWalk && Hub.Pet == null)
		{
			Hub.Pet = new PetWindow();
			Hub.Pet.Show();
			Hub.Pet.SetHidden(_autoHidden);
		}
		else if (!Pro.PetWalk && Hub.Pet != null)
		{
			Hub.Pet.Stop();
			Hub.Pet = null;
		}
		RegisterHotkeys();
		Season.Season = ThemeManager.Current.Season;
		_holiday.Refresh();
		_perch.Refresh();
		PillEyes.Opacity = ((!(Pro.PerchPet != "none") || !(current.PerchPlace == "inside")) ? 1 : 0);
		UpdateScreenSnow();
		if (current.HideFromCapture != _captureHidden)
		{
			_captureHidden = current.HideFromCapture;
			Native.SetWindowDisplayAffinity(_hwnd, _captureHidden ? 17u : 0u);
		}
		UpdatePill();
		UpdateTargets();
	}

	public async void DebugOpenTest()
	{
		await Task.Delay(2500);
		DebugFrames = new List<double>();
		base.LayoutUpdated += delegate
		{
		};
		Stopwatch lsw = new Stopwatch();
		if (_003C_003Ec._003C_003E9__116_1 == null)
		{
			_003C_003Ec._003C_003E9__116_1 = delegate
			{
			};
		}
		Dispatcher.CurrentDispatcher.Hooks.OperationStarted += delegate(object s, DispatcherHookEventArgs e)
		{
			if (e.Operation.Priority == DispatcherPriority.Render || e.Operation.Priority == DispatcherPriority.Loaded)
			{
				lsw.Restart();
			}
		};
		Dispatcher.CurrentDispatcher.Hooks.OperationCompleted += delegate(object s, DispatcherHookEventArgs e)
		{
			if (DebugFrames != null && (e.Operation.Priority == DispatcherPriority.Render || e.Operation.Priority == DispatcherPriority.Loaded) && lsw.IsRunning)
			{
				DebugLayout += lsw.Elapsed.TotalMilliseconds;
				lsw.Reset();
			}
		};
		for (int i = 0; i < 8; i++)
		{
			Expand(Home, activate: false);
			await Task.Delay(700);
			Collapse();
			await Task.Delay(700);
		}
		List<double> debugFrames = DebugFrames;
		DebugFrames = null;
		string text = $" · ApplyGeometry всего {DebugGeo:F0} мс, SetWindowRgn {DebugRgnCount} раз {DebugRgn:F0} мс, раскладка {DebugLayout:F0} мс";
		List<double> sorted = debugFrames.OrderBy((double x) => x).ToList();
		File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "vw_open.txt"), $"монитор {Perf.MonitorHz()} Гц · кадров {debugFrames.Count} · средняя пауза {((debugFrames.Count > 0) ? debugFrames.Average() : 0.0):F1} мс (≈{((debugFrames.Count > 0) ? (1000.0 / debugFrames.Average()) : 0.0):F0} к/с) · медиана {P(0.5)} · 90% {P(0.9)} · худшая {((debugFrames.Count > 0) ? debugFrames.Max() : 0.0):F0} мс · пауз >20 мс: {debugFrames.Count((double x) => x > 20.0)}" + text);
		string P(double q)
		{
			if (sorted.Count != 0)
			{
				return sorted[(int)Math.Min(sorted.Count - 1, q * (double)sorted.Count)].ToString("F1");
			}
			return "-";
		}
	}

	public void DebugPerchTest()
	{
		int j = 0;
		int outside = 0;
		int renders = 0;
		double worst = 0.0;
		Stopwatch sw = Stopwatch.StartNew();
		DateTime last = DateTime.MinValue;
		double worstGap = 0.0;
		_perch.DrawnChanged += delegate
		{
			renders++;
			DateTime now = DateTime.Now;
			if (last != DateTime.MinValue && _mode != 0)
			{
				worstGap = Math.Max(worstGap, (now - last).TotalMilliseconds);
			}
			last = now;
			Rect drawn = _perch.Drawn;
			if (!drawn.IsEmpty && DebugRects != null)
			{
				j++;
				int num = 0;
				int num2 = 0;
				for (int k = 0; k <= 10; k++)
				{
					for (int l = 0; l <= 10; l++)
					{
						num2++;
						System.Windows.Point pt = new System.Windows.Point(drawn.X + drawn.Width * (double)k / 10.0, drawn.Y + drawn.Height * (double)l / 10.0);
						if (!DebugRects.Any((Rect r) => r.Contains(pt)))
						{
							num++;
						}
					}
				}
				if (num > 0)
				{
					outside++;
					worst = Math.Max(worst, (double)num / (double)num2);
				}
			}
		};
		DispatcherTimer t = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(320L)
		};
		int i = 0;
		t.Tick += delegate
		{
			if (i++ % 2 == 0)
			{
				Expand(Home, activate: false);
			}
			else
			{
				Collapse();
			}
			if (i > 20)
			{
				t.Stop();
				File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "vw_perch.txt"), $"кадров питомца с движением: {j}, перерисовок {renders} за {sw.Elapsed.TotalSeconds:F1} c, обрезан: {outside} раз, худшее обрезание {worst:P0}, худшая пауза {worstGap:F0} мс");
			}
		};
		t.Start();
	}

	public void ApplyScale()
	{
		double effectiveScale = EffectiveScale;
		if (!(Math.Abs(_scaleTarget - effectiveScale) < 0.0001))
		{
			_scaleTarget = effectiveScale;
			double scaleX = RootScale.ScaleX;
			SetFrame(_bigFrame, force: true);
			ScaleTransform rootScale = RootScale;
			double scaleX2 = (RootScale.ScaleY = effectiveScale);
			rootScale.ScaleX = scaleX2;
			DoubleAnimation doubleAnimation = new DoubleAnimation(scaleX, effectiveScale, TimeSpan.FromMilliseconds(180L))
			{
				EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseOut
				},
				FillBehavior = FillBehavior.Stop
			};
			doubleAnimation.Completed += delegate
			{
				_rgnLast = null;
				UpdateRegion();
			};
			RootScale.BeginAnimation(ScaleTransform.ScaleXProperty, doubleAnimation);
			RootScale.BeginAnimation(ScaleTransform.ScaleYProperty, doubleAnimation);
			_rgnLast = null;
			UpdateRegion();
		}
	}

	public void RegisterHotkeys()
	{
		SuspendHotkeys();
		Hotkeys.Busy.Clear();
		Settings current = Settings.Current;
		Hotkeys.Def[] all = Hotkeys.All;
		foreach (Hotkeys.Def def in all)
		{
			if ((!(def.Key == "translate") || current.QuickTranslate) && ((!(def.Key == "voice") && !(def.Key == "dictate")) || current.VoiceEnabled) && (!(def.Key == "launcher") || (current.LauncherHotkey && Pro.Has)) && (!(def.Key == "ai") || Pro.Has))
			{
				string text = Hotkeys.Get(def.Key);
				if (Hotkeys.Parse(text, out var mods, out var vk) && !Native.RegisterHotKey(_hwnd, def.Id, mods | 0x4000u, vk))
				{
					Hotkeys.Busy.Add(def.Key);
					Log.Write(text + " занят другой программой");
				}
			}
		}
	}

	public void SuspendHotkeys()
	{
		Hotkeys.Def[] all = Hotkeys.All;
		foreach (Hotkeys.Def def in all)
		{
			Native.UnregisterHotKey(_hwnd, def.Id);
		}
	}

	private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
	{
		if (msg == 33 && KeepGameFocus())
		{
			handled = true;
			return new IntPtr(3);
		}
		if (msg == MatchFound.Msg && msg > 0)
		{
			MatchFound.OnShell(wParam, lParam);
			return IntPtr.Zero;
		}
		if (msg == 786)
		{
			int id = wParam.ToInt32();
			Hotkeys.Def def = Hotkeys.All.FirstOrDefault((Hotkeys.Def d) => d.Id == id);
			if (def != null)
			{
				string text = Hotkeys.Get(def.Key) ?? "";
				if (text.Contains("Ctrl") && text.Contains("Alt") && QuickTranslate.AltGrChar(Hotkeys.MainVk(def.Key)))
				{
					handled = true;
					return IntPtr.Zero;
				}
			}
			if (id == 1)
			{
				ToggleHidden();
			}
			else if (id == 2)
			{
				OpenLauncher();
			}
			else if (id == 3)
			{
				Hub.Voice?.Begin(holdKey: true);
			}
			else if (id == 4)
			{
				ToggleLightDark();
			}
			else if (id == 5)
			{
				QuickTranslate.Run();
			}
			else if (id == 6)
			{
				if (Pro.Require("Раскладка сама"))
				{
					AutoLayout.FixLast();
				}
			}
			else if (id == 7)
			{
				Hub.Voice?.Dictate();
			}
			else if (id == 9)
			{
				PastePlain();
			}
			else if (id == 10)
			{
				LiveSubs.Toggle();
			}
			else if (id == 14)
			{
				AiP?.Ask();
			}
			else if (id == 15)
			{
				if (GameGuard.Anywhere)
				{
					SystemSounds.Beep.Play();
				}
				else
				{
					Hub.Screen?.SnipArea();
				}
			}
			else if (id >= 11 && id <= 13)
			{
				PhoneRemote.MediaKey((id == 11) ? "next" : ((id == 12) ? "prev" : "play"));
			}
			handled = true;
		}
		return IntPtr.Zero;
	}

	private void SetFrame(bool big, bool force = false)
	{
		if (_hwnd == IntPtr.Zero)
		{
			return;
		}
		double num = (big ? BigFrameH : SmallFrameH);
		if (!force && _frameReady && _bigFrame == big && num == _frameH)
		{
			return;
		}
		if (_frameReady && GameGuard.Exclusive)
		{
			_bigFrame = big;
			_frameLater = true;
			return;
		}
		if (_frameReady && _bigFrame == big && num == _frameH && GameGuard.Busy(_hwnd))
		{
			_frameLater = true;
			return;
		}
		_frameLater = false;
		_bigFrame = big;
		_frameReady = true;
		_frameH = num;
		double effectiveScale = EffectiveScale;
		double num2 = 920.0 * effectiveScale;
		double num3 = num * effectiveScale;
		DpiScale dpi = VisualTreeHelper.GetDpi(this);
		System.Drawing.Rectangle bounds = HereScreen.Bounds;
		int num4 = (int)Math.Ceiling(num2 * dpi.DpiScaleX);
		int cy = (int)Math.Min(Math.Ceiling(num3 * dpi.DpiScaleY), bounds.Height);
		if (num4 % 2 != 0)
		{
			num4++;
		}
		double num5 = WantCenter(bounds, effectiveScale, dpi.DpiScaleX, PosX);
		double num6 = Math.Ceiling(920.0 * effectiveScale * dpi.DpiScaleX) / 2.0;
		double num7 = (double)bounds.Left + num6;
		double num8 = (double)bounds.Right - num6;
		double a = ((num7 <= num8) ? Math.Clamp(num5, num7, num8) : ((double)bounds.Left + (double)bounds.Width / 2.0));
		_winCx = (int)Math.Round(a);
		_shift = (num5 - (double)_winCx) / (dpi.DpiScaleX * effectiveScale);
		Native.SetWindowPos(_hwnd, WantUnder ? new IntPtr(1) : Native.HWND_TOPMOST, _winCx - num4 / 2, bounds.Top, num4, cy, 0x10u | (GameGuard.Busy(_hwnd) ? 4u : 0u));
	}

	private void TopTick()
	{
		if (_snowLater && !GameGuard.Anywhere)
		{
			UpdateScreenSnow();
		}
		if (_autoHidden && !_toastPeek)
		{
			return;
		}
		if (GameGuard.Busy(_hwnd))
		{
			if (Native.ExclusiveGame)
			{
				_underGame = _inGame;
			}
			return;
		}
		ShowDelayed();
		if (_frameLater)
		{
			SetFrame(_bigFrame, force: true);
			UpdateTargets();
		}
		if (_rgnLater)
		{
			_rgnLast = null;
			UpdateRegion();
		}
		ApplyLayer();
	}

	private void ShowDelayed()
	{
		if (_showLater && !GameGuard.Busy(_hwnd))
		{
			_showLater = false;
			ShowWindowNative(_hwnd, 8);
			ApplyLayer();
		}
	}

	public void ApplyLayer()
	{
		if (_hwnd == IntPtr.Zero)
		{
			return;
		}
		bool flag = (_under = WantUnder);
		if (flag != _deskOwned)
		{
			IntPtr intPtr = (flag ? FindDesk("Progman", null) : IntPtr.Zero);
			if (!flag || intPtr != IntPtr.Zero)
			{
				if (flag)
				{
					_ownerWas = Native.GetWindowLongPtr(_hwnd, -8);
				}
				Native.SetWindowLongPtr(_hwnd, -8, flag ? intPtr : _ownerWas);
				_deskOwned = flag;
			}
		}
		Native.SetWindowPos(_hwnd, _under ? new IntPtr(1) : Native.HWND_TOPMOST, 0, 0, 0, 0, 19u);
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "FindWindowW")]
	private static extern IntPtr FindDesk(string cls, string name);

	[DllImport("user32.dll", EntryPoint = "WindowFromPoint")]
	private static extern IntPtr WindowAt(Native.POINT p);

	private bool CoveredAt(Native.POINT p)
	{
		IntPtr intPtr = RootOf(WindowAt(p), 2u);
		if (intPtr == IntPtr.Zero || intPtr == _hwnd)
		{
			return false;
		}
		StringBuilder stringBuilder = new StringBuilder(64);
		Native.GetClassName(intPtr, stringBuilder, 64);
		string text = stringBuilder.ToString();
		bool flag = ((text == "Progman" || text == "WorkerW") ? true : false);
		return !flag;
	}

	private static double Travel(System.Drawing.Rectangle scr, double sc, double dpiX)
	{
		return Math.Max(0.0, (double)scr.Width / 2.0 - 230.0 * sc * dpiX);
	}

	private static double WantCenter(System.Drawing.Rectangle scr, double sc, double dpiX, double pos)
	{
		return (double)scr.Left + (double)scr.Width / 2.0 + Math.Clamp(pos, -1.0, 1.0) * Travel(scr, sc, dpiX);
	}

	private double IslandCenterPhys(double dpiX)
	{
		return (double)_winCx + _shift * EffectiveScale * dpiX;
	}

	private double ShiftFor(double width, double frame)
	{
		double num = (frame - width) / 2.0 - 6.0;
		if (!(num <= 0.0))
		{
			return Math.Clamp(_shift, 0.0 - num, num);
		}
		return 0.0;
	}

	public void CenterIsland()
	{
		Settings.Current.IslandPosX = 0.0;
		Settings.Save();
		SetFrame(_bigFrame, force: true);
		UpdateTargets();
	}

	private void DragTo()
	{
		if (!Native.GetCursorPos(out var p))
		{
			return;
		}
		System.Drawing.Rectangle bounds = HereScreen.Bounds;
		DpiScale dpi = VisualTreeHelper.GetDpi(this);
		double num = Travel(bounds, EffectiveScale, dpi.DpiScaleX);
		if (!(num < 1.0))
		{
			double num2 = Math.Clamp(_dragFrom + (double)(p.X - _dragStartX) / num, -1.0, 1.0);
			if (Math.Abs(num2) < 0.05)
			{
				num2 = 0.0;
			}
			if (!(Math.Abs(num2 - PosX) < 0.0005))
			{
				PosX = num2;
				SetFrame(_bigFrame, force: true);
				UpdateTargets();
				_x.Snap(_x.Target);
				ApplyGeometry();
			}
		}
	}

	private void UpdateTargets()
	{
		if (_under != WantUnder && !GameGuard.Busy(_hwnd))
		{
			ApplyLayer();
		}
		switch (_mode)
		{
		case Mode.Collapsed:
		{
			double num = CollapsedWidth();
			_w.Target = num + _pullW;
			_h.Target = 36.0 + _pullH;
			_r.Target = (36.0 + _pullH) / 2.0;
			_x.Target = ShiftFor(num + 40.0, 920.0) + _pullX;
			break;
		}
		case Mode.Activity:
			_w.Target = _actW;
			_h.Target = _actH;
			_r.Target = _actH / 2.0;
			_x.Target = ShiftFor(_actW, 920.0);
			break;
		case Mode.Drop:
			_w.Target = 380.0;
			_h.Target = 64.0;
			_r.Target = 32.0;
			_x.Target = ShiftFor(380.0, 920.0);
			break;
		case Mode.Expanded:
		{
			System.Windows.Size size = _page?.PageSize ?? new System.Windows.Size(600.0, 300.0);
			_w.Target = size.Width;
			_h.Target = size.Height;
			_r.Target = 30.0;
			_x.Target = ShiftFor(size.Width, 920.0);
			break;
		}
		case Mode.Hidden:
			_w.Target = 84.0 + _pullW * 2.0;
			_h.Target = 5.0 + _pullH;
			_r.Target = 2.5 + _pullH / 2.0;
			_x.Target = ShiftFor(90.0, 920.0);
			break;
		}
		if (_holiday != null)
		{
			_holiday.Hidden = _mode == Mode.Hidden;
		}
		if (_perch != null)
		{
			_perch.Hidden = _mode == Mode.Hidden;
		}
		StartAnim();
	}

	private void ApplyEffects()
	{
		if (_fxKeep == null)
		{
			_fxKeep = new Effect[3] { Island.Effect, MiniBg.Effect, TabPill.Effect };
		}
		bool flag = DebugOff.Contains("shadow") || Perf.Lite;
		Island.Effect = (flag ? null : _fxKeep[0]);
		MiniBg.Effect = (flag ? null : _fxKeep[1]);
		TabPill.Effect = (flag ? null : _fxKeep[2]);
	}

	public void DebugPicture(string file)
	{
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap((int)Root.ActualWidth, 260, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(Root);
		PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
		pngBitmapEncoder.Frames.Add(BitmapFrame.Create(renderTargetBitmap));
		using FileStream stream = File.Create(file);
		pngBitmapEncoder.Save(stream);
	}

	private void OnLiteChanged()
	{
		ApplyEffects();
		UpdateScreenSnow();
		UpdatePill();
		if (!_rendering)
		{
			ApplyGeometry();
		}
		if (Perf.AutoLite)
		{
			TellLite();
		}
	}

	public async void TellLite()
	{
		while (_mode != 0 || _autoHidden)
		{
			await Task.Delay(700);
		}
		await Task.Delay(500);
		if (Perf.AutoLite)
		{
			ShowActivity("\ue9f5", "#FF9F0A", "Включил облегчённую графику", "Анимации дёргались, убрал эффекты", delegate
			{
				OpenSettings("behavior");
			}, 9.0, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[2]
			{
				("Хорошо", delegate
				{
				}, true),
				("Вернуть эффекты", Perf.RestoreEffects, false)
			});
		}
	}

	private void StartAnim()
	{
		if (new Spring[4] { _w, _h, _r, _x }.Any((Spring s) => Math.Abs(s.Target - s.Value) > 3.0))
		{
			Perf.SetFullSpeed(on: true);
			_calmTimer.Stop();
			_calmTimer.Start();
		}
		if (!_rendering)
		{
			_rendering = true;
			_lastFrame = (_rawFrame = TimeSpan.Zero);
			LagWatch.FrameReset();
			CompositionTarget.Rendering += OnFrame;
		}
	}

	private void OnFrame(object sender, EventArgs e)
	{
		TimeSpan renderingTime = ((RenderingEventArgs)e).RenderingTime;
		if (renderingTime == _lastFrame)
		{
			return;
		}
		LagWatch.Frame(renderingTime);
		if (renderingTime != _rawFrame)
		{
			if (_rawFrame != TimeSpan.Zero)
			{
				Perf.AnimFrame((renderingTime - _rawFrame).TotalMilliseconds, _game.Active || _watch.Fullscreen);
			}
			_rawFrame = renderingTime;
			if (DebugLag && !Perf.Lite)
			{
				Thread.Sleep(45);
			}
		}
		if (!(Perf.FrameMs > 0.0) || !(_lastFrame != TimeSpan.Zero) || !((renderingTime - _lastFrame).TotalMilliseconds < Perf.FrameMs - Perf.VsyncMs / 2.0))
		{
			double num = ((_lastFrame == TimeSpan.Zero) ? (1.0 / 60.0) : (renderingTime - _lastFrame).TotalSeconds);
			if (DebugFrames != null && _lastFrame != TimeSpan.Zero)
			{
				DebugFrames.Add(num * 1000.0);
			}
			_lastFrame = renderingTime;
			num = Math.Clamp(num, 0.001, 1.0 / 24.0);
			int num2 = (int)Math.Ceiling(num / 0.004);
			double dt = num / (double)num2;
			bool flag = false;
			bool flag2 = false;
			bool flag3 = false;
			bool flag4 = false;
			for (int i = 0; i < num2; i++)
			{
				flag = _w.Step(dt);
				flag2 = _h.Step(dt);
				flag3 = _r.Step(dt);
				flag4 = _x.Step(dt);
			}
			_wavePhase += num * 2.4;
			long timestamp = Stopwatch.GetTimestamp();
			ApplyGeometry();
			if (DebugFrames != null)
			{
				DebugGeo += (double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency;
			}
			if (!(flag || flag2 || flag3 || flag4))
			{
				CompositionTarget.Rendering -= OnFrame;
				_rendering = false;
				OnSettled();
			}
		}
	}

	private void ApplyGeometry()
	{
		double num = Math.Max(6.0, _w.Value);
		double num2 = Math.Max(3.0, _h.Value);
		double r = Math.Clamp(_r.Value, 0.0, Math.Min(num, num2) / 2.0);
		double inset = Inset;
		IslandHost.Margin = new Thickness(0.0, (_mode == Mode.Hidden) ? 3.0 : (Settings.Current.EdgeStyle ? (0.0 - inset) : 8.0), 0.0, 0.0);
		IslandHost.Width = num;
		IslandHost.Height = num2 + inset;
		Inner.Margin = new Thickness(0.0, inset, 0.0, 0.0);
		double amp = 0.0;
		double spikes = 0.0;
		if (Settings.Current.LiquidEdge && !Perf.Lite && _mode != Mode.Hidden)
		{
			amp = ((_mode == Mode.Expanded) ? 3.0 : 2.6) + _waveBeat * 5.5 + Math.Min(6.0, (Math.Abs(_h.Velocity) + Math.Abs(_w.Velocity) * 0.35) * 0.012);
			if (_alarm)
			{
				spikes = 4.5 + 1.5 * Math.Sin(_wavePhase * 7.0);
			}
		}
		Geometry geometry = IslandGeometry(num, num2 + inset, r, amp, _wavePhase, spikes);
		Island.Data = geometry;
		_holiday?.Follow(num, num2 + inset);
		_perch?.Follow(num, num2 + inset);
		Glow.Data = geometry;
		_glass?.Follow(num, num2 + inset, inset, _w.Velocity, _h.Velocity);
		if (!DebugOff.Contains("clip"))
		{
			ContentClip.Clip = geometry;
		}
		IslandShift.X = _x.Value;
		if (ExpandedView.Visibility == Visibility.Visible)
		{
			double num3 = (num - ExpandedView.Width) / 2.0;
			ExpandedView.Margin = new Thickness(num3, 0.0, num3, num2 - ExpandedView.Height);
		}
		double num4 = (num - ActivityView.Width) / 2.0;
		ActivityView.Margin = new Thickness(num4, 0.0, num4, 0.0);
		Mini.Measure(new System.Windows.Size(double.PositiveInfinity, 36.0));
		double width = Mini.DesiredSize.Width;
		bool edgeStyle = Settings.Current.EdgeStyle;
		Mini.Margin = new Thickness(0.0, edgeStyle ? (-18) : 8, 0.0, 0.0);
		Mini.Height = (edgeStyle ? 54 : 36);
		MiniContent.Margin = new Thickness(9.0, edgeStyle ? 18 : 0, 12.0, 0.0);
		MiniShift.X = _x.Value + num / 2.0 + 8.0 + width / 2.0;
		if (_side != null)
		{
			_side.Measure(new System.Windows.Size(double.PositiveInfinity, 36.0));
			double width2 = _side.DesiredSize.Width;
			_side.Margin = new Thickness(0.0, edgeStyle ? (-18) : 8, 0.0, 0.0);
			_side.Height = (edgeStyle ? 54 : 36);
			_sideContent.Margin = new Thickness(8.0, edgeStyle ? 18 : 0, 12.0, 0.0);
			_sideShift.X = _x.Value - num / 2.0 - 8.0 - width2 / 2.0;
			bool flag = _sideWanted && (_mode == Mode.Collapsed || _mode == Mode.Activity) && !_autoHidden;
			if (flag != _sideShown)
			{
				_sideShown = flag;
				_side.IsHitTestVisible = flag;
				BackEase easingFunction = new BackEase
				{
					EasingMode = EasingMode.EaseOut,
					Amplitude = 0.4
				};
				_side.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(flag ? 1 : 0, TimeSpan.FromMilliseconds(flag ? 260 : 160)));
				_sideScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(flag ? 1.0 : 0.6, TimeSpan.FromMilliseconds(320L))
				{
					EasingFunction = easingFunction
				});
				_sideScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(flag ? 1.0 : 0.6, TimeSpan.FromMilliseconds(320L))
				{
					EasingFunction = easingFunction
				});
			}
		}
		UpdateRegion();
	}

	private void SetRegionTight(bool on)
	{
		if (_rgnTight != on)
		{
			_rgnTight = on;
			_rgnLast = null;
			_rgnRects = null;
			UpdateRegion();
		}
	}

	private void SetRegionSuppressed(bool on)
	{
		if (_rgnSuppressed != on)
		{
			_rgnSuppressed = on;
			_rgnLast = null;
			UpdateRegion();
		}
	}

	private void UpdateRegion()
	{
		if (!Gpu || _hwnd == IntPtr.Zero || Root.ActualWidth <= 0.0)
		{
			return;
		}
		if (_rgnSet && !_urgentToast && GameGuard.Exclusive)
		{
			_rgnLater = true;
			return;
		}
		_rgnLater = false;
		_rgnSet = true;
		List<Rect> rects = new List<Rect>();
		double rootW;
		if (!_rgnSuppressed)
		{
			rootW = Root.ActualWidth;
			double num = rootW / 2.0 + _x.Value;
			bool flag = _holiday != null && _holiday.Visibility == Visibility.Visible;
			double num2 = Math.Max(_w.Value, _w.Target) * 1.04;
			double num3 = Math.Max(_h.Value, _h.Target) + Inset;
			double top = IslandHost.Margin.Top;
			double num4 = (flag ? 40 : 30);
			double num5 = (flag ? 46 : 36);
			if (_rgnTight)
			{
				num4 = 2.0;
				num5 = (flag ? 20 : 2);
			}
			else if (_mode == Mode.Hidden && !_rendering)
			{
				num4 = (num5 = 6.0);
			}
			rects.Add(new Rect(num - num2 / 2.0 - num4, 0.0, num2 + num4 * 2.0, Math.Max(0.0, top + num3 * 1.04 + num5)));
			if (_perch != null && !_perch.Drawn.IsEmpty)
			{
				Rect drawn = _perch.Drawn;
				drawn.Inflate(8.0, 8.0);
				rects.Add(drawn);
			}
			if (_perch != null && _perch.Visibility == Visibility.Visible)
			{
				Rect rect = _perch.AreaFor(_w.Value, _h.Value + Inset);
				Rect rect2 = _perch.AreaFor(_w.Target, _h.Target + Inset);
				if (!rect.IsEmpty || !rect2.IsEmpty)
				{
					Rect item = Rect.Union(rect, rect2);
					item.Inflate(10.0, 10.0);
					rects.Add(item);
				}
			}
			Bubble(Mini, MiniShift.X);
			if (_side != null)
			{
				Bubble(_side, _sideShift.X);
			}
		}
		if (_rendering && _rgnRects != null && !_rgnSuppressed)
		{
			if (rects.All((Rect r) => _rgnRects.Any((Rect o) => o.Contains(r))))
			{
				return;
			}
			rects.AddRange(_rgnRects);
		}
		_rgnRects = rects;
		DpiScale dpi = VisualTreeHelper.GetDpi(this);
		double num6 = Math.Max(EffectiveScale, RootScale.ScaleX);
		double num7 = num6 * dpi.DpiScaleX;
		double num8 = num6 * dpi.DpiScaleY;
		int[] array = new int[rects.Count * 4];
		for (int i = 0; i < rects.Count; i++)
		{
			array[i * 4] = (int)Math.Floor(rects[i].Left * num7);
			array[i * 4 + 1] = (int)Math.Floor(rects[i].Top * num8);
			array[i * 4 + 2] = (int)Math.Ceiling(rects[i].Right * num7);
			array[i * 4 + 3] = (int)Math.Ceiling(rects[i].Bottom * num8);
		}
		DebugRects = rects;
		if (_rgnLast == null || _rgnLast.Length != array.Length || !((ReadOnlySpan<int>)_rgnLast).SequenceEqual((ReadOnlySpan<int>)array))
		{
			_rgnLast = array;
			IntPtr intPtr = Native.CreateRectRgn(0, 0, 0, 0);
			for (int j = 0; j < rects.Count; j++)
			{
				IntPtr intPtr2 = Native.CreateRectRgn(array[j * 4], array[j * 4 + 1], array[j * 4 + 2], array[j * 4 + 3]);
				Native.CombineRgn(intPtr, intPtr, intPtr2, 2);
				Native.DeleteObject(intPtr2);
			}
			long timestamp = Stopwatch.GetTimestamp();
			if (Native.SetWindowRgn(_hwnd, intPtr, redraw: true) == 0)
			{
				Native.DeleteObject(intPtr);
			}
			if (DebugFrames != null)
			{
				DebugRgn += (double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency;
				DebugRgnCount++;
			}
		}
		void Bubble(FrameworkElement el, double shiftX)
		{
			if (el != null && (!(el.Opacity < 0.01) || el.IsHitTestVisible))
			{
				double num9 = el.DesiredSize.Width + (double)(_rgnTight ? 6 : 50);
				double num10 = el.Height + (double)(_rgnTight ? 4 : 40);
				rects.Add(new Rect(rootW / 2.0 + shiftX - num9 / 2.0, 0.0, num9, Math.Max(0.0, el.Margin.Top) + num10));
			}
		}
	}

	private void BuildSide()
	{
		_side = new Grid
		{
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Top,
			Height = 36.0,
			Opacity = 0.0,
			IsHitTestVisible = false,
			Cursor = System.Windows.Input.Cursors.Hand,
			RenderTransformOrigin = new System.Windows.Point(0.5, 0.5)
		};
		_sideScale = new ScaleTransform(0.6, 0.6);
		_sideShift = new TranslateTransform();
		TransformGroup transformGroup = new TransformGroup();
		transformGroup.Children.Add(_sideScale);
		transformGroup.Children.Add(_sideShift);
		_side.RenderTransform = transformGroup;
		Border border = new Border
		{
			CornerRadius = new CornerRadius(18.0),
			BorderThickness = new Thickness(1.0),
			Effect = (Perf.Lite ? null : new DropShadowEffect
			{
				BlurRadius = 18.0,
				ShadowDepth = 4.0,
				Direction = 270.0,
				Opacity = 0.4,
				Color = Colors.Black,
				RenderingBias = RenderingBias.Performance
			})
		};
		border.SetResourceReference(Border.BackgroundProperty, "GlassBrush");
		border.SetResourceReference(Border.BorderBrushProperty, "GlassBorderBrush");
		_side.Children.Add(border);
		_sideContent = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(8.0, 0.0, 12.0, 0.0)
		};
		Grid grid = new Grid
		{
			Width = 20.0,
			Height = 20.0
		};
		_sideArt = new Border
		{
			CornerRadius = new CornerRadius(6.0)
		};
		_sideGlyph = new TextBlock
		{
			FontSize = 13.0,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		_sideGlyph.SetResourceReference(TextBlock.FontFamilyProperty, "IconFont");
		grid.Children.Add(_sideArt);
		grid.Children.Add(_sideGlyph);
		_sideContent.Children.Add(grid);
		_sideText = new TextBlock
		{
			FontSize = 12.5,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
			MaxWidth = 190.0,
			TextTrimming = TextTrimming.CharacterEllipsis,
			VerticalAlignment = VerticalAlignment.Center
		};
		_sideText.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		_sideText.SetResourceReference(TextBlock.FontFamilyProperty, "UiFont");
		_sideContent.Children.Add(_sideText);
		_side.Children.Add(_sideContent);
		_side.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e)
		{
			if (_sidePage != null)
			{
				Expand(_sidePage);
			}
			else
			{
				Expand(DefaultPage());
			}
			e.Handled = true;
		};
		Root.Children.Insert(Root.Children.IndexOf(Mini) + 1, _side);
	}

	private void UpdateSide(string text, string glyph, string color, ImageSource art, IIslandPage page)
	{
		if (_side == null)
		{
			BuildSide();
		}
		_sideWanted = !string.IsNullOrEmpty(text);
		_sidePage = page;
		if (!_sideWanted)
		{
			ApplyGeometry();
			return;
		}
		_sideText.Text = text;
		_sideArt.Background = ((art != null) ? new ImageBrush(art)
		{
			Stretch = Stretch.UniformToFill
		} : null);
		_sideGlyph.Text = glyph ?? "";
		_sideGlyph.Foreground = new SolidColorBrush(ThemeManager.C(color));
		ApplyGeometry();
	}

	private void OnSettled()
	{
		_rgnLast = null;
		UpdateRegion();
		if (_mode != Mode.Expanded)
		{
			if (ExpandedView.Visibility == Visibility.Visible && ExpandedView.Opacity < 0.05)
			{
				ExpandedView.Visibility = Visibility.Collapsed;
			}
			if (!ReturnHome())
			{
				SetFrame(big: false);
			}
		}
	}

	private static void Fade(UIElement el, double to, double ms = 160.0, double delay = 0.0)
	{
		ms *= Perf.AnimK;
		delay *= Perf.AnimK;
		DoubleAnimation animation = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms))
		{
			BeginTime = TimeSpan.FromMilliseconds(delay),
			EasingFunction = new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			}
		};
		el.IsHitTestVisible = to > 0.5;
		el.BeginAnimation(UIElement.OpacityProperty, animation);
	}

	private void ShowView(UIElement view)
	{
		UIElement[] array = new UIElement[4] { CollapsedView, ActivityView, DropView, ExpandedView };
		foreach (UIElement uIElement in array)
		{
			if (uIElement == view)
			{
				Fade(uIElement, 1.0, (uIElement == ExpandedView) ? 220 : 180, (uIElement == ExpandedView) ? 90 : 70);
			}
			else
			{
				Fade(uIElement, 0.0, 110.0);
			}
		}
	}

	private void IdleTrim()
	{
		if (_mode == Mode.Collapsed && !((DateTime.Now - _lastUse).TotalMinutes < 3.0) && !(_lastTrim > _lastUse))
		{
			_lastTrim = DateTime.Now;
			Perf.Trim();
		}
	}

	private void GoCollapsed()
	{
		_lastUse = DateTime.Now;
		if (_mode != Mode.Hidden)
		{
			bool num = _mode == Mode.Expanded;
			if (num && _page == ClaudeP)
			{
				ClaudeP.CancelAll();
			}
			_mode = Mode.Collapsed;
			_hoverExpanded = false;
			if (num)
			{
				_page?.OnHidden();
			}
			_tabIdx = -1;
			ShowView(CollapsedView);
			Island.Opacity = 1.0;
			UpdatePill();
			UpdateTargets();
			EndToastPeek();
		}
	}

	public void Collapse()
	{
		GoCollapsed();
	}

	private IIslandPage DefaultPage()
	{
		switch (Settings.Current.OpenOnExpand ?? "music")
		{
		case "player":
			return Music;
		case "last":
			return _lastPage ?? Home;
		case "home":
			return Home;
		default:
		{
			IIslandPage result;
			if (!Hub.Media.IsPlaying || !Hub.Media.HasMedia)
			{
				IIslandPage home = Home;
				result = home;
			}
			else
			{
				IIslandPage home = Music;
				result = home;
			}
			return result;
		}
		}
	}

	public string ProPageName(IIslandPage p)
	{
		if (p != null)
		{
			if (p != NotesP)
			{
				if (p != CalendarP)
				{
					if (p != Launcher)
					{
						if (p != DropP)
						{
							if (p != GameP)
							{
								if (p != OcrP)
								{
									return null;
								}
								return "Текст с экрана и перевод";
							}
							return "Игры";
						}
						return "Файлы на острове";
					}
					return "Поиск программ";
				}
				return "Календарь";
			}
			return "Заметки";
		}
		return null;
	}

	private void OnProChanged()
	{
		try
		{
			Pro.RestoreLook();
			ThemeManager.Apply();
			Settings.RaiseChanged();
			Hub.Widgets?.ApplyPro();
			if (!Pro.Has && _mode == Mode.Expanded && ProPageName(_page) != null)
			{
				GoCollapsed();
			}
			if (!Pro.Has && LiveSubs.Running)
			{
				LiveSubs.Stop();
			}
			if (_hwnd != IntPtr.Zero)
			{
				RegisterHotkeys();
			}
			if (Pro.Has && !App.TestMode)
			{
				PhoneRemote.Start();
			}
			else
			{
				PhoneRemote.Stop();
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	public void Expand(IIslandPage page, bool activate = true)
	{
		if (page == null || (_mode != Mode.Expanded && GameGuard.Exclusive))
		{
			return;
		}
		if (!Pro.Has)
		{
			string text = ProPageName(page);
			if (text != null)
			{
				Pro.Require(text);
				return;
			}
		}
		if (_alarm)
		{
			SilenceAlarm();
			ApplyGeometry();
		}
		_hold = false;
		_hideAfterToast = false;
		_urgentToast = false;
		if (_toastPeek)
		{
			_peeking = true;
			_peekLeave = null;
			_peekStart = null;
			SetAutoHidden(hide: false);
		}
		if (_pages.Contains(page))
		{
			_lastPage = page;
		}
		if (_mode == Mode.Hidden)
		{
			_mode = Mode.Collapsed;
			Island.Opacity = 1.0;
		}
		_actTimer.Stop();
		Stopwatch esw = Stopwatch.StartNew();
		StringBuilder etl = new StringBuilder();
		SetFrame(big: true);
		EM("frame");
		IIslandPage page2 = _page;
		bool flag = _mode == Mode.Expanded && _page != page;
		if (_page != page || _mode != Mode.Expanded)
		{
			if (flag)
			{
				_page?.OnHidden();
			}
			_page = page;
			ShowInHost(page);
			EM("host");
			page.OnShown();
			EM("shown");
		}
		bool flag2 = page == Launcher || page == ClaudeP || page == PromoP;
		Header.Visibility = (flag2 ? Visibility.Collapsed : Visibility.Visible);
		UpdateHeader();
		EM("header");
		ExpandedView.Width = page.PageSize.Width;
		ExpandedView.Height = page.PageSize.Height;
		ExpandedView.Visibility = Visibility.Visible;
		SetFrame(big: true);
		if (flag)
		{
			int num = _pages.IndexOf(page2);
			int num2 = _pages.IndexOf(page);
			double num3 = ((num >= 0 && num2 >= 0) ? Math.Sign(num2 - num) : 0);
			if (num == _pages.Count - 1 && num2 == 0)
			{
				num3 = 1.0;
			}
			if (num == 0 && num2 == _pages.Count - 1)
			{
				num3 = -1.0;
			}
			TranslateTransform translateTransform = new TranslateTransform();
			PageHost.RenderTransform = translateTransform;
			translateTransform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(num3 * 44.0, 0.0, TimeSpan.FromMilliseconds(340.0 * Perf.AnimK))
			{
				EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseOut
				}
			});
			PageHost.Opacity = 0.0;
			Fade(PageHost, 1.0, 260.0, 30.0);
			CachePageFor(TimeSpan.FromMilliseconds(380.0 * Perf.AnimK));
		}
		else
		{
			PageHost.Opacity = 1.0;
			PageHost.RenderTransform = null;
		}
		_mode = Mode.Expanded;
		ShowView(ExpandedView);
		EM("view");
		UpdateTargets();
		EM("targets");
		if (!KeepGameFocus() && activate)
		{
			Activate();
			Native.SetForegroundWindow(_hwnd);
		}
		if (!flag)
		{
			HeaderEyes.Happy();
		}
		if (esw.ElapsedMilliseconds >= 30)
		{
			Log.Write("expand slow " + page.GetType().Name + ": " + etl);
		}
		void EM(string n)
		{
			etl.Append(n + " " + esw.ElapsedMilliseconds + " ");
		}
	}

	public async void DebugTrimBench()
	{
		StringBuilder sb = new StringBuilder();
		bool[] array = new bool[4] { false, true, false, true };
		foreach (bool trim in array)
		{
			Expand(Home, activate: false);
			await Task.Delay(600);
			Collapse();
			await Task.Delay(800);
			if (trim)
			{
				Perf.Trim();
			}
			await Task.Delay(500);
			Stopwatch sw = Stopwatch.StartNew();
			long last = 0L;
			long maxGap = 0L;
			int frames = 0;
			EventHandler h = delegate
			{
				long elapsedMilliseconds = sw.ElapsedMilliseconds;
				if (elapsedMilliseconds < 450)
				{
					frames++;
					maxGap = Math.Max(maxGap, elapsedMilliseconds - last);
					last = elapsedMilliseconds;
				}
			};
			CompositionTarget.Rendering += h;
			Expand(Home, activate: false);
			await Task.Delay(600);
			CompositionTarget.Rendering -= h;
			sb.AppendLine((trim ? "после отдачи памяти" : "обычно            ") + $": кадров {frames} за 450 мс, самая длинная пауза {maxGap} мс");
			Collapse();
			await Task.Delay(800);
		}
		File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "vw_trim.txt"), sb.ToString(), Encoding.UTF8);
	}

	public async void DebugClickBench()
	{
		StringBuilder sb = new StringBuilder();
		Stopwatch sw = Stopwatch.StartNew();
		long last = 0L;
		long maxGap = 0L;
		int frames = 0;
		List<long> gaps = new List<long>();
		EventHandler h = delegate
		{
			long elapsedMilliseconds = sw.ElapsedMilliseconds;
			frames++;
			long num = elapsedMilliseconds - last;
			if (num > 40)
			{
				gaps.Add(num);
			}
			maxGap = Math.Max(maxGap, num);
			last = elapsedMilliseconds;
		};
		CompositionTarget.Rendering += h;
		for (int i = 0; i < 15; i++)
		{
			IslandWindow islandWindow = this;
			IIslandPage page;
			if (i % 2 != 0)
			{
				IIslandPage music = Music;
				page = music;
			}
			else
			{
				IIslandPage music = Home;
				page = music;
			}
			islandWindow.Expand(page, activate: false);
			await Task.Delay(180);
			Collapse();
			await Task.Delay(180);
		}
		CompositionTarget.Rendering -= h;
		StringBuilder stringBuilder = sb;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(41, 5, stringBuilder);
		handler.AppendFormatted(sw.ElapsedMilliseconds);
		handler.AppendLiteral(" ms, frames ");
		handler.AppendFormatted(frames);
		handler.AppendLiteral(", max gap ");
		handler.AppendFormatted(maxGap);
		handler.AppendLiteral(" ms, gaps>40ms: ");
		handler.AppendFormatted(gaps.Count);
		handler.AppendLiteral(" [");
		handler.AppendFormatted(string.Join(",", gaps));
		handler.AppendLiteral("]");
		stringBuilder.AppendLine(ref handler);
		File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "vw_click.txt"), sb.ToString());
	}

	public async void DebugSwitchBench()
	{
		StringBuilder sb = new StringBuilder();
		for (int round = 0; round < 3; round++)
		{
			for (int i = 0; i < _pages.Count; i++)
			{
				Stopwatch sw = Stopwatch.StartNew();
				long last = 0L;
				long maxGap = 0L;
				int frames = 0;
				EventHandler h = delegate
				{
					long elapsedMilliseconds2 = sw.ElapsedMilliseconds;
					if (elapsedMilliseconds2 < 450)
					{
						frames++;
						maxGap = Math.Max(maxGap, elapsedMilliseconds2 - last);
						last = elapsedMilliseconds2;
					}
				};
				CompositionTarget.Rendering += h;
				Expand(i, activate: false);
				long tShown = sw.ElapsedMilliseconds;
				await base.Dispatcher.InvokeAsync(delegate
				{
				}, DispatcherPriority.Render);
				long tRender = sw.ElapsedMilliseconds;
				await base.Dispatcher.InvokeAsync(delegate
				{
				}, DispatcherPriority.ContextIdle);
				long elapsedMilliseconds = sw.ElapsedMilliseconds;
				StringBuilder stringBuilder = sb;
				StringBuilder stringBuilder2 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(24, 5, stringBuilder);
				handler.AppendLiteral("r");
				handler.AppendFormatted(round);
				handler.AppendLiteral(" ");
				handler.AppendFormatted<string>(_pages[i].GetType().Name, -16);
				handler.AppendLiteral(" expand ");
				handler.AppendFormatted(tShown, 4);
				handler.AppendLiteral(" render ");
				handler.AppendFormatted(tRender, 4);
				handler.AppendLiteral(" idle ");
				handler.AppendFormatted(elapsedMilliseconds, 4);
				stringBuilder2.AppendLine(ref handler);
				await Task.Delay(700);
				CompositionTarget.Rendering -= h;
				stringBuilder = sb;
				StringBuilder stringBuilder3 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(34, 2, stringBuilder);
				handler.AppendLiteral("     frames ");
				handler.AppendFormatted(frames);
				handler.AppendLiteral(" in 450ms, max gap ");
				handler.AppendFormatted(maxGap);
				handler.AppendLiteral(" ms");
				stringBuilder3.AppendLine(ref handler);
			}
		}
		File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "vw_bench.txt"), sb.ToString());
	}

	private void CachePageFor(TimeSpan t)
	{
		double dpiScaleX = VisualTreeHelper.GetDpi(this).DpiScaleX;
		PageHost.CacheMode = new BitmapCache(dpiScaleX)
		{
			SnapsToDevicePixels = true
		};
		if (_cacheTimer == null)
		{
			_cacheTimer = new DispatcherTimer(DispatcherPriority.Background);
			_cacheTimer.Tick += delegate
			{
				_cacheTimer.Stop();
				PageHost.CacheMode = null;
			};
		}
		_cacheTimer.Stop();
		_cacheTimer.Interval = t;
		_cacheTimer.Start();
	}

	private void ShowInHost(IIslandPage page)
	{
		UIElement uIElement = (UIElement)page;
		if (!PageHost.Children.Contains(uIElement))
		{
			PageHost.Children.Add(uIElement);
		}
		foreach (UIElement child in PageHost.Children)
		{
			child.Visibility = ((child != uIElement) ? Visibility.Collapsed : Visibility.Visible);
		}
	}

	public void Expand(int index, bool activate = true)
	{
		Expand(_pages[Math.Clamp(index, 0, _pages.Count - 1)], activate);
	}

	public void RefreshSize()
	{
		if (_mode == Mode.Expanded && _page != null)
		{
			ExpandedView.Width = _page.PageSize.Width;
			ExpandedView.Height = _page.PageSize.Height;
			SetFrame(big: true);
			UpdateTargets();
		}
	}

	public void RefreshSizeIfNeeded()
	{
		if (_mode == Mode.Expanded && _page != null)
		{
			System.Windows.Size pageSize = _page.PageSize;
			if (Math.Abs(pageSize.Height - ExpandedView.Height) > 1.0 || Math.Abs(pageSize.Width - ExpandedView.Width) > 1.0)
			{
				RefreshSize();
			}
		}
	}

	public string DebugSizes()
	{
		return $"{_page?.Title}: expanded {ExpandedView.Height:0} page {_page?.PageSize.Height:0} frame {600}";
	}

	public void OpenLauncher()
	{
		if (_mode == Mode.Expanded && _page == Launcher)
		{
			GoCollapsed();
		}
		else if (!GameGuard.Exclusive)
		{
			if (!Pro.Has)
			{
				Pro.Require(ProPageName(Launcher));
				return;
			}
			Expand(Launcher);
			Launcher.FocusInput();
		}
	}

	public void ToggleHidden()
	{
		if (!_inGame || _mode == Mode.Hidden || (!_autoHidden && (!Native.ExclusiveGame || !FgOnIslandScreen())))
		{
			if (_autoHidden && !_inGame && _mode != Mode.Hidden)
			{
				_peeking = true;
				_peekLeave = null;
				_peekStart = null;
				SetAutoHidden(hide: false);
				Expand(Home);
			}
			else if (_mode == Mode.Hidden)
			{
				_mode = Mode.Collapsed;
				Island.Opacity = 1.0;
				ShowView(CollapsedView);
				UpdatePill();
				UpdateTargets();
				PillEyes.Happy();
			}
			else
			{
				HideNow();
			}
		}
	}

	public void ShowYourself(bool asked = false)
	{
		if (_mode == Mode.Expanded)
		{
			Native.SetWindowPos(_hwnd, Native.HWND_TOPMOST, 0, 0, 0, 0, 19u);
			return;
		}
		bool flag = _autoHidden && !_inGame;
		if (_mode == Mode.Hidden)
		{
			ToggleHidden();
		}
		SetFrame(_bigFrame, force: true);
		if (asked)
		{
			ShowActivity(null, "#30D158", "Я здесь", null, null, 2.5, force: true, null, eyes: true, null, round: false, claude: false, null, startled: false, urgent: true);
		}
		else
		{
			ShowActivity(null, "#30D158", "Остров уже работает", flag ? "Здесь он прячется сам, это меняется в настройках" : "Он всегда здесь, вверху экрана", null, 5.0, force: true, null, eyes: true, null, round: false, claude: false, null, startled: false, urgent: true);
		}
	}

	public void HideNow()
	{
		if (_mode != Mode.Hidden)
		{
			if (_mode == Mode.Expanded)
			{
				_page?.OnHidden();
			}
			_actTimer.Stop();
			_mode = Mode.Hidden;
			UIElement[] array = new UIElement[4] { CollapsedView, ActivityView, DropView, ExpandedView };
			for (int i = 0; i < array.Length; i++)
			{
				Fade(array[i], 0.0, 90.0);
			}
			Island.Opacity = 0.75;
			UpdateTargets();
		}
	}

	private void UpdateScreenSnow()
	{
		bool flag = Holiday.Active && Settings.Current.ScreenSnow && !StartGuard.SafeMode;
		IntPtr foregroundWindow = Native.GetForegroundWindow();
		bool flag2 = foregroundWindow == IntPtr.Zero || Screen.FromHandle(foregroundWindow).DeviceName == IslandScreen.DeviceName;
		bool flag3 = (_autoHidden || _inGame || (_watch?.Fullscreen ?? false)) && flag2;
		_snowLater = !flag3 && flag && GameGuard.Anywhere;
		if (!_snowLater)
		{
			DesktopSnowWindow.Pause(flag3);
			if (flag)
			{
				DesktopSnowWindow.Start();
			}
			else if (DesktopSnowWindow.Running)
			{
				DesktopSnowWindow.Stop();
			}
		}
	}

	[DllImport("user32.dll")]
	private static extern bool IsZoomed(IntPtr h);

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

	private void MaximizedTick()
	{
		bool flag = false;
		bool browserHidden = false;
		Settings current = Settings.Current;
		if ((current.HideWhenMaximized || current.HideInBrowser) && !_watch.Fullscreen && _mode != Mode.Expanded)
		{
			IntPtr foregroundWindow = Native.GetForegroundWindow();
			if (foregroundWindow != IntPtr.Zero)
			{
				GetWindowThreadProcessId(foregroundWindow, out var pid);
				bool num = pid == Environment.ProcessId;
				bool flag2 = Native.MonitorFromWindow(foregroundWindow, 2u) == Native.MonitorFromWindow(_hwnd, 2u);
				if (!num && flag2)
				{
					if (current.HideInBrowser && _watch.FgPid == (int)pid && Browsers.Contains(_watch.FgName) && CoversIsland(foregroundWindow) && (!current.BrowserHideNear || CursorNearIsland(_maxHidden && _browserHidden)))
					{
						browserHidden = (flag = true);
					}
					else if (current.HideWhenMaximized && IsZoomed(foregroundWindow))
					{
						flag = true;
					}
				}
			}
		}
		if (flag && !_maxHidden && !_autoHidden && !_peeking)
		{
			_maxHidden = true;
			_browserHidden = browserHidden;
			SetAutoHidden(hide: true);
		}
		else if (flag && _maxHidden)
		{
			_browserHidden = browserHidden;
		}
		else if ((flag || !_maxHidden || _watch.Fullscreen || _mode == Mode.Expanded || (!GameGuard.Busy(_hwnd) && FgKnown())) && !flag && _maxHidden)
		{
			_maxHidden = false;
			_browserHidden = false;
			_peeking = false;
			if (!_watch.Fullscreen)
			{
				SetAutoHidden(hide: false);
			}
		}
	}

	private bool FgKnown()
	{
		IntPtr foreground = GameGuard.Foreground;
		if (foreground == IntPtr.Zero)
		{
			return true;
		}
		GetWindowThreadProcessId(foreground, out var pid);
		bool flag = pid == Environment.ProcessId || _watch.FgPid == (int)pid;
		if (!flag)
		{
			bool flag2;
			switch (Native.ClassName(foreground))
			{
			case "Progman":
			case "WorkerW":
			case "Shell_TrayWnd":
			case "Shell_SecondaryTrayWnd":
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = flag2;
		}
		return flag;
	}

	private bool CursorNearIsland(bool hidden)
	{
		if (!Native.GetCursorPos(out var p))
		{
			return false;
		}
		System.Drawing.Rectangle bounds = HereScreen.Bounds;
		DpiScale dpi = VisualTreeHelper.GetDpi(this);
		double num = dpi.DpiScaleY * EffectiveScale;
		double num2 = IslandCenterPhys(dpi.DpiScaleX);
		double num3 = Math.Max(IslandHost.ActualWidth, 120.0) / 2.0 * num + (double)(hidden ? 300 : 160) * dpi.DpiScaleX;
		double num4 = (double)bounds.Top + Math.Max(IslandHost.ActualHeight, 32.0) * num + (double)(hidden ? 120 : 45) * dpi.DpiScaleY;
		if (p.Y >= bounds.Top && (double)p.Y < num4 && (double)p.X > num2 - num3)
		{
			return (double)p.X < num2 + num3;
		}
		return false;
	}

	private bool CoversIsland(IntPtr w)
	{
		if (!Native.GetWindowRect(w, out var r))
		{
			return false;
		}
		System.Drawing.Rectangle bounds = HereScreen.Bounds;
		DpiScale dpi = VisualTreeHelper.GetDpi(this);
		double num = dpi.DpiScaleY * EffectiveScale;
		double num2 = IslandCenterPhys(dpi.DpiScaleX);
		double num3 = (double)bounds.Top + (IslandHost.ActualHeight + 20.0) * num;
		if ((double)r.Top < num3 && r.Bottom > bounds.Top && (double)r.Left < num2 + 120.0 * num)
		{
			return (double)r.Right > num2 - 120.0 * num;
		}
		return false;
	}

	private void PeekTick()
	{
		if (!Settings.Current.RevealInFullscreen && _mode != Mode.Expanded)
		{
			if (_peeking)
			{
				_peeking = false;
				if (_watch.Fullscreen || _maxHidden)
				{
					SetAutoHidden(hide: true);
				}
			}
		}
		else
		{
			if ((_inGame && !_peeking) || (_browserHidden && !_peeking) || (!_autoHidden && !_peeking) || !Native.GetCursorPos(out var p))
			{
				return;
			}
			System.Drawing.Rectangle bounds = HereScreen.Bounds;
			DpiScale dpi = VisualTreeHelper.GetDpi(this);
			double num = dpi.DpiScaleX * EffectiveScale;
			double num2 = IslandCenterPhys(dpi.DpiScaleX);
			DateTime valueOrDefault;
			if (!_peeking)
			{
				if (p.Y > bounds.Top + 2 || !(Math.Abs((double)p.X - num2) < 240.0 * num))
				{
					_peekStart = null;
					return;
				}
				valueOrDefault = _peekStart.GetValueOrDefault();
				if (!_peekStart.HasValue)
				{
					valueOrDefault = DateTime.Now;
					_peekStart = valueOrDefault;
				}
				if ((DateTime.Now - _peekStart.Value).TotalMilliseconds > 220.0)
				{
					_peeking = true;
					_peekLeave = null;
					_peekStart = null;
					SetAutoHidden(hide: false);
				}
				return;
			}
			if (!_watch.Fullscreen && !_maxHidden)
			{
				_peeking = false;
				return;
			}
			double num3 = (IslandHost.ActualWidth / 2.0 + 60.0) * num;
			double num4 = (IslandHost.ActualHeight + 70.0) * num;
			if ((Math.Abs((double)p.X - num2) < num3 && (double)p.Y < (double)bounds.Top + num4) || _mode == Mode.Expanded)
			{
				_peekLeave = null;
				return;
			}
			valueOrDefault = _peekLeave.GetValueOrDefault();
			if (!_peekLeave.HasValue)
			{
				valueOrDefault = DateTime.Now;
				_peekLeave = valueOrDefault;
			}
			if ((DateTime.Now - _peekLeave.Value).TotalMilliseconds > 900.0)
			{
				_peeking = false;
				_peekLeave = null;
				SetAutoHidden(hide: true);
			}
		}
	}

	public async Task<string> DebugFrameShift()
	{
		List<string> seen = new List<string>();
		for (int i = 0; i < 240; i++)
		{
			if (i == 20 || i == 140)
			{
				Expand(Home);
			}
			if (i == 80 || i == 200)
			{
				GoCollapsed();
			}
			Native.GetWindowRect(_hwnd, out var r);
			string text = $"x={r.Left} ширина={r.Right - r.Left} высота={r.Bottom - r.Top}";
			if (seen.Count != 0)
			{
				if (!(seen[seen.Count - 1] != text))
				{
					goto IL_0174;
				}
			}
			seen.Add(text);
			goto IL_0174;
			IL_0174:
			await Task.Delay(16);
		}
		return string.Join("\r\n", seen) + "\r\n";
	}

	public async Task<string> DebugAlerts()
	{
		StringBuilder sb = new StringBuilder();
		GoCollapsed();
		await Task.Delay(700);
		bool ig = _inGame;
		bool mh = _maxHidden;
		_inGame = true;
		SetAutoHidden(hide: true);
		await Task.Delay(500);
		await Try("игра, срочная", urgent: true, want: true);
		await Try("игра, обычная", urgent: false, want: false);
		_inGame = false;
		_maxHidden = true;
		await Try("браузер, обычная", urgent: false, !_watch.Fullscreen);
		_maxHidden = mh;
		_inGame = ig;
		SetAutoHidden(hide: false);
		await Task.Delay(500);
		HideNow();
		await Task.Delay(700);
		await Try("спрятан вручную, срочная", urgent: true, want: true);
		await Try("спрятан вручную, обычная", urgent: false, want: false);
		return sb.ToString();
		bool Seen()
		{
			if (((ulong)(nint)Native.GetWindowLongPtr(_hwnd, -16) & 0x10000000uL) != 0L && Root.Opacity > 0.9)
			{
				return _mode == Mode.Activity;
			}
			return false;
		}
		async Task Try(string what, bool urgent, bool want)
		{
			ShowActivity("\ue7e8", "#30D158", "Проверка", what, null, 1.2, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent);
			await Task.Delay(700);
			bool seen = Seen();
			await Task.Delay(2600);
			bool flag = !Seen() && (_mode == Mode.Hidden || !_autoHidden || ((ulong)(nint)Native.GetWindowLongPtr(_hwnd, -16) & 0x10000000uL) == 0L || Root.Opacity < 0.1);
			StringBuilder stringBuilder = sb;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(34, 5, stringBuilder);
			handler.AppendFormatted(what);
			handler.AppendLiteral(": видна=");
			handler.AppendFormatted(seen);
			handler.AppendLiteral(" (нужно ");
			handler.AppendFormatted(want);
			handler.AppendLiteral("), потом спрятан=");
			handler.AppendFormatted(flag);
			handler.AppendLiteral(" ");
			handler.AppendFormatted((seen == want && flag) ? "OK" : "ОШИБКА");
			stringBuilder.AppendLine(ref handler);
		}
	}

	public async Task<string> DebugOpacity()
	{
		StringBuilder sb = new StringBuilder();
		int was = Settings.Current.IslandOpacity;
		StringBuilder stringBuilder = sb;
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(15, 3, stringBuilder);
		handler.AppendLiteral("gpu=");
		handler.AppendFormatted(Gpu);
		handler.AppendLiteral(" mode=");
		handler.AppendFormatted(_mode);
		handler.AppendLiteral(" до: ");
		handler.AppendFormatted(WinOpacity, "0.00");
		stringBuilder2.AppendLine(ref handler);
		SetAutoHidden(hide: true);
		await Task.Delay(600);
		stringBuilder = sb;
		StringBuilder stringBuilder3 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(9, 1, stringBuilder);
		handler.AppendLiteral("спрятан: ");
		handler.AppendFormatted(Root.Opacity, "0.00");
		stringBuilder3.AppendLine(ref handler);
		SetAutoHidden(hide: false);
		await Task.Delay(600);
		stringBuilder = sb;
		StringBuilder stringBuilder4 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(10, 1, stringBuilder);
		handler.AppendLiteral("вернулся: ");
		handler.AppendFormatted(WinOpacity, "0.00");
		stringBuilder4.AppendLine(ref handler);
		int[] array = new int[3] { 30, 70, 100 };
		foreach (int v in array)
		{
			Settings.Current.IslandOpacity = v;
			await Task.Delay(1500);
			stringBuilder = sb;
			StringBuilder stringBuilder5 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(11, 2, stringBuilder);
			handler.AppendLiteral("ползунок ");
			handler.AppendFormatted(v);
			handler.AppendLiteral(": ");
			handler.AppendFormatted(WinOpacity, "0.00");
			stringBuilder5.AppendLine(ref handler);
		}
		Settings.Current.IslandOpacity = was;
		return sb.ToString();
	}

	public async Task Folded()
	{
		for (int i = 0; i < 30; i++)
		{
			if (_mode == Mode.Expanded)
			{
				break;
			}
			if (!(_h.Value > _h.Target + 12.0))
			{
				break;
			}
			await Task.Delay(50);
		}
		await base.Dispatcher.InvokeAsync(delegate
		{
		}, DispatcherPriority.ContextIdle);
	}

	private void SetAutoHidden(bool hide)
	{
		if (_autoHidden == hide)
		{
			return;
		}
		_autoHidden = hide;
		_toastPeek = false;
		_showLater = false;
		if (hide)
		{
			CloseToolTips();
		}
		Season.Paused = hide;
		_holiday.Paused = hide;
		_perch.Paused = hide;
		_perch.InvalidateVisual();
		UpdateScreenSnow();
		UpdateReactive();
		Hub.Pet?.SetHidden(hide);
		UpdateMini();
		if (hide && _mode == Mode.Expanded)
		{
			GoCollapsed();
		}
		if (!hide)
		{
			if (GameGuard.Busy(_hwnd) && !_peeking)
			{
				_showLater = true;
				if (Native.ExclusiveGame)
				{
					_underGame = _inGame;
				}
			}
			else
			{
				ShowWindowNative(_hwnd, 8);
				ApplyLayer();
			}
		}
		double to = (hide ? 0.0 : ((Gpu && _mode != Mode.Expanded) ? ((double)Math.Clamp(Settings.Current.IslandOpacity, 20, 100) / 100.0) : 1.0));
		DoubleAnimation doubleAnimation = new DoubleAnimation(to, TimeSpan.FromMilliseconds(hide ? 220 : 340))
		{
			EasingFunction = new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			}
		};
		if (!hide)
		{
			doubleAnimation.Completed += delegate
			{
				if (!_autoHidden)
				{
					Root.Opacity = to;
					Root.BeginAnimation(UIElement.OpacityProperty, null);
				}
			};
		}
		if (hide)
		{
			doubleAnimation.Completed += delegate
			{
				if (_autoHidden && !_toastPeek && _hwnd != IntPtr.Zero)
				{
					ShowWindowNative(_hwnd, 0);
				}
			};
		}
		Root.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
		Root.IsHitTestVisible = !hide;
		SystemStats.GameLoad = ((hide && _game.Active) ? "none" : (_game.Active ? "light" : null));
	}

	private static void CloseToolTips()
	{
		try
		{
			foreach (PresentationSource currentSource in PresentationSource.CurrentSources)
			{
				if (currentSource?.RootVisual == null || currentSource.RootVisual.GetType().Name != "PopupRoot")
				{
					continue;
				}
				Stack<DependencyObject> stack = new Stack<DependencyObject>();
				stack.Push(currentSource.RootVisual);
				while (stack.Count > 0)
				{
					DependencyObject dependencyObject = stack.Pop();
					if (dependencyObject is System.Windows.Controls.ToolTip toolTip)
					{
						toolTip.IsOpen = false;
						break;
					}
					for (int i = 0; i < VisualTreeHelper.GetChildrenCount(dependencyObject); i++)
					{
						stack.Push(VisualTreeHelper.GetChild(dependencyObject, i));
					}
				}
			}
		}
		catch
		{
		}
	}

	[DllImport("user32.dll", EntryPoint = "ShowWindow")]
	private static extern bool ShowWindowNative(IntPtr h, int cmd);

	private void BeginToastPeek()
	{
		if (_toastPeek || _hwnd == IntPtr.Zero)
		{
			return;
		}
		_toastPeek = true;
		_showLater = false;
		ShowWindowNative(_hwnd, 8);
		Native.SetWindowPos(_hwnd, Native.HWND_TOPMOST, 0, 0, 0, 0, 19u);
		Root.IsHitTestVisible = true;
		DoubleAnimation doubleAnimation = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(160L));
		doubleAnimation.Completed += delegate
		{
			if (!_autoHidden || _toastPeek)
			{
				Root.Opacity = 1.0;
				Root.BeginAnimation(UIElement.OpacityProperty, null);
			}
		};
		Root.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
	}

	private void EndToastPeek()
	{
		_urgentToast = false;
		if (_toastPeek)
		{
			_toastPeek = false;
			if (_autoHidden)
			{
				Root.IsHitTestVisible = false;
				DoubleAnimation doubleAnimation = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(220L));
				doubleAnimation.Completed += delegate
				{
					if (_autoHidden && !_toastPeek && _hwnd != IntPtr.Zero)
					{
						ShowWindowNative(_hwnd, 0);
					}
				};
				Root.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
			}
		}
		if (_hideAfterToast)
		{
			_hideAfterToast = false;
			HideNow();
		}
		_hold = false;
		if (_afterHold.Count > 0)
		{
			Action method = _afterHold[0];
			_afterHold.RemoveAt(0);
			base.Dispatcher.BeginInvoke(method, DispatcherPriority.Background);
		}
	}

	public void ShowActivity(string glyph, string color, string title, string sub, Action onClick = null, double seconds = 2.6, bool force = false, string badge = null, bool eyes = false, ImageSource thumb = null, bool round = false, bool claude = false, (string text, Action act, bool primary)[] buttons = null, bool startled = false, bool urgent = false)
	{
		if (!urgent && UrgentBusy)
		{
			if (force && _afterHold.Count < 3)
			{
				_afterHold.Add(delegate
				{
					ShowActivity(glyph, color, title, sub, onClick, seconds, force, badge, eyes, thumb, round, claude, buttons, startled);
				});
			}
			return;
		}
		title = Loc.T(title);
		sub = Loc.T(sub);
		if (startled)
		{
			PerchLayer.Instance?.Trigger(CatState.Scared);
		}
		else if (badge != null || round)
		{
			PerchLayer.Instance?.Trigger(CatState.Message);
		}
		if (!force && buttons == null && seconds <= 2.0)
		{
			seconds = Math.Clamp(Settings.Current.ToastSeconds, 0.8, 8.0);
		}
		if ((_autoHidden && (!force || (!urgent && (!_maxHidden || _inGame || _watch.Fullscreen)) || (_inGame && buttons == null && Native.ExclusiveGame && FgOnIslandScreen()))) || (!urgent && buttons == null && GameGuard.Exclusive) || _mode == Mode.Drop)
		{
			return;
		}
		if (_mode == Mode.Hidden)
		{
			if (!urgent)
			{
				return;
			}
			_hideAfterToast = true;
			_mode = Mode.Collapsed;
			Island.Opacity = 1.0;
		}
		if (_autoHidden)
		{
			BeginToastPeek();
		}
		_urgentToast = urgent;
		if (_alarm && !startled)
		{
			SilenceAlarm();
		}
		if (_mode == Mode.Expanded)
		{
			if (!force || (!urgent && base.IsActive && (DateTime.Now - _clickAt).TotalSeconds > 2.0 && Keyboard.FocusedElement is System.Windows.Controls.TextBox textBox && textBox.Text.Length > 0 && IsAncestorOf(textBox)))
			{
				return;
			}
			_page?.OnHidden();
		}
		ActIconBg.Background = new SolidColorBrush(ThemeManager.C(color));
		ActIconBg.Child = null;
		bool flag = thumb != null && !round;
		ActIconBg.Width = (flag ? 60 : (round ? 36 : 34));
		ActIconBg.Height = (flag ? 38 : (round ? 36 : 34));
		ActIconBg.CornerRadius = new CornerRadius(flag ? 9.0 : (ActIconBg.Width / 2.0));
		if (thumb != null)
		{
			ActIconBg.Background = new ImageBrush(thumb)
			{
				Stretch = Stretch.UniformToFill
			};
		}
		else if (claude)
		{
			ActIconBg.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(55, 217, 119, 87));
			ActIconBg.Child = new TextBlock
			{
				Text = "✳",
				FontFamily = new System.Windows.Media.FontFamily("Segoe UI Symbol"),
				FontSize = 17.0,
				Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(217, 119, 87)),
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
		}
		else if (eyes)
		{
			ActIconBg.Background = System.Windows.Media.Brushes.Transparent;
			EyesControl eyesControl = new EyesControl(10.0, 12.0);
			ActIconBg.Child = eyesControl;
			if (startled)
			{
				eyesControl.Startled(on: true);
			}
			else
			{
				eyesControl.Happy();
			}
		}
		else if (badge != null && ActIconBg.Child == null)
		{
			ActIconBg.Child = new TextBlock
			{
				Text = badge,
				FontWeight = FontWeights.Bold,
				FontSize = 12.0,
				Foreground = System.Windows.Media.Brushes.White,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				FontFamily = (System.Windows.Media.FontFamily)FindResource("UiFont")
			};
		}
		else
		{
			ActIcon.Text = glyph ?? "";
			ActIconBg.Child = ActIcon;
		}
		ActBarHost.Visibility = Visibility.Collapsed;
		ActBar.SetResourceReference(Border.BackgroundProperty, "FgBrush");
		_levelShown = false;
		ActTitle.Text = title ?? "";
		ActSub.Text = sub ?? "";
		ActSub.ClearValue(TextBlock.ForegroundProperty);
		ActSub.Visibility = (string.IsNullOrEmpty(sub) ? Visibility.Collapsed : Visibility.Visible);
		TextBlock actTitle = ActTitle;
		double maxWidth = (ActSub.MaxWidth = 9999.0);
		actTitle.MaxWidth = maxWidth;
		ActTitle.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
		ActSub.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
		double num2 = Math.Max(ActTitle.DesiredSize.Width, string.IsNullOrEmpty(sub) ? 0.0 : ActSub.DesiredSize.Width);
		ActButtons.Children.Clear();
		ActButtons.Visibility = ((buttons == null) ? Visibility.Collapsed : Visibility.Visible);
		double num3 = 0.0;
		if (buttons != null)
		{
			(string, Action, bool)[] array = buttons;
			for (int i = 0; i < array.Length; i++)
			{
				(string, Action, bool) tuple = array[i];
				string item = tuple.Item1;
				Action item2 = tuple.Item2;
				bool item3 = tuple.Item3;
				System.Windows.Controls.Button button = new System.Windows.Controls.Button
				{
					Style = (Style)FindResource(item3 ? "Primary" : "Chip"),
					Content = item,
					Margin = new Thickness(6.0, 0.0, 0.0, 0.0),
					Padding = (item3 ? new Thickness(0.0) : new Thickness(12.0, 5.0, 12.0, 5.0))
				};
				if (item3 && item.Length <= 2)
				{
					button.Width = 32.0;
					button.Height = 32.0;
					button.FontSize = 14.0;
				}
				else if (item3)
				{
					button.Height = 32.0;
					button.Padding = new Thickness(14.0, 0.0, 14.0, 0.0);
					button.FontSize = 13.0;
				}
				else
				{
					button.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "FgBrush");
				}
				Action a = item2;
				button.Click += delegate
				{
					_hold = false;
					a();
				};
				ActButtons.Children.Add(button);
			}
			ActButtons.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
			num3 = ActButtons.DesiredSize.Width + 10.0;
		}
		_actW = Math.Clamp(9.0 + ActIconBg.Width + 11.0 + num2 + 30.0 + num3, 230.0, 600.0);
		_actH = (flag ? 58 : (string.IsNullOrEmpty(sub) ? 46 : 54));
		TextBlock actTitle2 = ActTitle;
		maxWidth = (ActSub.MaxWidth = _actW - 9.0 - ActIconBg.Width - 11.0 - 26.0 - num3);
		actTitle2.MaxWidth = maxWidth;
		ActivityView.Width = _actW;
		ActivityView.Height = _actH;
		_actClick = onClick;
		_hold = urgent && buttons != null;
		_mode = Mode.Activity;
		ShowView(ActivityView);
		UpdateTargets();
		_actTimer.Stop();
		_actTimer.Interval = TimeSpan.FromSeconds(seconds);
		_actTimer.Start();
	}

	internal void SetActivityIcon(FrameworkElement icon, System.Windows.Media.Brush sub = null)
	{
		if (_mode == Mode.Activity)
		{
			ActIconBg.Background = System.Windows.Media.Brushes.Transparent;
			ActIconBg.Child = icon;
			if (sub != null)
			{
				ActSub.Foreground = sub;
			}
		}
	}

	internal bool HasActivityIcon(FrameworkElement icon)
	{
		if (_mode == Mode.Activity)
		{
			return ActIconBg.Child == icon;
		}
		return false;
	}

	internal void Bump()
	{
		if (_mode != Mode.Hidden && !_autoHidden)
		{
			_h.Velocity += 95.0;
			_w.Velocity += 60.0;
			UpdateTargets();
		}
	}

	public bool RetitleActivity(string prefix, string title)
	{
		if (_mode != Mode.Activity || _levelShown || !(ActTitle.Text ?? "").StartsWith(prefix, StringComparison.Ordinal))
		{
			return false;
		}
		ActTitle.Text = title;
		return true;
	}

	private static Geometry IslandGeometry(double w, double H, double r, double amp, double phase, double spikes)
	{
		r = Math.Clamp(r, 0.0, Math.Min(w / 2.0, H / 2.0));
		double num = r;
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(new System.Windows.Point(r, 0.0), isFilled: true, isClosed: true);
			streamGeometryContext.LineTo(new System.Windows.Point(w - r, 0.0), isStroked: true, isSmoothJoin: false);
			if (r > 0.0)
			{
				streamGeometryContext.ArcTo(new System.Windows.Point(w, r), new System.Windows.Size(r, r), 0.0, isLargeArc: false, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
			}
			streamGeometryContext.LineTo(new System.Windows.Point(w, H - num), isStroked: true, isSmoothJoin: false);
			if (num > 0.0)
			{
				streamGeometryContext.ArcTo(new System.Windows.Point(w - num, H), new System.Windows.Size(num, num), 0.0, isLargeArc: false, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
			}
			double num2 = w - num;
			double num3 = num;
			double num4 = num2 - num3;
			if (num4 > 10.0 && (amp > 0.05 || spikes > 0.05))
			{
				double num5 = ((spikes > 0.05) ? 6 : 5);
				int num6 = Math.Max(4, (int)(num4 / num5));
				for (int i = 1; i < num6; i++)
				{
					double num7 = (double)i / (double)num6;
					double num8 = num2 - num4 * num7;
					double num9 = Math.Pow(Math.Sin(Math.PI * num7), 0.6);
					double num10 = 0.62 * Math.Sin(num8 / 21.0 + phase) + 0.38 * Math.Sin(num8 / 9.5 - phase * 1.6);
					double num11 = H + num9 * amp * (0.35 + 0.65 * num10);
					if (spikes > 0.05)
					{
						num11 += num9 * spikes * ((i % 2 == 0) ? 1.0 : (-0.15));
					}
					streamGeometryContext.LineTo(new System.Windows.Point(num8, num11), isStroked: true, isSmoothJoin: true);
				}
			}
			streamGeometryContext.LineTo(new System.Windows.Point(num, H), isStroked: true, isSmoothJoin: false);
			if (num > 0.0)
			{
				streamGeometryContext.ArcTo(new System.Windows.Point(0.0, H - num), new System.Windows.Size(num, num), 0.0, isLargeArc: false, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
			}
			streamGeometryContext.LineTo(new System.Windows.Point(0.0, r), isStroked: true, isSmoothJoin: false);
			if (r > 0.0)
			{
				streamGeometryContext.ArcTo(new System.Windows.Point(r, 0.0), new System.Windows.Size(r, r), 0.0, isLargeArc: false, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
			}
		}
		streamGeometry.Freeze();
		return streamGeometry;
	}

	private void ShowAlarm(TimeSpan dur)
	{
		if (dur <= TimeSpan.Zero)
		{
			dur = TimeSpan.FromMinutes(5L);
		}
		_alarm = true;
		_alarmStarted = DateTime.Now;
		if (_alarmTimer.Tag == null)
		{
			_alarmTimer.Tag = 1;
			_alarmTimer.Tick += delegate
			{
				_wavePhase += 0.09;
				ApplyGeometry();
				if (!_alarm || (DateTime.Now - _alarmStarted).TotalSeconds > 40.0)
				{
					StopAlarm();
				}
			};
			_alarmSound.Tick += delegate
			{
				if (_alarm)
				{
					SystemSounds.Exclamation.Play();
				}
			};
		}
		_alarmTimer.Start();
		_alarmSound.Start();
		SystemSounds.Exclamation.Play();
		PillEyes.Startle(on: true);
		ShowActivity(null, "#FF9F0A", "Время вышло", "Таймер · " + Fmt.Time(dur), null, 40.0, force: true, null, eyes: true, null, round: false, claude: false, new(string, Action, bool)[2]
		{
			("Ещё раз", delegate
			{
				StopAlarm();
				Hub.Timer.Start(dur);
			}, false),
			("✓", StopAlarm, true)
		}, startled: true, urgent: true);
	}

	public string DebugPillHit()
	{
		StringBuilder stringBuilder = new StringBuilder();
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder3 = stringBuilder2;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(12, 2, stringBuilder2);
		handler.AppendLiteral("ctrls=");
		handler.AppendFormatted(PillCtrls.Visibility);
		handler.AppendLiteral(" mode=");
		handler.AppendFormatted(_mode);
		stringBuilder3.AppendLine(ref handler);
		(string, FrameworkElement)[] array = new(string, FrameworkElement)[3]
		{
			("prev", PillPrev),
			("play", PillPlay),
			("next", PillNext)
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (text, frameworkElement) = array[i];
			if (!frameworkElement.IsVisible)
			{
				stringBuilder.AppendLine(text + ": не видно");
				continue;
			}
			System.Windows.Point point = frameworkElement.TranslatePoint(new System.Windows.Point(frameworkElement.ActualWidth / 2.0, frameworkElement.ActualHeight / 2.0), this);
			string value = ((!(InputHitTest(point) is DependencyObject dependencyObject)) ? "ничего" : (IsInside(dependencyObject, PillPrev) ? "prev" : (IsInside(dependencyObject, PillPlay) ? "play" : (IsInside(dependencyObject, PillNext) ? "next" : (IsInside(dependencyObject, PillCtrls) ? "панель" : dependencyObject.GetType().Name)))));
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder4 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(11, 2, stringBuilder2);
			handler.AppendFormatted(text);
			handler.AppendLiteral(": попали в ");
			handler.AppendFormatted(value);
			stringBuilder4.AppendLine(ref handler);
		}
		return stringBuilder.ToString();
	}

	public void DismissAlarm()
	{
		StopAlarm();
	}

	private void SilenceAlarm()
	{
		_alarm = false;
		_alarmTimer.Stop();
		_alarmSound.Stop();
		PillEyes.Startle(on: false);
	}

	private void StopAlarm()
	{
		if (_alarm || _alarmTimer.IsEnabled)
		{
			SilenceAlarm();
			if (_mode == Mode.Activity)
			{
				GoCollapsed();
			}
			ApplyGeometry();
		}
	}

	public void VoiceListening(bool on)
	{
		if (on)
		{
			if (_mode == Mode.Expanded)
			{
				GoCollapsed();
			}
			ShowActivity("\ue720", "#FF453A", "Слушаю…", null, null, 30.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			ActSub.Visibility = Visibility.Collapsed;
			ActBarHost.Visibility = Visibility.Visible;
			ActBar.Background = new SolidColorBrush(ThemeManager.C("#FF453A"));
			_actW = 300.0;
			_actH = 58.0;
			ActivityView.Width = _actW;
			ActivityView.Height = _actH;
			UpdateTargets();
			PillEyes.Emote(Emotion.Surprise);
		}
	}

	public void VoiceHide()
	{
		if (_mode == Mode.Activity && ActBarHost.Visibility == Visibility.Visible && !(ActTitle.Text != Loc.T("Слушаю…")))
		{
			_actTimer.Stop();
			GoCollapsed();
		}
	}

	public void VoiceLevel(double v)
	{
		if (_mode == Mode.Activity && ActBarHost.Visibility == Visibility.Visible)
		{
			ActBar.Width = Math.Max(3.0, 224.0 * v);
		}
	}

	public void OpenGame()
	{
		Expand(GameP);
	}

	public void HeaderHappy()
	{
		HeaderEyes.Happy();
	}

	public string GameTitle()
	{
		try
		{
			Process processById = Process.GetProcessById((_gamePid != 0) ? _gamePid : _watch.FgPid);
			string processName = processById.ProcessName;
			string text = MatchFound.NiceName(processName);
			if (text != null)
			{
				return text;
			}
			if (Friends.NotAGame(processName))
			{
				return null;
			}
			FileVersionInfo fileVersionInfo = null;
			try
			{
				fileVersionInfo = processById.MainModule?.FileVersionInfo;
			}
			catch
			{
			}
			string[] array = new string[4]
			{
				fileVersionInfo?.ProductName,
				fileVersionInfo?.FileDescription,
				processById.MainWindowTitle,
				processName
			};
			for (int i = 0; i < array.Length; i++)
			{
				string text2 = Friends.CleanGameName(array[i]);
				if (text2 != null && !Friends.NotAGame(text2) && !text2.Contains("Unreal", StringComparison.OrdinalIgnoreCase) && !text2.Contains("Unity", StringComparison.OrdinalIgnoreCase) && !text2.Contains("Engine", StringComparison.OrdinalIgnoreCase) && !text2.Contains("Launcher", StringComparison.OrdinalIgnoreCase))
				{
					return text2;
				}
			}
			return null;
		}
		catch
		{
			return null;
		}
	}

	private bool KeepGameFocus()
	{
		bool exclusive = GameGuard.Exclusive;
		if (_hwnd == IntPtr.Zero)
		{
			return exclusive;
		}
		long num = (long)Native.GetWindowLongPtr(_hwnd, -20);
		long num2 = ((exclusive || _inGame) ? (num | 0x8000000) : (num & -134217729));
		if (num2 != num)
		{
			Native.SetWindowLongPtr(_hwnd, -20, new IntPtr(num2));
		}
		return exclusive;
	}

	private void SetInGame(bool on)
	{
		if (_inGame == on)
		{
			return;
		}
		_inGame = on;
		if (on && (Pro.PingInGameOn || Pro.PingAlertsOn))
		{
			NetPing.Start();
		}
		else
		{
			NetPing.Stop();
		}
		if (_hwnd != IntPtr.Zero && !GameGuard.Exclusive)
		{
			long num = (long)Native.GetWindowLongPtr(_hwnd, -20);
			num = (on ? (num | 0x8000000) : (num & -134217729));
			Native.SetWindowLongPtr(_hwnd, -20, new IntPtr(num));
		}
		UpdateScreenSnow();
		if (on)
		{
			SetClickThrough(on: true);
			if (_peeking)
			{
				_peeking = false;
				_peekStart = null;
			}
		}
		if (Settings.Current.IslandPosXGame > -2.0 && Math.Abs(Settings.Current.IslandPosXGame - Settings.Current.IslandPosX) > 0.0005)
		{
			SetFrame(_bigFrame, force: true);
			UpdateTargets();
		}
	}

	private void SetClickThrough(bool on)
	{
		if (!Gpu && on != _clickThrough && _hwnd != IntPtr.Zero)
		{
			_clickThrough = on;
			long num = (long)Native.GetWindowLongPtr(_hwnd, -20);
			num = (on ? (num | 0x20) : (num & -33));
			Native.SetWindowLongPtr(_hwnd, -20, new IntPtr(num));
		}
	}

	private void ShowIslandMenu()
	{
		System.Windows.Controls.ContextMenu menu = new System.Windows.Controls.ContextMenu();
		Item("Открыть", delegate
		{
			Expand(Home);
		});
		Item("Настройки", delegate
		{
			GoCollapsed();
			SettingsWindow.Open();
		});
		Item("Скрыть остров  (" + Hotkeys.Text("hide") + ")", ToggleHidden);
		if (IslandMoved)
		{
			Item("Вернуть остров в центр", CenterIsland);
		}
		System.Windows.Controls.MenuItem menuItem = Item("Закрепить на месте", delegate
		{
			Settings.Current.IslandLocked = !Settings.Current.IslandLocked;
			Settings.Save();
		});
		menuItem.IsCheckable = true;
		menuItem.IsChecked = Settings.Current.IslandLocked;
		menuItem.ToolTip = "Остров можно двигать вдоль верха: зажать и потянуть в сторону. Закреплённый не двигается.";
		if (ConfigShare.List.Count > 1)
		{
			System.Windows.Controls.MenuItem menuItem2 = Item("Конфиг", delegate
			{
			});
			ConfigShare.Saved active = ConfigShare.Active;
			foreach (ConfigShare.Saved x in ConfigShare.List)
			{
				System.Windows.Controls.MenuItem menuItem3 = new System.Windows.Controls.MenuItem
				{
					Header = new TextBlock
					{
						Text = Loc.Raw(x.Name)
					},
					IsCheckable = true,
					IsChecked = (x == active)
				};
				menuItem3.Click += delegate(object o, RoutedEventArgs e)
				{
					e.Handled = true;
					string text2 = ConfigShare.Use(x);
					if (text2 != null)
					{
						ShowActivity("\ue7ba", "#FF9F0A", Loc.T("Не получилось применить конфиг"), Loc.T(text2));
					}
				};
				menuItem2.Items.Add(menuItem3);
			}
		}
		Item("Сообщить об ошибке", BugReport.Send);
		menu.Items.Add(new Separator());
		Item("Выйти из Visual Winda", delegate
		{
			((App)System.Windows.Application.Current).Quit();
		});
		menu.PlacementTarget = IslandHost;
		menu.Placement = PlacementMode.Bottom;
		menu.IsOpen = true;
		System.Windows.Controls.MenuItem Item(string text, Action a)
		{
			System.Windows.Controls.MenuItem menuItem4 = new System.Windows.Controls.MenuItem
			{
				Header = text
			};
			menuItem4.Click += delegate
			{
				a();
			};
			menu.Items.Add(menuItem4);
			return menuItem4;
		}
	}

	public void ToggleLightDark()
	{
		Settings current = Settings.Current;
		if (ThemeManager.PreviewId != null || ThemeManager.PreviewColor != null)
		{
			ThemeManager.PreviewId = (ThemeManager.PreviewColor = null);
			ThemeManager.Apply();
		}
		bool flag = !ThemeManager.IsLight;
		if (flag)
		{
			if (!ThemeManager.Current.Light)
			{
				current.LastDarkTheme = current.Theme;
			}
			current.Theme = "light";
		}
		else
		{
			current.Theme = ((string.IsNullOrEmpty(current.LastDarkTheme) || current.LastDarkTheme == "light") ? "midnight" : current.LastDarkTheme);
		}
		Pro.SwapColor(flag);
		ThemeManager.Apply();
		Settings.Save();
		if (_mode != Mode.Expanded)
		{
			ShowActivity(flag ? "\ue706" : "\ue708", flag ? "#FFD60A" : "#5E5CE6", flag ? "Светлая тема" : "Тёмная тема", Hotkeys.Text("theme") + " — переключить обратно", null, 2.4, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
		}
	}

	public void OpenSettings(string nav)
	{
		if (_mode == Mode.Expanded)
		{
			GoCollapsed();
		}
		_hoverBlocked = true;
		SettingsWindow.Open(nav);
	}

	public void ReceiveFromPhone()
	{
		if (Pro.Require("Файлы на телефон и с телефона"))
		{
			if (PhoneP.Receive())
			{
				Expand(PhoneP);
			}
			else
			{
				ShowActivity("\ue8ea", "#FF453A", "Не получилось", "Компьютер не подключён к домашней сети", null, 4.0, force: true);
			}
		}
	}

	public void SharePhone(string[] files)
	{
		if (Pro.Require("Файлы на телефон и с телефона"))
		{
			if (PhoneP.Share(files))
			{
				Expand(PhoneP);
			}
			else
			{
				ShowActivity("\ue8ea", "#FF453A", "Не получилось", "Компьютер не подключён к домашней сети", null, 4.0, force: true);
			}
		}
	}

	public void ShowLevel(string glyph, string title, double value, string right)
	{
		_levelTitle = title;
		if (!UrgentBusy && !_autoHidden && _mode != Mode.Hidden && _mode != Mode.Drop && _mode != Mode.Expanded)
		{
			if (!_levelShown || _mode != Mode.Activity)
			{
				ShowActivity(glyph, "#3A3A3C", title, right, null, Settings.Current.ToastSeconds);
				ActSub.Visibility = Visibility.Collapsed;
				ActBarHost.Visibility = Visibility.Visible;
				_levelShown = true;
				_actW = 300.0;
				_actH = 58.0;
				ActivityView.Width = _actW;
				ActivityView.Height = _actH;
				ActTitle.MaxWidth = 224.0;
				UpdateTargets();
			}
			ActIcon.Text = glyph;
			ActTitle.Text = (string.IsNullOrEmpty(right) ? title : (title + "  ·  " + right));
			int num = 224;
			ActBar.BeginAnimation(FrameworkElement.WidthProperty, new DoubleAnimation(Math.Max(3.0, (double)num * Math.Clamp(value, 0.0, 1.0)), TimeSpan.FromMilliseconds(140L)));
			_actTimer.Stop();
			_actTimer.Interval = TimeSpan.FromSeconds(Math.Clamp(Settings.Current.ToastSeconds, 0.8, 8.0));
			_actTimer.Start();
		}
	}

	private (string, Action, bool)[] CopyButtons(ClipItem item)
	{
		if (item.IsImage)
		{
			return new(string, Action, bool)[2]
			{
				(Loc.T("Сохранить"), delegate
				{
					try
					{
						string dir2 = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Visual Winda");
						string f = SavePng(dir2);
						Done("Картинка сохранена", "Картинки › Visual Winda", delegate
						{
							ScreenTools.Open("explorer.exe /select,\"" + f + "\"");
						});
					}
					catch (Exception ex3)
					{
						Log.Write(ex3);
					}
				}, false),
				(Loc.T("На полку"), delegate
				{
					try
					{
						Hub.Clipboard.AddToShelf(SavePng(ShelfDir()), "Скопировано");
						Done("На полке", "Буфер › Полка", delegate
						{
							Expand(ClipP);
							ClipP.ShowShelf();
						});
					}
					catch (Exception ex2)
					{
						Log.Write(ex2);
					}
				}, false)
			};
		}
		string text = item.Text ?? "";
		if (text.Trim().Length == 0)
		{
			return null;
		}
		return new(string, Action, bool)[3]
		{
			("QR", delegate
			{
				QrP.SetText(text);
				Expand(QrP);
			}, false),
			(Loc.T("В заметку"), delegate
			{
				if (Pro.Require(ProPageName(NotesP)))
				{
					Hub.Notes.Add(text);
					Done("Добавил в заметки", (text.Length > 40) ? (text.Substring(0, 40) + "…") : text);
				}
			}, false),
			(Loc.T("На полку"), delegate
			{
				try
				{
					string path = System.IO.Path.Combine(ShelfDir(), "Текст " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + ".txt");
					File.WriteAllText(path, text);
					Hub.Clipboard.AddToShelf(path, "Скопировано");
					Done("На полке", "Буфер › Полка", delegate
					{
						Expand(ClipP);
						ClipP.ShowShelf();
					});
				}
				catch (Exception ex)
				{
					Log.Write(ex);
				}
			}, false)
		};
		void Done(string title, string sub, Action open = null)
		{
			ShowActivity("\ue73e", "#30D158", title, sub, open, 2.2, force: true);
		}
		string SavePng(string dir)
		{
			Directory.CreateDirectory(dir);
			string text3 = System.IO.Path.Combine(dir, "Скопировано " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + ".png");
			PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder
			{
				Frames = { BitmapFrame.Create(ClipboardService.FullImage(item)) }
			};
			using FileStream stream = File.Create(text3);
			pngBitmapEncoder.Save(stream);
			return text3;
		}
		static string ShelfDir()
		{
			string text2 = System.IO.Path.Combine(Settings.Dir, "Shelf");
			Directory.CreateDirectory(text2);
			return text2;
		}
	}

	protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
	{
		base.OnPreviewMouseWheel(e);
		if (_mode == Mode.Activity && _levelShown && IslandHost.IsMouseOver && _levelTitle == "Яркость")
		{
			_wheelRest += e.Delta;
			int num = _wheelRest / 24;
			_wheelRest -= num * 24;
			if (num != 0)
			{
				MonitorBrightness.Step(num);
			}
			e.Handled = true;
		}
		else if (_mode == Mode.Activity && _levelShown && IslandHost.IsMouseOver)
		{
			AudioVolume.Set01(Math.Clamp(AudioVolume.Get01() + (double)e.Delta / 120.0 * 0.04, 0.0, 1.0));
			e.Handled = true;
		}
		else
		{
			if (_mode != 0 || !IslandHost.IsMouseOver)
			{
				return;
			}
			if (Settings.Current.WheelVolume)
			{
				if (AudioDevices.IsMuted && e.Delta > 0)
				{
					AudioDevices.ToggleMute();
				}
				AudioVolume.Set01(Math.Clamp(AudioVolume.Get01() + (double)e.Delta / 120.0 * 0.04, 0.0, 1.0));
				e.Handled = true;
			}
			else
			{
				if (!Settings.Current.WheelSwitch)
				{
					return;
				}
				e.Handled = true;
				if (!((DateTime.Now - _lastWheel).TotalMilliseconds < 220.0))
				{
					_lastWheel = DateTime.Now;
					List<string> list = new List<string>();
					if (Hub.Media.HasMedia && Settings.Current.MusicInPill)
					{
						list.Add("music");
					}
					if (Hub.Timer.Active || Hub.Stopwatch.Active)
					{
						list.Add("timer");
					}
					if (Hub.Weather.HasData)
					{
						list.Add("weather");
					}
					list.Add("clock");
					string item = _pillForce ?? (Hub.Timer.Active ? "timer" : ((Hub.Media.HasMedia && Hub.Media.IsPlaying && Settings.Current.MusicInPill) ? "music" : ((Hub.Weather.HasData && Settings.Current.WeatherInPill) ? "weather" : "clock")));
					int num2 = Math.Max(0, list.IndexOf(item));
					num2 = (num2 + ((e.Delta < 0) ? 1 : (-1)) + list.Count) % list.Count;
					_pillForce = list[num2];
					UpdatePill();
				}
			}
		}
	}

	public string DebugWheel(int steps)
	{
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < steps; i++)
		{
			_lastWheel = DateTime.MinValue;
			new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, -120).RoutedEvent = UIElement.PreviewMouseWheelEvent;
			List<string> list = new List<string>();
			if (Hub.Media.HasMedia && Settings.Current.MusicInPill)
			{
				list.Add("music");
			}
			if (Hub.Timer.Active || Hub.Stopwatch.Active)
			{
				list.Add("timer");
			}
			if (Hub.Weather.HasData)
			{
				list.Add("weather");
			}
			list.Add("clock");
			string item = _pillForce ?? "clock";
			int index = (Math.Max(0, list.IndexOf(item)) + 1) % list.Count;
			_pillForce = list[index];
			UpdatePill();
			stringBuilder.AppendLine(_pillForce + " -> " + PillCenter.Text);
		}
		return stringBuilder.ToString();
	}

	private void UpdateReactive()
	{
		bool flag = Settings.Current.MusicReactive && !Perf.Lite && Hub.Media.HasMedia && Hub.Media.IsPlaying && !_autoHidden && !_game.Active;
		if (flag == _reactive)
		{
			if (flag)
			{
				SetReactiveBrush();
			}
			return;
		}
		_reactive = flag;
		if (flag)
		{
			_pulse.Start();
			SetReactiveBrush();
			Glow.Visibility = Visibility.Visible;
			DoubleAnimation doubleAnimation = new DoubleAnimation(0.0, 360.0, TimeSpan.FromSeconds(6L))
			{
				RepeatBehavior = RepeatBehavior.Forever
			};
			Timeline.SetDesiredFrameRate(doubleAnimation, 30);
			_glowRot.BeginAnimation(RotateTransform.AngleProperty, doubleAnimation);
			_fxTimer.Start();
			return;
		}
		_fxTimer.Stop();
		_pulse.Stop();
		_fxBeat = 0.0;
		_waveBeat = 0.0;
		_fxLevel = 0.0;
		ScaleTransform islandPulse = IslandPulse;
		double scaleX = (IslandPulse.ScaleY = 1.0);
		islandPulse.ScaleX = scaleX;
		if (Settings.Current.LiquidEdge && !Perf.Lite)
		{
			ApplyGeometry();
		}
		Glow.BeginAnimation(UIElement.OpacityProperty, null);
		Glow.StrokeThickness = 2.0;
		ApplyGlow();
	}

	private void SetReactiveBrush()
	{
		System.Windows.Media.Color color = _artColor ?? ThemeManager.C("#BF7BFF");
		System.Windows.Media.Color color2 = System.Windows.Media.Color.FromRgb((byte)Math.Min(255, color.R + 60), (byte)Math.Min(255, color.G + 60), (byte)Math.Min(255, color.B + 60));
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush
		{
			StartPoint = new System.Windows.Point(0.0, 0.0),
			EndPoint = new System.Windows.Point(1.0, 1.0),
			RelativeTransform = _glowRot
		};
		linearGradientBrush.GradientStops.Add(new GradientStop(color, 0.0));
		linearGradientBrush.GradientStops.Add(new GradientStop(color2, 0.5));
		linearGradientBrush.GradientStops.Add(new GradientStop(color, 1.0));
		Glow.Stroke = linearGradientBrush;
		PillEq.SetBarBrush(new SolidColorBrush(color));
	}

	private void FxTick()
	{
		double rms = _pulse.Rms;
		_fxAvg = _fxAvg * 0.96 + rms * 0.04;
		double num = Math.Clamp(rms * 3.2, 0.0, 1.0);
		_fxLevel = ((num > _fxLevel) ? num : (_fxLevel * 0.88 + num * 0.12));
		if (rms > _fxAvg * 1.45 && rms > 0.03 && _fxBeat < 0.3)
		{
			_fxBeat = 1.0;
		}
		else
		{
			_fxBeat *= 0.82;
		}
		double num2 = Math.Round(0.25 + _fxLevel * 0.75, 2);
		double num3 = Math.Round(1.5 + _fxBeat * 1.5, 1);
		if (Math.Abs(Glow.Opacity - num2) > 0.015)
		{
			Glow.BeginAnimation(UIElement.OpacityProperty, null);
			Glow.Opacity = num2;
		}
		if (Math.Abs(Glow.StrokeThickness - num3) > 0.05)
		{
			Glow.StrokeThickness = num3;
		}
		_waveBeat = _fxBeat;
		_wavePhase += 0.075;
		if (Settings.Current.LiquidEdge && !Perf.Lite && (++_fxTicks % 2 == 0 || _fxBeat > 0.5))
		{
			ApplyGeometry();
		}
		double num4 = Math.Round((_mode == Mode.Expanded) ? (1.0 + _fxBeat * 0.006) : (1.0 + _fxBeat * 0.035), 3);
		if (Math.Abs(IslandPulse.ScaleX - num4) > 0.0015)
		{
			ScaleTransform islandPulse = IslandPulse;
			double scaleX = (IslandPulse.ScaleY = num4);
			islandPulse.ScaleX = scaleX;
		}
	}

	private void OnMediaChanged()
	{
		MediaService media = Hub.Media;
		if (media.Art != _artRef)
		{
			_artRef = media.Art;
			_artColor = ((media.Art != null) ? AudioPulse.DominantColor(media.Art) : null);
		}
		UpdateReactive();
		string text = media.Artist + "|" + media.Title;
		if (text != _pillTrack)
		{
			bool flag = _pillTrack != null && media.IsPlaying;
			if (flag)
			{
				string pillForce = _pillForce;
				bool flag2 = ((pillForce == "clock" || pillForce == "weather") ? true : false);
				flag = flag2;
			}
			if (flag)
			{
				_pillForce = null;
			}
			_pillTrack = text;
		}
		SyncLyricTimer();
		UpdatePill();
	}

	private void SyncLyricTimer()
	{
		MediaService media = Hub.Media;
		if (media != null && media.IsPlaying && Settings.Current.MusicInPill && Settings.Current.MusicPillMode == "lyrics")
		{
			_lyricTimer.Start();
		}
		else
		{
			_lyricTimer.Stop();
		}
	}

	private void UpdatePill()
	{
		MediaService media = Hub.Media;
		Settings current = Settings.Current;
		bool flag = Hub.Recorder != null && Hub.Recorder.Recording;
		bool flag2 = !flag && _game.Active && Pro.GameMode == "fps";
		bool flag3 = !flag2 && current.MusicInPill && media.HasMedia && media.IsPlaying;
		string text = current.MusicPillMode ?? "lyrics";
		bool flag4 = !flag2 && current.MusicInPill && text == "mini" && media.HasMedia && (media.IsPlaying || (DateTime.Now - _lastPlaying).TotalMinutes < 5.0);
		if (media.IsPlaying)
		{
			_lastPlaying = DateTime.Now;
		}
		bool flag5 = !flag && !flag2 && Hub.Timer.Active;
		bool flag6 = !flag && !flag2 && !flag5 && Hub.Stopwatch.Active;
		bool flag7 = !flag && !flag2 && !flag5 && current.MusicInPill && IslandRadio.Playing && !flag3 && !flag4;
		if (flag7)
		{
			string pillForce = _pillForce;
			bool flag8 = ((pillForce == null || pillForce == "music") ? true : false);
			flag7 = flag8;
		}
		bool flag9 = flag7;
		bool flag10 = false;
		bool flag11 = false;
		if (_pillForce != null && !flag && !flag2)
		{
			bool flag12 = media.HasMedia && current.MusicInPill;
			switch (_pillForce)
			{
			case "music":
				if (flag12)
				{
					flag5 = (flag6 = false);
					if (!flag3 && !flag4)
					{
						flag3 = media.IsPlaying;
					}
					break;
				}
				goto default;
			case "timer":
				if (Hub.Timer.Active || Hub.Stopwatch.Active)
				{
					flag3 = (flag4 = false);
					break;
				}
				goto default;
			case "weather":
				if (Hub.Weather.HasData)
				{
					flag3 = (flag4 = (flag5 = (flag6 = false)));
					flag10 = true;
					break;
				}
				goto default;
			case "clock":
				flag3 = (flag4 = (flag5 = (flag6 = false)));
				flag11 = true;
				break;
			default:
				_pillForce = null;
				break;
			}
		}
		bool flag13 = (_miniMode = current.MiniIsland && !flag && !flag2);
		string text2 = null;
		string glyph = null;
		string color = "#30D158";
		ImageSource art = null;
		IIslandPage page = null;
		if (flag13)
		{
			if (flag5)
			{
				glyph = "\ue916";
				color = "#FF9F0A";
				text2 = Fmt.Time(Hub.Timer.Remaining) + (Hub.Timer.Running ? "" : "  ⏸");
				page = TimerP;
			}
			else if (flag3 || flag4)
			{
				art = media.Art;
				glyph = ((media.Art == null) ? "\ue8d6" : null);
				text2 = media.Title;
				page = Music;
			}
			else if (flag9)
			{
				glyph = "\uec05";
				color = IslandRadio.Current?.Color ?? "#30D158";
				text2 = IslandRadio.Current?.Name;
				page = Music;
			}
			else if (flag6)
			{
				glyph = "\ue916";
				text2 = Fmt.Time(Hub.Stopwatch.Elapsed);
				page = TimerP;
			}
			else
			{
				if (current.ShowDownloads)
				{
					SystemWatchers watch = _watch;
					if (watch != null && watch.Download.HasValue)
					{
						glyph = "\ue896";
						color = "#0A84FF";
						text2 = Fmt.Size(_watch.Download.Value.bytes);
						goto IL_03de;
					}
				}
				if (SteamWatch.Active != null)
				{
					glyph = "\ue7fc";
					color = "#66C0F4";
					text2 = SteamWatch.PillText();
				}
			}
			goto IL_03de;
		}
		goto IL_03f0;
		IL_03de:
		flag3 = (flag4 = (flag5 = (flag6 = (flag9 = false))));
		flag11 = true;
		goto IL_03f0;
		IL_03f0:
		UpdateSide(text2, glyph, color, art, page);
		PillEyes.Visibility = ((flag13 || Mascot.None) ? Visibility.Collapsed : Visibility.Visible);
		bool flag14 = Hub.Claude != null && Hub.Claude.Working;
		bool flag15 = flag14 && !flag && !flag2 && !flag5;
		bool flag16 = current.ShowDownloads && (_watch?.Download.HasValue ?? false);
		bool flag17 = !flag13 && !flag && !flag2 && !flag5 && (flag16 || SteamWatch.Active != null);
		PillDl.Visibility = ((!flag17) ? Visibility.Collapsed : Visibility.Visible);
		bool flag18 = !flag13 && current.PillLayout && !flag && !flag2 && !string.IsNullOrEmpty(_watch?.LayoutCode);
		PillLang.Visibility = ((!flag18) ? Visibility.Collapsed : Visibility.Visible);
		if (flag18)
		{
			PillLangText.Text = _watch.LayoutCode;
		}
		bool flag19 = !flag13 && current.ShowDesktopNumber && !flag && !flag2 && _watch != null && _watch.DesktopCount > 1;
		PillDesk.Visibility = ((!flag19) ? Visibility.Collapsed : Visibility.Visible);
		PillAwake.Visibility = ((!KeepAwake.On || flag13 || flag || flag2) ? Visibility.Collapsed : Visibility.Visible);
		if (flag19)
		{
			PillDeskText.Text = (_watch.DesktopIndex + 1).ToString();
		}
		PillRec.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		PillStop.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		if (flag && PillRec.Tag == null)
		{
			PillRec.Tag = 1;
			PillRec.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1.0, 0.25, TimeSpan.FromMilliseconds(700L))
			{
				AutoReverse = true,
				RepeatBehavior = RepeatBehavior.Forever
			});
		}
		if (!flag && PillRec.Tag != null)
		{
			PillRec.Tag = null;
			PillRec.BeginAnimation(UIElement.OpacityProperty, null);
		}
		PillGame.Visibility = ((!flag2) ? Visibility.Collapsed : Visibility.Visible);
		PillArt.Visibility = ((!(flag3 || flag4) || media.Art == null) ? Visibility.Collapsed : Visibility.Visible);
		PillArtBrush.ImageSource = media.Art;
		PillTimerIcon.Visibility = ((!(flag5 || flag6)) ? Visibility.Collapsed : Visibility.Visible);
		PillTimerIcon.Foreground = new SolidColorBrush(ThemeManager.C(flag6 ? "#30D158" : "#FF9F0A"));
		PillEyes.Typing = flag14;
		HeaderEyes.Typing = flag14;
		string text3 = null;
		if (flag3 && text == "lyrics")
		{
			text3 = media.PillLyric();
		}
		bool flag20 = false;
		string text4;
		if (flag)
		{
			text4 = "Запись · " + Fmt.Time(Hub.Recorder.Elapsed);
		}
		else if (flag2)
		{
			text4 = string.Join(" · ", GameParts());
		}
		else if (flag5)
		{
			text4 = Fmt.Time(Hub.Timer.Remaining) + (Hub.Timer.Running ? "" : "  ⏸");
		}
		else if (!string.IsNullOrWhiteSpace(text3))
		{
			text4 = text3;
			flag20 = true;
		}
		else if ((flag3 || flag4) && text != "normal")
		{
			text4 = media.Title;
			flag20 = true;
		}
		else if (!flag9)
		{
			text4 = (flag6 ? (Fmt.Time(Hub.Stopwatch.Elapsed) + (Hub.Stopwatch.Running ? "" : "  ⏸")) : ((flag17 && flag16) ? (Fmt.Size(_watch.Download.Value.bytes) + ((_watch.Download.Value.speed > 1024.0) ? (" · " + Fmt.Size((long)_watch.Download.Value.speed) + "/с") : "")) : ((!flag17) ? ((current.PillDate ? (Fmt.PillDate(DateTime.Now) + " · ") : "") + DateTime.Now.ToString(current.PillSeconds ? "HH:mm:ss" : "HH:mm")) : SteamWatch.PillText())));
		}
		else
		{
			text4 = IslandRadio.Current?.Name ?? "";
			flag20 = true;
		}
		PillCenter.FontWeight = (flag20 ? FontWeights.Medium : FontWeights.SemiBold);
		PillCenter.FontSize = (flag20 ? 12.5 : 13.0);
		if (text4 != _lastCenter)
		{
			PillCenter.Text = (flag20 ? Loc.Raw(text4) : text4);
			if (flag20 && _lastCenter != null)
			{
				PillCenter.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.2, 1.0, TimeSpan.FromMilliseconds(260L)));
			}
			_lastCenter = text4;
		}
		PillRing.Visibility = ((!flag5) ? Visibility.Collapsed : Visibility.Visible);
		PillRing.Progress = 1.0 - Hub.Timer.Progress;
		PillClaude.Visibility = ((!flag15) ? Visibility.Collapsed : Visibility.Visible);
		if (flag15 && PillClaude.Tag == null)
		{
			PillClaude.Tag = 1;
			PillClaudeRot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0.0, 360.0, TimeSpan.FromSeconds(2.4))
			{
				RepeatBehavior = RepeatBehavior.Forever
			});
		}
		if (!flag15 && PillClaude.Tag != null)
		{
			PillClaude.Tag = null;
			PillClaudeRot.BeginAnimation(RotateTransform.AngleProperty, null);
		}
		bool flag21 = !flag && !flag5 && !flag15 && flag4;
		PillCtrls.Visibility = ((!flag21) ? Visibility.Collapsed : Visibility.Visible);
		PillPlay.Text = (media.IsPlaying ? "\ue769" : "\ue768");
		PillEq.Visibility = ((flag || flag5 || flag15 || !(flag3 || flag9) || flag21) ? Visibility.Collapsed : Visibility.Visible);
		PillEq.Playing = flag3 || flag9;
		bool flag22 = !flag && !flag2 && !flag5 && !flag15 && !flag3 && !flag9 && !flag21 && (current.WeatherInPill || flag10) && !flag11 && Hub.Weather.HasData;
		PillWeather.Visibility = ((!flag22) ? Visibility.Collapsed : Visibility.Visible);
		if (Hub.Weather.HasData)
		{
			PillWeatherIcon.Kind = Hub.Weather.Kind;
			PillTemp.Text = WeatherService.Deg(Hub.Weather.Temp);
		}
		UpdateMini();
		if (_mode == Mode.Collapsed)
		{
			UpdateTargets();
		}
		RaiseMirror();
	}

	private double CollapsedWidth()
	{
		CollapsedView.Measure(new System.Windows.Size(double.PositiveInfinity, 36.0));
		PillCenter.Measure(new System.Windows.Size(400.0, 36.0));
		double val = PillEyes.MascotWidth + (double)((PillArt.Visibility == Visibility.Visible) ? 27 : 0) + (double)((PillTimerIcon.Visibility == Visibility.Visible) ? 21 : 0) + (double)((PillRec.Visibility == Visibility.Visible) ? 19 : 0) + (double)((PillGame.Visibility == Visibility.Visible) ? 23 : 0) + (double)((PillDl.Visibility == Visibility.Visible) ? 21 : 0) + (double)((PillLang.Visibility == Visibility.Visible) ? 29 : 0) + (double)((PillDesk.Visibility == Visibility.Visible) ? 20 : 0);
		double val2 = ((PillStop.Visibility == Visibility.Visible) ? 18 : ((PillRing.Visibility == Visibility.Visible) ? 17 : ((PillClaude.Visibility == Visibility.Visible) ? 16 : ((PillCtrls.Visibility == Visibility.Visible) ? 60 : ((PillEq.Visibility == Visibility.Visible) ? 20 : ((PillWeather.Visibility == Visibility.Visible) ? 46 : 0))))));
		double num = Math.Max(val, val2);
		if (_miniMode)
		{
			return Math.Clamp(27.0 + PillCenter.DesiredSize.Width + 14.0 + 13.0, 96.0, 560.0);
		}
		return Math.Clamp(13.0 + num + 10.0 + PillCenter.DesiredSize.Width + 10.0 + num + 13.0, 196.0, 560.0);
	}

	private void BeginSession(int pid, string procName)
	{
		GameSession gs = _gs;
		if (gs != null && gs.Pid == pid)
		{
			return;
		}
		if (_gs != null)
		{
			FinishSession();
		}
		NetPing.NewSession();
		GameSession gameSession = new GameSession
		{
			Pid = pid,
			Name = procName,
			Start = DateTime.Now
		};
		try
		{
			Process processById = Process.GetProcessById(pid);
			gameSession.Path = processById.MainModule?.FileName;
			FileVersionInfo fileVersionInfo = ((gameSession.Path != null) ? FileVersionInfo.GetVersionInfo(gameSession.Path) : null);
			string text = fileVersionInfo?.FileDescription;
			if (string.IsNullOrWhiteSpace(text) || text.Length > 40)
			{
				text = fileVersionInfo?.ProductName;
			}
			if (!string.IsNullOrWhiteSpace(text) && text.Length <= 40)
			{
				gameSession.Name = text.Trim();
			}
		}
		catch
		{
		}
		if (gameSession.Name == procName && procName.Length > 0)
		{
			char reference = char.ToUpper(procName[0]);
			gameSession.Name = string.Concat(new ReadOnlySpan<char>(ref reference), procName.Substring(1));
		}
		_gs = gameSession;
		Hub.Stats.Acquire();
		if (_gsTimer == null)
		{
			_gsTimer = new DispatcherTimer
			{
				Interval = TimeSpan.FromSeconds(1L)
			};
			_gsTimer.Tick += delegate
			{
				SessionTick();
			};
		}
		_gsTimer.Start();
	}

	private void SessionTick()
	{
		GameSession gs = _gs;
		if (gs == null)
		{
			_gsTimer?.Stop();
			return;
		}
		bool flag;
		try
		{
			flag = !Process.GetProcessById(gs.Pid).HasExited;
		}
		catch
		{
			flag = false;
		}
		if (!flag)
		{
			FinishSession();
		}
		else
		{
			if (!_watch.Fullscreen || _watch.FgPid != gs.Pid)
			{
				return;
			}
			if (_inGame)
			{
				_gameExcl |= Native.ExclusiveGame;
			}
			if (_inGame && _keysOverlay == null && Pro.KeysInGame && !GameGuard.Anywhere)
			{
				KeysOverlay(show: true);
			}
			SystemStats stats = Hub.Stats;
			gs.MaxCpu = Math.Max(gs.MaxCpu, stats.Cpu);
			if (stats.Gpu >= 0.0)
			{
				gs.MaxGpu = Math.Max(gs.MaxGpu, stats.Gpu);
			}
			if (!_game.Active)
			{
				return;
			}
			int? fps = _game.Fps;
			if (fps.HasValue)
			{
				int valueOrDefault = fps.GetValueOrDefault();
				if (valueOrDefault > 0)
				{
					gs.Fps.Add(valueOrDefault);
				}
			}
		}
	}

	private void FinishSession()
	{
		GameSession gs = _gs;
		_gs = null;
		_gsTimer?.Stop();
		SystemStats.GameLoad = null;
		Hub.Stats.Release();
		if (gs != null)
		{
			if (_watch.Fullscreen && _watch.FgPid == gs.Pid)
			{
				_watch.ResetFullscreen();
			}
			if (_game.Active && !_watch.Fullscreen)
			{
				_game.Stop();
			}
			Typing.AddGame(gs.Name, gs.Path, DateTime.Now - gs.Start);
			ShowSessionSummary(gs, DateTime.Now - gs.Start);
		}
	}

	private async void ShowSessionSummary(GameSession g, TimeSpan dur)
	{
		if (dur.TotalMinutes < 2.0)
		{
			return;
		}
		double num = 12.5 - (DateTime.Now - _afterGameAt).TotalSeconds;
		if (num > 0.0 && num <= 12.5)
		{
			await Task.Delay((int)(num * 1000.0));
		}
		List<string> list = new List<string>();
		int num2 = (int)dur.TotalHours;
		int minutes = dur.Minutes;
		list.Add((num2 > 0) ? $"{num2} {L("ч", "h", "год")} {minutes} {L("мин", "min", "хв")}" : $"{minutes} {L("мин", "min", "хв")}");
		if (g.Fps.Count > 0)
		{
			list.Add($"{L("средний FPS", "avg FPS", "середній FPS")} {(int)Math.Round(g.Fps.Average())}");
		}
		if (g.MaxCpu > 0.0)
		{
			list.Add($"CPU {L("до", "up to", "до")} {Math.Round(g.MaxCpu)}%");
		}
		if (g.MaxGpu > 0.0)
		{
			list.Add($"GPU {L("до", "up to", "до")} {Math.Round(g.MaxGpu)}%");
		}
		string text = NetPing.SessionText();
		if (text != null)
		{
			list.Add(text);
		}
		ImageSource imageSource = null;
		try
		{
			if (!string.IsNullOrEmpty(g.Path))
			{
				imageSource = IconCache.ForFile(g.Path);
			}
		}
		catch
		{
		}
		ShowActivity((imageSource == null) ? "\ue7fc" : null, "#30D158", L("Итоги", "Session recap", "Підсумки") + " · " + g.Name, string.Join(" · ", list), null, 10.0, force: true, null, eyes: false, imageSource);
		PillEyes.Emote(Emotion.Cool);
		static string L(string ru, string en, string uk)
		{
			if (!Loc.En)
			{
				if (!Loc.Uk)
				{
					return ru;
				}
				return uk;
			}
			return en;
		}
	}

	public void DebugSessionSummary(string exe)
	{
		GameSession gameSession = new GameSession
		{
			Name = "Counter-Strike 2",
			Path = exe,
			Start = DateTime.Now.AddMinutes(-135.0),
			MaxCpu = 64.0,
			MaxGpu = 87.0
		};
		gameSession.Fps.AddRange(new int[4] { 140, 150, 142, 145 });
		ShowSessionSummary(gameSession, TimeSpan.FromMinutes(135L));
	}

	private async void PastePlain()
	{
		string text = null;
		try
		{
			if (System.Windows.Clipboard.ContainsText())
			{
				text = System.Windows.Clipboard.GetText();
			}
		}
		catch
		{
		}
		if (string.IsNullOrEmpty(text))
		{
			ShowActivity("\ue77f", "#636366", "В буфере нет текста", "Скопируйте текст и нажмите " + Hotkeys.Text("pasteplain"), null, 2.4, force: true);
			return;
		}
		int vk = Hotkeys.MainVk("pasteplain");
		for (int i = 0; i < 60; i++)
		{
			if ((Native.GetAsyncKeyState(18) & 0x8000) == 0 && (Native.GetAsyncKeyState(91) & 0x8000) == 0 && (vk == 0 || (Native.GetAsyncKeyState(vk) & 0x8000) == 0))
			{
				break;
			}
			await Task.Delay(15);
		}
		try
		{
			System.Windows.Clipboard.SetDataObject(new System.Windows.DataObject(System.Windows.DataFormats.UnicodeText, text), copy: true);
		}
		catch
		{
			await Task.Delay(80);
			try
			{
				System.Windows.Clipboard.SetDataObject(new System.Windows.DataObject(System.Windows.DataFormats.UnicodeText, text), copy: true);
			}
			catch
			{
				return;
			}
		}
		List<Native.INPUT> list = new List<Native.INPUT>();
		if (((uint)Native.GetAsyncKeyState(16) & 0x8000u) != 0)
		{
			list.Add(Key(16, up: true));
		}
		list.Add(Key(17, up: false));
		list.Add(Key(86, up: false));
		list.Add(Key(86, up: true));
		list.Add(Key(17, up: true));
		Native.SendInput((uint)list.Count, list.ToArray(), Marshal.SizeOf<Native.INPUT>());
		static Native.INPUT Key(ushort k, bool up)
		{
			Native.INPUT result = default(Native.INPUT);
			result.type = 1u;
			result.U = new Native.InputUnion
			{
				ki = new Native.KEYBDINPUT
				{
					wVk = k,
					dwFlags = (up ? 2u : 0u)
				}
			};
			return result;
		}
	}

	private void PauseForCall()
	{
		MediaUse u = CallNow;
		bool flag = u != null && u.Mic && CallApps.Any((string c) => u.App.Contains(c, StringComparison.OrdinalIgnoreCase));
		MediaService i = Hub.Media;
		if (flag && Settings.Current.PauseOnCall && IslandRadio.Active)
		{
			_radioPausedForCall = true;
			IslandRadio.Stop();
		}
		else if (!flag && _radioPausedForCall)
		{
			_radioPausedForCall = false;
			if (!IslandRadio.Active && (i == null || !i.HasMedia || !i.IsPlaying))
			{
				IslandRadio.Toggle();
			}
		}
		if (flag && Settings.Current.PauseOnCall && i != null && i.HasMedia && i.IsPlaying)
		{
			_pausedForCall = true;
			i.PlayPause();
		}
		else
		{
			if (flag || !_pausedForCall)
			{
				return;
			}
			_pausedForCall = false;
			DispatcherTimer t = new DispatcherTimer
			{
				Interval = TimeSpan.FromSeconds(1.2)
			};
			t.Tick += delegate
			{
				t.Stop();
				if (i != null && i.HasMedia && !i.IsPlaying)
				{
					i.PlayPause();
				}
			};
			t.Start();
		}
	}

	private void KeysOverlay(bool show)
	{
		show &= Pro.KeysInGame;
		if (show && _keysOverlay == null && GameGuard.Anywhere)
		{
			return;
		}
		if (show && _keysOverlay == null)
		{
			_keysOverlay = new KeysOverlayWindow();
			_keysOverlay.Closed += delegate
			{
				_keysOverlay = null;
			};
			_keysOverlay.Show();
		}
		else if (!show && _keysOverlay != null)
		{
			_keysOverlay.Close();
		}
	}

	private List<string> GameParts()
	{
		_ = Settings.Current;
		SystemStats stats = Hub.Stats;
		List<string> list = new List<string>();
		string text = MatchStats.PillText();
		if (text != null)
		{
			list.Add(text);
		}
		if (_game.Fps.HasValue)
		{
			list.Add(_game.Fps.Value + " FPS");
		}
		if (text == null)
		{
			list.Add("CPU " + Math.Round(stats.Cpu) + "%");
			if (stats.Gpu >= 0.0)
			{
				list.Add("GPU " + Math.Round(stats.Gpu) + "%");
			}
		}
		if (Pro.PingInGameOn && NetPing.Running)
		{
			if (NetPing.Lost)
			{
				list.Add(Loc.T("нет сети"));
			}
			else
			{
				int? ms = NetPing.Ms;
				if (ms.HasValue)
				{
					list.Add(ms.GetValueOrDefault() + " " + Loc.T("мс"));
				}
			}
		}
		return list;
	}

	private bool FgOnIslandScreen()
	{
		IntPtr foregroundWindow = Native.GetForegroundWindow();
		if (foregroundWindow != IntPtr.Zero && _hwnd != IntPtr.Zero)
		{
			return Native.MonitorFromWindow(foregroundWindow, 2u) == Native.MonitorFromWindow(_hwnd, 2u);
		}
		return true;
	}

	private void OnFullscreen(bool on)
	{
		string value = (_watch.FgName ?? "").ToLowerInvariant();
		if (!on)
		{
			if (_inGame && (DateTime.Now - _gameFsAt).TotalSeconds < 10.0 && GameRunning)
			{
				Log.Write($"game: {_gameProc} left fullscreen after {(DateTime.Now - _gameFsAt).TotalSeconds:0.0} s, exclusive {_gameExcl}, mode {Pro.GameMode}");
			}
			SetInGame(on: false);
			Hub.Pet?.AvoidGame(null);
			Hub.Widgets?.Game(null);
			GameHud.Set(on: false);
			_game.Stop();
			KeysOverlay(show: false);
			StickyKeys.Suppress(on: false);
			SetAutoHidden(hide: false);
			UpdateScreenSnow();
			UpdatePill();
			ScreenGuard.GameOver();
			ShowDelayed();
			if (_frameLater)
			{
				SetFrame(_bigFrame, force: true);
				UpdateTargets();
			}
			if (_homeLater)
			{
				ReturnHome();
			}
			if (_underGame && Pro.GameMode == "fps" && (DateTime.Now - Settings.Current.ScreenHintShown).TotalDays > 14.0)
			{
				Settings.Current.ScreenHintShown = DateTime.Now;
				Settings.Save();
				if (AfterGame == null)
				{
					AfterGame = delegate
					{
						ShowActivity("\ue7fc", "#FF9F0A", "В игре не видно FPS?", "Поставьте в игре режим «Полноэкранный в окне»", null, 9.0, force: true);
					};
				}
			}
			_underGame = false;
			if (AfterGame != null)
			{
				Action afterGame = AfterGame;
				AfterGame = null;
				_afterGameAt = DateTime.Now;
				base.Dispatcher.BeginInvoke(afterGame, DispatcherPriority.Background);
			}
			return;
		}
		bool flag = _watch.FgHiddenApp || ((ReadOnlySpan<string>)NotGames).Contains(value);
		if (!flag && !_inGame)
		{
			_gamePid = _watch.FgPid;
			_gameProc = _watch.FgName;
		}
		if (!flag && !_inGame)
		{
			_gameFsAt = DateTime.Now;
			_gameExcl = false;
		}
		if (!flag)
		{
			_gameExcl |= Native.ExclusiveGame;
		}
		SetInGame(!flag);
		if (!_watch.FgHiddenApp)
		{
			IntPtr foregroundWindow = Native.GetForegroundWindow();
			if (foregroundWindow != IntPtr.Zero)
			{
				Hub.Pet?.AvoidGame(Screen.FromHandle(foregroundWindow).Bounds);
			}
		}
		else
		{
			Hub.Pet?.AvoidGame(null);
		}
		IntPtr foregroundWindow2 = Native.GetForegroundWindow();
		Hub.Widgets?.Game((!flag && foregroundWindow2 != IntPtr.Zero) ? new System.Drawing.Rectangle?(Screen.FromHandle(foregroundWindow2).Bounds) : null);
		KeysOverlay(!flag);
		if (!flag && Settings.Current.NoStickyKeys)
		{
			StickyKeys.Suppress(on: true);
		}
		bool showInFullscreen = Settings.Current.ShowInFullscreen;
		if (flag || (Pro.GameMode != "fps" && !showInFullscreen))
		{
			if (!flag)
			{
				_game.Start(_watch.FgPid, _watch.FgName);
				BeginSession(_watch.FgPid, _watch.FgName);
			}
			else
			{
				_game.Stop();
			}
			bool flag2 = FgOnIslandScreen();
			SetAutoHidden(_watch.FgHiddenApp || (flag2 && !showInFullscreen && (Settings.Current.HideInFullscreen || ((!flag) ? (Pro.GameMode != "fps") : (Settings.Current.HideOnFullscreenVideo && ((ReadOnlySpan<string>)VideoApps).Contains(value))))));
			GameHud.Set(!flag && Pro.GameMode == "corner");
		}
		else
		{
			SetAutoHidden(hide: false);
			if (_mode == Mode.Expanded)
			{
				GoCollapsed();
			}
			_game.Start(_watch.FgPid, _watch.FgName);
			BeginSession(_watch.FgPid, _watch.FgName);
			GameHud.Set(Pro.GameMode == "corner");
			if (!GameMonitor.IsAdmin && Pro.GameMode == "fps" && (DateTime.Now - Settings.Current.FpsHintShown).TotalHours > 20.0)
			{
				Settings.Current.FpsHintShown = DateTime.Now;
				Settings.Save();
				if (AfterGame == null)
				{
					AfterGame = delegate
					{
						ShowActivity("\ue7fc", "#30D158", "Хотите видеть FPS в игре?", "Windows показывает FPS только с правами администратора", null, 8.0, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[1] { ("Включить", GameMonitor.RestartAsAdmin, true) });
					};
				}
			}
		}
		UpdateScreenSnow();
		UpdatePill();
	}

	public void RefreshMini()
	{
		UpdateMini();
	}

	private void UpdateMini()
	{
		MediaUse mediaUse = _calls?.Current;
		if (mediaUse != null && !mediaUse.Camera && _gameProc != null && string.Equals(System.IO.Path.GetFileNameWithoutExtension(mediaUse.Path ?? mediaUse.App), _gameProc, StringComparison.OrdinalIgnoreCase))
		{
			mediaUse = null;
		}
		bool flag = mediaUse != null && Settings.Current.CallIsland && !_autoHidden && (_mode == Mode.Collapsed || _mode == Mode.Activity);
		if (mediaUse != null)
		{
			MiniTime.Text = Fmt.Time(DateTime.Now - mediaUse.Since);
			MiniGlyph.Text = (mediaUse.Camera ? "\ue714" : "\ue720");
			MiniGlyph.Foreground = new SolidColorBrush(ThemeManager.C(mediaUse.Camera ? "#30D158" : "#FF9F0A"));
			ImageSource imageSource = ((mediaUse.Path != null) ? IconCache.ForFile(mediaUse.Path) : null);
			MiniIcon.Source = imageSource;
			MiniBadge.Visibility = ((imageSource != null) ? Visibility.Collapsed : Visibility.Visible);
			MiniLetter.Text = ((mediaUse.App.Length > 0) ? mediaUse.App.Substring(0, 1).ToUpper() : "?");
			MiniBadge.Background = new SolidColorBrush(ThemeManager.C(NotificationWatcher.Friendly(mediaUse.App).color));
			Mini.ToolTip = mediaUse.App + (mediaUse.Camera ? " · камера" : " · микрофон");
		}
		if (flag == _miniShown)
		{
			ApplyGeometry();
			return;
		}
		_miniShown = flag;
		Mini.IsHitTestVisible = flag;
		BackEase easingFunction = new BackEase
		{
			EasingMode = EasingMode.EaseOut,
			Amplitude = 0.4
		};
		Mini.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(flag ? 1 : 0, TimeSpan.FromMilliseconds(flag ? 260 : 160)));
		MiniScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(flag ? 1.0 : 0.6, TimeSpan.FromMilliseconds(320L))
		{
			EasingFunction = easingFunction
		});
		MiniScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(flag ? 1.0 : 0.6, TimeSpan.FromMilliseconds(320L))
		{
			EasingFunction = easingFunction
		});
		ApplyGeometry();
	}

	public void ClaudeRequestTimedOut(ClaudeRequest r)
	{
		if (ClaudeP.Current == r)
		{
			ClaudeP.Drop(r);
			ShowActivity(null, "#D97757", "Claude Code ждёт ответа", "Ответьте в терминале", null, 4.0, force: true, null, eyes: false, null, round: false, claude: true);
		}
	}

	private void TrackCursor()
	{
		if (_hwnd == IntPtr.Zero || (_autoHidden && !_toastPeek) || !Native.GetCursorPos(out var p))
		{
			return;
		}
		if (_under && CoveredAt(p))
		{
			if (_pullX != 0.0 || _pullW != 0.0 || _pullH != 0.0)
			{
				_pullX = (_pullW = (_pullH = 0.0));
				UpdateTargets();
			}
			_hoverSince = DateTime.MaxValue;
			PillEyes.Look(0.0, 0.2);
			return;
		}
		DpiScale dpi = VisualTreeHelper.GetDpi(this);
		System.Drawing.Rectangle bounds = HereScreen.Bounds;
		double effectiveScale = EffectiveScale;
		double num = ((_mode == Mode.Hidden) ? 3 : ((!Settings.Current.EdgeStyle) ? 8 : 0));
		double num2 = (double)_winCx + ((_mode == Mode.Collapsed) ? (_x.Target - _pullX) : _x.Target) * effectiveScale * dpi.DpiScaleX;
		double num3 = (double)bounds.Top + (num + _h.Value / 2.0) * effectiveScale * dpi.DpiScaleY;
		double num4 = ((double)p.X - num2) / dpi.DpiScaleX / effectiveScale;
		double num5 = ((double)p.Y - num3) / dpi.DpiScaleY / effectiveScale;
		bool flag = Math.Abs(num4) <= _w.Value / 2.0 + 4.0 && num5 >= 0.0 - (_h.Value / 2.0 + num + 8.0) && num5 <= _h.Value / 2.0 + 4.0;
		if (!flag && (Mini.Opacity > 0.05 || (_side?.Opacity ?? 0.0) > 0.05) && Math.Abs(num4) <= _w.Value / 2.0 + 230.0 && num5 <= _h.Value / 2.0 + 10.0)
		{
			try
			{
				flag = InputHitTest(PointFromScreen(new System.Windows.Point(p.X, p.Y))) is DependencyObject descendant && (Mini.IsAncestorOf(descendant) || (_side != null && _side.IsAncestorOf(descendant)));
			}
			catch
			{
			}
		}
		bool flag2 = _inGame && FgOnIslandScreen();
		bool flag3 = _urgentToast && _mode == Mode.Activity;
		if (Gpu)
		{
			SetRegionSuppressed(flag2 && !flag3 && !_dragging && (!CtrlDown || !GamePos) && _mode != Mode.Expanded && Math.Abs(num4) <= _w.Value / 2.0 + 30.0 && num5 <= _h.Value / 2.0 + 30.0);
		}
		if (Gpu)
		{
			SetRegionTight(!flag && _mode != Mode.Expanded && !_dragging && !_pressAt.HasValue && !IslandHost.IsMouseCaptured && Math.Abs(num4) <= _w.Value / 2.0 + 260.0 && num5 <= _h.Value / 2.0 + 60.0);
		}
		if (flag2 && _mode != Mode.Expanded)
		{
			SetClickThrough((!(CtrlDown && flag) || !GamePos) && !(flag3 && flag) && !_dragging);
		}
		else if (!_pressAt.HasValue && !IslandHost.IsMouseCaptured)
		{
			SetClickThrough(!flag);
		}
		double num6 = (double)Math.Clamp(Settings.Current.IslandOpacity, 20, 100) / 100.0;
		double num7 = ((_mode != Mode.Expanded) ? ((!_inGame) ? ((flag || _pressAt.HasValue) ? 1.0 : num6) : ((_dragging || flag3 || (CtrlDown && GamePos)) ? 1.0 : ((Math.Abs(num4) <= _w.Value / 2.0 + 30.0 && num5 <= _h.Value / 2.0 + 30.0) ? 0.15 : num6))) : ((DateTime.Now < OpacityPreviewUntil) ? num6 : 1.0));
		if (Math.Abs(WinOpacity - num7) > 0.02)
		{
			WinOpacity += (num7 - WinOpacity) * 0.4;
		}
		else if (WinOpacity != num7)
		{
			WinOpacity = num7;
		}
		if (Math.Sqrt(num4 * num4 + num5 * num5) < 700.0)
		{
			PillEyes.Look(num4 / 220.0, num5 / 120.0);
			HeaderEyes.Look(num4 / 300.0, num5 / 200.0);
		}
		else
		{
			PillEyes.Look(0.0, 0.2);
			HeaderEyes.Look(0.0, 0.2);
		}
		if (_mode == Mode.Collapsed || _mode == Mode.Hidden)
		{
			double num8 = _w.Value / 2.0;
			double num9 = Math.Max(0.0, Math.Abs(num4) - num8);
			double num10 = Math.Max(0.0, Math.Abs(num5) - _h.Value / 2.0);
			double num11 = Math.Sqrt(num9 * num9 + num10 * num10 * 1.6);
			double num12 = 150.0;
			double num13 = ((num11 < num12 && Settings.Current.PullToMouse) ? (1.0 - num11 / num12) : 0.0);
			num13 = num13 * num13 * (3.0 - 2.0 * num13);
			double num14 = Math.Clamp(num4 * 0.09, -18.0, 18.0) * num13;
			double num15 = 16.0 * num13;
			double num16 = 4.0 * num13;
			if (Math.Abs(num14 - _pullX) > 0.25 || Math.Abs(num15 - _pullW) > 0.25 || Math.Abs(num16 - _pullH) > 0.1)
			{
				_pullX = ((_mode == Mode.Hidden) ? 0.0 : num14);
				_pullW = num15;
				_pullH = num16;
				UpdateTargets();
			}
			bool isMouseOver = IslandHost.IsMouseOver;
			if (!isMouseOver)
			{
				_hoverBlocked = false;
			}
			if (Settings.Current.ExpandOnHover && _mode == Mode.Collapsed && isMouseOver && !_hoverBlocked)
			{
				if (_hoverSince == DateTime.MaxValue)
				{
					_hoverSince = DateTime.Now;
				}
				else if ((DateTime.Now - _hoverSince).TotalMilliseconds > (double)Math.Clamp(Settings.Current.HoverDelayMs, 0, 2000))
				{
					_hoverSince = DateTime.MaxValue;
					Expand(DefaultPage(), activate: false);
					_hoverExpanded = true;
				}
			}
			else
			{
				_hoverSince = DateTime.MaxValue;
			}
		}
		else if (_mode == Mode.Expanded && _hoverExpanded && !base.IsActive)
		{
			if (IslandHost.IsMouseOver)
			{
				_leftAt = DateTime.MaxValue;
			}
			else if (_leftAt == DateTime.MaxValue)
			{
				_leftAt = DateTime.Now;
			}
			else if ((DateTime.Now - _leftAt).TotalMilliseconds > 650.0)
			{
				_leftAt = DateTime.MaxValue;
				GoCollapsed();
			}
		}
	}

	protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
	{
		base.OnPreviewMouseLeftButtonDown(e);
		if (_mode == Mode.Expanded || (_mode == Mode.Activity && e.OriginalSource is DependencyObject d && IsInside(d, ActButtons)))
		{
			return;
		}
		if (_mode == Mode.Collapsed && PillCtrls.Visibility == Visibility.Visible && e.OriginalSource is DependencyObject d2 && IsInside(d2, PillCtrls))
		{
			double x = e.GetPosition(PillCtrls).X;
			double num = Math.Max(1.0, PillCtrls.ActualWidth / 3.0);
			if (IsInside(d2, PillPrev) || (!IsInside(d2, PillPlay) && !IsInside(d2, PillNext) && x < num))
			{
				Hub.Media.Previous();
			}
			else if (IsInside(d2, PillNext) || (!IsInside(d2, PillPlay) && x >= num * 2.0))
			{
				Hub.Media.Next();
			}
			else
			{
				Hub.Media.PlayPause();
			}
			e.Handled = true;
		}
		else
		{
			_pressAt = e.GetPosition(this);
			_pressOnMascot = e.OriginalSource is DependencyObject d3 && IsInside(d3, PillEyes);
			IslandHost.CaptureMouse();
			e.Handled = true;
		}
	}

	protected override void OnPreviewMouseMove(System.Windows.Input.MouseEventArgs e)
	{
		base.OnPreviewMouseMove(e);
		if (!_pressAt.HasValue || _mode == Mode.Expanded)
		{
			return;
		}
		if (_dragging)
		{
			DragTo();
			return;
		}
		double num = e.GetPosition(this).X - _pressAt.Value.X;
		if (Math.Abs(num) > 12.0 && _mode == Mode.Collapsed && !Settings.Current.IslandLocked && (!_inGame || CtrlDown) && Native.GetCursorPos(out var p))
		{
			_dragging = true;
			_dragFrom = PosX;
			_dragStartX = p.X - (int)Math.Round(num * VisualTreeHelper.GetDpi(this).DpiScaleX);
			DragTo();
		}
		else if (e.GetPosition(this).Y - _pressAt.Value.Y < -8.0 && _mode != Mode.Hidden)
		{
			_pressAt = null;
			IslandHost.ReleaseMouseCapture();
		}
	}

	protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
	{
		base.OnPreviewMouseLeftButtonUp(e);
		if (!_pressAt.HasValue)
		{
			return;
		}
		_pressAt = null;
		IslandHost.ReleaseMouseCapture();
		if (_dragging)
		{
			_dragging = false;
			e.Handled = true;
			Settings.Save();
		}
		else
		{
			if (!IslandHost.IsMouseOver)
			{
				return;
			}
			e.Handled = true;
			switch (_mode)
			{
			case Mode.Hidden:
				ToggleHidden();
				break;
			case Mode.Activity:
				_actTimer.Stop();
				if (_actClick != null)
				{
					Action actClick = _actClick;
					_actClick = null;
					GoCollapsed();
					actClick();
				}
				else
				{
					Expand(DefaultPage());
				}
				break;
			case Mode.Collapsed:
			{
				if (Hub.Recorder.Recording)
				{
					Hub.Recorder.Stop();
					break;
				}
				if (_pressOnMascot && PillEyes.IsCharacter)
				{
					PillEyes.Emote();
					break;
				}
				bool flag = Hub.Media.IsPlaying && Hub.Media.HasMedia;
				bool flag2 = Hub.Timer.Active || Hub.Stopwatch.Active;
				double num = ((IslandHost.ActualWidth > 0.0) ? (e.GetPosition(IslandHost).X / IslandHost.ActualWidth) : 0.5);
				if (flag2 && flag)
				{
					IIslandPage page;
					if (!(num < 0.3))
					{
						IIslandPage timerP = TimerP;
						page = timerP;
					}
					else
					{
						IIslandPage timerP = Music;
						page = timerP;
					}
					Expand(page);
				}
				else if (flag2)
				{
					Expand(TimerP);
				}
				else
				{
					Expand(DefaultPage());
				}
				break;
			}
			case Mode.Expanded:
				break;
			}
		}
	}

	private static bool IsInside(DependencyObject d, DependencyObject parent)
	{
		while (d != null)
		{
			if (d == parent)
			{
				return true;
			}
			d = VisualTreeHelper.GetParent(d);
		}
		return false;
	}

	[DllImport("user32.dll", EntryPoint = "GetAncestor")]
	private static extern IntPtr RootOf(IntPtr h, uint flags);

	private bool OwnDialogOpened()
	{
		IntPtr foregroundWindow = Native.GetForegroundWindow();
		if (foregroundWindow != IntPtr.Zero && foregroundWindow != _hwnd)
		{
			return RootOf(foregroundWindow, 3u) == _hwnd;
		}
		return false;
	}

	protected override void OnClosing(CancelEventArgs e)
	{
		if (new StackTrace().ToString().Contains("WebView2"))
		{
			e.Cancel = true;
			Log.Write("ai: сайт хотел закрыть остров");
		}
		base.OnClosing(e);
	}

	protected override void OnDeactivated(EventArgs e)
	{
		base.OnDeactivated(e);
		if ((_mode != Mode.Expanded || _page != AiP || !OwnDialogOpened()) && _mode == Mode.Expanded && !_hoverExpanded)
		{
			GoCollapsed();
		}
	}

	protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.Key == Key.Escape && _mode == Mode.Expanded)
		{
			GoCollapsed();
			e.Handled = true;
		}
		else if ((e.Key == Key.Left || e.Key == Key.Right) && _mode == Mode.Expanded && _pages.Contains(_page) && _page != AiP && !(Keyboard.FocusedElement is System.Windows.Controls.TextBox) && !(Keyboard.FocusedElement is Slider))
		{
			GoPage((e.Key == Key.Right) ? 1 : (-1));
			e.Handled = true;
		}
	}

	private void SettingsBtn_Click(object sender, RoutedEventArgs e)
	{
		OpenSettings(null);
	}

	private void PrevBtn_Click(object sender, RoutedEventArgs e)
	{
		GoPage(-1);
	}

	private void NextBtn_Click(object sender, RoutedEventArgs e)
	{
		GoPage(1);
	}

	private void GoPage(int delta)
	{
		int num = _pages.IndexOf(_page);
		if (num >= 0)
		{
			Expand(_pages[(num + delta + _pages.Count) % _pages.Count]);
		}
	}

	private void CollapseBtn_Click(object sender, RoutedEventArgs e)
	{
		GoCollapsed();
	}

	private static string GlyphFor(IIslandPage p)
	{
		if (!(p is HomePage))
		{
			if (!(p is FriendsPage))
			{
				if (!(p is MusicPage))
				{
					if (!(p is WeatherPage))
					{
						if (!(p is TimerPage))
						{
							if (!(p is CalendarPage))
							{
								if (!(p is ControlPage))
								{
									if (!(p is WidgetsPage))
									{
										if (!(p is ClipboardPage))
										{
											if (!(p is AiPage))
											{
												if (!(p is NotesPage))
												{
													if (p is SettingsPage)
													{
														return "\ue713";
													}
													return "\ue10c";
												}
												return "\ue70b";
											}
											return "\ue99a";
										}
										return "\ue77f";
									}
									return "\ue80a";
								}
								return "\ue770";
							}
							return "\ue787";
						}
						return "\ue916";
					}
					return "\ue706";
				}
				return "\ue8d6";
			}
			return "\ue716";
		}
		return "\ue80f";
	}

	private static double TabX(int i)
	{
		return (double)i * 34.0 + (double)GroupStarts.Count((int g) => g <= i) * 10.0;
	}

	private void BuildDots()
	{
		Tabs.Children.Clear();
		_tabs.Clear();
		for (int i = 0; i < _pages.Count; i++)
		{
			int idx = i;
			TextBlock icon = new TextBlock
			{
				Text = GlyphFor(_pages[i]),
				Style = (Style)FindResource("Icon"),
				FontSize = 14.5
			};
			icon.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
			Border hit = new Border
			{
				Width = 34.0,
				Height = 30.0,
				CornerRadius = new CornerRadius(15.0),
				Background = System.Windows.Media.Brushes.Transparent,
				Cursor = System.Windows.Input.Cursors.Hand,
				ToolTip = _pages[i].Title,
				Child = icon,
				RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
				RenderTransform = new ScaleTransform(1.0, 1.0)
			};
			hit.MouseEnter += delegate
			{
				if (idx != _tabIdx)
				{
					icon.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
				}
			};
			hit.MouseLeave += delegate
			{
				if (idx != _tabIdx)
				{
					icon.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
				}
			};
			hit.MouseLeftButtonDown += delegate
			{
				ScaleTransform obj2 = (ScaleTransform)hit.RenderTransform;
				obj2.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.86, TimeSpan.FromMilliseconds(80L)));
				obj2.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.86, TimeSpan.FromMilliseconds(80L)));
			};
			hit.MouseLeftButtonUp += delegate
			{
				ScaleTransform obj = (ScaleTransform)hit.RenderTransform;
				DoubleAnimation animation = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(220L))
				{
					EasingFunction = new BackEase
					{
						EasingMode = EasingMode.EaseOut,
						Amplitude = 0.6
					}
				};
				obj.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
				obj.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
				Expand(_pages[idx]);
			};
			if (((ReadOnlySpan<int>)GroupStarts).Contains(i))
			{
				Border border = new Border
				{
					Width = 1.0,
					Height = 14.0,
					Margin = new Thickness(4.5, 0.0, 4.5, 0.0),
					VerticalAlignment = VerticalAlignment.Center,
					IsHitTestVisible = false
				};
				border.SetResourceReference(Border.BackgroundProperty, "DividerBrush");
				Tabs.Children.Add(border);
			}
			Tabs.Children.Add(hit);
			_tabs.Add((hit, icon));
		}
		Border border2 = new Border
		{
			Width = 1.0,
			Height = 14.0,
			Margin = new Thickness(4.5, 0.0, 4.5, 0.0),
			VerticalAlignment = VerticalAlignment.Center,
			IsHitTestVisible = false
		};
		border2.SetResourceReference(Border.BackgroundProperty, "DividerBrush");
		Tabs.Children.Add(border2);
		TextBlock gIcon = new TextBlock
		{
			Text = "\ue713",
			Style = (Style)FindResource("Icon"),
			FontSize = 14.5
		};
		gIcon.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
		Border border3 = new Border
		{
			Width = 34.0,
			Height = 30.0,
			CornerRadius = new CornerRadius(15.0),
			Background = System.Windows.Media.Brushes.Transparent,
			Cursor = System.Windows.Input.Cursors.Hand,
			ToolTip = Loc.T("Настройки"),
			Child = gIcon
		};
		border3.MouseEnter += delegate
		{
			gIcon.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		};
		border3.MouseLeave += delegate
		{
			gIcon.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
		};
		border3.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
		{
			e.Handled = true;
			OpenSettings(null);
		};
		Tabs.Children.Add(border3);
		TabPill.Width = 34.0;
		UpdatePlate.MouseEnter += delegate
		{
			UpdatePlate.Opacity = 0.85;
		};
		UpdatePlate.MouseLeave += delegate
		{
			UpdatePlate.Opacity = 1.0;
		};
		UpdatePlate.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
		{
			e.Handled = true;
			ClickUpdatePlate();
		};
		Updater.Changed += delegate
		{
			base.Dispatcher.BeginInvoke(new Action(ShowUpdatePlate));
		};
		Header.MouseWheel += delegate(object s, MouseWheelEventArgs e)
		{
			if (_pages.Contains(_page))
			{
				GoPage((e.Delta < 0) ? 1 : (-1));
			}
		};
	}

	private void ShowUpdatePlate()
	{
		if (!_updating)
		{
			string text = null;
			string text2 = null;
			if (_page is HomePage)
			{
				text = Updater.Ready;
				text2 = text ?? Updater.Found;
			}
			UpdatePlate.Visibility = ((text2 == null) ? Visibility.Collapsed : Visibility.Visible);
			if (text2 != null)
			{
				UpdatePlateText.Text = Loc.Raw((text != null) ? string.Format(Loc.T("Обновить до {0}"), text) : (Loc.T("Вышла версия") + " " + text2));
				UpdatePlate.ToolTip = ((text != null) ? Loc.Raw(Updater.FirstNote) : null);
			}
		}
	}

	private async void ClickUpdatePlate()
	{
		if (_updating)
		{
			return;
		}
		if (Updater.Ready == null)
		{
			OpenSettings("system");
			return;
		}
		_updating = true;
		UpdatePlateText.Text = Loc.T("Обновляю…");
		await Task.Delay(60);
		bool flag = false;
		try
		{
			flag = Updater.Apply();
		}
		catch (Exception ex)
		{
			Log.Write("update: " + ex.Message);
		}
		_updating = false;
		if (!flag)
		{
			ShowUpdatePlate();
		}
	}

	private void UpdateHeader()
	{
		ShowUpdatePlate();
		int num = _pages.IndexOf(_page);
		string text = _page?.Title ?? "";
		if (PageTitle.Text != text)
		{
			PageTitle.Text = text;
			PageTitle.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(260L)));
			PageTitleShift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(6.0, 0.0, TimeSpan.FromMilliseconds(300L))
			{
				EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseOut
				}
			});
		}
		TabTrack.Visibility = Visibility.Visible;
		TabPill.Opacity = ((num >= 0) ? 1 : 0);
		PageTitle.Margin = new Thickness(12.0, 0.0, 0.0, 0.0);
		if (num >= 0)
		{
			double num2 = TabX(num);
			if (_tabIdx < 0)
			{
				TabPill.BeginAnimation(Canvas.LeftProperty, null);
				Canvas.SetLeft(TabPill, num2);
			}
			else if (_tabIdx != num)
			{
				TabPill.BeginAnimation(Canvas.LeftProperty, new DoubleAnimation(num2, TimeSpan.FromMilliseconds(360L))
				{
					EasingFunction = new BackEase
					{
						EasingMode = EasingMode.EaseOut,
						Amplitude = 0.35
					}
				});
				TabPill.BeginAnimation(FrameworkElement.WidthProperty, new DoubleAnimation(34.0, 46.0, TimeSpan.FromMilliseconds(150L))
				{
					AutoReverse = true
				});
			}
		}
		for (int i = 0; i < _tabs.Count; i++)
		{
			_tabs[i].icon.SetResourceReference(TextBlock.ForegroundProperty, (i == num) ? "InvFgBrush" : "FgDimBrush");
		}
		_tabIdx = num;
	}

	private void ApplyGlow()
	{
		GlowDef glowDef = ThemeManager.Glows.FirstOrDefault((GlowDef x) => x.Id == Settings.Current.Glow);
		if (glowDef == null || glowDef.Colors.Length == 0)
		{
			Glow.Visibility = Visibility.Collapsed;
			_glowRot.BeginAnimation(RotateTransform.AngleProperty, null);
			return;
		}
		SetGlowBrush(glowDef.Colors);
		Glow.Visibility = Visibility.Visible;
		Glow.Opacity = 0.9;
		DoubleAnimation doubleAnimation = new DoubleAnimation(0.0, 360.0, TimeSpan.FromSeconds(7L))
		{
			RepeatBehavior = RepeatBehavior.Forever
		};
		Timeline.SetDesiredFrameRate(doubleAnimation, 30);
		_glowRot.BeginAnimation(RotateTransform.AngleProperty, doubleAnimation);
	}

	private void SetGlowBrush(string[] colors)
	{
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush
		{
			StartPoint = new System.Windows.Point(0.0, 0.0),
			EndPoint = new System.Windows.Point(1.0, 1.0),
			RelativeTransform = _glowRot
		};
		for (int i = 0; i < colors.Length; i++)
		{
			linearGradientBrush.GradientStops.Add(new GradientStop(ThemeManager.C(colors[i]), (double)i / (double)(colors.Length - 1)));
		}
		Glow.Stroke = linearGradientBrush;
	}

	private void PulseGlow()
	{
		bool keep = Glow.Visibility == Visibility.Visible;
		SetGlowBrush(new string[3] { "#FF9F0A", "#FFD60A", "#FF9F0A" });
		Glow.Visibility = Visibility.Visible;
		DoubleAnimation doubleAnimation = new DoubleAnimation(0.2, 1.0, TimeSpan.FromMilliseconds(450L))
		{
			AutoReverse = true,
			RepeatBehavior = new RepeatBehavior(4.0)
		};
		doubleAnimation.Completed += delegate
		{
			Glow.BeginAnimation(UIElement.OpacityProperty, null);
			if (keep)
			{
				ApplyGlow();
			}
			else
			{
				Glow.Visibility = Visibility.Collapsed;
			}
		};
		Glow.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
	}

	protected override void OnDragEnter(System.Windows.DragEventArgs e)
	{
		base.OnDragEnter(e);
		HandleDragOver(e);
	}

	protected override void OnDragOver(System.Windows.DragEventArgs e)
	{
		base.OnDragOver(e);
		HandleDragOver(e);
	}

	private void HandleDragOver(System.Windows.DragEventArgs e)
	{
		_dragLeaveTimer.Stop();
		if (!e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
		{
			e.Effects = System.Windows.DragDropEffects.None;
			e.Handled = true;
			return;
		}
		e.Effects = System.Windows.DragDropEffects.Copy;
		e.Handled = true;
		if (_mode == Mode.Collapsed || _mode == Mode.Activity || _mode == Mode.Hidden)
		{
			_actTimer.Stop();
			if (_mode == Mode.Hidden)
			{
				Island.Opacity = 1.0;
			}
			_mode = Mode.Drop;
			ShowView(DropView);
			UpdateTargets();
		}
	}

	protected override void OnDragLeave(System.Windows.DragEventArgs e)
	{
		base.OnDragLeave(e);
		if (_mode == Mode.Drop)
		{
			_dragLeaveTimer.Start();
		}
	}

	protected override void OnDrop(System.Windows.DragEventArgs e)
	{
		base.OnDrop(e);
		_dragLeaveTimer.Stop();
		TakeFiles(e.Data.GetData(System.Windows.DataFormats.FileDrop) as string[]);
	}

	[DllImport("shell32.dll")]
	private static extern void DragAcceptFiles(IntPtr h, bool accept);

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	private static extern uint DragQueryFile(IntPtr hDrop, uint i, StringBuilder s, uint n);

	[DllImport("shell32.dll")]
	private static extern void DragFinish(IntPtr hDrop);

	[DllImport("ole32.dll")]
	private static extern int RevokeDragDrop(IntPtr h);

	[DllImport("user32.dll")]
	private static extern bool ChangeWindowMessageFilterEx(IntPtr h, uint msg, uint action, IntPtr p);

	private void HookAdminDrop()
	{
		if (!GameMonitor.IsAdmin || _hwnd == IntPtr.Zero)
		{
			return;
		}
		RevokeDragDrop(_hwnd);
		uint[] array = new uint[3] { 563u, 74u, 73u };
		foreach (uint msg2 in array)
		{
			ChangeWindowMessageFilterEx(_hwnd, msg2, 1u, IntPtr.Zero);
		}
		DragAcceptFiles(_hwnd, accept: true);
		HwndSource.FromHwnd(_hwnd)?.AddHook(delegate(IntPtr hwnd, int msg, IntPtr wp, IntPtr lp, ref bool handled)
		{
			if (msg != 563)
			{
				return IntPtr.Zero;
			}
			handled = true;
			List<string> files = new List<string>();
			uint num = DragQueryFile(wp, uint.MaxValue, null, 0u);
			for (uint num2 = 0u; num2 < num; num2++)
			{
				StringBuilder stringBuilder = new StringBuilder((int)(DragQueryFile(wp, num2, null, 0u) + 1));
				DragQueryFile(wp, num2, stringBuilder, (uint)stringBuilder.Capacity);
				files.Add(stringBuilder.ToString());
			}
			DragFinish(wp);
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				TakeFiles(files.ToArray());
			});
			return IntPtr.Zero;
		});
	}

	private void TakeFiles(string[] files)
	{
		if (files == null || files.Length == 0)
		{
			if (_mode == Mode.Drop)
			{
				GoCollapsed();
			}
			return;
		}
		if (files.Length == 1 && files[0].EndsWith(".vwinda", StringComparison.OrdinalIgnoreCase) && (_mode != Mode.Expanded || (_page != FriendsP && _page != ClipP)))
		{
			ConfigShare.Preview(files[0]);
			return;
		}
		if (_mode == Mode.Expanded && _page == FriendsP)
		{
			string text = FriendsView.VisibleChat();
			if (text != null)
			{
				FriendsView.SendFilesTo(text, files);
				return;
			}
		}
		if (_mode == Mode.Expanded && _page == ClipP)
		{
			foreach (string path in files)
			{
				Hub.Clipboard.AddToShelf(path, "Перетащили");
			}
			ClipP.ShowShelf();
		}
		else if (!Pro.Has)
		{
			if (_mode == Mode.Drop)
			{
				GoCollapsed();
			}
			Pro.Require(ProPageName(DropP));
		}
		else
		{
			DropP.SetFiles(files);
			if (_mode == Mode.Drop)
			{
				_mode = Mode.Collapsed;
			}
			Expand(DropP);
		}
	}

	public void Shutdown()
	{
		try
		{
			try
			{
				LiveSubs.Stop();
			}
			catch
			{
			}
			Native.UnregisterHotKey(_hwnd, 1);
			Native.UnregisterHotKey(_hwnd, 2);
			Native.RemoveClipboardFormatListener(_hwnd);
			_power?.Stop();
			IslandRadio.Stop();
		}
		catch
		{
		}
		Close();
	}
}
