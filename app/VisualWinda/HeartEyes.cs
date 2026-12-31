using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace VisualWinda;

internal sealed class HeartEyes : FrameworkElement
{
	private static readonly Geometry H = Geometry.Parse("M0,8 C-16,-3 -7,-13 0,-5 C7,-13 16,-3 0,8 Z");

	private static readonly Brush Pink = new SolidColorBrush(Color.FromRgb(byte.MaxValue, 90, 122));

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(33L)
	};

	private readonly Stopwatch _c = Stopwatch.StartNew();

	public HeartEyes()
	{
		_t.Tick += delegate
		{
			if (_c.Elapsed.TotalSeconds > 30.0)
			{
				_t.Stop();
			}
			InvalidateVisual();
		};
		base.Loaded += delegate
		{
			_t.Start();
		};
		base.Unloaded += delegate
		{
			_t.Stop();
		};
	}

	protected override void OnRender(DrawingContext dc)
	{
		double totalSeconds = _c.Elapsed.TotalSeconds;
		double num = 0.72 + 0.07 * Math.Max(0.0, Math.Sin(totalSeconds * 6.0));
		double num2 = ((Math.Sin(totalSeconds * 2.0) > 0.985) ? 0.15 : 1.0);
		int[] array = new int[2] { -1, 1 };
		foreach (int num3 in array)
		{
			Matrix identity = Matrix.Identity;
			identity.Scale(num, num * num2);
			identity.Translate(base.ActualWidth / 2.0 + (double)num3 * 8.5, base.ActualHeight / 2.0 + 1.5);
			dc.PushTransform(new MatrixTransform(identity));
			dc.DrawGeometry(Pink, null, H);
			dc.Pop();
		}
	}
}
