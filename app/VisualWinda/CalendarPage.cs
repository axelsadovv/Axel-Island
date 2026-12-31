using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace VisualWinda;

public sealed class CalendarPage : UserControl, IIslandPage
{
	private static readonly CultureInfo Ru = Loc.Culture;

	private DateTime _month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

	private DateTime _selected = DateTime.Today;

	private DateTime _seenToday = DateTime.Today;

	private readonly TextBlock _monthTitle;

	private readonly TextBlock _dayTitle;

	private readonly TextBlock _empty;

	private readonly TextBlock _hint;

	private readonly TextBlock _icsStatus;

	private readonly UniformGrid _days;

	private readonly StackPanel _list;

	private readonly TextBox _input;

	private readonly TextBox _icsBox;

	private readonly Border _icsPanel;

	public string Title => "Календарь";

	public Size PageSize => new Size(760.0, 418.0);

	private static Style S(FrameworkElement o, string k)
	{
		return (Style)o.FindResource(k);
	}

	public CalendarPage()
	{
		Grid grid = new Grid
		{
			Margin = new Thickness(16.0, 0.0, 16.0, 16.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(300.0)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(12.0)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		StackPanel stackPanel = new StackPanel();
		Grid grid2 = new Grid
		{
			Margin = new Thickness(4.0, 0.0, 0.0, 6.0)
		};
		_monthTitle = new TextBlock
		{
			Style = S(this, "T"),
			FontSize = 15.0,
			FontWeight = FontWeights.SemiBold
		};
		grid2.Children.Add(_monthTitle);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right
		};
		stackPanel2.Children.Add(IconBtn("\ue76b", delegate
		{
			_month = _month.AddMonths(-1);
			Build();
		}));
		stackPanel2.Children.Add(new Button
		{
			Style = S(this, "Ghost"),
			Padding = new Thickness(8.0, 4.0, 8.0, 4.0),
			Content = new TextBlock
			{
				Text = "Сегодня",
				Style = S(this, "TDim")
			},
			Tag = "today"
		});
		((Button)stackPanel2.Children[1]).Click += delegate
		{
			_month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
			_selected = DateTime.Today;
			Build();
		};
		stackPanel2.Children.Add(IconBtn("\ue76c", delegate
		{
			_month = _month.AddMonths(1);
			Build();
		}));
		grid2.Children.Add(stackPanel2);
		stackPanel.Children.Add(grid2);
		UniformGrid uniformGrid = new UniformGrid
		{
			Rows = 1,
			Columns = 7,
			Margin = new Thickness(0.0, 0.0, 0.0, 2.0)
		};
		string[] array = new string[7] { "пн", "вт", "ср", "чт", "пт", "сб", "вс" };
		foreach (string text in array)
		{
			uniformGrid.Children.Add(new TextBlock
			{
				Text = text,
				Style = S(this, "TFaint"),
				HorizontalAlignment = HorizontalAlignment.Center
			});
		}
		stackPanel.Children.Add(uniformGrid);
		_days = new UniformGrid
		{
			Rows = 6,
			Columns = 7
		};
		stackPanel.Children.Add(_days);
		grid.Children.Add(stackPanel);
		Grid grid3 = new Grid();
		Grid.SetColumn(grid3, 2);
		grid3.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid3.RowDefinitions.Add(new RowDefinition());
		grid3.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid3.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		Grid grid4 = new Grid
		{
			Margin = new Thickness(4.0, 0.0, 0.0, 6.0)
		};
		_dayTitle = new TextBlock
		{
			Style = S(this, "T"),
			FontWeight = FontWeights.SemiBold
		};
		grid4.Children.Add(_dayTitle);
		Button button = new Button
		{
			Style = S(this, "Ghost"),
			Padding = new Thickness(8.0, 4.0, 8.0, 4.0),
			HorizontalAlignment = HorizontalAlignment.Right
		};
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		stackPanel3.Children.Add(new TextBlock
		{
			Text = "\ue71b",
			Style = S(this, "Icon"),
			FontSize = 11.0,
			Margin = new Thickness(0.0, 0.0, 6.0, 0.0)
		});
		stackPanel3.Children.Add(new TextBlock
		{
			Text = "Google Календарь",
			Style = S(this, "TDim"),
			FontSize = 11.5
		});
		button.Content = stackPanel3;
		button.Click += delegate
		{
			_icsBox.Text = Settings.Current.CalendarIcs;
			_icsPanel.Visibility = Visibility.Visible;
		};
		grid4.Children.Add(button);
		grid3.Children.Add(grid4);
		ScrollViewer scrollViewer = new ScrollViewer
		{
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto
		};
		Grid.SetRow(scrollViewer, 1);
		Grid grid5 = new Grid();
		_list = new StackPanel();
		_empty = new TextBlock
		{
			Style = S(this, "TFaint"),
			FontSize = 12.0,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 30.0, 0.0, 0.0),
			Text = "Ничего не запланировано"
		};
		grid5.Children.Add(_list);
		grid5.Children.Add(_empty);
		scrollViewer.Content = grid5;
		grid3.Children.Add(scrollViewer);
		Grid grid6 = new Grid
		{
			Margin = new Thickness(0.0, 8.0, 0.0, 0.0)
		};
		Grid.SetRow(grid6, 2);
		grid6.ColumnDefinitions.Add(new ColumnDefinition());
		grid6.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		_input = new TextBox
		{
			Tag = "Например: созвон завтра в 15:30",
			Height = 38.0,
			VerticalContentAlignment = VerticalAlignment.Center
		};
		_input.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Return)
			{
				AddEvent();
			}
		};
		_input.TextChanged += delegate
		{
			UpdateHint();
		};
		grid6.Children.Add(_input);
		Button button2 = Ui.Primary(this, "Добавить", delegate
		{
			AddEvent();
		});
		button2.Margin = new Thickness(8.0, 0.0, 0.0, 0.0);
		button2.Height = 38.0;
		Grid.SetColumn(button2, 1);
		grid6.Children.Add(button2);
		grid3.Children.Add(grid6);
		Grid grid7 = new Grid
		{
			Margin = new Thickness(4.0, 6.0, 0.0, 0.0)
		};
		Grid.SetRow(grid7, 3);
		_hint = new TextBlock
		{
			Style = S(this, "TFaint"),
			Text = "Пишите как удобно: «в пятницу в 19:00», «20 ноября», «через 30 минут»",
			TextTrimming = TextTrimming.CharacterEllipsis
		};
		grid7.Children.Add(_hint);
		grid3.Children.Add(grid7);
		grid.Children.Add(grid3);
		StackPanel stackPanel4 = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(40.0, 0.0, 40.0, 0.0)
		};
		stackPanel4.Children.Add(new TextBlock
		{
			Text = "Подключить Google Календарь",
			Style = S(this, "T"),
			FontSize = 15.0,
			FontWeight = FontWeights.SemiBold
		});
		stackPanel4.Children.Add(new TextBlock
		{
			Style = S(this, "TDim"),
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 6.0, 0.0, 12.0),
			LineHeight = 19.0,
			Text = "1. Откройте calendar.google.com на компьютере → ⚙ Настройки.\n2. Слева выберите свой календарь → «Интеграция календаря».\n3. Скопируйте «Секретный адрес в формате iCal» и вставьте сюда.\nСобытия будут обновляться каждые 30 минут, напоминания придут на остров."
		});
		_icsBox = new TextBox
		{
			Tag = "https://calendar.google.com/calendar/ical/…/basic.ics"
		};
		stackPanel4.Children.Add(_icsBox);
		_icsStatus = new TextBlock
		{
			Style = S(this, "TFaint"),
			Margin = new Thickness(2.0, 6.0, 0.0, 0.0)
		};
		stackPanel4.Children.Add(_icsStatus);
		StackPanel stackPanel5 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 10.0, 0.0, 0.0)
		};
		stackPanel5.Children.Add(Ui.Primary(this, "Сохранить", async delegate
		{
			Settings.Current.CalendarIcs = _icsBox.Text.Trim();
			Settings.Save();
			_icsStatus.Text = "Загружаю…";
			await Hub.Calendar.SyncIcs();
			_icsStatus.Text = Hub.Calendar.IcsStatus;
		}));
		stackPanel5.Children.Add(Ui.Chip(this, "Отключить", async delegate
		{
			Settings.Current.CalendarIcs = "";
			Settings.Save();
			_icsBox.Text = "";
			await Hub.Calendar.SyncIcs();
			_icsStatus.Text = "Отключено";
		}));
		stackPanel5.Children.Add(Ui.Chip(this, "Закрыть", delegate
		{
			_icsPanel.Visibility = Visibility.Collapsed;
		}));
		stackPanel4.Children.Add(stackPanel5);
		_icsPanel = new Border
		{
			CornerRadius = new CornerRadius(18.0),
			Visibility = Visibility.Collapsed,
			Child = stackPanel4
		};
		_icsPanel.SetResourceReference(Border.BackgroundProperty, "IslandBrush");
		Grid.SetColumnSpan(_icsPanel, 3);
		grid.Children.Add(_icsPanel);
		base.Content = grid;
		Hub.Calendar.Changed += delegate
		{
			if (base.IsVisible)
			{
				Build();
			}
		};
	}

	private Button IconBtn(string glyph, Action a)
	{
		Button button = new Button();
		button.Style = S(this, "Ghost");
		button.Width = 28.0;
		button.Height = 28.0;
		button.Padding = new Thickness(0.0);
		button.Content = new TextBlock
		{
			Text = glyph,
			Style = S(this, "Icon"),
			FontSize = 11.0
		};
		button.Click += delegate
		{
			a();
		};
		return button;
	}

	private void Build()
	{
		_monthTitle.Text = Ru.TextInfo.ToTitleCase(_month.ToString("MMMM yyyy", Ru));
		_days.Children.Clear();
		int num = (int)(_month.DayOfWeek + 6) % 7;
		DateTime dateTime = _month.AddDays(-num);
		for (int i = 0; i < 42; i++)
		{
			DateTime dateTime2 = dateTime.AddDays(i);
			bool flag = dateTime2.Month == _month.Month;
			bool flag2 = dateTime2 == DateTime.Today;
			bool flag3 = dateTime2 == _selected;
			Grid grid = new Grid
			{
				Width = 34.0,
				Height = 34.0
			};
			Border border = new Border
			{
				Width = 30.0,
				Height = 30.0,
				CornerRadius = new CornerRadius(15.0)
			};
			if (flag2)
			{
				border.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
			}
			else if (flag3)
			{
				border.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
			}
			grid.Children.Add(border);
			TextBlock textBlock = new TextBlock
			{
				Text = dateTime2.Day.ToString(),
				Style = S(this, flag2 ? "T" : (flag ? "T" : "TFaint")),
				FontSize = 12.5,
				HorizontalAlignment = HorizontalAlignment.Center,
				FontWeight = ((flag2 || flag3) ? FontWeights.SemiBold : FontWeights.Normal)
			};
			if (flag2)
			{
				textBlock.Foreground = Brushes.White;
			}
			grid.Children.Add(textBlock);
			if (Hub.Calendar.HasEvents(dateTime2))
			{
				Border border2 = new Border
				{
					Width = 4.0,
					Height = 4.0,
					CornerRadius = new CornerRadius(2.0),
					VerticalAlignment = VerticalAlignment.Bottom,
					Margin = new Thickness(0.0, 0.0, 0.0, 3.0)
				};
				border2.SetResourceReference(Border.BackgroundProperty, flag2 ? "InvBgBrush" : "AccentBrush");
				grid.Children.Add(border2);
			}
			Button button = new Button
			{
				Style = S(this, "Ghost"),
				Padding = new Thickness(0.0),
				Content = grid
			};
			DateTime day = dateTime2;
			button.Click += delegate
			{
				_selected = day;
				if (day.Month != _month.Month)
				{
					_month = new DateTime(day.Year, day.Month, 1);
				}
				Build();
			};
			_days.Children.Add(button);
		}
		string text = ((_selected == DateTime.Today) ? "Сегодня" : ((_selected == DateTime.Today.AddDays(1.0)) ? "Завтра" : Ru.TextInfo.ToTitleCase(_selected.ToString("dddd", Ru))));
		_dayTitle.Text = text + ", " + _selected.ToString("d MMMM", Ru);
		_list.Children.Clear();
		List<CalEvent> list = Hub.Calendar.OnDay(_selected).ToList();
		_empty.Visibility = ((list.Count != 0) ? Visibility.Collapsed : Visibility.Visible);
		foreach (CalEvent ev in list)
		{
			Grid grid2 = new Grid();
			grid2.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(4.0)
			});
			grid2.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			grid2.ColumnDefinitions.Add(new ColumnDefinition());
			grid2.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			Border element = new Border
			{
				CornerRadius = new CornerRadius(2.0),
				Background = new SolidColorBrush(ThemeManager.C(ev.FromIcs ? "#0A84FF" : "#FF9F0A"))
			};
			grid2.Children.Add(element);
			TextBlock element2 = new TextBlock
			{
				Text = ev.TimeText,
				Style = S(this, "TDim"),
				Width = 74.0,
				Margin = new Thickness(10.0, 0.0, 0.0, 0.0)
			};
			Grid.SetColumn(element2, 1);
			grid2.Children.Add(element2);
			TextBlock element3 = new TextBlock
			{
				Text = ev.Title + ((ev.RepeatText.Length > 0) ? (" · " + ev.RepeatText) : ""),
				Style = S(this, "T")
			};
			Grid.SetColumn(element3, 2);
			grid2.Children.Add(element3);
			if (!ev.FromIcs)
			{
				Button button2 = IconBtn("\ue711", delegate
				{
					Hub.Calendar.Remove(ev);
				});
				double width = (button2.Height = 26.0);
				button2.Width = width;
				if (ev.Parent != null)
				{
					button2.ToolTip = "Удалить вместе со всеми повторами";
				}
				Grid.SetColumn(button2, 3);
				grid2.Children.Add(button2);
			}
			_list.Children.Add(new Border
			{
				Style = S(this, "Card"),
				Padding = new Thickness(10.0, 8.0, 6.0, 8.0),
				Margin = new Thickness(0.0, 0.0, 4.0, 6.0),
				CornerRadius = new CornerRadius(12.0),
				Child = grid2,
				MinHeight = 40.0
			});
		}
	}

	private void UpdateHint()
	{
		string text = _input.Text.Trim();
		if (text.Length == 0)
		{
			_hint.Text = "Пишите как удобно: «в пятницу в 19:00», «20 ноября», «через 30 минут»";
			return;
		}
		CalEvent calEvent = CalendarService.Parse(text, _selected);
		_hint.Text = Loc.Raw((calEvent.Note != null) ? (calEvent.Note + " · " + calEvent.WhenText) : ("→ " + calEvent.Title + " · " + calEvent.WhenText));
	}

	private void AddEvent()
	{
		string text = _input.Text.Trim();
		if (text.Length != 0)
		{
			CalEvent calEvent = CalendarService.Parse(text, _selected);
			Hub.Calendar.Add(calEvent);
			_input.Text = "";
			_selected = calEvent.Start.Date;
			_month = new DateTime(_selected.Year, _selected.Month, 1);
			Build();
		}
	}

	public void OnShown()
	{
		_icsPanel.Visibility = Visibility.Collapsed;
		_icsStatus.Text = Hub.Calendar.IcsStatus;
		if (_seenToday != DateTime.Today)
		{
			_seenToday = (_selected = DateTime.Today);
			_month = new DateTime(_selected.Year, _selected.Month, 1);
		}
		Build();
	}

	public void OnHidden()
	{
	}
}
