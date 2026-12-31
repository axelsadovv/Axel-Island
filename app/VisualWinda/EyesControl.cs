using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class EyesControl : Grid
{
	private readonly Ellipse[] _whites = new Ellipse[2];

	private readonly Ellipse[] _pupils = new Ellipse[2];

	private readonly TranslateTransform[] _pt = new TranslateTransform[2];

	private readonly ScaleTransform _blink = new ScaleTransform(1.0, 1.0);

	private readonly Grid _open = new Grid();

	private readonly Grid _happy = new Grid();

	private readonly DispatcherTimer _blinkTimer = new DispatcherTimer();

	private readonly DispatcherTimer _happyTimer = new DispatcherTimer();

	private static readonly Random Rnd = new Random();

	private double _eyeW;

	private double _eyeH;

	private readonly DispatcherTimer _fx = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(70L)
	};

	private bool _startled;

	private bool _thinking;

	private TextBlock _dots;

	private int _fxFrame;

	public EyesControl()
		: this(9.0, 11.0)
	{
	}

	public EyesControl(double eyeW, double eyeH)
	{
		_eyeW = eyeW;
		_eyeH = eyeH;
		base.Width = eyeW * 2.0 + eyeW * 0.45;
		base.Height = eyeH;
		base.IsHitTestVisible = true;
		base.Background = Brushes.Transparent;
		base.Cursor = Cursors.Hand;
		_open.RenderTransformOrigin = new Point(0.5, 0.5);
		_open.RenderTransform = _blink;
		_open.ColumnDefinitions.Add(new ColumnDefinition());
		_open.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(eyeW * 0.45)
		});
		_open.ColumnDefinitions.Add(new ColumnDefinition());
		_happy.ColumnDefinitions.Add(new ColumnDefinition());
		_happy.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(eyeW * 0.45)
		});
		_happy.ColumnDefinitions.Add(new ColumnDefinition());
		_happy.Visibility = Visibility.Collapsed;
		for (int i = 0; i < 2; i++)
		{
			Grid grid = new Grid
			{
				Width = eyeW,
				Height = eyeH
			};
			_whites[i] = new Ellipse();
			_whites[i].SetResourceReference(Shape.FillProperty, "EyeBrush");
			_pupils[i] = new Ellipse
			{
				Width = eyeW * 0.52,
				Height = eyeH * 0.55,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
			_pupils[i].SetResourceReference(Shape.FillProperty, "PupilBrush");
			_pt[i] = new TranslateTransform();
			_pupils[i].RenderTransform = _pt[i];
			grid.Children.Add(_whites[i]);
			grid.Children.Add(_pupils[i]);
			Grid.SetColumn(grid, i * 2);
			_open.Children.Add(grid);
			Path path = new Path
			{
				Data = Geometry.Parse(FormattableString.Invariant($"M0,{eyeH * 0.7} Q{eyeW / 2.0},{(0.0 - eyeH) * 0.25} {eyeW},{eyeH * 0.7}")),
				StrokeThickness = Math.Max(1.8, eyeW * 0.24),
				StrokeStartLineCap = PenLineCap.Round,
				StrokeEndLineCap = PenLineCap.Round,
				VerticalAlignment = VerticalAlignment.Center
			};
			path.SetResourceReference(Shape.StrokeProperty, "EyeBrush");
			Grid.SetColumn(path, i * 2);
			_happy.Children.Add(path);
		}
		base.Children.Add(_open);
		base.Children.Add(_happy);
		_blinkTimer.Tick += delegate
		{
			Blink();
			_blinkTimer.Interval = TimeSpan.FromMilliseconds(Rnd.Next(2600, 6500));
		};
		_blinkTimer.Interval = TimeSpan.FromMilliseconds(Rnd.Next(1500, 4000));
		_happyTimer.Interval = TimeSpan.FromMilliseconds(1300L);
		_happyTimer.Tick += delegate
		{
			_happyTimer.Stop();
			_happy.Visibility = Visibility.Collapsed;
			_open.Visibility = Visibility.Visible;
		};
		base.Loaded += delegate
		{
			_blinkTimer.Start();
		};
		base.Unloaded += delegate
		{
			_blinkTimer.Stop();
		};
		base.IsVisibleChanged += delegate
		{
			if (base.IsVisible)
			{
				_blinkTimer.Start();
			}
			else
			{
				_blinkTimer.Stop();
			}
		};
		base.MouseLeftButtonUp += delegate
		{
			Happy();
		};
	}

	public void Startled(bool on)
	{
		_startled = on;
		double num = (on ? 1.28 : 1.0);
		_open.LayoutTransform = new ScaleTransform(num, num);
		Ellipse[] pupils = _pupils;
		foreach (Ellipse obj in pupils)
		{
			obj.Width = _eyeW * (on ? 0.32 : 0.52);
			obj.Height = _eyeH * (on ? 0.34 : 0.55);
		}
		if (on)
		{
			_happy.Visibility = Visibility.Collapsed;
			_open.Visibility = Visibility.Visible;
		}
		UpdateFx();
	}

	public void Thinking(bool on)
	{
		if (_thinking != on)
		{
			_thinking = on;
			if (_dots == null)
			{
				_dots = new TextBlock
				{
					Text = "•••",
					FontSize = Math.Max(6.0, _eyeW * 0.75),
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Top,
					Margin = new Thickness(0.0, (0.0 - _eyeH) * 0.95, 0.0, 0.0),
					IsHitTestVisible = false
				};
				_dots.SetResourceReference(TextBlock.ForegroundProperty, "EyeBrush");
				base.Children.Add(_dots);
				base.ClipToBounds = false;
			}
			_dots.Visibility = ((!on) ? Visibility.Collapsed : Visibility.Visible);
			UpdateFx();
		}
	}

	private void UpdateFx()
	{
		if (_fx.Tag == null)
		{
			_fx.Tag = 1;
			_fx.Tick += delegate
			{
				_fxFrame++;
				if (_startled)
				{
					Random random = new Random();
					for (int i = 0; i < 2; i++)
					{
						_pt[i].X = (random.NextDouble() - 0.5) * _eyeW * 0.18;
						_pt[i].Y = (random.NextDouble() - 0.5) * _eyeH * 0.14;
					}
				}
				else if (_thinking)
				{
					for (int j = 0; j < 2; j++)
					{
						_pt[j].X = _eyeW * 0.2;
						_pt[j].Y = (0.0 - _eyeH) * 0.2;
					}
					if (_dots != null)
					{
						_dots.Opacity = 0.45 + 0.55 * Math.Abs(Math.Sin((double)_fxFrame * 0.25));
					}
				}
			};
		}
		if (_startled || _thinking)
		{
			_fx.Start();
		}
		else
		{
			_fx.Stop();
		}
	}

	public void Blink()
	{
		DoubleAnimation animation = new DoubleAnimation(1.0, 0.1, TimeSpan.FromMilliseconds(70L))
		{
			AutoReverse = true
		};
		_blink.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
	}

	public void Happy()
	{
		_open.Visibility = Visibility.Collapsed;
		_happy.Visibility = Visibility.Visible;
		_happyTimer.Stop();
		_happyTimer.Start();
	}

	public void Look(double dx, double dy)
	{
		if (!_startled && !_thinking)
		{
			dx = Math.Clamp(dx, -1.0, 1.0);
			dy = Math.Clamp(dy, -1.0, 1.0);
			double num = _eyeW * 0.22;
			double num2 = _eyeH * 0.2;
			for (int i = 0; i < 2; i++)
			{
				_pt[i].X = dx * num;
				_pt[i].Y = dy * num2;
			}
		}
	}
}
