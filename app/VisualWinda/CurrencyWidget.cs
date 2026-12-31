using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VisualWinda;

public sealed class CurrencyWidget : WidgetView
{
	public sealed class Rates
	{
		public string Day { get; set; }

		public Dictionary<string, double> Now { get; set; } = new Dictionary<string, double>();


		public string PrevDay { get; set; }

		public Dictionary<string, double> Prev { get; set; } = new Dictionary<string, double>();


		public Dictionary<string, double> All { get; set; }

		public Dictionary<string, double> PrevAll { get; set; }
	}

	public sealed record Cur(string Code, string Name, string Sign, string Color, string Coin = null);

	private sealed class Data
	{
		public List<string> Codes { get; set; } = new List<string> { "USD", "EUR", "CNY" };


		public string Base { get; set; } = "RUB";

	}

	public static readonly Cur[] Known = new Cur[39]
	{
		new Cur("USD", "Доллар", "$", "#30D158"),
		new Cur("EUR", "Евро", "€", "#0A84FF"),
		new Cur("CNY", "Юань", "¥", "#FF453A"),
		new Cur("RUB", "Рубль", "₽", "#5E5CE6"),
		new Cur("GBP", "Фунт", "£", "#BF5AF2"),
		new Cur("JPY", "Иена", "¥", "#FF375F"),
		new Cur("CHF", "Франк", "Fr", "#E5484D"),
		new Cur("KZT", "Тенге", "₸", "#00A3C4"),
		new Cur("UAH", "Гривна", "₴", "#E0A800"),
		new Cur("BYN", "Бел. рубль", "Br", "#2F9E44"),
		new Cur("UZS", "Сум", "UZ", "#0FA3B1"),
		new Cur("KGS", "Сом", "KG", "#D9480F"),
		new Cur("TJS", "Сомони", "SM", "#2B8A3E"),
		new Cur("AMD", "Драм", "֏", "#F08C00"),
		new Cur("GEL", "Лари", "₾", "#E03131"),
		new Cur("AZN", "Манат", "₼", "#1C7ED6"),
		new Cur("MDL", "Лей", "L", "#7950F2"),
		new Cur("TRY", "Лира", "₺", "#E8590C"),
		new Cur("AED", "Дирхам", "Dh", "#12B886"),
		new Cur("SAR", "Риял", "SR", "#099268"),
		new Cur("ILS", "Шекель", "₪", "#1971C2"),
		new Cur("EGP", "Егип. фунт", "E£", "#C92A2A"),
		new Cur("PLN", "Злотый", "zł", "#C2255C"),
		new Cur("CZK", "Чеш. крона", "Kč", "#3B5BDB"),
		new Cur("RSD", "Динар", "din", "#5C7CFA"),
		new Cur("KRW", "Вона", "₩", "#4263EB"),
		new Cur("INR", "Рупия", "₹", "#FD7E14"),
		new Cur("THB", "Бат", "฿", "#7048E8"),
		new Cur("VND", "Донг", "₫", "#D6336C"),
		new Cur("IDR", "Индонез. рупия", "Rp", "#F76707"),
		new Cur("MNT", "Тугрик", "₮", "#1098AD"),
		new Cur("CAD", "Кан. доллар", "C$", "#F03E3E"),
		new Cur("AUD", "Австр. доллар", "A$", "#1C7ED6"),
		new Cur("BRL", "Реал", "R$", "#37B24D"),
		new Cur("BTC", "Биткоин", "₿", "#F7931A", "bitcoin"),
		new Cur("ETH", "Эфир", "Ξ", "#627EEA", "ethereum"),
		new Cur("USDT", "Tether", "₮", "#26A17B", "tether"),
		new Cur("TON", "Toncoin", "T", "#0098EA", "the-open-network"),
		new Cur("SOL", "Solana", "S", "#9945FF", "solana")
	};

	private const int MaxShown = 10;

	private static Rates _cache;

	private static DateTime _fetched = DateTime.MinValue;

	private static Task _loading;

	private static readonly HashSet<CurrencyWidget> _live = new HashSet<CurrencyWidget>();

	private Data _d = new Data();

	private bool _preview;

	private readonly StackPanel _rows = new StackPanel
	{
		Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
	};

	private readonly TextBlock _status;

	private readonly StackPanel _view;

	private readonly StackPanel _edit;

	private readonly WrapPanel _pickCodes = new WrapPanel();

	private readonly WrapPanel _pickBase = new WrapPanel();

	private static DateTime _coinsAt;

	private static DateTime _coinsTry;

	private static string FilePath => Path.Combine(Settings.Dir, "rates.json");

	private static Cur Find(string code)
	{
		return Known.FirstOrDefault((Cur c) => c.Code == code);
	}

	private static bool IsCoin(string code)
	{
		return Find(code)?.Coin != null;
	}

	public CurrencyWidget()
		: base(270.0, 170.0)
	{
		Grid grid = new Grid();
		_view = new StackPanel();
		Grid grid2 = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition(),
				new ColumnDefinition
				{
					Width = GridLength.Auto
				},
				new ColumnDefinition
				{
					Width = GridLength.Auto
				}
			},
			Children = { (UIElement)Txt("КУРСЫ ВАЛЮТ", 11.0, "FgFaintBrush", FontWeights.SemiBold) }
		};
		_status = Txt("", 10.5, "FgFaintBrush");
		_status.HorizontalAlignment = HorizontalAlignment.Right;
		Grid.SetColumn(_status, 1);
		grid2.Children.Add(_status);
		Button button = IconButton("\ue70f", Edit, 22.0, 10.0);
		button.Margin = new Thickness(4.0, -6.0, -6.0, -6.0);
		button.Opacity = 0.7;
		button.ToolTip = Loc.T("Выбрать валюты");
		Grid.SetColumn(button, 2);
		grid2.Children.Add(button);
		_view.Children.Add(grid2);
		_view.Children.Add(_rows);
		grid.Children.Add(_view);
		_edit = new StackPanel
		{
			Visibility = Visibility.Collapsed
		};
		Grid grid3 = new Grid
		{
			Children = { (UIElement)Txt("ПОКАЗЫВАТЬ", 11.0, "FgFaintBrush", FontWeights.SemiBold) }
		};
		Button button2 = Chip("Готово", Done);
		button2.FontSize = 11.0;
		button2.Padding = new Thickness(10.0, 2.0, 10.0, 2.0);
		button2.Margin = new Thickness(0.0, -4.0, 0.0, 0.0);
		button2.HorizontalAlignment = HorizontalAlignment.Right;
		grid3.Children.Add(button2);
		_edit.Children.Add(grid3);
		StackPanel stackPanel = new StackPanel();
		_pickCodes.Margin = new Thickness(0.0, 6.0, 0.0, 4.0);
		stackPanel.Children.Add(_pickCodes);
		stackPanel.Children.Add(Txt("СЧИТАТЬ В", 11.0, "FgFaintBrush", FontWeights.SemiBold));
		_pickBase.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
		stackPanel.Children.Add(_pickBase);
		_edit.Children.Add(new ScrollViewer
		{
			Content = stackPanel,
			MaxHeight = 330.0,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
		});
		grid.Children.Add(_edit);
		Child = grid;
	}

	public override void Attached()
	{
		_d = LoadData(new Data());
		Data d = _d;
		if (d.Codes == null)
		{
			List<string> list2 = (d.Codes = new List<string>());
		}
		_d.Codes.RemoveAll((string c) => Find(c) == null);
		if (Find(_d.Base ?? "") == null || IsCoin(_d.Base))
		{
			_d.Base = "RUB";
		}
		_live.Add(this);
		if (_cache == null)
		{
			try
			{
				if (File.Exists(FilePath))
				{
					_cache = JsonSerializer.Deserialize<Rates>(File.ReadAllText(FilePath));
				}
			}
			catch
			{
			}
		}
		if (_cache != null)
		{
			Migrate(_cache);
		}
		Show();
		Refresh(NeedCoins() && !CoinsFresh());
	}

	public override void Detached()
	{
		_live.Remove(this);
	}

	public override void PreviewMode()
	{
		_preview = true;
		if (_cache?.All == null || _cache.All.Count == 0)
		{
			ShowValues(new Dictionary<string, double>
			{
				["USD"] = 1.0,
				["RUB"] = 79.4,
				["EUR"] = 0.8621064060803476,
				["CNY"] = 7.218181818181819
			}, new Dictionary<string, double>
			{
				["USD"] = 1.0,
				["RUB"] = 79.9,
				["EUR"] = 0.8703703703703705,
				["CNY"] = 7.263636363636365
			}, "к вчера");
		}
		else
		{
			Show();
		}
	}

	public override void Tick()
	{
		if (!_preview && (DateTime.Now - _fetched).TotalMinutes > 60.0)
		{
			Refresh(force: false);
		}
	}

	public override void FillMenu(ContextMenu menu)
	{
		MenuItem menuItem = new MenuItem
		{
			Header = Loc.T("Выбрать валюты…")
		};
		menuItem.Click += delegate
		{
			Edit();
		};
		menu.Items.Add(menuItem);
	}

	private static bool NeedCoins()
	{
		return _live.Any((CurrencyWidget w) => w._d.Codes.Any(IsCoin));
	}

	private static bool CoinsFresh()
	{
		return (DateTime.Now - _coinsAt).TotalMinutes < 60.0;
	}

	private void Refresh(bool force)
	{
		if ((!force && (DateTime.Now - _fetched).TotalMinutes < 60.0 && _cache?.All != null) || _loading != null)
		{
			return;
		}
		_loading = Load(NeedCoins()).ContinueWith(delegate
		{
			_loading = null;
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				foreach (CurrencyWidget item in _live.ToList())
				{
					item.Show();
				}
				if (NeedCoins() && !CoinsFresh() && (DateTime.Now - _coinsTry).TotalMinutes > 1.0)
				{
					Refresh(force: true);
				}
			});
		});
	}

	private static void Migrate(Rates r)
	{
		if (r.All == null || r.All.Count == 0)
		{
			r.All = FromRub(r.Now);
		}
		if (r.PrevAll == null || r.PrevAll.Count == 0)
		{
			r.PrevAll = FromRub(r.Prev);
		}
		static Dictionary<string, double> FromRub(Dictionary<string, double> rub)
		{
			if (rub == null || !rub.TryGetValue("USD", out var value) || value <= 0.0)
			{
				return null;
			}
			Dictionary<string, double> dictionary = new Dictionary<string, double>
			{
				["USD"] = 1.0,
				["RUB"] = value
			};
			string[] array = new string[2] { "EUR", "CNY" };
			foreach (string key in array)
			{
				if (rub.TryGetValue(key, out var value2) && value2 > 0.0)
				{
					dictionary[key] = value / value2;
				}
			}
			return dictionary;
		}
	}

	private static async Task Load(bool coins)
	{
		_coinsTry = DateTime.Now;
		try
		{
			using HttpClient http = new HttpClient
			{
				Timeout = TimeSpan.FromSeconds(12L)
			};
			http.DefaultRequestHeaders.UserAgent.ParseAdd("VisualWinda");
			string json = await http.GetStringAsync("https://open.er-api.com/v6/latest/USD");
			Dictionary<string, double> all = new Dictionary<string, double>();
			using (JsonDocument jsonDocument = JsonDocument.Parse(json))
			{
				foreach (JsonProperty item in jsonDocument.RootElement.GetProperty("rates").EnumerateObject())
				{
					if (item.Value.ValueKind == JsonValueKind.Number && item.Value.GetDouble() > 0.0)
					{
						all[item.Name] = item.Value.GetDouble();
					}
				}
			}
			Rates r = _cache ?? new Rates();
			Migrate(r);
			if (r.All != null)
			{
				foreach (Cur item2 in Known.Where((Cur c) => c.Coin != null))
				{
					if (r.All.TryGetValue(item2.Code, out var value))
					{
						all[item2.Code] = value;
					}
				}
			}
			if (coins)
			{
				try
				{
					string text = string.Join(",", from c in Known
						where c.Coin != null
						select c.Coin);
					using JsonDocument jsonDocument2 = JsonDocument.Parse(await http.GetStringAsync("https://api.coingecko.com/api/v3/simple/price?ids=" + text + "&vs_currencies=usd"));
					foreach (Cur item3 in Known.Where((Cur c) => c.Coin != null))
					{
						if (jsonDocument2.RootElement.TryGetProperty(item3.Coin, out var value2) && value2.TryGetProperty("usd", out var value3) && value3.ValueKind == JsonValueKind.Number && value3.GetDouble() > 0.0)
						{
							all[item3.Code] = 1.0 / value3.GetDouble();
						}
					}
					_coinsAt = DateTime.Now;
				}
				catch (Exception ex)
				{
					Log.Write("coins: " + ex.Message);
				}
			}
			string text2 = DateTime.Today.ToString("yyyy-MM-dd");
			if (r.Day != null && r.Day != text2 && r.All != null && r.All.Count > 0)
			{
				r.PrevAll = r.All;
				r.PrevDay = r.Day;
			}
			r.Day = text2;
			r.All = all;
			_cache = r;
			_fetched = DateTime.Now;
			Directory.CreateDirectory(Settings.Dir);
			if (!App.TestMode)
			{
				File.WriteAllText(FilePath, JsonSerializer.Serialize(r));
			}
		}
		catch (Exception ex2)
		{
			Log.Write("rates: " + ex2.Message);
			_fetched = DateTime.Now.AddMinutes(-50.0);
		}
	}

	private void Show()
	{
		if (_edit.Visibility != 0)
		{
			if (_cache?.All == null || _cache.All.Count == 0)
			{
				_rows.Children.Clear();
				_rows.Children.Add(Txt(Loc.T("Загружаю курсы…"), 12.5, "FgDimBrush"));
				_status.Text = "";
			}
			else
			{
				ShowValues(_cache.All, _cache.PrevAll, (_cache.PrevAll != null && _cache.PrevAll.Count > 0) ? "к вчера" : "сегодня");
			}
		}
	}

	private static string Num(double v)
	{
		double num = Math.Abs(v);
		if (num >= 1000000000.0)
		{
			return (v / 1000000000.0).ToString((num >= 100000000000.0) ? "0" : "0.#", WidgetView.Ru) + " " + Loc.T("млрд");
		}
		if (num >= 1000000.0)
		{
			return (v / 1000000.0).ToString((num >= 100000000.0) ? "0" : "0.#", WidgetView.Ru) + " " + Loc.T("млн");
		}
		if (!(num >= 1000.0))
		{
			return v.ToString((num >= 100.0) ? "0.0" : "0.00", WidgetView.Ru);
		}
		return v.ToString("N0", WidgetView.Ru);
	}

	private void ShowValues(Dictionary<string, double> now, Dictionary<string, double> prev, string status)
	{
		_status.Text = Loc.T(status);
		_rows.Children.Clear();
		Cur bas = Find(_d.Base) ?? Find("RUB");
		List<string> list = _d.Codes.Where((string c) => c != bas.Code).Take(10).ToList();
		if (list.Count == 0)
		{
			_rows.Children.Add(Txt(Loc.T("Нажмите карандаш и выберите валюты"), 12.0, "FgDimBrush"));
		}
		now.TryGetValue(bas.Code, out var value);
		foreach (string item in list)
		{
			Cur cur = Find(item);
			Grid grid = new Grid
			{
				Margin = new Thickness(0.0, 5.0, 0.0, 0.0)
			};
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(30.0)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(62.0)
			});
			Border border = new Border
			{
				Width = 22.0,
				Height = 22.0,
				CornerRadius = new CornerRadius(11.0),
				Background = new SolidColorBrush(ThemeManager.C(cur.Color))
			};
			border.Child = new TextBlock
			{
				Text = cur.Sign,
				Foreground = Brushes.White,
				FontSize = ((cur.Sign.Length == 1) ? 12.0 : ((cur.Sign.Length == 2) ? 9.5 : 8.0)),
				FontWeight = FontWeights.Bold,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
			grid.Children.Add(border);
			StackPanel stackPanel = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				VerticalAlignment = VerticalAlignment.Center
			};
			stackPanel.Children.Add(Txt(Loc.T(cur.Name), 13.0, "FgBrush", FontWeights.Medium));
			Grid.SetColumn(stackPanel, 1);
			grid.Children.Add(stackPanel);
			if (value <= 0.0 || !now.TryGetValue(item, out var value2) || value2 <= 0.0)
			{
				TextBlock element = Big("—", 15.0);
				Grid.SetColumn(element, 2);
				grid.Children.Add(element);
				_rows.Children.Add(grid);
				continue;
			}
			double num = value / value2;
			double num2 = 1.0;
			if (num < 0.1)
			{
				while (num * num2 < 1.0 && num2 < 1000000.0)
				{
					num2 *= 10.0;
				}
			}
			if (num2 > 1.0)
			{
				TextBlock textBlock = Txt(Loc.T("за " + num2.ToString("0", WidgetView.Ru)), 10.5, "FgFaintBrush");
				textBlock.Margin = new Thickness(5.0, 1.0, 0.0, 0.0);
				stackPanel.Children.Add(textBlock);
			}
			TextBlock element2 = Big(Num(num * num2) + " " + ((bas.Sign.Length == 1) ? bas.Sign : bas.Code), 15.0);
			Grid.SetColumn(element2, 2);
			grid.Children.Add(element2);
			if (prev != null && prev.TryGetValue(item, out var value3) && value3 > 0.0 && prev.TryGetValue(bas.Code, out var value4) && value4 > 0.0)
			{
				double num3 = value4 / value3;
				double num4 = (num - num3) * num2;
				bool num5 = num4 > 0.0 && num4 / (num3 * num2) > 5E-05;
				bool flag = num4 < 0.0 && (0.0 - num4) / (num3 * num2) > 5E-05;
				double num6 = Math.Abs(num4);
				string text = (num5 ? "▲ " : (flag ? "▼ " : "")) + ((num6 > 0.0 && num6 < 0.01) ? num6.ToString("0.000#", Loc.Culture) : Num(num6));
				TextBlock textBlock2 = Txt(text, 11.0, "FgFaintBrush");
				textBlock2.Foreground = new SolidColorBrush(ThemeManager.C((num4 / (num3 * num2) > 0.0005) ? "#30D158" : ((num4 / (num3 * num2) < -0.0005) ? "#FF453A" : "#8E8E93")));
				textBlock2.HorizontalAlignment = HorizontalAlignment.Right;
				Grid.SetColumn(textBlock2, 3);
				grid.Children.Add(textBlock2);
			}
			_rows.Children.Add(grid);
		}
		base.Height = Math.Max(170, 70 + Math.Max(1, list.Count) * 27);
	}

	private void Edit()
	{
		if (!_preview && base.Config != null)
		{
			_view.Visibility = Visibility.Collapsed;
			_edit.Visibility = Visibility.Visible;
			base.Height = double.NaN;
			BuildPick();
		}
	}

	private void Done()
	{
		_edit.Visibility = Visibility.Collapsed;
		_view.Visibility = Visibility.Visible;
		SaveData(_d);
		Show();
		if (NeedCoins() && !CoinsFresh())
		{
			Refresh(force: true);
		}
	}

	private void BuildPick()
	{
		_pickCodes.Children.Clear();
		_pickBase.Children.Clear();
		Cur[] known = Known;
		foreach (Cur cur in known)
		{
			string code2 = cur.Code;
			bool flag = _d.Codes.Contains(code2);
			Button button = Pill(_pickCodes, Loc.T(cur.Name), flag, cur.Code, delegate
			{
				if (!_d.Codes.Remove(code2))
				{
					_d.Codes.Add(code2);
				}
				SaveData(_d);
				BuildPick();
			});
			if (!flag && _d.Codes.Count >= 10)
			{
				button.IsEnabled = false;
			}
		}
		foreach (Cur item in Known.Where((Cur c) => c.Coin == null))
		{
			string code = item.Code;
			Pill(_pickBase, item.Sign + " " + item.Code, _d.Base == code, Loc.T(item.Name), delegate
			{
				_d.Base = code;
				SaveData(_d);
				BuildPick();
			});
		}
		Button Pill(WrapPanel to, string text, bool on, string tip, Action click)
		{
			Button button2 = Chip(text, click);
			button2.FontSize = 11.5;
			button2.Padding = new Thickness(9.0, 3.0, 9.0, 3.0);
			button2.Margin = new Thickness(0.0, 0.0, 5.0, 5.0);
			button2.ToolTip = tip;
			if (on)
			{
				button2.SetResourceReference(Border.BackgroundProperty, "AccentSoftBrush");
			}
			to.Children.Add(button2);
			return button2;
		}
	}
}
