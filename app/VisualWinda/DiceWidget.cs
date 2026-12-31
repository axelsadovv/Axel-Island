using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class DiceWidget : WidgetView
{
	private sealed class Data
	{
		public string Mode { get; set; } = "dice";


		public int Last { get; set; }

		public int Count { get; set; }
	}

	private sealed class UniformGridN : UniformGrid
	{
		public UniformGridN(int n)
		{
			base.Rows = n;
			base.Columns = n;
		}
	}

	private readonly Grid _stage = new Grid
	{
		Width = 78.0,
		Height = 78.0
	};

	private readonly TextBlock _title;

	private readonly TextBlock _value;

	private readonly TextBlock _sub;

	private readonly StackPanel _modes = new StackPanel
	{
		Orientation = Orientation.Horizontal,
		Margin = new Thickness(0.0, 8.0, 0.0, 0.0)
	};

	private Data _d;

	private static readonly Random Rnd = new Random();

	private bool _rolling;

	private bool _preview;

	public DiceWidget()
		: base(250.0, 160.0)
	{
		Grid grid = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition(),
				new ColumnDefinition
				{
					Width = GridLength.Auto
				}
			}
		};
		StackPanel stackPanel = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		_title = Txt("Кубик", 12.0, "FgFaintBrush", FontWeights.SemiBold);
		_value = Big("—", 34.0);
		_sub = Txt("ещё не бросали", 11.5, "FgDimBrush");
		stackPanel.Children.Add(_title);
		stackPanel.Children.Add(_value);
		stackPanel.Children.Add(_sub);
		stackPanel.Children.Add(_modes);
		grid.Children.Add(stackPanel);
		_stage.RenderTransformOrigin = new Point(0.5, 0.5);
		_stage.RenderTransform = new RotateTransform(0.0);
		_stage.Cursor = Cursors.Hand;
		Grid.SetColumn(_stage, 1);
		grid.Children.Add(_stage);
		Child = grid;
		_stage.MouseLeftButtonUp += delegate
		{
			Roll();
		};
		base.ToolTip = Loc.T("Клик по кубику — бросок");
	}

	public override void Attached()
	{
		_d = LoadData(new Data());
		Show();
	}

	public override void PreviewMode()
	{
		_preview = true;
		_d = new Data
		{
			Last = 6,
			Count = 0
		};
		Show();
	}

	private void Show()
	{
		if (_d == null)
		{
			_d = new Data();
		}
		bool flag = _d.Mode == "coin";
		_title.Text = Loc.T(flag ? "Монетка" : "Кубик");
		_value.Text = ((_d.Count == 0 && !_preview) ? "—" : (flag ? Loc.T((_d.Last == 1) ? "Орёл" : "Решка") : _d.Last.ToString()));
		_sub.Text = ((_d.Count == 0) ? Loc.T(_preview ? "из 6 · клик — бросок" : "ещё не бросали") : (Loc.T(flag ? "бросков: " : "из 6 · бросков: ") + _d.Count));
		Face(flag, (_d.Last != 0) ? _d.Last : (flag ? 1 : 6));
		_modes.Children.Clear();
		(string, string)[] array = new(string, string)[2]
		{
			("dice", "Кубик"),
			("coin", "Монетка")
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string) tuple = array[i];
			string id = tuple.Item1;
			string item = tuple.Item2;
			Button button = Chip(Loc.T(item), delegate
			{
				_d.Mode = id;
				_d.Count = 0;
				_d.Last = 0;
				SaveData(_d);
				Show();
			});
			button.FontSize = 11.0;
			button.Padding = new Thickness(8.0, 2.0, 8.0, 2.0);
			if (_d.Mode == id)
			{
				button.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
			}
			_modes.Children.Add(button);
		}
	}

	private void Face(bool coin, int v)
	{
		_stage.Children.Clear();
		if (coin)
		{
			Border border = new Border
			{
				CornerRadius = new CornerRadius(39.0),
				BorderThickness = new Thickness(3.0)
			};
			border.Background = new RadialGradientBrush(Color.FromRgb(byte.MaxValue, 224, 122), Color.FromRgb(216, 154, 30))
			{
				GradientOrigin = new Point(0.35, 0.3)
			};
			border.BorderBrush = new SolidColorBrush(Color.FromRgb(185, 124, 16));
			border.Child = new TextBlock
			{
				Text = ((v == 1) ? "★" : "1"),
				FontSize = 30.0,
				FontWeight = FontWeights.Bold,
				Foreground = new SolidColorBrush(Color.FromRgb(138, 90, 0)),
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
			_stage.Children.Add(border);
			return;
		}
		Border border2 = new Border
		{
			CornerRadius = new CornerRadius(16.0),
			Background = new LinearGradientBrush(Colors.White, Color.FromRgb(228, 230, 238), 90.0),
			BorderBrush = new SolidColorBrush(Color.FromArgb(40, 0, 0, 0)),
			BorderThickness = new Thickness(1.0)
		};
		UniformGridN uniformGridN = new UniformGridN(3)
		{
			Margin = new Thickness(10.0)
		};
		int[][] array = new int[7][]
		{
			new int[0],
			new int[1] { 4 },
			new int[2] { 0, 8 },
			new int[3] { 0, 4, 8 },
			new int[4] { 0, 2, 6, 8 },
			new int[5] { 0, 2, 4, 6, 8 },
			new int[6] { 0, 2, 3, 5, 6, 8 }
		};
		for (int i = 0; i < 9; i++)
		{
			bool flag = ((ReadOnlySpan<int>)array[Math.Clamp(v, 1, 6)]).Contains(i);
			uniformGridN.Children.Add(new Ellipse
			{
				Width = 12.0,
				Height = 12.0,
				Fill = (flag ? new SolidColorBrush(Color.FromRgb(28, 28, 30)) : Brushes.Transparent),
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			});
		}
		border2.Child = uniformGridN;
		_stage.Children.Add(border2);
	}

	public static bool DebugClick()
	{
		DiceWidget diceWidget = new DiceWidget();
		diceWidget._d = new Data();
		diceWidget.Show();
		UIElement uIElement = diceWidget._stage.Children[0];
		uIElement.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
		{
			RoutedEvent = Mouse.MouseUpEvent,
			Source = uIElement
		});
		return diceWidget._rolling;
	}

	private void Roll()
	{
		if (_rolling || _preview || _d == null)
		{
			return;
		}
		_rolling = true;
		bool coin = _d.Mode == "coin";
		RotateTransform rt = (RotateTransform)_stage.RenderTransform;
		rt.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0.0, (!coin) ? 720 : 0, TimeSpan.FromMilliseconds(700L))
		{
			EasingFunction = new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			}
		});
		if (coin)
		{
			ScaleTransform scaleTransform = new ScaleTransform(1.0, 1.0);
			_stage.RenderTransform = new TransformGroup
			{
				Children = 
				{
					(Transform)scaleTransform,
					(Transform)rt
				}
			};
			scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, -1.0, TimeSpan.FromMilliseconds(110L))
			{
				AutoReverse = true,
				RepeatBehavior = new RepeatBehavior(3.0)
			});
		}
		int i = 0;
		DispatcherTimer t = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(70L)
		};
		t.Tick += delegate
		{
			Face(coin, coin ? Rnd.Next(2) : Rnd.Next(1, 7));
			if (++i >= 10)
			{
				t.Stop();
				_d.Last = (coin ? Rnd.Next(2) : Rnd.Next(1, 7));
				_d.Count++;
				SaveData(_d);
				_stage.RenderTransform = rt;
				_rolling = false;
				Show();
				_value.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.2, 1.0, TimeSpan.FromMilliseconds(250L)));
			}
		};
		t.Start();
	}
}
