using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace VisualWinda;

public partial class TimerPage : UserControl, IIslandPage
{
	private readonly DispatcherTimer _swTick = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(100L)
	};

	private int _lapCount = -1;

	public string Title => "Таймер";

	public Size PageSize => new Size(640.0, 336.0);

	public TimerPage()
	{
		InitializeComponent();
		int[] array = new int[8] { 1, 3, 5, 10, 15, 30, 45, 60 };
		for (int i = 0; i < array.Length; i++)
		{
			int num = array[i];
			Button button = new Button
			{
				Style = (Style)FindResource("Chip"),
				Content = ((num < 60) ? (num + " мин") : "1 час"),
				Tag = num
			};
			button.SetResourceReference(Control.ForegroundProperty, "FgBrush");
			button.Click += delegate(object s, RoutedEventArgs e)
			{
				Hub.Timer.Start(TimeSpan.FromMinutes((int)((Button)s).Tag));
			};
			Presets.Children.Add(button);
		}
		Hub.Timer.Changed += delegate
		{
			if (base.IsVisible && TabTimer.IsChecked.GetValueOrDefault())
			{
				Update();
			}
		};
		Hub.Stopwatch.Changed += delegate
		{
			if (base.IsVisible)
			{
				UpdateSw();
			}
		};
		_swTick.Tick += delegate
		{
			UpdateSw();
		};
	}

	public void OnShown()
	{
		if (Hub.Stopwatch.Active && !Hub.Timer.Active)
		{
			TabSw.IsChecked = true;
		}
		Refresh();
	}

	public void OnHidden()
	{
		_swTick.Stop();
	}

	private void Refresh()
	{
		bool valueOrDefault = TabSw.IsChecked.GetValueOrDefault();
		TimerView.Visibility = (valueOrDefault ? Visibility.Collapsed : Visibility.Visible);
		SwView.Visibility = ((!valueOrDefault) ? Visibility.Collapsed : Visibility.Visible);
		if (valueOrDefault)
		{
			_swTick.Start();
			UpdateSw();
		}
		else
		{
			_swTick.Stop();
			Update();
		}
	}

	private void Tab_Checked(object s, RoutedEventArgs e)
	{
		if (TimerView != null)
		{
			Refresh();
		}
	}

	private void Update()
	{
		TimerService timer = Hub.Timer;
		Ring.RingBrush = new SolidColorBrush(ThemeManager.C("#FF9F0A"));
		if (timer.Active)
		{
			TimeText.Text = Fmt.Time(timer.Remaining);
			StateText.Text = (timer.Running ? "идёт" : "на паузе");
			Ring.Progress = 1.0 - timer.Progress;
			PauseBtn.IsEnabled = true;
			PauseBtn.Opacity = 1.0;
			PauseIcon.Text = (timer.Running ? "\ue769" : "\ue768");
			PauseText.Text = (timer.Running ? "Пауза" : "Продолжить");
		}
		else
		{
			TimeText.Text = "0:00";
			StateText.Text = "выберите время";
			Ring.Progress = 0.0;
			PauseBtn.IsEnabled = false;
			PauseBtn.Opacity = 0.4;
			PauseIcon.Text = "\ue769";
			PauseText.Text = "Пауза";
		}
	}

	private void UpdateSw()
	{
		if (!TabSw.IsChecked.GetValueOrDefault())
		{
			return;
		}
		StopwatchService stopwatch = Hub.Stopwatch;
		Ring.RingBrush = new SolidColorBrush(ThemeManager.C("#30D158"));
		TimeText.Text = StopwatchService.Fmt2(stopwatch.Elapsed);
		StateText.Text = (stopwatch.Running ? "идёт" : (stopwatch.Active ? "на паузе" : "нажмите «Старт»"));
		Ring.Progress = stopwatch.Elapsed.TotalSeconds % 60.0 / 60.0;
		SwIcon.Text = (stopwatch.Running ? "\ue769" : "\ue768");
		SwText.Text = (stopwatch.Running ? "Пауза" : (stopwatch.Active ? "Продолжить" : "Старт"));
		if (_lapCount != stopwatch.Laps.Count)
		{
			_lapCount = stopwatch.Laps.Count;
			Laps.Children.Clear();
			for (int i = 0; i < stopwatch.Laps.Count; i++)
			{
				TimeSpan timeSpan = stopwatch.Laps[i];
				TimeSpan timeSpan2 = ((i + 1 < stopwatch.Laps.Count) ? stopwatch.Laps[i + 1] : TimeSpan.Zero);
				Grid grid = new Grid
				{
					Margin = new Thickness(0.0, 0.0, 8.0, 4.0)
				};
				grid.Children.Add(new TextBlock
				{
					Text = string.Format(Loc.T("Круг {0}"), stopwatch.Laps.Count - i),
					Style = (Style)FindResource("TDim")
				});
				grid.Children.Add(new TextBlock
				{
					Text = "+" + StopwatchService.Fmt2(timeSpan - timeSpan2) + "   " + StopwatchService.Fmt2(timeSpan),
					Style = (Style)FindResource("T"),
					HorizontalAlignment = HorizontalAlignment.Right
				});
				Laps.Children.Add(grid);
			}
		}
	}

	private void SwStart_Click(object s, RoutedEventArgs e)
	{
		Hub.Stopwatch.Toggle();
	}

	private void SwLap_Click(object s, RoutedEventArgs e)
	{
		Hub.Stopwatch.Lap();
	}

	private void SwReset_Click(object s, RoutedEventArgs e)
	{
		Hub.Stopwatch.Reset();
	}

	private void Pause_Click(object s, RoutedEventArgs e)
	{
		if (Hub.Timer.Running)
		{
			Hub.Timer.Pause();
		}
		else
		{
			Hub.Timer.Resume();
		}
	}

	private void Plus_Click(object s, RoutedEventArgs e)
	{
		Hub.Timer.AddMinute();
	}

	private void Reset_Click(object s, RoutedEventArgs e)
	{
		Hub.Timer.Reset();
		Hub.Island?.DismissAlarm();
	}

	private void CustomStart_Click(object s, RoutedEventArgs e)
	{
		if (double.TryParse(Custom.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && result > 0.0 && result < 1440.0)
		{
			Hub.Timer.Start(TimeSpan.FromMinutes(result));
			Custom.Text = "";
		}
	}

	private void Custom_KeyDown(object s, KeyEventArgs e)
	{
		if (e.Key == Key.Return)
		{
			CustomStart_Click(s, e);
		}
	}
}
