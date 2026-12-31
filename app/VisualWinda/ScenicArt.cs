using System;
using System.Windows;
using System.Windows.Media;

namespace VisualWinda;

public sealed class ScenicArt : FrameworkElement
{
	private static Color C(string s)
	{
		return (Color)ColorConverter.ConvertFromString(s);
	}

	private static Brush Frz(Brush b)
	{
		b.Freeze();
		return b;
	}

	private static Geometry Ridge(double w, double h, double baseY, (double x, double y)[] pts)
	{
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(new Point(0.0, h), isFilled: true, isClosed: true);
			streamGeometryContext.LineTo(new Point(0.0, baseY * h), isStroked: true, isSmoothJoin: true);
			for (int i = 0; i < pts.Length; i++)
			{
				var (num, num2) = pts[i];
				streamGeometryContext.LineTo(new Point(num * w, num2 * h), isStroked: true, isSmoothJoin: true);
			}
			streamGeometryContext.LineTo(new Point(w, baseY * h), isStroked: true, isSmoothJoin: true);
			streamGeometryContext.LineTo(new Point(w, h), isStroked: true, isSmoothJoin: true);
		}
		streamGeometry.Freeze();
		return streamGeometry;
	}

	private static Geometry Pine(double x, double bottom, double height)
	{
		StreamGeometry streamGeometry = new StreamGeometry();
		double num = height * 0.42;
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(new Point(x, bottom - height), isFilled: true, isClosed: true);
			for (int i = 1; i <= 4; i++)
			{
				double y = bottom - height + height * 0.24 * (double)i;
				double num2 = num * (0.32 + 0.17 * (double)i);
				streamGeometryContext.LineTo(new Point(x + num2 / 2.0, y), isStroked: true, isSmoothJoin: true);
				if (i < 4)
				{
					streamGeometryContext.LineTo(new Point(x + num2 / 4.0, y), isStroked: true, isSmoothJoin: true);
				}
			}
			streamGeometryContext.LineTo(new Point(x + num * 0.06, bottom - height * 0.04), isStroked: true, isSmoothJoin: true);
			streamGeometryContext.LineTo(new Point(x + num * 0.06, bottom), isStroked: true, isSmoothJoin: true);
			streamGeometryContext.LineTo(new Point(x - num * 0.06, bottom), isStroked: true, isSmoothJoin: true);
			streamGeometryContext.LineTo(new Point(x - num * 0.06, bottom - height * 0.04), isStroked: true, isSmoothJoin: true);
			for (int num3 = 4; num3 >= 1; num3--)
			{
				double y2 = bottom - height + height * 0.24 * (double)num3;
				double num4 = num * (0.32 + 0.17 * (double)num3);
				if (num3 < 4)
				{
					streamGeometryContext.LineTo(new Point(x - num4 / 4.0, y2), isStroked: true, isSmoothJoin: true);
				}
				streamGeometryContext.LineTo(new Point(x - num4 / 2.0, y2), isStroked: true, isSmoothJoin: true);
			}
		}
		streamGeometry.Freeze();
		return streamGeometry;
	}

	protected override void OnRender(DrawingContext dc)
	{
		double actualWidth = base.ActualWidth;
		double actualHeight = base.ActualHeight;
		if (actualWidth < 10.0 || actualHeight < 10.0)
		{
			return;
		}
		Rect rectangle = new Rect(0.0, 0.0, actualWidth, actualHeight);
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush
		{
			StartPoint = new Point(0.0, 0.0),
			EndPoint = new Point(0.0, 1.0)
		};
		linearGradientBrush.GradientStops.Add(new GradientStop(C("#0A1030"), 0.0));
		linearGradientBrush.GradientStops.Add(new GradientStop(C("#23275E"), 0.38));
		linearGradientBrush.GradientStops.Add(new GradientStop(C("#6A4A8C"), 0.58));
		linearGradientBrush.GradientStops.Add(new GradientStop(C("#E58A7A"), 0.72));
		linearGradientBrush.GradientStops.Add(new GradientStop(C("#FFC48A"), 0.78));
		dc.DrawRectangle(Frz(linearGradientBrush), null, rectangle);
		Random random = new Random(7);
		for (int i = 0; i < 70; i++)
		{
			double x = random.NextDouble() * actualWidth;
			double num = random.NextDouble() * actualHeight * 0.5;
			double num2 = 0.4 + random.NextDouble() * random.NextDouble() * 1.3;
			byte a = (byte)(90.0 + (double)random.Next(150) * (1.0 - num / (actualHeight * 0.5)));
			dc.DrawEllipse(Frz(new SolidColorBrush(Color.FromArgb(a, byte.MaxValue, byte.MaxValue, byte.MaxValue))), null, new Point(x, num), num2, num2);
		}
		RadialGradientBrush b = new RadialGradientBrush(Color.FromArgb(170, byte.MaxValue, 196, 120), Color.FromArgb(0, byte.MaxValue, 150, 110))
		{
			Center = new Point(0.5, 0.5),
			GradientOrigin = new Point(0.5, 0.5)
		};
		dc.DrawEllipse(Frz(b), null, new Point(actualWidth * 0.66, actualHeight * 0.76), actualWidth * 0.42, actualHeight * 0.3);
		RadialGradientBrush b2 = new RadialGradientBrush(Color.FromArgb(90, byte.MaxValue, 240, 210), Color.FromArgb(0, byte.MaxValue, 240, 210));
		dc.DrawEllipse(Frz(b2), null, new Point(actualWidth * 0.22, actualHeight * 0.2), actualWidth * 0.11, actualWidth * 0.11);
		dc.DrawEllipse(Frz(new SolidColorBrush(C("#FFF3D6"))), null, new Point(actualWidth * 0.22, actualHeight * 0.2), actualWidth * 0.038, actualWidth * 0.038);
		dc.DrawEllipse(Frz(new SolidColorBrush(Color.FromArgb(40, 200, 180, 150))), null, new Point(actualWidth * 0.212, actualHeight * 0.19), actualWidth * 0.008, actualWidth * 0.008);
		dc.DrawEllipse(Frz(new SolidColorBrush(Color.FromArgb(35, 200, 180, 150))), null, new Point(actualWidth * 0.232, actualHeight * 0.212), actualWidth * 0.006, actualWidth * 0.006);
		(double, double)[] pts = new(double, double)[14]
		{
			(0.0, 0.6),
			(0.08, 0.55),
			(0.16, 0.47),
			(0.22, 0.52),
			(0.31, 0.4),
			(0.38, 0.49),
			(0.46, 0.44),
			(0.55, 0.53),
			(0.63, 0.45),
			(0.72, 0.36),
			(0.8, 0.47),
			(0.88, 0.42),
			(0.95, 0.5),
			(1.0, 0.48)
		};
		Geometry geometry = Ridge(actualWidth, actualHeight, 0.6, pts);
		dc.DrawGeometry(Frz(new LinearGradientBrush(C("#5A4C8E"), C("#8A6A9E"), 90.0)), null, geometry);
		Brush brush = Frz(new LinearGradientBrush(Color.FromArgb(235, byte.MaxValue, byte.MaxValue, byte.MaxValue), Color.FromArgb(0, byte.MaxValue, byte.MaxValue, byte.MaxValue), 90.0)
		{
			EndPoint = new Point(0.0, 1.0)
		});
		(double, double)[] array = new(double, double)[6]
		{
			(0.31, 0.4),
			(0.72, 0.36),
			(0.16, 0.47),
			(0.88, 0.42),
			(0.46, 0.44),
			(0.63, 0.45)
		};
		for (int j = 0; j < array.Length; j++)
		{
			(double, double) tuple = array[j];
			double item = tuple.Item1;
			double item2 = tuple.Item2;
			StreamGeometry streamGeometry = new StreamGeometry();
			double num3 = item * actualWidth;
			double num4 = item2 * actualHeight;
			double num5 = actualHeight * 0.06;
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				streamGeometryContext.BeginFigure(new Point(num3, num4), isFilled: true, isClosed: true);
				streamGeometryContext.LineTo(new Point(num3 + num5 * 0.9, num4 + num5), isStroked: true, isSmoothJoin: true);
				streamGeometryContext.LineTo(new Point(num3 + num5 * 0.35, num4 + num5 * 0.75), isStroked: true, isSmoothJoin: true);
				streamGeometryContext.LineTo(new Point(num3, num4 + num5 * 0.95), isStroked: true, isSmoothJoin: true);
				streamGeometryContext.LineTo(new Point(num3 - num5 * 0.4, num4 + num5 * 0.7), isStroked: true, isSmoothJoin: true);
				streamGeometryContext.LineTo(new Point(num3 - num5 * 0.85, num4 + num5), isStroked: true, isSmoothJoin: true);
			}
			streamGeometry.Freeze();
			dc.DrawGeometry(brush, null, streamGeometry);
		}
		Geometry geometry2 = Ridge(actualWidth, actualHeight, 0.72, new(double, double)[11]
		{
			(0.0, 0.62),
			(0.1, 0.58),
			(0.2, 0.64),
			(0.3, 0.55),
			(0.42, 0.66),
			(0.52, 0.6),
			(0.6, 0.67),
			(0.7, 0.57),
			(0.82, 0.65),
			(0.92, 0.59),
			(1.0, 0.63)
		});
		dc.DrawGeometry(Frz(new LinearGradientBrush(C("#2E2A5E"), C("#463A72"), 90.0)), null, geometry2);
		Rect rectangle2 = new Rect(0.0, actualHeight * 0.72, actualWidth, actualHeight * 0.12);
		LinearGradientBrush linearGradientBrush2 = new LinearGradientBrush
		{
			StartPoint = new Point(0.0, 0.0),
			EndPoint = new Point(0.0, 1.0)
		};
		linearGradientBrush2.GradientStops.Add(new GradientStop(C("#F0A887"), 0.0));
		linearGradientBrush2.GradientStops.Add(new GradientStop(C("#7C5A97"), 0.5));
		linearGradientBrush2.GradientStops.Add(new GradientStop(C("#2C2C63"), 1.0));
		dc.DrawRectangle(Frz(linearGradientBrush2), null, rectangle2);
		Pen pen = new Pen(Frz(new SolidColorBrush(Color.FromArgb(110, byte.MaxValue, 230, 200))), Math.Max(1.0, actualHeight * 0.006))
		{
			StartLineCap = PenLineCap.Round,
			EndLineCap = PenLineCap.Round
		};
		pen.Freeze();
		Random random2 = new Random(3);
		for (int k = 0; k < 7; k++)
		{
			double y = actualHeight * (0.735 + (double)k * 0.014);
			double num6 = actualWidth * (0.16 - (double)k * 0.017) * (0.8 + random2.NextDouble() * 0.4);
			double num7 = actualWidth * 0.66 - num6 / 2.0 + (random2.NextDouble() - 0.5) * actualWidth * 0.04;
			dc.DrawLine(pen, new Point(num7, y), new Point(num7 + num6, y));
		}
		StreamGeometry streamGeometry2 = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext2 = streamGeometry2.Open())
		{
			streamGeometryContext2.BeginFigure(new Point(0.0, actualHeight), isFilled: true, isClosed: true);
			streamGeometryContext2.LineTo(new Point(0.0, actualHeight * 0.82), isStroked: true, isSmoothJoin: true);
			streamGeometryContext2.BezierTo(new Point(actualWidth * 0.25, actualHeight * 0.79), new Point(actualWidth * 0.45, actualHeight * 0.86), new Point(actualWidth * 0.62, actualHeight * 0.84), isStroked: true, isSmoothJoin: true);
			streamGeometryContext2.BezierTo(new Point(actualWidth * 0.78, actualHeight * 0.82), new Point(actualWidth * 0.9, actualHeight * 0.8), new Point(actualWidth, actualHeight * 0.81), isStroked: true, isSmoothJoin: true);
			streamGeometryContext2.LineTo(new Point(actualWidth, actualHeight), isStroked: true, isSmoothJoin: true);
		}
		streamGeometry2.Freeze();
		dc.DrawGeometry(Frz(new LinearGradientBrush(C("#E9EEFA"), C("#AFBBDA"), 90.0)), null, streamGeometry2);
		Brush brush2 = Frz(new LinearGradientBrush(C("#1A1E44"), C("#0E1130"), 90.0));
		Brush brush3 = Frz(new SolidColorBrush(Color.FromArgb(170, 240, 245, byte.MaxValue)));
		(double, double, double)[] array2 = new(double, double, double)[6]
		{
			(0.05, 0.86, 0.34),
			(0.12, 0.84, 0.25),
			(0.18, 0.85, 0.18),
			(0.86, 0.84, 0.3),
			(0.93, 0.85, 0.38),
			(0.79, 0.83, 0.17)
		};
		for (int j = 0; j < array2.Length; j++)
		{
			var (num8, num9, num10) = array2[j];
			dc.DrawGeometry(brush2, null, Pine(num8 * actualWidth, num9 * actualHeight, num10 * actualHeight));
			dc.DrawEllipse(brush3, null, new Point(num8 * actualWidth, num9 * actualHeight - num10 * actualHeight * 0.52), num10 * actualHeight * 0.09, num10 * actualHeight * 0.025);
		}
		RadialGradientBrush b3 = new RadialGradientBrush(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(70, 0, 0, 20))
		{
			RadiusX = 0.75,
			RadiusY = 0.75
		};
		dc.DrawRectangle(Frz(b3), null, rectangle);
	}
}
