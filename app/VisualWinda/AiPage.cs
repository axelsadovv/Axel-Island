using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace VisualWinda;

public sealed class AiPage : UserControl, IIslandPage
{
	private sealed record Service(string Id, string Name, string Url, bool Vpn);

	private static readonly Service[] All = new Service[4]
	{
		new Service("deepseek", "DeepSeek", "https://chat.deepseek.com/", Vpn: false),
		new Service("qwen", "Qwen", "https://chat.qwen.ai/", Vpn: false),
		new Service("gemini", "Gemini", "https://gemini.google.com/app", Vpn: true),
		new Service("chatgpt", "ChatGPT", "https://chatgpt.com/", Vpn: true)
	};

	private static readonly string[] LoginHosts = new string[6] { "accounts.google.com", "appleid.apple.com", "login.microsoftonline.com", "login.live.com", "auth.openai.com", "auth0.openai.com" };

	private readonly Grid _stage = new Grid();

	private readonly Border _cover;

	private readonly StackPanel _coverBox = new StackPanel
	{
		VerticalAlignment = VerticalAlignment.Center,
		HorizontalAlignment = HorizontalAlignment.Center,
		MaxWidth = 520.0
	};

	private readonly Dictionary<string, Button> _chips = new Dictionary<string, Button>();

	private readonly DockPanel _bar = new DockPanel
	{
		Margin = new Thickness(0.0, 0.0, 0.0, 10.0),
		LastChildFill = false
	};

	private readonly TextBlock _note = new TextBlock
	{
		VerticalAlignment = VerticalAlignment.Center,
		FontSize = 12.0
	};

	private readonly Border _tip = new Border
	{
		CornerRadius = new CornerRadius(12.0),
		Padding = new Thickness(12.0, 6.0, 12.0, 7.0),
		Margin = new Thickness(0.0, 10.0, 0.0, 0.0),
		HorizontalAlignment = HorizontalAlignment.Center,
		VerticalAlignment = VerticalAlignment.Top,
		IsHitTestVisible = false,
		Opacity = 0.0
	};

	private readonly DispatcherTimer _sleep = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(20L)
	};

	private readonly DispatcherTimer _feed = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(500L)
	};

	private static Task<CoreWebView2Environment> _env;

	private WebView2CompositionControl _web;

	private Window _login;

	private Service _cur;

	private bool _starting;

	private bool _shown;

	private bool _failed;

	private int _gen;

	private DateTime _hiddenAt;

	private string _text;

	private string _image;

	private DateTime _feedUntil;

	private bool _feeding;

	private DateTime _engineRetry;

	private static readonly HttpClient Probe = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(5L)
	};

	public string Title => "ИИ";

	public System.Windows.Size PageSize => new System.Windows.Size(780.0, 590.0);

	public static string DataDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Visual Winda", "ai");

	private static CoreWebView2PreferredColorScheme Scheme
	{
		get
		{
			if (!ThemeManager.IsLight)
			{
				return CoreWebView2PreferredColorScheme.Dark;
			}
			return CoreWebView2PreferredColorScheme.Light;
		}
	}

	public AiPage()
	{
		Grid grid = new Grid
		{
			Margin = new Thickness(16.0, 0.0, 16.0, 16.0)
		};
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid.RowDefinitions.Add(new RowDefinition());
		DockPanel bar = _bar;
		Service[] all = All;
		foreach (Service s in all)
		{
			Button button = Ui.Chip(this, s.Name, delegate
			{
				Pick(s);
			});
			button.Margin = new Thickness(0.0, 0.0, 6.0, 0.0);
			_chips[s.Id] = button;
			bar.Children.Add(button);
		}
		Right(bar, "Открыть в браузере", delegate
		{
			if (_cur != null)
			{
				string text = _web?.CoreWebView2?.Source;
				OpenOutside((text != null && text.Length > 8 && text.StartsWith("https://")) ? text : _cur.Url);
			}
		});
		Right(bar, "Обновить", delegate
		{
			if (_failed || _web?.CoreWebView2 == null)
			{
				Start();
			}
			else
			{
				CloseLogin();
				_web.Reload();
			}
		});
		Right(bar, "Скриншот в чат", AskScreen);
		_note.Style = (Style)FindResource("TDim");
		grid.Children.Add(bar);
		_cover = new Border
		{
			CornerRadius = new CornerRadius(14.0),
			Child = _coverBox,
			Padding = new Thickness(20.0)
		};
		_cover.SetResourceReference(Border.BackgroundProperty, "CardBrush");
		_stage.Children.Add(_cover);
		_tip.Child = _note;
		_tip.SetResourceReference(Border.BackgroundProperty, "IslandBrush");
		Panel.SetZIndex(_tip, 9);
		_stage.Children.Add(_tip);
		_stage.SizeChanged += delegate
		{
			_stage.Clip = new RectangleGeometry(new Rect(_stage.RenderSize), 14.0, 14.0);
		};
		Grid.SetRow(_stage, 1);
		grid.Children.Add(_stage);
		base.Content = grid;
		_sleep.Tick += delegate
		{
			SleepTick();
		};
		_feed.Tick += delegate
		{
			FeedTick();
		};
		ThemeManager.Applied += delegate
		{
			base.Dispatcher.BeginInvoke(new Action(ApplyScheme));
		};
	}

	private Button Right(DockPanel bar, string text, Action run)
	{
		Button button = Ui.Chip(this, text, delegate
		{
			run();
		}, "FgDimBrush");
		button.Margin = new Thickness(6.0, 0.0, 0.0, 0.0);
		DockPanel.SetDock(button, Dock.Right);
		bar.Children.Add(button);
		return button;
	}

	public void OnShown()
	{
		_shown = true;
		_sleep.Stop();
		if ((object)_cur == null)
		{
			_cur = All.FirstOrDefault((Service s) => s.Id == Settings.Current.AiService);
		}
		Mark();
		if (_cur == null)
		{
			ShowWelcome();
		}
		else if (_web != null)
		{
			_web.Visibility = Visibility.Visible;
			Resume();
			FocusWeb();
		}
		else if (!_starting)
		{
			Start();
		}
	}

	public void OnHidden()
	{
		_shown = false;
		_hiddenAt = DateTime.Now;
		_sleep.Start();
	}

	private async void SleepTick()
	{
		if (_shown || _web == null)
		{
			_sleep.Stop();
			return;
		}
		TimeSpan timeSpan = DateTime.Now - _hiddenAt;
		if (timeSpan.TotalMinutes >= 20.0 && _login == null)
		{
			_sleep.Stop();
			Drop();
		}
		else
		{
			if (timeSpan.TotalMinutes < 2.0 || _web.CoreWebView2 == null || _login != null)
			{
				return;
			}
			_web.Visibility = Visibility.Hidden;
			try
			{
				if (!_web.CoreWebView2.IsSuspended)
				{
					await _web.CoreWebView2.TrySuspendAsync();
				}
			}
			catch (Exception ex)
			{
				Log.Write("ai sleep: " + ex.Message);
			}
		}
	}

	private void Resume()
	{
		try
		{
			WebView2CompositionControl web = _web;
			if (web != null && (web.CoreWebView2?.IsSuspended).GetValueOrDefault())
			{
				_web.CoreWebView2.Resume();
			}
		}
		catch (Exception ex)
		{
			Log.Write("ai resume: " + ex.Message);
		}
	}

	private void Pick(Service s)
	{
		if (_cur == s && _web != null && !_failed)
		{
			FocusWeb();
			return;
		}
		_cur = s;
		Settings.Current.AiService = s.Id;
		Settings.Save();
		Mark();
		Start();
	}

	private void Mark()
	{
		foreach (var (text2, button2) in _chips)
		{
			button2.SetResourceReference(Control.BackgroundProperty, (_cur?.Id == text2) ? "CardStrongBrush" : "CardBrush");
		}
		_bar.Visibility = ((_cur == null) ? Visibility.Collapsed : Visibility.Visible);
	}

	private new void Drop()
	{
		_gen++;
		CloseLogin();
		WebView2CompositionControl web = _web;
		_web = null;
		if (web == null)
		{
			return;
		}
		_stage.Children.Remove(web);
		try
		{
			web.Dispose();
		}
		catch (Exception ex)
		{
			Log.Write("ai drop: " + ex.Message);
		}
	}

	private async Task<WebView2CompositionControl> Create()
	{
		if (_env == null || _env.IsFaulted)
		{
			_env = CoreWebView2Environment.CreateAsync(null, DataDir, new CoreWebView2EnvironmentOptions
			{
				Language = (Loc.Uk ? "uk" : (Loc.En ? "en" : "ru"))
			});
		}
		CoreWebView2Environment environment = await _env;
		WebView2CompositionControl w = new WebView2CompositionControl
		{
			DefaultBackgroundColor = (ThemeManager.IsLight ? System.Drawing.Color.White : System.Drawing.Color.FromArgb(255, 24, 24, 27))
		};
		_stage.Children.Add(w);
		try
		{
			await w.EnsureCoreWebView2Async(environment);
		}
		catch
		{
			_stage.Children.Remove(w);
			try
			{
				w.Dispose();
			}
			catch
			{
			}
			throw;
		}
		Lock(w.CoreWebView2);
		w.CoreWebView2.Profile.PreferredColorScheme = Scheme;
		w.CoreWebView2.NewWindowRequested += OnNewWindow;
		return w;
	}

	private static void Lock(CoreWebView2 core)
	{
		CoreWebView2Settings settings = core.Settings;
		settings.AreDevToolsEnabled = false;
		settings.AreHostObjectsAllowed = false;
		settings.IsWebMessageEnabled = false;
		settings.IsStatusBarEnabled = false;
		settings.IsPasswordAutosaveEnabled = false;
	}

	private void ApplyScheme()
	{
		try
		{
			if (_web?.CoreWebView2 != null)
			{
				_web.CoreWebView2.Profile.PreferredColorScheme = Scheme;
			}
		}
		catch
		{
		}
	}

	private async void Start()
	{
		Service s = _cur;
		if (s == null)
		{
			return;
		}
		Drop();
		int gen = _gen;
		_failed = false;
		_starting = true;
		Cover(string.Format(Loc.T("Открываю {0}…"), s.Name), null);
		try
		{
			try
			{
				CoreWebView2Environment.GetAvailableBrowserVersionString();
			}
			catch (WebView2RuntimeNotFoundException)
			{
				ShowNoEngine();
				return;
			}
			WebView2CompositionControl w = await Create();
			if (gen != _gen)
			{
				_stage.Children.Remove(w);
				w.Dispose();
				return;
			}
			_web = w;
			w.Visibility = Visibility.Hidden;
			w.CoreWebView2.NavigationCompleted += delegate(object? o, CoreWebView2NavigationCompletedEventArgs e)
			{
				if (_web == w && (e.IsSuccess || e.WebErrorStatus != CoreWebView2WebErrorStatus.ConnectionAborted || w.Visibility != 0))
				{
					if (!e.IsSuccess && e.HttpStatusCode == 0 && e.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled && e.WebErrorStatus != CoreWebView2WebErrorStatus.ValidAuthenticationCredentialsRequired)
					{
						Log.Write("ai: " + s.Id + " " + e.WebErrorStatus);
						ShowFail(s, e.WebErrorStatus.ToString());
					}
					else if (e.IsSuccess || e.HttpStatusCode != 0)
					{
						ShowWeb();
					}
				}
			};
			w.CoreWebView2.DOMContentLoaded += delegate
			{
				if (_web == w && !_failed && w.CoreWebView2.Source != "about:blank")
				{
					ShowWeb();
				}
			};
			w.CoreWebView2.SourceChanged += delegate
			{
				CheckRejected(w.CoreWebView2.Source);
			};
			w.CoreWebView2.ProcessFailed += delegate(object? o, CoreWebView2ProcessFailedEventArgs e)
			{
				Log.Write("ai process: " + e.ProcessFailedKind);
				if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited)
				{
					_env = null;
				}
				CoreWebView2ProcessFailedKind processFailedKind = e.ProcessFailedKind;
				if ((uint)processFailedKind <= 1u)
				{
					base.Dispatcher.BeginInvoke((Action)delegate
					{
						if (_web == w)
						{
							EngineFail(s);
						}
					});
				}
			};
			w.CoreWebView2.Navigate(s.Url);
		}
		catch (Exception ex2)
		{
			Log.Write(ex2);
			if (gen == _gen)
			{
				_env = null;
				EngineFail(s);
			}
		}
		finally
		{
			_starting = false;
		}
	}

	private void ShowWeb()
	{
		_failed = false;
		_cover.Visibility = Visibility.Collapsed;
		_web.Visibility = Visibility.Visible;
		if (_shown)
		{
			FocusWeb();
		}
	}

	private void FocusWeb()
	{
		Window window = Window.GetWindow(this);
		if (window == null || !window.IsActive)
		{
			return;
		}
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			try
			{
				_web?.Focus();
			}
			catch
			{
			}
		}, DispatcherPriority.Input);
	}

	private async void OnNewWindow(object sender, CoreWebView2NewWindowRequestedEventArgs e)
	{
		e.Handled = true;
		Uri.TryCreate(e.Uri, UriKind.Absolute, out Uri result);
		if ((!(result != null) || (!((ReadOnlySpan<string>)LoginHosts).Contains(result.Host) && (!(result.Host == "github.com") || !result.AbsolutePath.StartsWith("/login")))) && (!(e.Uri == "about:blank") || !e.WindowFeatures.HasSize))
		{
			if (e.IsUserInitiated)
			{
				OpenOutside(e.Uri);
			}
			return;
		}
		CoreWebView2Deferral wait = e.GetDeferral();
		try
		{
			CloseLogin();
			Window island = Window.GetWindow(this);
			WebView2 web = new WebView2();
			Window w = new Window
			{
				Title = "Visual Winda",
				Width = 500.0,
				Height = 660.0,
				Content = web,
				Owner = island,
				ShowInTaskbar = false,
				WindowStartupLocation = WindowStartupLocation.CenterScreen,
				Topmost = true
			};
			_login = w;
			w.Closed += delegate
			{
				if (_login == w)
				{
					_login = null;
				}
				try
				{
					web.Dispose();
				}
				catch
				{
				}
				if (_shown)
				{
					island?.Activate();
					FocusWeb();
				}
			};
			w.Show();
			WebView2 webView = web;
			await webView.EnsureCoreWebView2Async(await _env);
			Lock(web.CoreWebView2);
			web.CoreWebView2.SourceChanged += delegate
			{
				if (Uri.TryCreate(web.CoreWebView2.Source, UriKind.Absolute, out Uri result2))
				{
					w.Title = result2.Host;
				}
				CheckRejected(web.CoreWebView2.Source);
			};
			web.CoreWebView2.WindowCloseRequested += delegate
			{
				base.Dispatcher.BeginInvoke((Action)delegate
				{
					if (_login == w)
					{
						CloseLogin();
					}
				});
			};
			e.NewWindow = web.CoreWebView2;
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			CloseLogin();
		}
		finally
		{
			wait.Complete();
		}
	}

	private void CloseLogin()
	{
		Window login = _login;
		_login = null;
		try
		{
			login?.Close();
		}
		catch (Exception ex)
		{
			Log.Write("ai login close: " + ex.Message);
		}
	}

	private void CheckRejected(string url)
	{
		if (!url.StartsWith("https://accounts.google.com/") || !url.Contains("/rejected"))
		{
			return;
		}
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			if (_web != null)
			{
				Drop();
				_failed = true;
				Cover("Google не пускает вход из программы", "Так Google защищает аккаунты. Можно войти по почте, если сайт это умеет, или открыть чат в обычном браузере.", ("Назад к чату", Start), ("Открыть в браузере", delegate
				{
					OpenOutside(_cur.Url);
				}));
			}
		});
	}

	private static void OpenOutside(string url)
	{
		if (!Uri.TryCreate(url, UriKind.Absolute, out Uri result) || (result.Scheme != "https" && result.Scheme != "http"))
		{
			return;
		}
		try
		{
			Process.Start(new ProcessStartInfo(result.AbsoluteUri)
			{
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			Log.Write("ai link: " + ex.Message);
		}
	}

	private void Cover(string title, string sub, params (string text, Action run)[] buttons)
	{
		_coverBox.Children.Clear();
		_coverBox.MaxWidth = 520.0;
		_coverBox.Children.Add(new TextBlock
		{
			Text = title,
			Style = (Style)FindResource("T"),
			FontSize = 17.0,
			FontWeight = FontWeights.SemiBold,
			TextAlignment = TextAlignment.Center,
			TextWrapping = TextWrapping.Wrap
		});
		if (sub != null)
		{
			_coverBox.Children.Add(new TextBlock
			{
				Text = sub,
				Style = (Style)FindResource("TDim"),
				FontSize = 13.0,
				TextAlignment = TextAlignment.Center,
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(0.0, 8.0, 0.0, 0.0)
			});
		}
		if (buttons.Length != 0)
		{
			StackPanel stackPanel = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				HorizontalAlignment = HorizontalAlignment.Center,
				Margin = new Thickness(0.0, 18.0, 0.0, 0.0)
			};
			for (int i = 0; i < buttons.Length; i++)
			{
				Action run = buttons[i].run;
				Button button = ((i == 0) ? Ui.Primary(this, buttons[i].text, delegate
				{
					run();
				}) : Ui.Chip(this, buttons[i].text, delegate
				{
					run();
				}));
				button.Margin = new Thickness(4.0, 0.0, 4.0, 0.0);
				stackPanel.Children.Add(button);
			}
			_coverBox.Children.Add(stackPanel);
		}
		_cover.Visibility = Visibility.Visible;
	}

	private void ShowWelcome()
	{
		Cover("Какая нейросеть вам ближе?", "Откроется её обычный сайт, войдите там в свой аккаунт. Остров не читает пароль и переписку.");
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 20.0, 0.0, 0.0)
		};
		Service[] all = All;
		foreach (Service s in all)
		{
			StackPanel stackPanel2 = new StackPanel
			{
				Width = 118.0
			};
			stackPanel2.Children.Add(new TextBlock
			{
				Text = s.Name,
				Style = (Style)FindResource("T"),
				FontSize = 15.0,
				FontWeight = FontWeights.SemiBold,
				HorizontalAlignment = HorizontalAlignment.Center
			});
			stackPanel2.Children.Add(new TextBlock
			{
				Text = (Loc.Uk ? "" : (s.Vpn ? "в России нужен VPN" : "работает без VPN")),
				Style = (Style)FindResource("TFaint"),
				FontSize = 11.0,
				Margin = new Thickness(0.0, 4.0, 0.0, 0.0),
				HorizontalAlignment = HorizontalAlignment.Center
			});
			Button button = new Button
			{
				Style = (Style)FindResource("Chip"),
				Content = stackPanel2,
				Height = 72.0,
				Margin = new Thickness(5.0, 0.0, 5.0, 0.0)
			};
			button.Click += delegate
			{
				Pick(s);
			};
			stackPanel.Children.Add(button);
		}
		_coverBox.MaxWidth = 640.0;
		_coverBox.Children.Add(stackPanel);
	}

	private void EngineFail(Service s)
	{
		Drop();
		_failed = true;
		if (!_shown)
		{
			return;
		}
		if ((DateTime.Now - _engineRetry).TotalSeconds > 60.0)
		{
			_engineRetry = DateTime.Now;
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				if (_failed && _cur == s)
				{
					Start();
				}
			}, DispatcherPriority.Background);
		}
		else
		{
			Cover("Не запустился показ сайтов", "Интернет и сайт ни при чём: сбой в компоненте Windows, который показывает сайты в острове (Microsoft WebView2). Перезапустите остров. Если не поможет, перезагрузите компьютер.", ("Повторить", Start), ("Открыть в браузере", delegate
			{
				OpenOutside(s.Url);
			}));
		}
	}

	private void ShowFail(Service s, string code)
	{
		Drop();
		_failed = true;
		Explain(s, _gen, code);
		Cover(string.Format(Loc.T("{0} не открылся"), s.Name), s.Vpn ? "Проверьте интернет. В России для этого сайта нужен VPN." : "Проверьте интернет и попробуйте ещё раз.", ("Повторить", Start));
	}

	private async Task Explain(Service s, int gen, string code)
	{
		try
		{
			using HttpResponseMessage httpResponseMessage = await Probe.GetAsync("http://www.msftconnecttest.com/connecttest.txt");
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				return;
			}
		}
		catch
		{
			return;
		}
		if (gen != _gen || !_failed || _cur != s)
		{
			return;
		}
		string title = string.Format(Loc.T("{0} не открылся"), s.Name);
		if (s.Vpn)
		{
			Cover(title, "Интернет есть, но сайт не пускает. В России ему нужен VPN на весь компьютер: расширение в браузере на остров не действует. DeepSeek работает без VPN.", ("Повторить", Start), ("Открыть DeepSeek", delegate
			{
				Pick(All[0]);
			}));
		}
		else
		{
			Cover(title, Loc.T("Интернет есть, но остров до сайта не достучался. Если в браузере он открывается, там может работать своё VPN-расширение: на остров оно не действует. Если VPN включён на весь компьютер, смените страну или выключите его.") + ((code == "Unknown") ? "" : ("\n" + Loc.T("Причина") + ": " + code)), ("Повторить", Start), ("Открыть в браузере", delegate
			{
				OpenOutside(s.Url);
			}));
		}
	}

	private void ShowNoEngine()
	{
		_failed = true;
		Cover("Не хватает части Windows", "Сайт внутри острова показывает бесплатный компонент Microsoft WebView2. Установите его и нажмите «Повторить».", ("Скачать с сайта Microsoft", delegate
		{
			OpenOutside("https://developer.microsoft.com/microsoft-edge/webview2/");
		}), ("Повторить", Start));
	}

	public async void Ask()
	{
		if (!Pro.Require("Текст и скриншот в чат с ИИ"))
		{
			return;
		}
		string text = await QuickTranslate.Grab("ai", 32);
		if (text != null)
		{
			if (text.Length > 0)
			{
				Put(text, null);
			}
			else
			{
				AskScreen();
			}
		}
	}

	public void AskText(string text)
	{
		if (!string.IsNullOrWhiteSpace(text) && Pro.Require("Текст и скриншот в чат с ИИ"))
		{
			Put(text, null);
		}
	}

	private void AskScreen()
	{
		if (!Pro.Require("Текст и скриншот в чат с ИИ"))
		{
			return;
		}
		Hub.Island?.Collapse();
		DispatcherTimer t = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(420L)
		};
		t.Tick += async delegate
		{
			t.Stop();
			if (Hub.Island != null)
			{
				await Hub.Island.Folded();
			}
			RegionSelectWindow regionSelectWindow = new RegionSelectWindow("Выделите, что показать нейросети", delegate(Bitmap bmp)
			{
				try
				{
					using MemoryStream memoryStream = new MemoryStream();
					bmp.Save(memoryStream, ImageFormat.Png);
					Put(null, Convert.ToBase64String(memoryStream.ToArray()));
				}
				catch (Exception ex)
				{
					Log.Write(ex);
				}
				finally
				{
					bmp.Dispose();
				}
			});
			regionSelectWindow.Show();
			regionSelectWindow.Activate();
		};
		t.Start();
	}

	private void Put(string text, string image)
	{
		_text = text;
		_image = image;
		_feedUntil = DateTime.Now.AddMinutes(3.0);
		_feed.Start();
		Hub.Island?.Expand(this);
		if (_shown && _cur != null)
		{
			Say((text != null) ? "Вставляю текст в чат…" : "Вставляю картинку в чат…");
		}
	}

	private async void FeedTick()
	{
		if (_feeding)
		{
			return;
		}
		if (DateTime.Now > _feedUntil || (_text == null && _image == null))
		{
			_feed.Stop();
			_text = (_image = null);
		}
		else
		{
			if (!_shown || _login != null || _web?.CoreWebView2 == null || _web.Visibility != 0 || !Uri.TryCreate(_web.CoreWebView2.Source, UriKind.Absolute, out Uri result) || result.Host != new Uri(_cur.Url).Host)
			{
				return;
			}
			_feeding = true;
			try
			{
				string text = await _web.ExecuteScriptAsync(Script(_text, _image));
				if (!(text == "\"wait\"") && !(text == "null"))
				{
					bool flag = _image != null;
					string image = _image;
					_feed.Stop();
					_text = (_image = null);
					_tip.BeginAnimation(UIElement.OpacityProperty, null);
					_note.Text = "";
					if (text != "\"ok\"" && flag)
					{
						CopyImage(image);
						Say("Картинка скопирована, нажмите Ctrl+V");
					}
					FocusWeb();
				}
			}
			catch (Exception ex)
			{
				Log.Write("ai put: " + ex.Message);
			}
			finally
			{
				_feeding = false;
			}
		}
	}

	private void Say(string text)
	{
		_note.Text = Loc.T(text);
		DoubleAnimationUsingKeyFrames doubleAnimationUsingKeyFrames = new DoubleAnimationUsingKeyFrames();
		doubleAnimationUsingKeyFrames.KeyFrames.Add(new DiscreteDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
		doubleAnimationUsingKeyFrames.KeyFrames.Add(new DiscreteDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(6L))));
		doubleAnimationUsingKeyFrames.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(6.5))));
		_tip.BeginAnimation(UIElement.OpacityProperty, doubleAnimationUsingKeyFrames);
	}

	private static void CopyImage(string b64)
	{
		try
		{
			using MemoryStream stream = new MemoryStream(Convert.FromBase64String(b64));
			using Bitmap image = new Bitmap(stream);
			Hub.Clipboard.SetImage(image);
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private static string Script(string text, string image)
	{
		return "(() => { const text = " + JsonSerializer.Serialize(text) + ", image = " + JsonSerializer.Serialize(image) + ";\r\n            const seen = e => { const r = e.getBoundingClientRect(); return r.width > 120 && r.height > 10 && getComputedStyle(e).visibility !== 'hidden'; };\r\n            const all = [...document.querySelectorAll('textarea, [contenteditable=\"true\"]')].filter(e => seen(e) && !e.disabled && !e.readOnly);\r\n            const el = all[all.length - 1];\r\n            if (!el) return 'wait';\r\n            el.focus();\r\n            // поверх чата окно входа или cookies: поле ещё не принимает ввод, ждём, пока человек его закроет\r\n            if (document.activeElement !== el && !el.contains(document.activeElement)) return 'wait';\r\n            if (text !== null) {\r\n                const area = el.tagName === 'TEXTAREA';\r\n                if (area) el.setSelectionRange(el.value.length, el.value.length);\r\n                else { const s = getSelection(); s.selectAllChildren(el); s.collapseToEnd(); }\r\n                return document.execCommand('insertText', false, text + '\\n\\n') ? 'ok' : 'wait';\r\n            }\r\n            const bin = atob(image), a = new Uint8Array(bin.length);\r\n            for (let i = 0; i < bin.length; i++) a[i] = bin.charCodeAt(i);\r\n            const dt = new DataTransfer();\r\n            dt.items.add(new File([a], 'screenshot.png', { type: 'image/png' }));\r\n            const ev = new ClipboardEvent('paste', { clipboardData: dt, bubbles: true, cancelable: true });\r\n            if (!el.dispatchEvent(ev)) return 'ok';\r\n            const pick = [...document.querySelectorAll('input[type=file]')].find(i => !i.accept || /image|png|\\*/.test(i.accept));\r\n            if (!pick) return 'no';\r\n            pick.files = dt.files;\r\n            pick.dispatchEvent(new Event('change', { bubbles: true }));\r\n            return 'ok';\r\n        })()";
	}
}
