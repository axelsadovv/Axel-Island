using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class SubtitleWindow : Window
{
	private readonly Border _box;

	private readonly TextBlock _prev;

	private readonly TextBlock _cur;

	private readonly TextBlock _orig;

	private readonly TextBlock _hint;

	private readonly DispatcherTimer _fade;

	private readonly DispatcherTimer _poll;

	private IntPtr _hwnd;

	private bool _clickable;

	private bool _drag;

	private long _lastText;

	private double _target = -1.0;

	public SubtitleWindow()
	{
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = Brushes.Transparent;
		base.Topmost = true;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.ResizeMode = ResizeMode.NoResize;
		base.SizeToContent = SizeToContent.WidthAndHeight;
		base.Title = "Visual Winda · субтитры";
		FontFamily font = ((FontFamily)System.Windows.Application.Current.TryFindResource("UiFont")) ?? new FontFamily("Segoe UI Variable Text, Segoe UI");
		_prev = T(17.0, 0.62, FontWeights.Normal);
		_cur = T(23.0, 1.0, FontWeights.SemiBold);
		_orig = T(16.0, 0.78, FontWeights.Normal);
		_orig.Margin = new Thickness(0.0, 5.0, 0.0, 0.0);
		_hint = T(12.0, 0.55, FontWeights.Normal);
		_hint.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
		_hint.Text = "Зажмите Ctrl и тащите, чтобы подвинуть";
		_hint.Visibility = Visibility.Collapsed;
		StackPanel child = new StackPanel
		{
			Children = 
			{
				(UIElement)_prev,
				(UIElement)_cur,
				(UIElement)_orig,
				(UIElement)_hint
			}
		};
		_box = new Border
		{
			Child = child,
			CornerRadius = new CornerRadius(16.0),
			Padding = new Thickness(22.0, 10.0, 22.0, 12.0),
			MinWidth = 260.0,
			Background = new SolidColorBrush(Color.FromArgb(200, 11, 11, 13)),
			BorderBrush = new SolidColorBrush(Color.FromArgb(34, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
			BorderThickness = new Thickness(1.0),
			Opacity = 0.0
		};
		base.Content = new Border
		{
			Child = _box,
			Padding = new Thickness(6.0)
		};
		base.SourceInitialized += delegate
		{
			_hwnd = new WindowInteropHelper(this).Handle;
			SetClickable(on: false);
		};
		base.SizeChanged += delegate
		{
			Place();
		};
		base.MouseLeftButtonDown += delegate
		{
			if (_clickable)
			{
				_drag = true;
				try
				{
					DragMove();
					SavePos();
				}
				catch
				{
				}
				finally
				{
					_drag = false;
				}
				Place();
			}
		};
		_fade = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(500L)
		};
		_fade.Tick += delegate
		{
			if (!_clickable && Environment.TickCount64 - _lastText > 6000)
			{
				FadeTo(0.0);
			}
		};
		_poll = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(120L)
		};
		_poll.Tick += delegate
		{
			bool num = (Native.GetAsyncKeyState(17) & 0x8000) != 0;
			bool flag = false;
			if (num && Native.GetCursorPos(out var p))
			{
				Point point = PointToScreen(new Point(0.0, 0.0));
				Point point2 = PointToScreen(new Point(base.ActualWidth, base.ActualHeight));
				flag = (double)p.X >= point.X && (double)p.X <= point2.X && (double)p.Y >= point.Y && (double)p.Y <= point2.Y;
			}
			bool flag2 = num && (flag || (Mouse.LeftButton == MouseButtonState.Pressed && _clickable));
			if (flag2 != _clickable)
			{
				SetClickable(flag2);
				if (flag2)
				{
					FadeTo(1.0);
					_hint.Visibility = Visibility.Visible;
				}
				else
				{
					_hint.Visibility = Visibility.Collapsed;
					_lastText = Environment.TickCount64;
				}
			}
		};
		TextBlock T(double size, double op, FontWeight w)
		{
			return new TextBlock
			{
				FontFamily = font,
				FontSize = size,
				FontWeight = w,
				Foreground = Brushes.White,
				Opacity = op,
				TextWrapping = TextWrapping.Wrap,
				TextAlignment = TextAlignment.Center,
				MaxWidth = 920.0,
				Effect = new DropShadowEffect
				{
					BlurRadius = 6.0,
					ShadowDepth = 1.0,
					Opacity = 0.7,
					Color = Colors.Black
				}
			};
		}
	}

	private void SetClickable(bool on)
	{
		_clickable = on;
		if (_hwnd != IntPtr.Zero)
		{
			long num = (long)Native.GetWindowLongPtr(_hwnd, -20);
			num |= 0x8000080;
			num = (on ? (num & -33) : (num | 0x20));
			Native.SetWindowLongPtr(_hwnd, -20, new IntPtr(num));
			base.Cursor = (on ? System.Windows.Input.Cursors.SizeAll : null);
		}
	}

	public void ShowHint(string text)
	{
		_prev.Visibility = Visibility.Collapsed;
		_orig.Visibility = Visibility.Collapsed;
		_cur.Text = text;
		if (!base.IsVisible)
		{
			Show();
		}
		_lastText = Environment.TickCount64 + 600000;
		FadeTo(1.0);
	}

	public void ShowWaiting()
	{
		_prev.Text = "";
		_prev.Visibility = Visibility.Collapsed;
		_orig.Visibility = Visibility.Collapsed;
		_cur.Text = "Субтитры включены · жду речь";
		_hint.Visibility = Visibility.Visible;
		if (!base.IsVisible)
		{
			Show();
		}
		base.Topmost = false;
		base.Topmost = true;
		_lastText = Environment.TickCount64 + 600000;
		FadeTo(1.0);
		_fade.Start();
		_poll.Start();
		Place();
	}

	public void Push(string text, string original)
	{
		if (!_clickable)
		{
			_hint.Visibility = Visibility.Collapsed;
		}
		_prev.Visibility = Visibility.Collapsed;
		_cur.Text = text;
		_orig.Text = original ?? "";
		_orig.Visibility = ((string.IsNullOrEmpty(original) || !Settings.Current.SubsOriginal) ? Visibility.Collapsed : Visibility.Visible);
		_lastText = Environment.TickCount64;
		if (!base.IsVisible)
		{
			Show();
		}
		FadeTo(1.0);
	}

	public new void Hide()
	{
		_fade.Stop();
		_poll.Stop();
		_box.BeginAnimation(UIElement.OpacityProperty, null);
		_box.Opacity = 0.0;
		_target = 0.0;
		base.Hide();
	}

	private void FadeTo(double v)
	{
		if (_target != v)
		{
			_target = v;
			_box.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(v, TimeSpan.FromMilliseconds((v > 0.0) ? 160 : 450)));
		}
	}

	private void Place()
	{
		if (!_drag)
		{
			double num = Settings.Current.SubsX;
			double num2 = Settings.Current.SubsY;
			if (num <= 0.0 || num >= 1.0)
			{
				num = 0.5;
			}
			if (num2 <= 0.0 || num2 > 1.0)
			{
				num2 = 0.9;
			}
			OnScreen.Place(_hwnd, OnScreen.Find(Settings.Current.SubsScreen).WorkingArea, num, num2, 0.5, 1.0);
		}
	}

	private void SavePos()
	{
		Screen screen = Screen.FromHandle(_hwnd);
		var (value, value2) = OnScreen.Read(_hwnd, screen.WorkingArea, 0.5, 1.0);
		Settings.Current.SubsScreen = screen.DeviceName;
		Settings.Current.SubsX = Math.Clamp(value, 0.001, 0.999);
		Settings.Current.SubsY = Math.Clamp(value2, 0.001, 1.0);
		Settings.SaveQuiet();
	}
}
