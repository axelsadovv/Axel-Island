using System;
using System.Windows;
using System.Windows.Media;

namespace VisualWinda;

public sealed class AnalogFace : FrameworkElement
{
	protected override void OnRender(DrawingContext dc)
	{
		double num = Math.Min(base.ActualWidth, base.ActualHeight) / 2.0;
		Point c = new Point(base.ActualWidth / 2.0, base.ActualHeight / 2.0);
		Brush brush = (Brush)FindResource("FgBrush");
		Brush brush2 = (Brush)FindResource("FgFaintBrush");
		Brush brush3 = (Brush)FindResource("AccentBrush");
		for (int i = 0; i < 60; i++)
		{
			double num2 = (double)i * Math.PI / 30.0;
			bool flag = i % 5 == 0;
			Point point = new Point(c.X + Math.Sin(num2) * (num - 3.0), c.Y - Math.Cos(num2) * (num - 3.0));
			Point point2 = new Point(c.X + Math.Sin(num2) * (num - (double)(flag ? 13 : 7)), c.Y - Math.Cos(num2) * (num - (double)(flag ? 13 : 7)));
			dc.DrawLine(new Pen(flag ? brush : brush2, flag ? 2.4 : 1.0)
			{
				StartLineCap = PenLineCap.Round,
				EndLineCap = PenLineCap.Round
			}, point, point2);
		}
		DateTime now = DateTime.Now;
		Hand(((double)(now.Hour % 12) + (double)now.Minute / 60.0) * 30.0, num * 0.5, 5.0, brush);
		Hand(((double)now.Minute + (double)now.Second / 60.0) * 6.0, num * 0.74, 3.5, brush);
		Hand(now.Second * 6, num * 0.82, 1.6, brush3, num * 0.16);
		dc.DrawEllipse(brush3, null, c, 4.5, 4.5);
		dc.DrawEllipse((Brush)FindResource("IslandBrush"), null, c, 1.8, 1.8);
		void Hand(double angle, double len, double width, Brush b, double back = 0.0)
		{
			double num3 = angle * Math.PI / 180.0;
			dc.DrawLine(new Pen(b, width)
			{
				StartLineCap = PenLineCap.Round,
				EndLineCap = PenLineCap.Round
			}, new Point(c.X - Math.Sin(num3) * back, c.Y + Math.Cos(num3) * back), new Point(c.X + Math.Sin(num3) * len, c.Y - Math.Cos(num3) * len));
		}
	}
}
