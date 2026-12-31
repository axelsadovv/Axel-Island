using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class PromoPage : UserControl, IIslandPage
{
	private readonly TextBlock _big;

	private readonly TextBlock _code;

	private readonly TextBlock _left;

	private readonly TextBlock _head;

	private readonly StackPanel _prices = new StackPanel
	{
		Orientation = Orientation.Horizontal,
		Margin = new Thickness(0.0, 9.0, 0.0, 0.0)
	};

	private readonly Image _qr = new Image
	{
		Width = 100.0,
		Height = 100.0
	};

	private readonly Rectangle _dash;

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(1L)
	};

	private int _alone;

	private int _copied;

	public string Title => "Новогодний подарок";

	public Size PageSize => new Size(452.0, 196.0);

	private TextBlock Text(string s, double size, FontWeight w, string brush = "FgBrush")
	{
		TextBlock textBlock = new TextBlock();
		textBlock.Text = s;
		textBlock.Style = (Style)FindResource("T");
		textBlock.FontSize = size;
		textBlock.FontWeight = w;
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, brush);
		return textBlock;
	}

	public PromoPage()
	{
		Grid grid = new Grid
		{
			Margin = new Thickness(22.0, 14.0, 20.0, 16.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		StackPanel stackPanel = new StackPanel();
		_head = Text(Loc.T("Новогодний подарок"), 12.5, FontWeights.SemiBold);
		stackPanel.Children.Add(_head);
		_big = Text("", 27.0, FontWeights.Black);
		_big.Margin = new Thickness(0.0, -2.0, 0.0, 5.0);
		stackPanel.Children.Add(_big);
		_code = Text("", 17.0, FontWeights.Black);
		_code.HorizontalAlignment = HorizontalAlignment.Center;
		_dash = new Rectangle
		{
			RadiusX = 10.0,
			RadiusY = 10.0,
			StrokeThickness = 1.5,
			StrokeDashArray = new DoubleCollection { 3.4, 2.8 },
			Stroke = new SolidColorBrush(Color.FromRgb(byte.MaxValue, 196, 0))
		};
		_dash.SetResourceReference(Shape.FillProperty, "CardStrongBrush");
		Grid grid2 = new Grid
		{
			Width = 168.0,
			Height = 32.0,
			HorizontalAlignment = HorizontalAlignment.Left,
			Cursor = Cursors.Hand,
			ToolTip = Loc.T("Скопировать код")
		};
		grid2.Children.Add(_dash);
		grid2.Children.Add(_code);
		grid2.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
		{
			e.Handled = true;
			if (!(Pro.Promo == null))
			{
				Hub.Clipboard.SetText(Pro.Promo.Code);
				_copied = 2;
				_code.Text = Loc.T("Скопировано");
			}
		};
		stackPanel.Children.Add(grid2);
		stackPanel.Children.Add(_prices);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 9.0, 0.0, 0.0)
		};
		Button button = Ui.Primary(this, Loc.T("Купить со скидкой"), delegate
		{
			Hub.Island.Collapse();
			Hub.Island.OpenSettings("pro");
		});
		button.Background = new SolidColorBrush(Color.FromRgb(127, 92, byte.MaxValue));
		button.Foreground = Brushes.White;
		button.Height = 34.0;
		button.FontSize = 13.5;
		button.Padding = new Thickness(18.0, 0.0, 18.0, 1.0);
		button.Margin = new Thickness(0.0, 0.0, 12.0, 0.0);
		stackPanel2.Children.Add(button);
		_left = Text("", 12.0, FontWeights.Normal, "FgDimBrush");
		stackPanel2.Children.Add(_left);
		stackPanel.Children.Add(stackPanel2);
		grid.Children.Add(stackPanel);
		StackPanel stackPanel3 = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		Grid.SetColumn(stackPanel3, 1);
		RenderOptions.SetBitmapScalingMode(_qr, BitmapScalingMode.HighQuality);
		stackPanel3.Children.Add(new Border
		{
			Background = Brushes.White,
			CornerRadius = new CornerRadius(12.0),
			Padding = new Thickness(8.0),
			Child = _qr
		});
		TextBlock textBlock = Text(Loc.T("Наведите телефон"), 12.0, FontWeights.SemiBold);
		textBlock.HorizontalAlignment = HorizontalAlignment.Center;
		textBlock.Margin = new Thickness(0.0, 7.0, 0.0, 0.0);
		stackPanel3.Children.Add(textBlock);
		grid.Children.Add(stackPanel3);
		Grid grid3 = new Grid
		{
			Children = { (UIElement)grid }
		};
		Button button2 = new Button
		{
			Style = (Style)FindResource("Ghost"),
			Content = new TextBlock
			{
				Text = "\ue711",
				FontFamily = (FontFamily)FindResource("IconFont"),
				FontSize = 9.0
			},
			Width = 24.0,
			Height = 24.0,
			Padding = new Thickness(0.0),
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Top,
			Margin = new Thickness(0.0, 6.0, 8.0, 0.0),
			ToolTip = Loc.T("Закрыть")
		};
		button2.SetResourceReference(Control.ForegroundProperty, "FgDimBrush");
		button2.Click += delegate
		{
			Hub.Island.Collapse();
		};
		grid3.Children.Add(button2);
		base.Content = grid3;
		_t.Tick += delegate
		{
			Tick();
		};
	}

	private void Fill()
	{
		Pro.PromoInfo promo = Pro.Promo;
		if (!(promo == null))
		{
			bool flag = TryFindResource("FgBrush") is SolidColorBrush { Color: var color } && color.R < 128;
			_head.Foreground = new SolidColorBrush(flag ? Color.FromRgb(194, 122, 0) : Color.FromRgb(byte.MaxValue, 214, 10));
			_big.Text = "−" + promo.Off + "% " + Loc.T("на Pro");
			_code.Text = promo.Code;
			_prices.Children.Clear();
			(int, string)[] array = new(int, string)[2]
			{
				(0, "месяц"),
				(2, "навсегда")
			};
			for (int i = 0; i < array.Length; i++)
			{
				(int, string) tuple = array[i];
				int item = tuple.Item1;
				string item2 = tuple.Item2;
				TextBlock textBlock = Text(promo.Old[item].ToString(), 13.0, FontWeights.Normal, "FgDimBrush");
				textBlock.TextDecorations = new TextDecorationCollection
				{
					new TextDecoration(TextDecorationLocation.Strikethrough, new Pen(new SolidColorBrush(Color.FromRgb(byte.MaxValue, 77, 77)), 1.6), 0.0, TextDecorationUnit.FontRecommended, TextDecorationUnit.Pixel)
				};
				TextBlock textBlock2 = Text(promo.Rub[item] + " ₽", 14.5, FontWeights.Bold);
				textBlock2.Margin = new Thickness(6.0, 0.0, 5.0, 0.0);
				TextBlock textBlock3 = Text(Loc.T(item2), 12.0, FontWeights.Normal, "FgDimBrush");
				textBlock3.Margin = new Thickness(0.0, 0.0, 16.0, 0.0);
				_prices.Children.Add(textBlock);
				_prices.Children.Add(textBlock2);
				_prices.Children.Add(textBlock3);
			}
			_qr.Source = TextTools.MakeQr(Pro.PromoUrl, 400);
		}
	}

	private void Tick()
	{
		Pro.PromoInfo promoOn = Pro.PromoOn;
		if (promoOn == null)
		{
			Hub.Island?.Collapse();
			return;
		}
		if (_copied > 0 && --_copied == 0)
		{
			_code.Text = promoOn.Code;
		}
		Left(promoOn);
		if (base.IsMouseOver)
		{
			_alone = 0;
		}
		else if (++_alone > 60)
		{
			Hub.Island?.Collapse();
		}
	}

	private void Left(Pro.PromoInfo p)
	{
		TimeSpan timeSpan = TimeSpan.FromMilliseconds(Math.Max(0L, p.Till - Pro.WallNow));
		string text = $"{(int)timeSpan.TotalHours:00}:{timeSpan.Minutes:00}:{timeSpan.Seconds:00}";
		_left.Text = (Loc.En ? (text + " left") : (Loc.T("ещё") + " " + text));
	}

	public void OnShown()
	{
		Fill();
		_alone = 0;
		_copied = 0;
		if (Pro.Promo != null)
		{
			Left(Pro.Promo);
		}
		_t.Start();
		_dash.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1.0, 0.45, TimeSpan.FromSeconds(0.8))
		{
			AutoReverse = true,
			RepeatBehavior = new RepeatBehavior(20.0)
		});
	}

	public void OnHidden()
	{
		_t.Stop();
		_dash.BeginAnimation(UIElement.OpacityProperty, null);
	}
}
