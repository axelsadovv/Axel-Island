using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace AxelIsland;

public sealed class FaceitWidget : WidgetView
{
	private sealed class Data
	{
		public string Nick { get; set; } = "";


		public string Id { get; set; }

		public int Elo { get; set; }

		public int Level { get; set; }

		public string Avatar { get; set; }

		public string[] Last { get; set; }

		public double Kd { get; set; }

		public int Matches { get; set; }

		public int Wins { get; set; }

		public DateTime At { get; set; }
	}

	private sealed class LevelRing : FrameworkElement
	{
		private Color _color = Colors.Orange;

		private double _value;

		public Color Color
		{
			get
			{
				return _color;
			}
			set
			{
				_color = value;
				InvalidateVisual();
			}
		}

		public double Value
		{
			get
			{
				return _value;
			}
			set
			{
				_value = value;
				InvalidateVisual();
			}
		}

		protected override void OnRender(DrawingContext dc)
		{
			double actualWidth = base.ActualWidth;
			double actualHeight = base.ActualHeight;
			double num = 5.0;
			Point center = new Point(actualWidth / 2.0, actualHeight / 2.0);
			double num2 = Math.Min(actualWidth, actualHeight) / 2.0 - num / 2.0;
			dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromArgb(46, 128, 128, 128)), num), center, num2, num2);
			double num3 = Math.Clamp(_value, 0.0, 1.0);
			Pen pen = new Pen(new SolidColorBrush(_color), num)
			{
				StartLineCap = PenLineCap.Round,
				EndLineCap = PenLineCap.Round
			};
			if (num3 >= 0.999)
			{
				dc.DrawEllipse(null, pen, center, num2, num2);
				return;
			}
			double num4 = -Math.PI / 2.0;
			double num5 = (-90.0 + 360.0 * num3) * Math.PI / 180.0;
			Point startPoint = new Point(center.X + num2 * Math.Cos(num4), center.Y + num2 * Math.Sin(num4));
			Point point = new Point(center.X + num2 * Math.Cos(num5), center.Y + num2 * Math.Sin(num5));
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				streamGeometryContext.BeginFigure(startPoint, isFilled: false, isClosed: false);
				streamGeometryContext.ArcTo(point, new Size(num2, num2), 0.0, num3 > 0.5, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
			}
			streamGeometry.Freeze();
			dc.DrawGeometry(null, pen, streamGeometry);
		}
	}

	private const string Orange = "#FF5500";

	private static readonly int[] From = new int[11]
	{
		0, 100, 501, 751, 901, 1051, 1201, 1351, 1531, 1751,
		2001
	};

	private static readonly HttpClient Http = MakeHttp();

	private Data _d = new Data();

	private bool _preview;

	private bool _busy;

	private bool _saving;

	private bool _lightShown;

	private DateTime _tried;

	private string _lastLogged;

	private int _n;

	private string _error;

	private string _avatarShown;

	private readonly StackPanel _view;

	private readonly StackPanel _edit;

	private readonly StackPanel _empty;

	private readonly TextBlock _nick;

	private readonly TextBlock _status;

	private readonly TextBlock _elo;

	private readonly TextBlock _toNext;

	private readonly TextBlock _kd;

	private readonly TextBlock _wr;

	private readonly TextBlock _lvlNum;

	private readonly LevelRing _ring = new LevelRing
	{
		Width = 58.0,
		Height = 58.0
	};

	private readonly Border _avatar;

	private readonly ImageBrush _avatarBrush = new ImageBrush
	{
		Stretch = Stretch.UniformToFill
	};

	private readonly StackPanel _dots = new StackPanel
	{
		Orientation = Orientation.Horizontal,
		VerticalAlignment = VerticalAlignment.Center
	};

	private readonly TextBox _box;

	private readonly Grid _bottom;

	private readonly TextBlock _hint;

	private static HttpClient MakeHttp()
	{
		HttpClient httpClient = new HttpClient();
		httpClient.Timeout = TimeSpan.FromSeconds(15L);
		httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("AxelIsland/" + ProductVersion.Current);
		httpClient.DefaultRequestHeaders.Accept.ParseAdd("application/json");
		return httpClient;
	}

	public FaceitWidget()
		: base(340.0, 180.0)
	{
		Grid grid = new Grid();
		_view = new StackPanel();
		Grid grid2 = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = GridLength.Auto
				},
				new ColumnDefinition(),
				new ColumnDefinition
				{
					Width = GridLength.Auto
				}
			}
		};
		TextBlock textBlock = Txt("FACEIT", 11.0, "FgFaintBrush", FontWeights.Bold);
		textBlock.Foreground = new SolidColorBrush(ThemeManager.C("#FF5500"));
		grid2.Children.Add(textBlock);
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		_avatar = new Border
		{
			Width = 16.0,
			Height = 16.0,
			CornerRadius = new CornerRadius(8.0),
			Background = _avatarBrush,
			Margin = new Thickness(0.0, 0.0, 5.0, 0.0),
			Visibility = Visibility.Collapsed
		};
		stackPanel.Children.Add(_avatar);
		_nick = Txt("", 12.0, "FgDimBrush", FontWeights.SemiBold);
		stackPanel.Children.Add(_nick);
		Grid.SetColumn(stackPanel, 1);
		grid2.Children.Add(stackPanel);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		_status = Txt("", 10.5, "FgFaintBrush");
		stackPanel2.Children.Add(_status);
		Button button = IconButton("\ue70f", Edit, 22.0, 10.0);
		button.Margin = new Thickness(4.0, -6.0, -6.0, -6.0);
		button.Opacity = 0.7;
		button.ToolTip = Loc.T("Сменить ник");
		stackPanel2.Children.Add(button);
		Grid.SetColumn(stackPanel2, 2);
		grid2.Children.Add(stackPanel2);
		_view.Children.Add(grid2);
		Grid grid3 = new Grid
		{
			Margin = new Thickness(0.0, 10.0, 0.0, 0.0)
		};
		grid3.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid3.ColumnDefinitions.Add(new ColumnDefinition());
		Grid grid4 = new Grid
		{
			Children = { (UIElement)_ring }
		};
		_lvlNum = Big("", 22.0);
		_lvlNum.HorizontalAlignment = HorizontalAlignment.Center;
		grid4.Children.Add(_lvlNum);
		grid3.Children.Add(grid4);
		StackPanel stackPanel3 = new StackPanel
		{
			Margin = new Thickness(14.0, 0.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		StackPanel stackPanel4 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		_elo = Big("—", 38.0);
		stackPanel4.Children.Add(_elo);
		TextBlock textBlock2 = Txt("ELO", 13.0, "FgDimBrush", FontWeights.SemiBold);
		textBlock2.VerticalAlignment = VerticalAlignment.Bottom;
		textBlock2.Margin = new Thickness(7.0, 0.0, 0.0, 8.0);
		stackPanel4.Children.Add(textBlock2);
		stackPanel3.Children.Add(stackPanel4);
		_toNext = Txt("", 11.5, "FgFaintBrush");
		stackPanel3.Children.Add(_toNext);
		Grid.SetColumn(stackPanel3, 1);
		grid3.Children.Add(stackPanel3);
		_view.Children.Add(grid3);
		Grid obj = new Grid
		{
			Margin = new Thickness(0.0, 14.0, 0.0, 0.0)
		};
		Grid grid5 = obj;
		_bottom = obj;
		Grid grid6 = grid5;
		grid6.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid6.ColumnDefinitions.Add(new ColumnDefinition());
		grid6.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid6.Children.Add(_dots);
		StackPanel stackPanel5 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right
		};
		_kd = Txt("", 12.0, "FgBrush", FontWeights.SemiBold);
		_wr = Txt("", 12.0, "FgBrush", FontWeights.SemiBold);
		stackPanel5.Children.Add(Txt("K/D ", 12.0, "FgFaintBrush"));
		stackPanel5.Children.Add(_kd);
		stackPanel5.Children.Add(new Border
		{
			Width = 12.0
		});
		stackPanel5.Children.Add(Txt(Loc.T("Победы") + " ", 12.0, "FgFaintBrush"));
		stackPanel5.Children.Add(_wr);
		Grid.SetColumn(stackPanel5, 2);
		grid6.Children.Add(stackPanel5);
		_view.Children.Add(grid6);
		grid.Children.Add(_view);
		_empty = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center,
			Visibility = Visibility.Collapsed
		};
		TextBlock textBlock3 = Txt("FACEIT", 12.0, "FgFaintBrush", FontWeights.Bold);
		textBlock3.Foreground = new SolidColorBrush(ThemeManager.C("#FF5500"));
		_empty.Children.Add(textBlock3);
		TextBlock textBlock4 = Txt("Ваше Эло и уровень прямо на столе", 15.0, "FgBrush", FontWeights.SemiBold);
		textBlock4.Margin = new Thickness(0.0, 8.0, 0.0, 2.0);
		_empty.Children.Add(textBlock4);
		_empty.Children.Add(Txt("Нужен только ник на FACEIT", 12.0, "FgDimBrush"));
		Button button2 = Chip("Вписать ник", Edit);
		button2.Margin = new Thickness(0.0, 12.0, 0.0, 0.0);
		button2.HorizontalAlignment = HorizontalAlignment.Left;
		_empty.Children.Add(button2);
		grid.Children.Add(_empty);
		_edit = new StackPanel
		{
			Visibility = Visibility.Collapsed
		};
		_edit.Children.Add(Txt("НИК НА FACEIT", 11.0, "FgFaintBrush", FontWeights.SemiBold));
		_box = new TextBox
		{
			Tag = "Например, s1mple",
			Margin = new Thickness(0.0, 8.0, 0.0, 0.0)
		};
		_box.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Return)
			{
				e.Handled = true;
				Save();
			}
			else if (e.Key == Key.Escape)
			{
				e.Handled = true;
				Back();
			}
		};
		_edit.Children.Add(_box);
		_hint = Txt("Большие и маленькие буквы как в профиле", 11.0, "FgFaintBrush");
		_hint.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
		_hint.TextWrapping = TextWrapping.Wrap;
		_edit.Children.Add(_hint);
		StackPanel stackPanel6 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 10.0, 0.0, 0.0)
		};
		stackPanel6.Children.Add(Chip("Сохранить", Save));
		stackPanel6.Children.Add(Chip("Отмена", Back));
		_edit.Children.Add(stackPanel6);
		grid.Children.Add(_edit);
		Child = grid;
	}

	public override void Attached()
	{
		_d = LoadData(new Data());
		Show();
		if (!string.IsNullOrEmpty(_d.Nick))
		{
			Refresh();
		}
	}

	public override void PreviewMode()
	{
		_preview = true;
		_d = new Data
		{
			Nick = "Visual",
			Elo = 1689,
			Level = 8,
			At = DateTime.Now
		};
		Show();
		_status.Text = "";
	}

	public override void FillMenu(ContextMenu menu)
	{
		MenuItem menuItem = new MenuItem
		{
			Header = Loc.T("Сменить ник…")
		};
		menuItem.Click += delegate
		{
			Edit();
		};
		menu.Items.Add(menuItem);
		if (string.IsNullOrEmpty(_d.Nick))
		{
			return;
		}
		MenuItem menuItem2 = new MenuItem
		{
			Header = Loc.T("Открыть профиль на FACEIT")
		};
		string lang = (Loc.Translated ? "en" : "ru");
		menuItem2.Click += delegate
		{
			try
			{
				Process.Start(new ProcessStartInfo("https://www.faceit.com/" + lang + "/players/" + Uri.EscapeDataString(_d.Nick))
				{
					UseShellExecute = true
				});
			}
			catch
			{
			}
		};
		menu.Items.Add(menuItem2);
	}

	public override void Tick()
	{
		if (_preview || string.IsNullOrEmpty(_d.Nick) || _edit.Visibility == Visibility.Visible)
		{
			return;
		}
		if (++_n % 15 == 0)
		{
			if (_lightShown != ThemeManager.IsLight)
			{
				Show();
			}
			else
			{
				ShowStatus();
			}
		}
		if ((DateTime.Now - _d.At).TotalMinutes >= 5.0 && (DateTime.Now - _tried).TotalMinutes >= 5.0)
		{
			Refresh();
		}
	}

	private void Edit()
	{
		if (!_preview)
		{
			_box.Text = _d.Nick ?? "";
			_hint.Text = Loc.T("Большие и маленькие буквы как в профиле");
			_hint.SetResourceReference(TextBlock.ForegroundProperty, "FgFaintBrush");
			_view.Visibility = Visibility.Collapsed;
			_empty.Visibility = Visibility.Collapsed;
			_edit.Visibility = Visibility.Visible;
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				_box.Focus();
				_box.SelectAll();
			}, DispatcherPriority.Input);
		}
	}

	private void Back()
	{
		_edit.Visibility = Visibility.Collapsed;
		Show();
	}

	private async void Save()
	{
		if (_saving)
		{
			return;
		}
		string text = NickFrom(_box.Text);
		if (text.Length == 0)
		{
			Back();
			return;
		}
		if (text == _d.Nick && _d.Id != null)
		{
			Back();
			return;
		}
		_saving = true;
		try
		{
			_hint.Text = Loc.T("Ищу…");
			_hint.SetResourceReference(TextBlock.ForegroundProperty, "FgFaintBrush");
			Data data = await Fetch(text);
			if (data == null)
			{
				_hint.Text = _error ?? Loc.T("Не нашёл такой ник. Проверьте большие и маленькие буквы");
				_hint.Foreground = new SolidColorBrush(ThemeManager.C("#FF6B6B"));
				return;
			}
			_d = data;
			_tried = DateTime.Now;
			_avatarShown = null;
			SaveData(_d);
			Back();
		}
		finally
		{
			_saving = false;
		}
	}

	private static string NickFrom(string text)
	{
		string text2 = (text ?? "").Trim().TrimStart('@');
		if (!text2.Contains('/'))
		{
			return text2;
		}
		int num = text2.IndexOfAny(new char[2] { '?', '#' });
		if (num >= 0)
		{
			text2 = text2.Substring(0, num);
		}
		string[] array = text2.Split('/', StringSplitOptions.RemoveEmptyEntries);
		int num2 = Array.FindIndex(array, (string x) => x.Equals("players", StringComparison.OrdinalIgnoreCase));
		string text3 = ((num2 >= 0 && num2 + 1 < array.Length) ? array[num2 + 1] : (array.LastOrDefault() ?? ""));
		try
		{
			text3 = Uri.UnescapeDataString(text3);
		}
		catch
		{
		}
		return text3.Trim();
	}

	private async void Refresh()
	{
		if (_busy || string.IsNullOrEmpty(_d.Nick))
		{
			return;
		}
		_busy = true;
		_tried = DateTime.Now;
		try
		{
			string nick = _d.Nick;
			Data data = await Fetch(nick);
			if (data != null && _d.Nick == nick)
			{
				_d = data;
				SaveData(_d);
			}
			Show();
		}
		finally
		{
			_busy = false;
		}
	}

	private async Task<Data> Fetch(string nick)
	{
		_error = null;
		try
		{
			using HttpResponseMessage r = await Http.GetAsync("https://www.faceit.com/api/users/v1/nicknames/" + Uri.EscapeDataString(nick));
			if (r.StatusCode == HttpStatusCode.NotFound)
			{
				_error = Loc.T("Не нашёл такой ник. Проверьте большие и маленькие буквы");
				return null;
			}
			if (!r.IsSuccessStatusCode)
			{
				_error = Loc.T("FACEIT не ответил, попробую позже");
				return null;
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
			JsonElement property = jsonDocument.RootElement.GetProperty("payload");
			JsonElement value;
			JsonElement value2;
			Data data = new Data
			{
				Nick = (property.TryGetProperty("nickname", out value) ? value.GetString() : nick),
				Id = property.GetProperty("id").GetString(),
				Avatar = (property.TryGetProperty("avatar", out value2) ? value2.GetString() : null),
				At = DateTime.Now
			};
			if (property.TryGetProperty("games", out var value3) && value3.TryGetProperty("cs2", out var value4))
			{
				if (value4.TryGetProperty("faceit_elo", out var value5) && value5.ValueKind == JsonValueKind.Number)
				{
					data.Elo = value5.GetInt32();
				}
				if (value4.TryGetProperty("skill_level", out var value6) && value6.ValueKind == JsonValueKind.Number)
				{
					data.Level = value6.GetInt32();
				}
				if (data.Level <= 0)
				{
					_error = Loc.T("Уровня в CS2 пока нет: сыграйте калибровочные матчи");
					return null;
				}
				return data;
			}
			_error = Loc.T("У этого ника нет CS2 на FACEIT");
			return null;
		}
		catch (Exception ex)
		{
			if (ex.Message != _lastLogged)
			{
				_lastLogged = ex.Message;
				Log.Write("faceit: " + ex.Message);
			}
			_error = Loc.T("Нет связи с FACEIT");
			return null;
		}
	}

	public static bool DebugShot(Application app, string[] args)
	{
		int num = Array.IndexOf(args, "--faceitshot");
		if (num < 0 || num + 1 >= args.Length)
		{
			return false;
		}
		string dir = args[num + 1];
		string nick = ((num + 2 < args.Length) ? args[num + 2] : null);
		app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
		app.Dispatcher.BeginInvoke((Action)async delegate
		{
			StringBuilder log = new StringBuilder();
			try
			{
				Settings.Load();
				Loc.Init();
				ThemeManager.Apply();
				Color bg2 = Color.FromRgb(58, 86, 128);
				await ShotAny(new WeekdayWidget(), "clock_weekday.png", Color.FromRgb(196, 92, 150));
				WeekdayWidget.DebugDay = "Wednesday";
				await ShotAny(new WeekdayWidget(), "clock_weekday_long.png", Color.FromRgb(70, 110, 90));
				WeekdayWidget.DebugDay = null;
				FaceitWidget faceitWidget = new FaceitWidget();
				faceitWidget.PreviewMode();
				await Shot(faceitWidget, "faceit_demo.png", bg2);
				FaceitWidget faceitWidget2 = new FaceitWidget
				{
					Config = new WidgetConfig
					{
						Type = "faceit"
					}
				};
				faceitWidget2.Attached();
				await Shot(faceitWidget2, "faceit_empty.png", bg2);
				if (nick != null)
				{
					FaceitWidget live = new FaceitWidget
					{
						Config = new WidgetConfig
						{
							Type = "faceit"
						}
					};
					live.Attached();
					Data got = await live.Fetch(nick);
					log.AppendLine((got == null) ? ("ник: " + live._error) : $"ник {got.Nick}: Эло {got.Elo}, уровень {got.Level}, последние [{string.Join(",", got.Last ?? Array.Empty<string>())}], K/D {got.Kd}, матчей {got.Matches}, побед {got.Wins}");
					StringBuilder stringBuilder2;
					if (got != null)
					{
						try
						{
							StringBuilder stringBuilder = log;
							stringBuilder2 = stringBuilder;
							StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(14, 2, stringBuilder);
							handler.AppendLiteral("аватар ");
							handler.AppendFormatted(got.Avatar);
							handler.AppendLiteral(": ");
							handler.AppendFormatted((await Http.GetByteArrayAsync(got.Avatar)).Length);
							handler.AppendLiteral(" байт");
							stringBuilder2.AppendLine(ref handler);
						}
						catch (Exception ex)
						{
							log.AppendLine("аватар: " + ex.Message);
						}
						live._d = got;
						live.Show();
						await Task.Delay(2500);
						await Shot(live, "faceit_live.png", bg2);
					}
					FaceitWidget bad = new FaceitWidget
					{
						Config = new WidgetConfig
						{
							Type = "faceit"
						}
					};
					bad.Attached();
					stringBuilder2 = log;
					stringBuilder2.AppendLine("несуществующий ник: " + ((await bad.Fetch("нет_такого_ника_vw123") == null) ? bad._error : "НАШЁЛСЯ?!"));
				}
			}
			catch (Exception ex2)
			{
				log.AppendLine("ошибка: " + ex2);
			}
			File.WriteAllText(Path.Combine(dir, "faceit.txt"), log.ToString());
			app.Shutdown();
			async Task Shot(FaceitWidget w, string name, Color bg)
			{
				w.Measure(new Size(w.Width, w.Height));
				w.Arrange(new Rect(0.0, 0.0, w.Width, w.Height));
				w.UpdateLayout();
				await Task.Delay(300);
				double num2 = w.Width + 60.0;
				double num3 = w.Height + 60.0;
				DrawingVisual drawingVisual = new DrawingVisual();
				using (DrawingContext drawingContext = drawingVisual.RenderOpen())
				{
					drawingContext.DrawRectangle(new SolidColorBrush(bg), null, new Rect(0.0, 0.0, num2, num3));
					drawingContext.DrawRectangle(new VisualBrush(w), null, new Rect(30.0, 30.0, w.Width, w.Height));
				}
				RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap((int)(num2 * 2.0), (int)(num3 * 2.0), 192.0, 192.0, PixelFormats.Pbgra32);
				renderTargetBitmap.Render(drawingVisual);
				PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder
				{
					Frames = { BitmapFrame.Create(renderTargetBitmap) }
				};
				using FileStream stream = File.Create(Path.Combine(dir, name));
				pngBitmapEncoder.Save(stream);
				log.AppendLine(name + " готово");
			}
			async Task ShotAny(WidgetView w, string name, Color back)
			{
				w.Measure(new Size(w.Width, w.Height));
				w.Arrange(new Rect(0.0, 0.0, w.Width, w.Height));
				w.UpdateLayout();
				await Task.Delay(300);
				double num4 = w.Width + 60.0;
				double num5 = w.Height + 60.0;
				DrawingVisual drawingVisual2 = new DrawingVisual();
				using (DrawingContext drawingContext2 = drawingVisual2.RenderOpen())
				{
					drawingContext2.DrawRectangle(new LinearGradientBrush(back, Color.FromRgb(40, 30, 50), 90.0), null, new Rect(0.0, 0.0, num4, num5));
					drawingContext2.DrawRectangle(new VisualBrush(w), null, new Rect(30.0, 30.0, w.Width, w.Height));
				}
				RenderTargetBitmap renderTargetBitmap2 = new RenderTargetBitmap((int)(num4 * 2.0), (int)(num5 * 2.0), 192.0, 192.0, PixelFormats.Pbgra32);
				renderTargetBitmap2.Render(drawingVisual2);
				PngBitmapEncoder pngBitmapEncoder2 = new PngBitmapEncoder
				{
					Frames = { BitmapFrame.Create(renderTargetBitmap2) }
				};
				using FileStream stream2 = File.Create(Path.Combine(dir, name));
				pngBitmapEncoder2.Save(stream2);
				log.AppendLine(name + " готово");
			}
		});
		return true;
	}

	private static double Num(JsonElement o, string key)
	{
		if (!o.TryGetProperty(key, out var value))
		{
			return 0.0;
		}
		if (value.ValueKind == JsonValueKind.Number)
		{
			return value.GetDouble();
		}
		if (!double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return 0.0;
		}
		return result;
	}

	private void Show()
	{
		if (_edit.Visibility == Visibility.Visible)
		{
			return;
		}
		bool flag = !string.IsNullOrEmpty(_d.Nick) && _d.Level > 0;
		_empty.Visibility = (flag ? Visibility.Collapsed : Visibility.Visible);
		_view.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		if (!flag)
		{
			return;
		}
		_nick.Text = _d.Nick;
		_lightShown = ThemeManager.IsLight;
		Color color = LevelColor(_d.Level);
		_lvlNum.Text = _d.Level.ToString();
		_lvlNum.Foreground = new SolidColorBrush(color);
		_ring.Color = color;
		_ring.Value = Progress(_d.Elo, _d.Level);
		_elo.Text = _d.Elo.ToString("N0", WidgetView.Ru);
		_toNext.Text = ((_d.Level >= 10) ? Loc.T("Максимальный уровень") : string.Format(Loc.T("ещё {0} до {1} уровня"), Math.Max(1, From[_d.Level + 1] - _d.Elo), _d.Level + 1));
		_dots.Children.Clear();
		string[] array = _d.Last ?? Array.Empty<string>();
		foreach (string item in array.TakeLast(5))
		{
			bool flag2 = item == "1";
			Border element = new Border
			{
				Width = 20.0,
				Height = 20.0,
				CornerRadius = new CornerRadius(6.0),
				Margin = new Thickness(0.0, 0.0, 4.0, 0.0),
				Background = new SolidColorBrush(ThemeManager.C(flag2 ? "#30D158" : "#FF453A"))
				{
					Opacity = 0.9
				},
				Child = new TextBlock
				{
					Text = (flag2 ? Loc.T("П") : Loc.T("Н")),
					FontSize = 10.5,
					FontWeight = FontWeights.Bold,
					Foreground = Brushes.White,
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center
				},
				ToolTip = (flag2 ? Loc.T("Победа") : Loc.T("Поражение"))
			};
			_dots.Children.Add(element);
		}
		bool flag3 = array.Length != 0 || _d.Kd > 0.0;
		_bottom.Visibility = ((!flag3) ? Visibility.Collapsed : Visibility.Visible);
		_view.VerticalAlignment = ((!flag3) ? VerticalAlignment.Center : VerticalAlignment.Top);
		_kd.Text = ((_d.Kd > 0.0) ? _d.Kd.ToString("0.00", WidgetView.Ru) : "—");
		_wr.Text = ((_d.Matches > 0) ? (Math.Round(100.0 * (double)_d.Wins / (double)_d.Matches) + "%") : "—");
		ShowAvatar();
		ShowStatus();
	}

	private void ShowStatus()
	{
		if (_preview || _d.At == default(DateTime))
		{
			_status.Text = "";
			return;
		}
		TimeSpan timeSpan = DateTime.Now - _d.At;
		_status.Text = ((timeSpan.TotalMinutes < 15.0) ? "" : ((timeSpan.TotalHours < 24.0) ? string.Format(Loc.T("в {0}"), _d.At.ToString("HH:mm")) : _d.At.ToString("d MMM", Loc.Culture)));
		_status.Margin = new Thickness(0.0, 0.0, 2.0, 0.0);
	}

	private async void ShowAvatar()
	{
		string url = _d.Avatar;
		if (string.IsNullOrEmpty(url))
		{
			_avatar.Visibility = Visibility.Collapsed;
		}
		else
		{
			if (url == _avatarShown)
			{
				return;
			}
			_avatarShown = url;
			try
			{
				byte[] buffer = await Http.GetByteArrayAsync(url);
				if (!(url != _d.Avatar))
				{
					BitmapImage bitmapImage = new BitmapImage();
					bitmapImage.BeginInit();
					bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
					bitmapImage.DecodePixelWidth = 48;
					bitmapImage.StreamSource = new MemoryStream(buffer);
					bitmapImage.EndInit();
					bitmapImage.Freeze();
					_avatarBrush.ImageSource = bitmapImage;
					_avatar.Visibility = Visibility.Visible;
				}
			}
			catch
			{
				_avatar.Visibility = Visibility.Collapsed;
				_avatarShown = null;
			}
		}
	}

	private static Color LevelColor(int lvl)
	{
		return ThemeManager.C((lvl > 1) ? ((lvl <= 3) ? "#1CE400" : ((lvl <= 7) ? "#FFC800" : ((lvl <= 9) ? "#FF6309" : "#FE1F00"))) : (ThemeManager.IsLight ? "#8E8E93" : "#D8D8D8"));
	}

	private static double Progress(int elo, int lvl)
	{
		if (lvl >= 10)
		{
			return 1.0;
		}
		if (lvl < 1)
		{
			return 0.0;
		}
		double num = From[lvl];
		double num2 = From[lvl + 1];
		return Math.Clamp(((double)elo - num) / (num2 - num), 0.04, 1.0);
	}
}
