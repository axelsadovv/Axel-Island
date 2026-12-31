using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class CharacterControl : FrameworkElement
{
	private CharacterDef _def;

	private readonly double _px;

	private readonly Dictionary<Color, SolidColorBrush> _brushes = new Dictionary<Color, SolidColorBrush>();

	private readonly DispatcherTimer _anim = new DispatcherTimer();

	private static readonly Random Rnd = new Random();

	private int _lookX;

	private bool _blink;

	private DateTime _nextBlink = DateTime.Now.AddSeconds(2.0);

	private Emotion _emotion;

	private DateTime _emotionUntil;

	private DateTime _emotionStart;

	private bool _typing;

	private int _frame;

	private bool _bob;

	private bool _feet;

	private bool _walking;

	private bool _left;

	private int _walkFrame;

	public bool ShowFeet
	{
		get
		{
			return _feet;
		}
		set
		{
			_feet = value;
			base.Height = (value ? 12.5 : 11.0) * _px + 2.0;
			InvalidateVisual();
		}
	}

	public bool Walking
	{
		get
		{
			return _walking;
		}
		set
		{
			if (_walking != value)
			{
				_walking = value;
				InvalidateVisual();
			}
		}
	}

	public bool FacingLeft
	{
		get
		{
			return _left;
		}
		set
		{
			if (_left != value)
			{
				_left = value;
				base.RenderTransformOrigin = new Point(0.5, 0.5);
				base.RenderTransform = new ScaleTransform((!value) ? 1 : (-1), 1.0);
			}
		}
	}

	public string Kind
	{
		get
		{
			return _def?.Id;
		}
		set
		{
			_def = Characters.Find(value) ?? Characters.All[0];
			InvalidateVisual();
		}
	}

	public bool Typing
	{
		get
		{
			return _typing;
		}
		set
		{
			if (_typing != value)
			{
				_typing = value;
				UpdateSpeed();
				InvalidateVisual();
			}
		}
	}

	public void Step()
	{
		_walkFrame++;
		InvalidateVisual();
	}

	public CharacterControl(double px = 2.0)
	{
		_px = px;
		base.Width = 12.0 * px + 2.0;
		base.Height = 11.0 * px + 2.0;
		RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);
		base.IsHitTestVisible = true;
		_anim.Interval = TimeSpan.FromMilliseconds(500L);
		_anim.Tick += delegate
		{
			Tick();
		};
		base.Loaded += delegate
		{
			_anim.Start();
		};
		base.Unloaded += delegate
		{
			_anim.Stop();
		};
		base.IsVisibleChanged += delegate
		{
			if (base.IsVisible)
			{
				_anim.Start();
			}
			else
			{
				_anim.Stop();
			}
		};
	}

	public void Look(double dx)
	{
		int num = ((dx > 0.35) ? 1 : ((dx < -0.35) ? (-1) : 0));
		if (num != _lookX)
		{
			_lookX = num;
			InvalidateVisual();
		}
	}

	public void Emote(Emotion e, double seconds = 2.2)
	{
		_emotion = e;
		_emotionStart = DateTime.Now;
		_emotionUntil = DateTime.Now.AddSeconds(seconds);
		UpdateSpeed();
		InvalidateVisual();
	}

	public void EmoteRandom()
	{
		(Emotion, string)[] emotions = Characters.Emotions;
		Emote(emotions[Rnd.Next(emotions.Length)].Item1);
	}

	private void UpdateSpeed()
	{
		bool flag = _typing || _emotion != Emotion.None;
		_anim.Interval = TimeSpan.FromMilliseconds(flag ? 90 : 500);
	}

	private void Tick()
	{
		_frame++;
		DateTime now = DateTime.Now;
		if (_emotion != 0 && now > _emotionUntil)
		{
			_emotion = Emotion.None;
			UpdateSpeed();
		}
		if (_blink)
		{
			_blink = false;
		}
		else if (now > _nextBlink && _emotion == Emotion.None)
		{
			_blink = true;
			_nextBlink = now.AddMilliseconds(Rnd.Next(2500, 6000));
		}
		if (_frame % ((!(_anim.Interval.TotalMilliseconds < 200.0)) ? 1 : 6) == 0)
		{
			_bob = !_bob;
		}
		InvalidateVisual();
	}

	private SolidColorBrush B(Color c)
	{
		if (!_brushes.TryGetValue(c, out var value))
		{
			value = new SolidColorBrush(c);
			value.Freeze();
			_brushes[c] = value;
		}
		return value;
	}

	protected override void OnRender(DrawingContext dc)
	{
		if (_def == null)
		{
			Kind = "cat";
		}
		CharacterDef def = _def;
		double px = _px;
		double oy = 1.0 + ((_bob && !_typing && _emotion == Emotion.None) ? ((0.0 - px) * 0.5) : 0.0);
		if (_emotion == Emotion.Angry)
		{
			oy += ((_frame % 2 == 0) ? 0.6 : (-0.6));
		}
		double ox = 1.0 + ((_emotion != Emotion.Angry) ? 0.0 : ((_frame % 2 == 0) ? 0.7 : (-0.7)));
		Color value;
		Color c2 = (def.Palette.TryGetValue(def.Under, out value) ? value : Colors.White);
		Color value2;
		Color c3 = (def.Palette.TryGetValue('E', out value2) ? value2 : Colors.Black);
		List<(int x, int y)> list = new List<(int x, int y)>();
		for (int i = 0; i < def.Rows.Length; i++)
		{
			for (int j = 0; j < def.Rows[i].Length; j++)
			{
				char c4 = def.Rows[i][j];
				switch (c4)
				{
				case 'E':
					list.Add((j, i));
					Px(j, i, c2);
					continue;
				case '.':
					continue;
				}
				if (def.Palette.TryGetValue(c4, out var value3))
				{
					Px(j, i, value3);
				}
			}
		}
		if (Holiday.Active && Settings.Current.SantaHat && def.Id != "frost" && def.Id != "snowman")
		{
			int num = Array.FindIndex(def.Rows, (string r) => r.Any((char ch2) => ch2 != '.'));
			if (num >= 0)
			{
				string obj = def.Rows[num];
				int num2 = obj.IndexOf(obj.First((char ch2) => ch2 != '.'));
				int num3 = obj.LastIndexOf(obj.Last((char ch2) => ch2 != '.'));
				int num4 = (num2 + num3) / 2;
				Color color = C("#E53935");
				Color color2 = C("#B71C1C");
				Color c5 = C("#F7F9FF");
				Px(num4 + 3, num - 3, c5);
				Px(num4, num - 2, color);
				Px(num4 + 1, num - 2, color);
				Px(num4 + 2, num - 2, color2);
				for (int k = num4 - 2; k <= num4 + 1; k++)
				{
					Px(k, num - 1, (k == num4 + 1) ? color2 : color);
				}
				for (int l = Math.Max(num2, num4 - 3); l <= Math.Min(num3, num4 + 3); l++)
				{
					Px(l, num, c5);
				}
			}
		}
		List<(int, int, int)> list2 = (from e in list
			group e by e.x into g
			orderby g.Key
			select (x: g.Key, top: g.Min(((int x, int y) v) => v.y), bottom: g.Max(((int x, int y) v) => v.y))).ToList();
		Emotion emotion = _emotion;
		bool flag = _blink || emotion == Emotion.Sleep || (_typing && _frame % 40 == 0);
		int num5 = ((emotion == Emotion.None && !_typing) ? _lookX : 0);
		Color color3 = C("#FF3B5C");
		foreach (var item in list2)
		{
			var (num6, num7, num8) = item;
			switch (emotion)
			{
			case Emotion.Happy:
				Px(num6 - 1, num8, c3);
				Px(num6, num7 - ((num8 <= num7) ? 1 : 0), c3);
				Px(num6 + 1, num8, c3);
				break;
			case Emotion.Love:
				Px(num6 - 1, num7 - 1, color3);
				Px(num6 + 1, num7 - 1, color3);
				Px(num6 - 1, num7, color3);
				Px(num6, num7, color3);
				Px(num6 + 1, num7, color3);
				Px(num6, num7 + 1, color3);
				break;
			case Emotion.Surprise:
			{
				for (int n = num7 - 1; n <= num8; n++)
				{
					Px(num6, n, c3);
				}
				break;
			}
			default:
			{
				if (flag)
				{
					Px(num6, num8, c3);
					break;
				}
				int x2 = num6 + num5;
				for (int m = num7; m <= num8; m++)
				{
					Px(x2, m, c3);
				}
				break;
			}
			case Emotion.Cool:
				break;
			}
			if (emotion == Emotion.Angry)
			{
				bool flag2 = item.Item1 == list2[0].Item1;
				Px(num6, num7 - 1, C("#1B1B1F"));
				Px(flag2 ? (num6 - 1) : (num6 + 1), num7 - 2, C("#1B1B1F"));
			}
			if (emotion == Emotion.Sad && item.Item1 == list2[0].Item1)
			{
				double num9 = (DateTime.Now - _emotionStart).TotalMilliseconds / 700.0 % 1.0;
				dc.DrawEllipse(B(C("#5AC8FA")), null, new Point(ox + ((double)num6 + 0.5) * px, oy + ((double)num8 + 1.5 + num9 * 2.5) * px), px * 0.55, px * 0.75);
			}
		}
		if (emotion == Emotion.Cool && list2.Count > 0)
		{
			int num10 = list2.First().Item1 - 1;
			int num11 = list2.Last().Item1 + 1;
			int num12 = list2.Min<(int, int, int)>(((int x, int top, int bottom) c) => c.top);
			Color c6 = C("#0B0B0D");
			for (int num13 = num10; num13 <= num11; num13++)
			{
				Px(num13, num12, c6);
			}
			Px(num10, num12 + 1, c6);
			Px(num10 + 1, num12 + 1, c6);
			Px(num10 + 2, num12 + 1, c6);
			Px(num11, num12 + 1, c6);
			Px(num11 - 1, num12 + 1, c6);
			Px(num11 - 2, num12 + 1, c6);
			Px(num10 + 1, num12, C("#FFFFFF"));
		}
		double num14 = Math.Clamp((DateTime.Now - _emotionStart).TotalMilliseconds / 1400.0, 0.0, 1.0);
		double num15 = ox + 12.0 * px;
		double num16 = oy + 2.0 * px - num14 * px * 3.0;
		switch (emotion)
		{
		case Emotion.Love:
			DrawHeart(dc, new Point(num15 - px, num16), px * 1.4, color3, 1.0 - num14 * 0.6);
			break;
		case Emotion.Angry:
		{
			Pen pen = new Pen(B(color3), Math.Max(1.0, px * 0.55));
			double num18 = ox + 11.0 * px;
			double num19 = oy + 0.5 * px;
			double num20 = px * 1.1;
			dc.DrawLine(pen, new Point(num18 - num20, num19), new Point(num18 - num20 * 0.2, num19));
			dc.DrawLine(pen, new Point(num18 + num20 * 0.2, num19), new Point(num18 + num20, num19));
			dc.DrawLine(pen, new Point(num18, num19 - num20), new Point(num18, num19 - num20 * 0.2));
			dc.DrawLine(pen, new Point(num18, num19 + num20 * 0.2), new Point(num18, num19 + num20));
			break;
		}
		case Emotion.Surprise:
		{
			double num17 = oy - px * 0.5;
			dc.DrawRectangle(B(C("#FFD60A")), null, new Rect(num15 - px * 0.5, num17 - px * 2.5, px, px * 2.0));
			dc.DrawRectangle(B(C("#FFD60A")), null, new Rect(num15 - px * 0.5, num17 - px * 0.2, px, px));
			break;
		}
		case Emotion.Sleep:
		{
			FormattedText formattedText = new FormattedText("z", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Black"), px * 3.2, B(C("#C9D4FF")), 1.0);
			dc.PushOpacity(1.0 - num14 * 0.5);
			dc.DrawText(formattedText, new Point(num15 - px, num16 - px * 2.0));
			dc.Pop();
			break;
		}
		}
		if (_feet)
		{
			Color value4;
			Color c7 = (def.Palette.TryGetValue('D', out value4) ? value4 : Colors.Black);
			int num21 = (_walking ? (_walkFrame % 4) : 0);
			double num22 = ((num21 == 1) ? (-0.6) : 0.0);
			double num23 = ((num21 == 3) ? (-0.6) : 0.0);
			dc.DrawRectangle(B(c7), null, new Rect(ox + 3.0 * px, oy + (10.6 + num22) * px, px * 2.0, px * 1.3));
			dc.DrawRectangle(B(c7), null, new Rect(ox + 7.0 * px, oy + (10.6 + num23) * px, px * 2.0, px * 1.3));
		}
		if (_typing)
		{
			Color c8 = C("#C7CCD4");
			Color c9 = C("#8A919C");
			double num24 = oy + 6.6 * px;
			dc.DrawRoundedRectangle(B(c8), null, new Rect(ox + 1.2 * px, num24, 9.6 * px, 4.4 * px), px * 0.4, px * 0.4);
			dc.DrawRectangle(B(c9), null, new Rect(ox + 0.4 * px, num24 + 4.2 * px, 11.2 * px, 0.8 * px));
			Pen pen2 = new Pen(B(C("#D97757")), Math.Max(0.8, px * 0.35));
			Point point = new Point(ox + 6.0 * px, num24 + 2.1 * px);
			for (int num25 = 0; num25 < 4; num25++)
			{
				double num26 = (double)num25 * Math.PI / 4.0 + (double)_frame * 0.15;
				dc.DrawLine(pen2, new Point(point.X - Math.Cos(num26) * px, point.Y - Math.Sin(num26) * px), new Point(point.X + Math.Cos(num26) * px, point.Y + Math.Sin(num26) * px));
			}
			Color c10 = def.Palette.Values.First();
			int num27 = _frame % 2;
			int num28 = 1 - num27;
			dc.DrawRectangle(B(c10), new Pen(B(def.Palette.TryGetValue('D', out var value5) ? value5 : Colors.Black), 0.6), new Rect(ox + 2.0 * px, num24 - ((double)num27 * 0.6 + 0.6) * px, px * 1.4, px * 1.2));
			dc.DrawRectangle(B(c10), new Pen(B(value5), 0.6), new Rect(ox + 8.6 * px, num24 - ((double)num28 * 0.6 + 0.6) * px, px * 1.4, px * 1.2));
		}
		void Px(int x, int y, Color c, double w = 1.0, double h = 1.0)
		{
			dc.DrawRectangle(B(c), null, new Rect(ox + (double)x * px, oy + (double)y * px, px * w + 0.01, px * h + 0.01));
		}
	}

	private static Color C(string s)
	{
		return (Color)ColorConverter.ConvertFromString(s);
	}

	private void DrawHeart(DrawingContext dc, Point c, double s, Color color, double opacity)
	{
		Geometry geometry = Geometry.Parse(FormattableString.Invariant($"M {c.X},{c.Y + s * 0.9} C {c.X - s * 1.6},{c.Y - s * 0.2} {c.X - s * 0.6},{c.Y - s * 1.3} {c.X},{c.Y - s * 0.35} C {c.X + s * 0.6},{c.Y - s * 1.3} {c.X + s * 1.6},{c.Y - s * 0.2} {c.X},{c.Y + s * 0.9} Z"));
		dc.PushOpacity(opacity);
		dc.DrawGeometry(B(color), null, geometry);
		dc.Pop();
	}
}
