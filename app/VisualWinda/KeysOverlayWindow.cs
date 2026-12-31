using System;
using System.Drawing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class KeysOverlayWindow : Window
{
	private readonly KeysWidget _keys = new KeysWidget
	{
		Config = new WidgetConfig
		{
			Type = "keys",
			Id = "ingame"
		}
	};

	private readonly DispatcherTimer _top = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(2L)
	};

	private readonly DispatcherTimer _poll = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(120L)
	};

	private IntPtr _hwnd;

	private bool? _was;

	private bool _catch;

	private void Catch(bool on)
	{
		if (_was != on && _hwnd != IntPtr.Zero)
		{
			_was = (_catch = on);
			long num = (long)Native.GetWindowLongPtr(_hwnd, -20);
			Native.SetWindowLongPtr(_hwnd, -20, new IntPtr(on ? (num & -33) : (num | 0x20)));
		}
	}

	public KeysOverlayWindow()
	{
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = System.Windows.Media.Brushes.Transparent;
		base.Topmost = true;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.ResizeMode = ResizeMode.NoResize;
		base.SizeToContent = SizeToContent.WidthAndHeight;
		base.Content = new Grid
		{
			LayoutTransform = new ScaleTransform(0.75, 0.75),
			Children = { (UIElement)_keys }
		};
		Settings current = Settings.Current;
		Rect workArea = SystemParameters.WorkArea;
		base.Left = ((current.KeysOverlayX >= 0.0) ? current.KeysOverlayX : (workArea.Left + 30.0));
		base.Top = ((current.KeysOverlayY >= 0.0) ? current.KeysOverlayY : (workArea.Bottom - 230.0));
		base.Cursor = System.Windows.Input.Cursors.SizeAll;
		base.ToolTip = Loc.T("С зажатым Ctrl: перетащите куда удобно, правый клик — свои клавиши или убрать из игры");
		base.SourceInitialized += delegate
		{
			_hwnd = new WindowInteropHelper(this).Handle;
			long num = (long)Native.GetWindowLongPtr(_hwnd, -20);
			Native.SetWindowLongPtr(_hwnd, -20, new IntPtr(num | 0x80 | 0x8000000));
		};
		base.SourceInitialized += delegate
		{
			Catch(on: false);
		};
		_poll.Tick += delegate
		{
			bool flag = (Native.GetAsyncKeyState(17) & 0x8000) != 0;
			bool flag2 = false;
			if (flag && Native.GetCursorPos(out var p) && Native.GetWindowRect(_hwnd, out var r))
			{
				flag2 = p.X >= r.Left && p.X <= r.Right && p.Y >= r.Top && p.Y <= r.Bottom;
			}
			int on;
			if (!(flag && flag2))
			{
				System.Windows.Controls.ContextMenu contextMenu2 = base.ContextMenu;
				if (contextMenu2 == null || !contextMenu2.IsOpen)
				{
					on = ((_catch && Mouse.LeftButton == MouseButtonState.Pressed) ? 1 : 0);
					goto IL_009d;
				}
			}
			on = 1;
			goto IL_009d;
			IL_009d:
			Catch((byte)on != 0);
		};
		base.Loaded += delegate
		{
			_keys.Attached();
			_top.Start();
			_poll.Start();
			PlaceOnGameScreen();
		};
		base.Closed += delegate
		{
			_keys.Detached();
			_top.Stop();
			_poll.Stop();
		};
		_top.Tick += delegate
		{
			if (_hwnd != IntPtr.Zero && !GameGuard.Anywhere)
			{
				Native.SetWindowPos(_hwnd, Native.HWND_TOPMOST, 0, 0, 0, 0, 19u);
			}
		};
		base.MouseLeftButtonDown += delegate
		{
			try
			{
				DragMove();
			}
			catch
			{
			}
			Settings.Current.KeysOverlayX = base.Left;
			Settings.Current.KeysOverlayY = base.Top;
			Settings.Save();
		};
		System.Windows.Controls.ContextMenu contextMenu = new System.Windows.Controls.ContextMenu();
		System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
		{
			Header = Loc.T("Убрать из игры")
		};
		menuItem.Click += delegate
		{
			Settings.Current.KeysInGame = false;
			Settings.Save();
			Close();
		};
		System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem
		{
			Header = Loc.T("Свои клавиши…")
		};
		menuItem2.Click += delegate
		{
			KeysSetupWindow.ShowOne();
		};
		contextMenu.Items.Add(menuItem2);
		contextMenu.Items.Add(menuItem);
		base.ContextMenu = contextMenu;
	}

	private void PlaceOnGameScreen()
	{
		if (!(Settings.Current.KeysOverlayX >= 0.0) && _hwnd != IntPtr.Zero)
		{
			IntPtr foregroundWindow = Native.GetForegroundWindow();
			if (foregroundWindow != IntPtr.Zero && Native.GetWindowRect(_hwnd, out var r))
			{
				Rectangle workingArea = Screen.FromHandle(foregroundWindow).WorkingArea;
				int num = r.Bottom - r.Top;
				int x = workingArea.Left + 30;
				int y = Math.Max(workingArea.Top, workingArea.Bottom - num - 40);
				Native.SetWindowPos(_hwnd, IntPtr.Zero, x, y, 0, 0, 21u);
			}
		}
	}
}
