using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class SeasonLayer : FrameworkElement
{
	private sealed class P
	{
		public double X;

		public double Y;

		public double Vx;

		public double Vy;

		public double Size;

		public double Rot;

		public double VRot;

		public double Phase;

		public int Kind;
	}

	private readonly List<P> _ps = new List<P>();

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(42L)
	};

	private static readonly Random Rnd = new Random();

	private string _season;

	private double _time;

	private static readonly Brush[] Petal = new Brush[4]
	{
		F("#FFB7D5"),
		F("#FF8FB8"),
		F("#FFD6E7"),
		F("#F7A1C4")
	};

	private static readonly Brush[] Leaf = new Brush[5]
	{
		F("#FF9F0A"),
		F("#FF6B35"),
		F("#E0482F"),
		F("#FFC23D"),
		F("#C9541C")
	};

	private static readonly Brush Snow = F("#FFFFFF", 230);

	private static readonly Brush SnowSoft = F("#FFFFFF", 120);

	private static readonly Geometry LeafGeo = Geometry.Parse("M0,-1 C0.7,-0.6 0.7,0.6 0,1 C-0.7,0.6 -0.7,-0.6 0,-1 Z");

	public bool Paused { get; set; }

	public string Season
	{
		get
		{
			return _season;
		}
		set
		{
			if (_season == value)
			{
				return;
			}
			_season = value;
			_ps.Clear();
			if (string.IsNullOrEmpty(value))
			{
				_t.Stop();
				base.Visibility = Visibility.Collapsed;
			}
			else
			{
				base.Visibility = Visibility.Visible;
				if (value == "winter" || value == "summer")
				{
					_t.Stop();
				}
				else
				{
					_t.Start();
				}
			}
			InvalidateVisual();
		}
	}

	private int Target
	{
		get
		{
			string season = _season;
			if (!(season == "winter"))
			{
				if (season == "summer")
				{
					return 0;
				}
				return (int)Math.Clamp(base.ActualWidth * base.ActualHeight / 7000.0, 3.0, 26.0);
			}
			return 0;
		}
	}

	private static Brush F(string c, byte a = byte.MaxValue)
	{
		Color color = (Color)ColorConverter.ConvertFromString(c);
		color.A = a;
		SolidColorBrush solidColorBrush = new SolidColorBrush(color);
		solidColorBrush.Freeze();
		return solidColorBrush;
	}

	public SeasonLayer()
	{
		base.IsHitTestVisible = false;
		_t.Tick += delegate
		{
			Step();
		};
	}

	private void Spawn(bool anywhere)
	{
		P p = new P
		{
			X = Rnd.NextDouble() * base.ActualWidth,
			Y = (anywhere ? (Rnd.NextDouble() * base.ActualHeight) : (-6.0)),
			Phase = Rnd.NextDouble() * Math.PI * 2.0,
			Rot = Rnd.NextDouble() * 360.0,
			VRot = (Rnd.NextDouble() - 0.5) * 120.0,
			Kind = Rnd.Next(5)
		};
		string season = _season;
		if (!(season == "winter"))
		{
			if (season == "spring")
			{
				p.Size = 2.2 + Rnd.NextDouble() * 2.2;
				p.Vy = 9.0 + Rnd.NextDouble() * 10.0;
				p.Vx = 6.0 + Rnd.NextDouble() * 10.0;
			}
			else
			{
				p.Size = 3.0 + Rnd.NextDouble() * 3.0;
				p.Vy = 12.0 + Rnd.NextDouble() * 12.0;
				p.Vx = (Rnd.NextDouble() - 0.3) * 14.0;
			}
		}
		else
		{
			p.Size = 0.8 + Rnd.NextDouble() * 2.0;
			p.Vy = 10.0 + p.Size * 7.0;
			p.Vx = (Rnd.NextDouble() - 0.5) * 8.0;
		}
		_ps.Add(p);
	}

	private void Step()
	{
		if (Paused || !base.IsVisible || base.ActualWidth < 10.0)
		{
			return;
		}
		double totalSeconds = _t.Interval.TotalSeconds;
		_time += totalSeconds;
		while (_ps.Count < Target)
		{
			Spawn(_ps.Count < Target / 2);
		}
		for (int num = _ps.Count - 1; num >= 0; num--)
		{
			P p = _ps[num];
			p.Y += p.Vy * totalSeconds;
			p.X += (p.Vx + Math.Sin(_time * 1.6 + p.Phase) * 8.0) * totalSeconds;
			p.Rot += p.VRot * totalSeconds;
			if (p.Y > base.ActualHeight + 8.0 || p.X < -10.0 || p.X > base.ActualWidth + 10.0)
			{
				_ps.RemoveAt(num);
			}
		}
		if (_ps.Count > Target + 10)
		{
			_ps.RemoveRange(0, _ps.Count - Target);
		}
		InvalidateVisual();
	}

	protected override void OnRender(DrawingContext dc)
	{
		double actualWidth = base.ActualWidth;
		double actualHeight = base.ActualHeight;
		if (actualWidth < 2.0 || actualHeight < 2.0 || string.IsNullOrEmpty(_season))
		{
			return;
		}
		bool flag = actualHeight > 90.0;
		switch (_season)
		{
		case "summer":
			DrawSummer(dc, actualWidth, actualHeight, flag);
			break;
		case "spring":
			if (flag)
			{
				DrawSpringGround(dc, actualWidth, actualHeight);
			}
			break;
		case "autumn":
			if (flag)
			{
				DrawAutumnGround(dc, actualWidth, actualHeight);
			}
			break;
		case "winter":
			if (flag)
			{
				DrawWinterGround(dc, actualWidth, actualHeight);
			}
			break;
		}
		foreach (P p in _ps)
		{
			switch (_season)
			{
			case "winter":
				dc.DrawEllipse((p.Size > 2.0) ? Snow : SnowSoft, null, new Point(p.X, p.Y), p.Size, p.Size);
				break;
			case "spring":
				dc.PushTransform(new TranslateTransform(p.X, p.Y));
				dc.PushTransform(new RotateTransform(p.Rot));
				dc.DrawEllipse(Petal[p.Kind % Petal.Length], null, new Point(0.0, 0.0), p.Size, p.Size * 0.6);
				dc.Pop();
				dc.Pop();
				break;
			case "autumn":
				dc.PushTransform(new TranslateTransform(p.X, p.Y));
				dc.PushTransform(new RotateTransform(p.Rot));
				dc.PushTransform(new ScaleTransform(p.Size * 0.75, p.Size * 1.1));
				dc.DrawGeometry(Leaf[p.Kind % Leaf.Length], null, LeafGeo);
				dc.Pop();
				dc.Pop();
				dc.Pop();
				break;
			}
		}
	}

	private static void DrawSummer(DrawingContext dc, double w, double h, bool big)
	{
		if (!big)
		{
			return;
		}
		double num = 22.0;
		Point center = new Point(w - 70.0, 42.0);
		RadialGradientBrush brush = new RadialGradientBrush(Color.FromArgb(110, byte.MaxValue, 214, 10), Color.FromArgb(0, byte.MaxValue, 214, 10));
		dc.DrawEllipse(brush, null, center, num * 2.4, num * 2.4);
		dc.DrawEllipse(F("#FFD60A", 210), null, center, num, num);
		double num2 = (double)Environment.TickCount64 / 1000.0;
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			double num3 = h - 46.0;
			streamGeometryContext.BeginFigure(new Point(0.0, num3), isFilled: true, isClosed: true);
			for (double num4 = 0.0; num4 <= w; num4 += 8.0)
			{
				streamGeometryContext.LineTo(new Point(num4, num3 + Math.Sin(num4 / 34.0 + num2 * 1.4) * 3.0), isStroked: true, isSmoothJoin: true);
			}
			streamGeometryContext.LineTo(new Point(w, h), isStroked: true, isSmoothJoin: false);
			streamGeometryContext.LineTo(new Point(0.0, h), isStroked: true, isSmoothJoin: false);
		}
		dc.DrawGeometry(F("#0A84FF", 70), null, streamGeometry);
		StreamGeometry streamGeometry2 = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext2 = streamGeometry2.Open())
		{
			streamGeometryContext2.BeginFigure(new Point(0.0, h - 16.0), isFilled: true, isClosed: true);
			streamGeometryContext2.BezierTo(new Point(w * 0.3, h - 26.0), new Point(w * 0.7, h - 8.0), new Point(w, h - 20.0), isStroked: true, isSmoothJoin: true);
			streamGeometryContext2.LineTo(new Point(w, h), isStroked: true, isSmoothJoin: false);
			streamGeometryContext2.LineTo(new Point(0.0, h), isStroked: true, isSmoothJoin: false);
		}
		dc.DrawGeometry(F("#F5C77E", 70), null, streamGeometry2);
	}

	private static void DrawSpringGround(DrawingContext dc, double w, double h)
	{
		Brush brush = F("#34C759", 60);
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(new Point(0.0, h - 14.0), isFilled: true, isClosed: true);
			streamGeometryContext.BezierTo(new Point(w * 0.25, h - 26.0), new Point(w * 0.6, h - 6.0), new Point(w, h - 22.0), isStroked: true, isSmoothJoin: true);
			streamGeometryContext.LineTo(new Point(w, h), isStroked: true, isSmoothJoin: false);
			streamGeometryContext.LineTo(new Point(0.0, h), isStroked: true, isSmoothJoin: false);
		}
		dc.DrawGeometry(brush, null, streamGeometry);
		Random random = new Random(7);
		for (int i = 0; i < 9; i++)
		{
			double num = 30.0 + (double)i * (w - 60.0) / 8.0 + (double)random.Next(-10, 10);
			double num2 = h - 12.0 - (double)random.Next(0, 8);
			dc.DrawLine(new Pen(F("#34C759", 120), 1.2), new Point(num, num2 + 8.0), new Point(num, num2));
			Brush brush2 = Petal[i % Petal.Length];
			for (int j = 0; j < 5; j++)
			{
				double num3 = (double)j * Math.PI * 2.0 / 5.0;
				dc.DrawEllipse(brush2, null, new Point(num + Math.Cos(num3) * 2.6, num2 + Math.Sin(num3) * 2.6), 2.1, 2.1);
			}
			dc.DrawEllipse(F("#FFD60A"), null, new Point(num, num2), 1.4, 1.4);
		}
	}

	private static void DrawAutumnGround(DrawingContext dc, double w, double h)
	{
		Random random = new Random(3);
		for (int i = 0; i < 22; i++)
		{
			double offsetX = random.NextDouble() * w;
			double offsetY = h - 3.0 - random.NextDouble() * 9.0;
			dc.PushTransform(new TranslateTransform(offsetX, offsetY));
			dc.PushTransform(new RotateTransform(random.Next(0, 180)));
			dc.PushTransform(new ScaleTransform(3.0, 4.5));
			dc.PushOpacity(0.55);
			dc.DrawGeometry(Leaf[i % Leaf.Length], null, LeafGeo);
			dc.Pop();
			dc.Pop();
			dc.Pop();
			dc.Pop();
		}
	}

	private static void DrawWinterGround(DrawingContext dc, double w, double h)
	{
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(new Point(0.0, h - 10.0), isFilled: true, isClosed: true);
			streamGeometryContext.BezierTo(new Point(w * 0.2, h - 22.0), new Point(w * 0.45, h - 4.0), new Point(w * 0.7, h - 16.0), isStroked: true, isSmoothJoin: true);
			streamGeometryContext.BezierTo(new Point(w * 0.85, h - 24.0), new Point(w * 0.95, h - 10.0), new Point(w, h - 14.0), isStroked: true, isSmoothJoin: true);
			streamGeometryContext.LineTo(new Point(w, h), isStroked: true, isSmoothJoin: false);
			streamGeometryContext.LineTo(new Point(0.0, h), isStroked: true, isSmoothJoin: false);
		}
		dc.DrawGeometry(F("#FFFFFF", 70), null, streamGeometry);
	}
}
