using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace VisualWinda;

internal sealed class SnowTractors
{
	private sealed class Car
	{
		public double X;

		public double Scale;

		public double Wheel;

		public double Bob;

		public double Puff;

		public double Load;
	}

	private sealed class Bit
	{
		public double X;

		public double Y;

		public double Vx;

		public double Vy;

		public double R;

		public double Life;

		public double Max;

		public bool Smoke;
	}

	private sealed record Look(Brush Body, Brush Dark, Brush Roof, Brush Hub);

	private static readonly Random Rnd = new Random();

	private readonly List<Car> _cars = new List<Car>();

	private readonly List<Bit> _bits = new List<Bit>();

	private int _dir = 1;

	private double _time;

	private double _rest = 8.0;

	public const double Tall = 88.0;

	private static readonly Look Red = new Look(G("#FF6B5E", "#E2362B"), B("#A81E18"), G("#FFFFFF", "#DDE6F5"), B("#FFD24A"));

	private static readonly Pen Ink = P("#1E2233", 2.2);

	private static readonly Pen InkThin = P("#1E2233", 1.5);

	private static readonly Pen Tread = P("#555B70", 3.0);

	private static readonly Pen Steel = P("#FFFFFF", 2.0);

	private static readonly Brush Tire = G("#3A3F52", "#232636");

	private static readonly Brush Glass = G("#D9F3FF", "#93D4F7");

	private static readonly Brush Dark = B("#1E2233");

	private static readonly Brush White = Brushes.White;

	private static readonly Brush Pipe = B("#6B7288");

	private static readonly Brush Blade = G("#FFC04A", "#F08A1D");

	private static readonly Brush Lamp = B("#FFF1A8");

	private static readonly Brush Glare = B("#99FFFFFF");

	private static readonly Brush Hat = G("#FF4B4B", "#D3202B");

	private static readonly Brush Heap = G("#FFFFFF", "#D3E1F6");

	private static readonly Brush Shade = B("#30101830");

	private static readonly Brush Beacon = B("#FF9F0A");

	private static readonly Pen HeapEdge = P("#8C9DBBDD", 1.0);

	private static readonly Brush Beam = MakeBeam();

	private static readonly Brush Flash = MakeFlash();

	private static readonly Brush Smoke = B("#B9C2D3");

	private static readonly Geometry HoodG = Path("M-16,-20 L-16,-47 Q-16,-50 -12,-50 L30,-48 Q45,-47 46,-34 L46,-22 Q46,-18 42,-18 L-14,-18 Z");

	private static readonly Geometry CabG = Path("M-50,-36 L-46,-78 Q-45,-82 -41,-82 L-14,-82 Q-9,-82 -8,-77 L-3,-36 Z");

	private static readonly Geometry GlassG = Path("M-43,-44 L-40,-73 Q-39.5,-76 -37,-76 L-17,-76 Q-14,-76 -13.5,-73 L-9,-44 Z");

	private static readonly Geometry RoofG = Path("M-52,-81 Q-52,-88 -45,-88 L-10,-88 Q-3,-88 -3,-81 Z");

	private static readonly Geometry FenderG = Path("M-58,-20 Q-56,-48 -31,-48 Q-8,-48 -5,-22 L-12,-22 Q-15,-40 -31,-40 Q-48,-40 -50,-20 Z");

	private static readonly Geometry BladeG = Path("M54,-36 Q66,-33 60,-18 Q59,-8 72,-1 L62,0 Q50,-6 51,-18 Q52,-28 54,-36 Z");

	private static readonly Geometry BeamG = Path("M45,-35 L150,-52 L150,-4 L45,-27 Z");

	private static readonly Geometry HatG = Path("M-41,-87 Q-39,-108 -21,-107 Q-10,-105 -4,-95 Q-14,-99 -15,-87 Z");

	private static readonly Geometry GlareG = Path("M-36,-73 L-29,-73 L-34,-47 L-40,-47 Z M-26,-73 L-23,-73 L-28,-47 L-31,-47 Z");

	private static readonly Geometry HeapG = Path("M50,1 Q56,-22 70,-20 Q84,-19 92,-8 Q97,-2 104,1 Z");

	public bool Active
	{
		get
		{
			if (_cars.Count <= 0)
			{
				return _bits.Count > 0;
			}
			return true;
		}
	}

	public bool Driving => _cars.Count > 0;

	public bool Ready(double[] ground, double dt, Func<double, bool> covered, double width)
	{
		_rest -= dt;
		if (_rest > 0.0 || Driving)
		{
			return false;
		}
		_rest = 2.0;
		if (ground.Average() < 77.44)
		{
			return false;
		}
		int num = 0;
		for (int i = 0; i < 12; i++)
		{
			if (!covered(width * ((double)i + 0.5) / 12.0))
			{
				num++;
			}
		}
		return num >= 6;
	}

	public void Go(double width)
	{
		if (!Driving)
		{
			_dir = ((Rnd.Next(2) == 0) ? 1 : (-1));
			double num = ((_dir > 0) ? 0.0 : width);
			_cars.Add(new Car
			{
				X = num - (double)(_dir * 95),
				Scale = 1.0
			});
		}
	}

	public void Step(double dt, double[] ground, double col, double groundY, double width, Func<double, bool> covered)
	{
		_time += dt;
		for (int num = _cars.Count - 1; num >= 0; num--)
		{
			Car car = _cars[num];
			double scale = car.Scale;
			double num2 = car.X + (double)(_dir * 66) * scale;
			double val = HeightAt(ground, col, num2 + (double)(_dir * 40));
			double num3 = 125.0 / (1.0 + Math.Min(val, 500.0) / 260.0);
			car.X += (double)_dir * num3 * dt;
			car.Wheel += num3 * dt / (21.0 * scale);
			car.Bob = Math.Sin(_time * 17.0 + (double)num) * 0.7 + Math.Sin(_time * 5.3 + (double)(num * 2)) * 0.8;
			double num4 = Plow(ground, col, num2, 0.0);
			car.Load = car.Load * Math.Pow(0.35, dt) + num4 * 0.012;
			if (!covered(num2))
			{
				int num5 = (int)Math.Min(6.0, num4 / 16.0 + Rnd.NextDouble() * 0.5);
				for (int i = 0; i < num5; i++)
				{
					if (_bits.Count >= 170)
					{
						break;
					}
					_bits.Add(new Bit
					{
						X = num2 + (double)_dir * Rnd.NextDouble() * 12.0,
						Y = groundY - 4.0 - Rnd.NextDouble() * 22.0,
						Vx = (double)_dir * (30.0 + Rnd.NextDouble() * 170.0),
						Vy = 0.0 - (70.0 + Rnd.NextDouble() * 190.0),
						R = 1.3 + Rnd.NextDouble() * 2.7,
						Max = 1.6
					});
				}
				if ((car.Puff -= dt) <= 0.0)
				{
					car.Puff = 0.2 + Rnd.NextDouble() * 0.12;
					_bits.Add(new Bit
					{
						Smoke = true,
						X = car.X + (double)(_dir * 27) * scale,
						Y = groundY - 72.0 * scale,
						Vx = (double)(-_dir) * (12.0 + Rnd.NextDouble() * 14.0),
						Vy = -24.0 - Rnd.NextDouble() * 12.0,
						R = 3.0 * scale,
						Max = 1.3
					});
				}
			}
			if ((_dir > 0) ? (car.X > width + 110.0) : (car.X < -110.0))
			{
				_cars.RemoveAt(num);
			}
		}
		for (int num6 = _bits.Count - 1; num6 >= 0; num6--)
		{
			Bit bit = _bits[num6];
			bit.Life += dt;
			bit.X += bit.Vx * dt;
			bit.Y += bit.Vy * dt;
			if (bit.Smoke)
			{
				bit.R += 5.0 * dt;
			}
			else
			{
				bit.Vy += 420.0 * dt;
			}
			if (bit.Life > bit.Max || (!bit.Smoke && bit.Y > groundY))
			{
				_bits.RemoveAt(num6);
			}
		}
		if (!Driving && _rest < 60.0)
		{
			_rest = 60.0;
		}
	}

	private static double HeightAt(double[] g, double col, double x)
	{
		int num = (int)(x / col);
		if (num >= 0 && num < g.Length)
		{
			return g[num];
		}
		return 0.0;
	}

	private double Plow(double[] g, double col, double blade, double left)
	{
		double num = 0.0;
		for (int i = 0; i < g.Length; i++)
		{
			double num2 = ((double)i * col - blade) * (double)_dir;
			double num3 = ((num2 <= 0.0) ? left : (24.0 + num2 * 1.25));
			if (g[i] > num3)
			{
				num += g[i] - num3;
				g[i] = num3;
			}
		}
		return num;
	}

	private static Brush B(string c)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c));
		solidColorBrush.Freeze();
		return solidColorBrush;
	}

	private static Brush G(string a, string c)
	{
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(a), (Color)ColorConverter.ConvertFromString(c), 90.0);
		linearGradientBrush.Freeze();
		return linearGradientBrush;
	}

	private static Pen P(string c, double w)
	{
		Pen pen = new Pen(B(c), w);
		pen.LineJoin = PenLineJoin.Round;
		pen.StartLineCap = PenLineCap.Round;
		pen.EndLineCap = PenLineCap.Round;
		pen.Freeze();
		return pen;
	}

	private static Geometry Path(string d)
	{
		Geometry geometry = Geometry.Parse(d);
		geometry.Freeze();
		return geometry;
	}

	private static Brush MakeBeam()
	{
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush(Color.FromArgb(110, byte.MaxValue, 236, 150), Color.FromArgb(0, byte.MaxValue, 236, 150), 0.0);
		linearGradientBrush.Freeze();
		return linearGradientBrush;
	}

	private static Brush MakeFlash()
	{
		RadialGradientBrush radialGradientBrush = new RadialGradientBrush(Color.FromArgb(190, byte.MaxValue, 170, 40), Color.FromArgb(0, byte.MaxValue, 170, 40));
		radialGradientBrush.Freeze();
		return radialGradientBrush;
	}

	public void Draw(DrawingContext dc, double groundY, bool hat)
	{
		foreach (Bit bit in _bits)
		{
			if (bit.Smoke)
			{
				dc.PushOpacity(0.55 * (1.0 - bit.Life / bit.Max));
				dc.DrawEllipse(Smoke, null, new Point(bit.X, bit.Y), bit.R, bit.R);
				dc.Pop();
			}
		}
		for (int num = _cars.Count - 1; num >= 0; num--)
		{
			Car car = _cars[num];
			dc.PushTransform(new MatrixTransform((double)_dir * car.Scale, 0.0, 0.0, car.Scale, car.X, groundY + 1.0));
			DrawCar(dc, car, hat);
			dc.Pop();
		}
		foreach (Bit bit2 in _bits)
		{
			if (!bit2.Smoke)
			{
				dc.DrawEllipse(White, HeapEdge, new Point(bit2.X, bit2.Y), bit2.R, bit2.R);
			}
		}
	}

	private void DrawCar(DrawingContext dc, Car c, bool hat)
	{
		Look red = Red;
		dc.DrawEllipse(Shade, null, new Point(2.0, 0.0), 62.0, 3.5);
		dc.DrawGeometry(Beam, null, BeamG);
		dc.PushTransform(new TranslateTransform(0.0, c.Bob));
		dc.DrawRoundedRectangle(Pipe, Ink, new Rect(23.0, -67.0, 7.0, 20.0), 2.0, 2.0);
		dc.DrawRoundedRectangle(Pipe, Ink, new Rect(21.0, -71.0, 11.0, 5.0), 2.0, 2.0);
		dc.DrawGeometry(red.Body, Ink, CabG);
		dc.DrawGeometry(Glass, InkThin, GlassG);
		dc.DrawGeometry(Glare, null, GlareG);
		dc.DrawLine(InkThin, new Point(-13.0, -44.0), new Point(-18.0, -52.0));
		dc.DrawLine(InkThin, new Point(-22.0, -50.0), new Point(-14.0, -54.5));
		dc.DrawGeometry(red.Roof, Ink, RoofG);
		dc.DrawGeometry(red.Body, Ink, HoodG);
		dc.DrawLine(InkThin, new Point(-6.0, -40.0), new Point(10.0, -39.4));
		dc.DrawLine(InkThin, new Point(-6.0, -34.0), new Point(10.0, -33.6));
		dc.DrawEllipse(Lamp, InkThin, new Point(42.0, -37.0), 5.0, 5.5);
		for (int i = 0; i < 3; i++)
		{
			dc.DrawLine(InkThin, new Point(33 + i * 4, -29.0), new Point(33 + i * 4, -23.0));
		}
		dc.DrawGeometry(red.Dark, Ink, FenderG);
		if (hat)
		{
			dc.DrawGeometry(Hat, Ink, HatG);
			dc.DrawRoundedRectangle(White, InkThin, new Rect(-45.0, -92.0, 34.0, 7.5), 3.7, 3.7);
			dc.DrawEllipse(White, InkThin, new Point(-3.5, -94.0), 4.6, 4.6);
		}
		else
		{
			bool flag = (_time * 2.4 + c.Scale * 3.0) % 1.0 < 0.5;
			if (flag)
			{
				dc.DrawEllipse(Flash, null, new Point(-28.0, -92.0), 20.0, 20.0);
			}
			dc.DrawRoundedRectangle(flag ? Beacon : red.Dark, InkThin, new Rect(-33.0, -95.0, 10.0, 8.0), 3.0, 3.0);
		}
		dc.Pop();
		double num = Math.Clamp(0.45 + c.Load, 0.45, 1.5);
		dc.PushTransform(new ScaleTransform(0.7 + num * 0.3, num, 52.0, 0.0));
		dc.DrawGeometry(Heap, HeapEdge, HeapG);
		dc.Pop();
		dc.DrawLine(Ink, new Point(42.0, -22.0), new Point(54.0, -16.0));
		dc.DrawGeometry(Blade, Ink, BladeG);
		Wheel(dc, new Point(-31.0, -20.0), 20.0, c.Wheel, red);
		Wheel(dc, new Point(27.0, -13.5), 13.5, c.Wheel * 20.0 / 13.5, red);
	}

	private static void Wheel(DrawingContext dc, Point c, double r, double a, Look k)
	{
		dc.DrawEllipse(Tire, Ink, c, r, r);
		for (int i = 0; i < 10; i++)
		{
			double num = a + (double)i * Math.PI / 5.0;
			dc.DrawLine(Tread, new Point(c.X + Math.Cos(num) * r * 0.78, c.Y + Math.Sin(num) * r * 0.78), new Point(c.X + Math.Cos(num) * r * 0.9, c.Y + Math.Sin(num) * r * 0.9));
		}
		dc.DrawEllipse(k.Hub, InkThin, c, r * 0.52, r * 0.52);
		for (int j = 0; j < 4; j++)
		{
			double num2 = a + (double)j * Math.PI / 2.0;
			dc.DrawEllipse(Dark, null, new Point(c.X + Math.Cos(num2) * r * 0.3, c.Y + Math.Sin(num2) * r * 0.3), r * 0.07, r * 0.07);
		}
		dc.DrawEllipse(White, null, c, r * 0.12, r * 0.12);
	}
}
