using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Windows.Devices.Radios;

namespace VisualWinda;

public sealed class ControlPage : UserControl, IIslandPage
{
	private sealed class Tile
	{
		public Border Circle;

		public TextBlock Glyph;

		public TextBlock Label;

		public TextBlock Status;

		public Button Button;
	}

	private readonly Tile _wifi;

	private readonly Tile _bt;

	private readonly Tile _vpn;

	private readonly Tile _desk;

	private readonly Tile _power;

	private readonly Tile _dark;

	private readonly Tile _awake;

	private readonly Border _listPanel;

	private readonly TextBlock _cpu;

	private readonly TextBlock _gpu;

	private readonly TextBlock _ram;

	private readonly TextBlock _micName;

	private readonly TextBlock _micState;

	private readonly TextBlock _dndState;

	private readonly TextBlock _today;

	private readonly Border _cpuBar;

	private readonly Border _gpuBar;

	private readonly Border _ramBar;

	private readonly Border _todayBar;

	private readonly Border _todayCard;

	private readonly WrapPanel _devices;

	private readonly Button _micBtn;

	private readonly Border _powerPanel;

	private readonly StackPanel _dndChips;

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(2L)
	};

	private string _armed;

	private long _shownAt;

	private long _armedAt;

	private SoundRow _sound;

	private TextBlock _ptState;

	private bool _ptHooked;

	private DispatcherTimer _showLater;

	private int _listGen;

	public string Title => "Компьютер";

	public Size PageSize => new Size(720.0, 506 + ((DeviceBattery.Current.Count > 0) ? 44 : 0));

	private static Style S(FrameworkElement o, string k)
	{
		return (Style)o.FindResource(k);
	}

	public ControlPage()
	{
		Grid grid = new Grid
		{
			Margin = new Thickness(16.0, 0.0, 16.0, 16.0)
		};
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = new GridLength(10.0)
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = new GridLength(10.0)
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = new GridLength(10.0)
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		UniformGrid uniformGrid = new UniformGrid
		{
			Rows = 1,
			Columns = 7
		};
		_wifi = MakeTile("\ue701", "Wi-Fi", delegate
		{
			ShowWifi();
			return Task.CompletedTask;
		});
		_bt = MakeTile("\ue702", "Bluetooth", delegate
		{
			ShowBt();
			return Task.CompletedTask;
		});
		_vpn = MakeTile("\ue705", "VPN", delegate
		{
			SystemControl.OpenVpn();
			return Task.CompletedTask;
		});
		_desk = MakeTile("\ue7f4", "Чистый стол", delegate
		{
			Hub.Island.Collapse();
			SystemControl.ShowDesktop();
			return Task.CompletedTask;
		});
		_power = MakeTile("\ue7e8", "Выключение", delegate
		{
			_armed = null;
			_shownAt = Environment.TickCount64;
			BuildPower();
			_powerPanel.Visibility = Visibility.Visible;
			Cover(on: true);
			return Task.CompletedTask;
		});
		_dark = MakeTile("\ue708", "Тёмная тема", delegate
		{
			Hub.Island.ToggleLightDark();
			Refresh();
			return Task.CompletedTask;
		});
		_awake = MakeTile("\ue706", "Не спать", delegate
		{
			KeepAwake.Toggle();
			Refresh();
			return Task.CompletedTask;
		});
		Tile[] array = new Tile[7] { _wifi, _bt, _vpn, _dark, _awake, _desk, _power };
		foreach (Tile tile in array)
		{
			uniformGrid.Children.Add(tile.Button);
		}
		Border border = new Border
		{
			Style = S(this, "Card"),
			Padding = new Thickness(6.0, 12.0, 6.0, 10.0),
			Child = uniformGrid
		};
		grid.Children.Add(border);
		UniformGrid uniformGrid2 = new UniformGrid
		{
			Rows = 1,
			Columns = 4
		};
		uniformGrid2.Children.Add(StatCard("ПРОЦЕССОР", "#0A84FF", out _cpu, out _cpuBar, new Thickness(0.0, 0.0, 5.0, 0.0)));
		uniformGrid2.Children.Add(StatCard("ВИДЕОКАРТА", "#30D158", out _gpu, out _gpuBar, new Thickness(5.0, 0.0, 5.0, 0.0)));
		uniformGrid2.Children.Add(StatCard("ПАМЯТЬ", "#BF7BFF", out _ram, out _ramBar, new Thickness(5.0, 0.0, 5.0, 0.0)));
		_todayCard = StatCard("СЕГОДНЯ ЗА ПК", "#FF9F0A", out _today, out _todayBar, new Thickness(5.0, 0.0, 0.0, 0.0));
		_todayCard.Cursor = Cursors.Hand;
		_todayCard.ToolTip = "Сколько времени и в каких программах";
		_todayCard.MouseLeftButtonUp += delegate
		{
			ShowScreenTime();
		};
		uniformGrid2.Children.Add(_todayCard);
		_devices = new WrapPanel
		{
			Margin = new Thickness(0.0, 8.0, 0.0, 0.0),
			Visibility = Visibility.Collapsed
		};
		StackPanel element = new StackPanel
		{
			Children = 
			{
				(UIElement)uniformGrid2,
				(UIElement)_devices
			}
		};
		Grid.SetRow(element, 2);
		grid.Children.Add(element);
		Grid grid2 = new Grid();
		Grid.SetRow(grid2, 4);
		grid2.ColumnDefinitions.Add(new ColumnDefinition());
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(10.0)
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition());
		Grid grid3 = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = GridLength.Auto
				},
				new ColumnDefinition(),
				new ColumnDefinition
				{
					Width = GridLength.Auto
				}
			},
			Children = { (UIElement)new Border
			{
				Width = 34.0,
				Height = 34.0,
				CornerRadius = new CornerRadius(17.0),
				Background = new SolidColorBrush(Color.FromArgb(50, byte.MaxValue, 159, 10)),
				Child = new TextBlock
				{
					Text = "\ue720",
					Style = S(this, "Icon"),
					Foreground = new SolidColorBrush(Color.FromRgb(byte.MaxValue, 159, 10))
				}
			} }
		};
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(10.0, 0.0, 8.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		Grid.SetColumn(stackPanel, 1);
		_micName = new TextBlock
		{
			Style = S(this, "T"),
			FontWeight = FontWeights.SemiBold,
			Text = "Микрофон"
		};
		_micState = new TextBlock
		{
			Style = S(this, "TFaint")
		};
		stackPanel.Children.Add(_micName);
		stackPanel.Children.Add(_micState);
		grid3.Children.Add(stackPanel);
		_micBtn = Ui.Chip(this, "Выключить", delegate
		{
			SystemControl.ToggleMic();
			Refresh();
		});
		_micBtn.Margin = new Thickness(0.0);
		_micBtn.VerticalAlignment = VerticalAlignment.Center;
		Grid.SetColumn(_micBtn, 2);
		grid3.Children.Add(_micBtn);
		grid2.Children.Add(new Border
		{
			Style = S(this, "Card"),
			Padding = new Thickness(12.0, 10.0, 12.0, 10.0),
			Child = grid3
		});
		StackPanel stackPanel2 = new StackPanel();
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		stackPanel3.Children.Add(new TextBlock
		{
			Text = "\ue708",
			Style = S(this, "Icon"),
			Foreground = new SolidColorBrush(Color.FromRgb(191, 123, byte.MaxValue)),
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
		});
		stackPanel3.Children.Add(new TextBlock
		{
			Style = S(this, "T"),
			FontWeight = FontWeights.SemiBold,
			Text = "Не беспокоить"
		});
		_dndState = new TextBlock
		{
			Style = S(this, "TFaint"),
			Margin = new Thickness(8.0, 0.0, 0.0, 0.0)
		};
		stackPanel3.Children.Add(_dndState);
		stackPanel2.Children.Add(stackPanel3);
		_dndChips = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 8.0, 0.0, 0.0)
		};
		stackPanel2.Children.Add(_dndChips);
		Border element2 = new Border
		{
			Style = S(this, "Card"),
			Padding = new Thickness(12.0, 10.0, 12.0, 8.0),
			Child = stackPanel2
		};
		Grid.SetColumn(element2, 2);
		grid2.Children.Add(element2);
		grid.Children.Add(grid2);
		_powerPanel = new Border
		{
			Background = (Brush)FindResource("IslandBrush"),
			CornerRadius = new CornerRadius(18.0),
			Visibility = Visibility.Collapsed
		};
		_powerPanel.SetResourceReference(Border.BackgroundProperty, "IslandBrush");
		Grid.SetRowSpan(_powerPanel, 5);
		grid.Children.Add(_powerPanel);
		Grid.SetRowSpan(_powerPanel, 1);
		Grid.SetRow(_powerPanel, 4);
		_powerPanel.SetResourceReference(Border.BackgroundProperty, "CardBrush");
		_powerPanel.Padding = new Thickness(6.0, 12.0, 6.0, 10.0);
		_powerPanel.Visibility = Visibility.Visible;
		border.Visibility = Visibility.Collapsed;
		border.Tag = "off";
		grid2.Visibility = Visibility.Collapsed;
		grid2.Tag = "off";
		grid.RowDefinitions[1].Height = new GridLength(0.0);
		BuildPower();
		_sound = new SoundRow(this);
		Grid.SetRow(_sound, 6);
		grid.Children.Add(_sound);
		_listPanel = new Border
		{
			CornerRadius = new CornerRadius(18.0),
			Visibility = Visibility.Collapsed,
			Padding = new Thickness(16.0, 12.0, 16.0, 12.0)
		};
		_listPanel.SetResourceReference(Border.BackgroundProperty, "IslandBrush");
		Grid.SetRowSpan(_listPanel, 7);
		grid.Children.Add(_listPanel);
		base.Content = grid;
		_t.Tick += delegate
		{
			Refresh();
		};
		Hub.Stats.Changed += delegate
		{
			if (base.IsVisible)
			{
				UpdateStats();
				UpdatePowerTimerText();
			}
		};
		DeviceBattery.Changed += delegate
		{
			if (base.IsVisible)
			{
				UpdateDevices();
				Hub.Island.RefreshSizeIfNeeded();
			}
		};
	}

	private Tile MakeTile(string glyph, string label, Func<Task> click)
	{
		Tile tile = new Tile();
		tile.Glyph = new TextBlock
		{
			Text = glyph,
			Style = S(this, "Icon"),
			FontSize = 17.0
		};
		tile.Circle = new Border
		{
			Width = 46.0,
			Height = 46.0,
			CornerRadius = new CornerRadius(23.0),
			Child = tile.Glyph
		};
		tile.Circle.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
		tile.Label = new TextBlock
		{
			Text = label,
			Style = S(this, "T"),
			FontSize = 12.0,
			FontWeight = FontWeights.Medium,
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 7.0, 0.0, 0.0)
		};
		tile.Status = new TextBlock
		{
			Style = S(this, "TFaint"),
			HorizontalAlignment = HorizontalAlignment.Center,
			MaxWidth = 116.0,
			Margin = new Thickness(0.0, 1.0, 0.0, 0.0)
		};
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(tile.Circle);
		stackPanel.Children.Add(tile.Label);
		stackPanel.Children.Add(tile.Status);
		tile.Button = new Button
		{
			Style = S(this, "Ghost"),
			Content = stackPanel,
			Padding = new Thickness(4.0, 6.0, 4.0, 6.0)
		};
		tile.Button.Click += async delegate
		{
			try
			{
				await click();
			}
			catch (Exception ex)
			{
				Log.Write(ex);
			}
		};
		return tile;
	}

	private void SetTile(Tile t, bool on, string status, string color)
	{
		if (on)
		{
			t.Circle.Background = new SolidColorBrush(ThemeManager.C(color));
			t.Glyph.Foreground = Brushes.White;
		}
		else
		{
			t.Circle.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
			t.Glyph.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		}
		t.Status.Text = status;
	}

	private Border StatCard(string title, string color, out TextBlock value, out Border bar, Thickness margin)
	{
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(new TextBlock
		{
			Text = title,
			Style = S(this, "TFaint"),
			FontWeight = FontWeights.SemiBold
		});
		value = new TextBlock
		{
			Style = S(this, "T"),
			FontSize = 20.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 4.0, 0.0, 6.0),
			Text = "—"
		};
		stackPanel.Children.Add(value);
		Grid grid = new Grid
		{
			Height = 5.0
		};
		Border border = new Border
		{
			CornerRadius = new CornerRadius(2.5)
		};
		border.SetResourceReference(Border.BackgroundProperty, "TrackBrush");
		bar = new Border
		{
			CornerRadius = new CornerRadius(2.5),
			Background = new SolidColorBrush(ThemeManager.C(color)),
			HorizontalAlignment = HorizontalAlignment.Left,
			Width = 0.0
		};
		grid.Children.Add(border);
		grid.Children.Add(bar);
		stackPanel.Children.Add(grid);
		return new Border
		{
			Style = S(this, "Card"),
			Padding = new Thickness(14.0, 10.0, 14.0, 12.0),
			Margin = margin,
			Child = stackPanel
		};
	}

	private void UpdateStats()
	{
		SystemStats stats = Hub.Stats;
		_cpu.Text = Math.Round(stats.Cpu) + "%";
		_gpu.Text = ((stats.Gpu < 0.0) ? "—" : (Math.Round(stats.Gpu) + "%"));
		_ram.Text = $"{stats.RamUsedGb:0.0} / {Math.Round(stats.RamTotalGb)} " + Loc.T("ГБ");
		SetBar(_cpuBar, stats.Cpu / 100.0);
		SetBar(_gpuBar, Math.Max(0.0, stats.Gpu) / 100.0);
		SetBar(_ramBar, (stats.RamTotalGb > 0.0) ? (stats.RamUsedGb / stats.RamTotalGb) : 0.0);
		UpdateToday();
	}

	private void UpdateToday()
	{
		bool screenTime = Settings.Current.ScreenTime;
		_todayCard.Visibility = ((!screenTime) ? Visibility.Collapsed : Visibility.Visible);
		if (_todayCard.Parent is UniformGrid uniformGrid)
		{
			uniformGrid.Columns = (screenTime ? 4 : 3);
		}
		if (screenTime)
		{
			TimeSpan t = ScreenTime.Total(DateTime.Today);
			_today.Text = ScreenTime.Short(t);
			SetBar(_todayBar, t.TotalHours / 10.0);
		}
	}

	private void UpdateDevices()
	{
		List<DeviceBattery.Item> current = DeviceBattery.Current;
		_devices.Children.Clear();
		_devices.Visibility = ((current.Count <= 0) ? Visibility.Collapsed : Visibility.Visible);
		foreach (DeviceBattery.Item item in current)
		{
			string s = (item.Charging ? "#30D158" : ((item.Percent <= 10) ? "#FF453A" : ((item.Percent <= 20) ? "#FF9F0A" : "#30D158")));
			StackPanel stackPanel = new StackPanel
			{
				Orientation = Orientation.Horizontal
			};
			TextBlock element = new TextBlock
			{
				Text = item.Glyph,
				Style = S(this, "Icon"),
				FontSize = 13.0,
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(0.0, 0.0, 7.0, 0.0)
			};
			stackPanel.Children.Add(element);
			stackPanel.Children.Add(new TextBlock
			{
				Text = ((item.Name.Length > 22) ? (item.Name.Substring(0, 21) + "…") : item.Name),
				Style = S(this, "T"),
				FontSize = 12.0,
				VerticalAlignment = VerticalAlignment.Center
			});
			Border border = new Border
			{
				Width = 22.0,
				Height = 11.0,
				CornerRadius = new CornerRadius(3.0),
				BorderThickness = new Thickness(1.2),
				Margin = new Thickness(9.0, 0.0, 0.0, 0.0),
				Padding = new Thickness(1.2),
				VerticalAlignment = VerticalAlignment.Center
			};
			border.SetResourceReference(Border.BorderBrushProperty, "FgDimBrush");
			border.Child = new Border
			{
				CornerRadius = new CornerRadius(1.5),
				HorizontalAlignment = HorizontalAlignment.Left,
				Width = Math.Max(2.0, 17.2 * (double)item.Percent / 100.0),
				Background = new SolidColorBrush(ThemeManager.C(s))
			};
			stackPanel.Children.Add(border);
			stackPanel.Children.Add(new TextBlock
			{
				Text = (item.Charging ? "⚡" : "") + item.Percent + "%",
				Style = S(this, "T"),
				FontSize = 12.0,
				FontWeight = FontWeights.SemiBold,
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(6.0, 0.0, 0.0, 0.0)
			});
			_devices.Children.Add(new Border
			{
				Style = S(this, "Card"),
				Padding = new Thickness(12.0, 7.0, 12.0, 7.0),
				Margin = new Thickness(0.0, 0.0, 8.0, 0.0),
				Child = stackPanel
			});
		}
	}

	public void ShowScreenTime()
	{
		ShowScreenTime(DateTime.Today, 0);
	}

	private void ShowScreenTime(DateTime sel, int week)
	{
		if (!Pro.Require("Итоги недели и статистика"))
		{
			return;
		}
		(Grid head, StackPanel list, TextBlock status) tuple = ListShell("Время за компьютером", null, null);
		Grid item = tuple.head;
		StackPanel item2 = tuple.list;
		TextBlock item3 = tuple.status;
		Button button = new Button
		{
			Style = S(this, "Chip"),
			Content = "Итоги недели",
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center
		};
		button.SetResourceReference(Control.ForegroundProperty, "FgBrush");
		button.Click += delegate
		{
			WeekCardWindow.ShowCard();
		};
		item.Children.Add(button);
		week = Math.Clamp(week, 0, 4);
		bool flag = sel == DateTime.Today;
		TimeSpan t = ScreenTime.Total(sel);
		item3.Text = (flag ? string.Format(Loc.T("сегодня {0}"), Loc.T(ScreenTime.Fmt(t))) : (Loc.Raw(sel.ToString(Loc.En ? "ddd, MMM d" : "ddd, d MMMM", Loc.Culture)) + " · " + Loc.T(ScreenTime.Fmt(t))));
		Grid grid = new Grid
		{
			Margin = new Thickness(0.0, 2.0, 0.0, 12.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		Button element = Arrow("\ue76b", week < 4, week + 1);
		Button element2 = Arrow("\ue76c", week > 0, week - 1);
		Grid.SetColumn(element2, 2);
		grid.Children.Add(element);
		grid.Children.Add(element2);
		Grid grid2 = new Grid
		{
			Height = 96.0,
			Margin = new Thickness(2.0, 0.0, 2.0, 0.0)
		};
		Grid.SetColumn(grid2, 1);
		grid.Children.Add(grid2);
		DateTime[] array = Enumerable7(week);
		double num = Math.Max(1.0, array.Max((DateTime d) => ScreenTime.Total(d).TotalMinutes));
		for (int i = 0; i < array.Length; i++)
		{
			grid2.ColumnDefinitions.Add(new ColumnDefinition());
			DateTime d2 = array[i];
			TimeSpan t2 = ScreenTime.Total(d2);
			Grid grid3 = new Grid
			{
				Background = Brushes.Transparent,
				Cursor = ((d2 <= DateTime.Today) ? Cursors.Hand : null)
			};
			if (d2 <= DateTime.Today)
			{
				grid3.MouseLeftButtonUp += delegate
				{
					ShowScreenTime(d2, week);
				};
			}
			grid3.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			grid3.RowDefinitions.Add(new RowDefinition
			{
				Height = new GridLength(1.0, GridUnitType.Star)
			});
			grid3.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			TextBlock element3 = new TextBlock
			{
				Text = ((t2.TotalMinutes >= 1.0) ? ScreenTime.Short(t2) : ""),
				Style = S(this, "TFaint"),
				FontSize = 10.5,
				HorizontalAlignment = HorizontalAlignment.Center
			};
			grid3.Children.Add(element3);
			Border border = new Border
			{
				CornerRadius = new CornerRadius(5.0),
				Width = 26.0,
				VerticalAlignment = VerticalAlignment.Bottom,
				Height = Math.Max(3.0, 56.0 * t2.TotalMinutes / num),
				Margin = new Thickness(0.0, 3.0, 0.0, 3.0)
			};
			if (d2 == sel)
			{
				border.Background = new SolidColorBrush(ThemeManager.C("#FF9F0A"));
			}
			else
			{
				border.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
			}
			Grid.SetRow(border, 1);
			grid3.Children.Add(border);
			TextBlock element4 = new TextBlock
			{
				Text = ((d2 == DateTime.Today) ? Loc.T("сегодня") : ((week > 0) ? Loc.Raw(d2.ToString("ddd d", Loc.Culture)) : Loc.Raw(d2.ToString("ddd", Loc.Culture)))),
				Style = S(this, "TFaint"),
				FontSize = 11.0,
				HorizontalAlignment = HorizontalAlignment.Center,
				FontWeight = ((d2 == sel) ? FontWeights.SemiBold : FontWeights.Normal)
			};
			Grid.SetRow(element4, 2);
			grid3.Children.Add(element4);
			Grid.SetColumn(grid3, i);
			grid2.Children.Add(grid3);
		}
		item2.Children.Add(grid);
		Typing.Day day = Typing.For(sel);
		if (day.Keys > 0 || day.Clicks > 0)
		{
			string text = ((!flag) ? ((day.BestCpm > 0 && day.BestCpm <= 900) ? string.Format(Loc.T("В этот день {0} нажатий клавиш и {1} кликов, скорость печати до {2} знаков в минуту"), Typing.N(day.Keys), Typing.N(day.Clicks), day.BestCpm) : string.Format(Loc.T("В этот день {0} нажатий клавиш и {1} кликов"), Typing.N(day.Keys), Typing.N(day.Clicks))) : ((day.BestCpm > 0 && day.BestCpm <= 900) ? string.Format(Loc.T("Сегодня {0} нажатий клавиш и {1} кликов, скорость печати до {2} знаков в минуту"), Typing.N(day.Keys), Typing.N(day.Clicks), day.BestCpm) : string.Format(Loc.T("Сегодня {0} нажатий клавиш и {1} кликов"), Typing.N(day.Keys), Typing.N(day.Clicks))));
			item2.Children.Add(new TextBlock
			{
				Text = text,
				Style = S(this, "TDim"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(4.0, 0.0, 4.0, 12.0)
			});
		}
		List<ScreenTime.Usage> list = ScreenTime.Day(sel);
		if (list.Count == 0)
		{
			item2.Children.Add(new TextBlock
			{
				Text = (flag ? "Пока пусто. Остров считает, в каких программах вы проводите время, и хранит это только на этом компьютере." : "В этот день остров ничего не насчитал"),
				Style = S(this, "TDim"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(4.0, 4.0, 4.0, 10.0)
			});
		}
		double num2 = ((list.Count > 0) ? Math.Max(1.0, list[0].Time.TotalSeconds) : 1.0);
		foreach (ScreenTime.Usage item4 in list.Take(8))
		{
			Grid grid4 = new Grid
			{
				Margin = new Thickness(4.0, 0.0, 4.0, 8.0)
			};
			grid4.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(26.0)
			});
			grid4.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(170.0)
			});
			grid4.ColumnDefinitions.Add(new ColumnDefinition());
			grid4.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(86.0)
			});
			ImageSource imageSource = IconCache.ForFile(item4.Path);
			FrameworkElement frameworkElement = ((imageSource != null) ? ((FrameworkElement)new Image
			{
				Source = imageSource,
				Width = 18.0,
				Height = 18.0
			}) : ((FrameworkElement)new TextBlock
			{
				Text = "\ue737",
				Style = S(this, "Icon"),
				FontSize = 13.0
			}));
			frameworkElement.HorizontalAlignment = HorizontalAlignment.Left;
			frameworkElement.VerticalAlignment = VerticalAlignment.Center;
			grid4.Children.Add(frameworkElement);
			TextBlock element5 = new TextBlock
			{
				Text = item4.Name,
				Style = S(this, "T"),
				TextTrimming = TextTrimming.CharacterEllipsis,
				VerticalAlignment = VerticalAlignment.Center
			};
			Grid.SetColumn(element5, 1);
			grid4.Children.Add(element5);
			Grid track = new Grid
			{
				Height = 6.0,
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(8.0, 0.0, 10.0, 0.0)
			};
			Border border2 = new Border
			{
				CornerRadius = new CornerRadius(3.0)
			};
			border2.SetResourceReference(Border.BackgroundProperty, "TrackBrush");
			Border fill = new Border
			{
				CornerRadius = new CornerRadius(3.0),
				HorizontalAlignment = HorizontalAlignment.Left,
				Background = new SolidColorBrush(ThemeManager.C("#FF9F0A"))
			};
			track.Children.Add(border2);
			track.Children.Add(fill);
			double share = item4.Time.TotalSeconds / num2;
			track.SizeChanged += delegate
			{
				fill.Width = Math.Max(4.0, track.ActualWidth * share);
			};
			Grid.SetColumn(track, 2);
			grid4.Children.Add(track);
			TextBlock element6 = new TextBlock
			{
				Text = ScreenTime.Fmt(item4.Time),
				Style = S(this, "TDim"),
				HorizontalAlignment = HorizontalAlignment.Right,
				VerticalAlignment = VerticalAlignment.Center
			};
			Grid.SetColumn(element6, 3);
			grid4.Children.Add(element6);
			item2.Children.Add(grid4);
		}
		Button Arrow(string glyph, bool on, int to)
		{
			Button button2 = new Button();
			button2.Style = S(this, "Ghost");
			button2.Width = 26.0;
			button2.Height = 30.0;
			button2.Padding = new Thickness(0.0);
			button2.IsEnabled = on;
			button2.Opacity = (on ? 1.0 : 0.3);
			button2.Content = new TextBlock
			{
				Text = glyph,
				Style = S(this, "Icon"),
				FontSize = 12.0
			};
			button2.Click += delegate
			{
				DateTime sel2 = DateTime.Today.AddDays(-7 * to);
				ShowScreenTime(sel2, to);
			};
			return button2;
		}
	}

	private static DateTime[] Enumerable7(int week = 0)
	{
		DateTime[] array = new DateTime[7];
		for (int i = 0; i < 7; i++)
		{
			array[i] = DateTime.Today.AddDays(i - 6 - 7 * week);
		}
		return array;
	}

	private void SetBar(Border bar, double v)
	{
		double toValue = Math.Max(4.0, ((bar.Parent as FrameworkElement)?.ActualWidth ?? 180.0) * Math.Clamp(v, 0.0, 1.0));
		bar.BeginAnimation(FrameworkElement.WidthProperty, new DoubleAnimation(toValue, TimeSpan.FromMilliseconds(400L)));
	}

	private async void Refresh()
	{
		_ = 2;
		try
		{
			bool? wifi = await SystemControl.GetRadioOn(RadioKind.WiFi);
			string text;
			bool vpn;
			AppEntry app;
			(string name, bool muted)? mic;
			(text, vpn, app, mic) = await Task.Run(() => (SystemControl.WifiName(), SystemControl.VpnActive(out var _), SystemControl.VpnApp(), SystemControl.Mic()));
			if (!wifi.HasValue)
			{
				_wifi.Label.Text = "Интернет";
				_wifi.Glyph.Text = "\ue839";
				SetTile(_wifi, text != null, (text == null) ? "Нет сети" : (text.StartsWith("Кабель") ? "По кабелю" : text), "#0A84FF");
			}
			else
			{
				SetTile(_wifi, wifi.GetValueOrDefault(), (wifi == false) ? "Выключен" : ((text == null) ? "Нет сети" : (text.StartsWith("Кабель") ? "По кабелю" : text)), "#0A84FF");
			}
			bool? flag = await SystemControl.GetRadioOn(RadioKind.Bluetooth);
			SetTile(_bt, flag.GetValueOrDefault(), (!flag.HasValue) ? "Параметры" : (flag.GetValueOrDefault() ? "Включён" : "Выключен"), "#0A84FF");
			SetTile(_vpn, vpn, vpn ? "Подключён" : ((app != null) ? string.Format(Loc.T("Открыть {0}"), app.Name) : "Выключен"), "#30D158");
			SetTile(_desk, on: false, "Свернуть всё", null);
			SetTile(_awake, KeepAwake.On, KeepAwake.On ? "Не уснёт" : "Выключено", "#FF9F0A");
			SetTile(_dark, !ThemeManager.IsLight, ThemeManager.IsLight ? "Выключена" : "Включена", "#5E5CE6");
			SetTile(_power, on: false, "Сон, выкл.", null);
			if (!mic.HasValue)
			{
				_micName.Text = "Микрофон";
				_micState.Text = "Не найден";
				_micBtn.IsEnabled = false;
			}
			else
			{
				_micName.Text = ((mic.Value.name.Length > 28) ? (mic.Value.name.Substring(0, 28) + "…") : mic.Value.name);
				_micState.Text = (mic.Value.muted ? "Выключен для всех программ" : "Включён");
				_micBtn.IsEnabled = true;
				_micBtn.Content = (mic.Value.muted ? "Включить" : "Выключить");
			}
			BuildDnd();
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private void BuildDnd()
	{
		Settings s = Settings.Current;
		_dndState.Text = (s.Dnd ? ("до " + s.DndUntil.ToString("HH:mm")) : "выключено");
		_dndChips.Children.Clear();
		Add("Выкл", 0);
		Add("30 мин", 30);
		Add("1 ч", 60);
		Add("2 ч", 120);
		Add("До утра", (int)(DateTime.Today.AddDays(1.0).AddHours(8.0) - DateTime.Now).TotalMinutes);
		void Add(string text, int minutes)
		{
			Button button = Ui.Chip(this, text, delegate
			{
				Settings.Current.DndUntil = ((minutes == 0) ? DateTime.MinValue : DateTime.Now.AddMinutes(minutes));
				Settings.Save();
				BuildDnd();
			});
			button.Margin = new Thickness(0.0, 0.0, 6.0, 0.0);
			button.Padding = new Thickness(9.0, 4.0, 9.0, 4.0);
			if (minutes == 0 && !s.Dnd)
			{
				button.SetResourceReference(Control.BackgroundProperty, "CardStrongBrush");
			}
			_dndChips.Children.Add(button);
		}
	}

	private void BuildPower()
	{
		StackPanel stackPanel = new StackPanel
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		StackPanel row = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		Act("lock", "\ue72e", "Заблокировать", null, "#0A84FF", SystemControl.Lock);
		Act("sleep", "\ue708", "Сон", "Точно? Нажмите ещё", "#BF7BFF", SystemControl.Sleep);
		Act("restart", "\ue777", "Перезагрузить", "Точно? Нажмите ещё", "#FF9F0A", SystemControl.Restart);
		Act("off", "\ue7e8", "Выключить", "Точно? Нажмите ещё", "#FF453A", SystemControl.Shutdown);
		stackPanel.Children.Add(row);
		stackPanel.Children.Add(BuildPowerTimer());
		Button button = Ui.Chip(this, (PhoneRemote.Paired && Pro.Has) ? "Пульт на телефоне: включён" : "Управлять с телефона", delegate
		{
			Hub.Island.OpenSettings("phone");
		});
		button.HorizontalAlignment = HorizontalAlignment.Center;
		button.Margin = new Thickness(0.0, 12.0, 0.0, 0.0);
		button.Padding = new Thickness(12.0, 4.0, 12.0, 4.0);
		stackPanel.Children.Add(button);
		Button button2 = Ui.Chip(this, "Отмена", delegate
		{
			_powerPanel.Visibility = Visibility.Collapsed;
			Cover(on: false);
		});
		button2.HorizontalAlignment = HorizontalAlignment.Center;
		button2.Margin = new Thickness(0.0, 14.0, 0.0, 0.0);
		_powerPanel.Child = stackPanel;
		void Act(string id, string glyph, string text, string confirm, string color, Action run)
		{
			bool armed = _armed == id;
			StackPanel stackPanel2 = new StackPanel();
			Border border = new Border
			{
				Width = 50.0,
				Height = 50.0,
				CornerRadius = new CornerRadius(25.0),
				Background = new SolidColorBrush(armed ? ThemeManager.C("#FF453A") : Color.FromArgb(40, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
				HorizontalAlignment = HorizontalAlignment.Center
			};
			if (!armed)
			{
				border.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
			}
			border.Child = new TextBlock
			{
				Text = glyph,
				Style = S(this, "Icon"),
				FontSize = 18.0,
				Foreground = (armed ? Brushes.White : new SolidColorBrush(ThemeManager.C(color)))
			};
			stackPanel2.Children.Add(border);
			stackPanel2.Children.Add(new TextBlock
			{
				Text = (armed ? confirm : text),
				Style = S(this, "T"),
				FontSize = 12.0,
				HorizontalAlignment = HorizontalAlignment.Center,
				Margin = new Thickness(0.0, 7.0, 0.0, 0.0)
			});
			Button button3 = new Button
			{
				Style = S(this, "Ghost"),
				Content = stackPanel2,
				Width = 112.0,
				Padding = new Thickness(4.0, 8.0, 4.0, 8.0)
			};
			button3.Click += delegate
			{
				if (Environment.TickCount64 - _shownAt >= 800)
				{
					if (confirm != null && !armed)
					{
						_armed = id;
						_armedAt = Environment.TickCount64;
						BuildPower();
					}
					else if (!armed || Environment.TickCount64 - _armedAt >= 800)
					{
						_armed = null;
						BuildPower();
						Hub.Island.Collapse();
						run();
					}
				}
			};
			row.Children.Add(button3);
		}
	}

	private UIElement BuildPowerTimer()
	{
		if (!_ptHooked)
		{
			_ptHooked = true;
			PowerTimer.Changed += delegate
			{
				base.Dispatcher.Invoke(delegate
				{
					if (base.IsVisible)
					{
						BuildPower();
					}
				});
			};
		}
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 12.0, 0.0, 0.0)
		};
		stackPanel.Children.Add(new TextBlock
		{
			Text = "\ue916",
			Style = S(this, "Icon"),
			FontSize = 14.0,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0),
			Foreground = new SolidColorBrush(ThemeManager.C("#FF9F0A"))
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = "Таймер",
			Style = S(this, "T"),
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 10.0, 0.0)
		});
		stackPanel.Children.Add(Chip("Выключить", PowerTimer.Picked == "off", delegate
		{
			PowerTimer.SetMode("off");
		}));
		stackPanel.Children.Add(Chip("Сон", PowerTimer.Picked == "sleep", delegate
		{
			PowerTimer.SetMode("sleep");
		}));
		stackPanel.Children.Add(new Border
		{
			Width = 1.0,
			Height = 18.0,
			Margin = new Thickness(6.0, 0.0, 12.0, 0.0),
			Background = new SolidColorBrush(Color.FromArgb(60, 128, 128, 128)),
			VerticalAlignment = VerticalAlignment.Center
		});
		int[] array = new int[4] { 30, 60, 90, 120 };
		for (int i = 0; i < array.Length; i++)
		{
			int num = array[i];
			int mm = num;
			stackPanel.Children.Add(Chip((num < 120) ? (num + " мин") : "2 ч", selected: false, delegate
			{
				PowerTimer.Start(mm);
			}));
		}
		if (PowerTimer.Active)
		{
			stackPanel.Children.Add(Chip("Отменить", selected: false, delegate
			{
				PowerTimer.Cancel();
			}));
		}
		_ptState = new TextBlock
		{
			Style = S(this, "TFaint"),
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
		};
		UpdatePowerTimerText();
		return new StackPanel
		{
			Children = 
			{
				(UIElement)stackPanel,
				(UIElement)_ptState
			}
		};
		Button Chip(string text, bool selected, Action click)
		{
			Button button = Ui.Chip(this, text, delegate
			{
				click();
			});
			button.Margin = new Thickness(0.0, 0.0, 6.0, 0.0);
			button.Padding = new Thickness(10.0, 4.0, 10.0, 4.0);
			if (selected)
			{
				button.SetResourceReference(Control.BackgroundProperty, "CardStrongBrush");
			}
			return button;
		}
	}

	private void UpdatePowerTimerText()
	{
		if (_ptState != null)
		{
			_ptState.Text = ((!PowerTimer.Active) ? Loc.T("Выберите, через сколько выключить или усыпить компьютер") : (string.Format(Loc.T((PowerTimer.Mode == "sleep") ? "сон в {0}" : ((PowerTimer.Mode == "restart") ? "перезагружу в {0}" : "выключу в {0}")), PowerTimer.At.Value.ToString("HH:mm")) + " · " + Fmt.Time(PowerTimer.Remaining)));
		}
	}

	public void OpenWifi()
	{
		ShowWifi();
	}

	public void OpenBt()
	{
		ShowBt();
	}

	public void OnShown()
	{
		_shownAt = Environment.TickCount64;
		_listGen++;
		Hub.Stats.Acquire();
		_t.Start();
		_sound.Start();
		if (_showLater == null)
		{
			_showLater = new DispatcherTimer
			{
				Interval = TimeSpan.FromMilliseconds(330L)
			};
			_showLater.Tick += delegate
			{
				_showLater.Stop();
				if (base.IsVisible)
				{
					BuildPower();
					Refresh();
					UpdateStats();
					UpdateDevices();
					DeviceBattery.RefreshAsync();
				}
			};
		}
		_showLater.Stop();
		_showLater.Start();
	}

	public void OnHidden()
	{
		Hub.Stats.Release();
		_listGen++;
		_t.Stop();
		_sound.Stop();
		_armed = null;
		BuildPower();
		Cover(on: false);
		_listPanel.Visibility = Visibility.Collapsed;
	}

	private void Cover(bool on)
	{
		if (!(base.Content is Grid grid))
		{
			return;
		}
		foreach (UIElement child in grid.Children)
		{
			if (child != _listPanel && (child as FrameworkElement)?.Tag as string != "off")
			{
				child.Visibility = (on ? Visibility.Hidden : Visibility.Visible);
			}
		}
	}

	private (Grid head, StackPanel list, TextBlock status) ListShell(string title, bool? radio, Action toggle)
	{
		Grid grid = new Grid();
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = new GridLength(1.0, GridUnitType.Star)
		});
		Grid grid2 = new Grid
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
		};
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		Button button = new Button
		{
			Style = S(this, "Ghost"),
			Width = 30.0,
			Height = 30.0,
			Padding = new Thickness(0.0),
			Content = new TextBlock
			{
				Text = "\ue72b",
				Style = S(this, "Icon"),
				FontSize = 13.0
			}
		};
		button.Click += delegate
		{
			_listGen++;
			_listPanel.Visibility = Visibility.Collapsed;
			Cover(on: false);
		};
		stackPanel.Children.Add(button);
		stackPanel.Children.Add(new TextBlock
		{
			Text = title,
			Style = S(this, "T"),
			FontSize = 16.0,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(8.0, 0.0, 0.0, 0.0)
		});
		TextBlock status = new TextBlock
		{
			Style = S(this, "TFaint"),
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(10.0, 1.0, 0.0, 0.0)
		};
		stackPanel.Children.Add(status);
		grid2.Children.Add(stackPanel);
		if (radio.HasValue)
		{
			CheckBox sw = new CheckBox
			{
				Style = S(this, "Switch"),
				IsChecked = radio,
				HorizontalAlignment = HorizontalAlignment.Right,
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(0.0)
			};
			bool asked = false;
			sw.Click += delegate
			{
				if (radio.GetValueOrDefault() && !asked)
				{
					asked = true;
					sw.IsChecked = true;
					status.Text = "Точно выключить? Нажмите ещё раз";
				}
				else
				{
					sw.IsEnabled = false;
					toggle();
				}
			};
			grid2.Children.Add(sw);
		}
		grid.Children.Add(grid2);
		StackPanel stackPanel2 = new StackPanel();
		ScrollViewer element = new ScrollViewer
		{
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			Content = stackPanel2
		};
		Grid.SetRow(element, 1);
		grid.Children.Add(element);
		_listPanel.Child = grid;
		_listPanel.Visibility = Visibility.Visible;
		Cover(on: true);
		return (head: grid2, list: stackPanel2, status: status);
	}

	private Border Row(string glyph, string name, string sub, bool active, Action click, string right = null)
	{
		Grid grid = new Grid();
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		Border border = new Border
		{
			Width = 32.0,
			Height = 32.0,
			CornerRadius = new CornerRadius(16.0),
			Child = new TextBlock
			{
				Text = glyph,
				Style = S(this, "Icon"),
				FontSize = 14.0,
				Foreground = (active ? Brushes.White : null)
			}
		};
		if (active)
		{
			border.Background = new SolidColorBrush(ThemeManager.C("#0A84FF"));
		}
		else
		{
			border.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
		}
		if (!active)
		{
			((TextBlock)border.Child).SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		}
		grid.Children.Add(border);
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(10.0, 0.0, 8.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		Grid.SetColumn(stackPanel, 1);
		stackPanel.Children.Add(new TextBlock
		{
			Text = name,
			Style = S(this, "T"),
			FontWeight = FontWeights.Medium,
			TextTrimming = TextTrimming.CharacterEllipsis
		});
		if (!string.IsNullOrEmpty(sub))
		{
			stackPanel.Children.Add(new TextBlock
			{
				Text = sub,
				Style = S(this, "TFaint")
			});
		}
		grid.Children.Add(stackPanel);
		if (right != null)
		{
			TextBlock textBlock = new TextBlock
			{
				Text = right,
				Style = S(this, "Icon"),
				FontSize = 12.0,
				VerticalAlignment = VerticalAlignment.Center
			};
			textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
			Grid.SetColumn(textBlock, 2);
			grid.Children.Add(textBlock);
		}
		Border b = new Border
		{
			Padding = new Thickness(8.0, 6.0, 10.0, 6.0),
			CornerRadius = new CornerRadius(12.0),
			Child = grid,
			Cursor = Cursors.Hand,
			Background = Brushes.Transparent,
			Margin = new Thickness(0.0, 0.0, 0.0, 2.0)
		};
		b.MouseEnter += delegate
		{
			b.SetResourceReference(Border.BackgroundProperty, "CardBrush");
		};
		b.MouseLeave += delegate
		{
			b.Background = Brushes.Transparent;
		};
		if (click != null)
		{
			b.MouseLeftButtonUp += delegate
			{
				click();
			};
		}
		return b;
	}

	private async void ShowWifi()
	{
		int gen = ++_listGen;
		bool? on = await SystemControl.GetRadioOn(RadioKind.WiFi);
		if (gen != _listGen)
		{
			return;
		}
		(Grid, StackPanel, TextBlock) tuple = ListShell("Wi-Fi", on, async delegate
		{
			await SystemControl.ToggleRadio(RadioKind.WiFi);
			await Task.Delay(1500);
			if (gen == _listGen)
			{
				ShowWifi();
			}
			Refresh();
		});
		StackPanel list = tuple.Item2;
		TextBlock status = tuple.Item3;
		status.Text = "Ищу сети…";
		List<WifiNet> list2 = ((on != false) ? (await WifiList.Scan()) : new List<WifiNet>());
		List<WifiNet> list3 = list2;
		list.Children.Clear();
		if (list3 == null)
		{
			string text = SystemControl.WifiName();
			status.Text = ((text == null) ? "" : string.Format(Loc.T("Сейчас: {0}"), text.StartsWith("Кабель") ? Loc.T("интернет по кабелю") : text));
			list.Children.Add(new TextBlock
			{
				Text = "Wi-Fi адаптер не найден, или Windows не показывает сети (включите «Определение местоположения» в параметрах).",
				Style = S(this, "TDim"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(4.0, 10.0, 4.0, 12.0)
			});
			Button button = Ui.Chip(this, "Параметры сети", delegate
			{
				Hub.Island.Collapse();
				ScreenTools.Open("ms-settings:network");
			});
			button.HorizontalAlignment = HorizontalAlignment.Left;
			list.Children.Add(button);
			return;
		}
		status.Text = ((on == false) ? "Выключен" : string.Format(Loc.T("Сетей рядом: {0}"), list3.Count));
		foreach (WifiNet item in list3)
		{
			WifiNet net = item;
			StackPanel holder = new StackPanel();
			string text2 = (net.Connected ? "Подключено" : (net.Saved ? "Сохранена" : (net.Secured ? "Защищена паролем" : "Открытая сеть")));
			holder.Children.Add(Row("\ue701", net.Ssid, text2 + " · " + net.Signal + "%", net.Connected, delegate
			{
				if (!net.Connected)
				{
					if (net.Secured && !net.Saved)
					{
						if (holder.Children.Count <= 1)
						{
							Grid grid = new Grid
							{
								Margin = new Thickness(50.0, 2.0, 8.0, 10.0)
							};
							grid.ColumnDefinitions.Add(new ColumnDefinition());
							grid.ColumnDefinitions.Add(new ColumnDefinition
							{
								Width = GridLength.Auto
							});
							PasswordBox pw = new PasswordBox
							{
								Height = 34.0,
								VerticalContentAlignment = VerticalAlignment.Center,
								Padding = new Thickness(10.0, 0.0, 10.0, 0.0)
							};
							pw.SetResourceReference(Control.BackgroundProperty, "CardBrush");
							pw.SetResourceReference(Control.ForegroundProperty, "FgBrush");
							pw.BorderThickness = new Thickness(0.0);
							grid.Children.Add(pw);
							Button go = Ui.Primary(this, "Подключить", async delegate
							{
								status.Text = string.Format(Loc.T("Подключаюсь к {0}…"), net.Ssid);
								bool flag = await WifiList.Connect(net, pw.Password);
								status.Text = (flag ? "Подключено" : WifiList.Why);
								if (flag)
								{
									Refresh();
									ShowWifi();
								}
							});
							go.Margin = new Thickness(8.0, 0.0, 0.0, 0.0);
							Grid.SetColumn(go, 1);
							grid.Children.Add(go);
							pw.KeyDown += delegate(object o, KeyEventArgs e)
							{
								if (e.Key == Key.Return)
								{
									go.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
								}
							};
							holder.Children.Add(grid);
							pw.Focus();
						}
					}
					else
					{
						Connect(net, status);
					}
				}
			}, net.Secured ? "\ue72e" : null));
			list.Children.Add(holder);
		}
	}

	private async void Connect(WifiNet net, TextBlock status)
	{
		status.Text = string.Format(Loc.T("Подключаюсь к {0}…"), net.Ssid);
		bool flag = await WifiList.Connect(net, null);
		if (!flag && WifiList.Why == WifiList.WhyText(294932u, typedPassword: false))
		{
			net.Saved = false;
		}
		status.Text = (flag ? "Подключено" : WifiList.Why);
		if (flag)
		{
			Refresh();
			ShowWifi();
		}
	}

	private async void ShowBt()
	{
		int gen = ++_listGen;
		bool? radio = await SystemControl.GetRadioOn(RadioKind.Bluetooth);
		if (gen != _listGen)
		{
			return;
		}
		(Grid, StackPanel, TextBlock) tuple = ListShell("Bluetooth", radio, async delegate
		{
			await SystemControl.ToggleRadio(RadioKind.Bluetooth);
			await Task.Delay(800);
			if (gen == _listGen)
			{
				ShowBt();
			}
			Refresh();
		});
		StackPanel list = tuple.Item2;
		tuple.Item3.Text = ((!radio.HasValue) ? "Адаптер не найден" : (radio.GetValueOrDefault() ? "Включён" : "Выключен"));
		List<BtDevice> obj = await BtList.Paired();
		list.Children.Clear();
		if (obj.Count == 0)
		{
			list.Children.Add(new TextBlock
			{
				Text = "Сопряжённых устройств пока нет.",
				Style = S(this, "TDim"),
				Margin = new Thickness(4.0, 6.0, 4.0, 10.0)
			});
		}
		foreach (BtDevice item in obj)
		{
			string text = item.Name.ToLowerInvariant();
			string glyph = ((text.Contains("mouse") || text.Contains("мыш")) ? "\ue962" : ((text.Contains("key") || text.Contains("клав")) ? "\ue765" : ((text.Contains("phone") || text.Contains("iphone") || text.Contains("galaxy") || text.Contains("телефон")) ? "\ue8ea" : (text.Contains("watch") ? "\ue916" : "\ue7f6"))));
			list.Children.Add(Row(glyph, item.Name, item.Connected ? "Подключено" : "Не подключено", item.Connected, delegate
			{
				Hub.Island.Collapse();
				ScreenTools.Open("ms-settings:bluetooth");
			}, "\ue76c"));
		}
		Button button = Ui.Chip(this, "Добавить устройство", delegate
		{
			Hub.Island.Collapse();
			ScreenTools.Open("ms-settings:bluetooth");
		}, "AccentBrush");
		button.HorizontalAlignment = HorizontalAlignment.Left;
		button.Margin = new Thickness(4.0, 8.0, 0.0, 0.0);
		list.Children.Add(button);
	}
}
