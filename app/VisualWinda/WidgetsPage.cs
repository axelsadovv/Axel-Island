using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class WidgetsPage : UserControl, IIslandPage
{
	private sealed class Card
	{
		public WidgetInfo Info;

		public WidgetView Preview;

		public Border Root;

		public Border Badge;

		public TextBlock BadgeText;

		public FrameworkElement Minus;

		public CheckBox Toggle;

		public ScaleTransform Scale;
	}

	private static readonly (string Title, string[] Types)[] Groups = new(string, string[])[4]
	{
		("Время и погода", new string[8] { "clock", "analog", "weekday", "world", "weather", "forecast", "countdown", "moon" }),
		("Дела и фокус", new string[7] { "todo", "note", "calendar", "agenda", "timer", "focus", "currency" }),
		("Компьютер", new string[8] { "system", "network", "disks", "keys", "faceit", "folder", "apps", "ping" }),
		("Для души", new string[6] { "music", "photo", "gif", "quote", "pet", "dice" })
	};

	private static readonly HashSet<string> LiveOnlyWhenShown = new HashSet<string> { "system", "keys", "ping" };

	private readonly StackPanel _list = new StackPanel();

	private readonly WrapPanel _onDesk = new WrapPanel();

	private readonly TextBlock _count;

	private readonly TextBlock _empty;

	private readonly Button _undoBtn;

	private readonly List<Card> _cards = new List<Card>();

	private readonly DispatcherTimer _tick = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(1L)
	};

	private bool _built;

	private bool _shown;

	private bool _hooked;

	public string Title => "Виджеты";

	public Size PageSize => new Size(800.0, 520.0);

	private static Style S(FrameworkElement o, string k)
	{
		return (Style)o.FindResource(k);
	}

	public WidgetsPage()
	{
		Grid grid = new Grid
		{
			Margin = new Thickness(16.0, 0.0, 10.0, 14.0)
		};
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid.RowDefinitions.Add(new RowDefinition());
		Grid grid2 = new Grid
		{
			Margin = new Thickness(2.0, 0.0, 6.0, 6.0)
		};
		_count = new TextBlock
		{
			Style = S(this, "T"),
			FontWeight = FontWeights.SemiBold,
			FontSize = 14.0
		};
		grid2.Children.Add(_count);
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right
		};
		Button button = Ui.Chip(this, "Показать рабочий стол", delegate
		{
			Hub.Island.Collapse();
			SystemControl.ShowDesktop();
		});
		button.Margin = new Thickness(0.0, 0.0, 6.0, 0.0);
		stackPanel.Children.Add(button);
		_undoBtn = Ui.Chip(this, "Вернуть убранные", delegate
		{
			Hub.Widgets.Undo();
			Refresh();
		});
		_undoBtn.Margin = new Thickness(0.0, 0.0, 6.0, 0.0);
		stackPanel.Children.Add(_undoBtn);
		Button button2 = Ui.Chip(this, "Убрать все", delegate
		{
			Hub.Widgets.RemoveAll();
			Refresh();
		}, "FgDimBrush");
		button2.Margin = new Thickness(0.0);
		stackPanel.Children.Add(button2);
		grid2.Children.Add(stackPanel);
		grid.Children.Add(grid2);
		StackPanel stackPanel2 = new StackPanel
		{
			Margin = new Thickness(0.0, 0.0, 6.0, 8.0)
		};
		_empty = new TextBlock
		{
			Style = S(this, "TFaint"),
			FontSize = 11.5,
			Margin = new Thickness(2.0, 0.0, 0.0, 0.0),
			TextWrapping = TextWrapping.Wrap,
			Text = "Включите любой виджет, и он появится на рабочем столе. Перетаскивайте мышью, уголок меняет размер, правый клик закрепляет."
		};
		stackPanel2.Children.Add(_onDesk);
		stackPanel2.Children.Add(_empty);
		Grid.SetRow(stackPanel2, 1);
		grid.Children.Add(stackPanel2);
		ScrollViewer element = new ScrollViewer
		{
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			Content = _list,
			Padding = new Thickness(0.0, 0.0, 4.0, 0.0)
		};
		Grid.SetRow(element, 2);
		grid.Children.Add(element);
		base.Content = grid;
		_tick.Tick += delegate
		{
			foreach (Card card in _cards)
			{
				try
				{
					card.Preview?.Tick();
				}
				catch (Exception ex)
				{
					Log.Write("widget preview: " + ex.Message);
				}
			}
		};
	}

	private void BuildOnce()
	{
		if (_built)
		{
			return;
		}
		_built = true;
		(string, string[])[] groups = Groups;
		for (int j = 0; j < groups.Length; j++)
		{
			(string, string[]) tuple = groups[j];
			string item = tuple.Item1;
			List<WidgetInfo> list = (from i in tuple.Item2.Select(WidgetCatalog.Find)
				where i != null
				select i).ToList();
			if (list.Count == 0)
			{
				continue;
			}
			_list.Children.Add(new TextBlock
			{
				Style = S(this, "TSection"),
				Text = Loc.T(item).ToUpper(Loc.Culture),
				Margin = new Thickness(4.0, (_list.Children.Count == 0) ? 2 : 10, 0.0, 8.0)
			});
			UniformGrid uniformGrid = new UniformGrid
			{
				Columns = 3
			};
			foreach (WidgetInfo item2 in list)
			{
				uniformGrid.Children.Add(MakeCard(item2));
			}
			_list.Children.Add(uniformGrid);
		}
		List<WidgetInfo> list2 = WidgetCatalog.All.Where((WidgetInfo i) => !Groups.Any(((string Title, string[] Types) g) => ((ReadOnlySpan<string>)g.Types).Contains(i.Type))).ToList();
		if (list2.Count > 0)
		{
			_list.Children.Add(new TextBlock
			{
				Style = S(this, "TSection"),
				Text = Loc.T("Ещё").ToUpper(Loc.Culture),
				Margin = new Thickness(4.0, 10.0, 0.0, 8.0)
			});
			UniformGrid uniformGrid2 = new UniformGrid
			{
				Columns = 3
			};
			foreach (WidgetInfo item3 in list2)
			{
				uniformGrid2.Children.Add(MakeCard(item3));
			}
			_list.Children.Add(uniformGrid2);
		}
		Loc.Translate(_list);
	}

	private FrameworkElement MakeCard(WidgetInfo info)
	{
		Card card = new Card
		{
			Info = info
		};
		Color c2 = ThemeManager.C(info.Color);
		Grid grid = new Grid
		{
			Height = 124.0,
			ClipToBounds = true
		};
		Border element = new Border
		{
			CornerRadius = new CornerRadius(14.0),
			Background = new LinearGradientBrush(Color.FromArgb(46, c2.R, c2.G, c2.B), Color.FromArgb(10, c2.R, c2.G, c2.B), new Point(0.0, 0.0), new Point(1.0, 1.0))
		};
		grid.Children.Add(element);
		Color c3 = Color.FromRgb(c2.B, c2.R, c2.G);
		Color c4 = Color.FromRgb(c2.G, c2.B, c2.R);
		Grid grid2 = new Grid();
		grid2.Children.Add(Blob(c2, 150.0, 170, HorizontalAlignment.Left, VerticalAlignment.Top, new Thickness(-40.0, -50.0, 0.0, 0.0)));
		grid2.Children.Add(Blob(c3, 160.0, 120, HorizontalAlignment.Right, VerticalAlignment.Bottom, new Thickness(0.0, 0.0, -50.0, -60.0)));
		grid2.Children.Add(Blob(c4, 90.0, 90, HorizontalAlignment.Center, VerticalAlignment.Top, new Thickness(40.0, -20.0, 0.0, 0.0)));
		grid.Children.Add(grid2);
		grid.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(12.0),
			Margin = new Thickness(7.0),
			Background = new LinearGradientBrush(Color.FromArgb(34, byte.MaxValue, byte.MaxValue, byte.MaxValue), Color.FromArgb(10, byte.MaxValue, byte.MaxValue, byte.MaxValue), 90.0),
			BorderBrush = new SolidColorBrush(Color.FromArgb(46, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
			BorderThickness = new Thickness(1.0),
			IsHitTestVisible = false
		});
		WidgetView widgetView = MakePreview(info);
		card.Preview = widgetView;
		if (widgetView != null)
		{
			grid.Children.Add(new Viewbox
			{
				Stretch = Stretch.Uniform,
				StretchDirection = StretchDirection.DownOnly,
				Margin = new Thickness(12.0, 10.0, 12.0, 10.0),
				IsHitTestVisible = false,
				Child = widgetView
			});
		}
		else
		{
			grid.Children.Add(WidgetIcons.Make(info, 64.0));
		}
		card.BadgeText = new TextBlock
		{
			FontSize = 10.5,
			FontWeight = FontWeights.SemiBold,
			Foreground = Brushes.White,
			VerticalAlignment = VerticalAlignment.Center
		};
		card.Badge = new Border
		{
			CornerRadius = new CornerRadius(9.0),
			Padding = new Thickness(7.0, 2.0, 8.0, 3.0),
			Margin = new Thickness(8.0),
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Background = new SolidColorBrush(Color.FromArgb(225, 48, 176, 80)),
			Visibility = Visibility.Collapsed,
			IsHitTestVisible = false,
			RenderTransformOrigin = new Point(0.5, 0.5),
			RenderTransform = new ScaleTransform(1.0, 1.0),
			Child = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				Children = 
				{
					(UIElement)new TextBlock
					{
						Text = "\ue73e",
						FontFamily = (FontFamily)FindResource("IconFont"),
						FontSize = 9.0,
						Foreground = Brushes.White,
						VerticalAlignment = VerticalAlignment.Center,
						Margin = new Thickness(0.0, 1.0, 5.0, 0.0)
					},
					(UIElement)card.BadgeText
				}
			}
		};
		grid.Children.Add(card.Badge);
		Grid grid3 = new Grid
		{
			Margin = new Thickness(4.0, 9.0, 2.0, 1.0)
		};
		grid3.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid3.ColumnDefinitions.Add(new ColumnDefinition());
		grid3.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		FrameworkElement frameworkElement = WidgetIcons.Make(info, 32.0);
		frameworkElement.VerticalAlignment = VerticalAlignment.Center;
		grid3.Children.Add(frameworkElement);
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(9.0, 0.0, 6.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel.Children.Add(new TextBlock
		{
			Text = Loc.T(info.Name),
			Style = S(this, "T"),
			FontWeight = FontWeights.SemiBold
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = Loc.T(info.Desc),
			Style = S(this, "TFaint"),
			FontSize = 11.0,
			Margin = new Thickness(0.0, 1.0, 0.0, 0.0),
			ToolTip = Loc.T(info.Desc)
		});
		Grid.SetColumn(stackPanel, 1);
		grid3.Children.Add(stackPanel);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		card.Minus = RoundButton("\ue710", primary: false, Loc.T("Поставить ещё один"), delegate
		{
			Hub.Widgets.Add(info.Type);
			Refresh();
			Pop(card);
		});
		FrameworkElement minus = card.Minus;
		double width = (card.Minus.Height = 24.0);
		minus.Width = width;
		card.Minus.Margin = new Thickness(0.0, 0.0, 8.0, 0.0);
		stackPanel2.Children.Add(card.Minus);
		card.Toggle = new CheckBox
		{
			Style = S(this, "Switch"),
			VerticalAlignment = VerticalAlignment.Center,
			ToolTip = Loc.T("Показать на рабочем столе"),
			Margin = new Thickness(0.0)
		};
		card.Toggle.Click += delegate
		{
			if (card.Toggle.IsChecked.GetValueOrDefault() && Hub.Widgets.Waits(info.Type))
			{
				Pro.Require(Loc.T(info.Name));
			}
			else if (card.Toggle.IsChecked.GetValueOrDefault())
			{
				Hub.Widgets.Add(info.Type);
				Pop(card);
			}
			else if (!Pro.Has)
			{
				Hub.Widgets.RemoveType(info.Type);
			}
			else
			{
				for (int i = 0; i < 20; i++)
				{
					if (Hub.Widgets.Count(info.Type) <= 0)
					{
						break;
					}
					Hub.Widgets.RemoveType(info.Type);
				}
			}
			Refresh();
		};
		stackPanel2.Children.Add(card.Toggle);
		Grid.SetColumn(stackPanel2, 2);
		grid3.Children.Add(stackPanel2);
		Grid grid4 = new Grid();
		grid4.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid4.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid4.Children.Add(grid);
		Grid.SetRow(grid3, 1);
		grid4.Children.Add(grid3);
		card.Scale = new ScaleTransform(1.0, 1.0);
		card.Root = new Border
		{
			Style = S(this, "Card"),
			Padding = new Thickness(7.0),
			Margin = new Thickness(0.0, 0.0, 8.0, 8.0),
			Child = grid4,
			BorderThickness = new Thickness(1.5),
			BorderBrush = Brushes.Transparent,
			RenderTransformOrigin = new Point(0.5, 0.5),
			RenderTransform = card.Scale
		};
		card.Root.MouseEnter += delegate
		{
			Zoom(card.Scale, 1.025);
			card.Root.SetResourceReference(Border.BackgroundProperty, "CardHoverBrush");
		};
		card.Root.MouseLeave += delegate
		{
			Zoom(card.Scale, 1.0);
			card.Root.SetResourceReference(Border.BackgroundProperty, "CardBrush");
		};
		_cards.Add(card);
		return card.Root;
		static Ellipse Blob(Color c, double size, byte a, HorizontalAlignment h, VerticalAlignment v, Thickness m)
		{
			return new Ellipse
			{
				Width = size,
				Height = size,
				HorizontalAlignment = h,
				VerticalAlignment = v,
				Margin = m,
				IsHitTestVisible = false,
				Fill = new RadialGradientBrush(Color.FromArgb(a, c.R, c.G, c.B), Color.FromArgb(0, c.R, c.G, c.B))
			};
		}
	}

	private WidgetView MakePreview(WidgetInfo info)
	{
		try
		{
			if (info.Type == "folder")
			{
				return null;
			}
			if (info.Type == "gif" && string.IsNullOrEmpty(Hub.Widgets.Configs.FirstOrDefault((WidgetConfig c) => c.Type == "gif")?.Data))
			{
				return null;
			}
			WidgetView widgetView = info.Create();
			WidgetConfig widgetConfig = Hub.Widgets.Configs.FirstOrDefault((WidgetConfig c) => c.Type == info.Type);
			widgetView.Config = new WidgetConfig
			{
				Id = "preview-" + info.Type,
				Type = info.Type,
				Data = ((!(info.Type == "gif")) ? "" : (widgetConfig?.Data ?? ""))
			};
			if (info.Type == "gif" && widgetConfig != null)
			{
				widgetView.Config.CropX = widgetConfig.CropX;
				widgetView.Config.CropY = widgetConfig.CropY;
				widgetView.Config.CropZoom = widgetConfig.CropZoom;
			}
			widgetView.Effect = null;
			if (info.Type != "folder" && !LiveOnlyWhenShown.Contains(info.Type))
			{
				widgetView.Attached();
			}
			widgetView.PreviewMode();
			return widgetView;
		}
		catch (Exception ex)
		{
			Log.Write("widget preview " + info.Type + ": " + ex.Message);
			return null;
		}
	}

	private FrameworkElement RoundButton(string glyph, bool primary, string tip, Action click)
	{
		Border b = new Border
		{
			Width = 30.0,
			Height = 30.0,
			CornerRadius = new CornerRadius(15.0),
			Cursor = Cursors.Hand,
			ToolTip = tip,
			RenderTransformOrigin = new Point(0.5, 0.5),
			RenderTransform = new ScaleTransform(1.0, 1.0),
			Child = new TextBlock
			{
				Text = glyph,
				Style = S(this, "Icon"),
				FontSize = 12.0,
				FontWeight = FontWeights.Bold
			}
		};
		if (primary)
		{
			b.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
			((TextBlock)b.Child).Foreground = Brushes.White;
		}
		else
		{
			b.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
		}
		b.MouseEnter += delegate
		{
			Zoom((ScaleTransform)b.RenderTransform, 1.1);
		};
		b.MouseLeave += delegate
		{
			Zoom((ScaleTransform)b.RenderTransform, 1.0);
		};
		b.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
		{
			Zoom((ScaleTransform)b.RenderTransform, 0.9);
			e.Handled = true;
		};
		b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
		{
			Zoom((ScaleTransform)b.RenderTransform, 1.1);
			e.Handled = true;
			click();
		};
		return b;
	}

	private static void Zoom(ScaleTransform t, double to)
	{
		DoubleAnimation animation = new DoubleAnimation(to, TimeSpan.FromMilliseconds(160L))
		{
			EasingFunction = new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			}
		};
		t.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
		t.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
	}

	private static void Pop(Card c)
	{
		ScaleTransform obj = (ScaleTransform)c.Badge.RenderTransform;
		DoubleAnimation animation = new DoubleAnimation(0.6, 1.0, TimeSpan.FromMilliseconds(380L))
		{
			EasingFunction = new BackEase
			{
				Amplitude = 0.6,
				EasingMode = EasingMode.EaseOut
			}
		};
		obj.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
		obj.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
	}

	private void Refresh()
	{
		int num = Hub.Widgets.Configs.Count - Hub.Widgets.Hidden;
		_undoBtn.Visibility = ((!Hub.Widgets.CanUndo) ? Visibility.Collapsed : Visibility.Visible);
		_count.Text = ((num == 0) ? Loc.T("На рабочем столе пока пусто") : (Loc.T("На рабочем столе") + ": " + num));
		int hidden = Hub.Widgets.Hidden;
		if (hidden > 0)
		{
			TextBlock count = _count;
			count.Text = count.Text + " · " + Loc.T("без Pro спрятано") + ": " + hidden;
		}
		foreach (Card card in _cards)
		{
			int num2 = Hub.Widgets.Count(card.Info.Type);
			bool flag = Hub.Widgets.Waits(card.Info.Type);
			card.Badge.Visibility = ((num2 <= 0) ? Visibility.Collapsed : Visibility.Visible);
			card.BadgeText.Text = (flag ? Loc.T("вернётся с Pro") : ((num2 > 1) ? (Loc.T("на столе") + " ×" + num2) : Loc.T("на столе")));
			card.Minus.Visibility = ((num2 <= 0 || flag) ? Visibility.Collapsed : Visibility.Visible);
			card.Toggle.IsChecked = num2 > 0 && !flag;
			if (num2 > 0 && !flag)
			{
				card.Root.SetResourceReference(Border.BorderBrushProperty, "AccentSoftBrush");
			}
			else
			{
				card.Root.BorderBrush = Brushes.Transparent;
			}
		}
		_onDesk.Children.Clear();
		List<string> list = Hub.Widgets.Configs.Select((WidgetConfig c) => c.Type).Distinct().ToList();
		foreach (string type in list)
		{
			WidgetInfo widgetInfo = WidgetCatalog.Find(type);
			if (widgetInfo != null && !Hub.Widgets.Waits(type))
			{
				int num3 = Hub.Widgets.Count(type);
				StackPanel stackPanel = new StackPanel
				{
					Orientation = Orientation.Horizontal
				};
				stackPanel.Children.Add(WidgetIcons.Make(widgetInfo, 20.0));
				stackPanel.Children.Add(new TextBlock
				{
					Text = Loc.T(widgetInfo.Name) + ((num3 > 1) ? (" ×" + num3) : ""),
					Style = S(this, "T"),
					FontSize = 12.0,
					Margin = new Thickness(7.0, 0.0, 6.0, 0.0)
				});
				Border x = new Border
				{
					Width = 18.0,
					Height = 18.0,
					CornerRadius = new CornerRadius(9.0),
					Cursor = Cursors.Hand,
					Background = Brushes.Transparent,
					ToolTip = Loc.T("Убрать один с рабочего стола"),
					Child = new TextBlock
					{
						Text = "\ue711",
						Style = S(this, "Icon"),
						FontSize = 8.0,
						Opacity = 0.7
					}
				};
				x.MouseEnter += delegate
				{
					x.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
				};
				x.MouseLeave += delegate
				{
					x.Background = Brushes.Transparent;
				};
				x.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
				{
					Hub.Widgets.RemoveType(type);
					Refresh();
					e.Handled = true;
				};
				stackPanel.Children.Add(x);
				Border border = new Border
				{
					CornerRadius = new CornerRadius(13.0),
					Padding = new Thickness(4.0, 3.0, 4.0, 3.0),
					Margin = new Thickness(0.0, 0.0, 6.0, 6.0),
					Child = stackPanel
				};
				border.SetResourceReference(Border.BackgroundProperty, "CardBrush");
				_onDesk.Children.Add(border);
			}
		}
		_onDesk.Visibility = ((list.Count <= 0) ? Visibility.Collapsed : Visibility.Visible);
		_empty.Visibility = ((list.Count > 0) ? Visibility.Collapsed : Visibility.Visible);
		if (list.Count == 0)
		{
			_empty.Text = Loc.T("Включите любой виджет, и он появится на рабочем столе. Перетаскивайте мышью, уголок меняет размер, правый клик закрепляет.");
		}
	}

	public void OnShown()
	{
		BuildOnce();
		_shown = true;
		if (!_hooked)
		{
			_hooked = true;
			Hub.Widgets.Changed += delegate
			{
				if (_shown)
				{
					Refresh();
				}
			};
		}
		foreach (Card item in _cards.Where((Card c) => c.Preview != null && LiveOnlyWhenShown.Contains(c.Info.Type)))
		{
			try
			{
				item.Preview.Attached();
			}
			catch (Exception ex)
			{
				Log.Write(ex);
			}
		}
		_tick.Start();
		Refresh();
	}

	public void OnHidden()
	{
		if (!_shown)
		{
			return;
		}
		_shown = false;
		_tick.Stop();
		foreach (Card item in _cards.Where((Card c) => c.Preview != null && LiveOnlyWhenShown.Contains(c.Info.Type)))
		{
			try
			{
				item.Preview.Detached();
			}
			catch (Exception ex)
			{
				Log.Write(ex);
			}
		}
	}
}
