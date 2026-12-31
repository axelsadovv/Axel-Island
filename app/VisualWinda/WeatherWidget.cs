using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace VisualWinda;

public sealed class WeatherWidget : WidgetView
{
	private readonly WeatherIcon _icon = new WeatherIcon
	{
		Width = 54.0,
		Height = 54.0
	};

	private readonly TextBlock _temp;

	private readonly TextBlock _desc;

	private readonly TextBlock _feels;

	private readonly TextBlock _updated;

	private readonly TextBlock _city;

	private readonly UniformGrid _hours = new UniformGrid
	{
		Rows = 1
	};

	public WeatherWidget()
		: base(340.0, 190.0)
	{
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
		Grid grid2 = new Grid();
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		stackPanel.Children.Add(Icon("\ue81d", 11.0));
		stackPanel.Children.Add(new Border
		{
			Width = 6.0
		});
		_city = Txt("Погода", 14.0, "FgBrush", FontWeights.SemiBold);
		stackPanel.Children.Add(_city);
		grid2.Children.Add(stackPanel);
		_updated = Txt("", 11.0, "FgFaintBrush");
		_updated.HorizontalAlignment = HorizontalAlignment.Right;
		grid2.Children.Add(_updated);
		grid.Children.Add(grid2);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		Grid.SetRow(stackPanel2, 1);
		stackPanel2.Children.Add(_icon);
		_temp = Big("—", 44.0);
		_temp.Margin = new Thickness(10.0, 0.0, 12.0, 0.0);
		stackPanel2.Children.Add(_temp);
		StackPanel stackPanel3 = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		_desc = Txt("Загружаю…", 13.5, "FgBrush", FontWeights.Medium);
		_feels = Txt("", 11.5, "FgDimBrush");
		stackPanel3.Children.Add(_desc);
		stackPanel3.Children.Add(_feels);
		stackPanel2.Children.Add(stackPanel3);
		grid.Children.Add(stackPanel2);
		Grid.SetRow(_hours, 2);
		grid.Children.Add(_hours);
		Child = grid;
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
		if (!weather.HasData)
		{
			return;
		}
		if (!string.IsNullOrEmpty(weather.City))
		{
			_city.Text = weather.City;
		}
		_icon.Kind = weather.Kind;
		_temp.Text = WeatherService.Deg(weather.Temp);
		_desc.Text = weather.Description;
		_feels.Text = $"ощущается {WeatherService.Deg(weather.Feels)} · ветер {weather.Wind.ToString("0.#", WidgetView.Ru)} м/с";
		_updated.Text = "в " + weather.UpdatedAt.ToString("HH:mm");
		_hours.Children.Clear();
		foreach (HourForecast item in weather.Hours.Take(5))
		{
			StackPanel stackPanel = new StackPanel
			{
				HorizontalAlignment = HorizontalAlignment.Center
			};
			TextBlock textBlock = Txt(item.Time.ToString("HH:mm"), 10.5, "FgFaintBrush");
			textBlock.HorizontalAlignment = HorizontalAlignment.Center;
			WeatherIcon element = new WeatherIcon
			{
				Kind = item.Kind,
				Width = 18.0,
				Height = 18.0,
				Margin = new Thickness(0.0, 2.0, 0.0, 2.0)
			};
			TextBlock textBlock2 = Txt(WeatherService.Deg(item.Temp), 12.0, "FgBrush", FontWeights.SemiBold);
			textBlock2.HorizontalAlignment = HorizontalAlignment.Center;
			stackPanel.Children.Add(textBlock);
			stackPanel.Children.Add(element);
			stackPanel.Children.Add(textBlock2);
			_hours.Children.Add(stackPanel);
		}
	}
}
