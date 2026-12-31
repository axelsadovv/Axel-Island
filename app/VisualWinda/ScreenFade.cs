using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace VisualWinda;

public static class ScreenFade
{
	private static bool _busy;

	public static void Run(Action after)
	{
		if (_busy)
		{
			return;
		}
		if (Native.ExclusiveGame)
		{
			after();
			return;
		}
		_busy = true;
		List<Window> all = new List<Window>();
		bool done = false;
		try
		{
			Screen[] allScreens = Screen.AllScreens;
			foreach (Screen screen in allScreens)
			{
				Rectangle b = screen.Bounds;
				Window w = new Window
				{
					WindowStyle = WindowStyle.None,
					AllowsTransparency = true,
					Background = System.Windows.Media.Brushes.Black,
					Opacity = 0.0,
					Topmost = true,
					ShowInTaskbar = false,
					ShowActivated = false,
					ResizeMode = ResizeMode.NoResize,
					Left = b.Left,
					Top = b.Top,
					Width = 100.0,
					Height = 100.0
				};
				w.SourceInitialized += delegate
				{
					IntPtr handle = new WindowInteropHelper(w).Handle;
					long num = (long)Native.GetWindowLongPtr(handle, -20);
					Native.SetWindowLongPtr(handle, -20, new IntPtr(num | 0x20 | 0x80 | 0x8000000));
					Native.SetWindowPos(handle, Native.HWND_TOPMOST, b.Left, b.Top, b.Width, b.Height, 16u);
					Native.SetWindowPos(handle, Native.HWND_TOPMOST, b.Left, b.Top, b.Width, b.Height, 16u);
				};
				all.Add(w);
				w.Show();
				w.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(900L))
				{
					EasingFunction = new QuadraticEase
					{
						EasingMode = EasingMode.EaseInOut
					}
				});
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
		DispatcherTimer go = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(1000L)
		};
		go.Tick += delegate
		{
			go.Stop();
			Finish();
		};
		go.Start();
		void Finish()
		{
			if (!done)
			{
				done = true;
				try
				{
					after();
				}
				catch (Exception ex2)
				{
					Log.Write(ex2);
				}
				DispatcherTimer t = new DispatcherTimer
				{
					Interval = TimeSpan.FromSeconds(1.5)
				};
				t.Tick += delegate
				{
					t.Stop();
					foreach (Window item in all)
					{
						try
						{
							item.Close();
						}
						catch
						{
						}
					}
					_busy = false;
				};
				t.Start();
			}
		}
	}
}
