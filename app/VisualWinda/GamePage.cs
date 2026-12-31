using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class GamePage : UserControl, IIslandPage
{
	private enum State
	{
		Ready,
		Playing,
		Over
	}

	private enum Kind
	{
		Star,
		Note,
		Bomb,
		Heart
	}

	private sealed class Item
	{
		public Kind K;

		public double X;

		public double Y;

		public double V;

		public double Rot;

		public double VRot;
	}

	private sealed class Spark
	{
		public double X;

		public double Y;

		public double Vx;

		public double Vy;

		public double Life;

		public Color C;
	}

	private sealed class Floater
	{
		public double X;

		public double Y;

		public double Life;

		public string Text;

		public Color C;
	}

	private sealed class GameField : FrameworkElement
	{
		private readonly GamePage _g;

		private static readonly Typeface Tf = new Typeface("Segoe UI Symbol");

		private readonly Point[] _bg;

		public GameField(GamePage g)
		{
			_g = g;
			base.Width = 588.0;
			base.Height = 236.0;
			Random r = new Random(5);
			_bg = (from _ in Enumerable.Range(0, 40)
				select new Point(r.NextDouble() * 588.0, r.NextDouble() * 236.0)).ToArray();
		}

		protected override void OnRender(DrawingContext dc)
		{
			double num = (double)Environment.TickCount64 / 1000.0;
			for (int i = 0; i < _bg.Length; i++)
			{
				byte a = (byte)(40.0 + 40.0 * Math.Sin(num * 1.3 + (double)i));
				dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(a, byte.MaxValue, byte.MaxValue, byte.MaxValue)), null, _bg[i], 1.1, 1.1);
			}
			foreach (Item item in _g._items)
			{
				dc.PushTransform(new TranslateTransform(item.X, item.Y));
				dc.PushTransform(new RotateTransform((item.K == Kind.Note) ? 0.0 : item.Rot));
				switch (item.K)
				{
				case Kind.Star:
					Star(dc, 11.0, Color.FromRgb(byte.MaxValue, 214, 10));
					break;
				case Kind.Note:
					Glyph(dc, "♪", 26.0, Color.FromRgb(191, 123, byte.MaxValue));
					break;
				case Kind.Heart:
					Glyph(dc, "♥", 22.0, Color.FromRgb(byte.MaxValue, 69, 90));
					break;
				default:
					dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(40, 40, 48)), new Pen(new SolidColorBrush(Color.FromRgb(byte.MaxValue, 90, 60)), 1.6), new Point(0.0, 0.0), 10.0, 10.0);
					dc.DrawLine(new Pen(new SolidColorBrush(Color.FromRgb(byte.MaxValue, 180, 60)), 2.0), new Point(5.0, -7.0), new Point(9.0, -13.0));
					dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(byte.MaxValue, 214, 10)), null, new Point(9.5, -13.5), 2.2, 2.2);
					break;
				}
				dc.Pop();
				dc.Pop();
			}
			foreach (Spark spark in _g._sparks)
			{
				dc.DrawEllipse(new SolidColorBrush(Color.FromArgb((byte)(255.0 * Math.Clamp(spark.Life, 0.0, 1.0)), spark.C.R, spark.C.G, spark.C.B)), null, new Point(spark.X, spark.Y), 2.2, 2.2);
			}
			foreach (Floater floater in _g._floaters)
			{
				FormattedText formattedText = new FormattedText(floater.Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Variable Display"), 16.0, new SolidColorBrush(Color.FromArgb((byte)(255.0 * Math.Clamp(floater.Life, 0.0, 1.0)), floater.C.R, floater.C.G, floater.C.B)), 1.0);
				dc.DrawText(formattedText, new Point(floater.X - formattedText.Width / 2.0, floater.Y));
			}
		}

		private static void Star(DrawingContext dc, double r, Color c)
		{
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				for (int i = 0; i < 10; i++)
				{
					double num = -Math.PI / 2.0 + (double)i * Math.PI / 5.0;
					double num2 = ((i % 2 == 0) ? r : (r * 0.45));
					Point point = new Point(Math.Cos(num) * num2, Math.Sin(num) * num2);
					if (i == 0)
					{
						streamGeometryContext.BeginFigure(point, isFilled: true, isClosed: true);
					}
					else
					{
						streamGeometryContext.LineTo(point, isStroked: true, isSmoothJoin: true);
					}
				}
			}
			dc.DrawEllipse(new RadialGradientBrush(Color.FromArgb(90, c.R, c.G, c.B), Color.FromArgb(0, c.R, c.G, c.B)), null, new Point(0.0, 0.0), r * 1.9, r * 1.9);
			dc.DrawGeometry(new SolidColorBrush(c), null, streamGeometry);
		}

		private static void Glyph(DrawingContext dc, string s, double size, Color c)
		{
			FormattedText formattedText = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Tf, size, new SolidColorBrush(c), 1.0);
			dc.DrawText(formattedText, new Point((0.0 - formattedText.Width) / 2.0, (0.0 - formattedText.Height) / 2.0));
		}
	}

	private const double W = 588.0;

	private const double H = 236.0;

	private readonly GameField _field;

	private readonly CharacterControl _player;

	private readonly TranslateTransform _playerPos = new TranslateTransform();

	private readonly TextBlock _score;

	private readonly TextBlock _best;

	private readonly TextBlock _overlayTitle;

	private readonly TextBlock _overlaySub;

	private readonly StackPanel _lives;

	private readonly Border _overlay;

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(16L)
	};

	private static readonly Random Rnd = new Random();

	private readonly List<Item> _items = new List<Item>();

	private readonly List<Spark> _sparks = new List<Spark>();

	private readonly List<Floater> _floaters = new List<Floater>();

	private State _state;

	private double _px = 294.0;

	private double _target = 294.0;

	private double _spawn;

	private double _time;

	private int _score_;

	private int _livesN = 3;

	private bool _left;

	private bool _right;

	private DateTime _last = DateTime.Now;

	public string Title => "Звездопад";

	public Size PageSize => new Size(620.0, 316.0);

	public GamePage()
	{
		base.Focusable = true;
		Grid grid = new Grid
		{
			Margin = new Thickness(16.0, 0.0, 16.0, 16.0)
		};
		Border area = new Border
		{
			Width = 588.0,
			Height = 236.0,
			CornerRadius = new CornerRadius(20.0),
			ClipToBounds = true,
			Cursor = Cursors.None
		};
		area.Background = new LinearGradientBrush(Color.FromRgb(16, 14, 38), Color.FromRgb(40, 22, 70), 90.0);
		Grid grid2 = new Grid();
		_field = new GameField(this);
		grid2.Children.Add(_field);
		string kind = ((Characters.Find(Settings.Current.Character) != null) ? Settings.Current.Character : "cat");
		_player = new CharacterControl(3.4)
		{
			Kind = kind,
			ShowFeet = true,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Bottom,
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0),
			IsHitTestVisible = false
		};
		Grid grid3 = new Grid
		{
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Bottom,
			RenderTransform = _playerPos,
			IsHitTestVisible = false
		};
		grid3.Children.Add(_player);
		grid2.Children.Add(grid3);
		Grid grid4 = new Grid
		{
			Margin = new Thickness(14.0, 10.0, 14.0, 0.0),
			VerticalAlignment = VerticalAlignment.Top,
			IsHitTestVisible = false
		};
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		_score = new TextBlock
		{
			Foreground = Brushes.White,
			FontSize = 20.0,
			FontWeight = FontWeights.Bold,
			FontFamily = (FontFamily)FindResource("DisplayFont")
		};
		_best = new TextBlock
		{
			Foreground = new SolidColorBrush(Color.FromArgb(140, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
			FontSize = 12.0,
			Margin = new Thickness(10.0, 0.0, 0.0, 3.0),
			VerticalAlignment = VerticalAlignment.Bottom
		};
		stackPanel.Children.Add(_score);
		stackPanel.Children.Add(_best);
		grid4.Children.Add(stackPanel);
		_lives = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right
		};
		grid4.Children.Add(_lives);
		grid2.Children.Add(grid4);
		StackPanel stackPanel2 = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		_overlayTitle = new TextBlock
		{
			Foreground = Brushes.White,
			FontSize = 28.0,
			FontWeight = FontWeights.Bold,
			HorizontalAlignment = HorizontalAlignment.Center,
			FontFamily = (FontFamily)FindResource("DisplayFont")
		};
		_overlaySub = new TextBlock
		{
			Foreground = new SolidColorBrush(Color.FromArgb(190, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
			FontSize = 13.0,
			HorizontalAlignment = HorizontalAlignment.Center,
			TextAlignment = TextAlignment.Center,
			Margin = new Thickness(0.0, 8.0, 0.0, 0.0),
			LineHeight = 19.0
		};
		stackPanel2.Children.Add(_overlayTitle);
		stackPanel2.Children.Add(_overlaySub);
		_overlay = new Border
		{
			Background = new SolidColorBrush(Color.FromArgb(120, 0, 0, 0)),
			Child = stackPanel2,
			Cursor = Cursors.Hand
		};
		grid2.Children.Add(_overlay);
		area.Child = grid2;
		grid.Children.Add(area);
		base.Content = grid;
		area.MouseMove += delegate(object s, MouseEventArgs e)
		{
			_target = Math.Clamp(e.GetPosition(area).X, 24.0, 564.0);
		};
		area.MouseLeftButtonUp += delegate
		{
			if (_state != State.Playing)
			{
				StartGame();
			}
			Focus();
		};
		base.PreviewKeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Left)
			{
				_left = true;
				e.Handled = true;
			}
			if (e.Key == Key.Right)
			{
				_right = true;
				e.Handled = true;
			}
			if ((e.Key == Key.Space || e.Key == Key.Return) && _state != State.Playing)
			{
				StartGame();
				e.Handled = true;
			}
		};
		base.PreviewKeyUp += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Left)
			{
				_left = false;
			}
			if (e.Key == Key.Right)
			{
				_right = false;
			}
		};
		_t.Tick += delegate
		{
			Frame();
		};
		ShowReady();
	}

	private void ShowReady()
	{
		_state = State.Ready;
		_overlay.Visibility = Visibility.Visible;
		_overlayTitle.Text = "Звездопад";
		_overlaySub.Text = "Ловите ★ звёзды (+1) и ♪ ноты (+3)\nУворачивайтесь от бомб · ♥ даёт жизнь\n\nНажмите, чтобы начать";
		UpdateHud();
	}

	private void StartGame()
	{
		_items.Clear();
		_sparks.Clear();
		_floaters.Clear();
		_score_ = 0;
		_livesN = 3;
		_time = 0.0;
		_spawn = 0.4;
		_state = State.Playing;
		_overlay.Visibility = Visibility.Collapsed;
		_player.Emote(Emotion.Happy, 1.0);
		_last = DateTime.Now;
		UpdateHud();
		Focus();
	}

	private void GameOver()
	{
		_state = State.Over;
		_player.Emote(Emotion.Sad, 3.0);
		bool flag = _score_ > Settings.Current.GameHighScore;
		if (flag)
		{
			Settings.Current.GameHighScore = _score_;
			Settings.Save();
		}
		_overlay.Visibility = Visibility.Visible;
		_overlayTitle.Text = (flag ? "Новый рекорд!" : "Игра окончена");
		_overlaySub.Text = string.Format(Loc.T("Счёт: {0} · рекорд: {1}"), _score_, Settings.Current.GameHighScore) + "\n\n" + Loc.T("Нажмите, чтобы сыграть ещё");
	}

	private void UpdateHud()
	{
		_score.Text = _score_.ToString();
		_best.Text = string.Format(Loc.T("рекорд {0}"), Settings.Current.GameHighScore);
		_lives.Children.Clear();
		for (int i = 0; i < 3; i++)
		{
			_lives.Children.Add(new TextBlock
			{
				Text = "♥",
				FontSize = 18.0,
				Margin = new Thickness(3.0, 0.0, 0.0, 0.0),
				Foreground = new SolidColorBrush((i < _livesN) ? Color.FromRgb(byte.MaxValue, 69, 90) : Color.FromArgb(60, byte.MaxValue, byte.MaxValue, byte.MaxValue))
			});
		}
	}

	private void Frame()
	{
		DateTime now = DateTime.Now;
		double num = Math.Clamp((now - _last).TotalSeconds, 0.001, 0.05);
		_last = now;
		if (_left)
		{
			_target = Math.Max(24.0, _target - 520.0 * num);
		}
		if (_right)
		{
			_target = Math.Min(564.0, _target + 520.0 * num);
		}
		double px = _px;
		_px += (_target - _px) * Math.Min(1.0, num * 14.0);
		_playerPos.X = _px - _player.Width / 2.0;
		if (Math.Abs(_px - px) > 0.6)
		{
			_player.FacingLeft = _px < px;
			_player.Walking = true;
			if (_state == State.Playing && (int)(now.Ticks / 1200000) % 2 == 0)
			{
				_player.Step();
			}
		}
		else
		{
			_player.Walking = false;
		}
		if (_state == State.Playing)
		{
			_time += num;
			double num2 = 1.0 + Math.Min(2.6, (double)_score_ / 40.0 + _time / 90.0);
			_spawn -= num;
			if (_spawn <= 0.0)
			{
				double num3 = Rnd.NextDouble();
				Kind k = ((!(num3 < 0.62)) ? ((num3 < 0.72) ? Kind.Note : ((num3 < 0.97) ? Kind.Bomb : Kind.Heart)) : Kind.Star);
				_items.Add(new Item
				{
					K = k,
					X = 20.0 + Rnd.NextDouble() * 548.0,
					Y = -14.0,
					V = (95.0 + Rnd.NextDouble() * 50.0) * num2,
					VRot = (Rnd.NextDouble() - 0.5) * 220.0
				});
				_spawn = Math.Max(0.22, 0.85 / num2) * (0.7 + Rnd.NextDouble() * 0.6);
			}
			double num4 = 230.0 - _player.Height * 0.75;
			for (int num5 = _items.Count - 1; num5 >= 0; num5--)
			{
				Item item = _items[num5];
				item.Y += item.V * num;
				item.Rot += item.VRot * num;
				if (item.Y > num4 && item.Y < 232.0 && Math.Abs(item.X - _px) < 26.0)
				{
					_items.RemoveAt(num5);
					Caught(item);
				}
				else if (item.Y > 252.0)
				{
					_items.RemoveAt(num5);
				}
			}
		}
		for (int num6 = _sparks.Count - 1; num6 >= 0; num6--)
		{
			Spark spark = _sparks[num6];
			spark.X += spark.Vx * num;
			spark.Y += spark.Vy * num;
			spark.Vy += 300.0 * num;
			spark.Life -= num * 1.6;
			if (spark.Life <= 0.0)
			{
				_sparks.RemoveAt(num6);
			}
		}
		for (int num7 = _floaters.Count - 1; num7 >= 0; num7--)
		{
			Floater floater = _floaters[num7];
			floater.Y -= 40.0 * num;
			floater.Life -= num * 1.2;
			if (floater.Life <= 0.0)
			{
				_floaters.RemoveAt(num7);
			}
		}
		_field.InvalidateVisual();
	}

	private void Caught(Item it)
	{
		Color c;
		string text;
		switch (it.K)
		{
		case Kind.Star:
			_score_++;
			c = Color.FromRgb(byte.MaxValue, 214, 10);
			text = "+1";
			if (_score_ % 10 == 0)
			{
				_player.Emote(Emotion.Happy, 1.0);
			}
			break;
		case Kind.Note:
			_score_ += 3;
			c = Color.FromRgb(191, 123, byte.MaxValue);
			text = "+3";
			_player.Emote(Emotion.Cool, 1.2);
			break;
		case Kind.Heart:
			_livesN = Math.Min(3, _livesN + 1);
			c = Color.FromRgb(byte.MaxValue, 69, 90);
			text = "♥";
			_player.Emote(Emotion.Love, 1.2);
			break;
		default:
			_livesN--;
			c = Color.FromRgb(byte.MaxValue, 90, 60);
			text = "−1";
			_player.Emote(Emotion.Angry, 1.0);
			break;
		}
		for (int i = 0; i < 12; i++)
		{
			double num = Rnd.NextDouble() * Math.PI * 2.0;
			double num2 = 60.0 + Rnd.NextDouble() * 120.0;
			_sparks.Add(new Spark
			{
				X = it.X,
				Y = it.Y,
				Vx = Math.Cos(num) * num2,
				Vy = Math.Sin(num) * num2 - 60.0,
				Life = 1.0,
				C = c
			});
		}
		_floaters.Add(new Floater
		{
			X = it.X,
			Y = it.Y - 10.0,
			Life = 1.0,
			Text = text,
			C = c
		});
		UpdateHud();
		if (_livesN <= 0)
		{
			GameOver();
		}
	}

	public void OnShown()
	{
		if (Characters.Find(Settings.Current.Character) != null)
		{
			_player.Kind = Settings.Current.Character;
		}
		_last = DateTime.Now;
		_t.Start();
		if (_state == State.Over)
		{
			ShowReady();
		}
		UpdateHud();
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			Focus();
		}, DispatcherPriority.Input);
	}

	public void OnHidden()
	{
		_t.Stop();
		if (_state == State.Playing)
		{
			_state = State.Over;
			ShowReady();
		}
		_left = (_right = false);
	}
}
