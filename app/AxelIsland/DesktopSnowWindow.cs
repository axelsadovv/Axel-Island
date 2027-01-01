using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace AxelIsland;

public sealed class DesktopSnowWindow : Window
{
	private sealed class Flake
	{
		public double X;

		public double Y;

		public double R;

		public double V;

		public double Ph;

		public double Vx;

		public bool Loose;
	}

	private sealed class Pile
	{
		public IntPtr Hwnd;

		public Rect R;

		public double[] H;

		public int Kind;

		public double Rad;

		public double[] B;

		public double[] K;
	}

	private delegate bool EnumProc(IntPtr h, IntPtr l);

	private struct RECT
	{
		public int L;

		public int T;

		public int R;

		public int B;
	}

	private sealed class Canvas : FrameworkElement
	{
		private readonly DesktopSnowWindow _w;

		private static readonly System.Windows.Media.Brush SnowFill = MakeSnow();

		private static readonly System.Windows.Media.Brush Shadow = MakeShadow();

		private static readonly System.Windows.Media.Pen Edge = MakeEdge();

		private static readonly System.Windows.Media.Pen Shine = MakeShine();

		private static readonly System.Windows.Media.Brush[] Core = Make(delegate(int k)
		{
			SolidColorBrush solidColorBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)Math.Min(255, 170 + k * 6), byte.MaxValue, byte.MaxValue, byte.MaxValue));
			solidColorBrush.Freeze();
			return solidColorBrush;
		});

		private static readonly System.Windows.Media.Brush[] Halo = Make(delegate(int k)
		{
			RadialGradientBrush radialGradientBrush = new RadialGradientBrush(System.Windows.Media.Color.FromArgb((byte)(40 + k * 2), byte.MaxValue, byte.MaxValue, byte.MaxValue), System.Windows.Media.Color.FromArgb(0, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			radialGradientBrush.Freeze();
			return radialGradientBrush;
		});

		private static readonly System.Windows.Media.Brush Rim = MakeRim();

		private const double SpriteDpi = 2.0;

		private static readonly (ImageSource Img, double Half, double R)[] Sprites = MakeSprites();

		public Canvas(DesktopSnowWindow w)
		{
			_w = w;
			base.IsHitTestVisible = false;
		}

		private static (ImageSource, double, double)[] MakeSprites()
		{
			(ImageSource, double, double)[] array = new(ImageSource, double, double)[16];
			for (int i = 0; i < 16; i++)
			{
				double num = Math.Max(0.6, ((double)i + 0.5) / 4.0);
				double num2 = Math.Ceiling(Math.Max(num * 2.6, num + 0.7) + 1.0);
				DrawingVisual drawingVisual = new DrawingVisual();
				using (DrawingContext drawingContext = drawingVisual.RenderOpen())
				{
					System.Windows.Point center = new System.Windows.Point(num2, num2);
					if (num > 1.2)
					{
						drawingContext.DrawEllipse(Halo[i], null, center, num * 2.6, num * 2.6);
					}
					drawingContext.DrawEllipse(Rim, null, center, num + 0.7, num + 0.7);
					drawingContext.DrawEllipse(Core[i], null, center, num, num);
				}
				int num3 = (int)(num2 * 2.0 * 2.0);
				RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(num3, num3, 192.0, 192.0, PixelFormats.Pbgra32);
				renderTargetBitmap.Render(drawingVisual);
				renderTargetBitmap.Freeze();
				array[i] = (renderTargetBitmap, num2, num);
			}
			return array;
		}

		private static System.Windows.Media.Brush MakeRim()
		{
			SolidColorBrush solidColorBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(70, 80, 100, 140));
			solidColorBrush.Freeze();
			return solidColorBrush;
		}

		private static System.Windows.Media.Brush[] Make(Func<int, System.Windows.Media.Brush> f)
		{
			System.Windows.Media.Brush[] array = new System.Windows.Media.Brush[16];
			for (int i = 0; i < 16; i++)
			{
				array[i] = f(i);
			}
			return array;
		}

		private static System.Windows.Media.Brush MakeSnow()
		{
			LinearGradientBrush linearGradientBrush = new LinearGradientBrush();
			linearGradientBrush.StartPoint = new System.Windows.Point(0.0, 0.0);
			linearGradientBrush.EndPoint = new System.Windows.Point(0.0, 1.0);
			linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromRgb(byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0));
			linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromRgb(246, 250, byte.MaxValue), 0.45));
			linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromRgb(208, 222, 244), 1.0));
			linearGradientBrush.Freeze();
			return linearGradientBrush;
		}

		private static System.Windows.Media.Brush MakeShadow()
		{
			LinearGradientBrush linearGradientBrush = new LinearGradientBrush(System.Windows.Media.Color.FromArgb(70, 20, 30, 60), System.Windows.Media.Color.FromArgb(0, 20, 30, 60), 90.0);
			linearGradientBrush.Freeze();
			return linearGradientBrush;
		}

		private static System.Windows.Media.Pen MakeEdge()
		{
			System.Windows.Media.Pen pen = new System.Windows.Media.Pen(new SolidColorBrush(System.Windows.Media.Color.FromArgb(70, 120, 145, 190)), 0.8);
			pen.LineJoin = PenLineJoin.Round;
			pen.Freeze();
			return pen;
		}

		private static System.Windows.Media.Pen MakeShine()
		{
			System.Windows.Media.Pen pen = new System.Windows.Media.Pen(new SolidColorBrush(System.Windows.Media.Color.FromArgb(200, byte.MaxValue, byte.MaxValue, byte.MaxValue)), 1.2);
			pen.StartLineCap = PenLineCap.Round;
			pen.EndLineCap = PenLineCap.Round;
			pen.Freeze();
			return pen;
		}

		protected override void OnRender(DrawingContext dc)
		{
			if (_w._fade <= 0.0)
			{
				return;
			}
			dc.PushOpacity(_w._fade);
			Geometry deskClip = _w._deskClip;
			bool flag = deskClip != null && !deskClip.IsEmpty();
			if (_w._ground != null && flag)
			{
				dc.PushClip(deskClip);
				DrawPile(dc, 0.0, _w._groundY, _w._ground, (double x) => true, onWindow: false);
				if (_w._tractors.Active)
				{
					_w._tractors.Draw(dc, _w._groundY, Settings.Current.SantaHat);
				}
				_w.DrawMen(dc, top: false);
				dc.Pop();
			}
			for (int i = 0; i < _w._zorder.Count; i++)
			{
				if (_w._coverAll)
				{
					break;
				}
				Pile pile = _w._zpile[i];
				if (pile == null)
				{
					continue;
				}
				bool flag2 = false;
				double[] h = pile.H;
				for (int j = 0; j < h.Length; j++)
				{
					if (h[j] >= 0.5)
					{
						flag2 = true;
						break;
					}
				}
				if (flag2)
				{
					Rect r = pile.R;
					int kk = i;
					DrawPile(dc, r.Left, r.Top, pile.H, (double x) => !_w.Covered(x, r.Top - 1.0, kk), onWindow: true, pile.B);
				}
			}
			if (flag)
			{
				dc.PushClip(deskClip);
			}
			foreach (Flake flake in _w._flakes)
			{
				if (!flag)
				{
					break;
				}
				int num = Math.Clamp((int)(flake.R * 4.0), 0, 15);
				(ImageSource, double, double) tuple = Sprites[num];
				double num2 = tuple.Item2 * flake.R / tuple.Item3;
				dc.DrawImage(tuple.Item1, new Rect(flake.X - num2, flake.Y - num2, num2 * 2.0, num2 * 2.0));
			}
			if (flag)
			{
				dc.Pop();
			}
			_w.DrawMen(dc, top: true);
			dc.Pop();
		}

		private static void DrawPile(DrawingContext dc, double left, double top, double[] H, Func<double, bool> visible, bool onWindow, double[] B = null)
		{
			int i = 0;
			while (i < H.Length)
			{
				for (; i < H.Length && (H[i] < 0.5 || !visible(left + (double)i * 4.0 + 2.0)); i++)
				{
				}
				int num = i;
				for (; i < H.Length && H[i] >= 0.5 && visible(left + (double)i * 4.0 + 2.0); i++)
				{
				}
				if (i - num < 2)
				{
					continue;
				}
				double num2 = left + (double)num * 4.0;
				double num3 = left + (double)i * 4.0;
				if (onWindow && B == null)
				{
					dc.DrawRectangle(Shadow, null, new Rect(num2, top, num3 - num2, 4.0));
				}
				System.Windows.Point[] array = new System.Windows.Point[i - num];
				for (int k = num; k < i; k++)
				{
					double num4 = H[k] - Math.Min(H[k], 18.0) * ((B == null) ? 0.06 : 0.03) * (1.0 - Math.Sin((double)k * 1.7));
					array[k - num] = new System.Windows.Point(left + (double)k * 4.0 + 2.0, top + Bs(k) - num4);
				}
				StreamGeometry streamGeometry = new StreamGeometry();
				using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
				{
					double num5 = top + Bs(num);
					double num6 = top + Bs(i - 1);
					streamGeometryContext.BeginFigure(new System.Windows.Point(num2, num5 + 1.0), isFilled: true, isClosed: true);
					streamGeometryContext.LineTo(new System.Windows.Point(num2, num5 + (array[0].Y - num5) * 0.5), isStroked: true, isSmoothJoin: true);
					for (int l = 0; l < array.Length - 1; l++)
					{
						streamGeometryContext.QuadraticBezierTo(point2: new System.Windows.Point((array[l].X + array[l + 1].X) / 2.0, (array[l].Y + array[l + 1].Y) / 2.0), point1: array[l], isStroked: true, isSmoothJoin: true);
					}
					streamGeometryContext.QuadraticBezierTo(array[^1], new System.Windows.Point(num3, num6 + (array[^1].Y - num6) * 0.5), isStroked: true, isSmoothJoin: true);
					streamGeometryContext.LineTo(new System.Windows.Point(num3, num6 + 1.0), isStroked: true, isSmoothJoin: true);
					if (B != null)
					{
						for (int num7 = i - 1; num7 >= num; num7--)
						{
							streamGeometryContext.LineTo(new System.Windows.Point(left + (double)num7 * 4.0 + 2.0, top + Bs(num7) + 1.0), isStroked: true, isSmoothJoin: true);
						}
					}
				}
				streamGeometry.Freeze();
				dc.DrawGeometry(SnowFill, Edge, streamGeometry);
				if (array.Length <= 4)
				{
					continue;
				}
				StreamGeometry streamGeometry2 = new StreamGeometry();
				using (StreamGeometryContext streamGeometryContext2 = streamGeometry2.Open())
				{
					streamGeometryContext2.BeginFigure(new System.Windows.Point(array[1].X, array[1].Y + 0.9), isFilled: false, isClosed: false);
					for (int m = 1; m < array.Length - 2; m++)
					{
						streamGeometryContext2.QuadraticBezierTo(new System.Windows.Point(array[m].X, array[m].Y + 0.9), new System.Windows.Point((array[m].X + array[m + 1].X) / 2.0, (array[m].Y + array[m + 1].Y) / 2.0 + 0.9), isStroked: true, isSmoothJoin: true);
					}
				}
				streamGeometry2.Freeze();
				dc.DrawGeometry(null, Shine, streamGeometry2);
			}
			double Bs(int j)
			{
				if (B != null)
				{
					return B[Math.Clamp(j, 0, B.Length - 1)];
				}
				return 0.0;
			}
		}
	}

	private sealed class Ball
	{
		public double X;

		public double Y;

		public double R;

		public double Vx;

		public double Vy;

		public double Spin;

		public bool Fly;

		public Ball On;

		public double Glass;
	}

	private sealed class Splat
	{
		public double X;

		public double Y;

		public double R;

		public double Age;

		public int Side;
	}

	private sealed class Snowman
	{
		public double X;

		public double Base;

		public double R1;

		public double R2;

		public double R3;

		public double Pop;

		public double Vy;

		public double Jig;

		public int Hat;

		public int Scarf;

		public bool Left;

		public Geometry NoseG;

		public Geometry BucketG;

		public System.Windows.Point GAt;

		public double GR;

		public int GDir;
	}

	private readonly List<Flake> _flakes = new List<Flake>();

	private readonly Dictionary<IntPtr, Pile> _piles = new Dictionary<IntPtr, Pile>();

	private readonly List<Rect> _zorder = new List<Rect>();

	private readonly List<Pile> _zpile = new List<Pile>();

	private readonly List<(int Kind, double Rad)> _zshape = new List<(int, double)>();

	private readonly DispatcherTimer _t = new DispatcherTimer(DispatcherPriority.Render)
	{
		Interval = TimeSpan.FromMilliseconds(Perf.Eco ? 66 : 40)
	};

	private readonly Stopwatch _clock = new Stopwatch();

	private static readonly Random Rnd = new Random();

	private const double Col = 4.0;

	private double _time;

	private double _scale = 1.0;

	private double _fade;

	private double _last;

	private double _ox;

	private double _oy;

	private double[] _ground;

	private int _scanTick;

	private bool _desktop;

	private bool _paused;

	private IntPtr _hwnd;

	private readonly Canvas _canvas;

	private double[] _dune;

	private double _savedLevel = -1.0;

	private Geometry _deskClip;

	private static volatile DesktopSnowWindow _current;

	private static volatile bool _closing;

	private static volatile bool _wanted;

	private static volatile bool _wantPaused;

	private static Thread _thread;

	private static DispatcherTimer _ownTimer;

	private static volatile Dictionary<IntPtr, (Rect R, bool Widget, double Rad, bool Round, System.Windows.Point Win)> _own = new Dictionary<IntPtr, (Rect, bool, double, bool, System.Windows.Point)>();

	private static Rectangle _shownOn;

	private static bool _screenDirty;

	private static double _shownScale = 1.0;

	private static DispatcherTimer _restartTimer;

	private double _groundY;

	private int _waTick;

	private double _waBottom;

	private bool _behind;

	private RECT _fgWas;

	private IntPtr _fgHwnd;

	private readonly SnowTractors _tractors = new SnowTractors();

	private static volatile bool _call;

	private static bool _gpuFailed;

	private readonly bool _gpu = IslandWindow.Gpu && !_gpuFailed && Environment.GetEnvironmentVariable("AXELISLAND_SNOWCPU") == null;

	private bool _coverAll;

	private int _zsig;

	private static readonly string[] Popups = new string[9] { "#32768", "Xaml_WindowedPopupClass", "Microsoft.UI.Content.PopupWindowSiteBridge", "DropDown", "SysShadow", "tooltips_class32", "ComboLBox", "Net UI Tool Window", "Net UI Tool Window Layered" };

	private static readonly string[] Flyouts = new string[2] { "NotifyIconOverflowWindow", "TopLevelWindowForOverflowXamlIsland" };

	private bool _flyout;

	private volatile bool _placed;

	private bool _widgetMoved;

	private bool _dirty = true;

	private bool _drewDesk;

	private bool _slow;

	private bool _battery;

	private static readonly bool DebugOpen = Environment.GetEnvironmentVariable("AXELISLAND_SNOWOPEN") != null;

	private int _saveTick;

	public static double DebugSpeed = 1.0;

	private double[] _pre;

	private static readonly double[] Spread = new double[5] { 0.1, 0.2, 0.4, 0.2, 0.1 };

	private const double SplatLife = 7.0;

	private const double SmallBall = 22.0;

	private readonly List<Splat> _splats = new List<Splat>();

	private readonly Queue<(long at, System.Windows.Point p)> _trail = new Queue<(long, System.Windows.Point)>();

	private const int MaxMen = 5;

	private const int MaxBalls = 6;

	private const double MinR = 7.0;

	private const double MaxR = 56.0;

	private readonly List<Ball> _balls = new List<Ball>();

	private readonly List<Snowman> _men = new List<Snowman>();

	private Ball _held;

	private System.Windows.Point? _pend;

	private bool _rightPassed;

	private System.Windows.Point _mouse;

	private double _gx;

	private double _gy;

	private double _askUntil;

	private double _tellAt = -10.0;

	private bool _grab;

	private bool _menLoaded;

	private bool _menDirty;

	private bool _hinted;

	private bool _grew;

	private object _ask;

	public static volatile object PetBox;

	private double _noGrabUntil;

	private long _upAt;

	private const double MinSwing = 350.0;

	private const double HardSwing = 1500.0;

	private static readonly System.Windows.Media.Brush BallFill = MakeBallFill();

	private static readonly System.Windows.Media.Brush Speck = Solid(90, 150, 175, 215);

	private static readonly System.Windows.Media.Brush Coal = Solid(byte.MaxValue, 38, 40, 52);

	private static readonly System.Windows.Media.Brush ManShadow = Solid(45, 40, 60, 110);

	private static readonly System.Windows.Media.Brush Carrot = Solid(byte.MaxValue, byte.MaxValue, 140, 40);

	private static readonly System.Windows.Media.Brush Bucket = Solid(byte.MaxValue, 112, 132, 168);

	private static readonly System.Windows.Media.Brush BucketDark = Solid(byte.MaxValue, 78, 96, 130);

	private static readonly System.Windows.Media.Brush HatRed = Solid(byte.MaxValue, 226, 52, 52);

	private static readonly System.Windows.Media.Brush Bubble = Solid(235, 28, 28, 30);

	private static readonly System.Windows.Media.Brush[] Scarves = new System.Windows.Media.Brush[3]
	{
		Solid(byte.MaxValue, 229, 65, 59),
		Solid(byte.MaxValue, 47, 166, 90),
		Solid(byte.MaxValue, 59, 123, 229)
	};

	private static readonly System.Windows.Media.Pen BallEdge = MakePen(System.Windows.Media.Color.FromArgb(95, 110, 135, 180), 1.0);

	private static readonly System.Windows.Media.Pen CarrotEdge = MakePen(System.Windows.Media.Color.FromArgb(160, 200, 90, 20), 0.8);

	private static readonly System.Windows.Media.Pen BubbleEdge = MakePen(System.Windows.Media.Color.FromArgb(60, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0);

	private static readonly System.Windows.Media.Brush Twig = Solid(byte.MaxValue, 110, 72, 40);

	private FormattedText _askText;

	private string _askTextS;

	private double _askPpd;

	private static readonly ConcurrentDictionary<int, System.Windows.Media.Pen> TwigPens = new ConcurrentDictionary<int, System.Windows.Media.Pen>();

	private static readonly System.Windows.Media.Brush SplatFill = Solid(byte.MaxValue, 246, 250, byte.MaxValue);

	private static string DriftFile => Path.Combine(Settings.Dir, "snowdrift.txt");

	public static bool Running => _wanted;

	private static string MenFile => Path.Combine(Settings.Dir, "snowmen.txt");

	private static bool Making => Settings.Current.SnowmanMaking;

	private static bool AnyButton
	{
		get
		{
			if ((Native.GetAsyncKeyState(1) & 0x8000) == 0)
			{
				return (Native.GetAsyncKeyState(2) & 0x8000) != 0;
			}
			return true;
		}
	}

	// Lifecycle requests run on the island dispatcher. Keep the worker reserved
	// until its dispatcher exits, including the time before the HWND exists.
	public static void Start()
	{
		_wanted = true;
		if (_thread != null || _wantPaused || _restartTimer != null)
		{
			return;
		}
		if (_ownTimer == null)
		{
			_ownTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
			_ownTimer.Tick += (_, _) => CollectOwn();
			Settings.Changed += ScreenChanged;
		}
		_ownTimer.Start();
		CollectOwn();
		Dispatcher owner = Dispatcher.CurrentDispatcher;
		_closing = false;
		_thread = new Thread(() => RunSnow(owner)) { IsBackground = true, Name = "Snow" };
		_thread.SetApartmentState(ApartmentState.STA);
		_thread.Start();
	}

	private static void RunSnow(Dispatcher owner)
	{
		bool failed = false;
		try
		{
			if (_closing)
			{
				return;
			}
			var window = new DesktopSnowWindow();
			_current = window;
			if (_closing)
			{
				window.Close();
				return;
			}
			window.Closed += (_, _) => window.Dispatcher.BeginInvokeShutdown(DispatcherPriority.Background);
			window.Show();
			Dispatcher.Run();
		}
		catch (Exception ex)
		{
			failed = true;
			Log.Write("snow: " + ex.Message);
		}
		finally
		{
			_current = null;
			Dispatcher.FromThread(Thread.CurrentThread)?.InvokeShutdown();
			if (!owner.HasShutdownStarted)
			{
				owner.BeginInvoke((Action)delegate
				{
					_thread = null;
					_ownTimer.Stop();
					if (_wanted && (!failed || _closing) && !owner.HasShutdownStarted)
					{
						Start();
					}
				});
			}
		}
	}

	public static void Stop()
	{
		_wanted = false;
		_screenDirty = false;
		_ownTimer?.Stop();
		_restartTimer?.Stop();
		_restartTimer = null;
		if (_thread == null || _closing)
		{
			return;
		}
		_closing = true;
		DesktopSnowWindow window = _current;
		window?.Dispatcher.BeginInvoke(new Action(window.Close));
	}

	public static void SaveNow()
	{
		try
		{
			DesktopSnowWindow current = _current;
			current?.Dispatcher.Invoke(new Action(current.SaveDrift), TimeSpan.FromSeconds(1L));
		}
		catch
		{
		}
	}

	public static void Pause(bool p)
	{
		bool wantPaused = _wantPaused;
		_wantPaused = p;
		if (p && !wantPaused)
		{
			_ownTimer?.Stop();
		}
		else if (!p && wantPaused && _wanted && _thread != null && !_closing)
		{
			_ownTimer?.Start();
			CollectOwn();
		}
		DesktopSnowWindow w = _current;
		if (w != null && p != wantPaused && !_closing)
		{
			w.Dispatcher.BeginInvoke((Action)(() => w.SetPaused(_wantPaused)));
		}
		if (!p && _wanted && _thread == null)
		{
			Start();
		}
		if (!p && _screenDirty)
		{
			ScreenChanged();
		}
	}

	public static void ScreenChanged()
	{
		if (!_wanted || _thread == null || _closing)
		{
			return;
		}
		if (_wantPaused || _current?._placed != true)
		{
			_screenDirty = true;
			return;
		}
		_screenDirty = false;
		if (Follow() || (IslandWindow.IslandScreen.Bounds == _shownOn && Math.Abs(ScreenScale() - _shownScale) < 0.01))
		{
			return;
		}
		Stop();
		_wanted = true;
		_restartTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
		_restartTimer.Tick += (_, _) =>
		{
			_restartTimer.Stop();
			_restartTimer = null;
			if (_wanted)
			{
				Start();
			}
		};
		_restartTimer.Start();
	}

	internal static bool Follow()
	{
		DesktopSnowWindow w = _current;
		Rectangle b = IslandWindow.IslandScreen.Bounds;
		if (w == null || b == _shownOn || b.Size != _shownOn.Size || Math.Abs(ScreenScale() - _shownScale) >= 0.01)
		{
			return false;
		}
		_shownOn = b;
		w.Dispatcher.BeginInvoke((Action)delegate
		{
			w._ox = b.Left;
			w._oy = b.Top;
			if (w._hwnd != IntPtr.Zero)
			{
				Native.SetWindowPos(w._hwnd, IntPtr.Zero, b.Left, b.Top, 0, 0, 21u);
			}
		});
		return true;
	}

	[DllImport("user32.dll")]
	private static extern IntPtr MonitorFromPoint(System.Drawing.Point p, uint flags);

	[DllImport("shcore.dll")]
	private static extern int GetDpiForMonitor(IntPtr m, int type, out uint x, out uint y);

	private static double ScreenScale()
	{
		try
		{
			Rectangle bounds = IslandWindow.IslandScreen.Bounds;
			if (GetDpiForMonitor(MonitorFromPoint(new System.Drawing.Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2), 2u), 0, out var x, out var _) == 0 && x != 0)
			{
				return (double)x / 96.0;
			}
		}
		catch
		{
		}
		return _shownScale;
	}

	private static void DpiRestart()
	{
		ScreenChanged();
	}

	private static void CollectOwn()
	{
		Dictionary<IntPtr, (Rect, bool, double, bool, System.Windows.Point)> dictionary = new Dictionary<IntPtr, (Rect, bool, double, bool, System.Windows.Point)>();
		Window[] array;
		try
		{
			array = System.Windows.Application.Current.Windows.Cast<Window>().ToArray();
		}
		catch
		{
			return;
		}
		Window[] array2 = array;
		foreach (Window window in array2)
		{
			try
			{
				if (!window.IsVisible)
				{
					continue;
				}
				IntPtr handle = new WindowInteropHelper(window).Handle;
				if (handle != IntPtr.Zero)
				{
					if (!(window is DesktopWidgetWindow { View: not null, CardFaint: false } desktopWidgetWindow))
					{
						goto IL_0183;
					}
					SnowTop snowShape = desktopWidgetWindow.View.SnowShape;
					if ((object)snowShape == null)
					{
						goto IL_0183;
					}
					System.Windows.Point point = desktopWidgetWindow.View.PointToScreen(snowShape.Box.TopLeft);
					System.Windows.Point point2 = desktopWidgetWindow.View.PointToScreen(snowShape.Box.BottomRight);
					double num = ((snowShape.Box.Width > 0.0) ? ((point2.X - point.X) / snowShape.Box.Width) : 1.0);
					RECT r;
					System.Windows.Point item = (GetWindowRect(handle, out r) ? new System.Windows.Point(r.L, r.T) : new System.Windows.Point(double.NaN, double.NaN));
					dictionary[handle] = (new Rect(point, point2), true, snowShape.Radius * num, snowShape.Round, item);
				}
				goto end_IL_0031;
				IL_0183:
				if (window is SettingsWindow { WindowState: not WindowState.Minimized })
				{
					dictionary[handle] = (Rect.Empty, false, 0.0, false, default(System.Windows.Point));
				}
				end_IL_0031:;
			}
			catch
			{
			}
		}
		_own = dictionary;
	}

	public static void Shovel()
	{
		try
		{
			File.Delete(DriftFile);
		}
		catch
		{
		}
		DesktopSnowWindow w = _current;
		w?.Dispatcher.BeginInvoke((Action)delegate
		{
			w.DoShovel();
		});
	}

	private void DoShovel()
	{
		if (_ground == null)
		{
			return;
		}
		for (int i = 0; i < _ground.Length; i += 3)
		{
			if (_ground[i] > 2.0 && _flakes.Count < 1100)
			{
				double num = _groundY - _ground[i];
				_flakes.Add(new Flake
				{
					X = (double)i * 4.0,
					Y = num + Rnd.NextDouble() * Math.Min(_ground[i], 120.0),
					R = 1.5 + Rnd.NextDouble() * 2.0,
					V = 60.0 + Rnd.NextDouble() * 90.0,
					Vx = (Rnd.NextDouble() - 0.5) * 160.0,
					Ph = Rnd.NextDouble() * 6.0,
					Loose = true
				});
			}
		}
		Array.Clear(_ground);
		_savedLevel = 0.0;
		_canvas.InvalidateVisual();
	}

	public static void DebugTractors(string dir, double level)
	{
		DesktopSnowWindow w = _current;
		if (w == null)
		{
			return;
		}
		w.Dispatcher.BeginInvoke((Action)async delegate
		{
			string self = "";
			if (level < 0.0)
			{
				Stopwatch wait = Stopwatch.StartNew();
				double top = 0.0;
				while (!w._tractors.Driving && wait.Elapsed.TotalSeconds < 60.0)
				{
					await Task.Delay(30);
					top = Math.Max(top, w._ground.Max());
				}
				self = $"выехали сами={w._tractors.Driving} через {wait.Elapsed.TotalSeconds:0.0} с, самый высокий снег {top:0}; ";
			}
			else
			{
				for (int k = 0; k < w._ground.Length; k++)
				{
					w._ground[k] = level * (0.88 + 0.12 * w._dune[k]);
				}
				_call = true;
			}
			Stopwatch sw = Stopwatch.StartNew();
			double cost = 0.0;
			int j = 0;
			for (int i = 0; i < 8; i++)
			{
				await Task.Delay((i == 0) ? 2600 : 2200);
				Stopwatch stopwatch = Stopwatch.StartNew();
				RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap((int)w.ActualWidth, (int)w.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
				DrawingVisual drawingVisual = new DrawingVisual();
				using (DrawingContext drawingContext = drawingVisual.RenderOpen())
				{
					drawingContext.DrawRectangle(new LinearGradientBrush(System.Windows.Media.Color.FromRgb(30, 60, 120), System.Windows.Media.Color.FromRgb(90, 130, 190), 90.0), null, new Rect(0.0, 0.0, w.ActualWidth, w.ActualHeight));
				}
				renderTargetBitmap.Render(drawingVisual);
				renderTargetBitmap.Render(w._canvas);
				cost += stopwatch.Elapsed.TotalMilliseconds;
				j++;
				PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder
				{
					Frames = { BitmapFrame.Create(renderTargetBitmap) }
				};
				using FileStream stream = File.Create(Path.Combine(dir, "t" + i + ".png"));
				pngBitmapEncoder.Save(stream);
			}
			while (w._tractors.Driving && sw.Elapsed.TotalSeconds < 90.0)
			{
				await Task.Delay(200);
			}
			File.WriteAllText(Path.Combine(dir, "t.txt"), self + $"проехали за {sw.Elapsed.TotalSeconds:0.0} с, осталось снега {w._ground.Average():0.0}, видно={!w._coverAll}, экран {w.ActualWidth}x{w.ActualHeight}, земля {w._groundY}");
		});
	}

	private void BehindBar(bool on)
	{
		if (!GameGuard.Busy(_hwnd))
		{
			_behind = on;
			if (_hwnd != IntPtr.Zero && !_paused)
			{
				IntPtr intPtr = (on ? FindWindow("Shell_TrayWnd", null) : IntPtr.Zero);
				Native.SetWindowPos(_hwnd, (intPtr != IntPtr.Zero) ? intPtr : Native.HWND_TOPMOST, 0, 0, 0, 0, 19u);
			}
		}
	}

	private bool WindowMoving()
	{
		IntPtr foregroundWindow = Native.GetForegroundWindow();
		if (foregroundWindow == IntPtr.Zero || !GetWindowRect(foregroundWindow, out var r))
		{
			return false;
		}
		bool result = foregroundWindow == _fgHwnd && (r.L != _fgWas.L || r.T != _fgWas.T);
		_fgHwnd = foregroundWindow;
		_fgWas = r;
		return result;
	}

	public static void CallTractor()
	{
		_call = true;
	}

	private void StepTractors(double dt, double w)
	{
		bool flag = _tractors.Ready(_ground, dt, Hid, w) && Settings.Current.SnowTractors;
		if (_call || flag)
		{
			_call = false;
			_tractors.Go(w);
			Pace();
		}
		if (_tractors.Active)
		{
			_tractors.Step(dt, _ground, 4.0, _groundY, w, Hid);
		}
		bool Hid(double x)
		{
			return Covered(x, _groundY - 1.0, _zorder.Count);
		}
	}

	private IntPtr KeepLayered(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
	{
		if (msg == 124 && (int)w.ToInt64() == -20)
		{
			int num = Marshal.ReadInt32(l, 4) | 0x80000;
			Marshal.WriteInt32(l, 4, _grab ? (num & -33) : (num | 0x20));
			handled = true;
		}
		else if (msg == 132 && !_grab)
		{
			handled = true;
			return new IntPtr(-1);
		}
		return IntPtr.Zero;
	}

	public DesktopSnowWindow()
	{
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = !_gpu;
		base.Background = (_gpu ? System.Windows.Media.Brushes.Transparent : null);
		base.Topmost = true;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.ResizeMode = ResizeMode.NoResize;
		_canvas = new Canvas(this);
		base.Content = _canvas;
		base.SourceInitialized += delegate
		{
			_hwnd = new WindowInteropHelper(this).Handle;
			long num = (long)Native.GetWindowLongPtr(_hwnd, -20);
			if (_gpu)
			{
				HwndSource.FromHwnd(_hwnd).AddHook(KeepLayered);
				num |= 0x80000;
			}
			HwndSource.FromHwnd(_hwnd).AddHook(MouseHook);
			Native.SetWindowLongPtr(_hwnd, -20, new IntPtr(num | 0x20 | 0x80 | 0x8000000));
			if (_gpu)
			{
				Perf.GpuTransparent(_hwnd);
				bool flag = Native.SetLayeredWindowAttributes(_hwnd, 0u, byte.MaxValue, 2u);
				long num2 = (long)Native.GetWindowLongPtr(_hwnd, -20);
				if (!flag || (num2 & 0x80020) != 524320)
				{
					Log.Write($"snow gpu: {flag} {num2:X}, рисую по-старому");
					_gpuFailed = true;
					// RunSnow restarts with the software fallback after shutdown.
					base.Dispatcher.BeginInvoke(new Action(Close));
				}
			}
			Rectangle rectangle = (_shownOn = IslandWindow.IslandScreen.Bounds);
			_ox = rectangle.Left;
			_oy = rectangle.Top;
			Native.SetWindowPos(_hwnd, Native.HWND_TOPMOST, rectangle.Left, rectangle.Top, rectangle.Width, rectangle.Height - 2, 16u);
			Native.SetWindowPos(_hwnd, Native.HWND_TOPMOST, rectangle.Left, rectangle.Top, rectangle.Width, rectangle.Height - 2, 16u);
			_scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
			_shownScale = _scale;
			_placed = true;
		};
		base.DpiChanged += delegate(object s, System.Windows.DpiChangedEventArgs e)
		{
			_scale = e.NewDpi.DpiScaleX;
			if (_placed && _current == this)
			{
				System.Windows.Application.Current?.Dispatcher.BeginInvoke(new Action(DpiRestart));
			}
		};
		base.Loaded += delegate
		{
			_clock.Start();
			_t.Start();
			if (_wantPaused)
			{
				SetPaused(p: true);
			}
			System.Windows.Application.Current?.Dispatcher.BeginInvoke(new Action(ScreenChanged));
		};
		base.Closed += delegate
		{
			_t.Stop();
			Release();
			SaveDrift();
		};
		_t.Tick += delegate
		{
			Step();
		};
	}

	public void SetPaused(bool p)
	{
		if (_paused == p)
		{
			return;
		}
		_paused = p;
		if (p)
		{
			Release();
			if (_pend.HasValue)
			{
				_pend = null;
				ReleaseCapture();
			}
			SetGrab(on: false);
			_t.Stop();
			_canvas.Visibility = Visibility.Hidden;
			if (_hwnd != IntPtr.Zero)
			{
				ShowWindow(_hwnd, 0);
			}
		}
		else
		{
			_canvas.Visibility = Visibility.Visible;
			if (_hwnd != IntPtr.Zero)
			{
				ShowWindow(_hwnd, 8);
				Native.SetWindowPos(_hwnd, Native.HWND_TOPMOST, 0, 0, 0, 0, 19u);
			}
			_last = _clock.Elapsed.TotalSeconds;
			_t.Start();
		}
	}

	[DllImport("user32.dll")]
	private static extern bool ShowWindow(IntPtr h, int cmd);

	[DllImport("user32.dll")]
	private static extern bool EnumWindows(EnumProc p, IntPtr l);

	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(IntPtr h);

	[DllImport("user32.dll")]
	private static extern bool IsIconic(IntPtr h);

	[DllImport("user32.dll")]
	private static extern bool IsZoomed(IntPtr h);

	[DllImport("user32.dll")]
	private static extern int GetWindowLong(IntPtr h, int i);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetClassName(IntPtr h, StringBuilder s, int n);

	[DllImport("user32.dll")]
	private static extern bool GetWindowRect(IntPtr h, out RECT r);

	[DllImport("dwmapi.dll")]
	private static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT v, int size);

	[DllImport("dwmapi.dll")]
	private static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int size);

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

	private static string Cls(IntPtr h)
	{
		StringBuilder stringBuilder = new StringBuilder(128);
		GetClassName(h, stringBuilder, 128);
		return stringBuilder.ToString();
	}

	private bool DesktopActive()
	{
		IntPtr foregroundWindow = Native.GetForegroundWindow();
		if (foregroundWindow == IntPtr.Zero)
		{
			return _desktop;
		}
		GetWindowThreadProcessId(foregroundWindow, out var pid);
		if (pid == Environment.ProcessId)
		{
			return _desktop;
		}
		switch (Cls(foregroundWindow))
		{
		case "Progman":
		case "WorkerW":
		case "Shell_TrayWnd":
		case "Shell_SecondaryTrayWnd":
			return true;
		case "CabinetWClass":
			if (!IsZoomed(foregroundWindow))
			{
				return !_coverAll;
			}
			break;
		}
		return false;
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr FindWindow(string cls, string title);

	private bool FlyoutChanged()
	{
		bool flag = false;
		string[] flyouts = Flyouts;
		for (int i = 0; i < flyouts.Length; i++)
		{
			IntPtr intPtr = FindWindow(flyouts[i], null);
			if (intPtr != IntPtr.Zero && IsWindowVisible(intPtr))
			{
				flag = true;
			}
		}
		if (flag == _flyout)
		{
			return false;
		}
		_flyout = flag;
		return true;
	}

	private void ScanWindows()
	{
		_zorder.Clear();
		_zpile.Clear();
		_zshape.Clear();
		_coverAll = false;
		_widgetMoved = false;
		IntPtr fg = Native.GetForegroundWindow();
		HashSet<IntPtr> seen = new HashSet<IntPtr>();
		Rect screen = new Rect(0.0, 0.0, base.ActualWidth, base.ActualHeight);
		bool piles = Settings.Current.SnowPiles;
		Dictionary<IntPtr, (Rect R, bool Widget, double Rad, bool Round, System.Windows.Point Win)> own = _own;
		IntPtr primary = Native.MonitorFromWindow(_hwnd, 2u);
		EnumWindows(delegate(IntPtr h, IntPtr l)
		{
			if (h == _hwnd || !IsWindowVisible(h) || IsIconic(h))
			{
				return true;
			}
			GetWindowThreadProcessId(h, out var pid);
			if (pid == Environment.ProcessId)
			{
				if (!own.TryGetValue(h, out (Rect, bool, double, bool, System.Windows.Point) value))
				{
					return true;
				}
				RECT r2;
				if (value.Item2)
				{
					var (rect2, _, _, _, _) = value;
					if (!double.IsNaN(value.Item5.X) && GetWindowRect(h, out var r))
					{
						rect2.Offset((double)r.L - value.Item5.X, (double)r.T - value.Item5.Y);
					}
					Rect rect3 = new Rect((rect2.X - _ox) / _scale, (rect2.Y - _oy) / _scale, Math.Max(0.0, rect2.Width / _scale), Math.Max(0.0, rect2.Height / _scale));
					if (rect3.Width > 30.0 && rect3.IntersectsWith(screen))
					{
						if (piles)
						{
							AddPile(h, rect3, seen, (!value.Item4) ? 1 : 2, value.Item3 / _scale);
						}
						else
						{
							AddZ(rect3, null, (!value.Item4) ? 1 : 2, value.Item3 / _scale);
						}
					}
				}
				else if (GetWindowRect(h, out r2))
				{
					Rect rect4 = new Rect(((double)r2.L - _ox) / _scale, ((double)r2.T - _oy) / _scale, Math.Max(0.0, (double)(r2.R - r2.L) / _scale), Math.Max(0.0, (double)(r2.B - r2.T) / _scale));
					if (rect4.Width > 120.0 && rect4.IntersectsWith(screen))
					{
						if (piles)
						{
							AddPile(h, rect4, seen);
						}
						else
						{
							AddZ(rect4, null);
						}
					}
				}
				return true;
			}
			if (Array.IndexOf(Flyouts, Cls(h)) >= 0)
			{
				if (GetWindowRect(h, out var r3) && r3.R - r3.L > 20 && r3.B - r3.T > 20)
				{
					_zorder.Insert(0, new Rect(((double)r3.L - _ox) / _scale, ((double)r3.T - _oy) / _scale, (double)(r3.R - r3.L) / _scale, (double)(r3.B - r3.T) / _scale));
					_zpile.Insert(0, null);
					_zshape.Insert(0, (0, 0.0));
				}
				return true;
			}
			int windowLong = GetWindowLong(h, -20);
			if (((uint)windowLong & 0x80u) != 0 || ((uint)windowLong & 0x20u) != 0)
			{
				return true;
			}
			string text = Cls(h);
			if (Array.IndexOf(Popups, text) >= 0)
			{
				return true;
			}
			int windowLong2 = GetWindowLong(h, -16);
			if (((uint)windowLong2 & 0x80000000u) != 0 && (windowLong2 & 0xC00000) != 12582912 && (windowLong2 & 0x40000) == 0 && ((uint)windowLong & 8u) != 0 && h != fg && (GetWindow(h, 4u) != IntPtr.Zero || ((uint)windowLong & 0x8000000u) != 0) && (windowLong & 0x40000) == 0)
			{
				return true;
			}
			if (DwmGetWindowAttribute(h, 14, out int v, 4) == 0 && v != 0)
			{
				return true;
			}
			if (IsZoomed(h) && primary != IntPtr.Zero && Native.MonitorFromWindow(h, 2u) != primary)
			{
				return true;
			}
			switch (text)
			{
			case "Progman":
			case "WorkerW":
			case "Shell_TrayWnd":
			case "Shell_SecondaryTrayWnd":
				return true;
			default:
			{
				if (DwmGetWindowAttribute(h, 9, out RECT v2, Marshal.SizeOf<RECT>()) != 0)
				{
					GetWindowRect(h, out v2);
				}
				Rect rect5 = new Rect(((double)v2.L - _ox) / _scale, ((double)v2.T - _oy) / _scale, Math.Max(0.0, (double)(v2.R - v2.L) / _scale), Math.Max(0.0, (double)(v2.B - v2.T) / _scale));
				if (rect5.Width < 120.0 || rect5.Height < 60.0)
				{
					return true;
				}
				Rect rect6 = Rect.Intersect(rect5, screen);
				if (rect6.IsEmpty || rect6.Width < 20.0 || rect6.Height < 20.0)
				{
					return true;
				}
				bool flag = IsZoomed(h);
				bool flag2 = rect5.Width >= base.ActualWidth - 2.0 && rect5.Height >= base.ActualHeight - 2.0;
				if (flag2 && !flag && (((uint)windowLong & 8u) != 0 || ((uint)windowLong & 0x80000u) != 0 || ((uint)windowLong & 0x8000000u) != 0))
				{
					return true;
				}
				if (flag || flag2)
				{
					_coverAll = true;
					return false;
				}
				if (!piles)
				{
					AddZ(rect5, null);
					return true;
				}
				AddPile(h, rect5, seen);
				return true;
			}
			}
		}, IntPtr.Zero);
		if (DebugOpen)
		{
			_coverAll = false;
		}
		if (!_coverAll)
		{
			foreach (IntPtr item3 in _piles.Keys.Where((IntPtr k) => !seen.Contains(k)).ToList())
			{
				Crumble(_piles[item3]);
				_piles.Remove(item3);
			}
		}
		int num = (_coverAll ? 1 : 0);
		for (int i = 0; i < _zorder.Count; i++)
		{
			num = (num * 31 + _zorder[i].GetHashCode()) * 31 + _zshape[i].Kind * 1000 + (int)_zshape[i].Rad;
		}
		if (num == _zsig && _deskClip != null)
		{
			return;
		}
		_zsig = num;
		_dirty = true;
		Geometry geometry = new RectangleGeometry(screen);
		if (_coverAll)
		{
			geometry = Geometry.Empty;
		}
		else
		{
			for (int j = 0; j < _zorder.Count; j++)
			{
				Rect rect = _zorder[j];
				(int Kind, double Rad) tuple = _zshape[j];
				int item = tuple.Kind;
				double item2 = tuple.Rad;
				Geometry geometry2 = ((item == 2) ? ((Geometry)new EllipseGeometry(rect)) : ((Geometry)((item == 1 && item2 > 0.5) ? new RectangleGeometry(rect, item2, item2) : new RectangleGeometry(rect))));
				geometry = Geometry.Combine(geometry, geometry2, GeometryCombineMode.Exclude, null);
			}
		}
		geometry.Freeze();
		_deskClip = geometry;
	}

	[DllImport("user32.dll")]
	private static extern IntPtr GetWindow(IntPtr h, uint cmd);

	private void AddZ(Rect r, Pile p, int kind = 0, double rad = 0.0)
	{
		_zorder.Add(r);
		_zpile.Add(p);
		_zshape.Add((kind, rad));
	}

	private void AddPile(IntPtr h, Rect rect, HashSet<IntPtr> seen, int kind = 0, double rad = 0.0)
	{
		seen.Add(h);
		if (_piles.TryGetValue(h, out var value))
		{
			bool flag = Math.Abs(value.R.Left - rect.Left) > 1.0 || Math.Abs(value.R.Top - rect.Top) > 1.0;
			if (kind != 0 && flag && value.Kind == kind && Math.Abs(value.R.Width - rect.Width) <= 1.0)
			{
				value.R = rect;
				_dirty = true;
				_widgetMoved = true;
				if (Math.Abs(value.Rad - rad) > 0.5)
				{
					value.Rad = rad;
					Shape(value);
				}
			}
			else if (flag || Math.Abs(value.R.Width - rect.Width) > 1.0 || value.Kind != kind)
			{
				_dirty = true;
				Crumble(value);
				value.R = rect;
				value.H = new double[(int)(rect.Width / 4.0) + 1];
				value.Kind = kind;
				value.Rad = rad;
				Shape(value);
			}
			else
			{
				value.R = rect;
				if (Math.Abs(value.Rad - rad) > 0.5)
				{
					value.Rad = rad;
					Shape(value);
				}
			}
		}
		else
		{
			Dictionary<IntPtr, Pile> piles = _piles;
			Pile obj = new Pile
			{
				Hwnd = h,
				R = rect,
				H = new double[(int)(rect.Width / 4.0) + 1],
				Kind = kind,
				Rad = rad
			};
			value = obj;
			piles[h] = obj;
			Shape(value);
		}
		AddZ(rect, value, kind, rad);
	}

	private static void Shape(Pile p)
	{
		if (p.Kind == 0)
		{
			p.B = (p.K = null);
			return;
		}
		int num = p.H.Length;
		double width = p.R.Width;
		p.B = new double[num];
		p.K = new double[num];
		for (int i = 0; i < num; i++)
		{
			double num2 = Math.Min(width, (double)i * 4.0 + 2.0);
			if (p.Kind == 2)
			{
				double num3 = width / 2.0;
				double num4 = Math.Abs(num2 - num3);
				double num5 = num3 * 0.58;
				p.B[i] = num3 - Math.Sqrt(Math.Max(0.0, num3 * num3 - num4 * num4));
				p.K[i] = ((num4 >= num5) ? 0.0 : Math.Pow(1.0 - num4 / num5 * (num4 / num5), 0.75));
				continue;
			}
			double num6 = Math.Max(1.0, Math.Min(p.Rad, width / 2.0));
			double num7 = Math.Max(0.0, Math.Min(num2, width - num2));
			if (num7 >= num6)
			{
				p.B[i] = 0.0;
				p.K[i] = 1.0;
			}
			else
			{
				double num8 = num7 / num6;
				p.B[i] = num6 - Math.Sqrt(Math.Max(0.0, num6 * num6 - (num6 - num7) * (num6 - num7)));
				p.K[i] = num8 * num8 * (3.0 - 2.0 * num8);
			}
		}
	}

	private static double Base(Pile p, int i)
	{
		if (p.B != null)
		{
			return p.B[Math.Clamp(i, 0, p.B.Length - 1)];
		}
		return 0.0;
	}

	private void Crumble(Pile p)
	{
		_dirty = true;
		for (int i = 0; i < p.H.Length; i += 2)
		{
			if (p.H[i] > 1.5 && _flakes.Count < 900)
			{
				_flakes.Add(new Flake
				{
					X = p.R.Left + (double)i * 4.0,
					Y = p.R.Top + Base(p, i) - p.H[i] / 2.0,
					R = 1.2 + Rnd.NextDouble() * 1.6,
					V = 40.0 + Rnd.NextDouble() * 60.0,
					Vx = (Rnd.NextDouble() - 0.5) * 50.0,
					Ph = Rnd.NextDouble() * 6.0,
					Loose = true
				});
			}
		}
	}

	private bool Covered(double x, double y, int idx)
	{
		for (int i = 0; i < idx && i < _zorder.Count; i++)
		{
			if (_zorder[i].Contains(x, y))
			{
				return true;
			}
		}
		return false;
	}

	private static double PileCap(Pile p, int i)
	{
		if (p.K != null)
		{
			return ((p.Kind == 2) ? Math.Min(11.0, p.R.Width * 0.06) : Math.Min(13.0, 8.0 + p.R.Width * 0.012)) * p.K[Math.Clamp(i, 0, p.K.Length - 1)];
		}
		double num = Math.Min(20.0, 7.0 + p.R.Width * 0.012);
		int num2 = Math.Min(i, p.H.Length - 1 - i);
		return num * Math.Min(1.0, 0.25 + (double)num2 * 0.11);
	}

	private void Step()
	{
		double totalSeconds = _clock.Elapsed.TotalSeconds;
		double num = Math.Clamp(totalSeconds - _last, 0.001, 0.08);
		_last = totalSeconds;
		_time += num;
		double actualWidth = base.ActualWidth;
		double actualHeight = base.ActualHeight;
		if (actualWidth < 10.0)
		{
			return;
		}
		if (_waTick++ % 30 == 0)
		{
			_waBottom = IslandWindow.IslandScreen.WorkingArea.Bottom;
		}
		bool snowBehindBar = Settings.Current.SnowBehindBar;
		double num2 = (_groundY = (snowBehindBar ? actualHeight : ((_waBottom - _oy) / _scale)));
		if (snowBehindBar != _behind || (snowBehindBar && _waTick % 60 == 1))
		{
			BehindBar(snowBehindBar);
		}
		if (WindowMoving())
		{
			_scanTick = 0;
		}
		if (_slow || _widgetMoved || ++_scanTick % 6 == 1 || (_scanTick % 3 == 0 && FlyoutChanged()))
		{
			_desktop = DesktopActive() || DebugSpeed > 1.0;
			ScanWindows();
		}
		UpdateGrab();
		if (_slow || _scanTick % 25 == 1)
		{
			Pace();
		}
		if (_coverAll && !_dirty && !_drewDesk && _fade >= 1.0)
		{
			return;
		}
		_fade = Math.Min(1.0, _fade + num * 1.2);
		bool snowDrift = Settings.Current.SnowDrift;
		bool snowTractors = Settings.Current.SnowTractors;
		bool flag = snowDrift || snowTractors;
		int num3 = (int)(actualWidth / 4.0) + 1;
		if (_ground == null || _ground.Length != num3)
		{
			_ground = new double[num3];
			MakeDunes(num3);
			if (flag)
			{
				LoadDrift(num2);
			}
		}
		double num4 = num2 * 0.85;
		double limit = (snowTractors ? 88.0 : (snowDrift ? num4 : 18.0));
		StepTractors(num, actualWidth);
		StepMen(num);
		MaybeHint();
		if (flag && !_coverAll && !_tractors.Driving && (_desktop || GroundSeen(actualWidth)))
		{
			GrowDrift(_desktop ? num : (num / 2.0), limit, (!snowTractors) ? 600 : (snowDrift ? 120 : 300));
		}
		if (_ground.Any((double v) => v > limit + 1.0))
		{
			for (int i = 0; i < _ground.Length; i++)
			{
				_ground[i] = Math.Max(Math.Min(_ground[i], limit), _ground[i] - 600.0 * num);
			}
		}
		if (++_saveTick % 1000 == 0)
		{
			if (flag)
			{
				SaveDrift();
			}
			else
			{
				SaveMen();
			}
		}
		int num5 = (int)((double)Math.Clamp(Settings.Current.SnowAmount, 10, 200) * ((Perf.Lite || _battery) ? 0.45 : 0.9));
		int num6 = 0;
		foreach (Flake flake2 in _flakes)
		{
			if (!flake2.Loose)
			{
				num6++;
			}
		}
		int num7 = _flakes.Count - 1;
		while (num7 >= 0 && num6 > num5)
		{
			if (!_flakes[num7].Loose)
			{
				_flakes.RemoveAt(num7);
				num6--;
			}
			num7--;
		}
		for (int j = num6; j < num5; j++)
		{
			_flakes.Add(new Flake
			{
				X = Rnd.NextDouble() * actualWidth,
				Y = ((_time < 1.0) ? (Rnd.NextDouble() * actualHeight) : (-6.0 - Rnd.NextDouble() * 40.0)),
				R = 0.7 + Math.Pow(Rnd.NextDouble(), 2.2) * 1.8,
				V = 16.0 + Rnd.NextDouble() * 24.0,
				Ph = Rnd.NextDouble() * 6.0
			});
		}
		bool snowPiles = Settings.Current.SnowPiles;
		double num8 = Math.Min(DebugSpeed, 10.0);
		for (int num9 = _flakes.Count - 1; num9 >= 0; num9--)
		{
			Flake flake = _flakes[num9];
			double y = flake.Y;
			flake.Y += flake.V * (0.6 + flake.R / 4.0) * num;
			flake.X += (Math.Sin(_time * 0.8 + flake.Ph) * 14.0 + flake.Vx) * num;
			flake.Vx *= Math.Pow(0.36, num);
			bool flag2 = false;
			if (!flake.Loose && snowPiles)
			{
				for (int k = 0; k < _zorder.Count; k++)
				{
					if (flag2)
					{
						break;
					}
					Pile pile = _zpile[k];
					if (pile == null)
					{
						continue;
					}
					Rect r = pile.R;
					if (flake.X < r.Left + 2.0 || flake.X > r.Right - 2.0)
					{
						continue;
					}
					int num10 = Math.Clamp((int)((flake.X - r.Left) / 4.0), 0, pile.H.Length - 1);
					if (pile.K != null && pile.K[num10] < 0.05)
					{
						continue;
					}
					double num11 = r.Top + Base(pile, num10);
					double num12 = num11 - pile.H[num10];
					if (y <= num12 + 1.0 && flake.Y >= num12 && flake.Y < num11 + 8.0 && !_coverAll && !Covered(flake.X, r.Top - 1.0, _zorder.Count))
					{
						if (pile.K != null)
						{
							DepositWidget(pile, num10, flake.R * 3.4 * num8);
						}
						else
						{
							DepositPile(pile, num10, flake.R * 3.4 * num8);
						}
						flag2 = true;
						_dirty = true;
					}
				}
				int num13 = Math.Clamp((int)(flake.X / 4.0), 0, _ground.Length - 1);
				if (!flag2 && !_coverAll && flake.Y >= num2 - _ground[num13] && flake.Y < num2 + 4.0 && !Covered(flake.X, num2 - 1.0, _zorder.Count))
				{
					if (_ground[num13] < (flag ? limit : 13.0))
					{
						Deposit(_ground, num13, flake.R * 2.2 * num8, flag ? limit : 14.0);
					}
					flag2 = true;
				}
			}
			if (flag2 || flake.Y > actualHeight + 6.0 || flake.X < -20.0 || flake.X > actualWidth + 20.0)
			{
				if (flake.Loose)
				{
					_flakes.RemoveAt(num9);
				}
				else
				{
					flake.Y = -6.0 - Rnd.NextDouble() * 30.0;
					flake.X = Rnd.NextDouble() * actualWidth;
				}
			}
		}
		if (_flakes.Count > 1200)
		{
			_flakes.RemoveRange(0, _flakes.Count - 1200);
		}
		bool flag3 = _deskClip != null && !_deskClip.IsEmpty();
		if (flag3 || _dirty || _drewDesk || _fade < 1.0)
		{
			_canvas.InvalidateVisual();
		}
		_drewDesk = flag3;
		_dirty = false;
	}

	private void Pace()
	{
		try
		{
			_battery = SystemInformation.PowerStatus.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Offline;
		}
		catch
		{
		}
		_slow = _coverAll && _fade >= 1.0;
		int num = (_slow ? 250 : (_balls.Any((Ball b) => b.Fly) ? 16 : ((_held != null) ? 30 : ((Perf.Lite || _battery) ? 66 : (_tractors.Driving ? 30 : 40)))));
		if (_t.Interval.TotalMilliseconds != (double)num)
		{
			_t.Interval = TimeSpan.FromMilliseconds(num);
		}
	}

	private static void DepositPile(Pile p, int i, double amount)
	{
		double[] h = p.H;
		for (int j = -2; j <= 2; j++)
		{
			int num = i + j;
			if (num >= 0 && num < h.Length)
			{
				h[num] = Math.Min(h[num] + amount * Spread[j + 2], Math.Max(h[num], PileCap(p, num)));
			}
		}
		for (int k = 0; k < 2; k++)
		{
			for (int l = Math.Max(1, i - 7); l < Math.Min(h.Length - 1, i + 7); l++)
			{
				double num2 = h[l] - (h[l - 1] + h[l + 1]) / 2.0;
				if (num2 > 0.8)
				{
					h[l] -= num2 * 0.3;
					h[l - 1] = Math.Min(h[l - 1] + num2 * 0.15, PileCap(p, l - 1));
					h[l + 1] = Math.Min(h[l + 1] + num2 * 0.15, PileCap(p, l + 1));
				}
			}
		}
	}

	private void DepositWidget(Pile p, int i, double amount)
	{
		double[] h = p.H;
		int num = h.Length;
		bool[] array = new bool[num];
		int num2 = 0;
		bool flag = true;
		for (int j = 0; j < num; j++)
		{
			array[j] = p.K[j] > 0.02 && !Covered(p.R.Left + (double)j * 4.0 + 2.0, p.R.Top - 1.0, _zorder.Count);
			if (array[j])
			{
				num2++;
			}
			if (h[j] > 0.3)
			{
				flag = false;
			}
		}
		if (num2 == 0)
		{
			return;
		}
		if (flag)
		{
			for (int k = 0; k < num; k++)
			{
				if (array[k])
				{
					h[k] = Math.Max(h[k], Math.Min(1.6, PileCap(p, k)));
				}
			}
		}
		for (int l = -2; l <= 2; l++)
		{
			int num3 = i + l;
			if (num3 >= 0 && num3 < num && array[num3])
			{
				h[num3] = Math.Min(h[num3] + amount * 0.25 * Spread[l + 2], PileCap(p, num3));
			}
		}
		double num4 = amount * 0.75 / (double)num2;
		for (int m = 0; m < num; m++)
		{
			if (array[m])
			{
				h[m] = Math.Min(h[m] + num4, PileCap(p, m));
			}
		}
		double[] array2 = new double[num];
		for (int n = 0; n < 2; n++)
		{
			Array.Copy(h, array2, num);
			for (int num5 = 0; num5 < num; num5++)
			{
				if (array[num5])
				{
					double num6 = ((num5 > 0 && array[num5 - 1]) ? array2[num5 - 1] : array2[num5]);
					double num7 = ((num5 < num - 1 && array[num5 + 1]) ? array2[num5 + 1] : array2[num5]);
					h[num5] = Math.Min(array2[num5] * 0.5 + (num6 + num7) * 0.25, PileCap(p, num5));
				}
			}
		}
	}

	private bool GroundSeen(double w)
	{
		int num = 0;
		double y = Math.Min(_groundY, (_waBottom - _oy) / _scale) - 1.0;
		for (int i = 0; i < 20; i++)
		{
			if (!Covered(w * ((double)i + 0.5) / 20.0, y, _zorder.Count))
			{
				num++;
			}
		}
		return num >= 4;
	}

	private void MakeDunes(int cols)
	{
		double num = Rnd.NextDouble() * 6.0;
		double num2 = Rnd.NextDouble() * 6.0;
		double num3 = Rnd.NextDouble() * 6.0;
		_dune = new double[cols];
		for (int i = 0; i < cols; i++)
		{
			_dune[i] = 0.5 + 0.5 * (Math.Sin((double)i * 0.009 + num) * 0.6 + Math.Sin((double)i * 0.023 + num2) * 0.32 + Math.Sin((double)i * 0.05 + num3) * 0.08);
		}
	}

	private void GrowDrift(double dt, double max, double seconds)
	{
		int num = _ground.Length;
		double num2 = max / seconds * DebugSpeed;
		for (int i = 0; i < num; i++)
		{
			double num3 = max * (0.88 + 0.12 * _dune[i]);
			if (_ground[i] < num3)
			{
				_ground[i] = Math.Min(num3, _ground[i] + num2 * (1.15 - 0.8 * Math.Min(1.0, _ground[i] / num3)) * dt * (0.75 + 0.5 * _dune[i]));
			}
		}
		if (_pre == null || _pre.Length != num + 1)
		{
			_pre = new double[num + 1];
		}
		for (int j = 0; j < num; j++)
		{
			_pre[j + 1] = _pre[j] + _ground[j];
		}
		double num4 = Math.Min(1.0, 0.03 * dt * DebugSpeed);
		for (int k = 0; k < num; k++)
		{
			int num5 = Math.Max(0, k - 32);
			int num6 = Math.Min(num, k + 32 + 1);
			double num7 = (_pre[num6] - _pre[num5]) / (double)(num6 - num5);
			if (_ground[k] < num7 - 1.0)
			{
				_ground[k] = Math.Min(max * (0.88 + 0.12 * _dune[k]), _ground[k] + (num7 - _ground[k]) * num4);
			}
		}
		for (int l = 1; l < num - 1; l++)
		{
			double num8 = _ground[l] - (_ground[l - 1] + _ground[l + 1]) / 2.0;
			if (num8 > 2.0)
			{
				_ground[l] -= num8 * 0.2;
				_ground[l - 1] += num8 * 0.1;
				_ground[l + 1] += num8 * 0.1;
			}
			else if (num8 < -2.0)
			{
				double num9 = Math.Min((0.0 - num8) * 0.1, _ground[l - 1]);
				double num10 = Math.Min((0.0 - num8) * 0.1, _ground[l + 1]);
				_ground[l - 1] -= num9;
				_ground[l + 1] -= num10;
				_ground[l] += num9 + num10;
			}
		}
	}

	private void LoadDrift(double groundY)
	{
		try
		{
			if (File.Exists(DriftFile))
			{
				double value = double.Parse(File.ReadAllText(DriftFile).Trim(), CultureInfo.InvariantCulture);
				value = Math.Clamp(value, 0.0, 1.0);
				double num = groundY * 0.85;
				double num2 = 0.7 + 0.3 * _dune.Average();
				for (int i = 0; i < _ground.Length; i++)
				{
					_ground[i] = value * num * (0.7 + 0.3 * _dune[i]) / num2;
				}
				_savedLevel = value;
			}
		}
		catch
		{
		}
	}

	private void SaveDrift()
	{
		if (_ground == null || _groundY <= 0.0 || DebugSpeed > 1.0 || App.TestMode)
		{
			return;
		}
		SaveMen();
		double num = ((Settings.Current.SnowDrift || Settings.Current.SnowTractors) ? Math.Round(_ground.Average() / (_groundY * 0.85), 3) : 0.0);
		if (Math.Abs(num - _savedLevel) < 0.005)
		{
			return;
		}
		_savedLevel = num;
		try
		{
			Directory.CreateDirectory(Settings.Dir);
			File.WriteAllText(DriftFile, num.ToString(CultureInfo.InvariantCulture));
		}
		catch
		{
		}
	}

	private static void Deposit(double[] H, int i, double amount, double cap = 18.0)
	{
		for (int j = -2; j <= 2; j++)
		{
			int num = i + j;
			if (num >= 0 && num < H.Length)
			{
				H[num] = Math.Min(H[num] + amount * Spread[j + 2], cap);
			}
		}
		for (int k = 0; k < 2; k++)
		{
			for (int l = Math.Max(1, i - 6); l < Math.Min(H.Length - 1, i + 6); l++)
			{
				double num2 = H[l] - (H[l - 1] + H[l + 1]) / 2.0;
				if (num2 > 1.2)
				{
					H[l] -= num2 * 0.3;
					H[l - 1] += num2 * 0.15;
					H[l + 1] += num2 * 0.15;
				}
			}
		}
	}

	[DllImport("user32.dll")]
	private static extern IntPtr SetCapture(IntPtr h);

	[DllImport("user32.dll")]
	private static extern bool ReleaseCapture();

	[DllImport("user32.dll")]
	private static extern IntPtr SetCursor(IntPtr c);

	[DllImport("user32.dll")]
	private static extern IntPtr LoadCursor(IntPtr inst, int id);

	private double SnowAt(double x)
	{
		if (_ground == null)
		{
			return 0.0;
		}
		int num = (int)(x / 4.0);
		if (num >= 0 && num < _ground.Length)
		{
			return _ground[num];
		}
		return 0.0;
	}

	private double Surface(double x)
	{
		return _groundY - SnowAt(x);
	}

	private void UpdateGrab()
	{
		if (_hwnd == IntPtr.Zero)
		{
			return;
		}
		bool anyButton = AnyButton;
		if (_held == null || anyButton)
		{
			_upAt = 0L;
		}
		else if (_upAt == 0L)
		{
			_upAt = Environment.TickCount64;
		}
		else if (Environment.TickCount64 - _upAt > 200)
		{
			_trail.Clear();
			Release();
		}
		if (_pend.HasValue && !anyButton)
		{
			PassClick();
		}
		bool flag = _held != null || _pend.HasValue;
		if (!flag && _time < _noGrabUntil)
		{
			SetGrab(on: false);
			return;
		}
		if (!flag && (!anyButton || _grab) && Making && !_paused && !_coverAll && _ground != null && Native.GetCursorPos(out var p))
		{
			System.Windows.Point point = new System.Windows.Point(((double)p.X - _ox) / _scale, ((double)p.Y - _oy) / _scale);
			if (point.X >= 0.0 && point.X < base.ActualWidth && point.Y >= 0.0 && point.Y < _groundY && (double)p.Y < _waBottom && !Covered(point.X, point.Y, _zorder.Count) && !OverPet(p.X, p.Y) && !OverOwn(p.X, p.Y))
			{
				Rect? rect = AskRect();
				flag = (rect.HasValue && rect.GetValueOrDefault().Contains(point)) || (DeskForGrab() && (HitAt(point) != null || OnDrift(point)) && (_grab || DeskUnder(p.X, p.Y)));
			}
		}
		SetGrab(flag);
	}

	private static bool OverPet(int x, int y)
	{
		if (PetBox is Rectangle rectangle)
		{
			return rectangle.Contains(x, y);
		}
		return false;
	}

	private bool OverOwn(int x, int y)
	{
		Dictionary<IntPtr, (Rect, bool, double, bool, System.Windows.Point)> own = _own;
		if (own == null)
		{
			return false;
		}
		foreach (KeyValuePair<IntPtr, (Rect, bool, double, bool, System.Windows.Point)> item in own)
		{
			Rect rect = item.Value.Item1;
			if (rect.IsEmpty && GetWindowRect(item.Key, out var r))
			{
				rect = new Rect(r.L, r.T, Math.Max(0, r.R - r.L), Math.Max(0, r.B - r.T));
			}
			if (!rect.IsEmpty && rect.Contains(x, y))
			{
				return true;
			}
		}
		return false;
	}

	[DllImport("user32.dll")]
	private static extern IntPtr WindowFromPoint(System.Drawing.Point p);

	[DllImport("user32.dll")]
	private static extern IntPtr GetAncestor(IntPtr h, uint flags);

	private static bool DeskUnder(int x, int y)
	{
		IntPtr intPtr = WindowFromPoint(new System.Drawing.Point(x, y));
		if (intPtr == IntPtr.Zero)
		{
			return false;
		}
		string text = Cls(GetAncestor(intPtr, 2u));
		if (!(text == "Progman"))
		{
			return text == "WorkerW";
		}
		return true;
	}

	private bool DeskForGrab()
	{
		IntPtr foregroundWindow = Native.GetForegroundWindow();
		if (foregroundWindow != IntPtr.Zero)
		{
			GetWindowThreadProcessId(foregroundWindow, out var pid);
			if (pid == Environment.ProcessId && (GetWindowLong(foregroundWindow, -20) & 0x80) == 0)
			{
				return false;
			}
		}
		return DesktopActive();
	}

	private bool OnDrift(System.Windows.Point p)
	{
		double num = SnowAt(p.X);
		if (num >= 12.0 && p.Y >= _groundY - num - 4.0)
		{
			return p.Y <= _groundY - num + Math.Min(num * 0.35, 12.0);
		}
		return false;
	}

	private void SetGrab(bool on)
	{
		if (_grab != on && _hwnd != IntPtr.Zero && (!on || !GameGuard.Exclusive))
		{
			_grab = on;
			long num = (long)Native.GetWindowLongPtr(_hwnd, -20);
			num = (on ? (num & -33) : (num | 0x20));
			Native.SetWindowLongPtr(_hwnd, -20, new IntPtr(num));
		}
	}

	private System.Windows.Point Pt(IntPtr l)
	{
		long num = l.ToInt64();
		return new System.Windows.Point((double)(short)(num & 0xFFFF) / _scale, (double)(short)((num >> 16) & 0xFFFF) / _scale);
	}

	private IntPtr MouseHook(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
	{
		switch (msg)
		{
		case 33:
			handled = true;
			return new IntPtr(3);
		case 132:
			if (_grab)
			{
				handled = true;
				return new IntPtr(1);
			}
			break;
		case 32:
			if (_grab)
			{
				SetCursor(LoadCursor(IntPtr.Zero, 32649));
				handled = true;
				return new IntPtr(1);
			}
			break;
		case 512:
		{
			System.Windows.Point? pend = _pend;
			if (pend.HasValue)
			{
				System.Windows.Point valueOrDefault = pend.GetValueOrDefault();
				if ((Pt(l) - valueOrDefault).Length > 4.0)
				{
					StartBall(valueOrDefault, Pt(l));
				}
			}
			if (_held != null)
			{
				_mouse = Pt(l);
				Trail(_mouse);
			}
			handled = _grab;
			break;
		}
		case 513:
		case 515:
			handled = true;
			Press(Pt(l));
			break;
		case 514:
			handled = true;
			if (_pend.HasValue)
			{
				PassClick();
			}
			else
			{
				Release();
			}
			break;
		case 516:
		case 518:
			handled = true;
			if (HitAt(Pt(l)) == null)
			{
				PassRightClick();
			}
			break;
		case 517:
			handled = true;
			if (_rightPassed && _time < _noGrabUntil)
			{
				SendButton(right: true, down: false, up: true);
			}
			else
			{
				Ask(Pt(l));
			}
			_rightPassed = false;
			break;
		case 533:
			if (l != _hwnd)
			{
				if (_held != null)
				{
					Release();
				}
				_pend = null;
			}
			break;
		}
		return IntPtr.Zero;
	}

	private void PassRightClick()
	{
		_noGrabUntil = _time + 0.8;
		_rightPassed = true;
		SetGrab(on: false);
		SendButton(right: true, down: true, up: false);
	}

	[DllImport("user32.dll")]
	private static extern int GetSystemMetrics(int i);

	private static void SendButton(bool right, bool down, bool up)
	{
		bool flag = GetSystemMetrics(23) != 0;
		bool flag2 = right != flag;
		List<Native.INPUT> list = new List<Native.INPUT>();
		if (down)
		{
			list.Add(new Native.INPUT
			{
				type = 0u,
				U = new Native.InputUnion
				{
					mi = new Native.MOUSEINPUT
					{
						dwFlags = (flag2 ? 8u : 2u)
					}
				}
			});
		}
		if (up)
		{
			list.Add(new Native.INPUT
			{
				type = 0u,
				U = new Native.InputUnion
				{
					mi = new Native.MOUSEINPUT
					{
						dwFlags = (flag2 ? 16u : 4u)
					}
				}
			});
		}
		if (list.Count > 0)
		{
			Native.SendInput((uint)list.Count, list.ToArray(), Marshal.SizeOf<Native.INPUT>());
		}
	}

	private void PassClick()
	{
		_pend = null;
		ReleaseCapture();
		_noGrabUntil = _time + 0.6;
		SetGrab(on: false);
		SendButton(right: false, down: true, up: true);
	}

	private void Press(System.Windows.Point p)
	{
		if (!Making)
		{
			return;
		}
		Rect? rect = AskRect();
		if (rect.HasValue && rect.GetValueOrDefault().Contains(p))
		{
			Remove(_ask);
			_ask = null;
			return;
		}
		_ask = null;
		object obj = HitAt(p);
		if (obj is Ball b)
		{
			_grew = true;
			Grab(b, p);
		}
		else if (obj is Snowman snowman)
		{
			snowman.Jig = 1.0;
			_dirty = true;
		}
		else if (OnDrift(p))
		{
			_pend = p;
			SetGrab(on: true);
			SetCapture(_hwnd);
		}
	}

	private void StartBall(System.Windows.Point p, System.Windows.Point now)
	{
		_pend = null;
		if (_men.Count >= 5)
		{
			ReleaseCapture();
			Tell("Снеговиков уже пять", "Уберите одного: правый клик по нему");
			return;
		}
		if (_balls.Count >= 6)
		{
			ReleaseCapture();
			Tell("Комков уже много", "Поставьте их друг на друга или уберите правым кликом");
			return;
		}
		Ball ball = new Ball
		{
			X = p.X,
			R = 7.0
		};
		ball.Y = Surface(p.X) - ball.R * 0.85;
		_balls.Add(ball);
		_grew = false;
		Grab(ball, p);
		_mouse = now;
	}

	private void Grab(Ball b, System.Windows.Point p)
	{
		_held = b;
		b.On = null;
		b.Vy = 0.0;
		b.Vx = 0.0;
		b.Fly = false;
		_trail.Clear();
		_mouse = p;
		_gx = b.X - p.X;
		_gy = b.Y - p.Y;
		SetGrab(on: true);
		SetCapture(_hwnd);
		_dirty = true;
		Pace();
	}

	private void Release()
	{
		if (_held != null)
		{
			ReleaseHeld();
			SaveMen();
		}
	}

	private void ReleaseHeld()
	{
		Ball b = _held;
		if (b == null)
		{
			return;
		}
		_held = null;
		ReleaseCapture();
		_menDirty = (_dirty = true);
		bool num = _trail.Count > 0;
		Vector v = Swing();
		if (num)
		{
			b.X = Math.Clamp(_mouse.X + _gx, b.R, Math.Max(b.R, base.ActualWidth - b.R));
			b.Y = Math.Max(b.R, Math.Min(_mouse.Y + _gy, Surface(b.X) - b.R * 0.85));
		}
		bool flag = b.Y < Surface(b.X) - b.R * 0.85 - 10.0 && !_balls.Any((Ball x) => x.On == b);
		if ((!flag || !(v.Length > 350.0)) && b.R < 8.5 && !_grew && !_balls.Any((Ball x) => x.On == b))
		{
			Crumble(b.X, b.Y, b.R);
			_balls.Remove(b);
			Pace();
			return;
		}
		Ball ball = (from o in _balls
			where o != b && !Rests(o, b) && !_balls.Any((Ball x) => x.On == o) && o.R > b.R + 1.0 && Math.Abs(o.X - b.X) < o.R * 0.95 && b.Y + b.R * 0.4 < o.Y
			orderby Math.Abs(o.X - b.X)
			select o).FirstOrDefault();
		if (flag && v.Length > ((ball != null) ? 1400.0 : 350.0))
		{
			Throw(b, v);
		}
		else if (ball != null)
		{
			b.On = ball;
			CheckSnowman(ball);
		}
		else
		{
			Aside(b, base.ActualWidth);
		}
		Pace();
	}

	private void Aside(Ball b, double w)
	{
		foreach (Ball ball in _balls)
		{
			if (ball != b && ball.On == null && !ball.Fly && !Rests(ball, b) && Math.Abs(ball.X - b.X) < (ball.R + b.R) * 0.8)
			{
				b.X = Math.Clamp(ball.X + (double)Math.Sign(b.X - ball.X + 0.01) * (ball.R + b.R) * 0.95, b.R, Math.Max(b.R, w - b.R));
			}
		}
	}

	private void Trail(System.Windows.Point p)
	{
		long num = When();
		_trail.Enqueue((num, p));
		while (_trail.Count > 2 && num - _trail.Peek().at > 120)
		{
			_trail.Dequeue();
		}
	}

	[DllImport("user32.dll")]
	private static extern int GetMessageTime();

	private static long When()
	{
		long tickCount = Environment.TickCount64;
		long num = (int)tickCount - GetMessageTime();
		if (num < 0 || num >= 2000)
		{
			return tickCount;
		}
		return tickCount - num;
	}

	private Vector Swing()
	{
		if (_trail.Count < 2)
		{
			return default(Vector);
		}
		(long, System.Windows.Point) tuple = _trail.Peek();
		(long, System.Windows.Point) tuple2 = _trail.Last();
		_trail.Clear();
		return SwingOf(tuple.Item1, tuple.Item2, tuple2.Item1, tuple2.Item2, When());
	}

	private static Vector SwingOf(long at, System.Windows.Point a, long zt, System.Windows.Point z, long up)
	{
		if (up - zt > 90 || zt - at > 400)
		{
			return default(Vector);
		}
		return (z - a) * (1000.0 / (double)Math.Max(8L, zt - at));
	}

	private void Throw(Ball b, Vector v)
	{
		double num = Math.Clamp(1.35 - b.R / 80.0, 0.5, 1.2);
		b.Vx = Math.Clamp(v.X * num, -3200.0, 3200.0);
		b.Vy = Math.Clamp(v.Y * num, -1900.0, 900.0);
		b.Glass = ((b.R <= 22.0 && v.Length > 1500.0) ? (0.28 + Rnd.NextDouble() * 0.2) : 0.0);
		b.Fly = true;
	}

	private void Fly(Ball b, double dt, double w)
	{
		b.Vy += (double)((b.R <= 22.0) ? 950 : 1500) * dt;
		b.X += b.Vx * dt;
		b.Y += b.Vy * dt;
		b.Spin += b.Vx * dt / b.R;
		_dirty = true;
		bool flag = b.R <= 22.0;
		System.Windows.Point point = new System.Windows.Point(b.X, b.Y);
		if (flag)
		{
			foreach (Snowman man in _men)
			{
				var (point2, point3, point4) = Parts(man);
				if (!((point - point2).Length > man.R1 + b.R * 0.5) || !((point - point3).Length > man.R2 + b.R * 0.5) || !((point - point4).Length > man.R3 + b.R * 0.5))
				{
					man.Jig = 1.0;
					Smash(b);
					return;
				}
			}
		}
		if (b.Glass > 0.0 && (b.Glass -= dt) <= 0.0 && b.Y > b.R && b.X > b.R && b.X < w - b.R && b.Y < Surface(b.X) - 60.0)
		{
			if (_splats.Count >= 12)
			{
				_splats.RemoveAt(0);
			}
			_splats.Add(new Splat
			{
				X = b.X,
				Y = b.Y,
				R = b.R * 1.7
			});
			Smash(b);
			return;
		}
		if (b.X < b.R || b.X > w - b.R)
		{
			int num = ((!(b.X < b.R)) ? 1 : (-1));
			b.X = ((num < 0) ? b.R : Math.Max(b.R, w - b.R));
			if (flag && b.Y > 0.0)
			{
				if (_splats.Count >= 12)
				{
					_splats.RemoveAt(0);
				}
				_splats.Add(new Splat
				{
					X = ((num < 0) ? 0.0 : w),
					Y = b.Y,
					R = b.R * 2.0,
					Side = num
				});
				Smash(b);
				return;
			}
			b.Vx *= -0.35;
		}
		double num2 = Surface(b.X) - b.R * 0.85;
		if (!(b.Y < num2))
		{
			b.Y = num2;
			if (flag)
			{
				Mound(b.X, b.R);
				Smash(b);
				return;
			}
			b.Fly = false;
			b.Vx = (b.Vy = 0.0);
			Crumble(b.X, b.Y + b.R * 0.6, b.R * 0.4);
			Aside(b, w);
			_menDirty = true;
			SaveMen();
			Pace();
		}
	}

	private void Smash(Ball b)
	{
		foreach (Ball ball in _balls)
		{
			if (ball.On == b)
			{
				ball.On = null;
			}
		}
		_balls.Remove(b);
		Crumble(b.X, b.Y, b.R);
		_menDirty = (_dirty = true);
		SaveMen();
		Pace();
	}

	private void Mound(double x, double r)
	{
		if (_ground == null)
		{
			return;
		}
		int num = (int)(x / 4.0);
		int num2 = Math.Max(2, (int)(r / 4.0));
		for (int i = -num2; i <= num2; i++)
		{
			if (num + i >= 0 && num + i < _ground.Length)
			{
				_ground[num + i] += r * 0.45 * (1.0 - (double)Math.Abs(i) / ((double)num2 + 1.0));
			}
		}
	}

	private static bool Rests(Ball x, Ball b)
	{
		for (Ball on = x.On; on != null; on = on.On)
		{
			if (on == b)
			{
				return true;
			}
		}
		return false;
	}

	private static int Depth(Ball b)
	{
		int num = 0;
		Ball on = b.On;
		while (on != null && num < 10)
		{
			num++;
			on = on.On;
		}
		return num;
	}

	private void CheckSnowman(Ball any)
	{
		Ball ball = any;
		while (ball.On != null)
		{
			ball = ball.On;
		}
		List<Ball> chain = new List<Ball> { ball };
		Ball item;
		while ((item = _balls.FirstOrDefault(delegate(Ball x)
		{
			Ball on = x.On;
			List<Ball> list = chain;
			return on == list[list.Count - 1];
		})) != null && chain.Count < 10)
		{
			chain.Add(item);
		}
		if (chain.Count < 3)
		{
			return;
		}
		if (_men.Count >= 5)
		{
			Tell("Снеговиков уже пять", "Уберите одного: правый клик по нему");
			return;
		}
		Snowman snowman = new Snowman
		{
			X = ball.X,
			Base = ball.Y + ball.R * 0.85,
			R1 = chain[0].R,
			R2 = chain[1].R,
			R3 = chain[2].R,
			Hat = Rnd.Next(2),
			Scarf = Rnd.Next(3),
			Left = (Rnd.Next(2) == 0)
		};
		_men.Add(snowman);
		for (int i = 0; i < 3; i++)
		{
			_balls.Remove(chain[i]);
		}
		for (int j = 3; j < chain.Count; j++)
		{
			chain[j].On = null;
		}
		double num = snowman.Base - snowman.R1 * 2.0 - snowman.R2 * 1.6 - snowman.R3;
		for (int k = 0; k < 18; k++)
		{
			if (_flakes.Count >= 1150)
			{
				break;
			}
			_flakes.Add(new Flake
			{
				X = snowman.X + (Rnd.NextDouble() - 0.5) * snowman.R3 * 3.0,
				Y = num + (Rnd.NextDouble() - 0.5) * snowman.R3 * 2.0,
				R = 1.0 + Rnd.NextDouble() * 1.4,
				V = 20.0 + Rnd.NextDouble() * 30.0,
				Vx = (Rnd.NextDouble() - 0.5) * 120.0,
				Ph = Rnd.NextDouble() * 6.0,
				Loose = true
			});
		}
		_menDirty = true;
		Tell("Снеговик готов!", "Убрать: правый клик по нему", happy: true);
		SaveMen();
	}

	private void Ask(System.Windows.Point p)
	{
		if (Making)
		{
			object ask = HitAt(p);
			_ask = ask;
			_askUntil = _time + 4.0;
			_dirty = true;
		}
	}

	private void Remove(object o)
	{
		if (o is Snowman snowman)
		{
			_men.Remove(snowman);
			Crumble(snowman.X, snowman.Base - snowman.R1, snowman.R1);
			Crumble(snowman.X, snowman.Base - snowman.R1 * 2.0 - snowman.R2 * 0.6, snowman.R2);
		}
		else if (o is Ball ball)
		{
			foreach (Ball ball2 in _balls)
			{
				if (ball2.On == ball)
				{
					ball2.On = null;
				}
			}
			_balls.Remove(ball);
			Crumble(ball.X, ball.Y, ball.R);
		}
		_menDirty = (_dirty = true);
		SaveMen();
	}

	public static int ClearMen()
	{
		bool flag = File.Exists(MenFile);
		try
		{
			if (flag)
			{
				File.Delete(MenFile);
			}
		}
		catch
		{
		}
		DesktopSnowWindow w = _current;
		if (w == null)
		{
			return flag ? 1 : 0;
		}
		int result = Math.Max(w._men.Count + w._balls.Count, flag ? 1 : 0);
		w.Dispatcher.BeginInvoke((Action)delegate
		{
			w._menLoaded = true;
			w._pend = null;
			if (w._held != null)
			{
				w._held = null;
				try
				{
					ReleaseCapture();
				}
				catch
				{
				}
			}
			foreach (Snowman item in w._men.ToList())
			{
				w.Remove(item);
			}
			foreach (Ball item2 in w._balls.ToList())
			{
				w.Remove(item2);
			}
			w._ask = null;
			w._menDirty = true;
			w.SaveMen();
		});
		return result;
	}

	private void Crumble(double x, double y, double r)
	{
		int num = (int)Math.Clamp(r * 0.8, 6.0, 40.0);
		for (int i = 0; i < num; i++)
		{
			if (_flakes.Count >= 1150)
			{
				break;
			}
			double num2 = Rnd.NextDouble() * Math.PI * 2.0;
			double num3 = Math.Sqrt(Rnd.NextDouble()) * r;
			_flakes.Add(new Flake
			{
				X = x + Math.Cos(num2) * num3,
				Y = y + Math.Sin(num2) * num3,
				R = 1.3 + Rnd.NextDouble() * 1.8,
				V = 50.0 + Rnd.NextDouble() * 70.0,
				Vx = (Rnd.NextDouble() - 0.5) * 140.0,
				Ph = Rnd.NextDouble() * 6.0,
				Loose = true
			});
		}
	}

	private void Tell(string title, string sub, bool happy = false)
	{
		if (_time - _tellAt < 3.0)
		{
			return;
		}
		_tellAt = _time;
		System.Windows.Application.Current?.Dispatcher.BeginInvoke((Action)delegate
		{
			Hub.Island?.ShowActivity("\ue9ca", "#40C8FF", Loc.T(title), Loc.T(sub));
			if (happy)
			{
				Hub.Island?.PillEyes.Emote(Emotion.Happy);
			}
		});
	}

	private void MaybeHint()
	{
		if (_hinted || !Making || _ground == null || !_desktop || _coverAll)
		{
			return;
		}
		if (Settings.Current.SnowmanHintShown || App.TestMode)
		{
			_hinted = true;
		}
		else
		{
			if (_ground.Average() < 10.0)
			{
				return;
			}
			_hinted = true;
			System.Windows.Application.Current?.Dispatcher.BeginInvoke((Action)delegate
			{
				if (!Settings.Current.SnowmanHintShown)
				{
					Settings.Current.SnowmanHintShown = true;
					Settings.SaveQuiet();
					Hub.Island?.ShowActivity("\ue9ca", "#40C8FF", Loc.T("Слепите снеговика"), Loc.T("Тяните снег внизу мышкой"), null, 4.0);
				}
			});
		}
	}

	private object HitAt(System.Windows.Point p)
	{
		foreach (Ball item in _balls.OrderByDescending(Depth))
		{
			if ((p - new System.Windows.Point(item.X, item.Y)).Length <= item.R + 3.0)
			{
				return item;
			}
		}
		foreach (Snowman man in _men)
		{
			var (point, point2, point3) = Parts(man);
			if ((p - point).Length <= man.R1 + 2.0 || (p - point2).Length <= man.R2 + 2.0 || (p - point3).Length <= man.R3 * 1.5)
			{
				return man;
			}
		}
		return null;
	}

	private static (System.Windows.Point, System.Windows.Point, System.Windows.Point) Parts(Snowman m)
	{
		System.Windows.Point item = new System.Windows.Point(m.X, m.Base - m.R1);
		System.Windows.Point item2 = new System.Windows.Point(m.X, item.Y - (m.R1 + m.R2) * 0.8);
		return new ValueTuple<System.Windows.Point, System.Windows.Point, System.Windows.Point>(item3: new System.Windows.Point(m.X, item2.Y - (m.R2 + m.R3) * 0.8), item1: item, item2: item2);
	}

	private Rect? AskRect()
	{
		if (_ask == null)
		{
			return null;
		}
		double x;
		double num;
		if (_ask is Snowman snowman)
		{
			System.Windows.Point item = Parts(snowman).Item3;
			x = snowman.X;
			num = item.Y - snowman.R3 * 1.9;
		}
		else
		{
			if (!(_ask is Ball ball))
			{
				return null;
			}
			x = ball.X;
			num = ball.Y - ball.R;
		}
		double num2 = 84.0;
		double num3 = 26.0;
		return new Rect(Math.Clamp(x - num2 / 2.0, 2.0, Math.Max(2.0, base.ActualWidth - num2 - 2.0)), Math.Max(2.0, num - num3 - 8.0), num2, num3);
	}

	private void StepMen(double dt)
	{
		if (!_menLoaded)
		{
			_menLoaded = true;
			LoadMen();
		}
		if (_ask != null && (_time > _askUntil || (!_men.Contains(_ask) && !_balls.Contains(_ask))))
		{
			_ask = null;
			_dirty = true;
		}
		if (_held != null)
		{
			MoveHeld();
		}
		for (int num = _splats.Count - 1; num >= 0; num--)
		{
			Splat splat = _splats[num];
			splat.Age += dt;
			splat.Y += 6.0 * dt;
			_dirty = true;
			if (splat.Age > 7.0)
			{
				_splats.RemoveAt(num);
			}
		}
		if (_balls.Count == 0 && _men.Count == 0)
		{
			return;
		}
		double actualWidth = base.ActualWidth;
		foreach (Ball item in _balls.OrderBy(Depth))
		{
			if (item == _held)
			{
				continue;
			}
			if (item.Fly)
			{
				Fly(item, dt, actualWidth);
			}
			else if (item.On != null)
			{
				if (!_balls.Contains(item.On))
				{
					item.On = null;
					continue;
				}
				item.X = item.On.X;
				item.Y = item.On.Y - (item.On.R + item.R) * 0.8;
				item.Vy = 0.0;
			}
			else
			{
				item.X = Math.Clamp(item.X, item.R, Math.Max(item.R, actualWidth - item.R));
				double target = Surface(item.X) - item.R * 0.85;
				Settle(ref item.Y, ref item.Vy, target, dt);
			}
		}
		foreach (Snowman man in _men)
		{
			man.X = Math.Clamp(man.X, man.R1, Math.Max(man.R1, actualWidth - man.R1));
			double target2 = Surface(man.X) + man.R1 * 0.12;
			Settle(ref man.Base, ref man.Vy, target2, dt);
			if (man.Pop < 1.0)
			{
				man.Pop = Math.Min(1.0, man.Pop + dt * 2.2);
				_dirty = true;
			}
			if (man.Jig > 0.0)
			{
				man.Jig = Math.Max(0.0, man.Jig - dt * 1.6);
				_dirty = true;
			}
		}
	}

	private void Settle(ref double y, ref double vy, double target, double dt)
	{
		if (y < target - 0.5)
		{
			vy = Math.Min(vy + 1500.0 * dt, 1200.0);
			y = Math.Min(target, y + vy * dt);
			if (y >= target)
			{
				vy = 0.0;
			}
			_dirty = true;
		}
		else
		{
			y = target;
			vy = 0.0;
		}
	}

	private void MoveHeld()
	{
		Ball held = _held;
		double actualWidth = base.ActualWidth;
		double num = Math.Clamp(_mouse.X + _gx, held.R, Math.Max(held.R, actualWidth - held.R));
		double num2 = _mouse.Y + _gy;
		double num3 = Surface(num) - held.R * 0.85;
		if (num2 >= num3 - 14.0)
		{
			double num4 = num - held.X;
			if (Math.Abs(num4) > 0.1)
			{
				Roll(held, num4);
				held.Spin += num4 / held.R;
			}
			held.X = num;
			held.Y = Surface(held.X) - held.R * 0.85;
		}
		else
		{
			held.X = num;
			held.Y = Math.Max(held.R, num2);
		}
		held.Vy = 0.0;
		_dirty = true;
	}

	private void Roll(Ball b, double dx)
	{
		if (_ground != null && !(b.R >= 56.0))
		{
			int num = Math.Clamp((int)(Math.Min(b.X, b.X + dx) / 4.0), 0, _ground.Length - 1);
			int num2 = Math.Clamp((int)(Math.Max(b.X, b.X + dx) / 4.0), 0, _ground.Length - 1);
			double val = (4.0 + b.R * 0.15) * 0.6;
			double num3 = 0.0;
			for (int i = num; i <= num2; i++)
			{
				double num4 = Math.Min(Math.Max(0.0, _ground[i] - 1.0), val);
				_ground[i] -= num4;
				num3 += num4 * 4.0;
			}
			if (!(num3 <= 0.0))
			{
				double num5 = Math.PI * b.R * b.R + num3 * 2.2;
				b.R = Math.Min(56.0, Math.Sqrt(num5 / Math.PI));
				_grew = true;
			}
		}
	}

	private void SaveMen()
	{
		if (!_menDirty || !_menLoaded || App.TestMode || DebugSpeed > 1.0)
		{
			return;
		}
		double actualWidth = base.ActualWidth;
		if (actualWidth < 10.0)
		{
			return;
		}
		_menDirty = false;
		CultureInfo inv = CultureInfo.InvariantCulture;
		StringBuilder stringBuilder = new StringBuilder();
		foreach (Snowman man in _men)
		{
			stringBuilder.Append("S;").Append(F(man.X / actualWidth)).Append(';')
				.Append(F(man.R1))
				.Append(';')
				.Append(F(man.R2))
				.Append(';')
				.Append(F(man.R3))
				.Append(';')
				.Append(man.Hat)
				.Append(';')
				.Append(man.Scarf)
				.Append(';')
				.Append(man.Left ? 1 : 0)
				.Append('\n');
		}
		List<Ball> list = _balls.OrderBy(Depth).ToList();
		foreach (Ball item in list)
		{
			stringBuilder.Append("B;").Append(F(item.X / actualWidth)).Append(';')
				.Append(F(item.R))
				.Append(';')
				.Append((item.On == null || item == _held) ? (-1) : list.IndexOf(item.On))
				.Append('\n');
		}
		try
		{
			if (stringBuilder.Length == 0)
			{
				if (File.Exists(MenFile))
				{
					File.Delete(MenFile);
				}
			}
			else
			{
				Directory.CreateDirectory(Settings.Dir);
				string text = MenFile + ".tmp";
				File.WriteAllText(text, stringBuilder.ToString());
				File.Move(text, MenFile, overwrite: true);
			}
		}
		catch
		{
		}
		string F(double v)
		{
			return Math.Round(v, 4).ToString(inv);
		}
	}

	private void LoadMen()
	{
		try
		{
			if (!File.Exists(MenFile))
			{
				return;
			}
			double actualWidth = base.ActualWidth;
			CultureInfo invariantCulture = CultureInfo.InvariantCulture;
			List<Ball> list = new List<Ball>();
			string[] array = File.ReadAllLines(MenFile);
			for (int i = 0; i < array.Length; i++)
			{
				string[] array2 = array[i].Split(';');
				try
				{
					if (array2[0] == "S" && array2.Length >= 8 && _men.Count < 5)
					{
						Snowman snowman = new Snowman
						{
							X = Math.Clamp(double.Parse(array2[1], invariantCulture), 0.0, 1.0) * actualWidth,
							R1 = Math.Clamp(double.Parse(array2[2], invariantCulture), 7.0, 56.0),
							R2 = Math.Clamp(double.Parse(array2[3], invariantCulture), 7.0, 56.0),
							R3 = Math.Clamp(double.Parse(array2[4], invariantCulture), 7.0, 56.0),
							Hat = (int.Parse(array2[5]) % 2 + 2) % 2,
							Scarf = (int.Parse(array2[6]) % 3 + 3) % 3,
							Left = (array2[7] == "1"),
							Pop = 1.0
						};
						snowman.X = Math.Clamp(snowman.X, snowman.R1, Math.Max(snowman.R1, actualWidth - snowman.R1));
						snowman.Base = Surface(snowman.X) + snowman.R1 * 0.12;
						_men.Add(snowman);
					}
					else if (array2[0] == "B" && array2.Length >= 4 && list.Count < 6)
					{
						Ball ball = new Ball
						{
							X = Math.Clamp(double.Parse(array2[1], invariantCulture), 0.0, 1.0) * actualWidth,
							R = Math.Clamp(double.Parse(array2[2], invariantCulture), 7.0, 56.0)
						};
						int num = int.Parse(array2[3]);
						if (num >= 0 && num < list.Count)
						{
							ball.On = list[num];
						}
						ball.Y = Surface(ball.X) - ball.R * 0.85;
						list.Add(ball);
					}
				}
				catch
				{
				}
			}
			_balls.AddRange(list);
		}
		catch
		{
		}
	}

	private static System.Windows.Media.Brush Solid(byte a, byte r, byte g, byte b)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(a, r, g, b));
		solidColorBrush.Freeze();
		return solidColorBrush;
	}

	private static System.Windows.Media.Pen MakePen(System.Windows.Media.Color c, double w)
	{
		System.Windows.Media.Pen pen = new System.Windows.Media.Pen(new SolidColorBrush(c), w);
		pen.LineJoin = PenLineJoin.Round;
		pen.Freeze();
		return pen;
	}

	private static System.Windows.Media.Brush MakeBallFill()
	{
		RadialGradientBrush radialGradientBrush = new RadialGradientBrush();
		radialGradientBrush.GradientOrigin = new System.Windows.Point(0.35, 0.3);
		radialGradientBrush.Center = new System.Windows.Point(0.42, 0.38);
		radialGradientBrush.RadiusX = 0.7;
		radialGradientBrush.RadiusY = 0.7;
		radialGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromRgb(byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0));
		radialGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromRgb(244, 248, byte.MaxValue), 0.55));
		radialGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromRgb(200, 215, 240), 1.0));
		radialGradientBrush.Freeze();
		return radialGradientBrush;
	}

	private void DrawMen(DrawingContext dc, bool top)
	{
		if (!Making || (_balls.Count == 0 && _men.Count == 0 && _splats.Count == 0))
		{
			return;
		}
		if (!top)
		{
			foreach (Splat splat in _splats)
			{
				DrawSplat(dc, splat);
			}
		}
		if (!top)
		{
			foreach (Snowman man in _men)
			{
				DrawSnowman(dc, man);
			}
		}
		foreach (Ball item in _balls.OrderBy(Depth))
		{
			if ((_held != null && (item == _held || Rests(item, _held))) == top)
			{
				if (item.On == null && item != _held && !item.Fly)
				{
					dc.DrawEllipse(ManShadow, null, new System.Windows.Point(item.X, item.Y + item.R * 0.85), item.R * 0.9, Math.Max(1.5, item.R * 0.12));
				}
				DrawBall(dc, new System.Windows.Point(item.X, item.Y), item.R, item.Spin);
			}
		}
		if (!top)
		{
			return;
		}
		Rect? rect = AskRect();
		if (rect.HasValue)
		{
			Rect valueOrDefault = rect.GetValueOrDefault();
			dc.DrawRoundedRectangle(Bubble, BubbleEdge, valueOrDefault, valueOrDefault.Height / 2.0, valueOrDefault.Height / 2.0);
			string text = "✕  " + Loc.T("Убрать");
			double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
			if (_askText == null || _askTextS != text || _askPpd != pixelsPerDip)
			{
				_askText = new FormattedText(text, CultureInfo.CurrentUICulture, System.Windows.FlowDirection.LeftToRight, new Typeface("Segoe UI"), 12.5, System.Windows.Media.Brushes.White, pixelsPerDip);
				_askTextS = text;
				_askPpd = pixelsPerDip;
			}
			FormattedText askText = _askText;
			dc.DrawText(askText, new System.Windows.Point(valueOrDefault.X + (valueOrDefault.Width - askText.Width) / 2.0, valueOrDefault.Y + (valueOrDefault.Height - askText.Height) / 2.0));
		}
	}

	private static System.Windows.Media.Pen TwigPen(double w)
	{
		return TwigPens.GetOrAdd((int)Math.Round(w * 10.0), delegate(int k)
		{
			System.Windows.Media.Pen pen = new System.Windows.Media.Pen(Twig, (double)k / 10.0);
			pen.StartLineCap = PenLineCap.Round;
			pen.EndLineCap = PenLineCap.Round;
			pen.Freeze();
			return pen;
		});
	}

	private static void DrawSplat(DrawingContext dc, Splat s)
	{
		double num = s.R * Math.Min(1.0, 0.6 + s.Age * 5.0);
		double num2 = -s.Side;
		dc.PushOpacity(Math.Clamp((7.0 - s.Age) / 2.5, 0.0, 1.0));
		dc.DrawEllipse(SplatFill, null, new System.Windows.Point(s.X, s.Y), num * ((num2 == 0.0) ? 0.95 : 0.75), num);
		bool flag = num2 == 0.0;
		if (flag)
		{
			num2 = 1.0;
		}
		for (int i = 0; i < (flag ? 14 : 7); i++)
		{
			double num3 = -1.35 + (double)i * 0.45;
			double num4 = num * (1.25 + 0.35 * (double)(i * 5 % 3));
			dc.DrawEllipse(SplatFill, null, new System.Windows.Point(s.X + num2 * Math.Cos(num3) * num4 * 0.85, s.Y + Math.Sin(num3) * num4), num * (0.13 + 0.05 * (double)(i % 3)), num * (0.13 + 0.05 * (double)(i % 3)));
		}
		double num5 = Math.Min(1.0, s.Age / 3.0) * num * 1.4;
		dc.DrawRoundedRectangle(SplatFill, null, new Rect(s.X + num2 * num * 0.22 - num * 0.09, s.Y, num * 0.18, num * 0.8 + num5), num * 0.09, num * 0.09);
		dc.DrawRoundedRectangle(SplatFill, null, new Rect(s.X + num2 * num * 0.5 - num * 0.07, s.Y, num * 0.14, num * 0.5 + num5 * 0.6), num * 0.07, num * 0.07);
		dc.Pop();
	}

	private static void DrawBall(DrawingContext dc, System.Windows.Point c, double r, double spin)
	{
		dc.DrawEllipse(BallFill, BallEdge, c, r, r);
		for (int i = 0; i < 3; i++)
		{
			double num = spin + (double)i * 2.1;
			double num2 = r * (0.45 + 0.12 * (double)i);
			dc.DrawEllipse(Speck, null, new System.Windows.Point(c.X + Math.Cos(num) * num2, c.Y + Math.Sin(num) * num2), r * 0.09, r * 0.07);
		}
	}

	private static void DrawSnowman(DrawingContext dc, Snowman m)
	{
		(System.Windows.Point, System.Windows.Point, System.Windows.Point) tuple = Parts(m);
		System.Windows.Point item = tuple.Item1;
		System.Windows.Point item2 = tuple.Item2;
		System.Windows.Point item3 = tuple.Item3;
		int num = ((!m.Left) ? 1 : (-1));
		dc.DrawEllipse(ManShadow, null, new System.Windows.Point(m.X, m.Base - m.R1 * 0.1), m.R1 * 1.05, Math.Max(2.0, m.R1 * 0.14));
		double num2 = 1.0 + Math.Sin(m.Pop * Math.PI) * 0.08;
		double angle = Math.Sin(m.Jig * Math.PI * 4.0) * 6.0 * m.Jig;
		dc.PushTransform(new RotateTransform(angle, m.X, m.Base));
		dc.PushTransform(new ScaleTransform(num2, 2.0 - num2, m.X, m.Base));
		System.Windows.Media.Pen pen = TwigPen(Math.Max(1.6, m.R2 * 0.09));
		for (int i = -1; i <= 1; i += 2)
		{
			System.Windows.Point point = new System.Windows.Point(item2.X + (double)i * m.R2 * 0.7, item2.Y - m.R2 * 0.05);
			System.Windows.Point point2 = new System.Windows.Point(item2.X + (double)i * m.R2 * 1.85, item2.Y - m.R2 * ((i == num) ? 0.95 : 0.55));
			dc.DrawLine(pen, point, point2);
			System.Windows.Point point3 = new System.Windows.Point(point.X + (point2.X - point.X) * 0.65, point.Y + (point2.Y - point.Y) * 0.65);
			dc.DrawLine(pen, point3, new System.Windows.Point(point3.X + (double)i * m.R2 * 0.25, point3.Y - m.R2 * 0.4));
			dc.DrawLine(pen, point2, new System.Windows.Point(point2.X + (double)i * m.R2 * 0.2, point2.Y + m.R2 * 0.12));
		}
		DrawBall(dc, item, m.R1, 0.6);
		DrawBall(dc, item2, m.R2, 2.2);
		double opacity = Math.Min(1.0, m.Pop * 1.5);
		dc.PushOpacity(opacity);
		for (int j = 0; j < 3; j++)
		{
			dc.DrawEllipse(Coal, null, new System.Windows.Point(item2.X + (double)num * m.R2 * 0.08, item2.Y - m.R2 * 0.42 + (double)j * m.R2 * 0.38), m.R2 * 0.085, m.R2 * 0.085);
		}
		dc.Pop();
		DrawBall(dc, item3, m.R3, 4.1);
		dc.PushOpacity(opacity);
		double r = m.R3;
		double num3 = item3.Y + r * 0.82;
		System.Windows.Media.Brush brush = Scarves[m.Scarf];
		dc.DrawRoundedRectangle(brush, null, new Rect(m.X - r * 0.95, num3 - r * 0.17, r * 1.9, r * 0.34), r * 0.15, r * 0.15);
		dc.PushTransform(new RotateTransform(-num * 12, m.X - (double)num * r * 0.35, num3));
		dc.DrawRoundedRectangle(brush, null, new Rect(m.X - (double)num * r * 0.35 - r * 0.16, num3, r * 0.32, r * 0.95), r * 0.12, r * 0.12);
		dc.Pop();
		dc.DrawEllipse(Coal, null, new System.Windows.Point(item3.X - r * 0.32 + (double)num * r * 0.1, item3.Y - r * 0.18), r * 0.11, r * 0.12);
		dc.DrawEllipse(Coal, null, new System.Windows.Point(item3.X + r * 0.32 + (double)num * r * 0.1, item3.Y - r * 0.18), r * 0.11, r * 0.12);
		for (int k = 0; k < 5; k++)
		{
			double num4 = Math.PI * (0.25 + 0.125 * (double)k);
			dc.DrawEllipse(Coal, null, new System.Windows.Point(item3.X + (double)num * r * 0.08 + Math.Cos(num4) * r * 0.5, item3.Y + r * 0.12 + Math.Sin(num4) * r * 0.38), r * 0.055, r * 0.055);
		}
		if (m.NoseG == null || m.GAt != item3 || m.GR != r || m.GDir != num)
		{
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				streamGeometryContext.BeginFigure(new System.Windows.Point(item3.X + (double)num * r * 0.05, item3.Y - r * 0.06), isFilled: true, isClosed: true);
				streamGeometryContext.LineTo(new System.Windows.Point(item3.X + (double)num * r * 1.0, item3.Y + r * 0.1), isStroked: true, isSmoothJoin: true);
				streamGeometryContext.LineTo(new System.Windows.Point(item3.X + (double)num * r * 0.05, item3.Y + r * 0.2), isStroked: true, isSmoothJoin: true);
			}
			streamGeometry.Freeze();
			double num5 = item3.Y - r * 0.6;
			double y = num5 - r * 0.95;
			StreamGeometry streamGeometry2 = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext2 = streamGeometry2.Open())
			{
				streamGeometryContext2.BeginFigure(new System.Windows.Point(item3.X - r * 0.78, num5), isFilled: true, isClosed: true);
				streamGeometryContext2.LineTo(new System.Windows.Point(item3.X - r * 0.55, y), isStroked: true, isSmoothJoin: true);
				streamGeometryContext2.LineTo(new System.Windows.Point(item3.X + r * 0.55, y), isStroked: true, isSmoothJoin: true);
				streamGeometryContext2.LineTo(new System.Windows.Point(item3.X + r * 0.78, num5), isStroked: true, isSmoothJoin: true);
			}
			streamGeometry2.Freeze();
			m.NoseG = streamGeometry;
			m.BucketG = streamGeometry2;
			m.GAt = item3;
			m.GR = r;
			m.GDir = num;
		}
		dc.DrawGeometry(Carrot, CarrotEdge, m.NoseG);
		dc.PushTransform(new RotateTransform(-num * 10, item3.X, item3.Y));
		if (m.Hat == 0)
		{
			double num6 = item3.Y - r * 0.6;
			double num7 = num6 - r * 0.95;
			dc.DrawGeometry(Bucket, BallEdge, m.BucketG);
			dc.DrawRoundedRectangle(BucketDark, null, new Rect(item3.X - r * 0.86, num6 - r * 0.06, r * 1.72, r * 0.16), r * 0.06, r * 0.06);
			dc.DrawRectangle(BucketDark, null, new Rect(item3.X - r * 0.5, num7 - r * 0.02, r * 1.0, r * 0.1));
		}
		else
		{
			dc.PushClip(new RectangleGeometry(new Rect(item3.X - r * 1.3, item3.Y - r * 2.2, r * 2.6, r * 1.7)));
			dc.DrawEllipse(HatRed, null, new System.Windows.Point(item3.X, item3.Y - r * 0.5), r * 0.9, r * 0.78);
			dc.Pop();
			dc.DrawRoundedRectangle(System.Windows.Media.Brushes.White, BallEdge, new Rect(item3.X - r * 0.96, item3.Y - r * 0.66, r * 1.92, r * 0.3), r * 0.14, r * 0.14);
			dc.DrawEllipse(System.Windows.Media.Brushes.White, BallEdge, new System.Windows.Point(item3.X, item3.Y - r * 1.33), r * 0.22, r * 0.22);
		}
		dc.Pop();
		dc.Pop();
		dc.Pop();
		dc.Pop();
	}
}
