using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace VisualWinda;

public sealed class TodoWidget : WidgetView
{
	private sealed class Item
	{
		public string Text { get; set; }

		public bool Done { get; set; }
	}

	private readonly List<Item> _items;

	private readonly StackPanel _list = new StackPanel();

	private readonly TextBlock _count;

	public TodoWidget()
		: base(280.0, 300.0)
	{
		TodoWidget todoWidget = this;
		_items = new List<Item>();
		Grid grid = new Grid
		{
			RowDefinitions = 
			{
				new RowDefinition
				{
					Height = GridLength.Auto
				},
				new RowDefinition(),
				new RowDefinition
				{
					Height = GridLength.Auto
				}
			}
		};
		Grid grid2 = new Grid
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
		grid2.Children.Add(Txt("Список дел", 15.0, "FgBrush", FontWeights.SemiBold));
		_count = Txt("", 11.5, "FgFaintBrush");
		_count.HorizontalAlignment = HorizontalAlignment.Right;
		grid2.Children.Add(_count);
		grid.Children.Add(grid2);
		ScrollViewer element = new ScrollViewer
		{
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			Content = _list
		};
		Grid.SetRow(element, 1);
		grid.Children.Add(element);
		TextBox input = new TextBox
		{
			Tag = "Новое дело и Enter",
			Margin = new Thickness(0.0, 8.0, 0.0, 0.0)
		};
		input.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Return && !string.IsNullOrWhiteSpace(input.Text))
			{
				todoWidget._items.Add(new Item
				{
					Text = input.Text.Trim()
				});
				input.Text = "";
				todoWidget.Save();
				todoWidget.Build();
			}
		};
		Grid.SetRow(input, 2);
		grid.Children.Add(input);
		Child = grid;
	}

	public override void Attached()
	{
		_items.Clear();
		_items.AddRange(LoadData(new List<Item>
		{
			new Item
			{
				Text = Loc.T("Попробовать виджеты Visual Winda"),
				Done = true
			},
			new Item
			{
				Text = Loc.T("Добавить свои дела")
			}
		}));
		Build();
	}

	private void Save()
	{
		SaveData(_items);
	}

	private void Build()
	{
		_list.Children.Clear();
		foreach (Item it in _items.OrderBy((Item i) => i.Done).ToList())
		{
			Grid grid = new Grid
			{
				Margin = new Thickness(0.0, 3.0, 0.0, 3.0),
				Background = Brushes.Transparent,
				Cursor = Cursors.Hand
			};
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(26.0)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			Border border = new Border
			{
				Width = 18.0,
				Height = 18.0,
				CornerRadius = new CornerRadius(9.0),
				BorderThickness = new Thickness(1.6),
				HorizontalAlignment = HorizontalAlignment.Left
			};
			if (it.Done)
			{
				border.Background = new SolidColorBrush(ThemeManager.C("#30D158"));
				border.BorderBrush = border.Background;
				border.Child = new TextBlock
				{
					Text = "\ue73e",
					FontFamily = (FontFamily)FindResource("IconFont"),
					FontSize = 9.0,
					Foreground = Brushes.White,
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center
				};
			}
			else
			{
				border.SetResourceReference(Border.BorderBrushProperty, "FgFaintBrush");
			}
			grid.Children.Add(border);
			TextBlock textBlock = Txt(Loc.Raw(it.Text), 13.0, it.Done ? "FgFaintBrush" : "FgBrush");
			if (it.Done)
			{
				textBlock.TextDecorations = TextDecorations.Strikethrough;
			}
			Grid.SetColumn(textBlock, 1);
			grid.Children.Add(textBlock);
			Button del = IconButton("\ue711", delegate
			{
				_items.Remove(it);
				Save();
				Build();
			}, 22.0, 9.0);
			del.Opacity = 0.0;
			Grid.SetColumn(del, 2);
			grid.Children.Add(del);
			grid.MouseEnter += delegate
			{
				del.Opacity = 1.0;
			};
			grid.MouseLeave += delegate
			{
				del.Opacity = 0.0;
			};
			grid.Tag = "nodrag";
			grid.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
			{
				if (!(e.OriginalSource is DependencyObject d) || !IsIn(d, del))
				{
					it.Done = !it.Done;
					Save();
					Build();
				}
			};
			_list.Children.Add(grid);
		}
		int num = _items.Count((Item i) => !i.Done);
		_count.Text = ((_items.Count == 0) ? "" : ((num == 0) ? Loc.T("всё сделано") : string.Format(Loc.T("осталось {0}"), num)));
	}

	private static bool IsIn(DependencyObject d, DependencyObject p)
	{
		while (d != null)
		{
			if (d == p)
			{
				return true;
			}
			d = VisualTreeHelper.GetParent(d);
		}
		return false;
	}
}
