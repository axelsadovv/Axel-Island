using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VisualWinda;

public static class CatArt
{
	public sealed class Look
	{
		public string Name;

		public string Kind = "cat";

		public Color Fur;

		public Color Dark;

		public Color Belly;

		public Color Eye;

		public Color Line;

		public Color Ear;

		public Color Scarf;

		public bool Stripes;

		public bool Dog => Kind == "dog";

		public bool Monkey => Kind == "monkey";

		public bool Cat()
		{
			return Kind == "cat";
		}
	}

	public static readonly (CatState st, string name, string when)[] States = new(CatState, string, string)[14]
	{
		(CatState.Idle, "Покой", "ничего не происходит"),
		(CatState.Sleep, "Сон", "вы отошли от компьютера или поздняя ночь"),
		(CatState.Music, "Музыка", "играет музыка"),
		(CatState.Message, "Сообщение", "пришло уведомление"),
		(CatState.Call, "Звонок", "идёт звонок, занят микрофон"),
		(CatState.Scared, "Испуг", "сработал таймер или будильник"),
		(CatState.Joy, "Радость", "подключили зарядку, всё хорошо"),
		(CatState.Purr, "Гладят", "навели мышку на остров"),
		(CatState.Loading, "Загрузка", "что-то скачивается"),
		(CatState.Think, "Думает", "Claude работает над задачей"),
		(CatState.Tired, "Устал", "мало заряда у ноутбука"),
		(CatState.Offline, "Без сети", "пропал интернет"),
		(CatState.Leaf, "Ловит листок", "иногда сам, когда скучно"),
		(CatState.Type, "Печатает", "стучит лапками, пока вы печатаете")
	};

	private static readonly Typeface Ui = new Typeface(new FontFamily("Segoe UI Variable Text, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

	private static readonly Typeface Sym = new Typeface(new FontFamily("Segoe UI Symbol"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

	private static readonly Typeface Ico = new Typeface(new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

	private static bool Winter
	{
		get
		{
			int month = DateTime.Now.Month;
			if (month != 12)
			{
				return month <= 2;
			}
			return true;
		}
	}

	private static bool ScarfSeason
	{
		get
		{
			int month = DateTime.Now.Month;
			if (month < 11)
			{
				return month <= 3;
			}
			return true;
		}
	}

	private static Color C(string s)
	{
		return (Color)ColorConverter.ConvertFromString(s);
	}

	public static Look For(string kind)
	{
		return kind switch
		{
			"ginger" => new Look
			{
				Name = "Мандарин",
				Fur = C("#F2A44E"),
				Dark = C("#D27426"),
				Belly = C("#FCE6C8"),
				Eye = C("#86D95B"),
				Line = C("#9A5418"),
				Ear = C("#F7A1A8"),
				Scarf = C("#2FA39A"),
				Stripes = true
			}, 
			"dog" => new Look
			{
				Name = "Бублик",
				Kind = "dog",
				Fur = C("#E0AA6E"),
				Dark = C("#B07840"),
				Belly = C("#FFF3E2"),
				Eye = C("#3B2414"),
				Line = C("#7E5026"),
				Ear = C("#9A6332"),
				Scarf = C("#E2483D")
			}, 
			"monkey" => new Look
			{
				Name = "Банан",
				Kind = "monkey",
				Fur = C("#8A5D3B"),
				Dark = C("#64402A"),
				Belly = C("#F3D6B3"),
				Eye = C("#2B1A10"),
				Line = C("#4A2E1C"),
				Ear = C("#E9BE9C"),
				Scarf = C("#FFC83D")
			}, 
			"snow" => new Look
			{
				Name = "Пломбир",
				Fur = C("#F6F7FA"),
				Dark = C("#CDD2DC"),
				Belly = C("#FFFFFF"),
				Eye = C("#5DB2FF"),
				Line = C("#8C94A3"),
				Ear = C("#F7B3BC"),
				Scarf = C("#4C7FE8")
			}, 
			_ => new Look
			{
				Name = "Уголёк",
				Fur = C("#2C2E36"),
				Dark = C("#1B1C21"),
				Belly = C("#3C3F49"),
				Eye = C("#D9F26E"),
				Line = C("#A3A9B5"),
				Ear = C("#B5707E"),
				Scarf = C("#E2483D")
			}, 
		};
	}

	public static void DebugPaws(string path)
	{
		string[] array = new string[3] { "coal", "dog", "monkey" };
		string[] array2 = new string[3] { "hang", "sit", "head" };
		double[] array3 = new double[4] { 0.0, 0.07, 0.14, 0.21 };
		DrawingVisual drawingVisual = new DrawingVisual();
		using (DrawingContext drawingContext = drawingVisual.RenderOpen())
		{
			drawingContext.DrawRectangle(B(C("#30323A")), null, new Rect(0.0, 0.0, 960.0, 810.0));
			int num = 0;
			string[] array4 = array;
			foreach (string kind in array4)
			{
				string[] array5 = array2;
				foreach (string text in array5)
				{
					for (int k = 0; k < 4; k++)
					{
						drawingContext.PushTransform(new TranslateTransform(k * 240 + 20, num * 90 + 15));
						drawingContext.PushTransform(new ScaleTransform(1.1, 1.1));
						if (text == "hang")
						{
							drawingContext.DrawRectangle(B(Colors.Black), null, new Rect(-10.0, -6.0, 80.0, 6.0));
						}
						Draw(drawingContext, For(kind), CatState.Type, array3[k], text, 0.5, 1.0);
						drawingContext.Pop();
						drawingContext.Pop();
					}
					num++;
				}
			}
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(960, 810, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(drawingVisual);
		PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
		pngBitmapEncoder.Frames.Add(BitmapFrame.Create(renderTargetBitmap));
		using FileStream stream = File.Create(path);
		pngBitmapEncoder.Save(stream);
	}

	private static Brush B(Color c, double a = 1.0)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush(Color.FromArgb((byte)((double)(int)c.A * a), c.R, c.G, c.B));
		solidColorBrush.Freeze();
		return solidColorBrush;
	}

	private static Pen P(Color c, double w, double a = 1.0)
	{
		Pen pen = new Pen(B(c, a), w);
		pen.StartLineCap = PenLineCap.Round;
		pen.EndLineCap = PenLineCap.Round;
		pen.LineJoin = PenLineJoin.Round;
		pen.Freeze();
		return pen;
	}

	private static void Text(DrawingContext dc, string s, Typeface tf, double size, Brush b, Point center, double ppd)
	{
		FormattedText formattedText = new FormattedText(s, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, tf, size, b, ppd);
		dc.DrawText(formattedText, new Point(center.X - formattedText.Width / 2.0, center.Y - formattedText.Height / 2.0));
	}

	private static Geometry Tri(Point a, Point b, Point c)
	{
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(a, isFilled: true, isClosed: true);
			streamGeometryContext.LineTo(b, isStroked: true, isSmoothJoin: false);
			streamGeometryContext.LineTo(c, isStroked: true, isSmoothJoin: false);
		}
		streamGeometry.Freeze();
		return streamGeometry;
	}

	private static Geometry Curve(Point a, Point ctl, Point b)
	{
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(a, isFilled: false, isClosed: false);
			streamGeometryContext.QuadraticBezierTo(ctl, b, isStroked: true, isSmoothJoin: false);
		}
		streamGeometry.Freeze();
		return streamGeometry;
	}

	private static Geometry Bez(Point a, Point c1, Point c2, Point b)
	{
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(a, isFilled: false, isClosed: false);
			streamGeometryContext.BezierTo(c1, c2, b, isStroked: true, isSmoothJoin: false);
		}
		streamGeometry.Freeze();
		return streamGeometry;
	}

	public static void Draw(DrawingContext dc, Look L, CatState st, double t, string pose, double level, double ppd, double leaf = 0.0)
	{
		bool flag = pose == "hang";
		bool flag2 = pose == "head";
		double offsetX = 0.0;
		double offsetY = 0.0;
		double num = 0.0;
		double num2 = 0.0;
		if (st == CatState.Type)
		{
			if (Typing.Active)
			{
				long ticks = DateTime.Now.Ticks;
				num = Bump((double)(ticks - Typing.LeftHit) / 10000000.0);
				num2 = Bump((double)(ticks - Typing.RightHit) / 10000000.0);
			}
			else
			{
				double num3 = t * 7.0 % 2.0;
				num = Bump(num3 * 0.17 / 1.0);
				num2 = Bump((num3 - 1.0) * 0.17 / 1.0);
			}
		}
		switch (st)
		{
		case CatState.Joy:
			offsetY = (0.0 - Math.Abs(Math.Sin(t * 7.0))) * 3.0;
			break;
		case CatState.Scared:
			offsetY = (0.0 - Math.Abs(Math.Sin(t * 9.0))) * 4.5;
			break;
		case CatState.Purr:
			offsetX = Math.Sin(t * 55.0) * 0.35;
			break;
		}
		if (flag)
		{
			offsetY = 0.0;
		}
		dc.PushTransform(new TranslateTransform(offsetX, offsetY));
		if (flag)
		{
			dc.PushTransform(new RotateTransform(Math.Sin(t * 1.1) * 3.5, 30.0, 2.0));
		}
		Brush fur = B(L.Fur);
		B(L.Dark);
		Pen outline = P(L.Line, 0.9, 0.55);
		double num4 = Math.Sin(t * 1.6) * ((st == CatState.Sleep) ? 1.2 : 5.0);
		bool flag3 = st == CatState.Scared;
		if (!flag2)
		{
			double num5 = (L.Monkey ? 3.4 : (L.Dog ? 4.6 : ((double)(flag3 ? 8 : 5))));
			Pen pen = P(L.Fur, num5);
			Pen pen2 = P(L.Line, num5 + 1.4, 0.35);
			Geometry geometry = (L.Dog ? DogTail(st, t, flag) : (L.Monkey ? MonkeyTail(t, flag, num4) : (flag ? Bez(new Point(35.0, 50.0), new Point(40.0, 56.0), new Point(36.0 + num4 * 0.8, 62.0), new Point(41.0 + num4, 69.0)) : Bez(new Point(42.0, 58.0), new Point(58.0, 62.0), new Point(62.0, 44.0 + num4 * 0.4), new Point(54.0 + num4, 32.0)))));
			dc.DrawGeometry(null, pen2, geometry);
			dc.DrawGeometry(null, pen, geometry);
			if (L.Stripes && !flag)
			{
				dc.DrawGeometry(null, P(L.Dark, 5.2), Bez(new Point(58.5, 47.0), new Point(59.5, 43.0), new Point(58.5 + num4 * 0.6, 39.0), new Point(56.0 + num4 * 0.9, 35.0)));
			}
		}
		double hx = 30.0;
		double hy = (flag ? 20 : 24);
		if (!flag2)
		{
			if (flag)
			{
				dc.DrawEllipse(fur, outline, new Point(30.0, 42.0), 11.0, 12.5);
				dc.DrawEllipse(B(L.Belly), null, new Point(30.0, 45.0), 6.0, 7.5);
				double num6 = Math.Sin(t * 2.2) * 1.2;
				dc.DrawEllipse(fur, outline, new Point(25.0, 55.0 + num6), 3.6, 4.2);
				dc.DrawEllipse(fur, outline, new Point(35.0, 55.0 - num6), 3.6, 4.2);
				Pen pen3 = P(L.Fur, 6.5);
				dc.DrawLine(P(L.Line, 7.8, 0.35), new Point(21.0, 3.0 - num * 4.0), new Point(22.0, 14.0));
				dc.DrawLine(P(L.Line, 7.8, 0.35), new Point(39.0, 3.0 - num2 * 4.0), new Point(38.0, 14.0));
				dc.DrawLine(pen3, new Point(21.0, 3.0 - num * 4.0), new Point(22.0, 14.0));
				dc.DrawLine(pen3, new Point(39.0, 3.0 - num2 * 4.0), new Point(38.0, 14.0));
			}
			else
			{
				double num7 = ((st == CatState.Sleep) ? (Math.Sin(t * 1.3) * 0.9) : (Math.Sin(t * 2.2) * 0.45));
				dc.DrawEllipse(fur, outline, new Point(30.0, 46.0 - num7 * 0.3), 15.0 + num7 * 0.3, 16.5 + num7 * 0.5);
				dc.DrawEllipse(B(L.Belly), null, new Point(30.0, 50.0), 8.0, 10.0);
				if (L.Stripes)
				{
					Pen pen4 = P(L.Dark, 2.2, 0.8);
					dc.DrawGeometry(null, pen4, Curve(new Point(16.5, 42.0), new Point(19.0, 44.0), new Point(18.5, 47.0)));
					dc.DrawGeometry(null, pen4, Curve(new Point(43.5, 42.0), new Point(41.0, 44.0), new Point(41.5, 47.0)));
				}
				double num8 = ((st == CatState.Leaf && leaf > 0.72) ? Math.Sin((leaf - 0.72) / 0.28 * Math.PI) : 0.0);
				dc.DrawEllipse(fur, outline, new Point(24.0, 61.0 - num * 6.0), 5.0, 3.3);
				dc.DrawEllipse(fur, outline, new Point(36.0 + num8 * 6.0, 61.0 - num8 * 20.0 - num2 * 6.0), 5.0, (num8 > 0.1) ? 4.0 : 3.3);
				if (L.Stripes)
				{
					dc.DrawLine(P(L.Dark, 1.0, 0.6), new Point(24.0, 59.5), new Point(24.0, 61.5));
				}
			}
			if (ScarfSeason)
			{
				Brush brush = B(L.Scarf);
				Brush brush2 = B(Color.FromRgb((byte)((double)(int)L.Scarf.R * 0.78), (byte)((double)(int)L.Scarf.G * 0.78), (byte)((double)(int)L.Scarf.B * 0.78)));
				double num9 = (flag ? 32.5 : 36.5);
				dc.DrawRoundedRectangle(brush, null, new Rect(hx - 13.5, num9, 27.0, 5.2), 2.6, 2.6);
				double num10 = Math.Sin(t * 2.3) * 1.2;
				StreamGeometry streamGeometry = new StreamGeometry();
				using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
				{
					streamGeometryContext.BeginFigure(new Point(hx + 5.0, num9 + 3.0), isFilled: true, isClosed: true);
					streamGeometryContext.LineTo(new Point(hx + 10.5, num9 + 3.0), isStroked: true, isSmoothJoin: false);
					streamGeometryContext.LineTo(new Point(hx + 11.5 + num10, num9 + 13.0), isStroked: true, isSmoothJoin: false);
					streamGeometryContext.LineTo(new Point(hx + 6.0 + num10, num9 + 13.5), isStroked: true, isSmoothJoin: false);
				}
				streamGeometry.Freeze();
				dc.DrawGeometry(brush2, null, streamGeometry);
				dc.DrawLine(P(Colors.White, 0.9, 0.35), new Point(hx + 6.5 + num10 * 0.8, num9 + 10.5), new Point(hx + 10.8 + num10 * 0.8, num9 + 10.3));
			}
		}
		double angle = 0.0;
		double offsetY2 = 0.0;
		switch (st)
		{
		case CatState.Music:
			offsetY2 = (0.0 - Math.Abs(Math.Sin(t * 5.5))) * (1.0 + level * 2.0);
			angle = Math.Sin(t * 2.75) * (5.0 + level * 4.0);
			break;
		case CatState.Sleep:
			angle = 8.0;
			offsetY2 = 1.5 + Math.Sin(t * 1.3) * 0.5;
			break;
		case CatState.Think:
			angle = -7.0;
			break;
		case CatState.Tired:
			angle = 4.0;
			offsetY2 = 1.0;
			break;
		case CatState.Offline:
			angle = -4.0;
			offsetY2 = 0.8;
			break;
		case CatState.Leaf:
			angle = -6.0 + leaf * 4.0;
			break;
		case CatState.Type:
			angle = (num2 - num) * 3.0;
			offsetY2 = 0.8 - Math.Max(num, num2) * 1.2;
			break;
		case CatState.Idle:
			offsetY2 = Math.Sin(t * 2.2) * 0.35;
			angle = Math.Sin(t * 0.31) * 2.5;
			break;
		}
		dc.PushTransform(new RotateTransform(angle, hx, hy + 10.0));
		dc.PushTransform(new TranslateTransform(0.0, offsetY2));
		CatState catState = st;
		bool flag4 = (((uint)(catState - 3) <= 2u || catState == CatState.Leaf) ? true : false);
		bool alert = flag4;
		catState = st;
		flag4 = ((catState == CatState.Sleep || (uint)(catState - 10) <= 1u) ? true : false);
		bool droop = flag4;
		double earLift = (alert ? (-2.2) : 0.0);
		double twitch = ((st == CatState.Idle && t % 6.3 < 0.25) ? 2.2 : 0.0);
		if (L.Monkey)
		{
			double[] array = new double[2] { -1.0, 1.0 };
			foreach (double num11 in array)
			{
				dc.DrawEllipse(fur, outline, new Point(hx + 16.5 * num11, hy + 1.0 + earLift * 0.3), 6.2, 6.2);
				dc.DrawEllipse(B(L.Ear), null, new Point(hx + 16.5 * num11, hy + 1.0 + earLift * 0.3), 3.8, 3.8);
			}
		}
		else if (!L.Dog)
		{
			Ear(-1);
			Ear(1);
		}
		if (L.Dog)
		{
			dc.DrawEllipse(fur, outline, new Point(hx, hy), 16.0, 14.5);
			dc.DrawEllipse(B(L.Belly), null, new Point(hx, hy + 6.5), 8.5, 6.2);
			dc.DrawEllipse(B(L.Dark, 0.55), null, new Point(hx - 7.5, hy - 2.0), 4.2, 3.6);
			double[] array = new double[2] { -1.0, 1.0 };
			foreach (double num12 in array)
			{
				double num13 = (alert ? (-38.0) : (droop ? 8.0 : (-8.0 + Math.Sin(t * 1.7 + num12) * 3.0 + ((st == CatState.Joy || st == CatState.Music) ? (Math.Sin(t * 7.0) * 6.0) : 0.0))));
				dc.PushTransform(new RotateTransform(num13 * num12, hx + 12.0 * num12, hy - 9.0));
				dc.DrawEllipse(B(L.Ear), outline, new Point(hx + 15.0 * num12, hy - 1.0), 5.0, 10.0);
				dc.Pop();
			}
		}
		else if (L.Monkey)
		{
			dc.DrawEllipse(fur, outline, new Point(hx, hy), 15.5, 14.5);
			Brush brush3 = B(L.Belly);
			dc.DrawEllipse(brush3, null, new Point(hx - 5.4, hy - 1.0), 6.6, 6.4);
			dc.DrawEllipse(brush3, null, new Point(hx + 5.4, hy - 1.0), 6.6, 6.4);
			dc.DrawEllipse(brush3, null, new Point(hx, hy + 6.5), 9.5, 6.5);
			dc.DrawGeometry(null, P(L.Fur, 2.2), Curve(new Point(hx - 2.0, hy - 13.5), new Point(hx, hy - 18.0), new Point(hx + 3.0, hy - 15.5)));
		}
		else
		{
			dc.DrawEllipse(fur, outline, new Point(hx, hy), 17.0, 14.5);
			dc.DrawEllipse(fur, null, new Point(hx - 13.5, hy + 5.0), 5.0, 4.0);
			dc.DrawEllipse(fur, null, new Point(hx + 13.5, hy + 5.0), 5.0, 4.0);
			dc.DrawEllipse(B(L.Belly, 0.9), null, new Point(hx, hy + 7.0), 7.5, 5.0);
		}
		if (L.Stripes)
		{
			Pen pen5 = P(L.Dark, 1.8, 0.85);
			dc.DrawLine(pen5, new Point(hx, hy - 13.5), new Point(hx, hy - 9.0));
			dc.DrawLine(pen5, new Point(hx - 4.5, hy - 13.0), new Point(hx - 3.5, hy - 9.5));
			dc.DrawLine(pen5, new Point(hx + 4.5, hy - 13.0), new Point(hx + 3.5, hy - 9.5));
		}
		double ex2 = hx - (L.Monkey ? 5.4 : 7.0);
		double ex3 = hx + (L.Monkey ? 5.4 : 7.0);
		double ey = hy + (L.Cat() ? 0.5 : (-1.0));
		Pen lineP = P((L.Line == C("#A3A9B5")) ? C("#C9CED8") : L.Line, 1.5);
		if (L.Fur.R < 80)
		{
			lineP = P(C("#C9CED8"), 1.5);
		}
		double blink = ((t % 4.3 < 0.13) ? 0.12 : 1.0);
		double lx = 0.0;
		double ly = 0.0;
		switch (st)
		{
		case CatState.Think:
			lx = 1.1;
			ly = -1.6;
			break;
		case CatState.Loading:
			lx = Math.Cos(t * 4.0) * 1.2;
			ly = Math.Sin(t * 4.0) * 1.2;
			break;
		case CatState.Offline:
			ly = 1.3;
			break;
		case CatState.Leaf:
		{
			Point point = LeafPos(leaf, t);
			lx = Math.Clamp((point.X - hx) / 12.0, -1.4, 1.4);
			ly = Math.Clamp((point.Y - ey) / 14.0, -1.6, 1.6);
			break;
		}
		case CatState.Message:
		case CatState.Call:
			lx = 1.0;
			ly = -0.6;
			break;
		default:
			lx = Math.Sin(t * 0.37) * 0.9;
			break;
		}
		Eye(ex2);
		Eye(ex3);
		catState = st;
		if ((catState == CatState.Music || (uint)(catState - 6) <= 1u) ? true : false)
		{
			Brush brush4 = B(C("#FF7A93"), 0.35);
			dc.DrawEllipse(brush4, null, new Point(hx - 11.0, hy + 5.0), 3.0, 1.8);
			dc.DrawEllipse(brush4, null, new Point(hx + 11.0, hy + 5.0), 3.0, 1.8);
		}
		if (!L.Cat())
		{
			DogMonkeyFace(dc, L, st, t, hx, hy);
		}
		else
		{
			dc.DrawGeometry(B(C("#F28C9C")), null, Tri(new Point(hx - 1.9, hy + 4.4), new Point(hx + 1.9, hy + 4.4), new Point(hx, hy + 6.4)));
			Pen pen6 = P((L.Fur.R < 80) ? C("#C9CED8") : L.Line, 1.0);
			bool flag5 = st == CatState.Tired && t % 7.0 < 1.3;
			if (st == CatState.Scared || flag5)
			{
				double num14 = (flag5 ? (Math.Sin(t % 7.0 / 1.3 * Math.PI) * 3.2 + 0.6) : 2.2);
				dc.DrawEllipse(B(C("#7A2E3A")), null, new Point(hx, hy + 8.6 + num14 * 0.3), 2.2, num14);
			}
			else if (st == CatState.Joy)
			{
				StreamGeometry streamGeometry2 = new StreamGeometry();
				using (StreamGeometryContext streamGeometryContext2 = streamGeometry2.Open())
				{
					streamGeometryContext2.BeginFigure(new Point(hx - 3.0, hy + 7.2), isFilled: true, isClosed: true);
					streamGeometryContext2.QuadraticBezierTo(new Point(hx, hy + 12.5), new Point(hx + 3.0, hy + 7.2), isStroked: true, isSmoothJoin: false);
				}
				streamGeometry2.Freeze();
				dc.DrawGeometry(B(C("#7A2E3A")), null, streamGeometry2);
			}
			else if (st == CatState.Offline)
			{
				dc.DrawGeometry(null, pen6, Curve(new Point(hx - 2.6, hy + 9.4), new Point(hx, hy + 7.4), new Point(hx + 2.6, hy + 9.4)));
			}
			else
			{
				dc.DrawGeometry(null, pen6, Curve(new Point(hx, hy + 6.4), new Point(hx - 0.6, hy + 8.6), new Point(hx - 2.8, hy + 8.0)));
				dc.DrawGeometry(null, pen6, Curve(new Point(hx, hy + 6.4), new Point(hx + 0.6, hy + 8.6), new Point(hx + 2.8, hy + 8.0)));
			}
			if (L.Cat())
			{
				Pen pen7 = P((L.Fur.R < 80) ? C("#D8DCE4") : L.Line, 0.6, 0.6);
				double num15 = ((st == CatState.Purr) ? (Math.Sin(t * 8.0) * 0.6) : 0.0);
				for (int j = -1; j <= 1; j++)
				{
					dc.DrawLine(pen7, new Point(hx - 8.0, hy + 6.0 + (double)j * 1.2), new Point(hx - 20.0, hy + 4.0 + (double)(j * 3) + num15));
					dc.DrawLine(pen7, new Point(hx + 8.0, hy + 6.0 + (double)j * 1.2), new Point(hx + 20.0, hy + 4.0 + (double)(j * 3) - num15));
				}
			}
		}
		dc.Pop();
		dc.Pop();
		if (flag)
		{
			dc.DrawEllipse(fur, outline, new Point(21.0, 2.0 - num * 4.0), 4.8, 3.2);
			dc.DrawEllipse(fur, outline, new Point(39.0, 2.0 - num2 * 4.0), 4.8, 3.2);
			Pen pen8 = P((L.Fur.R < 80) ? C("#5A5E6A") : L.Line, 0.7, 0.6);
			(double, double)[] array2 = new(double, double)[2]
			{
				(21.0, num * 4.0),
				(39.0, num2 * 4.0)
			};
			for (int i = 0; i < array2.Length; i++)
			{
				var (num16, num17) = array2[i];
				dc.DrawLine(pen8, new Point(num16 - 1.6, 3.2 - num17), new Point(num16 - 1.6, 4.6 - num17));
				dc.DrawLine(pen8, new Point(num16 + 1.6, 3.2 - num17), new Point(num16 + 1.6, 4.6 - num17));
			}
		}
		if (flag)
		{
			dc.Pop();
		}
		dc.Pop();
		if (flag2)
		{
			return;
		}
		Point a = (flag ? new Point(55.0, 30.0) : new Point(52.0, 6.0));
		Brush white = B(Colors.White);
		Brush brush5 = B(C("#1D1F25"));
		switch (st)
		{
		case CatState.Sleep:
		{
			for (int k = 0; k < 3; k++)
			{
				double num18 = (t * 0.45 + (double)k / 3.0) % 1.0;
				Text(dc, "z", Ui, 5.0 + num18 * 5.0, B((L.Fur.R < 80) ? C("#C9CED8") : C("#7C8AA5"), 1.0 - num18), new Point(a.X - 6.0 + num18 * 10.0, a.Y + 12.0 - num18 * 18.0), ppd);
			}
			break;
		}
		case CatState.Music:
		{
			for (int n = 0; n < 2; n++)
			{
				double num20 = (t * 0.6 + (double)n * 0.5) % 1.0;
				Text(dc, (n == 0) ? "♪" : "♫", Sym, 7.0 + num20 * 3.0, B(C("#BF7BFF"), 1.0 - num20), new Point(a.X - 4.0 + Math.Sin(num20 * 6.0) * 3.0, a.Y + 14.0 - num20 * 20.0), ppd);
			}
			break;
		}
		case CatState.Message:
			Bubble("\ue715", Ico, 7.5, B(C("#0A84FF")));
			break;
		case CatState.Call:
			Bubble("\ue717", Ico, 7.5, B(C("#30D158")));
			break;
		case CatState.Offline:
			Bubble("?", Ui, 9.0, B(C("#FF9F0A")));
			break;
		case CatState.Scared:
			Text(dc, "!", Ui, 11.0, B(C("#FF453A")), new Point(a.X - 2.0, a.Y + 2.0 - Math.Abs(Math.Sin(t * 9.0)) * 2.0), ppd);
			Text(dc, "!", Ui, 9.0, B(C("#FF453A")), new Point(a.X + 4.0, a.Y + 4.0 - Math.Abs(Math.Sin(t * 9.0 + 1.0)) * 2.0), ppd);
			break;
		case CatState.Joy:
		{
			for (int num22 = 0; num22 < 2; num22++)
			{
				double num23 = (t * 0.55 + (double)num22 * 0.5) % 1.0;
				Text(dc, "♥", Sym, 6.0 + num23 * 4.0, B(C("#FF5A7A"), 1.0 - num23), new Point(a.X - 6.0 + (double)(num22 * 8), a.Y + 12.0 - num23 * 18.0), ppd);
			}
			break;
		}
		case CatState.Purr:
		{
			double num21 = t * 0.5 % 1.0;
			Text(dc, Loc.T(L.Dog ? "вуф" : (L.Monkey ? "у-у" : "мрр")), Ui, 6.5, B((L.Fur.R < 80) ? C("#C9CED8") : C("#7C8AA5"), Math.Sin(num21 * Math.PI)), new Point(a.X - 1.0, a.Y + 10.0 - num21 * 6.0), ppd);
			break;
		}
		case CatState.Loading:
		{
			for (int m = 0; m < 3; m++)
			{
				double num19 = t * 5.0 + (double)m * 2.1;
				dc.DrawEllipse(B(C("#0A84FF"), 0.4 + (double)m * 0.3), null, new Point(a.X + Math.Cos(num19) * 4.5, a.Y + 4.0 + Math.Sin(num19) * 4.5), 1.4, 1.4);
			}
			break;
		}
		case CatState.Think:
		{
			dc.DrawEllipse(white, null, new Point(a.X - 9.0, a.Y + 10.0), 1.2, 1.2);
			dc.DrawEllipse(white, null, new Point(a.X - 6.0, a.Y + 6.0), 1.8, 1.8);
			dc.DrawEllipse(white, P(Colors.Black, 0.6, 0.15), new Point(a.X + 1.0, a.Y), 8.0, 5.5);
			for (int l = 0; l < 3; l++)
			{
				double a2 = ((t * 2.2 % 3.0 >= (double)l) ? 1.0 : 0.3);
				dc.DrawEllipse(B((brush5 is SolidColorBrush solidColorBrush) ? solidColorBrush.Color : Colors.Black, a2), null, new Point(a.X - 2.8 + (double)l * 2.8, a.Y), 0.95, 0.95);
			}
			break;
		}
		case CatState.Leaf:
		{
			Point center = LeafPos(leaf, t);
			if (leaf < 0.95)
			{
				if (Winter)
				{
					Text(dc, "❄", Sym, 9.0, B(C("#BFE3FF")), center, ppd);
					break;
				}
				dc.PushTransform(new RotateTransform(Math.Sin(t * 3.0) * 40.0 + 30.0, center.X, center.Y));
				dc.DrawEllipse(B(C("#E9A23B")), null, center, 4.0, 2.0);
				dc.DrawLine(P(C("#B5731F"), 0.6), new Point(center.X - 4.0, center.Y), new Point(center.X + 4.0, center.Y));
				dc.Pop();
			}
			break;
		}
		case CatState.Tired:
			break;
		}
		void Bubble(string glyph, Typeface tf, double size, Brush fg)
		{
			double num24 = Math.Sin(t * 3.0) * 1.2;
			dc.DrawEllipse(white, P(Colors.Black, 0.6, 0.15), new Point(a.X, a.Y + num24), 7.5, 7.0);
			dc.DrawGeometry(white, null, Tri(new Point(a.X - 4.5, a.Y + 4.0 + num24), new Point(a.X - 1.0, a.Y + 6.0 + num24), new Point(a.X - 7.0, a.Y + 9.0 + num24)));
			Text(dc, glyph, tf, size, fg, new Point(a.X, a.Y + num24 + 0.3), ppd);
		}
		static double Bump(double s)
		{
			if (!(s >= 0.0) || !(s < 0.17))
			{
				return 0.0;
			}
			return Math.Sin(Math.PI * s / 0.17);
		}
		void Ear(int side)
		{
			double num27 = side;
			double angle2 = (droop ? (22.0 * num27) : (twitch * num27));
			dc.PushTransform(new RotateTransform(angle2, hx + 12.0 * num27, hy - 8.0));
			Geometry geometry2 = Tri(new Point(hx + 15.0 * num27, hy - 6.0), new Point(hx + 13.0 * num27, hy - 21.0 + earLift), new Point(hx + 4.0 * num27, hy - 12.0));
			dc.DrawGeometry(fur, outline, geometry2);
			dc.DrawGeometry(B(L.Ear, 0.9), null, Tri(new Point(hx + 12.6 * num27, hy - 8.5), new Point(hx + 12.2 * num27, hy - 17.5 + earLift), new Point(hx + 7.0 * num27, hy - 12.0)));
			dc.Pop();
		}
		void Eye(double ex)
		{
			switch (st)
			{
			case CatState.Sleep:
			case CatState.Purr:
				dc.DrawGeometry(null, lineP, Curve(new Point(ex - 3.6, ey), new Point(ex, ey + 2.8), new Point(ex + 3.6, ey)));
				break;
			case CatState.Music:
			case CatState.Joy:
				dc.DrawGeometry(null, lineP, Curve(new Point(ex - 3.6, ey + 1.2), new Point(ex, ey - 3.2), new Point(ex + 3.6, ey + 1.2)));
				break;
			case CatState.Scared:
				dc.DrawEllipse(B(L.Eye), P(Colors.Black, 0.6, 0.5), new Point(ex, ey), 4.9, 5.1);
				dc.DrawEllipse(Brushes.Black, null, new Point(ex, ey), 1.1, 1.3);
				dc.DrawEllipse(Brushes.White, null, new Point(ex - 1.6, ey - 2.0), 1.1, 1.1);
				break;
			default:
			{
				double num25 = (alert ? 4.6 : 4.2) * blink * (L.Cat() ? 1.0 : 0.82);
				dc.DrawEllipse(B(L.Eye), null, new Point(ex, ey), L.Cat() ? 3.7 : 3.1, num25);
				if (blink > 0.5)
				{
					dc.DrawEllipse(Brushes.Black, null, new Point(ex + lx, ey + ly * 0.8), 1.6, Math.Min(num25 - 0.6, 3.3));
					dc.DrawEllipse(Brushes.White, null, new Point(ex + lx - 1.1, ey + ly * 0.8 - 1.6), 0.9, 0.9);
				}
				if (st == CatState.Tired)
				{
					dc.DrawRectangle(fur, null, new Rect(ex - 4.2, ey - 5.0, 8.4, 5.2));
					dc.DrawLine(lineP, new Point(ex - 3.8, ey + 0.2), new Point(ex + 3.8, ey + 0.2));
				}
				if (st == CatState.Offline)
				{
					double num26 = ((!(ex < hx)) ? 1 : (-1));
					dc.DrawLine(P((L.Line == C("#A3A9B5")) ? C("#C9CED8") : L.Line, 1.1), new Point(ex - 3.0 * num26, ey - 6.5), new Point(ex + 2.5 * num26, ey - 5.2));
				}
				break;
			}
			}
		}
	}

	private static Geometry DogTail(CatState st, double t, bool hang)
	{
		double num;
		if ((st == CatState.Music || (uint)(st - 6) <= 1u) ? true : false)
		{
			num = 16.0;
		}
		else
		{
			bool flag = ((st == CatState.Sleep || (uint)(st - 10) <= 1u) ? true : false);
			num = (flag ? 0.8 : 4.0);
		}
		double num2 = num;
		int num3;
		if ((st == CatState.Sleep || (uint)(st - 10) <= 1u) ? true : false)
		{
			num3 = 1;
		}
		else
		{
			bool flag = (uint)(st - 6) <= 1u;
			num3 = (flag ? 7 : 4);
		}
		double num4 = num3;
		double num5 = Math.Sin(t * num2) * num4;
		if (!hang)
		{
			return Bez(new Point(42.0, 57.0), new Point(50.0, 56.0), new Point(53.0 + num5 * 0.3, 50.0), new Point(51.0 + num5, 42.0));
		}
		return Bez(new Point(33.0, 52.0), new Point(36.0, 57.0), new Point(38.0 + num5 * 0.4, 60.0), new Point(40.0 + num5, 63.0));
	}

	private static Geometry MonkeyTail(double t, bool hang, double sway)
	{
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			if (hang)
			{
				streamGeometryContext.BeginFigure(new Point(34.0, 50.0), isFilled: false, isClosed: false);
				streamGeometryContext.BezierTo(new Point(40.0, 58.0), new Point(34.0 + sway, 64.0), new Point(40.0 + sway, 70.0), isStroked: true, isSmoothJoin: false);
				streamGeometryContext.BezierTo(new Point(44.0 + sway, 74.0), new Point(48.0 + sway, 69.0), new Point(44.0 + sway, 67.0), isStroked: true, isSmoothJoin: false);
			}
			else
			{
				streamGeometryContext.BeginFigure(new Point(40.0, 59.0), isFilled: false, isClosed: false);
				streamGeometryContext.BezierTo(new Point(58.0, 64.0), new Point(66.0, 48.0), new Point(59.0 + sway * 0.5, 38.0), isStroked: true, isSmoothJoin: false);
				streamGeometryContext.BezierTo(new Point(55.0 + sway * 0.6, 32.0), new Point(48.0 + sway * 0.6, 36.0), new Point(52.0 + sway * 0.6, 41.0), isStroked: true, isSmoothJoin: false);
			}
		}
		streamGeometry.Freeze();
		return streamGeometry;
	}

	private static void DogMonkeyFace(DrawingContext dc, Look L, CatState st, double t, double hx, double hy)
	{
		Brush brush = B(C("#2A1A12"));
		Brush brush2 = B(C("#7A2E3A"));
		Brush brush3 = B(C("#FF7A93"));
		Pen pen = P(L.Line, 1.0);
		bool flag = st == CatState.Tired && t % 7.0 < 1.3;
		if (L.Dog)
		{
			dc.DrawEllipse(brush, null, new Point(hx, hy + 3.6), 3.3, 2.4);
			dc.DrawEllipse(B(Colors.White, 0.6), null, new Point(hx - 1.1, hy + 2.9), 1.0, 0.6);
			dc.DrawLine(pen, new Point(hx, hy + 5.8), new Point(hx, hy + 7.4));
		}
		else
		{
			dc.DrawEllipse(brush, null, new Point(hx - 1.4, hy + 4.4), 0.8, 0.6);
			dc.DrawEllipse(brush, null, new Point(hx + 1.4, hy + 4.4), 0.8, 0.6);
		}
		if (st == CatState.Scared || flag)
		{
			double num = (flag ? (Math.Sin(t % 7.0 / 1.3 * Math.PI) * 3.2 + 0.6) : 2.4);
			dc.DrawEllipse(brush2, null, new Point(hx, hy + 9.2 + num * 0.3), 2.6, num);
		}
		else if ((st == CatState.Music || (uint)(st - 6) <= 1u) ? true : false)
		{
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				streamGeometryContext.BeginFigure(new Point(hx - 4.0, hy + 7.4), isFilled: true, isClosed: true);
				streamGeometryContext.QuadraticBezierTo(new Point(hx, hy + 13.0), new Point(hx + 4.0, hy + 7.4), isStroked: true, isSmoothJoin: false);
			}
			streamGeometry.Freeze();
			dc.DrawGeometry(brush2, null, streamGeometry);
			if (L.Dog)
			{
				dc.DrawEllipse(brush3, null, new Point(hx + 0.6, hy + 11.2 + Math.Sin(t * 9.0) * 0.4), 2.2, 2.9);
			}
		}
		else if (st == CatState.Offline)
		{
			dc.DrawGeometry(null, pen, Curve(new Point(hx - 3.0, hy + 10.0), new Point(hx, hy + 8.0), new Point(hx + 3.0, hy + 10.0)));
		}
		else if (L.Dog)
		{
			dc.DrawGeometry(null, pen, Curve(new Point(hx, hy + 7.4), new Point(hx - 1.0, hy + 9.4), new Point(hx - 3.6, hy + 8.6)));
			dc.DrawGeometry(null, pen, Curve(new Point(hx, hy + 7.4), new Point(hx + 1.0, hy + 9.4), new Point(hx + 3.6, hy + 8.6)));
		}
		else
		{
			dc.DrawGeometry(null, pen, Curve(new Point(hx - 4.5, hy + 8.0), new Point(hx, hy + 10.8), new Point(hx + 4.5, hy + 8.0)));
		}
	}

	private static Point LeafPos(double p, double t)
	{
		return new Point(48.0 - p * 6.0 + Math.Sin(p * 9.0) * 7.0, -18.0 + p * 58.0);
	}
}
