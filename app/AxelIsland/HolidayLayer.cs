using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AxelIsland;

public sealed class HolidayLayer : FrameworkElement
{
	// The pompom reaches 33 DIPs left of the host, the longest hanging
	// strand reaches 45 below it (including the bulb's radial glow).
	internal const double HatPadding = 36;
	internal const double StrandPadding = 48;
	internal static bool HasHat => Holiday.Active && Settings.Current.SantaHat;
	internal static bool HasStrands => Holiday.Active && Settings.Current.Garland != "off" &&
		(Settings.Current.GarlandStyle ?? "sag") == "sag";

	private Rect _island;
	private double _radius;
	private Point _leftAnchor;
	private Point _rightAnchor;
	private readonly List<Point> _anchors = new();
	private readonly List<Point> _lights = new();

	private readonly Path _shape;

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(66L)
	};

	private readonly System.Diagnostics.Stopwatch _clock = new();

	private double _time;

	private double _lastW;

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

	// _hatKick changes in steps on the 66 ms tick; the drawn value eases towards it.
	private double _hatSway;

	private double _hatSwayAt;

	private static readonly Pen Wire = FrzP(new Pen(new SolidColorBrush(Color.FromArgb(235, 38, 38, 40)), 1.3)
	{
		StartLineCap = PenLineCap.Round,
		EndLineCap = PenLineCap.Round,
		LineJoin = PenLineJoin.Round
	});

	private static readonly Pen WireHi = FrzP(new Pen(new SolidColorBrush(Color.FromArgb(70, byte.MaxValue, byte.MaxValue, byte.MaxValue)), 0.5));

	private bool _paused;

	public bool Paused
	{
		get => _paused;
		set
		{
			if (_paused == value) return;
			_paused = value;
			UpdateTimer();
			if (!_paused) InvalidateVisual();
		}
	}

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

	private static bool CapOn => Settings.Current.SnowCap && Settings.Current.ScreenSnow && !Settings.Current.EdgeStyle;

	private static Color C(string s)
	{
		return (Color)ColorConverter.ConvertFromString(s);
	}

	public HolidayLayer(Path shape)
	{
		_shape = shape;
		IsHitTestVisible = false;
		_t.Tick += (_, _) => Step();
		IsVisibleChanged += (_, _) => UpdateTimer();
	}

	public void Refresh()
	{
		bool show = !_hidden && Holiday.Active && (CapOn || Settings.Current.SantaHat || Settings.Current.Garland != "off");
		Visibility = show ? Visibility.Visible : Visibility.Collapsed;
		_flatFor = null;
		_flat = null;
		_anchors.Clear();
		UpdateTimer();
		InvalidateVisual();
	}

	private void UpdateTimer()
	{
		if (IsVisible && !Paused && (Settings.Current.SantaHat || Settings.Current.Garland != "off"))
		{
			_clock.Start();
			_t.Start();
		}
		else
		{
			_t.Stop();
			_clock.Stop();
			_hatKick = _hatSway = _lastW = 0;
		}
	}

	public void Follow(double width, double height, double inset, double radius)
	{
				// In docked mode the first 22 DIPs of the host are above the screen.
		_island = new Rect(0, inset, width, height);
		_radius = radius;
		if (!Paused && IsVisible)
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
		_time = _clock.Elapsed.TotalSeconds;
		if (_lastW > 0 && Math.Abs(_island.Width - _lastW) > 3)
		{
			_hatKick = Math.Clamp(_hatKick + (_island.Width - _lastW) * 0.08, -10, 10);
		}
		_hatKick *= 0.9;
		_lastW = _island.Width;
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
		double dt = Math.Clamp(_time - _hatSwayAt, 0, 0.1);
		_hatSwayAt = _time;
		_hatSway += (_hatKick - _hatSway) * (1 - Math.Exp(-dt * 9));
		double sway = Math.Sin(_time * 2.1) * 4 + _hatSway;
		double angle = (r.Top > 0 ? -86 : -76) + sway * 0.6;
		Point pompom = new Point(10 + sway * 0.5, -26);
		double radians = angle * Math.PI / 180;
		double pompomTop = pompom.X * Math.Sin(radians) + pompom.Y * Math.Cos(radians) - 5;
		double clearance = r.Top > 0 ? 0 : 8;
		double minY = (1 - Math.Min(-18, pompomTop)) * num - clearance;
		double y = Math.Max(minY, Math.Min(r.Height / 2, 18 * num));
		dc.PushTransform(new TranslateTransform(4 * num, r.Top + y));
		dc.PushTransform(new RotateTransform(angle));
		dc.PushTransform(new ScaleTransform(num, num));
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(new Point(-13.0, -3.0), isFilled: true, isClosed: true);
			streamGeometryContext.BezierTo(new Point(-11.0, -14.0), new Point(-3.0, -24.0), new Point(9.0 + sway * 0.4, -25.0), isStroked: true, isSmoothJoin: true);
			streamGeometryContext.BezierTo(new Point(6.0, -19.0), new Point(9.0, -11.0), new Point(13.0, -3.0), isStroked: true, isSmoothJoin: true);
		}
		streamGeometry.Freeze();
		dc.DrawGeometry(HatRed, HatEdge, streamGeometry);
		dc.DrawRoundedRectangle(HatFur, HatEdge, new Rect(-16.0, -7.0, 32.0, 9.0), 4.5, 4.5);
		dc.DrawEllipse(HatFur, HatEdge, pompom, 4.6, 4.6);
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
			if (s.GarlandStyle == "edge")
			{
				return 0.3 + 0.7 * ((Math.Sin(_time * (2.2 + i % 5 * 0.7) + i * 2.1) + 1) / 2);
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

	// Walk the flattened outline once per geometry, not once per lamp per tick.
	// Keep the spacing stable as the island expands. New lights enter near the hat.
	private void LayoutGarland(Rect r, bool sag)
	{
		_anchors.Clear();
		double spacing = sag ? 24 : 15;
		double distance = sag ? 0 : spacing / 2;
		foreach (PathFigure figure in _flat.Figures)
		{
			Point start = Visible(figure.StartPoint);
			Point from = start;
			foreach (PathSegment segment in figure.Segments)
			{
				if (segment is PolyLineSegment poly)
				{
					foreach (Point point in poly.Points) AddSegment(Visible(point));
				}
				else if (segment is LineSegment line)
				{
					AddSegment(Visible(line.Point));
				}
			}
			AddSegment(start);
			if (_anchors.Count > 1 && (_anchors[^1] - _anchors[0]).Length < spacing * 0.55)
			{
				_anchors.RemoveAt(_anchors.Count - 1);
			}

			void AddSegment(Point to)
			{
				Vector delta = to - from;
				double length = delta.Length;
				if (length < 0.001) return;
				Vector direction = delta / length;
				while (distance < length)
				{
					Point light = from + direction * distance;
					if (sag) light += new Vector(direction.Y, -direction.X) * 2.5;
					if (r.Top > 0) light.Y = Math.Max(r.Top + (sag ? 2.0 : 7.0), light.Y);
					_anchors.Add(light);
					distance += spacing;
				}
				distance -= length;
				from = to;
			}
		}

		if (sag && _anchors.Count >= 4)
		{
			_leftAnchor = FixCorner(-1);
			_rightAnchor = FixCorner(1);
		}

		// The rounded corners are stable throughout a resize. The nearest
		// evenly spaced node alone would jump by one pitch at a time.
		Point FixCorner(int side)
		{
			double reach = _radius + 2.5;
			double x = _radius - reach * 0.5;
			Point corner = new Point(side < 0 ? x : r.Width - x, r.Bottom - _radius + reach * Math.Sqrt(0.75));
			int closest = 0;
			for (int i = 1; i < _anchors.Count; i++)
			{
				if ((_anchors[i] - corner).LengthSquared < (_anchors[closest] - corner).LengthSquared) closest = i;
			}
			_anchors[closest] = corner;
			return corner;
		}

		Point Visible(Point p) => new Point(p.X, Math.Max(p.Y, r.Top));
	}

	private void DrawGarland(DrawingContext dc, Rect r, Settings settings, bool sag)
	{
		if (_anchors.Count < 4) return;
		if (sag) DrawWire(dc, r);
		var lights = sag ? _lights : _anchors;
		bool warm = (settings.GarlandColors ?? "warm") == "warm";
		double level = MusicLevel?.Invoke() ?? 0;
		for (int i = 0; i < lights.Count; i++)
		{
			int color = warm ? 6 : i % (sag ? 6 : Bulbs.Length);
			double brightness = Bright(settings, i, level);
			if (sag)
			{
				Bulb(dc, lights[i], color, brightness);
			}
			else
			{
				int lv = Math.Clamp((int)Math.Round(brightness * 15), 0, 15);
				dc.DrawEllipse(BulbGlow(color, lv), null, lights[i], 6.5, 6.5);
				dc.DrawEllipse(BulbCore(color, lv), null, lights[i], 2.3, 2.3);
			}
		}
	}

	private void DrawWire(DrawingContext dc, Rect r)
	{
		_lights.Clear();
		var wire = new StreamGeometry();
		using (var path = wire.Open())
		{
			path.BeginFigure(_anchors[0], false, false);
			for (int i = 0; i < _anchors.Count; i++)
			{
				Point a = _anchors[i], b = _anchors[(i + 1) % _anchors.Count];
				Vector delta = b - a;
				Point middle = a + delta / 2;
				double horizontal = Math.Abs(delta.X) / Math.Max(1, delta.Length);
				bool bottom = middle.Y > r.Top + r.Height / 2;
				double swing = 0.6 + Math.Sin(_time * 1.3 + i * 0.7) * 0.6;
				double sag = horizontal * (bottom ? 7.5 : 4.2) + swing;
				path.QuadraticBezierTo(new Point(middle.X, middle.Y + sag * 2), b, true, true);
				double lampY = middle.Y + sag + 1.5;
				if (r.Top > 0) lampY = Math.Max(r.Top + 7.5, lampY);
				_lights.Add(new Point(middle.X, lampY));
			}
			Strand(-1, 34);
			Strand(1, 26);

			// Attach each tail to an actual wire node, including on rounded corners.
			void Strand(int side, double drop)
			{
				Point anchor = side < 0 ? _leftAnchor : _rightAnchor;
				double sway = Math.Sin(_time * 1.7 + side) * 4;
				Point end = new Point(anchor.X + side * 6 + sway, anchor.Y + drop);
				Point a = new Point(anchor.X + side * 2, anchor.Y + drop * 0.35);
				Point b = new Point(end.X - side * 4, end.Y - drop * 0.3);
				path.BeginFigure(anchor, false, false);
				path.BezierTo(a, b, end, true, true);
				_lights.Add(anchor + ((a - anchor) * 3 + (b - anchor) * 3 + (end - anchor)) / 8);
				_lights.Add(new Point(end.X, end.Y + 2));
			}
		}
		wire.Freeze();
		dc.DrawGeometry(null, Wire, wire);
		dc.DrawGeometry(null, WireHi, wire);
	}

	protected override void OnRender(DrawingContext dc)
	{
		_time = _clock.Elapsed.TotalSeconds;
		Rect r = _island;
		if (!Holiday.Active || r.Width <= 0 || r.Height <= 0) return;
		Settings current = Settings.Current;
		bool sag = (current.GarlandStyle ?? "sag") == "sag";
		if (_shape.Data != null && (current.Garland != "off" || CapOn))
		{
			if (_flatFor != _shape.Data)
			{
				_flatFor = _shape.Data;
				_flat = _flatFor.GetFlattenedPathGeometry(0.5, ToleranceType.Absolute);
				if (current.Garland != "off") LayoutGarland(r, sag);
			}
		}
		if (CapOn && r.Width > 30.0)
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
					streamGeometryContext.LineTo(new Point(x, Math.Max(-7.5, top + array[j].Item1 - (1.0 + num10 * 4.2 * num7 * num11) * array[j].Item2)), isStroked: true, isSmoothJoin: true);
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
		if (current.Garland != "off" && _shape.Data != null) DrawGarland(dc, r, current, sag);
		if (current.SantaHat && r.Width > 30.0)
		{
			DrawSantaHat(dc, r);
		}
	}
}
