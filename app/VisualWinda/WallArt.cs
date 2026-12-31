using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VisualWinda;

public static class WallArt
{
	private readonly record struct Pal(Color Bg, Color Bg2, Color Acc, Color Acc2, Color Acc3, bool Light, double W, double H)
	{
		public double S => H / 1080.0;
	}

	private static Brush _grain;

	public static readonly (string id, string name)[] Styles = new(string, string)[14]
	{
		("glow", "Свечение"),
		("aurora", "Северное сияние"),
		("hills", "Горы"),
		("space", "Космос"),
		("retro", "Ретро"),
		("sea", "Закат на море"),
		("waves", "Волны"),
		("forest", "Туманный лес"),
		("city", "Ночной город"),
		("dunes", "Дюны"),
		("crystals", "Кристаллы"),
		("bokeh", "Огоньки"),
		("silk", "Шёлк"),
		("mesh", "Градиент")
	};

	private static Color Opaque(string s)
	{
		Color color = ThemeManager.C(s);
		return Color.FromRgb(color.R, color.G, color.B);
	}

	private static Color Mix(Color a, Color b, double k)
	{
		return Color.FromRgb((byte)((double)(int)a.R + (double)(b.R - a.R) * k), (byte)((double)(int)a.G + (double)(b.G - a.G) * k), (byte)((double)(int)a.B + (double)(b.B - a.B) * k));
	}

	private static Color A(Color c, double a)
	{
		return Color.FromArgb((byte)Math.Clamp(a * 255.0, 0.0, 255.0), c.R, c.G, c.B);
	}

	private static double HueOf(Color c)
	{
		double num = (double)(int)c.R / 255.0;
		double num2 = (double)(int)c.G / 255.0;
		double num3 = (double)(int)c.B / 255.0;
		double num4 = Math.Max(num, Math.Max(num2, num3));
		double num5 = Math.Min(num, Math.Min(num2, num3));
		double num6 = num4 - num5;
		if (num6 < 1E-06)
		{
			return -1.0;
		}
		return ((num4 == num) ? ((num2 - num3) / num6 + (double)((num2 < num3) ? 6 : 0)) : ((num4 == num2) ? ((num3 - num) / num6 + 2.0) : ((num - num2) / num6 + 4.0))) * 60.0;
	}

	private static Color Hue(Color c, double deg)
	{
		double num = (double)(int)c.R / 255.0;
		double num2 = (double)(int)c.G / 255.0;
		double num3 = (double)(int)c.B / 255.0;
		double num4 = Math.Max(num, Math.Max(num2, num3));
		double num5 = Math.Min(num, Math.Min(num2, num3));
		double num6 = (num4 + num5) / 2.0;
		double num7 = 0.0;
		double num8 = 0.0;
		if (num4 != num5)
		{
			double num9 = num4 - num5;
			num8 = ((num6 > 0.5) ? (num9 / (2.0 - num4 - num5)) : (num9 / (num4 + num5)));
			num7 = ((num4 == num) ? ((num2 - num3) / num9 + (double)((num2 < num3) ? 6 : 0)) : ((num4 == num2) ? ((num3 - num) / num9 + 2.0) : ((num - num2) / num9 + 4.0)));
			num7 *= 60.0;
		}
		num7 = ((num7 + deg) % 360.0 + 360.0) % 360.0;
		double num10 = ((num6 < 0.5) ? (num6 * (1.0 + num8)) : (num6 + num8 - num6 * num8));
		double p2 = 2.0 * num6 - num10;
		double num11 = num7 / 360.0;
		return Color.FromRgb((byte)(C2(p2, num10, num11 + 1.0 / 3.0) * 255.0), (byte)(C2(p2, num10, num11) * 255.0), (byte)(C2(p2, num10, num11 - 1.0 / 3.0) * 255.0));
		static double C2(double p, double q, double t)
		{
			t = (t + 1.0) % 1.0;
			if (!(t < 1.0 / 6.0))
			{
				if (!(t < 0.5))
				{
					if (!(t < 2.0 / 3.0))
					{
						return p;
					}
					return p + (q - p) * (2.0 / 3.0 - t) * 6.0;
				}
				return q;
			}
			return p + (q - p) * 6.0 * t;
		}
	}

	public static BitmapSource Render(ThemeDef t, string style, int w, int h)
	{
		DrawingVisual drawingVisual = new DrawingVisual();
		using (DrawingContext dc = drawingVisual.RenderOpen())
		{
			Draw(dc, t, style, w, h);
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(w, h, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(drawingVisual);
		renderTargetBitmap.Freeze();
		return renderTargetBitmap;
	}

	private static void Draw(DrawingContext dc, ThemeDef t, string style, double w, double h)
	{
		DrawingContext dc2 = dc;
		bool light = t.Light;
		Color color = Opaque(t.Bg);
		Color color2 = Opaque(t.Bg2);
		Color color3 = Opaque(t.Accent);
		if (!light)
		{
			color = Mix(color, Colors.Black, 0.2);
		}
		double num = HueOf(color3);
		int num2;
		Color color4;
		if (num >= 15.0)
		{
			num2 = ((num <= 75.0) ? 1 : 0);
			if (num2 != 0)
			{
				color4 = Hue(color3, -38.0);
				goto IL_009a;
			}
		}
		else
		{
			num2 = 0;
		}
		color4 = Hue(color3, 24.0);
		goto IL_009a;
		IL_009a:
		Color color5 = color4;
		Color color6 = ((num2 != 0) ? Hue(color3, -18.0) : Hue(color3, -24.0));
		Random random = new Random(7);
		Rect rectangle = new Rect(0.0, 0.0, w, h);
		if (DrawMore(dc2, style, new Pal(color, color2, color3, color5, color6, light, w, h)))
		{
			dc2.DrawRectangle(Grain(), null, rectangle);
			return;
		}
		if (!(style == "waves"))
		{
			if (style == "hills")
			{
				Color color7 = Mix(color2, color3, light ? 0.3 : 0.38);
				LinearGradientBrush linearGradientBrush = new LinearGradientBrush
				{
					StartPoint = new Point(0.0, 0.0),
					EndPoint = new Point(0.0, 1.0)
				};
				linearGradientBrush.GradientStops.Add(new GradientStop(color, 0.0));
				linearGradientBrush.GradientStops.Add(new GradientStop(Mix(color, color2, 0.6), 0.35));
				linearGradientBrush.GradientStops.Add(new GradientStop(color7, 0.62));
				linearGradientBrush.GradientStops.Add(new GradientStop(color, 1.0));
				dc2.DrawRectangle(linearGradientBrush, null, rectangle);
				if (!light)
				{
					for (int i = 0; i < 180; i++)
					{
						double x = random.NextDouble() * w;
						double y = Math.Pow(random.NextDouble(), 1.6) * h * 0.5;
						double num3 = (0.6 + random.NextDouble() * 1.3) * h / 1080.0;
						dc2.DrawEllipse(new SolidColorBrush(A(Colors.White, 0.25 + random.NextDouble() * 0.5)), null, new Point(x, y), num3, num3);
					}
				}
				double num4 = w * 0.7;
				double num5 = h * 0.4;
				double num6 = h * 0.075;
				Blob(num4, num5, num6 * 7.0, color3, light ? 0.25 : 0.3);
				Blob(num4, num5, num6 * 1.9, Mix(color3, Colors.White, 0.4), 0.35);
				dc2.DrawEllipse(new RadialGradientBrush(Mix(color3, Colors.White, 0.6), Mix(color3, Colors.White, 0.25)), null, new Point(num4, num5), num6, num6);
				for (int j = 0; j < 5; j++)
				{
					double num7 = h * (0.62 + (double)j * 0.075);
					double num8 = h * (0.26 - (double)j * 0.04);
					int num9 = 129;
					double[] array = new double[num9];
					Random random2 = new Random(11 + j * 5);
					array[0] = random2.NextDouble();
					array[num9 - 1] = random2.NextDouble();
					int num10 = num9 - 1;
					int num11 = 1;
					while (num10 > 1)
					{
						for (int k = 0; k + num10 < num9; k += num10)
						{
							array[k + num10 / 2] = (array[k] + array[k + num10]) / 2.0 + (random2.NextDouble() - 0.5) * 1.4 / Math.Pow(1.8, num11);
						}
						num10 /= 2;
						num11++;
					}
					double num12 = array.Min();
					double num13 = array.Max();
					for (int l = 0; l < num9; l++)
					{
						array[l] = (array[l] - num12) / Math.Max(1E-06, num13 - num12);
					}
					StreamGeometry streamGeometry = new StreamGeometry();
					using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
					{
						streamGeometryContext.BeginFigure(new Point(0.0, h), isFilled: true, isClosed: true);
						for (int m = 0; m < num9; m++)
						{
							streamGeometryContext.LineTo(new Point(w * (double)m / (double)(num9 - 1), num7 - array[m] * num8), isStroked: true, isSmoothJoin: true);
						}
						streamGeometryContext.LineTo(new Point(w, h), isStroked: true, isSmoothJoin: false);
					}
					streamGeometry.Freeze();
					double num14 = 1.0 - (double)j / 4.0;
					Color color8 = (light ? Mix(Mix(color, color3, 0.35), color7, num14 * 0.6) : Mix(Mix(color, color6, 0.22), color7, num14 * 0.55));
					if (j == 4)
					{
						color8 = (light ? Mix(color, color3, 0.45) : Mix(color, color3, 0.1));
					}
					LinearGradientBrush brush = new LinearGradientBrush(color8, Mix(color8, color, 0.45), 90.0);
					dc2.DrawGeometry(brush, null, streamGeometry);
				}
			}
			else
			{
				dc2.DrawRectangle(new LinearGradientBrush(color2, color, 45.0), null, rectangle);
				double num15 = (light ? 0.55 : 0.75);
				Blob(w * 0.18, h * 0.88, w * 0.62, color3, 0.65 * num15);
				Blob(w * 0.86, h * 0.3, w * 0.5, color5, 0.5 * num15);
				Blob(w * 0.62, h * 1.02, w * 0.42, color6, 0.45 * num15);
				Blob(w * 0.05, h * 0.15, w * 0.3, color5, 0.18 * num15);
				Blob(w * 0.5, 0.0, w * 0.42, color, 0.55);
			}
		}
		else
		{
			dc2.DrawRectangle(new LinearGradientBrush(color2, color, 90.0), null, rectangle);
			Blob(w * 0.5, h * 1.05, w * 0.7, color3, light ? 0.25 : 0.35);
			for (int n = 0; n < 5; n++)
			{
				double num16 = h * (0.5 + (double)n * 0.085);
				double num17 = h * (0.07 + 0.012 * (double)n);
				double num18 = 0.55 + 0.12 * (double)n;
				double num19 = 0.9 + (double)n * 1.3;
				StreamGeometry streamGeometry2 = new StreamGeometry();
				using (StreamGeometryContext streamGeometryContext2 = streamGeometry2.Open())
				{
					streamGeometryContext2.BeginFigure(new Point(0.0, h), isFilled: true, isClosed: true);
					for (double num20 = 0.0; num20 <= w + 8.0; num20 += 8.0)
					{
						double num21 = num20 / w;
						double y2 = num16 + Math.Sin(num21 * Math.PI * 2.0 * num18 + num19) * num17 + Math.Sin(num21 * Math.PI * 2.0 * (num18 * 2.3) + num19 * 1.7) * num17 * 0.18 - num21 * h * 0.04 * (double)((n % 2 == 0) ? 1 : (-1));
						streamGeometryContext2.LineTo(new Point(num20, y2), isStroked: true, isSmoothJoin: true);
					}
					streamGeometryContext2.LineTo(new Point(w, h), isStroked: true, isSmoothJoin: false);
				}
				streamGeometry2.Freeze();
				Color b = ((n % 2 == 0) ? color3 : Mix(color3, color5, 0.5));
				Color color9 = (light ? Mix(color2, b, 0.16 + 0.1 * (double)n) : Mix(color2, b, 0.4 - 0.06 * (double)n));
				Color c2 = (light ? Mix(color9, color, 0.35) : Mix(color9, color, 0.8));
				LinearGradientBrush brush2 = new LinearGradientBrush(A(color9, light ? 0.85 : 0.95), A(c2, 1.0), 90.0);
				dc2.DrawGeometry(brush2, new Pen(new SolidColorBrush(A(Mix(color9, Colors.White, 0.5), light ? 0.45 : 0.18)), Math.Max(1.0, h / 900.0)), streamGeometry2);
			}
		}
		dc2.DrawRectangle(Grain(), null, rectangle);
		void Blob(double cx, double cy, double r, Color c, double a)
		{
			RadialGradientBrush radialGradientBrush = new RadialGradientBrush(A(c, a), A(c, 0.0))
			{
				Center = new Point(0.5, 0.5),
				GradientOrigin = new Point(0.5, 0.5),
				RadiusX = 0.5,
				RadiusY = 0.5
			};
			radialGradientBrush.GradientStops.Insert(1, new GradientStop(A(c, a * 0.45), 0.45));
			dc2.DrawEllipse(radialGradientBrush, null, new Point(cx, cy), r, r);
		}
	}

	private static Brush Grain()
	{
		if (_grain != null)
		{
			return _grain;
		}
		int num = 128;
		byte[] array = new byte[num * num * 4];
		Random random = new Random(3);
		for (int i = 0; i < num * num; i++)
		{
			bool flag = random.Next(2) == 0;
			byte b = (byte)random.Next(0, 14);
			array[i * 4 + 2] = (array[i * 4 + 1] = (array[i * 4] = (byte)(flag ? b : 0)));
			array[i * 4 + 3] = b;
		}
		BitmapSource bitmapSource = BitmapSource.Create(num, num, 96.0, 96.0, PixelFormats.Pbgra32, null, array, num * 4);
		bitmapSource.Freeze();
		ImageBrush imageBrush = new ImageBrush(bitmapSource);
		imageBrush.TileMode = TileMode.Tile;
		imageBrush.Viewport = new Rect(0.0, 0.0, num, num);
		imageBrush.ViewportUnits = BrushMappingMode.Absolute;
		imageBrush.Stretch = Stretch.None;
		imageBrush.Freeze();
		_grain = imageBrush;
		return imageBrush;
	}

	private static Brush Solid(Color c, double a = 1.0)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush(A(c, a));
		solidColorBrush.Freeze();
		return solidColorBrush;
	}

	private static LinearGradientBrush Vertical(params (Color c, double at)[] stops)
	{
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush
		{
			StartPoint = new Point(0.0, 0.0),
			EndPoint = new Point(0.0, 1.0)
		};
		for (int i = 0; i < stops.Length; i++)
		{
			var (color, offset) = stops[i];
			linearGradientBrush.GradientStops.Add(new GradientStop(color, offset));
		}
		linearGradientBrush.Freeze();
		return linearGradientBrush;
	}

	private static void Glow(DrawingContext dc, double cx, double cy, double r, Color c, double a)
	{
		RadialGradientBrush radialGradientBrush = new RadialGradientBrush
		{
			Center = new Point(0.5, 0.5),
			GradientOrigin = new Point(0.5, 0.5),
			RadiusX = 0.5,
			RadiusY = 0.5
		};
		radialGradientBrush.GradientStops.Add(new GradientStop(A(c, a), 0.0));
		radialGradientBrush.GradientStops.Add(new GradientStop(A(c, a * 0.45), 0.45));
		radialGradientBrush.GradientStops.Add(new GradientStop(A(c, 0.0), 1.0));
		radialGradientBrush.Freeze();
		dc.DrawEllipse(radialGradientBrush, null, new Point(cx, cy), r, r);
	}

	private static void Stars(DrawingContext dc, Pal p, Random rnd, int n, double maxY, double bright = 1.0)
	{
		if (!p.Light)
		{
			for (int i = 0; i < n; i++)
			{
				double x = rnd.NextDouble() * p.W;
				double y = Math.Pow(rnd.NextDouble(), 1.4) * maxY;
				double num = (0.5 + Math.Pow(rnd.NextDouble(), 3.0) * 1.6) * p.S;
				dc.DrawEllipse(Solid(Colors.White, (0.2 + rnd.NextDouble() * 0.6) * bright), null, new Point(x, y), num, num);
			}
		}
	}

	private static double[] Ridge(int seed, double rough = 1.4, int n = 129)
	{
		Random random = new Random(seed);
		double[] array = new double[n];
		array[0] = random.NextDouble();
		array[n - 1] = random.NextDouble();
		int num = n - 1;
		int num2 = 1;
		while (num > 1)
		{
			for (int i = 0; i + num < n; i += num)
			{
				array[i + num / 2] = (array[i] + array[i + num]) / 2.0 + (random.NextDouble() - 0.5) * rough / Math.Pow(1.8, num2);
			}
			num /= 2;
			num2++;
		}
		double num3 = array.Min();
		double num4 = array.Max();
		for (int j = 0; j < n; j++)
		{
			array[j] = (array[j] - num3) / Math.Max(1E-06, num4 - num3);
		}
		return array;
	}

	private static Geometry Shape(Pal p, Func<double, double> y, double step = 6.0)
	{
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(new Point(0.0, p.H + 2.0), isFilled: true, isClosed: true);
			for (double num = 0.0; num <= p.W + step; num += step)
			{
				streamGeometryContext.LineTo(new Point(Math.Min(num, p.W), y(Math.Min(num, p.W) / p.W)), isStroked: true, isSmoothJoin: true);
			}
			streamGeometryContext.LineTo(new Point(p.W, p.H + 2.0), isStroked: true, isSmoothJoin: false);
		}
		streamGeometry.Freeze();
		return streamGeometry;
	}

	private static Geometry Poly(IList<Point> pts)
	{
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(pts[0], isFilled: true, isClosed: true);
			streamGeometryContext.PolyLineTo(pts.Skip(1).ToList(), isStroked: true, isSmoothJoin: true);
		}
		streamGeometry.Freeze();
		return streamGeometry;
	}

	private static bool DrawMore(DrawingContext dc, string style, Pal p)
	{
		Rect rectangle = new Rect(0.0, 0.0, p.W, p.H);
		double w = p.W;
		double h = p.H;
		double s = p.S;
		Random rnd = new Random(style.Sum((char ch) => ch * 31));
		Color color = Mix(p.Bg, Colors.Black, p.Light ? 0.0 : 0.35);
		switch (style)
		{
		case "aurora":
		{
			dc.DrawRectangle(Vertical((color, 0.0), (p.Bg, 0.45), (Mix(p.Bg2, p.Acc, p.Light ? 0.2 : 0.12), 0.85), (p.Bg2, 1.0)), null, rectangle);
			Stars(dc, p, rnd, 320, h * 0.75);
			Color[] array3 = new Color[3] { p.Acc, p.Acc2, p.Acc3 };
			for (int num40 = 0; num40 < 3; num40++)
			{
				Color c2 = array3[num40];
				LinearGradientBrush[] array4 = (from k in Enumerable.Range(0, 8)
					select Vertical((A(c2, 0.0), 0.0), (A(c2, 0.04 + (double)k * 0.035), 0.75), (A(Mix(c2, Colors.White, 0.3), 0.06 + (double)k * 0.045), 0.93), (A(c2, 0.0), 1.0))).ToArray();
				for (double num41 = -4.0 * s; num41 < w + 4.0 * s; num41 += 3.0 * s)
				{
					double num42 = num41 / w;
					double num43 = h * (0.34 + 0.08 * (double)num40) + Math.Sin(num42 * Math.PI * 2.0 * 0.75 + (double)num40 * 1.9) * h * 0.09 + Math.Sin(num42 * Math.PI * 2.0 * 2.3 + (double)num40) * h * 0.025;
					double num44 = h * (0.2 + 0.07 * Math.Sin(num42 * 9.0 + (double)(num40 * 2)));
					double num45 = Math.Pow(Math.Sin(num42 * 11.0 + (double)num40 * 1.3) * 0.5 + 0.5, 1.5) * (0.55 + 0.45 * Math.Sin(num42 * Math.PI));
					dc.DrawRectangle(array4[Math.Clamp((int)(num45 * 8.0), 0, 7)], null, new Rect(num41, num43 - num44, 3.4 * s, num44));
				}
			}
			double[] ridge = Ridge(21);
			dc.DrawGeometry(Solid(p.Light ? Mix(p.Bg, p.Acc, 0.35) : Mix(color, p.Acc, 0.06)), null, Shape(p, (double u) => h * 0.86 - ridge[(int)(u * 128.0)] * h * 0.13));
			double[] ridge2 = Ridge(5);
			dc.DrawGeometry(Solid(p.Light ? Mix(p.Bg, p.Acc, 0.5) : color), null, Shape(p, (double u) => h * 0.95 - ridge2[(int)(u * 128.0)] * h * 0.08));
			return true;
		}
		case "space":
		{
			dc.DrawRectangle(new LinearGradientBrush(p.Light ? p.Bg2 : Mix(p.Bg2, Colors.Black, 0.3), color, 30.0), null, rectangle);
			Color[] array = new Color[3] { p.Acc, p.Acc2, p.Acc3 };
			for (int num26 = 0; num26 < 55; num26++)
			{
				double num27 = rnd.NextDouble();
				double cx = w * (0.05 + 0.9 * num27) + (rnd.NextDouble() - 0.5) * w * 0.25;
				double cy = h * (0.85 - 0.7 * num27) + (rnd.NextDouble() - 0.5) * h * 0.35;
				Glow(dc, cx, cy, w * (0.04 + rnd.NextDouble() * 0.14), array[num26 % 3], 0.05 + rnd.NextDouble() * 0.09);
			}
			Stars(dc, p, rnd, 650, h);
			for (int num28 = 0; num28 < 22; num28++)
			{
				if (p.Light)
				{
					break;
				}
				double num29 = rnd.NextDouble() * w;
				double num30 = rnd.NextDouble() * h;
				Glow(dc, num29, num30, 9.0 * s, Mix(array[num28 % 3], Colors.White, 0.6), 0.5);
				dc.DrawEllipse(Solid(Colors.White, 0.95), null, new Point(num29, num30), 1.6 * s, 1.6 * s);
			}
			double num31 = w * 0.78;
			double num32 = h * 0.7;
			double num33 = h * 0.17;
			EllipseGeometry geometry2 = new EllipseGeometry(new Point(num31, num32), num33 * 1.9, num33 * 0.42, new RotateTransform(-16.0, num31, num32));
			Pen pen = new Pen(Solid(Mix(p.Acc2, Colors.White, 0.35), 0.55), 5.0 * s);
			dc.PushClip(new RectangleGeometry(new Rect(0.0, 0.0, w, num32)));
			dc.DrawGeometry(null, pen, geometry2);
			dc.Pop();
			Glow(dc, num31, num32, num33 * 1.6, p.Acc, 0.25);
			RadialGradientBrush radialGradientBrush2 = new RadialGradientBrush
			{
				GradientOrigin = new Point(0.32, 0.3),
				Center = new Point(0.4, 0.38),
				RadiusX = 0.75,
				RadiusY = 0.75
			};
			radialGradientBrush2.GradientStops.Add(new GradientStop(Mix(p.Acc, Colors.White, 0.35), 0.0));
			radialGradientBrush2.GradientStops.Add(new GradientStop(Mix(p.Acc3, p.Bg, 0.45), 0.55));
			radialGradientBrush2.GradientStops.Add(new GradientStop(Mix(p.Bg, Colors.Black, 0.4), 1.0));
			radialGradientBrush2.Freeze();
			dc.DrawEllipse(radialGradientBrush2, null, new Point(num31, num32), num33, num33);
			dc.PushClip(new RectangleGeometry(new Rect(0.0, num32, w, h)));
			dc.DrawGeometry(null, pen, geometry2);
			dc.Pop();
			return true;
		}
		case "retro":
		{
			double num46 = h * 0.64;
			dc.DrawRectangle(Vertical((color, 0.0), (Mix(p.Bg2, p.Acc3, 0.25), 0.55), (Mix(p.Bg2, p.Acc3, 0.55), 1.0)), null, new Rect(0.0, 0.0, w, num46));
			Stars(dc, p, rnd, 160, h * 0.4);
			double num47 = w * 0.5;
			double num48 = num46 - h * 0.03;
			double num49 = h * 0.21;
			Glow(dc, num47, num48, num49 * 2.6, p.Acc, 0.35);
			GeometryGroup geometryGroup2 = new GeometryGroup();
			for (int num50 = 0; num50 < 7; num50++)
			{
				geometryGroup2.Children.Add(new RectangleGeometry(new Rect(num47 - num49, num48 - num49 * 0.55 + (double)num50 * num49 * 0.1, num49 * 2.0, s * (2.0 + (double)num50 * 1.8))));
			}
			CombinedGeometry geometry3 = new CombinedGeometry(GeometryCombineMode.Exclude, new EllipseGeometry(new Point(num47, num48), num49, num49), geometryGroup2);
			dc.PushClip(new RectangleGeometry(new Rect(0.0, 0.0, w, num46)));
			dc.DrawGeometry(Vertical((Mix(p.Acc2, Colors.White, 0.35), 0.0), (p.Acc, 0.5), (p.Acc3, 1.0)), null, geometry3);
			dc.Pop();
			double[] array5 = Ridge(9, 1.8, 33);
			List<Point> list2 = new List<Point>
			{
				new Point(0.0, num46 + 1.0)
			};
			for (int num51 = 0; num51 < 33; num51++)
			{
				double num52 = (double)num51 / 32.0;
				double num53 = Math.Pow(Math.Abs(num52 - 0.5) * 2.0, 1.3);
				list2.Add(new Point(num52 * w, num46 - array5[num51] * h * 0.16 * num53));
			}
			list2.Add(new Point(w, num46 + 1.0));
			dc.DrawGeometry(Solid(Mix(p.Bg, p.Acc3, 0.22)), new Pen(Solid(p.Acc, 0.5), 1.5 * s), Poly(list2));
			dc.DrawRectangle(Vertical((Mix(p.Bg, p.Acc3, 0.22), 0.0), (color, 1.0)), null, new Rect(0.0, num46, w, h - num46));
			Pen pen2 = new Pen(Solid(p.Acc, 0.55), 1.6 * s);
			for (int num54 = 1; num54 <= 16; num54++)
			{
				double y5 = num46 + (h - num46) * Math.Pow((double)num54 / 16.0, 2.1);
				dc.DrawLine(pen2, new Point(0.0, y5), new Point(w, y5));
			}
			for (int num55 = -14; num55 <= 14; num55++)
			{
				dc.DrawLine(pen2, new Point(num47 + (double)num55 * w * 0.012, num46), new Point(num47 + (double)num55 * w * 0.11, h));
			}
			dc.DrawRectangle(Solid(Mix(p.Acc, Colors.White, 0.4), 0.8), null, new Rect(0.0, num46 - 1.0 * s, w, 2.0 * s));
			return true;
		}
		case "sea":
		{
			double num8 = h * 0.6;
			dc.DrawRectangle(Vertical((p.Light ? p.Bg2 : color, 0.0), (Mix(p.Bg2, p.Acc3, 0.3), 0.55), (Mix(p.Acc, Colors.White, 0.15), 1.0)), null, new Rect(0.0, 0.0, w, num8));
			Stars(dc, p, rnd, 90, h * 0.25, 0.6);
			double num9 = w * 0.5;
			double num10 = h * 0.085;
			Glow(dc, num9, num8, w * 0.45, p.Acc, 0.4);
			Glow(dc, num9, num8, num10 * 2.2, Mix(p.Acc, Colors.White, 0.5), 0.55);
			dc.PushClip(new RectangleGeometry(new Rect(0.0, 0.0, w, num8)));
			dc.DrawEllipse(Solid(Mix(p.Acc, Colors.White, 0.55)), null, new Point(num9, num8 + num10 * 0.25), num10, num10);
			dc.Pop();
			for (int l = 0; l < 9; l++)
			{
				double y = h * (0.18 + rnd.NextDouble() * 0.33);
				double num11 = w * (0.12 + rnd.NextDouble() * 0.25);
				double num12 = rnd.NextDouble() * w;
				dc.DrawRoundedRectangle(Solid(Mix(p.Acc3, p.Bg2, 0.5), 0.25), null, new Rect(num12 - num11 / 2.0, y, num11, h * 0.008 + rnd.NextDouble() * h * 0.01), 6.0 * s, 6.0 * s);
			}
			dc.DrawRectangle(Vertical((Mix(p.Bg2, p.Acc, 0.3), 0.0), (color, 1.0)), null, new Rect(0.0, num8, w, h - num8));
			for (int m = 0; m < 220; m++)
			{
				double num13 = Math.Pow(rnd.NextDouble(), 1.6);
				double y2 = num8 + 2.0 * s + num13 * (h - num8);
				double num14 = w * (0.03 + num13 * 0.22);
				double num15 = num9 + (rnd.NextDouble() - 0.5) * 2.0 * num14 * Math.Pow(rnd.NextDouble(), 0.6);
				double num16 = w * (0.01 + rnd.NextDouble() * 0.05) * (0.4 + num13);
				double val = (1.0 - Math.Abs(num15 - num9) / (num14 + 1.0)) * (0.75 - num13 * 0.5);
				dc.DrawRectangle(Solid(Mix(p.Acc, Colors.White, 0.45), Math.Max(0.0, val)), null, new Rect(num15 - num16 / 2.0, y2, num16, (1.0 + num13 * 2.5) * s));
			}
			return true;
		}
		case "forest":
		{
			Color color3 = Mix(p.Bg2, p.Acc, p.Light ? 0.25 : 0.3);
			dc.DrawRectangle(Vertical((p.Light ? p.Bg2 : color, 0.0), (color3, 0.62), (p.Bg, 1.0)), null, rectangle);
			Stars(dc, p, rnd, 120, h * 0.35, 0.7);
			Glow(dc, w * 0.74, h * 0.28, h * 0.42, p.Acc, 0.28);
			dc.DrawEllipse(Solid(Mix(p.Acc, Colors.White, 0.65), 0.95), null, new Point(w * 0.74, h * 0.28), h * 0.055, h * 0.055);
			for (int n = 0; n < 5; n++)
			{
				double num17 = h * (0.58 + (double)n * 0.1);
				double num18 = (double)(n + 1) / 5.0;
				Brush brush = Solid(p.Light ? Mix(color3, Mix(p.Bg, p.Acc, 0.6), num18 * 0.7) : Mix(color3, color, 0.25 + num18 * 0.75));
				GeometryGroup geometryGroup = new GeometryGroup();
				double num21;
				for (double num19 = -20.0 * s; num19 < w + 40.0 * s; num19 += num21 * (0.35 + rnd.NextDouble() * 0.7))
				{
					double num20 = h * (0.1 + 0.05 * (double)n) * (0.65 + rnd.NextDouble() * 0.6);
					num21 = num20 * 0.36;
					List<Point> list = new List<Point>
					{
						new Point(num19, num17 - num20)
					};
					for (int num22 = 1; num22 <= 5; num22++)
					{
						double y3 = num17 - num20 + num20 * (double)num22 / 5.4;
						double num23 = num21 / 2.0 * (double)num22 / 5.0;
						list.Add(new Point(num19 + num23, y3));
						if (num22 < 5)
						{
							list.Add(new Point(num19 + num23 * 0.45, y3));
						}
					}
					for (int num24 = 5; num24 >= 1; num24--)
					{
						double y4 = num17 - num20 + num20 * (double)num24 / 5.4;
						double num25 = num21 / 2.0 * (double)num24 / 5.0;
						if (num24 < 5)
						{
							list.Add(new Point(num19 - num25 * 0.45, y4));
						}
						list.Add(new Point(num19 - num25, y4));
					}
					geometryGroup.Children.Add(Poly(list));
				}
				dc.DrawGeometry(brush, null, geometryGroup);
				dc.DrawRectangle(brush, null, new Rect(0.0, num17 - 2.0 * s, w, h - num17 + 4.0 * s));
				dc.DrawRectangle(Vertical((A(color3, 0.0), 0.0), (A(color3, 0.35 - (double)n * 0.05), 1.0)), null, new Rect(0.0, num17 - h * 0.12, w, h * 0.12));
			}
			return true;
		}
		case "city":
		{
			dc.DrawRectangle(Vertical((p.Light ? p.Bg2 : color, 0.0), (Mix(p.Bg2, p.Acc, 0.32), 0.85), (Mix(p.Bg2, p.Acc, 0.4), 1.0)), null, rectangle);
			Stars(dc, p, rnd, 160, h * 0.45);
			Glow(dc, w * 0.8, h * 0.2, h * 0.3, p.Acc, 0.22);
			dc.DrawEllipse(Solid(Mix(p.Acc, Colors.White, 0.75)), null, new Point(w * 0.8, h * 0.2), h * 0.045, h * 0.045);
			Color c3 = Mix(p.Acc2, Colors.White, 0.45);
			for (int j = 0; j < 3; j++)
			{
				Color c4 = (p.Light ? Mix(p.Bg, p.Acc, 0.25 + (double)j * 0.2) : Mix(Mix(p.Bg2, p.Acc, 0.22 - (double)j * 0.08), Colors.Black, (double)j * 0.3));
				double num3;
				for (double num2 = -10.0 * s; num2 < w; num2 += num3)
				{
					num3 = s * (50.0 + rnd.NextDouble() * 90.0) * (1.0 + (double)j * 0.25);
					double num4 = h * (0.18 + rnd.NextDouble() * 0.3) * (1.15 - (double)j * 0.2) + ((rnd.NextDouble() < 0.12) ? (h * 0.15) : 0.0);
					double num5 = h - num4;
					dc.DrawRectangle(Solid(c4), null, new Rect(num2, num5, num3 - 3.0 * s, num4));
					if (rnd.NextDouble() < 0.25)
					{
						dc.DrawRectangle(Solid(c4), null, new Rect(num2 + num3 * 0.45, num5 - h * 0.04, 2.0 * s, h * 0.04));
					}
					if (j <= 0)
					{
						continue;
					}
					for (double num6 = num5 + 12.0 * s; num6 < h - 10.0 * s; num6 += 16.0 * s * (1.0 + (double)j * 0.15))
					{
						for (double num7 = num2 + 8.0 * s; num7 < num2 + num3 - 14.0 * s; num7 += 13.0 * s * (1.0 + (double)j * 0.15))
						{
							if (rnd.NextDouble() < 0.22)
							{
								dc.DrawRectangle(Solid(c3, (j == 2) ? 0.75 : 0.35), null, new Rect(num7, num6, 5.0 * s * (1.0 + (double)j * 0.15), 7.0 * s * (1.0 + (double)j * 0.15)));
							}
						}
					}
				}
			}
			return true;
		}
		case "dunes":
		{
			dc.DrawRectangle(Vertical((p.Light ? p.Bg2 : color, 0.0), (Mix(p.Bg2, p.Acc, 0.45), 0.58), (p.Bg, 1.0)), null, rectangle);
			Glow(dc, w * 0.3, h * 0.46, h * 0.5, p.Acc, 0.35);
			dc.DrawEllipse(Solid(Mix(p.Acc, Colors.White, 0.5)), null, new Point(w * 0.3, h * 0.46), h * 0.06, h * 0.06);
			for (int i = 0; i < 5; i++)
			{
				double baseY = h * (0.56 + (double)i * 0.09);
				double amp = h * (0.07 + (double)i * 0.012);
				double f = 0.6 + (double)i * 0.25;
				double ph = (double)i * 2.1;
				Color color2 = (p.Light ? Mix(p.Bg2, p.Acc, 0.25 + (double)i * 0.1) : Mix(Mix(p.Bg2, p.Acc, 0.55 - (double)i * 0.07), Colors.Black, (double)i * 0.12));
				Geometry geometry = Shape(p, (double u) => baseY - amp * Math.Pow(0.5 + 0.5 * Math.Sin(u * Math.PI * 2.0 * f + ph), 1.8) - amp * 0.3 * Math.Sin(u * 5.0 + (double)i));
				dc.DrawGeometry(Vertical((color2, 0.0), (Mix(color2, p.Bg, 0.6), 1.0)), new Pen(Solid(Mix(color2, Colors.White, 0.4), 0.35), 1.5 * s), geometry);
			}
			return true;
		}
		case "crystals":
		{
			int num56 = 18;
			int num57 = 11;
			double num58 = w / (double)num56;
			double num59 = h / (double)num57;
			Point[,] array6 = new Point[num56 + 1, num57 + 1];
			for (int num60 = 0; num60 <= num56; num60++)
			{
				for (int num61 = 0; num61 <= num57; num61++)
				{
					double num62 = ((num60 == 0 || num60 == num56) ? 0.0 : ((rnd.NextDouble() - 0.5) * num58 * 0.8));
					double num63 = ((num61 == 0 || num61 == num57) ? 0.0 : ((rnd.NextDouble() - 0.5) * num59 * 0.8));
					array6[num60, num61] = new Point((double)num60 * num58 + num62, (double)num61 * num59 + num63);
				}
			}
			for (int num64 = 0; num64 < num56; num64++)
			{
				for (int num65 = 0; num65 < num57; num65++)
				{
					Point point = array6[num64, num65];
					Point point2 = array6[num64 + 1, num65];
					Point point3 = array6[num64 + 1, num65 + 1];
					Point point4 = array6[num64, num65 + 1];
					Point[][] array7 = (((num64 + num65) % 2 != 0) ? new Point[2][]
					{
						new Point[3] { point, point2, point4 },
						new Point[3] { point2, point3, point4 }
					} : new Point[2][]
					{
						new Point[3] { point, point2, point3 },
						new Point[3] { point, point3, point4 }
					});
					foreach (Point[] array8 in array7)
					{
						Brush brush2 = Solid(Field(new Point((array8[0].X + array8[1].X + array8[2].X) / 3.0, (array8[0].Y + array8[1].Y + array8[2].Y) / 3.0)));
						dc.DrawGeometry(brush2, new Pen(brush2, 0.8), Poly(array8));
					}
				}
			}
			Glow(dc, w * 0.5, 0.0, w * 0.4, p.Bg, 0.45);
			return true;
		}
		case "bokeh":
		{
			dc.DrawRectangle(new LinearGradientBrush(p.Bg2, color, 40.0), null, rectangle);
			Glow(dc, w * 0.2, h * 0.8, w * 0.5, p.Acc, 0.3);
			Glow(dc, w * 0.85, h * 0.25, w * 0.4, p.Acc2, 0.25);
			Color[] cols = new Color[4]
			{
				p.Acc,
				p.Acc2,
				p.Acc3,
				Mix(p.Acc, Colors.White, 0.5)
			};
			foreach (var item3 in (from _ in Enumerable.Range(0, 80)
				select (x: rnd.NextDouble() * w, y: rnd.NextDouble() * h, r: s * (8.0 + Math.Pow(rnd.NextDouble(), 2.0) * 110.0), c: cols[rnd.Next(4)], a: 0.05 + rnd.NextDouble() * 0.16) into d
				orderby d.r descending
				select d).ToList())
			{
				RadialGradientBrush radialGradientBrush = new RadialGradientBrush
				{
					GradientOrigin = new Point(0.5, 0.5)
				};
				radialGradientBrush.GradientStops.Add(new GradientStop(A(item3.c, item3.a * 0.7), 0.0));
				radialGradientBrush.GradientStops.Add(new GradientStop(A(item3.c, item3.a), 0.85));
				radialGradientBrush.GradientStops.Add(new GradientStop(A(item3.c, item3.a * 1.6), 0.97));
				radialGradientBrush.GradientStops.Add(new GradientStop(A(item3.c, 0.0), 1.0));
				radialGradientBrush.Freeze();
				dc.DrawEllipse(radialGradientBrush, null, new Point(item3.x, item3.y), item3.r, item3.r);
			}
			return true;
		}
		case "silk":
		{
			dc.DrawRectangle(new LinearGradientBrush(p.Light ? p.Bg2 : Mix(p.Bg2, Colors.Black, 0.2), color, 90.0), null, rectangle);
			(Color, Color)[] array2 = new(Color, Color)[3]
			{
				(p.Acc, p.Acc2),
				(p.Acc3, p.Acc),
				(p.Acc2, p.Acc3)
			};
			for (int num34 = 0; num34 < 3; num34++)
			{
				(Color, Color) tuple = array2[num34];
				Color item = tuple.Item1;
				Color item2 = tuple.Item2;
				double num35 = h * (0.3 + (double)num34 * 0.2);
				double num36 = h * (0.5 + (double)num34 * 0.17);
				for (int num37 = 0; num37 < 46; num37++)
				{
					double num38 = (double)num37 / 45.0;
					double num39 = (num38 - 0.5) * h * (0.26 - (double)num34 * 0.05);
					StreamGeometry streamGeometry = new StreamGeometry();
					using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
					{
						streamGeometryContext.BeginFigure(new Point((0.0 - w) * 0.1, num35 + num39), isFilled: false, isClosed: false);
						streamGeometryContext.BezierTo(new Point(w * (0.25 + 0.1 * (double)num34), num35 - h * (0.4 - 0.15 * (double)num34) + num39 * 1.5), new Point(w * (0.6 + 0.05 * (double)num34), num36 + h * (0.3 + 0.08 * (double)num34) - num39 * 0.7), new Point(w * 1.1, num36 - h * 0.1 * (double)num34 + num39), isStroked: true, isSmoothJoin: true);
					}
					streamGeometry.Freeze();
					LinearGradientBrush linearGradientBrush3 = new LinearGradientBrush(A(item, 0.08 + 0.45 * Math.Pow(Math.Sin(num38 * Math.PI), 2.0)), A(item2, 0.06 + 0.4 * Math.Pow(Math.Sin(num38 * Math.PI), 2.0)), 0.0);
					linearGradientBrush3.Freeze();
					dc.DrawGeometry(null, new Pen(linearGradientBrush3, 1.6 * s), streamGeometry);
				}
			}
			Glow(dc, w * 0.5, 0.0, w * 0.4, p.Bg, 0.5);
			return true;
		}
		case "mesh":
		{
			double num = (p.Light ? 0.35 : 0.5);
			LinearGradientBrush linearGradientBrush = new LinearGradientBrush(Mix(p.Bg2, p.Acc2, num * 0.7), Mix(p.Bg, p.Acc, num), 0.0);
			linearGradientBrush.Freeze();
			LinearGradientBrush linearGradientBrush2 = new LinearGradientBrush(Mix(p.Bg, p.Acc3, num), Mix(p.Bg2, p.Acc2, num * 0.6), 0.0);
			linearGradientBrush2.Freeze();
			dc.DrawRectangle(linearGradientBrush, null, rectangle);
			dc.PushOpacityMask(Vertical((A(Colors.Black, 0.0), 0.1), (Colors.Black, 0.9)));
			dc.DrawRectangle(linearGradientBrush2, null, rectangle);
			dc.Pop();
			Glow(dc, w * 0.62, h * 0.55, w * 0.35, Mix(p.Acc, Colors.White, 0.2), p.Light ? 0.25 : 0.3);
			Glow(dc, w * 0.5, 0.0, w * 0.45, p.Bg, 0.35);
			return true;
		}
		default:
			return false;
		}
		Color Field(Point c)
		{
			double num67 = c.X / w;
			double num68 = c.Y / h;
			double num69 = Math.Clamp(num67 * 0.55 + (1.0 - num68) * 0.45 + (rnd.NextDouble() - 0.5) * 0.12, 0.0, 1.0);
			Color b = ((num69 < 0.5) ? Mix(p.Acc3, p.Acc, num69 * 2.0) : Mix(p.Acc, p.Acc2, (num69 - 0.5) * 2.0));
			return Mix(Mix(p.Bg2, b, p.Light ? 0.35 : (0.42 + 0.25 * Math.Sin(num67 * 4.0 + num68 * 3.0))), (rnd.NextDouble() < 0.5) ? Colors.Black : Colors.White, rnd.NextDouble() * 0.07);
		}
	}
}
