using System;
using System.Windows;
using System.Windows.Media;

namespace VisualWinda;

public sealed class RingProgress : FrameworkElement
{
	public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register("Progress", typeof(double), typeof(RingProgress), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

	public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register("Thickness", typeof(double), typeof(RingProgress), new FrameworkPropertyMetadata(8.0, FrameworkPropertyMetadataOptions.AffectsRender));

	public static readonly DependencyProperty RingBrushProperty = DependencyProperty.Register("RingBrush", typeof(Brush), typeof(RingProgress), new FrameworkPropertyMetadata(Brushes.Orange, FrameworkPropertyMetadataOptions.AffectsRender));

	public static readonly DependencyProperty TrackProperty = DependencyProperty.Register("Track", typeof(Brush), typeof(RingProgress), new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));

	public double Progress
	{
		get
		{
			return (double)GetValue(ProgressProperty);
		}
		set
		{
			SetValue(ProgressProperty, value);
		}
	}

	public double Thickness
	{
		get
		{
			return (double)GetValue(ThicknessProperty);
		}
		set
		{
			SetValue(ThicknessProperty, value);
		}
	}

	public Brush RingBrush
	{
		get
		{
			return (Brush)GetValue(RingBrushProperty);
		}
		set
		{
			SetValue(RingBrushProperty, value);
		}
	}

	public Brush Track
	{
		get
		{
			return (Brush)GetValue(TrackProperty);
		}
		set
		{
			SetValue(TrackProperty, value);
		}
	}

	protected override void OnRender(DrawingContext dc)
	{
		double num = Math.Min(base.ActualWidth, base.ActualHeight);
		if (num <= 0.0)
		{
			return;
		}
		double num2 = (num - Thickness) / 2.0;
		Point center = new Point(base.ActualWidth / 2.0, base.ActualHeight / 2.0);
		dc.DrawEllipse(null, new Pen(Track, Thickness), center, num2, num2);
		double num3 = Math.Clamp(Progress, 0.0, 1.0);
		if (!(num3 <= 0.0))
		{
			Pen pen = new Pen(RingBrush, Thickness)
			{
				StartLineCap = PenLineCap.Round,
				EndLineCap = PenLineCap.Round
			};
			if (num3 >= 0.999)
			{
				dc.DrawEllipse(null, pen, center, num2, num2);
				return;
			}
			double num4 = num3 * 2.0 * Math.PI;
			Point startPoint = new Point(center.X, center.Y - num2);
			Point point = new Point(center.X + num2 * Math.Sin(num4), center.Y - num2 * Math.Cos(num4));
			PathFigure pathFigure = new PathFigure
			{
				StartPoint = startPoint,
				IsClosed = false
			};
			pathFigure.Segments.Add(new ArcSegment(point, new Size(num2, num2), 0.0, num3 > 0.5, SweepDirection.Clockwise, isStroked: true));
			PathGeometry pathGeometry = new PathGeometry();
			pathGeometry.Figures.Add(pathFigure);
			dc.DrawGeometry(null, pen, pathGeometry);
		}
	}
}
