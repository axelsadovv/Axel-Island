using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;

namespace AxelIsland;

public sealed class SettingsWindow : Window
{
	private static SettingsWindow _inst;

	private static Rect _bounds = Rect.Empty;
	private static bool _maximized;

	private readonly SettingsPage _page;

	private readonly Grid _root;

	private readonly Canvas _snow = new Canvas
	{
		IsHitTestVisible = false,
		ClipToBounds = true
	};

	private readonly DispatcherTimer _snowTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(33L)
	};

	private readonly List<(Border dot, double x, double y, double vy, double drift, double ph)> _flakes = new List<(Border, double, double, double, double, double)>();

	private readonly Random _rnd = new Random();

	public static SettingsWindow Instance => _inst;

	public static bool IsShown => _inst is { IsVisible: true, WindowState: not WindowState.Minimized };

	public static void Open(string nav = null)
	{
		var dispatcher = Application.Current.Dispatcher;
		if (!dispatcher.CheckAccess())
		{
			dispatcher.BeginInvoke(() => Open(nav));
			return;
		}
		if (dispatcher.HasShutdownStarted)
		{
			return;
		}

		SettingsWindow window = _inst ??= new SettingsWindow();
		if (!window.IsVisible)
		{
			try
			{
				// Build the requested section before the first layout.
				window._page.OnShown();
				window._page.OpenNav(nav ?? Hub.DebugNav ?? "island");
				window.Show();
			}
			catch
			{
				window.Close();
				throw;
			}
		}
		else if (nav != null)
		{
			window._page.OpenNav(nav);
		}
		if (window.WindowState == WindowState.Minimized)
		{
			window.WindowState = _maximized ? WindowState.Maximized : WindowState.Normal;
		}
		window.FitToMonitor();
		if (!window.IsActive && !window.Activate())
		{
			// Raise once without pinning the settings over other applications.
			Native.SetWindowPos(new WindowInteropHelper(window).Handle, IntPtr.Zero, 0, 0, 0, 0, 0x13);
		}
	}

	private SettingsWindow()
	{
		_page = new SettingsPage();
		base.Title = Loc.T("Axel Island — Настройки");
		Width = _bounds.IsEmpty ? 1060.0 : _bounds.Width;
		Height = _bounds.IsEmpty ? 740.0 : _bounds.Height;
		if (_bounds.IsEmpty)
		{
			WindowStartupLocation = WindowStartupLocation.CenterScreen;
		}
		else
		{
			Left = _bounds.Left;
			Top = _bounds.Top;
			WindowState = _maximized ? WindowState.Maximized : WindowState.Normal;
		}
		base.WindowStyle = WindowStyle.None;
		base.ResizeMode = ResizeMode.CanResize;
		try
		{
			base.Icon = new BitmapImage(new Uri("pack://application:,,,/Assets/icon.png"));
		}
		catch
		{
		}
		WindowChrome.SetWindowChrome(this, new WindowChrome
		{
			CaptionHeight = 48.0,
			ResizeBorderThickness = new Thickness(6.0),
			GlassFrameThickness = new Thickness(0.0),
			CornerRadius = new CornerRadius(0.0),
			UseAeroCaptionButtons = false
		});
		base.UseLayoutRounding = true;
		TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
		_root = new Grid();
		_root.RowDefinitions.Add(new RowDefinition
		{
			Height = new GridLength(56.0)
		});
		_root.RowDefinitions.Add(new RowDefinition());
		Grid grid = new Grid
		{
			Margin = new Thickness(18.0, 0.0, 6.0, 0.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		Border border = new Border
		{
			Width = 32.0,
			Height = 32.0,
			CornerRadius = new CornerRadius(9.0),
			ClipToBounds = true,
			VerticalAlignment = VerticalAlignment.Center
		};
		border.Child = new Image
		{
			Source = base.Icon,
			Stretch = Stretch.UniformToFill
		};
		grid.Children.Add(border);
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(12.0, 0.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		TextBlock textBlock = new TextBlock
		{
			Text = "Axel Island",
			FontSize = 15.0,
			FontWeight = FontWeights.SemiBold
		};
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		textBlock.SetResourceReference(TextBlock.FontFamilyProperty, "UiFont");
		TextBlock textBlock2 = new TextBlock
		{
			Text = Loc.T("Настройки"),
			FontSize = 11.5
		};
		textBlock2.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
		textBlock2.SetResourceReference(TextBlock.FontFamilyProperty, "UiFont");
		stackPanel.Children.Add(textBlock);
		stackPanel.Children.Add(textBlock2);
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(stackPanel);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Top,
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
		};
		stackPanel2.Children.Add(CaptionButton("\ue921", delegate
		{
			base.WindowState = WindowState.Minimized;
		}));
		stackPanel2.Children.Add(CaptionButton("\ue922", delegate
		{
			base.WindowState = ((base.WindowState != WindowState.Maximized) ? WindowState.Maximized : WindowState.Normal);
		}));
		stackPanel2.Children.Add(CaptionButton("\ue8bb", base.Close, close: true));
		Grid.SetColumn(stackPanel2, 2);
		grid.Children.Add(stackPanel2);
		_root.Children.Add(grid);
		Grid.SetRow(_page, 1);
		_page.Margin = new Thickness(4.0, 0.0, 0.0, 0.0);
		_root.Children.Add(_page);
		Grid.SetRowSpan(_snow, 2);
		_root.Children.Add(_snow);
		base.Content = _root;
		base.Resources.MergedDictionaries.Add(ThemeManager.Saved);
		ApplyTheme();
		_snowTimer.Tick += delegate
		{
			SnowTick();
		};
		base.IsVisibleChanged += delegate
		{
			UpdateSnow();
		};
		base.SizeChanged += delegate
		{
			_flakes.Clear();
			_snow.Children.Clear();
			UpdateSnow();
		};
		base.SourceInitialized += delegate
		{
			IntPtr handle = new WindowInteropHelper(this).Handle;
			HwndSource.FromHwnd(handle)?.AddHook(AdjustMaximizedBounds);
			FitToMonitor();
			int value = 2;
			DwmSetWindowAttribute(handle, 33, ref value, 4);
			int value2 = ((!ThemeManager.SavedLight) ? 1 : 0);
			DwmSetWindowAttribute(handle, 20, ref value2, 4);
		};
		base.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				Close();
			}
		};
		StateChanged += delegate
		{
			// WPF keeps IsVisible true while minimized. Stop live preview animations too.
			bool minimized = WindowState == WindowState.Minimized;
			_page.Visibility = minimized ? Visibility.Hidden : Visibility.Visible;
			if (!minimized)
			{
				_maximized = WindowState == WindowState.Maximized;
			}
			UpdateSnow();
		};
		DpiChanged += delegate
		{
			Dispatcher.BeginInvoke(FitToMonitor, DispatcherPriority.Loaded);
		};
		Closing += delegate
		{
			if (!RestoreBounds.IsEmpty)
			{
				_bounds = RestoreBounds;
			}
		};
		Closed += delegate
		{
			_inst = null;
			Settings.Changed -= ApplyTheme;
			_snowTimer.Stop();
			_page.OnHidden();
		};
		Settings.Changed += ApplyTheme;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct MinMaxInfo
	{
		public Native.POINT Reserved, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize;
	}

	private IntPtr AdjustMaximizedBounds(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
	{
		const int WM_GETMINMAXINFO = 0x24;
		if (message == WM_GETMINMAXINFO && TryMonitor(hwnd, out var monitor))
		{
			// WindowStyle.None otherwise maximizes across the taskbar.
			var limits = Marshal.PtrToStructure<MinMaxInfo>(lParam);
			var area = monitor.rcWork;
			limits.MaxPosition.X = area.Left - monitor.rcMonitor.Left;
			limits.MaxPosition.Y = area.Top - monitor.rcMonitor.Top;
			limits.MaxSize.X = area.Right - area.Left;
			limits.MaxSize.Y = area.Bottom - area.Top;
			DpiScale dpi = VisualTreeHelper.GetDpi(this);
			limits.MinTrackSize.X = Math.Min(limits.MaxSize.X, (int)Math.Ceiling(MinWidth * dpi.DpiScaleX));
			limits.MinTrackSize.Y = Math.Min(limits.MaxSize.Y, (int)Math.Ceiling(MinHeight * dpi.DpiScaleY));
			Marshal.StructureToPtr(limits, lParam, false);
			handled = true;
		}
		return IntPtr.Zero;
	}

	private static bool TryMonitor(IntPtr hwnd, out Native.MONITORINFO monitor)
	{
		monitor = new Native.MONITORINFO { cbSize = Marshal.SizeOf<Native.MONITORINFO>() };
		return hwnd != IntPtr.Zero && Native.GetMonitorInfo(Native.MonitorFromWindow(hwnd, 2), ref monitor);
	}

	private void FitToMonitor()
	{
		// GetWindowRect and rcWork are in physical pixels, unlike WPF Width and Height.
		IntPtr hwnd = new WindowInteropHelper(this).Handle;
		if (!TryMonitor(hwnd, out var monitor))
		{
			return;
		}
		var area = monitor.rcWork;
		DpiScale dpi = VisualTreeHelper.GetDpi(this);
		MinWidth = Math.Min(820, (area.Right - area.Left) / dpi.DpiScaleX);
		MinHeight = Math.Min(560, (area.Bottom - area.Top) / dpi.DpiScaleY);
		if (WindowState != WindowState.Normal || !Native.GetWindowRect(hwnd, out var rect))
		{
			return;
		}
		int width = Math.Min(rect.Right - rect.Left, area.Right - area.Left);
		int height = Math.Min(rect.Bottom - rect.Top, area.Bottom - area.Top);
		int x = Math.Clamp(rect.Left, area.Left, area.Right - width);
		int y = Math.Clamp(rect.Top, area.Top, area.Bottom - height);
		if (x != rect.Left || y != rect.Top || x + width != rect.Right || y + height != rect.Bottom)
		{
			Native.SetWindowPos(hwnd, IntPtr.Zero, x, y, width, height, 0x14);
		}
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);

	private Button CaptionButton(string glyph, Action click, bool close = false)
	{
		TextBlock tb = new TextBlock
		{
			Text = glyph,
			FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
			FontSize = 10.0,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		tb.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
		Border bd = new Border
		{
			Width = 44.0,
			Height = 32.0,
			CornerRadius = new CornerRadius(8.0),
			Background = Brushes.Transparent,
			Child = tb
		};
		Button obj = new Button
		{
			Content = bd,
			Cursor = Cursors.Hand,
			Focusable = false,
			Template = new ControlTemplate(typeof(Button))
			{
				VisualTree = new FrameworkElementFactory(typeof(ContentPresenter))
			}
		};
		WindowChrome.SetIsHitTestVisibleInChrome(obj, hitTestVisible: true);
		obj.MouseEnter += delegate
		{
			bd.Background = (close ? new SolidColorBrush(Color.FromRgb(232, 17, 35)) : ((Brush)FindResource("CardHoverBrush")));
			if (close)
			{
				tb.Foreground = Brushes.White;
			}
		};
		obj.MouseLeave += delegate
		{
			bd.Background = Brushes.Transparent;
			tb.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
		};
		obj.Click += delegate
		{
			click();
		};
		return obj;
	}

	private void ApplyTheme()
	{
		bool savedLight = ThemeManager.SavedLight;
		base.Background = (savedLight ? new LinearGradientBrush(Color.FromRgb(244, 245, 248), Color.FromRgb(233, 236, 242), 90.0) : new LinearGradientBrush(Color.FromRgb(14, 20, 31), Color.FromRgb(10, 15, 24), 90.0));
		UpdateSnow();
	}

	private void UpdateSnow()
	{
		bool flag = IsVisible && WindowState != WindowState.Minimized && Holiday.Active && Settings.Current.ScreenSnow && !DesktopSnowWindow.Running;
		_snow.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		if (flag && !_snowTimer.IsEnabled)
		{
			_snowTimer.Start();
		}
		if (!flag && _snowTimer.IsEnabled)
		{
			_snowTimer.Stop();
		}
	}

	private void SnowTick()
	{
		double actualWidth = base.ActualWidth;
		double actualHeight = base.ActualHeight;
		if (actualWidth < 10.0)
		{
			return;
		}
		int num = (int)(actualWidth * actualHeight / 26000.0);
		while (_flakes.Count < num)
		{
			double num2 = 1.6 + _rnd.NextDouble() * 2.6;
			Border border = new Border
			{
				Width = num2,
				Height = num2,
				CornerRadius = new CornerRadius(num2 / 2.0),
				Background = new SolidColorBrush(Color.FromArgb((byte)(90 + _rnd.Next(90)), byte.MaxValue, byte.MaxValue, byte.MaxValue))
			};
			if (ThemeManager.SavedLight)
			{
				border.Background = new SolidColorBrush(Color.FromArgb((byte)(60 + _rnd.Next(60)), 120, 150, 200));
			}
			_snow.Children.Add(border);
			_flakes.Add((border, _rnd.NextDouble() * actualWidth, (_flakes.Count < num / 2) ? (_rnd.NextDouble() * actualHeight) : (-10.0), 0.25 + num2 * 0.12, _rnd.NextDouble() * 0.6 - 0.3, _rnd.NextDouble() * 6.0));
		}
		for (int i = 0; i < _flakes.Count; i++)
		{
			(Border, double, double, double, double, double) value = _flakes[i];
			value.Item3 += value.Item4;
			value.Item6 += 0.03;
			value.Item2 += value.Item5 * 0.3 + Math.Sin(value.Item6) * 0.15;
			if (value.Item3 > actualHeight + 6.0)
			{
				value.Item3 = -6.0;
				value.Item2 = _rnd.NextDouble() * actualWidth;
			}
			Canvas.SetLeft(value.Item1, value.Item2);
			Canvas.SetTop(value.Item1, value.Item3);
			_flakes[i] = value;
		}
	}
}
