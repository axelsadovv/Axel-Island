using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace VisualWinda;

public sealed class WelcomeWindow : Window
{
	private sealed class UniformGrid2 : UniformGrid
	{
	}

	private readonly Border _card;

	private readonly ContentControl _body = new ContentControl();

	private readonly StackPanel _dots = new StackPanel
	{
		Orientation = Orientation.Horizontal,
		VerticalAlignment = VerticalAlignment.Center
	};

	private readonly StackPanel _buttons = new StackPanel
	{
		Orientation = Orientation.Horizontal,
		HorizontalAlignment = HorizontalAlignment.Right
	};

	private int _step;

	private static readonly string[] LookIds = new string[8] { "midnight", "glass", "graphite", "ocean", "lavender", "sunset", "winter", "light" };

	public int Step
	{
		get
		{
			return _step;
		}
		set
		{
			_step = Math.Clamp(value, 0, 2);
			Render();
		}
	}

	public static void ShowIfFirstRun()
	{
		if (!Settings.Current.WelcomeDone)
		{
			new WelcomeWindow().Show();
		}
	}

	public WelcomeWindow()
	{
		base.Title = "Visual Winda";
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = Brushes.Transparent;
		base.ResizeMode = ResizeMode.NoResize;
		base.SizeToContent = SizeToContent.WidthAndHeight;
		base.WindowStartupLocation = WindowStartupLocation.CenterScreen;
		base.Topmost = true;
		try
		{
			base.Icon = new BitmapImage(new Uri("pack://application:,,,/Assets/icon.png"));
		}
		catch
		{
		}
		base.UseLayoutRounding = true;
		Grid grid = new Grid
		{
			Width = 560.0
		};
		grid.RowDefinitions.Add(new RowDefinition());
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid.Children.Add(_body);
		Grid grid2 = new Grid
		{
			Margin = new Thickness(0.0, 18.0, 0.0, 0.0)
		};
		grid2.Children.Add(_dots);
		grid2.Children.Add(_buttons);
		Grid.SetRow(grid2, 1);
		grid.Children.Add(grid2);
		TextBlock textBlock = new TextBlock
		{
			Text = "\ue8bb",
			FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
			FontSize = 11.0,
			Cursor = Cursors.Hand,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Top,
			Margin = new Thickness(0.0, -6.0, -6.0, 0.0),
			Padding = new Thickness(8.0)
		};
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
		textBlock.MouseLeftButtonUp += delegate
		{
			Finish();
		};
		grid.Children.Add(textBlock);
		_card = new Border
		{
			CornerRadius = new CornerRadius(26.0),
			Padding = new Thickness(30.0, 26.0, 30.0, 22.0),
			Child = grid,
			Margin = new Thickness(24.0),
			BorderThickness = new Thickness(1.0)
		};
		_card.Effect = new DropShadowEffect
		{
			BlurRadius = 30.0,
			ShadowDepth = 6.0,
			Opacity = 0.45,
			Color = Colors.Black
		};
		base.Content = _card;
		ApplyTheme();
		base.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
		{
			if (e.OriginalSource == _card || e.OriginalSource == grid)
			{
				try
				{
					DragMove();
				}
				catch
				{
				}
			}
		};
		base.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				Finish();
			}
		};
		base.Loaded += delegate
		{
			_card.Opacity = 0.0;
			_card.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(280L)));
			ScaleTransform scaleTransform = new ScaleTransform(0.94, 0.94);
			_card.RenderTransformOrigin = new Point(0.5, 0.5);
			_card.RenderTransform = scaleTransform;
			BackEase easingFunction = new BackEase
			{
				EasingMode = EasingMode.EaseOut,
				Amplitude = 0.3
			};
			scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(380L))
			{
				EasingFunction = easingFunction
			});
			scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(380L))
			{
				EasingFunction = easingFunction
			});
		};
		Render();
	}

	private void ApplyTheme()
	{
		bool isLight = ThemeManager.IsLight;
		_card.Background = new SolidColorBrush(isLight ? Color.FromRgb(247, 247, 249) : Color.FromRgb(26, 26, 29));
		_card.BorderBrush = new SolidColorBrush(isLight ? Color.FromArgb(30, 0, 0, 0) : Color.FromArgb(28, byte.MaxValue, byte.MaxValue, byte.MaxValue));
	}

	private TextBlock T(string text, double size, bool bold = false, string brush = "FgBrush", double top = 0.0)
	{
		TextBlock textBlock = new TextBlock();
		textBlock.Text = Loc.T(text);
		textBlock.FontSize = size;
		textBlock.FontWeight = (bold ? FontWeights.Bold : FontWeights.Normal);
		textBlock.TextWrapping = TextWrapping.Wrap;
		textBlock.Margin = new Thickness(0.0, top, 0.0, 0.0);
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, brush);
		textBlock.SetResourceReference(TextBlock.FontFamilyProperty, "UiFont");
		return textBlock;
	}

	private void Render()
	{
		ApplyTheme();
		StackPanel stackPanel = new StackPanel();
		if (_step == 0)
		{
			StepLook(stackPanel);
		}
		else if (_step == 1)
		{
			StepWhat(stackPanel);
		}
		else
		{
			StepHow(stackPanel);
		}
		_body.Content = stackPanel;
		stackPanel.Opacity = 0.0;
		stackPanel.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(220L)));
		_dots.Children.Clear();
		for (int i = 0; i < 3; i++)
		{
			Border border = new Border
			{
				Width = 6.0,
				Height = 6.0,
				CornerRadius = new CornerRadius(3.0),
				Margin = new Thickness(0.0, 0.0, 6.0, 0.0)
			};
			border.SetResourceReference(Border.BackgroundProperty, (i == _step) ? "FgBrush" : "FgFaintBrush");
			_dots.Children.Add(border);
		}
		_buttons.Children.Clear();
		if (_step > 0)
		{
			_buttons.Children.Add(Button("Назад", primary: false, delegate
			{
				Step = _step - 1;
			}));
		}
		if (_step < 2)
		{
			_buttons.Children.Add(Button("Далее", primary: true, delegate
			{
				Step = _step + 1;
			}));
		}
		else
		{
			_buttons.Children.Add(Button("Готово", primary: true, Finish));
		}
	}

	private Button Button(string text, bool primary, Action click)
	{
		TextBlock textBlock = new TextBlock
		{
			Text = Loc.T(text),
			FontSize = 13.5,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		textBlock.SetResourceReference(TextBlock.FontFamilyProperty, "UiFont");
		Border bd = new Border
		{
			CornerRadius = new CornerRadius(18.0),
			Padding = new Thickness(20.0, 9.0, 20.0, 9.0),
			Child = textBlock,
			Margin = new Thickness(8.0, 0.0, 0.0, 0.0)
		};
		if (primary)
		{
			bd.SetResourceReference(Border.BackgroundProperty, "InvBgBrush");
			textBlock.SetResourceReference(TextBlock.ForegroundProperty, "InvFgBrush");
		}
		else
		{
			bd.Background = Brushes.Transparent;
			textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		}
		Button button = new Button();
		button.Content = bd;
		button.Cursor = Cursors.Hand;
		button.Focusable = false;
		button.Template = new ControlTemplate(typeof(Button))
		{
			VisualTree = new FrameworkElementFactory(typeof(ContentPresenter))
		};
		button.MouseEnter += delegate
		{
			bd.Opacity = 0.85;
		};
		button.MouseLeave += delegate
		{
			bd.Opacity = 1.0;
		};
		button.Click += delegate
		{
			click();
		};
		return button;
	}

	private void StepLook(StackPanel p)
	{
		p.Children.Add(T("Добро пожаловать в Visual Winda", 24.0, bold: true));
		p.Children.Add(T("Остров уже наверху экрана. Выберите, как он выглядит. Поменять можно в любой момент в настройках.", 13.5, bold: false, "FgDimBrush", 8.0));
		UniformGrid2 uniformGrid = new UniformGrid2
		{
			Columns = 4,
			Margin = new Thickness(0.0, 18.0, 0.0, 0.0)
		};
		string[] lookIds = LookIds;
		foreach (string id in lookIds)
		{
			ThemeDef t = ThemeManager.Themes.FirstOrDefault((ThemeDef x) => x.Id == id);
			if (t == null)
			{
				continue;
			}
			bool flag = Pro.Theme(Settings.Current.Theme) == id && Pro.IslandColor == "";
			Border border = new Border
			{
				Height = 64.0,
				CornerRadius = new CornerRadius(12.0),
				BorderThickness = new Thickness(flag ? 2.5 : 1.0),
				ClipToBounds = true
			};
			border.Background = (t.Glass ? new LinearGradientBrush(Color.FromRgb(58, 91, 181), Color.FromRgb(123, 73, 166), 45.0) : new LinearGradientBrush(ThemeManager.C(t.Bg), ThemeManager.C(t.Bg2), 90.0));
			border.BorderBrush = (flag ? new SolidColorBrush(ThemeManager.C("#0A84FF")) : new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)));
			Grid grid = new Grid();
			if (t.Season == "winter")
			{
				Canvas canvas = new Canvas
				{
					IsHitTestVisible = false
				};
				Random random = new Random(7);
				for (int j = 0; j < 9; j++)
				{
					Border element = new Border
					{
						Width = 3.0,
						Height = 3.0,
						CornerRadius = new CornerRadius(1.5),
						Background = Brushes.White,
						Opacity = 0.8
					};
					Canvas.SetLeft(element, 6 + random.Next(100));
					Canvas.SetTop(element, 18 + random.Next(36));
					canvas.Children.Add(element);
				}
				grid.Children.Add(canvas);
			}
			Border border2 = new Border
			{
				Width = 58.0,
				Height = 16.0,
				CornerRadius = new CornerRadius(8.0),
				VerticalAlignment = VerticalAlignment.Top,
				Margin = new Thickness(0.0, 10.0, 0.0, 0.0)
			};
			border2.Background = (t.Light ? Brushes.White : (t.Glass ? new SolidColorBrush(Color.FromArgb(160, 20, 20, 24)) : new SolidColorBrush(Color.FromRgb(10, 10, 12))));
			if (t.Light)
			{
				border2.BorderBrush = new SolidColorBrush(Color.FromArgb(40, 0, 0, 0));
				border2.BorderThickness = new Thickness(1.0);
			}
			border2.Child = new Border
			{
				Width = 6.0,
				Height = 6.0,
				CornerRadius = new CornerRadius(3.0),
				Background = new SolidColorBrush(ThemeManager.C(t.Accent)),
				HorizontalAlignment = HorizontalAlignment.Left,
				Margin = new Thickness(8.0, 0.0, 0.0, 0.0)
			};
			grid.Children.Add(border2);
			border.Child = grid;
			StackPanel stackPanel = new StackPanel
			{
				Margin = new Thickness(0.0, 0.0, 10.0, 12.0),
				Cursor = Cursors.Hand,
				Background = Brushes.Transparent
			};
			stackPanel.Children.Add(border);
			bool flag2 = !Pro.Has && !Pro.ThemeFree(id);
			TextBlock element2 = T(Loc.T(t.Name) + (flag2 ? " · Pro" : ""), 12.0, flag, flag ? "FgBrush" : "FgDimBrush", 6.0);
			stackPanel.Children.Add(element2);
			string tid = id;
			stackPanel.MouseLeftButtonUp += delegate
			{
				if (Pro.ThemeFree(tid) || Pro.Require(Loc.T("Тема") + " «" + Loc.T(t.Name) + "»"))
				{
					Pro.PickTheme(tid, t.Light);
					ThemeManager.Apply();
					Settings.Save();
					Render();
					Hub.Island?.HeaderHappy();
				}
			};
			uniformGrid.Children.Add(stackPanel);
		}
		p.Children.Add(uniformGrid);
	}

	private void StepWhat(StackPanel p)
	{
		Settings s = Settings.Current;
		p.Children.Add(T("Что показывать на острове", 24.0, bold: true));
		StackPanel list = new StackPanel
		{
			Margin = new Thickness(0.0, 14.0, 0.0, 0.0)
		};
		Row("Сообщения Telegram, Discord, WhatsApp…", s.AppNotifications, delegate(bool v)
		{
			s.AppNotifications = v;
		});
		Row("Громкость и яркость рядом с островом", s.VolumeOsd, delegate(bool v)
		{
			s.VolumeOsd = v;
			s.BrightnessOsd = v;
		});
		Row("Слова песни прямо в острове (караоке)", s.MusicPillMode == "lyrics", delegate(bool v)
		{
			s.MusicPillMode = (v ? "lyrics" : "title");
			s.LyricsInPill = v;
		});
		if (Pro.Has)
		{
			Row("Прятать в играх (FPS не падает)", s.GameMode == "hide", delegate(bool v)
			{
				s.GameMode = (v ? "hide" : "corner");
			});
		}
		Row("Запускать вместе с Windows", s.Autostart, delegate(bool v)
		{
			s.Autostart = v;
			Autostart.Apply(v, byUser: true);
		});
		p.Children.Add(list);
		p.Children.Add(T("Музыка, таймер, погода и буфер обмена работают сразу, их включать не нужно.", 12.5, bold: false, "FgFaintBrush", 6.0));
		void Row(string text, bool value, Action<bool> set)
		{
			CheckBox cb = new CheckBox
			{
				Style = (Style)Application.Current.FindResource("Switch"),
				Content = Loc.T(text),
				IsChecked = value,
				FontSize = 14.0
			};
			cb.Click += delegate
			{
				set(cb.IsChecked.GetValueOrDefault());
				Settings.Save();
			};
			list.Children.Add(cb);
		}
	}

	private void StepHow(StackPanel p)
	{
		p.Children.Add(T("Как им пользоваться", 24.0, bold: true));
		StackPanel list = new StackPanel
		{
			Margin = new Thickness(0.0, 16.0, 0.0, 0.0)
		};
		Row("\ue8b0", "#30D158", Settings.Current.ExpandOnHover ? "Наведите курсор на остров" : "Нажмите на остров", "Он раскроется: музыка, погода, буфер, компьютер, виджеты.");
		if (Pro.Has)
		{
			Row("\ue896", "#0A84FF", "Перетащите файл на остров", "Отправить на телефон, сжать фото, упаковать в ZIP или положить на полку.");
			Row("\ue721", "#FF9F0A", "Alt + Пробел — строка команд", "Запуск программ, калькулятор, «таймер 10», «напомни…».");
			Row("\ue720", "#FF453A", "Ctrl + Alt + Пробел — голос", "Зажмите и скажите: «поставь таймер на 5 минут», «открой стим».");
			Row("\ue962", "#BF5AF2", "Колёсико мыши над островом", "Переключает, что он показывает: музыку, таймер, погоду, часы.");
		}
		else
		{
			Row("\ue962", "#BF5AF2", "Колёсико мыши над островом", "Переключает, что он показывает: музыку, таймер, погоду, часы.");
			Row("\ue700", "#FF9F0A", "Правый клик по острову", "Меню: настройки, спрятать остров, закрепить на месте.");
			Row("\ue896", "#0A84FF", "Перетащите файл на остров · Pro", "Отправить на телефон, сжать фото, упаковать в ZIP или положить на полку.");
			Row("\ue721", "#FF9F0A", "Alt + Пробел — строка команд · Pro", "Запуск программ, калькулятор, «таймер 10», «напомни…».");
		}
		p.Children.Add(list);
		TextBlock textBlock = new TextBlock
		{
			Text = "Новости и новые версии: Telegram-канал @visualwinda",
			FontSize = 12.5,
			Cursor = Cursors.Hand,
			TextDecorations = TextDecorations.Underline,
			Margin = new Thickness(40.0, 0.0, 0.0, 0.0)
		};
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
		textBlock.MouseLeftButtonUp += delegate
		{
			App.OpenTelegram();
		};
		p.Children.Add(textBlock);
		void Row(string glyph, string color, string title, string sub)
		{
			Grid grid = new Grid
			{
				Margin = new Thickness(0.0, 0.0, 0.0, 14.0)
			};
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(38.0)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			TextBlock element = new TextBlock
			{
				Text = glyph,
				FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
				FontSize = 18.0,
				Foreground = new SolidColorBrush(ThemeManager.C(color)),
				VerticalAlignment = VerticalAlignment.Top,
				Margin = new Thickness(2.0, 2.0, 0.0, 0.0)
			};
			grid.Children.Add(element);
			StackPanel element2 = new StackPanel
			{
				Children = 
				{
					(UIElement)T(title, 14.5, bold: true),
					(UIElement)T(sub, 12.5, bold: false, "FgDimBrush", 2.0)
				}
			};
			Grid.SetColumn(element2, 1);
			grid.Children.Add(element2);
			list.Children.Add(grid);
		}
	}

	private void Finish()
	{
		Settings.Current.WelcomeDone = true;
		Settings.Save();
		Close();
	}
}
