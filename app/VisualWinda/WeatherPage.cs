using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace VisualWinda;

public partial class WeatherPage : UserControl, IIslandPage
{
	private static readonly CultureInfo Ru = Loc.Culture;

	private readonly Dictionary<string, WeatherService> _cities = new Dictionary<string, WeatherService>();

	private string _sel;

	private bool _mainMode;

	public string Title => "Погода";

	public Size PageSize => new Size(720.0, 418.0);

	private WeatherService Cur
	{
		get
		{
			if (_sel != null)
			{
				if (!_cities.TryGetValue(_sel, out var value))
				{
					return Hub.Weather;
				}
				return value;
			}
			return Hub.Weather;
		}
	}

	public WeatherPage()
	{
		InitializeComponent();
		Hub.Weather.Changed += delegate
		{
			if (base.IsVisible && _sel == null)
			{
				Fill();
			}
		};
	}

	public void OnShown()
	{
		BuildChips();
		Fill();
		if (Old(Hub.Weather))
		{
			Reload(Hub.Weather);
		}
		if (_sel != null && Old(Cur))
		{
			Reload(Cur);
		}
	}

	private static bool Old(WeatherService w)
	{
		if (w.HasData)
		{
			return (DateTime.Now - w.UpdatedAt).TotalMinutes > 15.0;
		}
		return true;
	}

	private async void Reload(WeatherService w)
	{
		Task task = w.RefreshAsync();
		if (!w.HasData && Cur == w)
		{
			Fill();
		}
		await task;
		if (Cur == w)
		{
			Fill();
		}
	}

	public void OnHidden()
	{
		CityPanel.Visibility = Visibility.Collapsed;
	}

	private void BuildChips()
	{
		CityChips.Children.Clear();
		CityAdd.Children.Clear();
		Chip(null, string.IsNullOrEmpty(Hub.Weather.City) ? "Здесь" : Hub.Weather.City);
		foreach (string weatherCity in Settings.Current.WeatherCities)
		{
			Chip(weatherCity, weatherCity);
		}
		if (Settings.Current.WeatherCities.Count < 5)
		{
			Button button = Ui.Chip(this, "+", delegate
			{
				_mainMode = false;
				CityBox.Text = "";
				CityHint.Text = "Ваш город остаётся главным — в пилюле и на Главной";
				CityPanel.Visibility = Visibility.Visible;
				CityBox.Focus();
			});
			button.Padding = new Thickness(10.0, 3.0, 10.0, 3.0);
			button.ToolTip = "Добавить город";
			CityAdd.Children.Add(button);
		}
		void Chip(string id, string name)
		{
			Button button2 = Ui.Chip(this, name, delegate
			{
				Select(id);
			});
			button2.Margin = new Thickness(0.0, 0.0, 5.0, 0.0);
			button2.Padding = new Thickness(11.0, 3.0, 11.0, 3.0);
			if (_sel == id)
			{
				button2.SetResourceReference(Control.BackgroundProperty, "CardStrongBrush");
				base.Dispatcher.BeginInvoke(new Action(button2.BringIntoView), DispatcherPriority.Loaded);
			}
			if (id != null)
			{
				ContextMenu contextMenu = new ContextMenu();
				MenuItem menuItem = new MenuItem
				{
					Header = "Убрать город"
				};
				menuItem.Click += delegate
				{
					Settings.Current.WeatherCities.Remove(id);
					Settings.Save();
					_cities.Remove(id);
					if (_sel == id)
					{
						_sel = null;
					}
					BuildChips();
					Fill();
				};
				MenuItem menuItem2 = new MenuItem
				{
					Header = "Сделать моим городом"
				};
				menuItem2.Click += delegate
				{
					MakeMain(id);
				};
				contextMenu.Items.Add(menuItem2);
				contextMenu.Items.Add(menuItem);
				button2.ContextMenu = contextMenu;
				button2.ToolTip = "Правый клик — сделать своим городом или убрать";
			}
			else
			{
				ContextMenu contextMenu2 = new ContextMenu();
				MenuItem menuItem3 = new MenuItem
				{
					Header = "Сменить мой город…"
				};
				menuItem3.Click += delegate
				{
					_mainMode = true;
					CityBox.Text = "";
					CityHint.Text = "Этот город будет в пилюле и на Главной";
					CityPanel.Visibility = Visibility.Visible;
					CityBox.Focus();
				};
				contextMenu2.Items.Add(menuItem3);
				if (!string.IsNullOrEmpty(Settings.Current.City))
				{
					MenuItem menuItem4 = new MenuItem
					{
						Header = "Определять город самому"
					};
					menuItem4.Click += delegate
					{
						MakeMain("");
					};
					contextMenu2.Items.Add(menuItem4);
				}
				button2.ContextMenu = contextMenu2;
				button2.ToolTip = "Ваш город. Не тот? Правый клик — «Сменить мой город…»";
			}
			CityChips.Children.Add(button2);
		}
	}

	private void Select(string id)
	{
		_sel = id;
		BuildChips();
		if (id != null && !_cities.ContainsKey(id))
		{
			WeatherService weatherService = new WeatherService(id);
			weatherService.Changed += delegate
			{
				if (base.IsVisible && _sel == id)
				{
					Fill();
				}
			};
			_cities[id] = weatherService;
		}
		Fill();
		if (id != null && Old(_cities[id]))
		{
			Reload(_cities[id]);
		}
	}

	private void ChipScroll_Wheel(object s, MouseWheelEventArgs e)
	{
		if (!(ChipScroll.ScrollableWidth <= 0.0))
		{
			ChipScroll.ScrollToHorizontalOffset(ChipScroll.HorizontalOffset - (double)(Math.Sign(e.Delta) * 70));
			e.Handled = true;
		}
	}

	private void Fill()
	{
		WeatherService cur = Cur;
		BigIcon.Visibility = ((!cur.HasData) ? Visibility.Hidden : Visibility.Visible);
		if (!cur.HasData)
		{
			Desc.Text = (cur.Failed ? "Не удалось загрузить" : "загружаю…");
			TextBlock bigTemp = BigTemp;
			TextBlock windText = WindText;
			TextBlock humText = HumText;
			TextBlock pressText = PressText;
			TextBlock uvText = UvText;
			TextBlock precText = PrecText;
			TextBlock sunriseText = SunriseText;
			string text2 = (SunsetText.Text = "—");
			string text4 = (sunriseText.Text = text2);
			string text6 = (precText.Text = text4);
			string text8 = (uvText.Text = text6);
			string text10 = (pressText.Text = text8);
			string text12 = (humText.Text = text10);
			string text14 = (windText.Text = text12);
			bigTemp.Text = text14;
			TextBlock updated = Updated;
			TextBlock feels = Feels;
			TextBlock minMax = MinMax;
			text10 = (WindDirText.Text = "");
			text12 = (minMax.Text = text10);
			text14 = (feels.Text = text12);
			updated.Text = text14;
			PressHint.Text = "мм рт. ст.";
			HumBar.Width = 0.0;
			UvDot.Margin = new Thickness(0.0, -2.0, 0.0, -2.0);
			Forecast.Children.Clear();
		}
		else
		{
			CityText.Text = cur.City;
			Updated.Text = string.Format(Loc.T("обновлено в {0}"), cur.UpdatedAt.ToString("HH:mm"));
			BigIcon.Kind = cur.Kind;
			BigTemp.Text = WeatherService.Deg(cur.Temp);
			Desc.Text = cur.Description;
			Feels.Text = string.Format(Loc.T("Ощущается как {0}"), WeatherService.Deg(cur.Feels));
			if (cur.Days.Count > 0)
			{
				MinMax.Text = string.Format(Loc.T("Макс. {0}, мин. {1}"), WeatherService.Deg(cur.Days[0].Max), WeatherService.Deg(cur.Days[0].Min));
			}
			WindText.Text = string.Format(Loc.T("{0} м/с"), cur.Wind.ToString("0.#", Loc.Culture));
			WindRot.Angle = cur.WindDir + 180.0;
			WindDirText.Text = WindName(cur.WindDir);
			HumText.Text = Math.Round(cur.Humidity) + "%";
			HumBar.Width = Math.Max(4.0, 1.3 * cur.Humidity);
			PressText.Text = Math.Round(cur.PressureMm).ToString();
			PressHint.Text = "мм рт. ст. · " + ((cur.PressureMm < 745.0) ? "пониженное" : ((cur.PressureMm > 765.0) ? "повышенное" : "нормальное"));
			UvText.Text = cur.UvMax.ToString("0.#", Ru) + " · " + UvName(cur.UvMax);
			UvDot.Margin = new Thickness(Math.Clamp(cur.UvMax / 11.0, 0.0, 1.0) * 120.0, -2.0, 0.0, -2.0);
			PrecText.Text = string.Format(Loc.T("{0} мм"), cur.Precip.ToString("0.#", Loc.Culture));
			SunriseText.Text = cur.Sunrise.ToString("HH:mm");
			SunsetText.Text = cur.Sunset.ToString("HH:mm");
			FillForecast(cur);
		}
	}

	private void FillForecast(WeatherService w)
	{
		Forecast.Children.Clear();
		if (ModeHours.IsChecked.GetValueOrDefault())
		{
			List<HourForecast> list = w.Hours.Where((HourForecast h, int i) => i % 3 == 0).Take(8).ToList();
			for (int j = 0; j < list.Count; j++)
			{
				HourForecast hourForecast = list[j];
				Forecast.Children.Add(Col((j == 0) ? "Сейчас" : hourForecast.Time.ToString("HH:mm"), hourForecast.Kind, WeatherService.Deg(hourForecast.Temp), null));
			}
			return;
		}
		for (int k = 0; k < w.Days.Count; k++)
		{
			DayForecast dayForecast = w.Days[k];
			string name2 = k switch
			{
				1 => "Завтра", 
				0 => "Сегодня", 
				_ => Ru.TextInfo.ToTitleCase(dayForecast.Date.ToString("ddd", Ru)), 
			};
			Forecast.Children.Add(Col(name2, dayForecast.Kind, WeatherService.Deg(dayForecast.Max), WeatherService.Deg(dayForecast.Min)));
		}
		StackPanel Col(string name, WeatherKind kind, string main, string sub)
		{
			StackPanel obj = new StackPanel
			{
				HorizontalAlignment = HorizontalAlignment.Center,
				Children = 
				{
					(UIElement)new TextBlock
					{
						Text = name,
						Style = (Style)FindResource("TDim"),
						HorizontalAlignment = HorizontalAlignment.Center,
						FontSize = 11.5
					},
					(UIElement)new WeatherIcon
					{
						Kind = kind,
						Width = 24.0,
						Height = 24.0,
						Margin = new Thickness(0.0, 4.0, 0.0, 3.0),
						HorizontalAlignment = HorizontalAlignment.Center
					}
				}
			};
			StackPanel stackPanel = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				HorizontalAlignment = HorizontalAlignment.Center
			};
			stackPanel.Children.Add(new TextBlock
			{
				Text = main,
				Style = (Style)FindResource("T"),
				FontWeight = FontWeights.SemiBold
			});
			if (sub != null)
			{
				stackPanel.Children.Add(new TextBlock
				{
					Text = " / " + sub,
					Style = (Style)FindResource("TFaint"),
					FontSize = 12.0
				});
			}
			obj.Children.Add(stackPanel);
			return obj;
		}
	}

	private void Mode_Checked(object s, RoutedEventArgs e)
	{
		if (Forecast != null && base.IsLoaded)
		{
			FillForecast(Cur);
		}
	}

	private static string WindName(double deg)
	{
		return (new string[8] { "северный", "северо-восточный", "восточный", "юго-восточный", "южный", "юго-западный", "западный", "северо-западный" })[(int)Math.Round((deg % 360.0 + 360.0) % 360.0 / 45.0) % 8];
	}

	private static string UvName(double uv)
	{
		if (!(uv < 3.0))
		{
			if (!(uv < 6.0))
			{
				if (!(uv < 8.0))
				{
					if (!(uv < 11.0))
					{
						return "экстремальный";
					}
					return "очень высокий";
				}
				return "высокий";
			}
			return "умеренный";
		}
		return "низкий";
	}

	private void Refresh_Click(object s, RoutedEventArgs e)
	{
		Reload(Cur);
	}

	private void ChangeCity_Click(object s, RoutedEventArgs e)
	{
	}

	private async void MakeMain(string name)
	{
		Settings.Current.City = name ?? "";
		if (!string.IsNullOrEmpty(name))
		{
			Settings.Current.WeatherCities.Remove(name);
			_cities.Remove(name);
		}
		Settings.Save();
		_sel = null;
		CityHint.Text = "";
		await Hub.Weather.RefreshAsync();
		BuildChips();
		Fill();
	}

	private void CityCancel_Click(object s, RoutedEventArgs e)
	{
		CityPanel.Visibility = Visibility.Collapsed;
	}

	private async void CitySave_Click(object s, RoutedEventArgs e)
	{
		string text = CityBox.Text.Trim();
		if (text.Length < 2)
		{
			return;
		}
		CityHint.Text = "Ищу город…";
		string text2 = await WeatherService.FindCity(text);
		if (text2 == null)
		{
			CityHint.Text = (WeatherService.GeoOffline ? "Нет связи. Проверьте интернет и попробуйте ещё раз" : "Не нашёл такой город. Попробуйте иначе или допишите область через запятую");
			return;
		}
		if (_mainMode)
		{
			_mainMode = false;
			CityPanel.Visibility = Visibility.Collapsed;
			MakeMain(text2);
			return;
		}
		if (text2 == Hub.Weather.City)
		{
			CityPanel.Visibility = Visibility.Collapsed;
			Select(null);
			return;
		}
		if (!Settings.Current.WeatherCities.Contains(text2))
		{
			Settings.Current.WeatherCities.Add(text2);
			Settings.Save();
		}
		CityPanel.Visibility = Visibility.Collapsed;
		Select(text2);
	}

	private void CityBox_KeyDown(object s, KeyEventArgs e)
	{
		if (e.Key == Key.Return)
		{
			CitySave_Click(s, e);
		}
		else if (e.Key == Key.Escape)
		{
			CityPanel.Visibility = Visibility.Collapsed;
		}
	}
}
