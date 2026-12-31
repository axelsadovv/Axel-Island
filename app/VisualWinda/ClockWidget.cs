using System;
using System.Windows;
using System.Windows.Controls;

namespace VisualWinda;

public sealed class ClockWidget : WidgetView
{
	private readonly TextBlock _time;

	private readonly TextBlock _sec;

	private readonly TextBlock _date;

	private readonly TextBlock _info;

	public ClockWidget()
		: base(290.0, 150.0)
	{
		StackPanel stackPanel = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		_time = Big("", 58.0);
		_sec = Txt("", 18.0, "FgFaintBrush", FontWeights.SemiBold);
		_sec.VerticalAlignment = VerticalAlignment.Bottom;
		_sec.Margin = new Thickness(6.0, 0.0, 0.0, 12.0);
		stackPanel2.Children.Add(_time);
		stackPanel2.Children.Add(_sec);
		_date = Txt("", 15.0, "FgDimBrush", FontWeights.Medium);
		_info = Txt("", 12.0, "FgFaintBrush");
		_info.Margin = new Thickness(0.0, 4.0, 0.0, 0.0);
		stackPanel.Children.Add(stackPanel2);
		stackPanel.Children.Add(_date);
		stackPanel.Children.Add(_info);
		Child = stackPanel;
		Tick();
	}

	public override void Tick()
	{
		DateTime now = DateTime.Now;
		_time.Text = now.ToString("HH:mm");
		_sec.Text = now.ToString("ss");
		_date.Text = WidgetView.Ru.TextInfo.ToTitleCase(now.ToString("dddd", WidgetView.Ru)) + ", " + now.ToString("d MMMM", WidgetView.Ru);
		WeatherService weather = Hub.Weather;
		_info.Text = (weather.HasData ? $"{weather.City} · {WeatherService.Deg(weather.Temp)}, {weather.Description.ToLower()}" : "Погода");
	}
}
