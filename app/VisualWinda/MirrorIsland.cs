using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class MirrorIsland : Window
{
	private struct PT
	{
		public int X;

		public int Y;
	}

	private static readonly List<MirrorIsland> All = new List<MirrorIsland>();

	private static DispatcherTimer _tick;

	private static bool _started;

	private static int _ticks;

	private static string _lastBorrowed;

	private readonly string _device;

	private readonly System.Drawing.Rectangle _bounds;

	private IntPtr _mon;

	private IntPtr _hwnd;

	private bool _shown;

	private bool _dirty = true;

	private bool _gameLook;

	private bool _hover;

	private bool _created;

	private bool? _lite;

	private bool? _edge;

	private bool? _capture;

	private double _scale = -1.0;

	private readonly Grid _root = new Grid
	{
		Opacity = 0.0
	};

	private readonly ScaleTransform _scaleT = new ScaleTransform(1.0, 1.0);

	private readonly Border _pill = new Border
	{
		Height = 36.0,
		MinWidth = 196.0,
		CornerRadius = new CornerRadius(18.0),
		BorderThickness = new Thickness(1.0),
		Cursor = System.Windows.Input.Cursors.Hand,
		Margin = new Thickness(16.0, 8.0, 16.0, 20.0)
	};

	private readonly StackPanel _left = new StackPanel
	{
		Orientation = System.Windows.Controls.Orientation.Horizontal,
		HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
		VerticalAlignment = VerticalAlignment.Center
	};

	private readonly Grid _right = new Grid
	{
		HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
		VerticalAlignment = VerticalAlignment.Center
	};

	private readonly EyesControl _eyes = new EyesControl(9.0, 11.0)
	{
		VerticalAlignment = VerticalAlignment.Center
	};

	private readonly Border _art = new Border
	{
		Width = 20.0,
		Height = 20.0,
		CornerRadius = new CornerRadius(6.0),
		Margin = new Thickness(7.0, 0.0, 0.0, 0.0),
		Visibility = Visibility.Collapsed
	};

	private readonly TextBlock _glyph = new TextBlock
	{
		FontSize = 13.0,
		Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
		VerticalAlignment = VerticalAlignment.Center,
		Visibility = Visibility.Collapsed
	};

	private readonly Ellipse _rec = new Ellipse
	{
		Width = 10.0,
		Height = 10.0,
		Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(byte.MaxValue, 69, 58)),
		Margin = new Thickness(9.0, 0.0, 0.0, 0.0),
		VerticalAlignment = VerticalAlignment.Center,
		Visibility = Visibility.Collapsed
	};

	private readonly TextBlock _text = new TextBlock
	{
		FontSize = 13.0,
		FontWeight = FontWeights.SemiBold,
		MaxWidth = 400.0,
		TextTrimming = TextTrimming.CharacterEllipsis,
		HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
		VerticalAlignment = VerticalAlignment.Center
	};

	private readonly StackPanel _weather = new StackPanel
	{
		Orientation = System.Windows.Controls.Orientation.Horizontal,
		VerticalAlignment = VerticalAlignment.Center,
		Visibility = Visibility.Collapsed
	};

	private readonly WeatherIcon _weatherIcon = new WeatherIcon
	{
		Width = 17.0,
		Height = 17.0
	};

	private readonly TextBlock _temp = new TextBlock
	{
		FontSize = 12.5,
		FontWeight = FontWeights.SemiBold,
		Margin = new Thickness(4.0, 0.0, 0.0, 0.0),
		VerticalAlignment = VerticalAlignment.Center
	};

	private readonly RingProgress _ring = new RingProgress
	{
		Width = 17.0,
		Height = 17.0,
		Thickness = 2.6,
		RingBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(byte.MaxValue, 159, 10)),
		Track = new SolidColorBrush(System.Windows.Media.Color.FromArgb(51, byte.MaxValue, 159, 10)),
		Visibility = Visibility.Collapsed
	};

	private const long WS_EX_NOACTIVATE = 134217728L;

	private const long WS_EX_TRANSPARENT = 32L;

	private const uint SWP_NOSIZE = 1u;

	private const uint SWP_NOMOVE = 2u;

	private const uint SWP_NOZORDER = 4u;

	private const uint SWP_NOACTIVATE = 16u;

	public static void Start()
	{
		if (!_started && Hub.Island != null)
		{
			_started = true;
			Settings.Changed += Sync;
			ScreenGuard.Settled += Sync;
			Perf.LiteChanged += delegate
			{
				System.Windows.Application.Current?.Dispatcher.BeginInvoke(new Action(Sync));
			};
			Hub.Island.MirrorRefresh += Refresh;
			Sync();
		}
	}

	private static List<Screen> Wanted()
	{
		List<Screen> list = new List<Screen>();
		string text = Settings.Current.MirrorScreens ?? "";
		if (text == "" || StartGuard.SafeMode || App.TestMode)
		{
			return list;
		}
		Screen[] array = (from x in Screen.AllScreens
			orderby x.Bounds.X, x.Bounds.Y
			select x).ToArray();
		if (array.Length < 2)
		{
			return list;
		}
		string home = IslandWindow.IslandScreen.DeviceName;
		int result;
		if (text == "all")
		{
			list.AddRange(array.Where((Screen x) => x.DeviceName != home));
		}
		else if (int.TryParse(text, out result) && result >= 1 && result <= array.Length && array[result - 1].DeviceName != home)
		{
			list.Add(array[result - 1]);
		}
		return list;
	}

	private static void Sync()
	{
		Dispatcher dispatcher = System.Windows.Application.Current?.Dispatcher;
		if (dispatcher != null && !dispatcher.CheckAccess())
		{
			dispatcher.BeginInvoke(new Action(Sync));
			return;
		}
		try
		{
			List<Screen> list = Wanted();
			MirrorIsland[] array = All.ToArray();
			foreach (MirrorIsland i in array)
			{
				if (!list.Any((Screen w) => w.DeviceName == i._device && w.Bounds == i._bounds))
				{
					All.Remove(i);
					i.Close();
				}
			}
			foreach (Screen w2 in list)
			{
				if (!All.Any((MirrorIsland m) => m._device == w2.DeviceName))
				{
					All.Add(new MirrorIsland(w2));
				}
			}
			foreach (MirrorIsland item in All)
			{
				item.ApplyLook();
			}
			if (All.Count == 0)
			{
				_tick?.Stop();
				return;
			}
			if (_tick == null)
			{
				_tick = new DispatcherTimer
				{
					Interval = TimeSpan.FromMilliseconds(250L)
				};
				_tick.Tick += delegate
				{
					Tick();
				};
			}
			_tick.Start();
			Tick();
			Refresh();
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private static void Refresh()
	{
		if (All.Count == 0 || Hub.Island == null)
		{
			return;
		}
		if (_lastBorrowed != IslandWindow.BorrowedScreen)
		{
			_lastBorrowed = IslandWindow.BorrowedScreen;
			Tick();
		}
		MirrorPillState mirrorPillState = null;
		foreach (MirrorIsland item in All)
		{
			if (!item._shown)
			{
				item._dirty = true;
				continue;
			}
			if (mirrorPillState == null)
			{
				mirrorPillState = Hub.Island.MirrorState();
			}
			item.Fill(mirrorPillState);
		}
	}

	private static void Tick()
	{
		if (Hub.Island == null)
		{
			return;
		}
		_ticks++;
		bool flag = false;
		MirrorIsland[] array = All.ToArray();
		foreach (MirrorIsland mirrorIsland in array)
		{
			try
			{
				mirrorIsland.Update();
			}
			catch (Exception ex)
			{
				Log.Write(ex);
			}
			flag |= mirrorIsland._gameLook && mirrorIsland._shown;
		}
		Settings current = Settings.Current;
		int num = ((flag | (current.HideInBrowser && current.BrowserHideNear)) ? 100 : (Perf.Eco ? 500 : 250));
		if (_tick != null && _tick.Interval.TotalMilliseconds != (double)num)
		{
			_tick.Interval = TimeSpan.FromMilliseconds(num);
		}
	}

	private MirrorIsland(Screen scr)
	{
		_device = scr.DeviceName;
		_bounds = scr.Bounds;
		_mon = FindMonitor();
		base.Title = "Visual Winda";
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = System.Windows.Media.Brushes.Transparent;
		base.Topmost = false;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.ResizeMode = ResizeMode.NoResize;
		base.Focusable = false;
		base.SizeToContent = SizeToContent.WidthAndHeight;
		base.WindowStartupLocation = WindowStartupLocation.Manual;
		base.Left = -10000.0;
		base.Top = -10000.0;
		SetResourceReference(System.Windows.Controls.Control.FontFamilyProperty, "UiFont");
		_pill.SetResourceReference(Border.BackgroundProperty, "GlassBrush");
		_pill.SetResourceReference(Border.BorderBrushProperty, "GlassBorderBrush");
		_glyph.SetResourceReference(TextBlock.FontFamilyProperty, "IconFont");
		_glyph.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		_text.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		_temp.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		_left.Children.Add(_eyes);
		_left.Children.Add(_art);
		_left.Children.Add(_glyph);
		_left.Children.Add(_rec);
		_weather.Children.Add(_weatherIcon);
		_weather.Children.Add(_temp);
		_right.Children.Add(_weather);
		_right.Children.Add(_ring);
		_pill.Child = new Grid
		{
			Margin = new Thickness(13.0, 0.0, 13.0, 0.0),
			Children = 
			{
				(UIElement)_left,
				(UIElement)_text,
				(UIElement)_right
			}
		};
		_root.Children.Add(_pill);
		_root.LayoutTransform = _scaleT;
		base.Content = _root;
		_pill.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
		{
			if (!_gameLook)
			{
				e.Handled = true;
				double fx = ((_pill.ActualWidth > 0.0) ? (e.GetPosition(_pill).X / _pill.ActualWidth) : 0.5);
				Hub.Island?.OpenOnScreen(_device, fx);
			}
		};
		_pill.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e)
		{
			e.Handled = true;
			if (!_gameLook)
			{
				ShowMenu();
			}
		};
		_pill.MouseEnter += delegate
		{
			_hover = true;
			UpdateOpacity();
		};
		_pill.MouseLeave += delegate
		{
			_hover = false;
			UpdateOpacity();
		};
		base.SourceInitialized += delegate
		{
			_hwnd = new WindowInteropHelper(this).Handle;
			long num = (long)Native.GetWindowLongPtr(_hwnd, -20);
			num = (num | 0x80 | 0x8000000) & -262145;
			Native.SetWindowLongPtr(_hwnd, -20, new IntPtr(num));
			_capture = null;
			ApplyLook();
			Place();
		};
		base.DpiChanged += delegate
		{
			base.Dispatcher.BeginInvoke(new Action(Place));
		};
		base.SizeChanged += delegate
		{
			Place();
		};
	}

	private void ApplyLook()
	{
		Settings current = Settings.Current;
		double num = Math.Clamp(current.Scale, 0.6, 2.0);
		if (num != _scale)
		{
			_scale = num;
			ScaleTransform scaleT = _scaleT;
			double scaleX = (_scaleT.ScaleY = num);
			scaleT.ScaleX = scaleX;
		}
		if (_lite != Perf.Lite)
		{
			_lite = Perf.Lite;
			_pill.Effect = (Perf.Lite ? null : new DropShadowEffect
			{
				BlurRadius = 18.0,
				ShadowDepth = 4.0,
				Direction = 270.0,
				Opacity = 0.4,
				Color = Colors.Black,
				RenderingBias = RenderingBias.Performance
			});
		}
		if (_edge != current.EdgeStyle)
		{
			_edge = current.EdgeStyle;
			_pill.Margin = new Thickness(16.0, (!current.EdgeStyle) ? 8 : 0, 16.0, 20.0);
			_pill.CornerRadius = (current.EdgeStyle ? new CornerRadius(0.0, 0.0, 18.0, 18.0) : new CornerRadius(18.0));
		}
		if (_hwnd != IntPtr.Zero && _capture != current.HideFromCapture)
		{
			bool valueOrDefault = _capture.GetValueOrDefault();
			_capture = current.HideFromCapture;
			if (current.HideFromCapture || valueOrDefault)
			{
				Native.SetWindowDisplayAffinity(_hwnd, current.HideFromCapture ? 17u : 0u);
			}
		}
		if (_shown)
		{
			UpdateOpacity();
			Place();
		}
	}

	private void Place()
	{
		if (_hwnd != IntPtr.Zero && Native.GetWindowRect(_hwnd, out var r))
		{
			int num = r.Right - r.Left;
			double num2 = MonitorScale();
			double num3 = Math.Max(0.0, (double)_bounds.Width / 2.0 - 230.0 * _scale * num2);
			int num4 = (int)Math.Round(Math.Clamp((double)_bounds.Left + (double)_bounds.Width / 2.0 + Math.Clamp(Settings.Current.IslandPosX, -1.0, 1.0) * num3 - (double)num / 2.0, _bounds.Left, Math.Max(_bounds.Left, _bounds.Right - num)));
			int top = _bounds.Top;
			if (r.Left != num4 || r.Top != top)
			{
				Native.SetWindowPos(_hwnd, IntPtr.Zero, num4, top, 0, 0, 21u);
			}
		}
	}

	private IntPtr FindMonitor()
	{
		PT pt = default(PT);
		pt.X = _bounds.Left + _bounds.Width / 2;
		pt.Y = _bounds.Top + _bounds.Height / 2;
		return MonitorFromPoint(pt, 2u);
	}

	private double MonitorScale()
	{
		try
		{
			if (GetDpiForMonitor(_mon, 0, out var x, out var _) == 0 && x != 0)
			{
				return (double)x / 96.0;
			}
		}
		catch
		{
		}
		return VisualTreeHelper.GetDpi(this).DpiScaleX;
	}

	private System.Drawing.Rectangle PillRect()
	{
		if (_hwnd != IntPtr.Zero && Native.GetWindowRect(_hwnd, out var r) && r.Left > -5000)
		{
			return System.Drawing.Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
		}
		double num = MonitorScale();
		int num2 = (int)(240.0 * num * _scale);
		int height = (int)(60.0 * num * _scale);
		return new System.Drawing.Rectangle(_bounds.Left + _bounds.Width / 2 - num2 / 2, _bounds.Top, num2, height);
	}

	private void Update()
	{
		IslandWindow island = Hub.Island;
		if (island == null)
		{
			return;
		}
		Settings current = Settings.Current;
		_mon = FindMonitor();
		System.Drawing.Rectangle pill = PillRect();
		Native.GetCursorPos(out var p);
		double num = MonitorScale();
		bool cursorNear = false;
		if (current.HideInBrowser && current.BrowserHideNear)
		{
			double num2 = (double)(_shown ? 160 : 300) * num;
			double num3 = (double)(_shown ? 45 : 120) * num;
			cursorNear = p.Y >= _bounds.Top && (double)p.Y < (double)pill.Bottom + num3 && (double)p.X > (double)pill.Left - num2 && (double)p.X < (double)pill.Right + num2;
		}
		int num4 = island.MirrorLook(_mon, pill, cursorNear);
		if (num4 < 0)
		{
			return;
		}
		bool flag = num4 > 0 && IslandWindow.BorrowedScreen != _device;
		if (flag && !_shown)
		{
			if (GameGuard.Anywhere)
			{
				return;
			}
			ShowMirror();
		}
		else if (!flag && _shown)
		{
			HideMirror();
		}
		if (!_shown)
		{
			return;
		}
		SetGameLook(num4 == 2);
		if (_gameLook)
		{
			double num5 = 30.0 * num;
			bool flag2 = (double)p.X > (double)pill.Left - num5 && (double)p.X < (double)pill.Right + num5 && p.Y >= pill.Top && (double)p.Y < (double)pill.Bottom + num5;
			if (flag2 != _hover)
			{
				_hover = flag2;
				UpdateOpacity();
			}
		}
		if (_ticks % 10 == 0 && !GameGuard.Anywhere)
		{
			Native.SetWindowPos(_hwnd, Settings.Current.UnderWindows ? new IntPtr(1) : Native.HWND_TOPMOST, 0, 0, 0, 0, 19u);
		}
	}

	private void ShowMirror()
	{
		_shown = true;
		if (!_left.Children.Contains(_eyes))
		{
			_left.Children.Insert(0, _eyes);
		}
		if (_dirty && Hub.Island != null)
		{
			Fill(Hub.Island.MirrorState());
		}
		if (!_created)
		{
			_created = true;
			Show();
		}
		else
		{
			Place();
			ShowWindow(_hwnd, 8);
		}
		if (_hwnd != IntPtr.Zero)
		{
			Native.SetWindowPos(_hwnd, Settings.Current.UnderWindows ? new IntPtr(1) : Native.HWND_TOPMOST, 0, 0, 0, 0, 19u);
		}
		_root.Opacity = 0.0;
		UpdateOpacity();
	}

	private void HideMirror()
	{
		_shown = false;
		_hover = false;
		_root.BeginAnimation(UIElement.OpacityProperty, null);
		_root.Opacity = 0.0;
		if (_hwnd != IntPtr.Zero)
		{
			ShowWindow(_hwnd, 0);
		}
		_left.Children.Remove(_eyes);
	}

	private void SetGameLook(bool on)
	{
		if (on != _gameLook && _hwnd != IntPtr.Zero)
		{
			_gameLook = on;
			_hover = false;
			long num = (long)Native.GetWindowLongPtr(_hwnd, -20);
			num = (on ? (num | 0x20) : (num & -33));
			Native.SetWindowLongPtr(_hwnd, -20, new IntPtr(num));
			_pill.Cursor = (on ? null : System.Windows.Input.Cursors.Hand);
			UpdateOpacity();
		}
	}

	private void UpdateOpacity()
	{
		if (_shown)
		{
			double num = (double)Math.Clamp(Settings.Current.IslandOpacity, 20, 100) / 100.0;
			double toValue = ((!_gameLook) ? (_hover ? 1.0 : num) : (_hover ? 0.15 : num));
			_root.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(toValue, TimeSpan.FromMilliseconds((_root.Opacity < 0.01) ? 220 : 140)));
		}
	}

	private void Fill(MirrorPillState st)
	{
		_dirty = false;
		if (_text.Text != st.Text)
		{
			_text.Text = st.Text;
		}
		_text.FontWeight = (st.Lyric ? FontWeights.Medium : FontWeights.SemiBold);
		_text.FontSize = (st.Lyric ? 12.5 : 13.0);
		_eyes.Visibility = ((!st.Eyes) ? Visibility.Collapsed : Visibility.Visible);
		_rec.Visibility = ((!st.Rec) ? Visibility.Collapsed : Visibility.Visible);
		if (st.Art != null)
		{
			if (!(_art.Background is ImageBrush imageBrush) || imageBrush.ImageSource != st.Art)
			{
				_art.Background = new ImageBrush(st.Art)
				{
					Stretch = Stretch.UniformToFill
				};
			}
			_art.Visibility = Visibility.Visible;
		}
		else
		{
			_art.Visibility = Visibility.Collapsed;
			_art.Background = null;
		}
		_glyph.Visibility = ((st.Glyph == null) ? Visibility.Collapsed : Visibility.Visible);
		if (st.Glyph != null)
		{
			_glyph.Text = st.Glyph;
			if (st.GlyphBrush != null)
			{
				_glyph.Foreground = st.GlyphBrush;
			}
			else
			{
				_glyph.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
			}
		}
		_ring.Visibility = ((!st.Ring) ? Visibility.Collapsed : Visibility.Visible);
		_ring.Progress = st.RingProgress;
		_weather.Visibility = ((!st.Weather || st.Ring) ? Visibility.Collapsed : Visibility.Visible);
		if (st.Weather)
		{
			_weatherIcon.Kind = st.WeatherKind;
			_temp.Text = st.Temp ?? "";
		}
		_left.Measure(new System.Windows.Size(double.PositiveInfinity, 36.0));
		_right.Measure(new System.Windows.Size(double.PositiveInfinity, 36.0));
		double num = Math.Max(_left.DesiredSize.Width, _right.DesiredSize.Width);
		_text.Margin = new Thickness(num + 10.0, 0.0, num + 10.0, 0.0);
	}

	private void ShowMenu()
	{
		System.Windows.Controls.ContextMenu obj = new System.Windows.Controls.ContextMenu
		{
			PlacementTarget = _pill,
			Placement = PlacementMode.Bottom
		};
		System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
		{
			Header = "Открыть остров здесь"
		};
		menuItem.Click += delegate
		{
			Hub.Island?.OpenOnScreen(_device, 0.5);
		};
		System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem
		{
			Header = "Не показывать на других мониторах"
		};
		menuItem2.Click += delegate
		{
			Settings.Current.MirrorScreens = "";
			Settings.Save();
			Hub.Island?.ShowActivity("\ue7f4", "#8E8E93", "Копия острова выключена", "Вернуть: Настройки › Система › Ещё", null, 4.0, force: true);
		};
		obj.Items.Add(menuItem);
		obj.Items.Add(menuItem2);
		obj.IsOpen = true;
	}

	[DllImport("user32.dll")]
	private static extern IntPtr MonitorFromPoint(PT pt, uint flags);

	[DllImport("user32.dll")]
	private static extern bool ShowWindow(IntPtr h, int cmd);

	[DllImport("shcore.dll")]
	private static extern int GetDpiForMonitor(IntPtr mon, int type, out uint x, out uint y);
}
