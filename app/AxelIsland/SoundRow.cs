using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace AxelIsland;

public sealed class SoundRow : Grid
{
	private readonly StackPanel _apps = new StackPanel();

	private readonly TextBlock _empty;

	private readonly TextBlock _dcState;

	private readonly TextBlock _dcMic;

	private readonly Button _dcMicBtn;

	private readonly Button _dcOpen;

	private readonly Border _dcDot;

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(2L)
	};

	private string _sig = "";

	private List<AppMixer.Entry> _list = new List<AppMixer.Entry>();

	private bool _drag;

	private DispatcherTimer _later;

	private static volatile bool _dcRun;

	private static int _dcChecking;

	private static Style S(FrameworkElement o, string k)
	{
		return (Style)o.FindResource(k);
	}

	public SoundRow(FrameworkElement owner)
	{
		base.Height = 164.0;
		base.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(3.0, GridUnitType.Star)
		});
		base.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(10.0)
		});
		base.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(2.0, GridUnitType.Star)
		});
		StackPanel stackPanel = new StackPanel
		{
			Children = { (UIElement)new TextBlock
			{
				Style = S(owner, "TSection"),
				Text = Loc.T("ГРОМКОСТЬ ПРОГРАММ"),
				Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
			} }
		};
		_empty = new TextBlock
		{
			Style = S(owner, "TFaint"),
			Text = Loc.T("Сейчас ни одна программа не играет звук. Включите музыку или видео, и появится ползунок."),
			TextWrapping = TextWrapping.Wrap
		};
		stackPanel.Children.Add(_empty);
		stackPanel.Children.Add(new ScrollViewer
		{
			Content = _apps,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			MaxHeight = 128.0
		});
		Border element = new Border
		{
			Style = S(owner, "Card"),
			Padding = new Thickness(14.0, 10.0, 14.0, 10.0),
			Child = stackPanel
		};
		base.Children.Add(element);
		StackPanel stackPanel2 = new StackPanel();
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		Border border = new Border
		{
			Width = 36.0,
			Height = 36.0,
			CornerRadius = new CornerRadius(18.0),
			Background = new SolidColorBrush(Color.FromRgb(88, 101, 242))
		};
		border.Child = new TextBlock
		{
			Text = "\ue7f6",
			FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
			FontSize = 16.0,
			Foreground = Brushes.White,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		_dcDot = new Border
		{
			Width = 11.0,
			Height = 11.0,
			CornerRadius = new CornerRadius(5.5),
			BorderThickness = new Thickness(2.0),
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Bottom,
			Margin = new Thickness(0.0, 0.0, -2.0, -2.0)
		};
		_dcDot.SetResourceReference(Border.BorderBrushProperty, "IslandBrush");
		Grid element2 = new Grid
		{
			Children = 
			{
				(UIElement)border,
				(UIElement)_dcDot
			}
		};
		stackPanel3.Children.Add(element2);
		StackPanel stackPanel4 = new StackPanel
		{
			Margin = new Thickness(10.0, 0.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel4.Children.Add(new TextBlock
		{
			Style = S(owner, "T"),
			FontWeight = FontWeights.SemiBold,
			Text = "Discord"
		});
		_dcState = new TextBlock
		{
			Style = S(owner, "TFaint")
		};
		stackPanel4.Children.Add(_dcState);
		stackPanel3.Children.Add(stackPanel4);
		stackPanel2.Children.Add(stackPanel3);
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 12.0, 0.0, 0.0)
		};
		_dcMicBtn = Ui.Chip(owner, "", delegate
		{
			SystemControl.ToggleMic();
			Refresh();
		});
		_dcMicBtn.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
		_dcMic = new TextBlock();
		_dcMicBtn.Content = _dcMic;
		_dcOpen = Ui.Chip(owner, Loc.T("Открыть"), delegate
		{
			OpenDiscord();
		});
		_dcOpen.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
		wrapPanel.Children.Add(_dcMicBtn);
		wrapPanel.Children.Add(_dcOpen);
		stackPanel2.Children.Add(wrapPanel);
		stackPanel2.Children.Add(new TextBlock
		{
			Style = S(owner, "TFaint"),
			TextWrapping = TextWrapping.Wrap,
			FontSize = 11.0,
			Text = Loc.T("Микрофон выключается для всего компьютера, в Discord вас тоже не услышат.")
		});
		Border element3 = new Border
		{
			Style = S(owner, "Card"),
			Padding = new Thickness(14.0, 12.0, 14.0, 10.0),
			Child = stackPanel2
		};
		Grid.SetColumn(element3, 2);
		base.Children.Add(element3);
		_t.Tick += delegate
		{
			Refresh();
		};
	}

	public void Start()
	{
		_sig = "";
		_t.Start();
		if (_later == null)
		{
			_later = new DispatcherTimer
			{
				Interval = TimeSpan.FromMilliseconds(330L)
			};
			_later.Tick += delegate
			{
				_later.Stop();
				if (base.IsVisible)
				{
					Refresh();
				}
			};
		}
		_later.Stop();
		_later.Start();
	}

	public void Stop()
	{
		_t.Stop();
	}

	private static bool DiscordRunning()
	{
		return new string[4] { "Discord", "DiscordPTB", "DiscordCanary", "Vesktop" }.Any((string n) => Process.GetProcessesByName(n).Length != 0);
	}

	private bool DiscordRunningCached()
	{
		if (Interlocked.Exchange(ref _dcChecking, 1) == 0)
		{
			Task.Run(delegate
			{
				bool flag = false;
				try
				{
					flag = DiscordRunning();
				}
				catch
				{
				}
				bool flag2 = flag != _dcRun;
				_dcRun = flag;
				Interlocked.Exchange(ref _dcChecking, 0);
				if (flag2)
				{
					base.Dispatcher.BeginInvoke((Action)delegate
					{
						_sig = "";
						Refresh();
					});
				}
			});
		}
		return _dcRun;
	}

	private static void OpenDiscord()
	{
		AppEntry appEntry = Hub.Apps.Search("Discord").FirstOrDefault();
		if (appEntry != null)
		{
			Hub.Island.Collapse();
			AppIndex.Launch(appEntry.Path);
			return;
		}
		try
		{
			Process.Start(new ProcessStartInfo("discord://")
			{
				UseShellExecute = true
			});
		}
		catch
		{
		}
	}

	private void Refresh()
	{
		bool flag = DiscordRunningCached();
		MediaUse mediaUse = Hub.Island?.CallsAll?.FirstOrDefault((MediaUse c) => c.App.IndexOf("discord", StringComparison.OrdinalIgnoreCase) >= 0);
		bool flag2 = flag && mediaUse != null;
		_dcState.Text = Loc.T((!flag) ? "Discord не запущен" : (flag2 ? ("В голосовом канале · " + Fmt.Time(DateTime.Now - mediaUse.Since)) : "Не в голосовом канале"));
		_dcDot.Background = new SolidColorBrush(ThemeManager.C((!flag) ? "#8E8E93" : (flag2 ? "#30D158" : "#FFB020")));
		bool flag3 = SystemControl.Mic()?.muted ?? false;
		_dcMic.Text = Loc.T(flag3 ? "Микрофон: выкл" : "Микрофон: вкл");
		_dcMic.Foreground = new SolidColorBrush(ThemeManager.C(flag3 ? "#FF453A" : "#30D158"));
		_dcOpen.Visibility = (flag2 ? Visibility.Collapsed : Visibility.Visible);
		_dcOpen.Content = Loc.T(flag ? "Открыть" : "Запустить");
		if (_drag)
		{
			return;
		}
		_list = AppMixer.List();
		string text = string.Join("|", _list.Select((AppMixer.Entry e) => e.Key));
		_empty.Visibility = ((_list.Count != 0) ? Visibility.Collapsed : Visibility.Visible);
		if (text == _sig)
		{
			for (int i = 0; i < _list.Count && i < _apps.Children.Count; i++)
			{
				if (_apps.Children[i] is Grid { Tag: Slider tag } && Math.Abs(tag.Value - (double)_list[i].Volume) > 0.01)
				{
					tag.Tag = "set";
					tag.Value = _list[i].Volume;
					tag.Tag = null;
				}
			}
			return;
		}
		_sig = text;
		_apps.Children.Clear();
		foreach (AppMixer.Entry item in _list)
		{
			AppMixer.Entry entry = item;
			Grid grid2 = new Grid
			{
				Margin = new Thickness(0.0, 2.0, 0.0, 2.0),
				Height = 28.0
			};
			grid2.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(26.0)
			});
			grid2.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(110.0)
			});
			grid2.ColumnDefinitions.Add(new ColumnDefinition());
			grid2.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(42.0)
			});
			ImageSource imageSource = ((entry.Path != null) ? IconCache.ForFile(entry.Path) : null);
			FrameworkElement ic = ((imageSource != null) ? ((FrameworkElement)new Image
			{
				Source = imageSource,
				Width = 18.0,
				Height = 18.0
			}) : ((FrameworkElement)new TextBlock
			{
				Text = "\ue767",
				FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
				FontSize = 13.0,
				VerticalAlignment = VerticalAlignment.Center
			}));
			if (ic is TextBlock textBlock)
			{
				textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
			}
			ic.Cursor = Cursors.Hand;
			ic.ToolTip = Loc.T("Выключить или включить звук");
			ic.Opacity = (entry.Muted ? 0.35 : 1.0);
			ic.MouseLeftButtonUp += delegate
			{
				AppMixer.ToggleMute(entry);
				ic.Opacity = (entry.Muted ? 0.35 : 1.0);
			};
			grid2.Children.Add(ic);
			TextBlock textBlock2 = new TextBlock
			{
				Text = entry.Name,
				TextTrimming = TextTrimming.CharacterEllipsis,
				VerticalAlignment = VerticalAlignment.Center,
				FontSize = 12.5
			};
			textBlock2.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
			Grid.SetColumn(textBlock2, 1);
			grid2.Children.Add(textBlock2);
			Slider sl = new Slider
			{
				Minimum = 0.0,
				Maximum = 1.0,
				Value = entry.Volume,
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(6.0, 0.0, 6.0, 0.0)
			};
			TextBlock pct = new TextBlock
			{
				Text = Math.Round(entry.Volume * 100f) + "%",
				FontSize = 11.5,
				VerticalAlignment = VerticalAlignment.Center,
				HorizontalAlignment = HorizontalAlignment.Right
			};
			pct.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
			sl.ValueChanged += delegate
			{
				pct.Text = Math.Round(sl.Value * 100.0) + "%";
				if (sl.Tag == null)
				{
					AppMixer.Set(entry, (float)sl.Value);
				}
			};
			// SliderDrag marks the press handled, so a plain subscription would miss it.
			sl.AddHandler(UIElement.PreviewMouseDownEvent, new MouseButtonEventHandler((_, _) => _drag = true), handledEventsToo: true);
			sl.PreviewMouseUp += delegate
			{
				_drag = false;
			};
			Grid.SetColumn(sl, 2);
			grid2.Children.Add(sl);
			Grid.SetColumn(pct, 3);
			grid2.Children.Add(pct);
			grid2.Tag = sl;
			if (_list.Count <= 4)
			{
				SliderDrag.Wheel(grid2, sl);
			}
			_apps.Children.Add(grid2);
		}
	}
}
