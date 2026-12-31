using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VisualWinda;

public sealed class TimerWidget : WidgetView
{
	private readonly RingProgress _ring = new RingProgress
	{
		Width = 104.0,
		Height = 104.0,
		Thickness = 7.0,
		RingBrush = new SolidColorBrush(ThemeManager.C("#FF9F0A"))
	};

	private readonly TextBlock _time;

	private readonly TextBlock _state;

	private readonly Button _pause;

	public TimerWidget()
		: base(270.0, 216.0)
	{
		_ring.SetResourceReference(RingProgress.TrackProperty, "TrackBrush");
		StackPanel stackPanel = new StackPanel();
		Grid grid = new Grid
		{
			Width = 104.0,
			Height = 104.0
		};
		grid.Children.Add(_ring);
		StackPanel stackPanel2 = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		_time = Big("0:00", 24.0);
		_time.HorizontalAlignment = HorizontalAlignment.Center;
		_state = Txt("таймер", 10.5, "FgFaintBrush");
		_state.HorizontalAlignment = HorizontalAlignment.Center;
		stackPanel2.Children.Add(_time);
		stackPanel2.Children.Add(_state);
		grid.Children.Add(stackPanel2);
		stackPanel.Children.Add(grid);
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 12.0, 0.0, 0.0)
		};
		int[] array = new int[3] { 5, 10, 25 };
		for (int j = 0; j < array.Length; j++)
		{
			int i = array[j];
			stackPanel3.Children.Add(Chip(i + " мин", delegate
			{
				Hub.Timer.Start(TimeSpan.FromMinutes(i));
			}));
		}
		_pause = IconButton("\ue769", delegate
		{
			if (Hub.Timer.Running)
			{
				Hub.Timer.Pause();
			}
			else if (Hub.Timer.Active)
			{
				Hub.Timer.Resume();
			}
		}, 30.0, 11.0);
		stackPanel3.Children.Add(_pause);
		stackPanel.Children.Add(stackPanel3);
		Child = stackPanel;
		Hub.Timer.Changed += Update;
		Update();
	}

	public override void Detached()
	{
		Hub.Timer.Changed -= Update;
	}

	private void Update()
	{
		TimerService timer = Hub.Timer;
		_time.Text = (timer.Active ? Fmt.Time(timer.Remaining) : "0:00");
		_state.Text = ((!timer.Active) ? "выберите время" : (timer.Running ? "идёт" : "пауза"));
		_ring.Progress = (timer.Active ? (1.0 - timer.Progress) : 0.0);
		((TextBlock)_pause.Content).Text = (timer.Running ? "\ue769" : "\ue768");
		_pause.Opacity = (timer.Active ? 1.0 : 0.35);
	}
}
