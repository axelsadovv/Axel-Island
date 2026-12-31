using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VisualWinda;

public sealed class FireworksWindow : Window
{
	private sealed class P
	{
		public double X;

		public double Y;

		public double Px;

		public double Py;

		public double Vx;

		public double Vy;

		public double Life;

		public double Max;

		public double Ty;

		public double Gr;

		public double Spin;

		public int C;

		public byte Kind;

		public bool Big;
	}

	private sealed class Letter
	{
		public ImageSource Img;

		public double W;

		public double H;

		public double Mid;

		public bool Landed;
	}

	private sealed class Layer : FrameworkElement
	{
		private readonly FireworksWindow _w;

		public Layer(FireworksWindow w)
		{
			_w = w;
			base.IsHitTestVisible = false;
		}

		protected override void OnRender(DrawingContext dc)
		{
			_w.Draw(dc);
		}
	}

	private static readonly Random Rnd = new Random();

	private static readonly System.Windows.Media.Color[] Cols = new System.Windows.Media.Color[11]
	{
		C("#FF4D4D"),
		C("#FFD60A"),
		C("#30D158"),
		C("#40C8FF"),
		C("#FF5ACD"),
		C("#FF9F0A"),
		C("#BF7BFF"),
		Colors.White,
		C("#FFCF6B"),
		C("#FF5A7A"),
		C("#FFE9B0")
	};

	private const int Plain = 8;

	private const int Gold = 8;

	private const int Heart = 9;

	private const int Spark = 10;

	private const int Levels = 8;

	private const double FlyAt = 8.0;

	private const double CardAt = 8.9;

	private readonly List<P> _p = new List<P>();

	private readonly Stopwatch _clock = Stopwatch.StartNew();

	private readonly double _duration;

	private readonly int _year;

	private readonly Action _after;

	private readonly Layer _layer;

	private readonly System.Windows.Media.Pen[,] _pens = new System.Windows.Media.Pen[Cols.Length, 8];

	private readonly ImageSource[,] _glow = new ImageSource[Cols.Length, 8];

	private double _glowR;

	private readonly System.Windows.Media.Brush[,] _fill = new System.Windows.Media.Brush[Cols.Length, 8];

	private readonly List<P>[,] _bucket = new List<P>[Cols.Length, 8];

	private static FireworksWindow _one;

	private double _time;

	private double _next;

	private double _was;

	private double _flash;

	private double _s = 1.0;

	private double _ix;

	private double _iy;

	private double _drawn;

	private bool _salvo;

	private bool _afterDone;

	private Letter[] _letters;

	private Letter _yearImg;

	private double _rad;

	private static bool _gpuFailed;

	private readonly bool _gpu = IslandWindow.Gpu && !_gpuFailed;

	private static readonly Typeface Fat = new Typeface(new System.Windows.Media.FontFamily("Segoe UI Black, Segoe UI"), FontStyles.Normal, FontWeights.Black, FontStretches.Normal);

	private static readonly System.Windows.Media.Brush Night = MakeNight();

	private static System.Windows.Media.Color C(string s)
	{
		return (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(s);
	}

	private static IntPtr KeepLayered(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
	{
		if (msg == 124 && (int)w.ToInt64() == -20)
		{
			Marshal.WriteInt32(l, 4, Marshal.ReadInt32(l, 4) | 0x80020);
			handled = true;
		}
		else if (msg == 132)
		{
			handled = true;
			return new IntPtr(-1);
		}
		return IntPtr.Zero;
	}

	private FireworksWindow(double seconds, int year, Action after)
	{
		_duration = seconds;
		_year = year;
		_after = after;
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = !_gpu;
		base.Background = (_gpu ? System.Windows.Media.Brushes.Transparent : null);
		base.Topmost = true;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.ResizeMode = ResizeMode.NoResize;
		base.Content = (_layer = new Layer(this));
		for (int i = 0; i < Cols.Length; i++)
		{
			for (int j = 0; j < 8; j++)
			{
				_bucket[i, j] = new List<P>();
			}
		}
		base.SourceInitialized += delegate
		{
			IntPtr handle = new WindowInteropHelper(this).Handle;
			long num = (long)Native.GetWindowLongPtr(handle, -20);
			if (_gpu)
			{
				HwndSource.FromHwnd(handle).AddHook(KeepLayered);
				num |= 0x80000;
			}
			Native.SetWindowLongPtr(handle, -20, new IntPtr(num | 0x20 | 0x80 | 0x8000000));
			if (_gpu)
			{
				Perf.GpuTransparent(handle);
				bool flag = Native.SetLayeredWindowAttributes(handle, 0u, byte.MaxValue, 2u);
				long num2 = (long)Native.GetWindowLongPtr(handle, -20);
				if (!flag || (num2 & 0x80020) != 524320)
				{
					Log.Write($"fireworks gpu: {flag} {num2:X}, рисую по-старому");
					_gpuFailed = true;
					base.Dispatcher.BeginInvoke((Action)delegate
					{
						if (_one == this)
						{
							Launch(_duration, _year, _after);
						}
					});
				}
			}
			Rectangle bounds = IslandWindow.IslandScreen.Bounds;
			IntPtr intPtr = ((Hub.Island == null) ? IntPtr.Zero : new WindowInteropHelper(Hub.Island).Handle);
			Native.SetWindowPos(handle, (intPtr == IntPtr.Zero) ? Native.HWND_TOPMOST : intPtr, bounds.Left, bounds.Top, bounds.Width, bounds.Height - 2, 16u);
			Native.SetWindowPos(handle, (intPtr == IntPtr.Zero) ? Native.HWND_TOPMOST : intPtr, bounds.Left, bounds.Top, bounds.Width, bounds.Height - 2, 16u);
		};
		base.Loaded += delegate
		{
			Prepare();
			_clock.Restart();
			CompositionTarget.Rendering += Frame;
		};
		base.Closed += delegate
		{
			CompositionTarget.Rendering -= Frame;
			if (_one == this)
			{
				_one = null;
			}
		};
	}

	private void GoUnder()
	{
		IntPtr intPtr = ((Hub.Island == null) ? IntPtr.Zero : new WindowInteropHelper(Hub.Island).Handle);
		IntPtr handle = new WindowInteropHelper(this).Handle;
		if (intPtr != IntPtr.Zero && handle != IntPtr.Zero)
		{
			Native.SetWindowPos(handle, intPtr, 0, 0, 0, 0, 19u);
		}
	}

	public static void Launch(double seconds)
	{
		Launch(seconds, 0, null);
	}

	public static bool Launch(double seconds, int year, Action after)
	{
		if (NewYearMidnight.Busy)
		{
			return false;
		}
		_one?.Close();
		_one = new FireworksWindow(seconds, year, after);
		_one.Show();
		_one.GoUnder();
		return true;
	}

	private void Prepare()
	{
		double actualWidth = base.ActualWidth;
		double actualHeight = base.ActualHeight;
		_s = Math.Max(0.6, Math.Min(actualWidth / 680.0, actualHeight / 430.0));
		double num = 0.6 + _s * 0.7;
		int i;
		for (i = 0; i < Cols.Length; i++)
		{
			for (int j = 0; j < 8; j++)
			{
				double num2 = ((double)j + 1.0) / 8.0;
				_pens[i, j] = Mk(num2, num * ((i == 10) ? 2.4 : 2.0));
				_glow[i, j] = Soft(Cols[i], num2 * 0.42);
				_fill[i, j] = _pens[i, j].Brush;
			}
		}
		_glowR = num * 6.0;
		FindIsland();
		if (_year != 0)
		{
			MakeLetters(actualWidth);
		}
		System.Windows.Media.Pen Mk(double op, double th)
		{
			SolidColorBrush solidColorBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(255.0 * op), Cols[i].R, Cols[i].G, Cols[i].B));
			solidColorBrush.Freeze();
			System.Windows.Media.Pen pen = new System.Windows.Media.Pen(solidColorBrush, th);
			pen.StartLineCap = PenLineCap.Round;
			pen.EndLineCap = PenLineCap.Round;
			pen.Freeze();
			return pen;
		}
	}

	private static ImageSource Soft(System.Windows.Media.Color c, double op)
	{
		byte[] array = new byte[4096];
		for (int i = 0; i < 32; i++)
		{
			for (int j = 0; j < 32; j++)
			{
				double num = Math.Sqrt(((double)j - 15.5) * ((double)j - 15.5) + ((double)i - 15.5) * ((double)i - 15.5)) / 15.5;
				double num2 = ((num >= 1.0) ? 0.0 : (op * (1.0 - num) * (1.0 - num)));
				int num3 = (i * 32 + j) * 4;
				array[num3] = (byte)((double)(int)c.B * num2);
				array[num3 + 1] = (byte)((double)(int)c.G * num2);
				array[num3 + 2] = (byte)((double)(int)c.R * num2);
				array[num3 + 3] = (byte)(255.0 * num2);
			}
		}
		BitmapSource bitmapSource = BitmapSource.Create(32, 32, 96.0, 96.0, PixelFormats.Pbgra32, null, array, 128);
		bitmapSource.Freeze();
		return bitmapSource;
	}

	private void FindIsland()
	{
		_ix = base.ActualWidth / 2.0;
		_iy = 30.0;
		try
		{
			Grid grid = Hub.Island?.IslandHost;
			if (grid != null && grid.IsVisible)
			{
				System.Windows.Point point = PointFromScreen(grid.PointToScreen(new System.Windows.Point(grid.ActualWidth / 2.0, 0.0)));
				if (point.X > 0.0 && point.X < base.ActualWidth && point.Y > -50.0 && point.Y < base.ActualHeight)
				{
					_ix = point.X;
					_iy = point.Y + 27.0;
				}
			}
		}
		catch
		{
		}
	}

	private void MakeLetters(double w)
	{
		string text = Loc.T("С Новым годом!");
		double dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
		double num = 60.0 * _s;
		double val = Math.Min(600.0 * _s, w * 0.9) / Sum(num);
		num *= Math.Min(1.12, val);
		double k = num / 60.0;
		double num2 = (0.0 - Sum(num)) / 2.0;
		_rad = 620.0 * _s;
		_letters = new Letter[text.Length];
		for (int i = 0; i < text.Length; i++)
		{
			double num3 = Ft(text[i].ToString(), num).WidthIncludingTrailingWhitespace + ((text[i] == ' ') ? (num * 0.06) : (num * 0.12));
			Letter letter = ((text[i] == ' ') ? new Letter
			{
				Landed = true
			} : Draw(Ft(text[i].ToString(), num), k, dpi, Colors.White, C("#F3F7FF"), C("#9FC3FF"), C("#14265E")));
			letter.Mid = num2 + num3 / 2.0;
			num2 += num3;
			_letters[i] = letter;
		}
		_yearImg = Draw(Ft(_year.ToString(), 52.0 * _s), _s, dpi, C("#FFE45C"), C("#FFC400"), C("#C77A00"), C("#5A2C00"));
		FormattedText Ft(string s, double z)
		{
			return new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Fat, z, System.Windows.Media.Brushes.White, dpi);
		}
		double Sum(double z)
		{
			double num4 = 0.0;
			string text2 = text;
			for (int j = 0; j < text2.Length; j++)
			{
				char c = text2[j];
				num4 += Ft(c.ToString(), z).WidthIncludingTrailingWhitespace + ((c == ' ') ? (z * 0.06) : (z * 0.12));
			}
			return num4;
		}
	}

	private static Letter Draw(FormattedText ft, double k, double dpi, System.Windows.Media.Color top, System.Windows.Media.Color bottom, System.Windows.Media.Color side, System.Windows.Media.Color edge)
	{
		double num = 14.0 * k;
		double num2 = ft.WidthIncludingTrailingWhitespace + num * 2.0;
		double num3 = ft.Height + num * 2.0;
		Geometry g = ft.BuildGeometry(new System.Windows.Point(num, num));
		g.Freeze();
		LinearGradientBrush brush = new LinearGradientBrush(top, bottom, 90.0)
		{
			MappingMode = BrushMappingMode.Absolute,
			StartPoint = new System.Windows.Point(0.0, g.Bounds.Top),
			EndPoint = new System.Windows.Point(0.0, g.Bounds.Bottom + 4.0 * k)
		};
		DrawingVisual drawingVisual = new DrawingVisual();
		DrawingContext dc = drawingVisual.RenderOpen();
		try
		{
			Layer(new SolidColorBrush(edge), edge, 15.0, 5.0);
			for (int i = 0; i <= 3; i++)
			{
				Layer(new SolidColorBrush(side), side, 11.0, 4 - i);
			}
			dc.DrawGeometry(brush, new System.Windows.Media.Pen(brush, 5.0 * k)
			{
				LineJoin = PenLineJoin.Round
			}, g);
		}
		finally
		{
			if (dc != null)
			{
				((IDisposable)dc).Dispose();
			}
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(Math.Max(1, (int)Math.Ceiling(num2 * dpi)), Math.Max(1, (int)Math.Ceiling(num3 * dpi)), 96.0 * dpi, 96.0 * dpi, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(drawingVisual);
		renderTargetBitmap.Freeze();
		return new Letter
		{
			Img = renderTargetBitmap,
			W = num2,
			H = num3
		};
		void Layer(System.Windows.Media.Brush b, System.Windows.Media.Color c, double t, double dy)
		{
			dc.PushTransform(new TranslateTransform(0.0, dy * k));
			dc.DrawGeometry(b, Mk(c, t), g);
			dc.Pop();
		}
		System.Windows.Media.Pen Mk(System.Windows.Media.Color c, double t)
		{
			return new System.Windows.Media.Pen(new SolidColorBrush(c), t * k)
			{
				LineJoin = PenLineJoin.Round,
				StartLineCap = PenLineCap.Round,
				EndLineCap = PenLineCap.Round
			};
		}
	}

	private void Frame(object s, EventArgs e)
	{
		double totalSeconds = _clock.Elapsed.TotalSeconds;
		if (totalSeconds - _drawn < (Perf.Eco ? 0.04 : 0.014))
		{
			return;
		}
		_drawn = totalSeconds;
		try
		{
			Step(totalSeconds);
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			Close();
		}
	}

	private void Step(double at)
	{
		if (NewYearMidnight.Busy)
		{
			Close();
			return;
		}
		double num = Math.Clamp(at - _was, 0.001, 0.1);
		_was = at;
		_time = at;
		double actualWidth = base.ActualWidth;
		double actualHeight = base.ActualHeight;
		bool eco = Perf.Eco;
		bool flag = _year != 0;
		if (_time < _duration - 3.0 && _time >= _next)
		{
			bool flag2 = flag && _time < 9.0;
			if (flag && !_salvo)
			{
				_salvo = true;
				for (int i = 0; i < 5; i++)
				{
					Rocket(actualWidth * (0.1 + 0.2 * (double)i), actualHeight * (0.14 + (double)Math.Abs(i - 2) * 0.085), big: true);
				}
				for (int j = 0; j < (eco ? 50 : 130); j++)
				{
					_p.Add(new P
					{
						Kind = 2,
						X = _ix + (Rnd.NextDouble() - 0.5) * 210.0,
						Y = _iy + 14.0,
						Vx = (Rnd.NextDouble() - 0.5) * 420.0 * _s * 0.8,
						Vy = (-20.0 + Rnd.NextDouble() * 170.0) * _s * 0.8,
						Max = 3.0 + Rnd.NextDouble() * 2.0,
						C = Rnd.Next(7),
						Gr = 62.0 * _s * 0.7,
						Spin = 1.0 + Rnd.NextDouble() * 3.0
					});
				}
			}
			else
			{
				for (int k = 0; k < ((flag2 && !eco) ? 3 : (flag2 ? 2 : (flag ? 1 : Rnd.Next(1, 3)))); k++)
				{
					Rocket(actualWidth * (0.06 + Rnd.NextDouble() * 0.88), actualHeight * (0.11 + Rnd.NextDouble() * 0.35), Rnd.NextDouble() < 0.4);
				}
			}
			_next = _time + (flag2 ? (0.26 + Rnd.NextDouble() * 0.26) : (0.45 + Rnd.NextDouble() * 0.6));
		}
		int num2 = (eco ? 900 : 2600);
		if (_p.Count > num2)
		{
			_p.RemoveRange(0, _p.Count - num2);
		}
		for (int num3 = _p.Count - 1; num3 >= 0; num3--)
		{
			P p = _p[num3];
			p.Px = p.X;
			p.Py = p.Y;
			p.Life += num;
			if (p.Kind == 1)
			{
				p.X += p.Vx * num;
				p.Y += (p.Ty - 40.0 * _s - p.Y) * num * 2.7;
				if (p.Y < p.Ty + 4.0 || p.Life > 2.0)
				{
					_p.RemoveAt(num3);
					Burst(p.X, p.Y, p.Big);
				}
			}
			else
			{
				double num4 = Math.Pow((p.Kind == 2) ? 0.985 : 0.968, num * 60.0);
				p.Vx *= num4;
				p.Vy = p.Vy * num4 + p.Gr * num;
				p.X += p.Vx * num;
				p.Y += p.Vy * num;
				if (p.Life > p.Max)
				{
					_p.RemoveAt(num3);
				}
			}
		}
		_flash = Math.Max(0.0, _flash - num * 0.8);
		if (_letters != null)
		{
			if (_time > 7.95 && _time < 8.9)
			{
				FindIsland();
			}
			for (int l = 0; l < _letters.Length; l++)
			{
				if (!_letters[l].Landed && _time > 8.5 + (double)l * 0.05)
				{
					_letters[l].Landed = true;
					Hub.Island?.Bump();
				}
			}
			if (!_afterDone && _time > 9.25)
			{
				_afterDone = true;
				_after?.Invoke();
			}
		}
		_layer.InvalidateVisual();
		if (_time > _duration && _p.Count == 0)
		{
			Close();
		}
	}

	private void Rocket(double x, double ty, bool big)
	{
		_p.Add(new P
		{
			Kind = 1,
			X = x,
			Y = base.ActualHeight + 4.0,
			Px = x,
			Py = base.ActualHeight + 4.0,
			Vx = (Rnd.NextDouble() - 0.5) * 24.0 * _s,
			Ty = ty,
			Big = big,
			C = 10
		});
	}

	private void Burst(double x, double y, bool big)
	{
		double num = Rnd.NextDouble();
		double num2 = (double)(big ? 235 : 165) * (0.8 + Rnd.NextDouble() * 0.4) * _s;
		int num3 = Rnd.Next(8);
		int num4 = Rnd.Next(8);
		int num5 = (int)((double)(big ? 150 : 100) * (Perf.Eco ? 0.5 : 1.0));
		_flash = Math.Min(0.5, _flash + (big ? 0.2 : 0.09));
		for (int i = 0; i < num5; i++)
		{
			double num6 = (double)i * Math.PI * 2.0 / (double)num5;
			double num7 = Math.Cos(num6);
			double num8 = Math.Sin(num6);
			double num9 = 55.0;
			double max = 1.2 + Rnd.NextDouble() * 0.9;
			double num10 = num2 * ((i % 3 != 0) ? (0.72 + Rnd.NextDouble() * 0.28) : (0.15 + Rnd.NextDouble() * 0.45));
			int c = ((i % 5 != 0) ? num3 : num4);
			if (num < 0.2)
			{
				num10 = num2;
			}
			else if (num < 0.38)
			{
				num10 = num2 * 0.75 * (0.5 + Rnd.NextDouble() * 0.5);
				max = 2.1 + Rnd.NextDouble();
				c = 8;
				num9 = 75.0;
			}
			else if (num < 0.5)
			{
				num7 = Math.Pow(Math.Sin(num6), 3.0);
				num8 = (0.0 - (13.0 * Math.Cos(num6) - 5.0 * Math.Cos(2.0 * num6) - 2.0 * Math.Cos(3.0 * num6) - Math.Cos(4.0 * num6))) / 16.0;
				num10 = num2 * 0.8;
				max = 1.7;
				c = 9;
				num9 = 30.0;
			}
			_p.Add(new P
			{
				X = x,
				Y = y,
				Px = x,
				Py = y,
				Vx = num7 * num10,
				Vy = num8 * num10,
				Max = max,
				C = c,
				Gr = num9 * _s
			});
		}
	}

	private static double Clamp01(double v)
	{
		return Math.Clamp(v, 0.0, 1.0);
	}

	private static double Back(double x)
	{
		x = Clamp01(x);
		return 1.0 + 2.9 * Math.Pow(x - 1.0, 3.0) + 1.9 * Math.Pow(x - 1.0, 2.0);
	}

	private static System.Windows.Media.Brush MakeNight()
	{
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush(C("#D8070D24"), C("#C41C2F63"), 90.0);
		linearGradientBrush.Freeze();
		return linearGradientBrush;
	}

	private void Draw(DrawingContext dc)
	{
		double actualWidth = base.ActualWidth;
		double actualHeight = base.ActualHeight;
		if (actualWidth < 1.0 || actualHeight < 1.0)
		{
			return;
		}
		if (_year != 0)
		{
			double num = Clamp01(_time / 0.7) * Clamp01((_duration - _time) / 3.0);
			dc.PushOpacity(num);
			dc.DrawRectangle(Night, null, new Rect(0.0, 0.0, actualWidth, actualHeight));
			dc.Pop();
			if (_flash > 0.02)
			{
				dc.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(255.0 * _flash * 0.4 * num), 120, 130, byte.MaxValue)), null, new Rect(0.0, 0.0, actualWidth, actualHeight));
			}
		}
		DrawSparks(dc);
		if (_letters != null && _time < 9.6)
		{
			DrawLetters(dc, actualWidth, actualHeight);
		}
	}

	private void DrawSparks(DrawingContext dc)
	{
		List<P>[,] bucket = _bucket;
		int upperBound = bucket.GetUpperBound(0);
		int upperBound2 = bucket.GetUpperBound(1);
		for (int i = bucket.GetLowerBound(0); i <= upperBound; i++)
		{
			for (int j = bucket.GetLowerBound(1); j <= upperBound2; j++)
			{
				bucket[i, j].Clear();
			}
		}
		foreach (P item in _p)
		{
			double num = ((item.Kind == 1) ? 1.0 : Clamp01((1.0 - item.Life / item.Max) * 1.5));
			if (num > 0.01)
			{
				_bucket[item.C, Math.Clamp((int)(num * 8.0), 0, 7)].Add(item);
			}
		}
		for (int k = 0; k < Cols.Length; k++)
		{
			for (int l = 0; l < 8; l++)
			{
				List<P> list = _bucket[k, l];
				if (list.Count == 0)
				{
					continue;
				}
				StreamGeometry streamGeometry = new StreamGeometry();
				StreamGeometry streamGeometry2 = null;
				StreamGeometryContext streamGeometryContext = null;
				using (StreamGeometryContext streamGeometryContext2 = streamGeometry.Open())
				{
					foreach (P item2 in list)
					{
						if (item2.Kind == 2)
						{
							if (streamGeometry2 == null)
							{
								streamGeometry2 = new StreamGeometry();
							}
							if (streamGeometryContext == null)
							{
								streamGeometryContext = streamGeometry2.Open();
							}
							Paper(streamGeometryContext, item2);
							continue;
						}
						double num2 = ((item2.Kind == 1) ? 3.0 : 2.2);
						System.Windows.Point startPoint = new System.Windows.Point(item2.X, item2.Y);
						System.Windows.Point point = new System.Windows.Point(item2.X - (item2.X - item2.Px) * num2, item2.Y - (item2.Y - item2.Py) * num2 + 0.01);
						streamGeometryContext2.BeginFigure(startPoint, isFilled: false, isClosed: false);
						streamGeometryContext2.LineTo(point, isStroked: true, isSmoothJoin: false);
						if (item2.Kind == 0 && item2.Max > 1.6 && !Perf.Eco)
						{
							dc.DrawImage(_glow[k, l], new Rect(item2.X - _glowR, item2.Y - _glowR, _glowR * 2.0, _glowR * 2.0));
						}
					}
				}
				streamGeometry.Freeze();
				dc.DrawGeometry(null, _pens[k, l], streamGeometry);
				if (streamGeometryContext != null)
				{
					streamGeometryContext.Close();
					streamGeometry2.Freeze();
					dc.DrawGeometry(_fill[k, l], null, streamGeometry2);
				}
			}
		}
	}

	private void Paper(StreamGeometryContext g, P p)
	{
		double num = 0.6 + _s * 0.55;
		double num2 = p.Life * p.Spin * 2.0;
		double num3 = Math.Sin(p.Life * 7.0 + p.Spin * 5.0);
		double cx = Math.Cos(num2);
		double sx = Math.Sin(num2);
		double num4 = 3.4 * num;
		double num5 = 2.4 * num * num3;
		g.BeginFigure(Q(0.0 - num4, 0.0 - num5), isFilled: true, isClosed: true);
		g.LineTo(Q(num4, 0.0 - num5), isStroked: false, isSmoothJoin: false);
		g.LineTo(Q(num4, num5), isStroked: false, isSmoothJoin: false);
		g.LineTo(Q(0.0 - num4, num5), isStroked: false, isSmoothJoin: false);
		System.Windows.Point Q(double x, double y)
		{
			return new System.Windows.Point(p.X + x * cx - y * sx, p.Y + x * sx + y * cx);
		}
	}

	private void DrawLetters(DrawingContext dc, double w, double h)
	{
		double num = h * 0.53;
		double time = _time;
		for (int i = 0; i < _letters.Length; i++)
		{
			Letter letter = _letters[i];
			double num2 = 0.25 + (double)i * 0.075;
			double num3 = Clamp01((time - 8.0 - (double)i * 0.05) / 0.5);
			if (letter.Img != null && !(time < num2) && !(num3 >= 1.0))
			{
				double num4 = Back((time - num2) / 0.75);
				double num5 = num3 * num3;
				double num6 = letter.Mid / _rad;
				double num7 = w / 2.0 + Math.Sin(num6) * _rad;
				double num8 = num + _rad - Math.Cos(num6) * _rad + Math.Sin(time * 3.2 + (double)i * 0.6) * 4.0 * _s;
				double num9 = h + 80.0 * _s;
				double num10 = w / 2.0 + (num7 - w / 2.0) * (0.35 + 0.65 * num4);
				double num11 = num9 + (num8 - num9) * num4;
				double num12 = (0.4 + 0.6 * num4) * (1.0 - num5 * 0.85);
				double rot = num6 + Math.Sin(time * 2.6 + (double)i) * 0.035 + (1.0 - num4) * ((i % 2 == 0) ? (-1.2) : 1.2);
				double num13 = 1.0 + 0.16 * Math.Sin(Clamp01((time - num2 - 0.45) / 0.45) * Math.PI * 2.0);
				num10 += (_ix - num10) * num5;
				num11 += (_iy - num11) * num5;
				Put(dc, letter, num10, num11, rot, num12 * num13, num12 * (2.0 - num13));
			}
		}
		double num14 = Back((time - 1.7) / 0.7);
		double num15 = Clamp01((time - 8.0) / 0.4);
		if (time > 1.7 && num15 < 1.0)
		{
			Put(dc, _yearImg, w / 2.0, num + 68.0 * _s + (1.0 - num14) * 170.0 * _s, Math.Sin(time * 2.1) * 0.02, num14 * (1.0 - num15), num14 * (1.0 - num15));
		}
	}

	private static void Put(DrawingContext dc, Letter l, double x, double y, double rot, double zx, double zy)
	{
		Matrix identity = Matrix.Identity;
		identity.Translate((0.0 - l.W) / 2.0, (0.0 - l.H) * 0.62);
		identity.Scale(zx, zy);
		identity.Rotate(rot * 180.0 / Math.PI);
		identity.Translate(x, y);
		dc.PushTransform(new MatrixTransform(identity));
		dc.DrawImage(l.Img, new Rect(0.0, 0.0, l.W, l.H));
		dc.Pop();
	}
}
