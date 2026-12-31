using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class WeatherService
{
	private static readonly HttpClient Http = CreateHttp();

	private bool _moved;

	public double Temp;

	public double Feels;

	public double Humidity;

	public double Wind;

	public double WindDir;

	public double PressureMm;

	public double Precip;

	public double UvMax;

	public int Code;

	public bool IsDay = true;

	public DateTime Sunrise;

	public DateTime Sunset;

	public DateTime UpdatedAt;

	private double _lat;

	private double _lon;

	private string _locKey;

	private DateTime _locAt;

	private readonly DispatcherTimer _timer;

	private readonly string _query;

	private bool _resolved;

	private int _tries;

	private DispatcherTimer _again;

	public bool HasData { get; private set; }

	public bool Failed { get; private set; }

	public string City { get; private set; } = "";


	public WeatherKind Kind { get; private set; }

	public string Description { get; private set; } = "";


	public List<DayForecast> Days { get; } = new List<DayForecast>();


	public List<HourForecast> Hours { get; } = new List<HourForecast>();


	public static bool GeoOffline { get; private set; }

	public event Action Changed;

	private static HttpClient CreateHttp()
	{
		HttpClient httpClient = new HttpClient();
		httpClient.Timeout = TimeSpan.FromSeconds(12L);
		httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("VisualWinda/1.0");
		return httpClient;
	}

	public WeatherService(string city = null)
	{
		_query = city;
		if (city == null)
		{
			_timer = new DispatcherTimer
			{
				Interval = TimeSpan.FromMinutes(15L)
			};
			_timer.Tick += delegate
			{
				RefreshAsync();
			};
			_timer.Start();
		}
	}

	private static async Task<(string name, string region, double lat, double lon)?> Geo(string query)
	{
		string[] array = query.Split(',', 2);
		string city = array[0].Trim();
		string hint = ((array.Length > 1) ? array[1].Trim() : "");
		string[] langs = ((!Loc.En) ? ((!Loc.Uk) ? new string[2] { "ru", "en" } : new string[3] { "uk", "ru", "en" }) : new string[2] { "en", "ru" });
		string[] array2 = langs;
		foreach (string lang in array2)
		{
			if (!JsonDocument.Parse(await Http.GetStringAsync("https://geocoding-api.open-meteo.com/v1/search?count=10&language=" + lang + "&name=" + Uri.EscapeDataString(city))).RootElement.TryGetProperty("results", out var value) || value.GetArrayLength() == 0)
			{
				continue;
			}
			List<JsonElement> source = value.EnumerateArray().ToList();
			if (hint.Length > 0)
			{
				string word = hint.Split(' ')[0];
				List<JsonElement> list = source.Where((JsonElement e) => Where(e).Contains(word, StringComparison.OrdinalIgnoreCase)).ToList();
				if (list.Count == 0 && lang != langs[^1])
				{
					continue;
				}
				if (list.Count > 0)
				{
					source = list;
				}
			}
			JsonElement e2 = source.OrderByDescending((JsonElement e) => string.Equals(Str(e, "name"), city, StringComparison.OrdinalIgnoreCase)).ThenByDescending(People).First();
			return (Str(e2, "name"), Str(e2, "admin1"), e2.GetProperty("latitude").GetDouble(), e2.GetProperty("longitude").GetDouble());
		}
		return null;
		static long People(JsonElement e)
		{
			if (!e.TryGetProperty("population", out var value2) || !value2.TryGetInt64(out var value3))
			{
				return 0L;
			}
			return value3;
		}
		static string Str(JsonElement e, string k)
		{
			if (!e.TryGetProperty(k, out var value4) || value4.ValueKind != JsonValueKind.String)
			{
				return "";
			}
			return value4.GetString();
		}
		static string Where(JsonElement e)
		{
			return string.Join(" ", new string[3] { "admin1", "admin2", "country" }.Select((string k) => Str(e, k)));
		}
	}

	public static async Task<string> FindCity(string name)
	{
		GeoOffline = false;
		try
		{
			(string, string, double, double)? tuple = await Geo(name);
			if (tuple.HasValue)
			{
				(string, string, double, double) valueOrDefault = tuple.GetValueOrDefault();
				string result;
				if (!name.Contains(',') || valueOrDefault.Item2.Length <= 0)
				{
					(result, _, _, _) = valueOrDefault;
				}
				else
				{
					result = valueOrDefault.Item1 + ", " + valueOrDefault.Item2;
				}
				return result;
			}
		}
		catch (Exception ex)
		{
			GeoOffline = true;
			Log.Write("geo: " + ex.Message);
		}
		return null;
	}

	public async Task RefreshAsync()
	{
		Failed = false;
		try
		{
			if (_query == null)
			{
				string want = (Settings.Current.City ?? "").Trim();
				if (want != _locKey || _lat == 0.0 || (DateTime.Now - _locAt).TotalHours > 3.0)
				{
					double lat0 = _lat;
					double lon0 = _lon;
					if (await ResolveLocation(want))
					{
						_locKey = want;
						_locAt = DateTime.Now;
						if (Math.Abs(_lat - lat0) + Math.Abs(_lon - lon0) > 0.3)
						{
							_moved = true;
						}
					}
					else if (_lat == 0.0 || want != _locKey)
					{
						Failed = true;
						RetrySoon();
						return;
					}
				}
			}
			else if (!_resolved)
			{
				(string, string, double, double)? tuple = await Geo(_query);
				if (!tuple.HasValue)
				{
					Failed = true;
					return;
				}
				(string, string, double, double) valueOrDefault = tuple.GetValueOrDefault();
				_lat = valueOrDefault.Item3;
				_lon = valueOrDefault.Item4;
				City = valueOrDefault.Item1;
				_resolved = true;
			}
			CultureInfo inv = CultureInfo.InvariantCulture;
			string requestUri = "https://api.open-meteo.com/v1/forecast?latitude=" + _lat.ToString(inv) + "&longitude=" + _lon.ToString(inv) + "&current=temperature_2m,apparent_temperature,relative_humidity_2m,weather_code,wind_speed_10m,wind_direction_10m,surface_pressure,precipitation,is_day&hourly=temperature_2m,weather_code&daily=weather_code,temperature_2m_max,temperature_2m_min,sunrise,sunset,uv_index_max,precipitation_sum&wind_speed_unit=ms&timezone=auto&forecast_days=7";
			JsonElement rootElement = JsonDocument.Parse(await Http.GetStringAsync(requestUri)).RootElement;
			JsonElement property = rootElement.GetProperty("current");
			Temp = property.GetProperty("temperature_2m").GetDouble();
			Feels = property.GetProperty("apparent_temperature").GetDouble();
			Humidity = property.GetProperty("relative_humidity_2m").GetDouble();
			Code = property.GetProperty("weather_code").GetInt32();
			Wind = property.GetProperty("wind_speed_10m").GetDouble();
			WindDir = property.GetProperty("wind_direction_10m").GetDouble();
			PressureMm = property.GetProperty("surface_pressure").GetDouble() * 0.750062;
			Precip = property.GetProperty("precipitation").GetDouble();
			IsDay = property.GetProperty("is_day").GetInt32() == 1;
			Kind = KindFor(Code, IsDay);
			Description = Describe(Code);
			JsonElement property2 = rootElement.GetProperty("daily");
			Days.Clear();
			JsonElement property3 = property2.GetProperty("time");
			for (int i = 0; i < property3.GetArrayLength(); i++)
			{
				Days.Add(new DayForecast
				{
					Date = DateTime.Parse(property3[i].GetString(), inv),
					Kind = KindFor(property2.GetProperty("weather_code")[i].GetInt32(), day: true),
					Max = property2.GetProperty("temperature_2m_max")[i].GetDouble(),
					Min = property2.GetProperty("temperature_2m_min")[i].GetDouble()
				});
			}
			UvMax = property2.GetProperty("uv_index_max")[0].GetDouble();
			Sunrise = DateTime.Parse(property2.GetProperty("sunrise")[0].GetString(), inv);
			Sunset = DateTime.Parse(property2.GetProperty("sunset")[0].GetString(), inv);
			Hours.Clear();
			JsonElement property4 = rootElement.GetProperty("hourly");
			JsonElement property5 = property4.GetProperty("time");
			JsonElement value;
			DateTime dateTime = (rootElement.TryGetProperty("utc_offset_seconds", out value) ? DateTime.UtcNow.AddSeconds(value.GetInt32()) : DateTime.Now);
			for (int j = 0; j < property5.GetArrayLength(); j++)
			{
				if (Hours.Count >= 24)
				{
					break;
				}
				DateTime dateTime2 = DateTime.Parse(property5[j].GetString(), inv);
				if (!(dateTime2 < dateTime.AddMinutes(-30.0)))
				{
					bool day = dateTime2.TimeOfDay > Sunrise.TimeOfDay && dateTime2.TimeOfDay < Sunset.TimeOfDay;
					Hours.Add(new HourForecast
					{
						Time = dateTime2,
						Temp = property4.GetProperty("temperature_2m")[j].GetDouble(),
						Kind = KindFor(property4.GetProperty("weather_code")[j].GetInt32(), day)
					});
				}
			}
			UpdatedAt = DateTime.Now;
			HasData = true;
			_moved = false;
			Failed = false;
			_tries = 0;
			this.Changed?.Invoke();
		}
		catch (Exception ex)
		{
			Log.Write("weather: " + ex.Message);
			Failed = true;
			if (_moved && HasData)
			{
				HasData = false;
				this.Changed?.Invoke();
			}
			RetrySoon();
		}
	}

	private void RetrySoon()
	{
		if (_query != null)
		{
			return;
		}
		if (_again == null)
		{
			_again = new DispatcherTimer();
			_again.Tick += delegate
			{
				_again.Stop();
				RefreshAsync();
			};
		}
		_again.Stop();
		_again.Interval = TimeSpan.FromSeconds(Math.Min(20 * (1 << Math.Min(_tries++, 5)), 600));
		_again.Start();
	}

	private async Task<bool> ResolveLocation(string city)
	{
		_ = CultureInfo.InvariantCulture;
		try
		{
			if (!string.IsNullOrEmpty(city))
			{
				(string, string, double, double)? tuple = await Geo(city);
				if (tuple.HasValue)
				{
					(string, string, double, double) valueOrDefault = tuple.GetValueOrDefault();
					_lat = valueOrDefault.Item3;
					_lon = valueOrDefault.Item4;
					(City, _, _, _) = valueOrDefault;
					return true;
				}
			}
			JsonElement ip = JsonDocument.Parse(await Http.GetStringAsync("https://ipwho.is/?lang=" + (Loc.Translated ? "en" : "ru"))).RootElement;
			if (ip.TryGetProperty("success", out var value) && value.GetBoolean())
			{
				JsonElement value2;
				double lat = (ip.TryGetProperty("latitude", out value2) ? value2.GetDouble() : 0.0);
				JsonElement value3;
				double lon = (ip.TryGetProperty("longitude", out value3) ? value3.GetDouble() : 0.0);
				JsonElement value4;
				string icity = (ip.TryGetProperty("city", out value4) ? value4.GetString() : null);
				bool flag = Loc.Uk && lat != 0.0;
				string text = default(string);
				if (flag)
				{
					text = await ReverseCity(lat, lon);
					flag = text != null;
				}
				if (flag)
				{
					icity = text;
				}
				bool flag2 = false;
				if (ip.TryGetProperty("timezone", out var value5) && value5.TryGetProperty("offset", out var value6))
				{
					flag2 = Math.Abs((double)value6.GetInt32() - TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow).TotalSeconds) >= 3600.0;
				}
				Settings current = Settings.Current;
				if (!flag2)
				{
					current.AutoCity = icity;
					current.AutoLat = lat;
					current.AutoLon = lon;
					Settings.SaveQuiet();
				}
				else if (!string.IsNullOrEmpty(current.AutoCity))
				{
					lat = current.AutoLat;
					lon = current.AutoLon;
					icity = current.AutoCity;
				}
				else if (!current.VpnCityHintShown)
				{
					current.VpnCityHintShown = true;
					Settings.SaveQuiet();
					Application.Current?.Dispatcher.BeginInvoke((Action)delegate
					{
						Hub.Island?.ShowActivity("\ue753", "#0A84FF", "Погода: впишите свой город", "Включён VPN, город по интернету может быть не ваш", delegate
						{
							Hub.Island.OpenSettings("city");
						}, 8.0, force: true);
					});
				}
				_lat = lat;
				_lon = lon;
				City = icity;
				return true;
			}
		}
		catch (Exception ex)
		{
			Log.Write("geo: " + ex.Message);
			if (!string.IsNullOrEmpty(city))
			{
				return false;
			}
		}
		try
		{
			JsonElement rootElement = JsonDocument.Parse(await Http.GetStringAsync("https://api.bigdatacloud.net/data/reverse-geocode-client?localityLanguage=" + Loc.Lang)).RootElement;
			string text2 = null;
			string[] array = new string[3] { "city", "locality", "principalSubdivision" };
			foreach (string propertyName in array)
			{
				if (text2 == null && rootElement.TryGetProperty(propertyName, out var value7))
				{
					string @string = value7.GetString();
					if (@string != null && @string.Length > 0)
					{
						text2 = @string;
					}
				}
			}
			if (text2 != null && rootElement.TryGetProperty("latitude", out var value8) && rootElement.TryGetProperty("longitude", out var value9) && string.IsNullOrEmpty(Settings.Current.AutoCity))
			{
				_lat = value8.GetDouble();
				_lon = value9.GetDouble();
				City = text2;
				return true;
			}
		}
		catch (Exception ex2)
		{
			Log.Write("geo 2: " + ex2.Message);
		}
		Settings current2 = Settings.Current;
		if (string.IsNullOrEmpty(current2.AutoCity) || current2.AutoLat == 0.0)
		{
			return false;
		}
		_lat = current2.AutoLat;
		_lon = current2.AutoLon;
		City = current2.AutoCity;
		return true;
	}

	private static async Task<string> ReverseCity(double lat, double lon)
	{
		try
		{
			CultureInfo invariantCulture = CultureInfo.InvariantCulture;
			JsonElement rootElement = JsonDocument.Parse(await Http.GetStringAsync($"https://api.bigdatacloud.net/data/reverse-geocode-client?latitude={lat.ToString(invariantCulture)}&longitude={lon.ToString(invariantCulture)}&localityLanguage={Loc.Lang}")).RootElement;
			string[] array = new string[3] { "city", "locality", "principalSubdivision" };
			foreach (string propertyName in array)
			{
				if (rootElement.TryGetProperty(propertyName, out var value))
				{
					string @string = value.GetString();
					if (@string != null && @string.Length > 0)
					{
						return @string;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("geo name: " + ex.Message);
		}
		return null;
	}

	public static WeatherKind KindFor(int code, bool day)
	{
		switch (code)
		{
		case 0:
			if (!day)
			{
				return WeatherKind.Moon;
			}
			return WeatherKind.Sun;
		case 1:
		case 2:
			if (!day)
			{
				return WeatherKind.PartlyCloudyNight;
			}
			return WeatherKind.PartlyCloudy;
		case 3:
			return WeatherKind.Cloud;
		case 45:
		case 48:
			return WeatherKind.Fog;
		case 51:
		case 52:
		case 53:
		case 54:
		case 55:
		case 56:
		case 57:
			return WeatherKind.Drizzle;
		default:
			if ((code >= 61 && code <= 67) || (code >= 80 && code <= 82))
			{
				return WeatherKind.Rain;
			}
			if ((code >= 71 && code <= 77) || code == 85 || code == 86)
			{
				return WeatherKind.Snow;
			}
			if (code >= 95)
			{
				return WeatherKind.Storm;
			}
			return WeatherKind.Cloud;
		}
	}

	public static string Describe(int code)
	{
		if (code <= 75)
		{
			if (code <= 65)
			{
				if (code <= 57)
				{
					if (code >= 51)
					{
						return "Морось";
					}
					switch (code)
					{
					case 0:
						return "Ясно";
					case 1:
						return "Почти ясно";
					case 2:
						return "Переменная облачность";
					case 3:
						return "Пасмурно";
					case 45:
					case 48:
						return "Туман";
					}
				}
				else if (code >= 61)
				{
					return "Дождь";
				}
			}
			else
			{
				if (code >= 71)
				{
					return "Снег";
				}
				if ((uint)(code - 66) <= 1u)
				{
					return "Ледяной дождь";
				}
			}
		}
		else if (code <= 82)
		{
			if (code >= 80)
			{
				return "Ливень";
			}
			if (code == 77)
			{
				return "Снежные зёрна";
			}
		}
		else
		{
			if (code >= 95)
			{
				return "Гроза";
			}
			if ((uint)(code - 85) <= 1u)
			{
				return "Снегопад";
			}
		}
		return "Облачно";
	}

	public static string Deg(double t)
	{
		return Math.Round(t).ToString("0", CultureInfo.InvariantCulture).Replace("-0", "0") + "°";
	}
}
