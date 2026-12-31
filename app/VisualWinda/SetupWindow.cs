using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace VisualWinda;

public sealed class SetupWindow : Window
{
	public static bool DryRun;

	private readonly string _self;

	private int _step;

	private readonly Grid _body = new Grid();

	private readonly StackPanel _dots = new StackPanel
	{
		Orientation = Orientation.Horizontal,
		VerticalAlignment = VerticalAlignment.Center
	};

	private readonly Button _back;

	private readonly Button _next;

	private readonly Button _cancel;

	private bool _accepted;

	private bool _desk = true;

	private bool _start = true;

	private bool _auto = true;

	private bool _fps = !Pro.Launched;

	private bool _launch = true;

	private bool _busy;

	private bool _done;

	private bool _failed;

	private ProgressBar _bar;

	private TextBlock _status;

	private static readonly Brush Bg = Frz(new LinearGradientBrush(C("#141A28"), C("#0B0F18"), 90.0));

	private static readonly Brush Fg = Frz(new SolidColorBrush(Colors.White));

	private static readonly Brush Dim = Frz(new SolidColorBrush(Color.FromArgb(170, byte.MaxValue, byte.MaxValue, byte.MaxValue)));

	private static readonly Brush Faint = Frz(new SolidColorBrush(Color.FromArgb(105, byte.MaxValue, byte.MaxValue, byte.MaxValue)));

	private static readonly Brush Card = Frz(new SolidColorBrush(Color.FromArgb(20, byte.MaxValue, byte.MaxValue, byte.MaxValue)));

	private static readonly Brush CardHi = Frz(new SolidColorBrush(Color.FromArgb(38, byte.MaxValue, byte.MaxValue, byte.MaxValue)));

	private static readonly Brush Accent = Frz(new LinearGradientBrush(C("#8B5CF6"), C("#5B8CFF"), 0.0));

	private static readonly FontFamily Font = new FontFamily("Segoe UI Variable Text, Segoe UI");

	private static readonly FontFamily Icons = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

	private static bool _inApp;

	private readonly bool _renew;

	private bool _profileOk;

	private bool _fpsOk;

	private static Color C(string s)
	{
		return (Color)ColorConverter.ConvertFromString(s);
	}

	private static Brush Frz(Brush b)
	{
		b.Freeze();
		return b;
	}

	private static string L(string ru, string en, string uk)
	{
		if (_inApp)
		{
			string lang = Loc.Lang;
			return (lang == "uk") ? uk : ((!(lang == "ru")) ? en : ru);
		}
		return Loc.Pick(ru, en, uk);
	}

	public SetupWindow(string self, int startStep = 0, bool renew = false)
	{
		_self = self;
		_renew = (_inApp = renew);
		base.Title = (renew ? "Visual Winda" : L("Установка Visual Winda", "Visual Winda Setup", "Встановлення Visual Winda"));
		if (renew)
		{
			startStep = 1;
			base.ShowActivated = false;
			base.Topmost = true;
		}
		base.Width = 640.0;
		base.Height = 470.0;
		base.ResizeMode = ResizeMode.NoResize;
		base.WindowStartupLocation = WindowStartupLocation.CenterScreen;
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = Brushes.Transparent;
		base.FontFamily = Font;
		try
		{
			base.Icon = BitmapFrame.Create(new Uri("pack://application:,,,/Assets/icon.png"));
		}
		catch
		{
		}
		Border border = new Border
		{
			Background = Bg,
			CornerRadius = new CornerRadius(16.0),
			BorderBrush = new SolidColorBrush(Color.FromArgb(40, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
			BorderThickness = new Thickness(1.0)
		};
		Grid grid = (Grid)(border.Child = new Grid
		{
			RowDefinitions = 
			{
				new RowDefinition
				{
					Height = new GridLength(44.0)
				},
				new RowDefinition(),
				new RowDefinition
				{
					Height = new GridLength(68.0)
				}
			}
		});
		base.Content = border;
		Grid grid2 = new Grid
		{
			Background = Brushes.Transparent
		};
		grid2.MouseLeftButtonDown += delegate
		{
			try
			{
				DragMove();
			}
			catch
			{
			}
		};
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(18.0, 0.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel.Children.Add(new Image
		{
			Source = TryIcon(),
			Width = 18.0,
			Height = 18.0,
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = base.Title,
			Foreground = Dim,
			FontSize = 12.5
		});
		grid2.Children.Add(stackPanel);
		Button button = Flat("\ue8bb", 12.0);
		button.HorizontalAlignment = HorizontalAlignment.Right;
		button.Width = 46.0;
		button.Height = 44.0;
		button.Click += delegate
		{
			TryClose();
		};
		grid2.Children.Add(button);
		grid.Children.Add(grid2);
		Grid.SetRow(_body, 1);
		_body.Margin = new Thickness(36.0, 4.0, 36.0, 0.0);
		grid.Children.Add(_body);
		Grid grid3 = new Grid
		{
			Margin = new Thickness(36.0, 0.0, 24.0, 0.0)
		};
		Grid.SetRow(grid3, 2);
		grid3.Children.Add(_dots);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center
		};
		_cancel = Pill(L("Отмена", "Cancel", "Скасувати"), primary: false);
		_cancel.Click += delegate
		{
			TryClose();
		};
		_back = Pill(L("Назад", "Back", "Назад"), primary: false);
		_back.Click += delegate
		{
			Go(_step - 1);
		};
		_next = Pill(L("Далее", "Next", "Далі"), primary: true);
		_next.Click += delegate
		{
			Next();
		};
		stackPanel2.Children.Add(_cancel);
		stackPanel2.Children.Add(_back);
		stackPanel2.Children.Add(_next);
		grid3.Children.Add(stackPanel2);
		grid.Children.Add(grid3);
		base.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Return && _next.IsEnabled && _next.IsVisible && !_busy)
			{
				Next();
			}
			if (e.Key == Key.Escape)
			{
				TryClose();
			}
		};
		Go(startStep);
	}

	private static ImageSource TryIcon()
	{
		try
		{
			return BitmapFrame.Create(new Uri("pack://application:,,,/Assets/icon.png"));
		}
		catch
		{
			return null;
		}
	}

	private void TryClose()
	{
		if (!_busy)
		{
			Close();
		}
	}

	private void Go(int step)
	{
		if (step >= 0 && step <= 4)
		{
			_step = step;
			_body.Children.Clear();
			StackPanel stackPanel = new StackPanel();
			switch (step)
			{
			case 0:
				Welcome(stackPanel);
				break;
			case 1:
				License(stackPanel);
				break;
			case 2:
				Options(stackPanel);
				break;
			case 3:
				Progress(stackPanel);
				break;
			case 4:
				Done(stackPanel);
				break;
			}
			_body.Children.Add(stackPanel);
			stackPanel.Opacity = 0.0;
			TranslateTransform translateTransform = (TranslateTransform)(stackPanel.RenderTransform = new TranslateTransform(18.0, 0.0));
			stackPanel.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(220L)));
			translateTransform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(260L))
			{
				EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseOut
				}
			});
			_dots.Children.Clear();
			for (int i = 0; i < 5; i++)
			{
				_dots.Children.Add(new Border
				{
					Width = ((i == step) ? 18 : 7),
					Height = 7.0,
					CornerRadius = new CornerRadius(3.5),
					Margin = new Thickness(0.0, 0.0, 6.0, 0.0),
					Background = ((i == step) ? Accent : ((i < step) ? Dim : CardHi))
				});
			}
			if (_renew)
			{
				_dots.Children.Clear();
			}
			Button back = _back;
			bool flag = (uint)(step - 1) <= 1u;
			back.Visibility = ((!flag || _renew) ? Visibility.Collapsed : Visibility.Visible);
			_cancel.Visibility = ((step > 2) ? Visibility.Collapsed : Visibility.Visible);
			_next.Visibility = ((step == 3) ? Visibility.Collapsed : Visibility.Visible);
			TextBlock textBlock = (TextBlock)_next.Content;
			textBlock.Text = step switch
			{
				2 => L("Установить", "Install", "Встановити"), 
				4 => _failed ? L("Закрыть", "Close", "Закрити") : L("Готово", "Finish", "Готово"), 
				_ => L("Далее", "Next", "Далі"), 
			};
			if (_renew)
			{
				((TextBlock)_next.Content).Text = L("Готово", "Done", "Готово");
				((TextBlock)_cancel.Content).Text = L("Позже", "Later", "Пізніше");
			}
			_next.IsEnabled = step != 1 || _accepted;
			_next.Opacity = (_next.IsEnabled ? 1.0 : 0.45);
			if (step == 3 && !_busy && !_done)
			{
				Run();
			}
		}
	}

	private void Next()
	{
		if (_busy)
		{
			return;
		}
		if (_step == 4)
		{
			Finish();
		}
		else if (_renew)
		{
			Settings.Current.TermsV = 1;
			Settings.SaveQuiet();
			if (_profileOk)
			{
				Friends.Agree();
			}
			Close();
		}
		else
		{
			Go(_step + 1);
		}
	}

	private void Welcome(StackPanel p)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 18.0, 0.0, 20.0)
		};
		Border border = new Border
		{
			Width = 72.0,
			Height = 72.0,
			CornerRadius = new CornerRadius(20.0),
			Background = Accent
		};
		border.Child = new Image
		{
			Source = TryIcon(),
			Width = 50.0,
			Height = 50.0
		};
		border.Effect = new DropShadowEffect
		{
			Color = C("#7C5CFF"),
			BlurRadius = 30.0,
			ShadowDepth = 0.0,
			Opacity = 0.55
		};
		stackPanel.Children.Add(border);
		StackPanel stackPanel2 = new StackPanel
		{
			Margin = new Thickness(18.0, 0.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel2.Children.Add(new TextBlock
		{
			Text = "Visual Winda",
			Foreground = Fg,
			FontSize = 28.0,
			FontWeight = FontWeights.SemiBold
		});
		stackPanel2.Children.Add(new TextBlock
		{
			Text = L("Версия ", "Version ", "Версія ") + Updater.Full,
			Foreground = Faint,
			FontSize = 12.5,
			Margin = new Thickness(0.0, 2.0, 0.0, 0.0)
		});
		stackPanel.Children.Add(stackPanel2);
		p.Children.Add(stackPanel);
		p.Children.Add(new TextBlock
		{
			Text = L("Остров сверху экрана: музыка с текстом песни, уведомления, погода, таймеры, буфер обмена и виджеты.", "An island at the top of your screen: music with lyrics, notifications, weather, timers, clipboard and widgets.", "Острів угорі екрана: музика з текстом пісні, сповіщення, погода, таймери, буфер обміну та віджети."),
			Foreground = Dim,
			FontSize = 14.0,
			TextWrapping = TextWrapping.Wrap,
			LineHeight = 21.0
		});
		UniformGrid uniformGrid = new UniformGrid
		{
			Columns = 3,
			Margin = new Thickness(0.0, 22.0, 0.0, 0.0)
		};
		(string, string)[] array = new(string, string)[3]
		{
			("\ue8d6", L("Музыка", "Music", "Музика")),
			("\uea8f", L("Уведомления", "Notifications", "Сповіщення")),
			("\uf0e2", L("Виджеты", "Widgets", "Віджети"))
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string) tuple = array[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			Border border2 = new Border
			{
				Background = Card,
				CornerRadius = new CornerRadius(12.0),
				Padding = new Thickness(12.0, 12.0, 12.0, 12.0),
				Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
			};
			StackPanel stackPanel3 = new StackPanel
			{
				Orientation = Orientation.Horizontal
			};
			stackPanel3.Children.Add(new TextBlock
			{
				Text = item,
				FontFamily = Icons,
				FontSize = 16.0,
				Foreground = Fg,
				VerticalAlignment = VerticalAlignment.Center
			});
			stackPanel3.Children.Add(new TextBlock
			{
				Text = item2,
				Foreground = Fg,
				FontSize = 13.0,
				Margin = new Thickness(10.0, 0.0, 0.0, 0.0),
				VerticalAlignment = VerticalAlignment.Center
			});
			border2.Child = stackPanel3;
			uniformGrid.Children.Add(border2);
		}
		p.Children.Add(uniformGrid);
	}

	private void License(StackPanel p)
	{
		bool flag = _renew && Friends.NeedAgree;
		H(p, _renew ? L("Условия обновились", "The terms have changed", "Умови оновилися") : L("Условия использования", "Terms of use", "Умови використання"));
		string text = L("Visual Winda можно бесплатно ставить на свои компьютеры и пользоваться ею дома и на работе. Часть функций входит в платную версию Pro. Её покупают отдельно и по желанию, условия написаны в оферте. Продавец: ИП Кривко Евгений Александрович, ИНН 422901583490, ОГРНИП 321420500066338, почта VisualSup@yandex.ru.\n\nНельзя продавать программу или выдавать её за свою.\n\nПрограмма работает на вашем компьютере. Погода, курсы валют, тексты песен и радио загружаются из открытых сервисов в интернете. Личные файлы и пароли программа сама никуда не отправляет.\n\nРаз в день программа сообщает нашему серверу случайный номер установки и свою версию, чтобы мы видели, сколько компьютеров ею пользуются. Имени и файлов там нет.\n\nЕсли вы создадите профиль в «Сообществе», его данные и переписка с друзьями будут храниться на нашем сервере. Если включите пульт, через сервер пойдут команды с телефона и снимки экрана, которые вы запросите. При покупке Pro почта для чека передаётся в ЮKassa.\n\nПрограмма распространяется «как есть». Автор старается, чтобы всё работало, но не отвечает за сбои, потерю данных и другие последствия использования.\n\nУдалить программу можно в любой момент: «Параметры» → «Приложения» → Visual Winda.", "You may install Visual Winda on your own computers and use it at home and at work for free. Some features belong to the paid Pro version. It is optional and sold separately, see the terms of sale. Seller: sole proprietor Evgeny Krivko (ИП Кривко Евгений Александрович), INN 422901583490, OGRNIP 321420500066338, VisualSup@yandex.ru.\n\nYou may not sell the program or present it as your own.\n\nThe program runs on your computer. Weather, exchange rates, lyrics and radio are loaded from public online services. The program never sends your personal files or passwords anywhere on its own.\n\nOnce a day the program sends our server a random installation number and its version, so we can see how many computers use it. It contains no name and no files.\n\nIf you create a Community profile, its data and your messages with friends are stored on our server. If you turn on the remote, commands from your phone and the screenshots you request go through the server. When you buy Pro, your receipt email is passed to YooKassa.\n\nThe program is provided “as is”. The author tries to keep everything working but is not liable for failures, data loss or other consequences of use.\n\nYou can remove it at any time: Settings → Apps → Visual Winda.", "Visual Winda можна безкоштовно встановлювати на свої комп’ютери й користуватися нею вдома та на роботі. Частина функцій входить у платну версію Pro. Її купують окремо й за бажанням, умови написані в оферті на сторінці оплати. Продавець: ИП Кривко Евгений Александрович, ИНН 422901583490, ОГРНИП 321420500066338, пошта VisualSup@yandex.ru.\n\nНе можна продавати програму або видавати її за свою.\n\nПрограма працює на вашому комп’ютері. Погода, курси валют, тексти пісень і радіо завантажуються з відкритих сервісів в інтернеті. Особисті файли й паролі програма сама нікуди не надсилає.\n\nРаз на день програма повідомляє нашому серверу випадковий номер встановлення і свою версію, щоб ми бачили, скільки комп’ютерів нею користуються. Імені та файлів там немає.\n\nЯкщо ви створите профіль у «Спільноті», його дані й листування з друзями зберігатимуться на нашому сервері. Якщо ввімкнете пульт, через сервер підуть команди з телефона і знімки екрана, які ви запросите. Під час купівлі Pro пошта для чека передається в ЮKassa.\n\nПрограма поширюється «як є». Автор намагається, щоб усе працювало, але не відповідає за збої, втрату даних та інші наслідки використання.\n\nВидалити програму можна будь-коли: «Параметри» → «Програми» → Visual Winda.");
		Border border = new Border
		{
			Background = Card,
			CornerRadius = new CornerRadius(12.0),
			Padding = new Thickness(16.0, 12.0, 8.0, 12.0),
			Height = (flag ? 146 : 200)
		};
		border.Child = new ScrollViewer
		{
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			Content = new TextBlock
			{
				Text = text,
				Foreground = Dim,
				FontSize = 12.5,
				TextWrapping = TextWrapping.Wrap,
				LineHeight = 19.0,
				Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
			}
		};
		p.Children.Add(border);
		p.Children.Add(Check(L("Я прочитал и принимаю условия", "I have read and accept the terms", "Я прочитав і приймаю умови"), _accepted, delegate(bool v)
		{
			_accepted = v;
			_next.IsEnabled = v;
			_next.Opacity = (v ? 1.0 : 0.45);
		}, new Thickness(0.0, 14.0, 0.0, 0.0)));
		TextBlock textBlock = LawLinks.Row(Fg, (L("Оферта", "Terms of sale", "Оферта"), "oferta"), (L("Какие данные мы храним", "What data we keep", "Які дані ми зберігаємо"), "privacy"));
		textBlock.Margin = new Thickness(32.0, 8.0, 0.0, 0.0);
		p.Children.Add(textBlock);
		if (flag)
		{
			p.Children.Add(Check(L("Даю согласие на обработку данных моего профиля в «Сообществе»", "I agree to the processing of my Community profile data", "Даю згоду на обробку даних мого профілю у «Спільноті»"), _profileOk, delegate(bool v)
			{
				_profileOk = v;
			}, new Thickness(0.0, 12.0, 0.0, 0.0)));
			TextBlock textBlock2 = LawLinks.Row(Fg, (L("Текст согласия", "Consent text", "Текст згоди"), "soglasie-profil"));
			textBlock2.Margin = new Thickness(32.0, 8.0, 0.0, 0.0);
			p.Children.Add(textBlock2);
		}
	}

	private void Options(StackPanel p)
	{
		H(p, L("Что сделать при установке", "Installation options", "Що зробити під час встановлення"));
		p.Children.Add(Check(L("Ярлык на рабочем столе", "Desktop shortcut", "Ярлик на робочому столі"), _desk, delegate(bool v)
		{
			_desk = v;
		}));
		p.Children.Add(Check(L("Ярлык в меню «Пуск»", "Start menu shortcut", "Ярлик у меню «Пуск»"), _start, delegate(bool v)
		{
			_start = v;
		}));
		p.Children.Add(Check(L("Запускать вместе с Windows", "Start with Windows", "Запускати разом із Windows"), _auto, delegate(bool v)
		{
			_auto = v;
		}));
		p.Children.Add(Check(Pro.Launched ? L("FPS в играх (Pro). Windows один раз спросит разрешение", "FPS in games (Pro). Windows will ask for permission once", "FPS в іграх (Pro). Windows один раз запитає дозвіл") : L("Показывать FPS в играх (Windows один раз спросит разрешение)", "Show FPS in games (Windows will ask for permission once)", "Показувати FPS в іграх (Windows один раз запитає дозвіл)"), _fps, delegate(bool v)
		{
			_fps = v;
		}));
		Border border = new Border
		{
			Background = Card,
			CornerRadius = new CornerRadius(10.0),
			Padding = new Thickness(12.0, 9.0, 12.0, 9.0),
			Margin = new Thickness(0.0, 14.0, 0.0, 0.0)
		};
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		stackPanel.Children.Add(new TextBlock
		{
			Text = "\ue8b7",
			FontFamily = Icons,
			FontSize = 14.0,
			Foreground = Dim,
			VerticalAlignment = VerticalAlignment.Center
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = Installer.Dir,
			Foreground = Dim,
			FontSize = 12.0,
			Margin = new Thickness(10.0, 0.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center,
			TextTrimming = TextTrimming.CharacterEllipsis,
			MaxWidth = 500.0
		});
		border.Child = stackPanel;
		p.Children.Add(border);
		p.Children.Add(new TextBlock
		{
			Text = L("Права администратора для установки не нужны.", "No administrator rights are needed to install.", "Права адміністратора для встановлення не потрібні."),
			Foreground = Faint,
			FontSize = 12.0,
			Margin = new Thickness(2.0, 8.0, 0.0, 0.0)
		});
	}

	private void Progress(StackPanel p)
	{
		H(p, L("Устанавливаю…", "Installing…", "Встановлюю…"));
		_bar = new ProgressBar
		{
			Height = 8.0,
			Minimum = 0.0,
			Maximum = 100.0,
			Value = 0.0,
			Foreground = Accent,
			Background = CardHi,
			BorderThickness = new Thickness(0.0),
			Margin = new Thickness(0.0, 26.0, 0.0, 12.0)
		};
		_bar.Template = BarTemplate();
		p.Children.Add(_bar);
		_status = new TextBlock
		{
			Foreground = Dim,
			FontSize = 13.0,
			TextWrapping = TextWrapping.Wrap
		};
		p.Children.Add(_status);
	}

	private void Done(StackPanel p)
	{
		Border border = new Border
		{
			Width = 64.0,
			Height = 64.0,
			CornerRadius = new CornerRadius(32.0),
			Background = (_failed ? new SolidColorBrush(C("#FF453A")) : new SolidColorBrush(C("#30D158"))),
			Margin = new Thickness(0.0, 22.0, 0.0, 18.0),
			HorizontalAlignment = HorizontalAlignment.Left
		};
		border.Child = new TextBlock
		{
			Text = (_failed ? "\ue711" : "\ue73e"),
			FontFamily = Icons,
			FontSize = 28.0,
			Foreground = Fg,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		p.Children.Add(border);
		H(p, _failed ? L("Не получилось установить", "Installation failed", "Не вдалося встановити") : L("Visual Winda установлена", "Visual Winda is installed", "Visual Winda встановлено"));
		p.Children.Add(new TextBlock
		{
			Text = ((!_failed) ? L("Остров появится сверху экрана. Нажмите на него, чтобы открыть, а правой кнопкой — чтобы вызвать меню. В браузере он прячется сам, чтобы не закрывать вкладки.", "The island will appear at the top of your screen. Click it to open, right-click for the menu. It hides itself in a browser so it doesn't cover your tabs.", "Острів з’явиться вгорі екрана. Натисніть на нього, щоб відкрити, а правою кнопкою — щоб викликати меню. У браузері він ховається сам, щоб не закривати вкладки.") : (_status?.Text ?? "")),
			Foreground = Dim,
			FontSize = 13.5,
			TextWrapping = TextWrapping.Wrap,
			LineHeight = 20.0
		});
		if (!_failed)
		{
			p.Children.Add(Check(L("Запустить Visual Winda", "Launch Visual Winda", "Запустити Visual Winda"), _launch, delegate(bool v)
			{
				_launch = v;
			}, new Thickness(0.0, 18.0, 0.0, 0.0)));
		}
	}

	private async void Run()
	{
		_busy = true;
		try
		{
			S(8, L("Закрываю старую версию…", "Closing the old version…", "Закриваю стару версію…"));
			if (DryRun)
			{
				await Task.Delay(400);
			}
			else
			{
				await Task.Run((Action)Installer.KillOthers);
			}
			S(30, L("Копирую файлы…", "Copying files…", "Копіюю файли…"));
			if (DryRun)
			{
				await Task.Delay(500);
			}
			else
			{
				await Task.Run(delegate
				{
					Installer.CopySelf(_self);
				});
			}
			S(55, L("Создаю ярлыки…", "Creating shortcuts…", "Створюю ярлики…"));
			if (DryRun)
			{
				await Task.Delay(300);
			}
			else
			{
				await Task.Run(delegate
				{
					Installer.Shortcuts(_desk, _start);
				});
			}
			S(70, L("Регистрирую в «Приложениях»…", "Registering in Apps…", "Реєструю в «Програмах»…"));
			if (DryRun)
			{
				await Task.Delay(300);
			}
			else
			{
				Installer.Register();
				Installer.ApplyOptions(_auto);
			}
			if (_fps)
			{
				S(85, L("Windows спросит разрешение для FPS в играх — нажмите «Да».", "Windows will ask permission for FPS in games — click “Yes”.", "Windows запитає дозвіл для FPS в іграх — натисніть «Так»."));
				if (DryRun)
				{
					await Task.Delay(400);
				}
				else
				{
					_fpsOk = await Task.Run(() => Elevated.Install(Installer.Exe));
				}
			}
			S(100, L("Готово", "Done", "Готово"));
			await Task.Delay(450);
			_done = true;
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			_failed = true;
			_status.Text = L("Ошибка: ", "Error: ", "Помилка: ") + ex.Message;
		}
		_busy = false;
		Go(4);
		void S(int pct, string text)
		{
			_bar.BeginAnimation(RangeBase.ValueProperty, new DoubleAnimation(pct, TimeSpan.FromMilliseconds(350L)));
			_status.Text = text;
		}
	}

	private void Finish()
	{
		if (!_failed && _launch && !DryRun && (!_fps || !_fpsOk || !Elevated.RunTask() || !Elevated.WaitForIsland(8000)))
		{
			try
			{
				Process.Start(new ProcessStartInfo(Installer.Exe)
				{
					UseShellExecute = true,
					WorkingDirectory = Installer.Dir
				});
			}
			catch (Exception ex)
			{
				Log.Write(ex);
			}
		}
		Close();
	}

	private static void H(StackPanel p, string t)
	{
		p.Children.Add(new TextBlock
		{
			Text = t,
			Foreground = Fg,
			FontSize = 21.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 12.0, 0.0, 14.0)
		});
	}

	private static Button Flat(string glyph, double size)
	{
		return new Button
		{
			Content = new TextBlock
			{
				Text = glyph,
				FontFamily = Icons,
				FontSize = size,
				Foreground = Dim
			},
			Cursor = Cursors.Hand,
			Template = BtnTemplate(Brushes.Transparent, CardHi, 0.0)
		};
	}

	private static Button Pill(string text, bool primary)
	{
		return new Button
		{
			Content = new TextBlock
			{
				Text = text,
				Foreground = Fg,
				FontSize = 13.5,
				FontWeight = (primary ? FontWeights.SemiBold : FontWeights.Normal)
			},
			Padding = new Thickness(20.0, 9.0, 20.0, 9.0),
			Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
			Cursor = Cursors.Hand,
			MinWidth = 96.0,
			Template = BtnTemplate(primary ? Accent : Card, primary ? Accent : CardHi, 18.0)
		};
	}

	private static ControlTemplate BtnTemplate(Brush bg, Brush hover, double radius)
	{
		ControlTemplate controlTemplate = new ControlTemplate(typeof(Button));
		FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(Border), "bd");
		frameworkElementFactory.SetValue(Border.BackgroundProperty, bg);
		frameworkElementFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
		frameworkElementFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
		FrameworkElementFactory frameworkElementFactory2 = new FrameworkElementFactory(typeof(ContentPresenter));
		frameworkElementFactory2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
		frameworkElementFactory2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
		frameworkElementFactory.AppendChild(frameworkElementFactory2);
		controlTemplate.VisualTree = frameworkElementFactory;
		Trigger trigger = new Trigger
		{
			Property = UIElement.IsMouseOverProperty,
			Value = true
		};
		trigger.Setters.Add(new Setter(Border.BackgroundProperty, hover, "bd"));
		if (bg == hover)
		{
			trigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.88, "bd"));
		}
		controlTemplate.Triggers.Add(trigger);
		return controlTemplate;
	}

	private static ControlTemplate BarTemplate()
	{
		ControlTemplate controlTemplate = new ControlTemplate(typeof(ProgressBar));
		FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(Grid));
		FrameworkElementFactory frameworkElementFactory2 = new FrameworkElementFactory(typeof(Border), "PART_Track");
		frameworkElementFactory2.SetValue(Border.BackgroundProperty, CardHi);
		frameworkElementFactory2.SetValue(Border.CornerRadiusProperty, new CornerRadius(4.0));
		FrameworkElementFactory frameworkElementFactory3 = new FrameworkElementFactory(typeof(Border), "PART_Indicator");
		frameworkElementFactory3.SetValue(Border.BackgroundProperty, Accent);
		frameworkElementFactory3.SetValue(Border.CornerRadiusProperty, new CornerRadius(4.0));
		frameworkElementFactory3.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
		frameworkElementFactory.AppendChild(frameworkElementFactory2);
		frameworkElementFactory.AppendChild(frameworkElementFactory3);
		controlTemplate.VisualTree = frameworkElementFactory;
		return controlTemplate;
	}

	private static FrameworkElement Check(string text, bool value, Action<bool> set, Thickness? margin = null)
	{
		StackPanel obj = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = (margin ?? new Thickness(0.0, 0.0, 0.0, 12.0)),
			Cursor = Cursors.Hand,
			Background = Brushes.Transparent
		};
		Border box = new Border
		{
			Width = 20.0,
			Height = 20.0,
			CornerRadius = new CornerRadius(6.0),
			BorderThickness = new Thickness(1.5),
			VerticalAlignment = VerticalAlignment.Center
		};
		TextBlock tick = new TextBlock
		{
			Text = "\ue73e",
			FontFamily = Icons,
			FontSize = 12.0,
			Foreground = Fg,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		box.Child = tick;
		Paint();
		obj.Children.Add(box);
		obj.Children.Add(new TextBlock
		{
			Text = text,
			Foreground = Fg,
			FontSize = 13.5,
			Margin = new Thickness(12.0, 0.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center,
			TextWrapping = TextWrapping.Wrap,
			MaxWidth = 520.0
		});
		obj.MouseLeftButtonUp += delegate
		{
			value = !value;
			Paint();
			set(value);
		};
		return obj;
		void Paint()
		{
			box.Background = (value ? Accent : Brushes.Transparent);
			box.BorderBrush = (value ? Brushes.Transparent : Faint);
			tick.Visibility = ((!value) ? Visibility.Hidden : Visibility.Visible);
		}
	}

	public void SaveShot(string path)
	{
		UpdateLayout();
		FrameworkElement frameworkElement = (FrameworkElement)base.Content;
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap((int)frameworkElement.ActualWidth, (int)frameworkElement.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(frameworkElement);
		PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
		pngBitmapEncoder.Frames.Add(BitmapFrame.Create(renderTargetBitmap));
		using FileStream stream = File.Create(path);
		pngBitmapEncoder.Save(stream);
	}
}
