using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace VisualWinda;

internal sealed class CountRing : FrameworkElement
{
	private int _n;

	private DateTime _till;

	private static readonly Pen Track = Mk("#40FF4D4D");

	private static readonly Pen Red = Mk("#FF4D4D");

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(33L)
	};

	private static Pen Mk(string c)
	{
		Pen pen = new Pen(new SolidColorBrush((Color)ColorConverter.ConvertFromString(c)), 3.0);
		pen.StartLineCap = PenLineCap.Round;
		pen.EndLineCap = PenLineCap.Round;
		pen.Freeze();
		return pen;
	}

	public CountRing()
	{
		_t.Tick += delegate
		{
			if (DateTime.Now > _till.AddSeconds(1.0))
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

	public void Set(int n)
	{
		_n = n;
		_till = DateTime.Now.AddSeconds(1.0);
		InvalidateVisual();
	}

	protected override void OnRender(DrawingContext dc)
	{
		double num = 13.0;
		double num2 = base.ActualWidth / 2.0;
		double num3 = base.ActualHeight / 2.0;
		double num4 = Math.Clamp((_till - DateTime.Now).TotalSeconds, 0.0, 0.999);
		dc.DrawEllipse(null, Track, new Point(num2, num3), num, num);
		if (num4 > 0.01)
		{
			double num5 = num4 * Math.PI * 2.0;
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				streamGeometryContext.BeginFigure(new Point(num2, num3 - num), isFilled: false, isClosed: false);
				streamGeometryContext.ArcTo(new Point(num2 + Math.Sin(num5) * num, num3 - Math.Cos(num5) * num), new Size(num, num), 0.0, num4 > 0.5, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
			}
			streamGeometry.Freeze();
			dc.DrawGeometry(null, Red, streamGeometry);
		}
		FormattedText formattedText = new FormattedText(_n.ToString(), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), 13.0, (TryFindResource("FgBrush") as Brush) ?? Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
		dc.DrawText(formattedText, new Point(num2 - formattedText.Width / 2.0, num3 - formattedText.Height / 2.0));
	}
}
