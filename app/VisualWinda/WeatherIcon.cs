using System;
using System.Windows;
using System.Windows.Media;

namespace VisualWinda;

public sealed class WeatherIcon : FrameworkElement
{
	public static readonly DependencyProperty KindProperty = DependencyProperty.Register("Kind", typeof(WeatherKind), typeof(WeatherIcon), new FrameworkPropertyMetadata(WeatherKind.Sun, FrameworkPropertyMetadataOptions.AffectsRender));

	private static readonly Brush Sun = Frz(new SolidColorBrush(Color.FromRgb(byte.MaxValue, 204, 0)));

	private static readonly Brush MoonB = Frz(new SolidColorBrush(Color.FromRgb(232, 228, 208)));

	private static readonly Brush CloudB = Frz(new SolidColorBrush(Color.FromRgb(217, 222, 230)));

	private static readonly Brush CloudDark = Frz(new SolidColorBrush(Color.FromRgb(154, 163, 176)));

	private new static readonly Brush Drop = Frz(new SolidColorBrush(Color.FromRgb(90, 200, 250)));

	private static readonly Brush Bolt = Frz(new SolidColorBrush(Color.FromRgb(byte.MaxValue, 214, 10)));

	public WeatherKind Kind
	{
		get
		{
			return (WeatherKind)GetValue(KindProperty);
		}
		set
		{
			SetValue(KindProperty, value);
		}
	}

	private static Brush Frz(Brush b)
	{
		b.Freeze();
		return b;
	}

	protected override void OnRender(DrawingContext dc)
	{
		double num = Math.Min(base.ActualWidth, base.ActualHeight);
		if (num <= 0.0)
		{
			return;
		}
		double offsetX = (base.ActualWidth - num) / 2.0;
		double offsetY = (base.ActualHeight - num) / 2.0;
		dc.PushTransform(new TranslateTransform(offsetX, offsetY));
		switch (Kind)
		{
		case WeatherKind.Sun:
			DrawSun(dc, num / 2.0, num / 2.0, num * 0.22, num);
			break;
		case WeatherKind.Moon:
			DrawMoon(dc, num / 2.0, num / 2.0, num * 0.32);
			break;
		case WeatherKind.PartlyCloudy:
			DrawSun(dc, num * 0.36, num * 0.36, num * 0.17, num * 0.75);
			DrawCloud(dc, num, num * 0.08, num * 0.18, CloudB);
			break;
		case WeatherKind.PartlyCloudyNight:
			DrawMoon(dc, num * 0.36, num * 0.34, num * 0.22);
			DrawCloud(dc, num, num * 0.08, num * 0.18, CloudB);
			break;
		case WeatherKind.Cloud:
			DrawCloud(dc, num, 0.0, 0.04 * num, CloudB);
			break;
		case WeatherKind.Fog:
		{
			DrawCloud(dc, num, 0.0, -0.06 * num, CloudDark);
			Pen pen2 = new Pen(CloudB, num * 0.06)
			{
				StartLineCap = PenLineCap.Round,
				EndLineCap = PenLineCap.Round
			};
			dc.DrawLine(pen2, new Point(num * 0.18, num * 0.78), new Point(num * 0.82, num * 0.78));
			dc.DrawLine(pen2, new Point(num * 0.28, num * 0.9), new Point(num * 0.72, num * 0.9));
			break;
		}
		case WeatherKind.Drizzle:
		case WeatherKind.Rain:
		{
			DrawCloud(dc, num, 0.0, -0.1 * num, CloudB);
			Pen pen = new Pen(Drop, num * 0.07)
			{
				StartLineCap = PenLineCap.Round,
				EndLineCap = PenLineCap.Round
			};
			int num2 = ((Kind == WeatherKind.Rain) ? 3 : 2);
			for (int j = 0; j < num2; j++)
			{
				double num3 = num * (0.32 + (double)j * ((num2 == 3) ? 0.18 : 0.26));
				dc.DrawLine(pen, new Point(num3, num * 0.72), new Point(num3 - num * 0.06, num * 0.9));
			}
			break;
		}
		case WeatherKind.Snow:
		{
			DrawCloud(dc, num, 0.0, -0.1 * num, CloudB);
			for (int i = 0; i < 3; i++)
			{
				dc.DrawEllipse(Brushes.White, null, new Point(num * (0.3 + (double)i * 0.2), num * ((i == 1) ? 0.86 : 0.78)), num * 0.05, num * 0.05);
			}
			break;
		}
		case WeatherKind.Storm:
		{
			DrawCloud(dc, num, 0.0, -0.1 * num, CloudDark);
			Geometry geometry = Geometry.Parse(FormattableString.Invariant($"M{num * 0.52},{num * 0.6} L{num * 0.38},{num * 0.82} L{num * 0.5},{num * 0.82} L{num * 0.42},{num * 0.98} L{num * 0.64},{num * 0.74} L{num * 0.52},{num * 0.74} L{num * 0.6},{num * 0.6} Z"));
			dc.DrawGeometry(Bolt, null, geometry);
			break;
		}
		}
		dc.Pop();
	}

	private static void DrawSun(DrawingContext dc, double cx, double cy, double r, double s)
	{
		Pen pen = new Pen(Sun, s * 0.07)
		{
			StartLineCap = PenLineCap.Round,
			EndLineCap = PenLineCap.Round
		};
		for (int i = 0; i < 8; i++)
		{
			double num = (double)i * Math.PI / 4.0;
			dc.DrawLine(pen, new Point(cx + Math.Cos(num) * r * 1.45, cy + Math.Sin(num) * r * 1.45), new Point(cx + Math.Cos(num) * r * 1.95, cy + Math.Sin(num) * r * 1.95));
		}
		dc.DrawEllipse(Sun, null, new Point(cx, cy), r, r);
	}

	private static void DrawMoon(DrawingContext dc, double cx, double cy, double r)
	{
		EllipseGeometry geometry = new EllipseGeometry(new Point(cx, cy), r, r);
		EllipseGeometry geometry2 = new EllipseGeometry(new Point(cx + r * 0.55, cy - r * 0.35), r * 0.85, r * 0.85);
		dc.DrawGeometry(MoonB, null, new CombinedGeometry(GeometryCombineMode.Exclude, geometry, geometry2));
	}

	private static void DrawCloud(DrawingContext dc, double s, double dx, double dy, Brush b)
	{
		GeometryGroup geometryGroup = new GeometryGroup
		{
			FillRule = FillRule.Nonzero
		};
		geometryGroup.Children.Add(new EllipseGeometry(new Point(s * 0.36 + dx, s * 0.6 + dy), s * 0.17, s * 0.15));
		geometryGroup.Children.Add(new EllipseGeometry(new Point(s * 0.55 + dx, s * 0.5 + dy), s * 0.22, s * 0.22));
		geometryGroup.Children.Add(new EllipseGeometry(new Point(s * 0.72 + dx, s * 0.62 + dy), s * 0.15, s * 0.13));
		geometryGroup.Children.Add(new RectangleGeometry(new Rect(s * 0.36 + dx, s * 0.56 + dy, s * 0.36, s * 0.19)));
		dc.DrawGeometry(b, null, geometryGroup);
	}
}
