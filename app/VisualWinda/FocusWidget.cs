using System;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VisualWinda;

public sealed class FocusWidget : WidgetView
{
	private bool _work = true;

	private bool _running;

	private TimeSpan _left = TimeSpan.FromMinutes(25L);

	private DateTime _endAt;

	private int _sessions;

	private readonly RingProgress _ring = new RingProgress
	{
		Width = 104.0,
		Height = 104.0,
		Thickness = 7.0
	};

	private readonly TextBlock _time;

	private readonly TextBlock _phase;

	private readonly TextBlock _count;

	private readonly Button _start;

	public FocusWidget()
		: base(240.0, 226.0)
	{
		_ring.SetResourceReference(RingProgress.TrackProperty, "TrackBrush");
		StackPanel stackPanel = new StackPanel();
		Grid grid = new Grid
		{
			Children = { (UIElement)Txt("ФОКУС", 11.0, "FgFaintBrush", FontWeights.SemiBold) }
		};
		_count = Txt("", 11.0, "FgFaintBrush");
		_count.HorizontalAlignment = HorizontalAlignment.Right;
		grid.Children.Add(_count);
		stackPanel.Children.Add(grid);
		Grid grid2 = new Grid
		{
			Width = 104.0,
			Height = 104.0,
			Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
		};
		grid2.Children.Add(_ring);
		StackPanel stackPanel2 = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		_time = Big("25:00", 24.0);
		_time.HorizontalAlignment = HorizontalAlignment.Center;
		_phase = Txt("работа", 10.5, "FgFaintBrush");
		_phase.HorizontalAlignment = HorizontalAlignment.Center;
		stackPanel2.Children.Add(_time);
		stackPanel2.Children.Add(_phase);
		grid2.Children.Add(stackPanel2);
		stackPanel.Children.Add(grid2);
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 10.0, 0.0, 0.0)
		};
		_start = new Button
		{
			Style = (Style)FindResource("Primary"),
			Content = "Старт",
			Padding = new Thickness(18.0, 6.0, 18.0, 6.0)
		};
		_start.Click += delegate
		{
			Toggle();
		};
		stackPanel3.Children.Add(_start);
		Button button = Chip("Сброс", delegate
		{
			_running = false;
			_work = true;
			_left = TimeSpan.FromMinutes(25L);
			Update();
		});
		button.Margin = new Thickness(8.0, 0.0, 0.0, 0.0);
		stackPanel3.Children.Add(button);
		stackPanel.Children.Add(stackPanel3);
		Child = stackPanel;
		Update();
	}

	private void Toggle()
	{
		if (_running)
		{
			_running = false;
			_left = _endAt - DateTime.Now;
		}
		else
		{
			_running = true;
			_endAt = DateTime.Now + _left;
		}
		Update();
	}

	public override void Tick()
	{
		if (!_running)
		{
			return;
		}
		_left = _endAt - DateTime.Now;
		if (_left <= TimeSpan.Zero)
		{
			if (_work)
			{
				_sessions++;
			}
			_work = !_work;
			_left = TimeSpan.FromMinutes(_work ? 25 : ((_sessions % 4 == 0) ? 15 : 5));
			_endAt = DateTime.Now + _left;
			SystemSounds.Asterisk.Play();
			Hub.Island.ShowActivity("\ue7c1", _work ? "#FF375F" : "#30D158", _work ? "Отдых окончен — за работу!" : "Отличная работа! Пора отдохнуть", _work ? "25 минут фокуса" : $"{(int)_left.TotalMinutes} минут перерыва", null, 6.0, force: true);
		}
		Update();
	}

	private void Update()
	{
		TimeSpan timeSpan = TimeSpan.FromMinutes(_work ? 25 : ((_sessions % 4 == 0 && _sessions > 0) ? 15 : 5));
		_time.Text = Fmt.Time(_left);
		_phase.Text = (_work ? "работа" : "перерыв");
		_ring.RingBrush = new SolidColorBrush(ThemeManager.C(_work ? "#FF375F" : "#30D158"));
		_ring.Progress = 1.0 - _left.TotalSeconds / timeSpan.TotalSeconds;
		_start.Content = (_running ? "Пауза" : "Старт");
		_count.Text = ((_sessions == 0) ? "" : $"сессий: {_sessions}");
	}
}
