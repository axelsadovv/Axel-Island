using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class GameHud : Window
{
	private static GameHud _one;

	public static Func<List<string>> Source;

	private readonly StackPanel _lines = new StackPanel();

	private readonly Border _box;

	private readonly DispatcherTimer _tick = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(1L)
	};

	private readonly DispatcherTimer _poll = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(120L)
	};

	private IntPtr _hwnd;

	private bool _clickable;

	private bool _drag;

	private bool _edit;

	private bool _inGame;

	private readonly ScaleTransform _scale = new ScaleTransform(1.0, 1.0);

	private readonly DispatcherTimer _editEnd = new DispatcherTimer();

	public static bool Editing => _one?._edit ?? false;

	public static event Action EditChanged;

	public static void Set(bool on)
	{
		if (on)
		{
			if (_one == null)
			{
				_one = new GameHud();
			}
			_one.Begin();
		}
		else
		{
			_one?.End();
		}
	}

	public static void Edit(double seconds = 60.0)
	{
		if (_one == null)
		{
			_one = new GameHud();
		}
		_one.BeginEdit(seconds);
	}

	public static void EndEdit()
	{
		_one?.StopEdit();
	}

	private GameHud()
	{
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = Brushes.Transparent;
		base.Topmost = true;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.ResizeMode = ResizeMode.NoResize;
		base.SizeToContent = SizeToContent.WidthAndHeight;
		base.Title = "Visual Winda · в игре";
		_box = new Border
		{
			Child = _lines,
			CornerRadius = new CornerRadius(10.0),
			Padding = new Thickness(9.0, 6.0, 9.0, 6.0),
			Background = new SolidColorBrush(Color.FromArgb(153, 11, 11, 13))
		};
		_box.LayoutTransform = _scale;
		base.Content = _box;
		_editEnd.Tick += delegate
		{
			if (!_drag)
			{
				StopEdit();
			}
		};
		base.MouseWheel += delegate(object s, MouseWheelEventArgs e)
		{
			if (_clickable)
			{
				Settings.Current.HudScale = Math.Clamp(Math.Round(Settings.Current.HudScale + ((e.Delta > 0) ? 0.1 : (-0.1)), 1), 0.7, 3.0);
				Settings.SaveQuiet();
				Rescale();
				e.Handled = true;
				GameHud.EditChanged?.Invoke();
			}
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
		_tick.Tick += delegate
		{
			Refresh();
			if (!base.IsVisible && !GameGuard.Anywhere)
			{
				Raise();
			}
		};
		_poll.Tick += delegate
		{
			if (!_edit)
			{
				bool num = (Native.GetAsyncKeyState(17) & 0x8000) != 0;
				bool flag = false;
				if (num && Native.GetCursorPos(out var p))
				{
					Point point = PointToScreen(new Point(0.0, 0.0));
					Point point2 = PointToScreen(new Point(base.ActualWidth, base.ActualHeight));
					flag = (double)p.X >= point.X && (double)p.X <= point2.X && (double)p.Y >= point.Y && (double)p.Y <= point2.Y;
				}
				bool flag2 = num && (flag || (_clickable && Mouse.LeftButton == MouseButtonState.Pressed));
				if (flag2 != _clickable)
				{
					SetClickable(flag2);
				}
			}
		};
	}

	private void BeginEdit(double seconds)
	{
		if (!GameGuard.Exclusive)
		{
			_edit = true;
			Refresh();
			Rescale();
			_tick.Start();
			_editEnd.Stop();
			_editEnd.Interval = TimeSpan.FromSeconds(seconds);
			_editEnd.Start();
			Raise();
			SetClickable(on: true);
			GameHud.EditChanged?.Invoke();
		}
	}

	private void StopEdit()
	{
		if (_edit)
		{
			_edit = false;
			_editEnd.Stop();
			SetClickable(on: false);
			if (!_inGame)
			{
				End();
			}
			GameHud.EditChanged?.Invoke();
		}
	}

	private void Rescale()
	{
		ScaleTransform scale = _scale;
		double scaleX = (_scale.ScaleY = Math.Clamp(Settings.Current.HudScale, 0.7, 3.0));
		scale.ScaleX = scaleX;
	}

	private void Begin()
	{
		_inGame = true;
		if (_edit)
		{
			_edit = false;
			_editEnd.Stop();
			SetClickable(on: false);
			GameHud.EditChanged?.Invoke();
		}
		Refresh();
		Rescale();
		_tick.Start();
		_poll.Start();
		if (!GameGuard.Anywhere)
		{
			Raise();
		}
	}

	private void Raise()
	{
		if (!base.IsVisible)
		{
			Show();
		}
		base.Topmost = false;
		base.Topmost = true;
		Place();
	}

	private void End()
	{
		_inGame = false;
		if (!_edit)
		{
			_tick.Stop();
			_poll.Stop();
			if (base.IsVisible)
			{
				Hide();
			}
		}
	}

	private void Refresh()
	{
		List<string> list = Source?.Invoke() ?? new List<string>();
		if (_edit && !_inGame)
		{
			list = new List<string>
			{
				"144 FPS",
				"GPU 60%",
				"38 " + Loc.T("мс")
			};
		}
		while (_lines.Children.Count < list.Count)
		{
			_lines.Children.Add(new TextBlock
			{
				Foreground = Brushes.White,
				FontSize = 12.5,
				FontWeight = FontWeights.SemiBold,
				FontFamily = (((FontFamily)System.Windows.Application.Current.TryFindResource("UiFont")) ?? new FontFamily("Segoe UI"))
			});
		}
		while (_lines.Children.Count > list.Count)
		{
			_lines.Children.RemoveAt(_lines.Children.Count - 1);
		}
		for (int i = 0; i < list.Count; i++)
		{
			((TextBlock)_lines.Children[i]).Text = list[i];
		}
		_box.Visibility = ((list.Count <= 0) ? Visibility.Collapsed : Visibility.Visible);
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
			_box.BorderBrush = (on ? new SolidColorBrush(Color.FromArgb(128, byte.MaxValue, 214, 10)) : null);
			_box.BorderThickness = new Thickness(on ? 1 : 0);
			base.Cursor = (on ? System.Windows.Input.Cursors.SizeAll : null);
		}
	}

	private void Place()
	{
		if (_drag)
		{
			return;
		}
		string text = Settings.Current.HudCorner ?? "";
		if (text.Length > 0)
		{
			bool flag = text.EndsWith("r");
			bool flag2 = text.StartsWith("t");
			bool flag3 = text.StartsWith("b");
			OnScreen.Place(_hwnd, OnScreen.Find(Settings.Current.HudScreen).Bounds, flag ? 0.992 : 0.008, flag2 ? 0.014 : (flag3 ? 0.986 : 0.42), flag ? 1 : 0, flag3 ? 1 : 0);
			return;
		}
		double num = Settings.Current.HudX;
		double num2 = Settings.Current.HudY;
		if (num < 0.0 || num > 1.0)
		{
			num = 0.008;
		}
		if (num2 < 0.0 || num2 > 1.0)
		{
			num2 = 0.42;
		}
		OnScreen.Place(_hwnd, OnScreen.Find(Settings.Current.HudScreen).Bounds, num, num2, 0.0, 0.0);
	}

	private void SavePos()
	{
		Screen screen = Screen.FromHandle(_hwnd);
		var (value, value2) = OnScreen.Read(_hwnd, screen.Bounds, 0.0, 0.0);
		Settings.Current.HudCorner = "";
		Settings.Current.HudScreen = screen.DeviceName;
		Settings.Current.HudX = Math.Clamp(value, 0.0, 1.0);
		Settings.Current.HudY = Math.Clamp(value2, 0.0, 1.0);
		Settings.SaveQuiet();
		GameHud.EditChanged?.Invoke();
	}
}
