using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace VisualWinda;

public sealed class Sparkline : FrameworkElement
{
	public List<double> Values = new List<double>();

	public double Max = 100.0;

	public Color Color = ThemeManager.C("#0A84FF");

	protected override void OnRender(DrawingContext dc)
	{
		if (Values.Count < 2 || base.ActualWidth < 2.0)
		{
			return;
		}
		double actualWidth = base.ActualWidth;
		double actualHeight = base.ActualHeight;
		double num = Math.Max(Max, Values.Max() * 1.1);
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(new Point(0.0, actualHeight), isFilled: true, isClosed: true);
			for (int i = 0; i < Values.Count; i++)
			{
				streamGeometryContext.LineTo(new Point((double)i * actualWidth / (double)(Values.Count - 1), actualHeight - Values[i] / num * actualHeight), isStroked: true, isSmoothJoin: true);
			}
			streamGeometryContext.LineTo(new Point(actualWidth, actualHeight), isStroked: true, isSmoothJoin: false);
		}
		LinearGradientBrush brush = new LinearGradientBrush(Color.FromArgb(90, Color.R, Color.G, Color.B), Color.FromArgb(0, Color.R, Color.G, Color.B), 90.0);
		dc.DrawGeometry(brush, null, streamGeometry);
		StreamGeometry streamGeometry2 = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext2 = streamGeometry2.Open())
		{
			streamGeometryContext2.BeginFigure(new Point(0.0, actualHeight - Values[0] / num * actualHeight), isFilled: false, isClosed: false);
			for (int j = 1; j < Values.Count; j++)
			{
				streamGeometryContext2.LineTo(new Point((double)j * actualWidth / (double)(Values.Count - 1), actualHeight - Values[j] / num * actualHeight), isStroked: true, isSmoothJoin: true);
			}
		}
		dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color), 1.6)
		{
			LineJoin = PenLineJoin.Round
		}, streamGeometry2);
	}

	public void Push(double v, int keep = 40)
	{
		Values.Add(v);
		while (Values.Count > keep)
		{
			Values.RemoveAt(0);
		}
		InvalidateVisual();
	}
}
