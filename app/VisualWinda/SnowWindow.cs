using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class SnowWindow : Window
{
	private sealed class F
	{
		public double X;

		public double Y;

		public double R;

		public double V;

		public double Ph;
	}

	private sealed class SnowCanvas : FrameworkElement
	{
		private readonly SnowWindow _w;

		public SnowCanvas(SnowWindow w)
		{
			_w = w;
			base.IsHitTestVisible = false;
		}

		protected override void OnRender(DrawingContext dc)
		{
			foreach (F item in _w._f)
			{
				dc.DrawEllipse(new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(150.0 + item.R * 30.0), byte.MaxValue, byte.MaxValue, byte.MaxValue)), null, new System.Windows.Point(item.X, item.Y), item.R, item.R);
			}
		}
	}

	private readonly List<F> _f = new List<F>();

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(40L)
	};

	private static readonly Random Rnd = new Random();

	private readonly SnowCanvas _canvas;

	private double _time;

	public SnowWindow()
	{
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = null;
		base.Topmost = true;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.ResizeMode = ResizeMode.NoResize;
		_canvas = new SnowCanvas(this);
		base.Content = _canvas;
		base.SourceInitialized += delegate
		{
			IntPtr handle = new WindowInteropHelper(this).Handle;
			long num = (long)Native.GetWindowLongPtr(handle, -20);
			Native.SetWindowLongPtr(handle, -20, new IntPtr(num | 0x20 | 0x80 | 0x8000000));
			Rectangle bounds = IslandWindow.IslandScreen.Bounds;
			Native.SetWindowPos(handle, Native.HWND_TOPMOST, bounds.Left, bounds.Top, bounds.Width, bounds.Height - 2, 16u);
		};
		base.Loaded += delegate
		{
			_t.Start();
		};
		base.Closed += delegate
		{
			_t.Stop();
		};
		_t.Tick += delegate
		{
			Step();
		};
	}

	private void Step()
	{
		double totalSeconds = _t.Interval.TotalSeconds;
		_time += totalSeconds;
		int num = (int)((double)Math.Clamp(Settings.Current.SnowAmount, 10, 200) * 0.9);
		double actualWidth = base.ActualWidth;
		double actualHeight = base.ActualHeight;
		while (_f.Count < num)
		{
			_f.Add(new F
			{
				X = Rnd.NextDouble() * actualWidth,
				Y = ((_f.Count < num / 2) ? (Rnd.NextDouble() * actualHeight) : (-5.0)),
				R = 1.0 + Rnd.NextDouble() * 2.6,
				V = 25.0 + Rnd.NextDouble() * 45.0,
				Ph = Rnd.NextDouble() * 6.0
			});
		}
		for (int num2 = _f.Count - 1; num2 >= 0; num2--)
		{
			F f = _f[num2];
			f.Y += f.V * (0.6 + f.R / 4.0) * totalSeconds;
			f.X += Math.Sin(_time * 0.8 + f.Ph) * 14.0 * totalSeconds;
			if (f.Y > actualHeight + 5.0)
			{
				f.Y = -5.0;
				f.X = Rnd.NextDouble() * actualWidth;
			}
		}
		if (_f.Count > num)
		{
			_f.RemoveRange(num, _f.Count - num);
		}
		_canvas.InvalidateVisual();
	}
}
