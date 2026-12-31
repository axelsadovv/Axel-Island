using System;
using System.Windows;
using System.Windows.Media;

namespace VisualWinda;

public sealed class VolTicks : FrameworkElement
{
	protected override void OnRender(DrawingContext dc)
	{
		Pen pen = new Pen((TryFindResource("FgFaintBrush") as Brush) ?? Brushes.Gray, 1.0);
		pen.Freeze();
		for (int i = 0; i <= 10; i++)
		{
			double x = Math.Round((double)i * base.ActualWidth / 10.0) + 0.5;
			double num = ((i % 5 == 0) ? base.ActualHeight : (base.ActualHeight * 0.55));
			dc.DrawLine(pen, new Point(x, base.ActualHeight - num), new Point(x, base.ActualHeight));
		}
	}
}
