using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class HolidayLayer : FrameworkElement
{
	private sealed class Flake
	{
		public double X;

		public double Y;

		public double Vx;

		public double Vy;

		public double R;

		public double Life;

		public double Max;
	}

	private readonly FrameworkElement _host;

	private readonly Path _shape;

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(66L)
	};

	private readonly List<Flake> _flakes = new List<Flake>();

	private static readonly Random Rnd = new Random();

	private double _time;

	private double _lastW;

	private double _spawnAcc;

	public Func<double> MusicLevel;

	private bool _hidden;

	private static readonly Color[] Bulbs = new Color[7]
	{
		C("#FF3B3B"),
		C("#FFD60A"),
		C("#30D158"),
		C("#0A84FF"),
		C("#FF5ACD"),
		C("#FF9F0A"),
		C("#FFCF6B")
	};

	private double _fw;

	private double _fh;

	private static readonly Brush[,] GlowCache = new Brush[7, 16];

	private static readonly Brush[,] CoreCache = new Brush[7, 16];

	private static readonly Brush CapSnow = Frz(new LinearGradientBrush(Color.FromArgb(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue), Color.FromArgb(250, 218, 230, 248), 90.0));

	private static readonly Pen CapEdge = FrzP(new Pen(new SolidColorBrush(Color.FromArgb(90, 150, 170, 205)), 0.7));

	private Geometry _flatFor;

	private PathGeometry _flat;

	private static readonly Brush HatRed = Frz(new LinearGradientBrush(Color.FromRgb(240, 58, 58), Color.FromRgb(168, 20, 30), 0.0));

	private static readonly Brush HatFur = Frz(new LinearGradientBrush(Color.FromRgb(byte.MaxValue, byte.MaxValue, byte.MaxValue), Color.FromRgb(220, 230, 245), 90.0));

	private static readonly Pen HatEdge = FrzP(new Pen(new SolidColorBrush(Color.FromArgb(70, 60, 0, 0)), 0.7));

	private double _hatKick;

	private static readonly Pen Wire = FrzP(new Pen(new SolidColorBrush(Color.FromArgb(235, 38, 38, 40)), 1.3)
	{
		StartLineCap = PenLineCap.Round,
		EndLineCap = PenLineCap.Round,
		LineJoin = PenLineJoin.Round
	});

	private static readonly Pen WireHi = FrzP(new Pen(new SolidColorBrush(Color.FromArgb(70, byte.MaxValue, byte.MaxValue, byte.MaxValue)), 0.5));

	public bool Paused { get; set; }

	public bool Hidden
	{
		get
		{
			return _hidden;
		}
		set
		{
			if (_hidden != value)
			{
				_hidden = value;
				Refresh();
			}
		}
	}

	private static bool CapOn
	{
		get
		{
			if (Settings.Current.SnowCap)
			{
				return Settings.Current.ScreenSnow;
			}
			return false;
		}
	}

	private static Color C(string s)
	{
		return (Color)ColorConverter.ConvertFromString(s);
	}

	public HolidayLayer(FrameworkElement host, Path shape)
	{
		_host = host;
		_shape = shape;
		base.IsHitTestVisible = false;
		_t.Tick += delegate
		{
			Step();
		};
	}

	public void Refresh()
	{
		bool flag = !_hidden && Holiday.Active && (CapOn || Settings.Current.SantaHat || Settings.Current.Garland != "off");
		base.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		if (flag)
		{
			_t.Start();
		}
		else
		{
			_t.Stop();
			_flakes.Clear();
		}
		InvalidateVisual();
	}

	public void Follow(double w, double h)
	{
		_fw = w;
		_fh = h;
		if (!Paused && base.Visibility == Visibility.Visible)
		{
			InvalidateVisual();
		}
	}

	private (double Y, double K)[] CapLine(double w, double pad, int n)
	{
		(double, double)[] array = new(double, double)[n + 1];
		for (int i = 0; i <= n; i++)
		{
			array[i] = (0.0, 1.0);
		}
		if (_shape.Data == null)
		{
			return array;
		}
		if (_flatFor != _shape.Data)
		{
			_flatFor = _shape.Data;
			try
			{
				_flat = _shape.Data.GetFlattenedPathGeometry(0.5, ToleranceType.Absolute);
			}
			catch
			{
				_flat = null;
			}
		}
		if (_flat == null)
		{
			return array;
		}
		double step = (w - pad * 2.0) / (double)n;
		double[] y = new double[n + 1];
		Array.Fill(y, double.MaxValue);
		foreach (PathFigure figure in _flat.Figures)
		{
			Point p = figure.StartPoint;
			foreach (PathSegment segment in figure.Segments)
			{
				if (segment is PolyLineSegment polyLineSegment)
				{
					foreach (Point point in polyLineSegment.Points)
					{
						Seg(point);
					}
				}
				else if (segment is LineSegment lineSegment)
				{
					Seg(lineSegment.Point);
				}
			}
			Seg(figure.StartPoint);
			void Seg(Point q)
			{
				double num4 = Math.Min(p.X, q.X);
				double num5 = Math.Max(p.X, q.X);
				if (num5 - num4 > 0.01)
				{
					for (int m = Math.Max(0, (int)Math.Ceiling((num4 - pad) / step)); m <= n && pad + (double)m * step <= num5; m++)
					{
						y[m] = Math.Min(y[m], p.Y + (q.Y - p.Y) * (pad + (double)m * step - p.X) / (q.X - p.X));
					}
				}
				p = q;
			}
		}
		double num = double.MaxValue;
		double[] array2 = y;
		foreach (double val in array2)
		{
			num = Math.Min(num, val);
		}
		if (num == double.MaxValue)
		{
			return array;
		}
		for (int k = 0; k <= n; k++)
		{
			if (y[k] == double.MaxValue)
			{
				y[k] = num;
			}
		}
		for (int l = 0; l <= n; l++)
		{
			double num2 = (y[Math.Min(n, l + 1)] - y[Math.Max(0, l - 1)]) / (step * (double)((l == 0 || l == n) ? 1 : 2));
			double num3 = 1.0 / Math.Sqrt(1.0 + num2 * num2);
			array[l] = (y[l] - num, Math.Clamp((num3 - 0.6) / 0.35, 0.0, 1.0));
		}
		return array;
	}

	private Rect IslandRect()
	{
		try
		{
			Point point = _host.TranslatePoint(new Point(_host.ActualWidth / 2.0, 0.0), this);
			double num = ((_fw > 0.0) ? _fw : _host.ActualWidth);
			double height = ((_fh > 0.0) ? _fh : _host.ActualHeight);
			return new Rect(point.X - num / 2.0, point.Y, num, height);
		}
		catch
		{
			return Rect.Empty;
		}
	}

	private static Brush BulbGlow(int ci, int lv)
	{
		Brush brush = GlowCache[ci, lv];
		if (brush != null)
		{
			return brush;
		}
		Color color = Bulbs[ci];
		double num = (double)lv / 15.0;
		brush = new RadialGradientBrush(Color.FromArgb((byte)(150.0 * num), color.R, color.G, color.B), Color.FromArgb(0, color.R, color.G, color.B));
		brush.Freeze();
		return GlowCache[ci, lv] = brush;
	}

	private static Brush BulbCore(int ci, int lv)
	{
		Brush brush = CoreCache[ci, lv];
		if (brush != null)
		{
			return brush;
		}
		Color color = Bulbs[ci];
		double num = (double)lv / 15.0;
		brush = new SolidColorBrush(Color.FromArgb((byte)(120.0 + 135.0 * num), color.R, color.G, color.B));
		brush.Freeze();
		return CoreCache[ci, lv] = brush;
	}

	private void Step()
	{
		if (Paused || !base.IsVisible)
		{
			return;
		}
		double totalSeconds = _t.Interval.TotalSeconds;
		_time += totalSeconds;
		Rect rect = IslandRect();
		if (rect.IsEmpty || rect.Width < 10.0)
		{
			return;
		}
		_ = (double)Math.Clamp(Settings.Current.SnowAmount, 10, 200) / 100.0;
		if (_lastW > 0.0 && Math.Abs(rect.Width - _lastW) > 3.0)
		{
			_hatKick = Math.Clamp(_hatKick + (rect.Width - _lastW) * 0.08, -10.0, 10.0);
		}
		_hatKick *= 0.9;
		_lastW = rect.Width;
		for (int num = _flakes.Count - 1; num >= 0; num--)
		{
			Flake flake = _flakes[num];
			flake.Life += totalSeconds;
			flake.X += (flake.Vx + Math.Sin(_time * 2.0 + flake.Y * 0.05) * 6.0) * totalSeconds;
			flake.Y += flake.Vy * totalSeconds;
			flake.Vy = Math.Min(flake.Vy + 30.0 * totalSeconds, 45.0);
			if (flake.Life > flake.Max || flake.Y > base.ActualHeight)
			{
				_flakes.RemoveAt(num);
			}
		}
		if (_flakes.Count > 400)
		{
			_flakes.RemoveRange(0, _flakes.Count - 400);
		}
		InvalidateVisual();
	}

	private static Brush Frz(Brush b)
	{
		b.Freeze();
		return b;
	}

	private static Pen FrzP(Pen p)
	{
		p.Freeze();
		return p;
	}

	private void DrawSantaHat(DrawingContext dc, Rect r)
	{
		double num = Math.Clamp(Math.Min(r.Height, 40.0) / 36.0, 0.85, 1.1);
		double offsetX = r.Left + 4.0 * num;
		double offsetY = r.Top + Math.Min(r.Height / 2.0, 18.0 * num);
		double num2 = Math.Sin(_time * 2.1) * 4.0 + _hatKick;
		dc.PushTransform(new TranslateTransform(offsetX, offsetY));
		dc.PushTransform(new RotateTransform(-76.0 + num2 * 0.6));
		dc.PushTransform(new ScaleTransform(num, num));
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(new Point(-13.0, -3.0), isFilled: true, isClosed: true);
			streamGeometryContext.BezierTo(new Point(-11.0, -14.0), new Point(-3.0, -24.0), new Point(9.0 + num2 * 0.4, -25.0), isStroked: true, isSmoothJoin: true);
			streamGeometryContext.BezierTo(new Point(6.0, -19.0), new Point(9.0, -11.0), new Point(13.0, -3.0), isStroked: true, isSmoothJoin: true);
		}
		streamGeometry.Freeze();
		dc.DrawGeometry(HatRed, HatEdge, streamGeometry);
		dc.DrawRoundedRectangle(HatFur, HatEdge, new Rect(-16.0, -7.0, 32.0, 9.0), 4.5, 4.5);
		dc.DrawEllipse(HatFur, HatEdge, new Point(10.0 + num2 * 0.5, -26.0), 4.6, 4.6);
		dc.Pop();
		dc.Pop();
		dc.Pop();
	}

	private double Bright(Settings s, int i, double level)
	{
		string garland = s.Garland;
		if (!(garland == "wave"))
		{
			if (garland == "music")
			{
				return 0.2 + 0.8 * Math.Clamp(level * (0.6 + 0.4 * Math.Sin((double)i * 1.3 + _time * 6.0)), 0.0, 1.0);
			}
			return 0.45 + 0.55 * ((Math.Sin(_time * (1.6 + (double)(i % 5) * 0.5) + (double)i * 2.1) + 1.0) / 2.0);
		}
		return 0.25 + 0.75 * Math.Pow((Math.Sin(_time * 4.0 - (double)i * 0.45) + 1.0) / 2.0, 2.0);
	}

	private void Bulb(DrawingContext dc, Point p, int ci, double b)
	{
		int num = Math.Clamp((int)Math.Round(b * 15.0), 0, 15);
		dc.DrawEllipse(BulbGlow(ci, num), null, p, 7.5, 7.5);
		dc.DrawEllipse(BulbCore(ci, num), null, p, 2.6, 2.6);
		if (num > 9)
		{
			dc.DrawEllipse(Brushes.White, null, new Point(p.X - 0.6, p.Y - 0.7), 0.8, 0.8);
		}
	}

	private void DrawSagGarland(DrawingContext dc, Rect r, Settings s)
	{
		if (_flatFor != _shape.Data)
		{
			_flatFor = _shape.Data;
			try
			{
				_flat = _shape.Data.GetFlattenedPathGeometry(0.5, ToleranceType.Absolute);
			}
			catch
			{
				_flat = null;
			}
		}
		PathGeometry flat = _flat;
		if (flat == null)
		{
			return;
		}
		bool flag = (s.GarlandColors ?? "warm") == "warm";
		double level = MusicLevel?.Invoke() ?? 0.0;
		int num = Math.Clamp((int)(2.0 * (r.Width + Math.Min(r.Height, 200.0)) / 24.0), 10, 120);
		Point[] array = new Point[num];
		for (int i = 0; i < num; i++)
		{
			flat.GetPointAtFractionLength((double)i / (double)num, out var point, out var tangent);
			double num2 = Math.Sqrt(tangent.X * tangent.X + tangent.Y * tangent.Y);
			double num3 = ((num2 > 0.0) ? (tangent.Y / num2) : 0.0);
			double num4 = ((num2 > 0.0) ? ((0.0 - tangent.X) / num2) : 0.0);
			double num5 = Math.Min(point.Y + num4 * 2.5, r.Height + 1.5);
			array[i] = new Point(r.Left + point.X + num3 * 2.5, r.Top + num5);
		}
		StreamGeometry streamGeometry = new StreamGeometry();
		List<Point> list = new List<Point>(num + 6);
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(array[0], isFilled: false, isClosed: false);
			for (int j = 0; j < num; j++)
			{
				Point point2 = array[j];
				Point point3 = array[(j + 1) % num];
				double num6 = point3.X - point2.X;
				double num7 = point3.Y - point2.Y;
				double num8 = Math.Sqrt(num6 * num6 + num7 * num7);
				double num9 = ((num8 > 0.0) ? (Math.Abs(num6) / num8) : 0.0);
				bool flag2 = (point2.Y + point3.Y) / 2.0 > r.Top + r.Height / 2.0;
				double num10 = Math.Sin(_time * 1.3 + (double)j * 0.7) * 0.6;
				double num11 = num9 * (flag2 ? 7.5 : 4.2) + 0.6 + num10;
				Point point4 = new Point((point2.X + point3.X) / 2.0, (point2.Y + point3.Y) / 2.0 + num11 * 2.0);
				streamGeometryContext.QuadraticBezierTo(point4, point3, isStroked: true, isSmoothJoin: true);
				list.Add(new Point((point2.X + point3.X) / 2.0, (point2.Y + point3.Y) / 2.0 + num11 + 1.5));
			}
			(int, double)[] array2 = new(int, double)[2]
			{
				(-1, 34.0),
				(1, 26.0)
			};
			for (int k = 0; k < array2.Length; k++)
			{
				(int, double) tuple = array2[k];
				int item = tuple.Item1;
				double item2 = tuple.Item2;
				double num12 = ((item < 0) ? (r.Left + Math.Min(r.Height / 2.0, 18.0) * 0.7) : (r.Right - Math.Min(r.Height / 2.0, 18.0) * 0.7));
				Point startPoint = new Point(num12, r.Top + r.Height + 1.0);
				double num13 = Math.Sin(_time * 1.7 + (double)item) * 4.0;
				Point point5 = new Point(num12 + (double)(item * 6) + num13, startPoint.Y + item2);
				streamGeometryContext.BeginFigure(startPoint, isFilled: false, isClosed: false);
				streamGeometryContext.BezierTo(new Point(num12 + (double)(item * 2), startPoint.Y + item2 * 0.35), new Point(point5.X - (double)(item * 4), point5.Y - item2 * 0.3), point5, isStroked: true, isSmoothJoin: true);
				list.Add(new Point(num12 + (double)(item * 3) + num13 * 0.4, startPoint.Y + item2 * 0.5));
				list.Add(new Point(point5.X, point5.Y + 2.0));
			}
		}
		streamGeometry.Freeze();
		dc.DrawGeometry(null, Wire, streamGeometry);
		dc.DrawGeometry(null, WireHi, streamGeometry);
		for (int l = 0; l < list.Count; l++)
		{
			Bulb(dc, list[l], flag ? 6 : (l % 6), Bright(s, l, level));
		}
	}

	protected override void OnRender(DrawingContext dc)
	{
		if (!Holiday.Active)
		{
			return;
		}
		Rect r = IslandRect();
		if (r.IsEmpty)
		{
			return;
		}
		Settings current = Settings.Current;
		foreach (Flake flake in _flakes)
		{
			double num = Math.Clamp(1.0 - flake.Life / flake.Max, 0.0, 1.0);
			dc.DrawEllipse(new SolidColorBrush(Color.FromArgb((byte)(230.0 * num), byte.MaxValue, byte.MaxValue, byte.MaxValue)), null, new Point(flake.X, flake.Y), flake.R, flake.R);
		}
		if (current.Garland != "off" && (current.GarlandStyle ?? "sag") == "sag" && _shape.Data != null)
		{
			DrawSagGarland(dc, r, current);
		}
		else if (current.Garland != "off" && _shape.Data != null)
		{
			if (_flatFor != _shape.Data)
			{
				_flatFor = _shape.Data;
				try
				{
					_flat = _shape.Data.GetFlattenedPathGeometry(0.5, ToleranceType.Absolute);
				}
				catch
				{
					_flat = null;
				}
			}
			PathGeometry flat = _flat;
			if (flat != null)
			{
				int num2 = Math.Clamp((int)(2.0 * (r.Width + r.Height) / 15.0), 8, 160);
				double num3 = MusicLevel?.Invoke() ?? 0.0;
				dc.PushTransform(new TranslateTransform(r.Left, r.Top));
				for (int i = 0; i < num2; i++)
				{
					flat.GetPointAtFractionLength(((double)i + 0.5) / (double)num2, out var point, out var _);
					int ci = i % Bulbs.Length;
					string garland = current.Garland;
					double num4 = ((garland == "wave") ? (0.25 + 0.75 * Math.Pow((Math.Sin(_time * 4.0 - (double)i * 0.45) + 1.0) / 2.0, 2.0)) : ((!(garland == "music")) ? (0.3 + 0.7 * ((Math.Sin(_time * (2.2 + (double)(i % 5) * 0.7) + (double)i * 2.1) + 1.0) / 2.0)) : (0.2 + 0.8 * Math.Clamp(num3 * (0.6 + 0.4 * Math.Sin((double)i * 1.3 + _time * 6.0)), 0.0, 1.0))));
					int lv = Math.Clamp((int)Math.Round(num4 * 15.0), 0, 15);
					dc.DrawEllipse(BulbGlow(ci, lv), null, point, 6.5, 6.5);
					dc.DrawEllipse(BulbCore(ci, lv), null, point, 2.3, 2.3);
				}
				dc.Pop();
			}
		}
		if (CapOn && !current.EdgeStyle && r.Width > 30.0)
		{
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				double num5 = r.Left + 5.0;
				double num6 = r.Right - 5.0;
				double top = r.Top;
				(double, double)[] array = CapLine(r.Width, 5.0, Math.Max(10, (int)((num6 - num5) / 5.0)));
				double num7 = Math.Clamp(r.Height / 36.0, 1.0, 1.6);
				int num8 = Math.Max(10, (int)((num6 - num5) / 5.0));
				streamGeometryContext.BeginFigure(new Point(num5, top + array[0].Item1 + 3.0 * array[0].Item2), isFilled: true, isClosed: true);
				for (int j = 0; j <= num8; j++)
				{
					double num9 = (double)j / (double)num8;
					double x = num5 + (num6 - num5) * num9;
					double num10 = Math.Pow(Math.Sin(Math.PI * num9), 0.5);
					double num11 = 0.65 + 0.35 * Math.Abs(Math.Sin((double)j * 0.9)) + 0.15 * Math.Sin((double)j * 2.7);
					streamGeometryContext.LineTo(new Point(x, top + array[j].Item1 - (1.0 + num10 * 4.2 * num7 * num11) * array[j].Item2), isStroked: true, isSmoothJoin: true);
				}
				streamGeometryContext.LineTo(new Point(num6, top + array[num8].Item1 + 3.0 * array[num8].Item2), isStroked: true, isSmoothJoin: true);
				for (int num12 = num8; num12 >= 0; num12--)
				{
					double num13 = (double)num12 / (double)num8;
					double x2 = num5 + (num6 - num5) * num13;
					double num14 = Math.Pow(Math.Sin(Math.PI * num13), 0.4);
					double num15 = 2.0 + num14 * Math.Max(0.0, Math.Sin((double)num12 * 1.9) * 1.3 + Math.Sin((double)num12 * 0.53) * 0.9) * 3.2 * num7;
					streamGeometryContext.LineTo(new Point(x2, top + array[num12].Item1 + num15 * array[num12].Item2), isStroked: true, isSmoothJoin: true);
				}
			}
			streamGeometry.Freeze();
			dc.DrawGeometry(CapSnow, CapEdge, streamGeometry);
		}
		if (current.SantaHat && r.Width > 30.0)
		{
			DrawSantaHat(dc, r);
		}
	}
}
