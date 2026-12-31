using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace VisualWinda;

public sealed class ForecastWidget : WidgetView
{
	private readonly UniformGrid _days = new UniformGrid
	{
		Rows = 1
	};

	private readonly TextBlock _head;

	public ForecastWidget()
		: base(340.0, 150.0)
	{
		StackPanel stackPanel = new StackPanel();
		_head = Txt("ПРОГНОЗ", 11.0, "FgFaintBrush", FontWeights.SemiBold);
		stackPanel.Children.Add(_head);
		_days.Margin = new Thickness(0.0, 10.0, 0.0, 0.0);
		stackPanel.Children.Add(_days);
		Child = stackPanel;
		Hub.Weather.Changed += Fill;
		Fill();
	}

	public override void Detached()
	{
		Hub.Weather.Changed -= Fill;
	}

	private void Fill()
	{
		WeatherService weather = Hub.Weather;
		_head.Text = Loc.T("ПРОГНОЗ") + (string.IsNullOrEmpty(weather.City) ? "" : (" · " + weather.City.ToUpper(Loc.Culture)));
		_days.Children.Clear();
		for (int i = 0; i < weather.Days.Count && i < 5; i++)
		{
			DayForecast dayForecast = weather.Days[i];
			StackPanel stackPanel = new StackPanel
			{
				HorizontalAlignment = HorizontalAlignment.Center
			};
			TextBlock textBlock = Txt((i == 0) ? "Сегодня" : WidgetView.Ru.TextInfo.ToTitleCase(dayForecast.Date.ToString("ddd", WidgetView.Ru)), 11.5, "FgDimBrush");
			textBlock.HorizontalAlignment = HorizontalAlignment.Center;
			WeatherIcon element = new WeatherIcon
			{
				Kind = dayForecast.Kind,
				Width = 30.0,
				Height = 30.0,
				Margin = new Thickness(0.0, 4.0, 0.0, 4.0)
			};
			TextBlock textBlock2 = Txt(WeatherService.Deg(dayForecast.Max), 14.0, "FgBrush", FontWeights.SemiBold);
			textBlock2.HorizontalAlignment = HorizontalAlignment.Center;
			TextBlock textBlock3 = Txt(WeatherService.Deg(dayForecast.Min), 11.5, "FgFaintBrush");
			textBlock3.HorizontalAlignment = HorizontalAlignment.Center;
			stackPanel.Children.Add(textBlock);
			stackPanel.Children.Add(element);
			stackPanel.Children.Add(textBlock2);
			stackPanel.Children.Add(textBlock3);
			_days.Children.Add(stackPanel);
		}
	}
}
