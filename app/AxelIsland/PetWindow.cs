using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace AxelIsland;

public sealed class PetWindow : Window
{
	private enum St
	{
		Walk,
		Idle,
		Fall,
		Drag,
		Sleep,
		Flee,
		Crouch
	}

	private sealed class Plat
	{
		public IntPtr H;

		public double Y;

		public double L;

		public double R;

		public double Top;
	}

	private delegate bool EnumProc(IntPtr h, IntPtr l);

	private sealed class Dust : FrameworkElement
	{
		private readonly List<(double x, double y, double vx, double vy, double life, double size)> _p = new List<(double, double, double, double, double, double)>();

		private static readonly System.Windows.Media.Brush[] Shades = Enumerable.Range(0, 8).Select((Func<int, System.Windows.Media.Brush>)delegate(int i)
		{
			SolidColorBrush solidColorBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(i * 22), 225, 228, 238));
			solidColorBrush.Freeze();
			return solidColorBrush;
		}).ToArray();

		public bool Active => _p.Count > 0;

		public Dust()
		{
			base.IsHitTestVisible = false;
		}

		public void Puff(int n)
		{
			for (int i = 0; i < n; i++)
			{
				int num = ((i % 2 != 0) ? 1 : (-1));
				_p.Add((50.0 + (double)num * (8.0 + Rnd.NextDouble() * 12.0), 116.0, (double)num * (25.0 + Rnd.NextDouble() * 60.0), -12.0 - Rnd.NextDouble() * 38.0, 1.0, 3.0 + Rnd.NextDouble() * 3.0));
			}
			InvalidateVisual();
		}

		public void Step(double dt)
		{
			if (_p.Count == 0)
			{
				return;
			}
			for (int num = _p.Count - 1; num >= 0; num--)
			{
				(double, double, double, double, double, double) value = _p[num];
				value.Item1 += value.Item3 * dt;
				value.Item2 = Math.Min(117.0, value.Item2 + value.Item4 * dt);
				value.Item3 *= 1.0 - 2.5 * dt;
				value.Item5 -= dt * 2.1;
				if (value.Item5 <= 0.0)
				{
					_p.RemoveAt(num);
				}
				else
				{
					_p[num] = value;
				}
			}
			InvalidateVisual();
		}

		protected override void OnRender(DrawingContext dc)
		{
			foreach (var item in _p)
			{
				dc.DrawRectangle(Shades[Math.Clamp((int)(item.life * 8.0), 0, 7)], null, new Rect(item.x - item.size / 2.0, item.y - item.size, item.size, item.size));
			}
		}
	}

	private const double Px = 4.5;

	private static readonly double TripChance = ((Environment.GetEnvironmentVariable("AXELISLAND_PETTRIP") != null) ? 1.0 : 0.12);

	private static readonly bool Trace = Environment.GetEnvironmentVariable("AXELISLAND_PETTRIP") != null;

	private static readonly bool TraceUp = Environment.GetEnvironmentVariable("AXELISLAND_PETTRIP") == "up";

	private readonly CharacterControl _pet;

	private readonly ScaleTransform _squash = new ScaleTransform(1.0, 1.0);

	private readonly RotateTransform _tilt = new RotateTransform(0.0);

	private double _sq;

	private double _sqV;

	private double _ang;

	private readonly Dust _dust = new Dust();

	private Plat _leap;

	private bool _scared;

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(30L)
	};

	private readonly DispatcherTimer _scan = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(450L)
	};

	private static readonly Random Rnd = new Random();

	private IntPtr _hwnd;

	private double _x;

	private double _y;

	private double _vx;

	private double _vy;

	private double _dpi = 1.0;

	private St _st = St.Fall;

	private DateTime _until = DateTime.Now;

	private DateTime _lastMove = DateTime.Now;

	private DateTime _lastStep = DateTime.Now;

	private DateTime _lastFrame = DateTime.Now;

	private Plat _on;

	private Plat _hopTo;

	private Rect? _avoid;

	private const double Gravity = 1900.0;

	private List<Plat> _plats = new List<Plat>();

	private System.Windows.Point _cursor;

	private System.Windows.Point? _pressAt;

	private bool _hidden;

	private DateTime _fleeCalm;

	private DateTime _touched;

	private bool _tease;

	private readonly int _ownPid = Environment.ProcessId;

	private bool _wantHide;

	private bool _idle;

	private bool _cursorStale = true;

	private readonly List<RenderTargetBitmap> _film = new List<RenderTargetBitmap>();

	private int _filmN;

	private DateTime _traceAt;

	private Rectangle _box;

	private int _px = int.MinValue;

	private int _py;

	private long _raisedAt;

	private bool Away
	{
		get
		{
			if (_avoid.HasValue)
			{
				if (!Trace)
				{
					return Screen.AllScreens.Length > 1;
				}
				return true;
			}
			return false;
		}
	}

	private double Sk => VisualTreeHelper.GetDpi(this).DpiScaleX / _dpi;

	[DllImport("user32.dll")]
	private static extern bool EnumWindows(EnumProc cb, IntPtr l);

	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(IntPtr h);

	[DllImport("user32.dll")]
	private static extern bool IsIconic(IntPtr h);

	[DllImport("user32.dll")]
	private static extern bool IsZoomed(IntPtr h);

	[DllImport("user32.dll")]
	private static extern int GetWindowTextLength(IntPtr h);

	[DllImport("user32.dll")]
	private static extern IntPtr WindowFromPoint(Native.POINT p);

	[DllImport("user32.dll")]
	private static extern IntPtr GetAncestor(IntPtr h, uint flags);

	[DllImport("user32.dll")]
	private static extern short GetAsyncKeyState(int key);

	[DllImport("dwmapi.dll")]
	private static extern int DwmGetWindowAttribute(IntPtr h, int attr, out Native.RECT r, int size);

	[DllImport("dwmapi.dll")]
	private static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int v, int size);

	public PetWindow()
	{
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = null;
		base.Topmost = true;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.ResizeMode = ResizeMode.NoResize;
		base.Width = 100.0;
		base.Height = 120.0;
		base.Title = "Axel Island — питомец";
		string kind = ((Characters.Find(Settings.Current.Character) != null) ? Settings.Current.Character : "cat");
		_pet = new CharacterControl(4.5)
		{
			Kind = kind,
			ShowFeet = true,
			Cursor = System.Windows.Input.Cursors.Hand,
			VerticalAlignment = VerticalAlignment.Bottom,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center
		};
		Grid element = new Grid
		{
			Children = { (UIElement)_pet },
			RenderTransformOrigin = new System.Windows.Point(0.5, 1.0),
			RenderTransform = new TransformGroup
			{
				Children = 
				{
					(Transform)_squash,
					(Transform)_tilt
				}
			}
		};
		base.Content = new Grid
		{
			Children = 
			{
				(UIElement)_dust,
				(UIElement)element
			}
		};
		base.SourceInitialized += delegate
		{
			_hwnd = new WindowInteropHelper(this).Handle;
			long num2 = (long)Native.GetWindowLongPtr(_hwnd, -20);
			Native.SetWindowLongPtr(_hwnd, -20, new IntPtr(num2 | 0x80 | 0x8000000));
			_dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
			Rectangle pb = IslandWindow.IslandScreen.Bounds;
			Rect rect = (from a in Areas()
				orderby a.Contains(new System.Windows.Point((double)(pb.Left + 60) / _dpi, (double)(pb.Top + pb.Height / 2) / _dpi)) descending
				select a).First();
			_x = rect.Left + rect.Width * (0.25 + Rnd.NextDouble() * 0.5);
			_y = rect.Top + 120.0;
			_st = St.Fall;
			Scan();
			Place();
		};
		_t.Tick += delegate
		{
			Loop();
		};
		_scan.Tick += delegate
		{
			Scan();
		};
		base.Loaded += delegate
		{
			_t.Start();
			_scan.Start();
		};
		base.Closed += delegate
		{
			_t.Stop();
			_scan.Stop();
			DesktopSnowWindow.PetBox = null;
		};
		_pet.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
		{
			_tease = false;
			_pressAt = PointToScreen(e.GetPosition(this));
			_touched = DateTime.Now;
			_pet.CaptureMouse();
			e.Handled = true;
		};
		_pet.MouseRightButtonDown += delegate
		{
			_touched = DateTime.Now;
		};
		_pet.MouseMove += delegate(object s, System.Windows.Input.MouseEventArgs e)
		{
			if (_pressAt.HasValue && _st != St.Drag && (PointToScreen(e.GetPosition(this)) - _pressAt.Value).Length > 6.0)
			{
				_st = St.Drag;
				_hopTo = (_leap = null);
				_pet.Walking = false;
				_pet.Emote(Emotion.Surprise, 30.0);
			}
		};
		_pet.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
		{
			_pet.ReleaseMouseCapture();
			bool num = _st == St.Drag;
			_pressAt = null;
			if (num)
			{
				_st = St.Fall;
				_vy = 0.0;
				_vx = 0.0;
				_pet.Emote(Emotion.Surprise, 0.8);
			}
			else
			{
				_pet.EmoteRandom();
			}
			_lastMove = (_touched = DateTime.Now);
			e.Handled = true;
		};
		System.Windows.Controls.ContextMenu contextMenu = new System.Windows.Controls.ContextMenu();
		System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
		{
			Header = "Показать эмоцию"
		};
		menuItem.Click += delegate
		{
			_pet.EmoteRandom();
		};
		System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem
		{
			Header = "Сменить персонажа…"
		};
		menuItem2.Click += delegate
		{
			Hub.Island.OpenSettings("char");
		};
		System.Windows.Controls.MenuItem menuItem3 = new System.Windows.Controls.MenuItem
		{
			Header = "Убрать с экрана"
		};
		menuItem3.Click += delegate
		{
			Settings.Current.PetWalk = false;
			Settings.Save();
		};
		contextMenu.Items.Add(menuItem);
		contextMenu.Items.Add(menuItem2);
		System.Windows.Controls.MenuItem other = new System.Windows.Controls.MenuItem
		{
			Header = "На другой монитор"
		};
		other.Click += delegate
		{
			NextScreen();
		};
		contextMenu.Items.Add(other);
		contextMenu.Opened += delegate
		{
			other.Visibility = ((Areas().Count <= 1) ? Visibility.Collapsed : Visibility.Visible);
		};
		contextMenu.Items.Add(new Separator());
		contextMenu.Items.Add(menuItem3);
		_pet.ContextMenu = contextMenu;
		Settings.Changed += OnSettings;
	}

	private void OnSettings()
	{
		if (Characters.Find(Settings.Current.Character) != null)
		{
			_pet.Kind = Settings.Current.Character;
		}
	}

	public void SetHidden(bool hide)
	{
		_wantHide = hide;
		UpdateHidden();
	}

	public void SetIdle(bool on)
	{
		_idle = on;
		UpdateHidden();
	}

	private void UpdateHidden()
	{
		bool flag = _idle || (_avoid.HasValue ? (!Away) : _wantHide);
		if (_hidden != flag)
		{
			_hidden = flag;
			base.Visibility = (flag ? Visibility.Hidden : Visibility.Visible);
			if (flag)
			{
				DesktopSnowWindow.PetBox = null;
				_box = default(Rectangle);
			}
		}
	}

	public void Stop()
	{
		Settings.Changed -= OnSettings;
		Close();
	}

	private List<Rect> Areas()
	{
		if (Trace)
		{
			if (TraceUp)
			{
				return new List<Rect>
				{
					new Rect(0.0, 540.0, 1920.0, 492.0),
					new Rect(300.0, 0.0, 1300.0, 500.0)
				};
			}
			List<Rect> list = new List<Rect>
			{
				new Rect(0.0, 0.0, 960.0, 1032.0),
				new Rect(960.0, 0.0, 960.0, 1080.0)
			};
			if (_avoid.HasValue)
			{
				list.RemoveAt(0);
			}
			return list;
		}
		List<Screen> list2 = Screen.AllScreens.OrderByDescending((Screen s) => s.Primary).ToList();
		Rect? avoid = _avoid;
		if (avoid.HasValue)
		{
			Rect g = avoid.GetValueOrDefault();
			if (list2.Count > 1)
			{
				List<Screen> list3 = list2.Where((Screen s) => s.Bounds.Left != (int)g.Left || s.Bounds.Top != (int)g.Top).ToList();
				if (list3.Count > 0)
				{
					list2 = list3;
				}
			}
		}
		return list2.Select((Screen s) => new Rect((double)s.WorkingArea.Left / _dpi, (double)s.WorkingArea.Top / _dpi, (double)s.WorkingArea.Width / _dpi, (double)s.WorkingArea.Height / _dpi)).ToList();
	}

	private static Rect AreaAt(List<Rect> areas, double x, double y)
	{
		return areas.OrderBy(Dist).First();
		double Dist(Rect a)
		{
			return Math.Max(0.0, Math.Max(a.Left - x, x - a.Right)) + Math.Max(0.0, Math.Max(a.Top - y, y - a.Bottom));
		}
	}

	private Plat FloorAt(double x, double y)
	{
		List<Plat> source = _plats.Where((Plat p) => p.H == IntPtr.Zero).ToList();
		Rect a = AreaAt(source.Select((Plat f) => new Rect(new System.Windows.Point(f.L, f.Top), new System.Windows.Point(f.R, f.Y))).ToList(), x, y);
		return source.First((Plat f) => f.L == a.Left && f.Top == a.Top);
	}

	private Plat Neighbor(Plat p, int dir)
	{
		if (p.H == IntPtr.Zero)
		{
			return _plats.FirstOrDefault((Plat q) => q.H == IntPtr.Zero && !SameFloor(q, p) && Math.Abs((dir > 0) ? (q.L - p.R) : (p.L - q.R)) < 100.0);
		}
		return null;
	}

	private static bool SameFloor(Plat a, Plat b)
	{
		if (a.H == IntPtr.Zero && b.H == IntPtr.Zero && a.L == b.L)
		{
			return a.Top == b.Top;
		}
		return false;
	}

	private List<Plat> Stacked(Plat p)
	{
		if (p.H == IntPtr.Zero)
		{
			return _plats.Where((Plat q) => q.H == IntPtr.Zero && !SameFloor(q, p) && Math.Min(q.R, p.R) - Math.Max(q.L, p.L) > 200.0 && (q.Y < p.Top + 150.0 || q.Top > p.Y - 150.0)).ToList();
		}
		return new List<Plat>();
	}

	private void BeginLeap(Plat to)
	{
		_leap = to;
		_hopTo = null;
		_st = St.Crouch;
		_pet.Walking = false;
		double num = LeapX(to);
		if (Math.Abs(num - _x) > 5.0)
		{
			_pet.FacingLeft = num < _x;
		}
		_pet.Look(0.0);
		_vx = 0.0;
		_until = DateTime.Now.AddMilliseconds(320.0);
	}

	private double LeapX(Plat to)
	{
		double num = Math.Min(90.0, (to.R - to.L) / 3.0);
		return Math.Clamp(_x, to.L + num, to.R - num);
	}

	private void Leap()
	{
		Plat leap = _leap;
		_leap = null;
		if (leap == null)
		{
			_st = St.Idle;
			_until = DateTime.Now.AddSeconds(1.0);
			return;
		}
		double num = LeapX(leap) - _x;
		double num2 = Math.Min(_y, leap.Y) - 55.0 - Math.Min(260.0, Math.Abs(num) * 0.15);
		double num3 = Math.Sqrt(2.0 * (_y - num2) / 1900.0);
		double num4 = Math.Sqrt(2.0 * (leap.Y - num2) / 1900.0);
		_vy = -1900.0 * num3;
		_vx = num / (num3 + num4);
		_hopTo = leap;
		_on = null;
		_st = St.Fall;
		_scared = false;
		_sqV = 5.0;
		_dust.Puff(5);
	}

	private void Pose(double dt, double dragDx)
	{
		double num = ((_st == St.Crouch) ? (-0.26) : ((_st == St.Fall) ? Math.Min(0.24, Math.Abs(_vy) / 1500.0 * 0.26) : 0.0));
		double num2 = ((_st != St.Fall) ? ((_st == St.Drag) ? Math.Clamp((0.0 - dragDx) * 1.3, -24.0, 24.0) : 0.0) : ((_hopTo != null) ? (Math.Clamp(_vx * 0.03, -12.0, 12.0) * ((_vy < 0.0) ? 1.0 : (-0.6))) : (Math.Sin(DateTime.Now.TimeOfDay.TotalSeconds * 17.0) * Math.Min(7.0, _vy / 130.0))));
		int num3 = 4;
		double num4 = dt / (double)num3;
		for (int i = 0; i < num3; i++)
		{
			_sqV += ((num - _sq) * 420.0 - _sqV * 17.0) * num4;
			_sq += _sqV * num4;
		}
		_sq = Math.Clamp(_sq, -0.5, 0.32);
		_ang += (num2 - _ang) * Math.Min(1.0, dt * 13.0);
		if (_st != St.Crouch && _st != St.Fall && _st != St.Drag && Math.Abs(_sq) < 0.004 && Math.Abs(_sqV) < 0.04 && Math.Abs(_ang) < 0.1)
		{
			_sq = (_sqV = (_ang = 0.0));
		}
		if (_squash.ScaleY != 1.0 + _sq)
		{
			_squash.ScaleY = 1.0 + _sq;
			_squash.ScaleX = 1.0 - _sq * 0.75;
		}
		if (_tilt.Angle != _ang)
		{
			_tilt.Angle = _ang;
		}
		_dust.Step(dt);
		St st = _st;
		bool flag = (((uint)(st - 2) <= 1u || st == St.Crouch) ? true : false);
		int num5 = ((flag || _sq != 0.0 || _dust.Active) ? 15 : 30);
		if (_t.Interval.TotalMilliseconds != (double)num5)
		{
			_t.Interval = TimeSpan.FromMilliseconds(num5);
		}
	}

	private void Touch(double speed)
	{
		_sqV = 0.0 - Math.Min(11.0, 2.0 + speed / 130.0);
		if (speed > 250.0)
		{
			_dust.Puff((int)Math.Min(10.0, 3.0 + speed / 170.0));
		}
		_scared = false;
		_pet.Walking = false;
	}

	public void AvoidGame(Rectangle? bounds)
	{
		Rect? avoid;
		if (bounds.HasValue)
		{
			Rectangle valueOrDefault = bounds.GetValueOrDefault();
			avoid = new Rect(valueOrDefault.Left, valueOrDefault.Top, valueOrDefault.Width, valueOrDefault.Height);
		}
		else
		{
			avoid = null;
		}
		_avoid = avoid;
		UpdateHidden();
		if (_hwnd == IntPtr.Zero)
		{
			return;
		}
		Scan();
		Rect? avoid2 = _avoid;
		if (avoid2.HasValue)
		{
			Rect valueOrDefault2 = avoid2.GetValueOrDefault();
			if (new Rect(valueOrDefault2.Left / _dpi, valueOrDefault2.Top / _dpi, valueOrDefault2.Width / _dpi, valueOrDefault2.Height / _dpi).Contains(_x, _y - 20.0) && Areas().Count > 0 && !Areas().Any((Rect a) => a.Contains(_x, _y - 20.0)))
			{
				DropOn(AreaAt(Areas(), _x, _y));
			}
		}
	}

	private void NextScreen()
	{
		List<Rect> list = (from a in Areas()
			orderby a.Left, a.Top
			select a).ToList();
		int num = list.IndexOf(AreaAt(list, _x, _y - 20.0));
		Rect a2 = list[(num + 1) % list.Count];
		Plat plat = _plats.FirstOrDefault((Plat p) => p.H == IntPtr.Zero && p.L == a2.Left && p.Top == a2.Top);
		bool flag = plat != null;
		if (flag)
		{
			St st = _st;
			bool flag2 = (uint)(st - 2) <= 1u;
			flag = !flag2;
		}
		if (flag)
		{
			if (_st == St.Sleep)
			{
				_pet.Emote(Emotion.Surprise, 0.6);
			}
			BeginLeap(plat);
		}
		else
		{
			DropOn(a2);
		}
	}

	private void DropOn(Rect a)
	{
		_x = a.Left + a.Width * (0.25 + Rnd.NextDouble() * 0.5);
		_y = a.Top + 120.0;
		_vx = (_vy = 0.0);
		_hopTo = (_leap = null);
		Fall();
	}

	private void Scan()
	{
		List<Plat> list = new List<Plat>();
		List<Rect> areas = Areas();
		foreach (Rect item in areas)
		{
			list.Add(new Plat
			{
				H = IntPtr.Zero,
				Y = item.Bottom,
				L = item.Left,
				R = item.Right,
				Top = item.Top
			});
		}
		try
		{
			EnumWindows(delegate(IntPtr h, IntPtr l)
			{
				try
				{
					if (!IsWindowVisible(h) || IsIconic(h) || IsZoomed(h) || GetWindowTextLength(h) == 0)
					{
						return true;
					}
					if (((ulong)(nint)Native.GetWindowLongPtr(h, -20) & 0x80uL) != 0L)
					{
						return true;
					}
					Native.GetWindowThreadProcessId(h, out var pid);
					if (pid == _ownPid)
					{
						return true;
					}
					if (DwmGetWindowAttribute(h, 14, out int v, 4) == 0 && v != 0)
					{
						return true;
					}
					if (DwmGetWindowAttribute(h, 9, out Native.RECT r, Marshal.SizeOf<Native.RECT>()) != 0)
					{
						Native.GetWindowRect(h, out r);
					}
					double top = (double)r.Top / _dpi;
					double num = (double)r.Left / _dpi;
					double num2 = (double)r.Right / _dpi;
					double num3 = (double)r.Bottom / _dpi;
					if (num2 - num < 160.0 || num3 - top < 80.0)
					{
						return true;
					}
					double mid = (num + num2) / 2.0;
					Rect rect = areas.FirstOrDefault((Rect a) => mid >= a.Left && mid <= a.Right && top >= a.Top && top <= a.Bottom);
					if (rect.Width < 1.0 || top < rect.Top + 110.0 || top > rect.Bottom - 40.0)
					{
						return true;
					}
					list.Add(new Plat
					{
						H = h,
						Y = top,
						L = Math.Max(num, rect.Left),
						R = Math.Min(num2, rect.Right)
					});
				}
				catch
				{
				}
				return true;
			}, IntPtr.Zero);
		}
		catch
		{
		}
		_plats = list;
		if (_on != null && _on.H != IntPtr.Zero && (_st == St.Walk || _st == St.Idle || _st == St.Sleep || _st == St.Flee))
		{
			Plat plat = _plats.FirstOrDefault((Plat x) => x.H == _on.H);
			if (plat == null || _x < plat.L + 4.0 || _x > plat.R - 4.0 || !VisibleAt(plat, _x))
			{
				Fall();
			}
			else
			{
				_on = plat;
				_y = plat.Y;
			}
		}
		else if (_on != null && _on.H == IntPtr.Zero && _st != St.Drag && _st != St.Fall)
		{
			Plat plat2 = FloorAt(_x, _y - 20.0);
			if (_x < plat2.L - 60.0 || _x > plat2.R + 60.0 || !_plats.Any((Plat x) => SameFloor(x, _on)))
			{
				DropOn(new Rect(new System.Windows.Point(plat2.L, plat2.Top), new System.Windows.Point(plat2.R, plat2.Y)));
			}
			else if (Math.Abs(plat2.Y - _on.Y) > 1.0 && plat2.L == _on.L && plat2.Top == _on.Top)
			{
				_on = plat2;
				_y = plat2.Y;
			}
			else if (plat2.L == _on.L && plat2.Top == _on.Top)
			{
				_on = plat2;
			}
		}
		if (_leap != null)
		{
			_leap = _plats.FirstOrDefault((Plat x) => SameFloor(x, _leap));
		}
		if (_hopTo != null)
		{
			_hopTo = _plats.FirstOrDefault((Plat x) => x.H == IntPtr.Zero && x.L == _hopTo.L && x.Top == _hopTo.Top);
		}
	}

	private bool VisibleAt(Plat p, double x)
	{
		if (p.H == IntPtr.Zero)
		{
			return true;
		}
		Native.POINT p2 = default(Native.POINT);
		p2.X = (int)(x * _dpi);
		p2.Y = (int)((p.Y + 4.0) * _dpi);
		return GetAncestor(WindowFromPoint(p2), 2u) == p.H;
	}

	private void Fall()
	{
		_st = St.Fall;
		_on = null;
		_pet.Walking = false;
	}

	private void Loop()
	{
		if (_hidden)
		{
			_cursorStale = true;
			return;
		}
		DateTime now = DateTime.Now;
		double totalSeconds = (now - _lastFrame).TotalSeconds;
		double num = Math.Clamp(totalSeconds, 0.005, 0.06);
		_lastFrame = now;
		if (!Native.GetCursorPos(out var p2))
		{
			return;
		}
		System.Windows.Point point = new System.Windows.Point((double)p2.X / _dpi, (double)p2.Y / _dpi);
		if ((point - _cursor).Length > 3.0)
		{
			_lastMove = now;
		}
		System.Windows.Point cursor = _cursor;
		_cursor = point;
		bool cursorStale = _cursorStale;
		_cursorStale = false;
		switch (_st)
		{
		case St.Drag:
			if (Native.GetAsyncKeyState(1) >= 0 && !_pet.IsMouseCaptured)
			{
				_pressAt = null;
				_st = St.Fall;
				_vx = (_vy = 0.0);
				_lastMove = (_touched = now);
			}
			else
			{
				_x = point.X;
				_y = point.Y + base.Height * 0.55;
			}
			break;
		case St.Fall:
		{
			double prevY = _y;
			_vy = Math.Min(_vy + 1900.0 * num, (_hopTo != null) ? 3500 : 1500);
			_pet.Walking = true;
			if ((now - _lastStep).TotalMilliseconds > 75.0)
			{
				_pet.Step();
				_lastStep = now;
			}
			if (!_scared && _hopTo == null && _vy > 420.0)
			{
				_scared = true;
				_pet.Emote(Emotion.Surprise, 1.2);
			}
			_y += _vy * num;
			Plat plat5 = FloorAt(_x, prevY - 20.0);
			_x += _vx * num;
			if (_hopTo == null)
			{
				_x = Math.Clamp(_x, plat5.L + 20.0, plat5.R - 20.0);
			}
			Plat plat6 = (from p in _plats
				where (_hopTo == null || (_vy > 0.0 && SameFloor(p, _hopTo))) && prevY <= p.Y + 1.0 && _y >= p.Y && _x > p.L + 6.0 && _x < p.R - 6.0 && VisibleAt(p, _x)
				orderby p.Y
				select p).FirstOrDefault();
			if (plat6 != null)
			{
				_y = plat6.Y;
				Touch(_vy);
				_vy = 0.0;
				_on = plat6;
				if (_hopTo != null && Rnd.NextDouble() < 0.6)
				{
					_pet.Emote(Emotion.Happy, 1.4);
				}
				if (_hopTo != null)
				{
					_hopTo = null;
					_tease = false;
					_vx = 0.0;
					_st = St.Idle;
					_until = now.AddSeconds(0.7 + Rnd.NextDouble());
				}
				else
				{
					_vx = 0.0;
					_st = St.Idle;
					_until = now.AddSeconds(0.6 + Rnd.NextDouble());
					Tease();
				}
			}
			else if (_vy > 0.0 && _y > (_hopTo ?? plat5).Y + 4.0)
			{
				Plat plat7 = _hopTo ?? plat5;
				Touch(_vy);
				_x = Math.Clamp(_x, plat7.L + 12.0, plat7.R - 12.0);
				_y = plat7.Y;
				_on = plat7;
				_hopTo = null;
				_tease = false;
				_st = St.Idle;
				_vy = (_vx = 0.0);
				_until = now.AddSeconds(0.8);
			}
			break;
		}
		case St.Walk:
		case St.Flee:
		{
			_x += _vx * num;
			Plat plat = _on ?? FloorAt(_x, _y - 20.0);
			int num2 = ((!(_vx < 0.0)) ? 1 : (-1));
			Plat plat2 = ((plat.H == IntPtr.Zero && ((num2 > 0) ? (_x > plat.R - 8.0) : (_x < plat.L + 8.0))) ? Neighbor(plat, num2) : null);
			if (plat2 != null)
			{
				if (Math.Abs(plat2.Y - plat.Y) > 2.0)
				{
					_x = Math.Clamp(_x, plat.L + 8.0, plat.R - 8.0);
					BeginLeap(plat2);
					break;
				}
				if (_x > plat2.L + 8.0 && _x < plat2.R - 8.0)
				{
					_on = plat2;
				}
			}
			else if (_x < plat.L + 8.0 || _x > plat.R - 8.0)
			{
				if (plat.H != IntPtr.Zero)
				{
					_vx *= 0.6;
					Fall();
					break;
				}
				_vx = 0.0 - _vx;
				_x = Math.Clamp(_x, plat.L + 8.0, plat.R - 8.0);
			}
			if ((now - _lastStep).TotalMilliseconds > (double)((_st == St.Flee) ? 70 : 130))
			{
				_pet.Step();
				_lastStep = now;
			}
			if (now > _until)
			{
				_st = St.Idle;
				_pet.Walking = false;
				_until = now.AddSeconds(1.5 + Rnd.NextDouble() * 3.0);
				Tease();
			}
			break;
		}
		case St.Crouch:
			if (now > _until)
			{
				Leap();
			}
			break;
		case St.Idle:
		{
			if (!(now > _until))
			{
				break;
			}
			double num3 = Rnd.NextDouble();
			Plat plat3 = ((_on != null) ? Neighbor(_on, -1) : null);
			Plat plat4 = ((_on != null) ? Neighbor(_on, 1) : null);
			if ((now - _lastMove).TotalSeconds > 60.0)
			{
				_st = St.Sleep;
				_pet.Emote(Emotion.Sleep, 9999.0);
				break;
			}
			if (_on != null)
			{
				List<Plat> list = Stacked(_on);
				if (list != null && list.Count > 0 && Rnd.NextDouble() < TripChance)
				{
					BeginLeap(list[Rnd.Next(list.Count)]);
					break;
				}
			}
			if ((plat3 != null || plat4 != null) && Rnd.NextDouble() < TripChance)
			{
				int num4 = ((plat3 == null) ? 1 : ((plat4 == null) ? (-1) : ((Rnd.Next(2) != 0) ? 1 : (-1))));
				double num5 = ((num4 > 0) ? (_on.R - _x) : (_x - _on.L)) + 150.0 + Rnd.NextDouble() * 300.0;
				_st = St.Walk;
				_vx = num4 * 95;
				_pet.Walking = true;
				_until = now.AddSeconds(num5 / 95.0);
				break;
			}
			if (num3 < 0.65)
			{
				_st = St.Walk;
				_vx = (double)((Rnd.Next(2) != 0) ? 1 : (-1)) * (38.0 + Rnd.NextDouble() * 22.0);
				_pet.Walking = true;
				_until = now.AddSeconds(2.0 + Rnd.NextDouble() * 5.0);
				break;
			}
			if (num3 < 0.85)
			{
				_pet.Emote((new Emotion[3]
				{
					Emotion.Happy,
					Emotion.Love,
					Emotion.Cool
				})[Rnd.Next(3)], 1.8);
			}
			_until = now.AddSeconds(2.0 + Rnd.NextDouble() * 3.0);
			break;
		}
		case St.Sleep:
			if ((now - _lastMove).TotalSeconds < 0.5 && Near(point, 220.0))
			{
				_pet.Emote(Emotion.Surprise, 1.2);
				_st = St.Idle;
				_until = now.AddSeconds(1.2);
			}
			break;
		}
		bool flag = Settings.Current.PetFlee;
		if (flag)
		{
			St st = _st;
			bool flag2 = (uint)st <= 1u;
			flag = flag2;
		}
		if (flag && _on != null && now > _fleeCalm && (now - _touched).TotalSeconds > 4.0 && !cursorStale && totalSeconds < 0.1 && !_pressAt.HasValue && !_pet.ContextMenu.IsOpen && Near(point, 95.0) && !Pressed())
		{
			Vector vector = (point - cursor) / Math.Max(0.005, totalSeconds);
			Vector vector2 = new System.Windows.Point(_x, _y - 40.0) - point;
			if (vector.Length > 380.0 * Sk && vector.X * vector2.X + vector.Y * vector2.Y > 0.0)
			{
				Flee(point, now);
			}
		}
		if (Math.Abs(_vx) > 1.0 && _st != St.Drag)
		{
			_pet.FacingLeft = _vx < 0.0;
		}
		Pose(num, point.X - cursor.X);
		Place();
		if (Trace)
		{
			Film();
		}
	}

	private static bool Pressed()
	{
		if (GetAsyncKeyState(1) >= 0)
		{
			return GetAsyncKeyState(2) < 0;
		}
		return true;
	}

	private void Flee(System.Windows.Point cur, DateTime now)
	{
		Plat on = _on;
		int num = ((_x >= cur.X) ? 1 : (-1));
		double num2 = ((num > 0) ? (on.R - _x) : (_x - on.L));
		bool flag = on.H == IntPtr.Zero && Neighbor(on, num) == null && num2 < 200.0;
		if (flag)
		{
			num = -num;
		}
		_fleeCalm = now.AddSeconds(1.6 + Rnd.NextDouble() * 0.6);
		_tease = Rnd.NextDouble() < 0.35;
		_pet.Emote((Rnd.NextDouble() < 0.15) ? Emotion.Angry : Emotion.Surprise, 0.9);
		double num3 = Rnd.NextDouble();
		if (!flag && num3 < 0.18)
		{
			_st = St.Fall;
			_on = null;
			_scared = true;
			_vx = 0.0;
			_vy = -560.0;
			_sqV = 5.0;
			_dust.Puff(4);
			_pet.Walking = false;
		}
		else if (flag || num3 < 0.55)
		{
			_st = St.Fall;
			_on = null;
			_scared = true;
			_vx = num * (flag ? 330 : 250);
			_vy = -500.0;
			_sqV = 5.0;
			_dust.Puff(5);
			_pet.Walking = false;
		}
		else
		{
			_st = St.Flee;
			_vx = num * 230;
			_pet.Walking = true;
			_until = now.AddSeconds(0.8);
		}
	}

	private void Tease()
	{
		if (_tease)
		{
			_tease = false;
			_pet.Emote((Rnd.Next(2) == 0) ? Emotion.Cool : Emotion.Happy, 1.4);
		}
	}

	private bool Near(System.Windows.Point c, double dist)
	{
		double sk = Sk;
		if (Math.Abs(c.X - _x) < dist * sk && c.Y > _y - base.Height * sk - 30.0 * sk)
		{
			return c.Y < _y + 40.0 * sk;
		}
		return false;
	}

	private void Film()
	{
		bool flag = _film.Count >= 40;
		if (!flag)
		{
			St st = _st;
			bool flag2 = ((st == St.Fall || st == St.Crouch) ? true : false);
			flag = !flag2 && _sq == 0.0 && !_dust.Active;
		}
		if (flag || ++_filmN % 4 != 0)
		{
			return;
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(100, 120, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render((Visual)base.Content);
		_film.Add(renderTargetBitmap);
		if (_film.Count < 40)
		{
			return;
		}
		DrawingVisual drawingVisual = new DrawingVisual();
		using (DrawingContext drawingContext = drawingVisual.RenderOpen())
		{
			drawingContext.DrawRectangle(System.Windows.Media.Brushes.DimGray, null, new Rect(0.0, 0.0, 1000.0, 480.0));
			for (int i = 0; i < 40; i++)
			{
				drawingContext.DrawImage(_film[i], new Rect(i % 10 * 100, i / 10 * 120, 100.0, 120.0));
			}
		}
		RenderTargetBitmap renderTargetBitmap2 = new RenderTargetBitmap(1000, 480, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap2.Render(drawingVisual);
		PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
		pngBitmapEncoder.Frames.Add(BitmapFrame.Create(renderTargetBitmap2));
		using FileStream stream = File.Create(Path.Combine(Path.GetTempPath(), "axelisland_petfilm.png"));
		pngBitmapEncoder.Save(stream);
	}

	private void Place()
	{
		if (_hwnd == IntPtr.Zero)
		{
			return;
		}
		if (Trace && (DateTime.Now - _traceAt).TotalMilliseconds > 400.0)
		{
			_traceAt = DateTime.Now;
			try
			{
				File.AppendAllText(Path.Combine(Path.GetTempPath(), "axelisland_pet.txt"), $"{DateTime.Now:HH:mm:ss.f} {_st} x={_x:0} y={_y:0} on={_on?.L:0}..{_on?.R:0}\r\n");
			}
			catch
			{
			}
		}
		double dpiScaleX = VisualTreeHelper.GetDpi(this).DpiScaleX;
		int num = (int)Math.Round(_x * _dpi - base.Width / 2.0 * dpiScaleX);
		int num2 = (int)Math.Round(_y * _dpi - base.Height * dpiScaleX);
		bool flag = Environment.TickCount64 - _raisedAt > 1500 && !GameGuard.Busy(_hwnd);
		if (num != _px || num2 != _py || flag)
		{
			Native.SetWindowPos(_hwnd, Native.HWND_TOPMOST, num, num2, 0, 0, 0x11u | ((!flag) ? 4u : 0u));
			_px = num;
			_py = num2;
			if (flag)
			{
				_raisedAt = Environment.TickCount64;
			}
		}
		int num3 = (int)(base.Width * dpiScaleX);
		int height = (int)(base.Height * dpiScaleX);
		if (!_hidden && (_box.X != num || _box.Y != num2 || _box.Width != num3))
		{
			_box = new Rectangle(num, num2, num3, height);
			DesktopSnowWindow.PetBox = _box;
		}
	}
}
