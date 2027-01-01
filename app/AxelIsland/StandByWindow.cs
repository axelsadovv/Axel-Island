using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AxelIsland;

public sealed class StandByWindow : Window
{
	private sealed class Aurora : Grid
	{
		public Aurora(System.Windows.Media.Color[] pal)
		{
			bool flag = SystemInformation.PowerStatus.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Offline;
			base.IsHitTestVisible = false;
			base.ClipToBounds = true;
			Random rnd = new Random();
			(System.Windows.HorizontalAlignment, VerticalAlignment)[] array = new(System.Windows.HorizontalAlignment, VerticalAlignment)[5]
			{
				(System.Windows.HorizontalAlignment.Left, VerticalAlignment.Top),
				(System.Windows.HorizontalAlignment.Right, VerticalAlignment.Bottom),
				(System.Windows.HorizontalAlignment.Right, VerticalAlignment.Top),
				(System.Windows.HorizontalAlignment.Left, VerticalAlignment.Bottom),
				(System.Windows.HorizontalAlignment.Center, VerticalAlignment.Center)
			};
			for (int i = 0; i < 5; i++)
			{
				System.Windows.Media.Color color = pal[i % pal.Length];
				RadialGradientBrush fill = new RadialGradientBrush(System.Windows.Media.Color.FromArgb(235, color.R, color.G, color.B), System.Windows.Media.Color.FromArgb(0, color.R, color.G, color.B));
				Ellipse ellipse = new Ellipse
				{
					Fill = fill,
					HorizontalAlignment = array[i].Item1,
					VerticalAlignment = array[i].Item2,
					Width = 1400.0,
					Height = 1200.0,
					Margin = new Thickness(-450.0)
				};
				TranslateTransform translateTransform = new TranslateTransform();
				ScaleTransform scaleTransform = new ScaleTransform(1.0, 1.0, 700.0, 600.0);
				ellipse.RenderTransform = new TransformGroup
				{
					Children = 
					{
						(Transform)scaleTransform,
						(Transform)translateTransform
					}
				};
				SineEase ease = new SineEase
				{
					EasingMode = EasingMode.EaseInOut
				};
				if (flag)
				{
					base.Children.Add(ellipse);
					continue;
				}
				translateTransform.BeginAnimation(TranslateTransform.XProperty, A(-260 - rnd.Next(200), 260 + rnd.Next(200), 11 + rnd.Next(9)));
				translateTransform.BeginAnimation(TranslateTransform.YProperty, A(-180 - rnd.Next(150), 180 + rnd.Next(150), 13 + rnd.Next(9)));
				scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, A(0.8, 1.25, 9 + rnd.Next(7)));
				scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, A(0.85, 1.2, 10 + rnd.Next(7)));
				base.Children.Add(ellipse);
				DoubleAnimation A(double from, double to, double sec)
				{
					return new DoubleAnimation(from, to, TimeSpan.FromSeconds(sec))
					{
						AutoReverse = true,
						RepeatBehavior = RepeatBehavior.Forever,
						EasingFunction = ease,
						BeginTime = TimeSpan.FromSeconds((0.0 - rnd.NextDouble()) * sec)
					};
				}
			}
		}
	}

	private static readonly CultureInfo Ru = Loc.Culture;

	private readonly TextBlock _time;

	private readonly TextBlock _date;

	private readonly TextBlock _temp;

	private readonly TextBlock _wdesc;

	private readonly TextBlock _song;

	private readonly TextBlock _artist;

	private readonly TextBlock _event;

	private readonly TextBlock _eventTime;

	private readonly WeatherIcon _wicon = new WeatherIcon
	{
		Width = 70.0,
		Height = 70.0
	};

	private readonly Border _art = new Border
	{
		Width = 92.0,
		Height = 92.0,
		CornerRadius = new CornerRadius(20.0)
	};

	private readonly Border _musicCard;

	private readonly Border _eventCard;

	private readonly CharacterControl _pet;

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(1L)
	};

	private readonly Grid _root = new Grid();

	private readonly Grid _outer = new Grid();

	private readonly Border _dim = new Border
	{
		Background = System.Windows.Media.Brushes.Black,
		Opacity = 0.0,
		IsHitTestVisible = false
	};

	private readonly Border _controls;

	private readonly StackPanel _controlsRow;

	private readonly StackPanel _confirmRow;

	private DateTime _lastMove = DateTime.MinValue;

	private System.Windows.Point? _startMouse;

	private DateTime _openedAt = DateTime.Now;

	private bool _closing;

	private readonly Screen _screen;

	[DllImport("user32.dll")]
	private static extern int ShowCursor(bool show);

	public StandByWindow(Screen screen = null)
	{
		_screen = screen ?? Screen.PrimaryScreen;
		base.ShowActivated = _screen.Primary;
		base.WindowStyle = WindowStyle.None;
		base.ResizeMode = ResizeMode.NoResize;
		base.Topmost = true;
		base.ShowInTaskbar = false;
		System.Windows.Media.Color[] array = Palette();
		base.Background = new LinearGradientBrush(Hsl(array[0], 0.42), Hsl(array[1], 0.38), 45.0);
		base.Cursor = System.Windows.Input.Cursors.None;
		base.Opacity = 0.0;
		System.Windows.Media.FontFamily fontFamily = (System.Windows.Media.FontFamily)System.Windows.Application.Current.FindResource("DisplayFont");
		System.Windows.Media.FontFamily fontT = (System.Windows.Media.FontFamily)System.Windows.Application.Current.FindResource("UiFont");
		_root.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.35, GridUnitType.Star)
		});
		_root.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		StackPanel stackPanel = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(110.0, 0.0, 0.0, 40.0)
		};
		_time = new TextBlock
		{
			FontFamily = fontFamily,
			FontSize = 250.0,
			FontWeight = FontWeights.SemiBold,
			Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(12, 12, 14)),
			Margin = new Thickness(0.0, -40.0, 0.0, -30.0)
		};
		_date = new TextBlock
		{
			FontFamily = fontT,
			FontSize = 40.0,
			FontWeight = FontWeights.Medium,
			Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(175, 12, 12, 14)),
			Margin = new Thickness(12.0, 0.0, 0.0, 0.0)
		};
		stackPanel.Children.Add(_time);
		stackPanel.Children.Add(_date);
		_root.Children.Add(stackPanel);
		StackPanel stackPanel2 = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 110.0, 40.0),
			MaxWidth = 560.0
		};
		Grid.SetColumn(stackPanel2, 1);
		Grid grid = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = GridLength.Auto
				},
				new ColumnDefinition()
			},
			Children = { (UIElement)_wicon }
		};
		StackPanel stackPanel3 = new StackPanel
		{
			Margin = new Thickness(22.0, 0.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		_temp = T(54.0, byte.MaxValue, bold: true);
		_temp.FontFamily = fontFamily;
		_wdesc = T(20.0, 150);
		stackPanel3.Children.Add(_temp);
		stackPanel3.Children.Add(_wdesc);
		Grid.SetColumn(stackPanel3, 1);
		grid.Children.Add(stackPanel3);
		if (Settings.Current.StandByWeather)
		{
			stackPanel2.Children.Add(Card(grid));
		}
		Grid grid2 = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = GridLength.Auto
				},
				new ColumnDefinition()
			}
		};
		_art.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(40, 40, 46));
		grid2.Children.Add(_art);
		StackPanel stackPanel4 = new StackPanel
		{
			Margin = new Thickness(22.0, 0.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		_song = T(26.0, byte.MaxValue, bold: true);
		_artist = T(19.0, 150);
		stackPanel4.Children.Add(_song);
		stackPanel4.Children.Add(_artist);
		Grid.SetColumn(stackPanel4, 1);
		grid2.Children.Add(stackPanel4);
		_musicCard = Card(grid2);
		if (Settings.Current.StandByMusic)
		{
			stackPanel2.Children.Add(_musicCard);
		}
		StackPanel stackPanel5 = new StackPanel();
		_eventTime = T(17.0, 130);
		_event = T(25.0, byte.MaxValue, bold: true);
		stackPanel5.Children.Add(_eventTime);
		stackPanel5.Children.Add(_event);
		_eventCard = Card(stackPanel5);
		if (Settings.Current.StandByEvent)
		{
			stackPanel2.Children.Add(_eventCard);
		}
		_root.Children.Add(stackPanel2);
		string kind = ((Characters.Find(Settings.Current.Character) != null) ? Settings.Current.Character : "cat");
		_pet = new CharacterControl(7.0)
		{
			Kind = kind,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Bottom,
			Margin = new Thickness(0.0, 0.0, 70.0, 50.0),
			Opacity = 0.9
		};
		Grid.SetColumnSpan(_pet, 2);
		ImageSource imageSource = ((Settings.Current.StandByBg == "photo") ? Photo(Settings.Current.StandByPhoto, _screen.Bounds.Width) : null);
		if (Settings.Current.StandByBg == "black" || imageSource != null)
		{
			base.Background = System.Windows.Media.Brushes.Black;
			_time.Foreground = System.Windows.Media.Brushes.White;
			_date.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(200, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			if (imageSource != null)
			{
				_outer.Children.Add(new System.Windows.Controls.Image
				{
					Source = imageSource,
					Stretch = Stretch.UniformToFill,
					HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center
				});
				_outer.Children.Add(new Border
				{
					Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(90, 0, 0, 0))
				});
			}
		}
		else
		{
			_outer.Children.Add(new Aurora(array));
		}
		_outer.Children.Add(_dim);
		_outer.Children.Add(_root);
		_controlsRow = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal
		};
		_controlsRow.Children.Add(Pill("\ue7e8", "Выключить компьютер", System.Windows.Media.Color.FromArgb(200, 20, 20, 24), Colors.White, delegate
		{
			_controlsRow.Visibility = Visibility.Collapsed;
			_confirmRow.Visibility = Visibility.Visible;
			_lastMove = DateTime.Now;
		}));
		_controlsRow.Children.Add(Pill("\ue72b", "Вернуться", System.Windows.Media.Color.FromArgb(200, 20, 20, 24), Colors.White, Exit));
		_confirmRow = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal,
			Visibility = Visibility.Collapsed
		};
		_confirmRow.Children.Add(new TextBlock
		{
			Text = "Выключить компьютер?",
			FontFamily = fontT,
			FontSize = 22.0,
			FontWeight = FontWeights.SemiBold,
			Foreground = System.Windows.Media.Brushes.White,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(10.0, 0.0, 18.0, 0.0)
		});
		_confirmRow.Children.Add(Pill("\ue7e8", "Да, выключить", System.Windows.Media.Color.FromRgb(byte.MaxValue, 69, 58), Colors.White, delegate
		{
			_t.Stop();
			SystemControl.Shutdown();
		}));
		_confirmRow.Children.Add(Pill(null, "Отмена", System.Windows.Media.Color.FromArgb(70, byte.MaxValue, byte.MaxValue, byte.MaxValue), Colors.White, delegate
		{
			_confirmRow.Visibility = Visibility.Collapsed;
			_controlsRow.Visibility = Visibility.Visible;
			_lastMove = DateTime.Now;
		}));
		Grid child2 = new Grid
		{
			Children = 
			{
				(UIElement)_controlsRow,
				(UIElement)_confirmRow
			}
		};
		_controls = new Border
		{
			Child = child2,
			Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(150, 10, 10, 12)),
			CornerRadius = new CornerRadius(34.0),
			Padding = new Thickness(10.0),
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Bottom,
			Margin = new Thickness(0.0, 0.0, 0.0, 60.0),
			Opacity = 0.0,
			IsHitTestVisible = false
		};
		_outer.Children.Add(_controls);
		base.Content = _outer;
		base.SourceInitialized += delegate
		{
			IntPtr handle = new WindowInteropHelper(this).Handle;
			System.Drawing.Rectangle bounds = _screen.Bounds;
			Native.SetWindowPos(handle, Native.HWND_TOPMOST, bounds.Left, bounds.Top, bounds.Width, bounds.Height, 0u);
		};
		base.Loaded += delegate
		{
			if (_screen.Primary)
			{
				Activate();
			}
			Update();
			BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(900L)));
			_t.Start();
		};
		_t.Tick += delegate
		{
			Update();
		};
		base.MouseMove += delegate(object s, System.Windows.Input.MouseEventArgs ev)
		{
			System.Windows.Point position = ev.GetPosition(this);
			if (!_startMouse.HasValue)
			{
				_startMouse = position;
			}
			else if ((DateTime.Now - _openedAt).TotalMilliseconds > 900.0 && (position - _startMouse.Value).Length > 12.0)
			{
				ShowControls();
			}
		};
		base.MouseDown += delegate(object s, MouseButtonEventArgs ev)
		{
			if (!(ev.OriginalSource is DependencyObject d) || !IsInside(d, _controls))
			{
				Exit();
			}
		};
		base.KeyDown += delegate
		{
			Exit();
		};
		static Border Card(UIElement child)
		{
			return new Border
			{
				Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(165, 14, 14, 17)),
				CornerRadius = new CornerRadius(38.0),
				Padding = new Thickness(32.0, 26.0, 32.0, 26.0),
				Margin = new Thickness(0.0, 0.0, 0.0, 22.0),
				Child = child
			};
		}
		TextBlock T(double size, byte alpha = byte.MaxValue, bool bold = false)
		{
			return new TextBlock
			{
				FontFamily = fontT,
				FontSize = size,
				Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(alpha, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
				FontWeight = (bold ? FontWeights.SemiBold : FontWeights.Normal),
				TextTrimming = TextTrimming.CharacterEllipsis
			};
		}
	}

	private static Rotation Turn(string path)
	{
		Rotation rotation;
		try
		{
			using FileStream bitmapStream = File.OpenRead(path);
			Rotation rotation2;
			if ((BitmapFrame.Create(bitmapStream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Metadata as BitmapMetadata)?.GetQuery("System.Photo.Orientation") is ushort num)
			{
				rotation = num switch
				{
					3 => Rotation.Rotate180, 
					6 => Rotation.Rotate90, 
					8 => Rotation.Rotate270, 
					_ => Rotation.Rotate0, 
				};
				rotation2 = rotation;
			}
			else
			{
				rotation2 = Rotation.Rotate0;
			}
			rotation = rotation2;
		}
		catch
		{
			rotation = Rotation.Rotate0;
		}
		return rotation;
	}

	private static ImageSource Photo(string path, int width)
	{
		try
		{
			if (string.IsNullOrEmpty(path) || !File.Exists(path))
			{
				return null;
			}
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
			bitmapImage.DecodePixelWidth = Math.Clamp(width, 800, 3840);
			bitmapImage.Rotation = Turn(path);
			bitmapImage.UriSource = new Uri(path);
			bitmapImage.EndInit();
			bitmapImage.Freeze();
			return bitmapImage;
		}
		catch (Exception ex)
		{
			Log.Write("standby photo: " + ex.Message);
			return null;
		}
	}

	private void Update()
	{
		DateTime now = DateTime.Now;
		_time.Text = now.ToString("HH:mm");
		_date.Text = Ru.TextInfo.ToTitleCase(now.ToString("dddd", Ru)) + ", " + now.ToString("d MMMM", Ru);
		bool flag = now.Hour >= 22 || now.Hour < 7;
		_dim.Opacity = (flag ? 0.35 : 0.0);
		if (_controls.IsHitTestVisible && _confirmRow.Visibility != 0 && (DateTime.Now - _lastMove).TotalSeconds > 6.0)
		{
			HideControls();
		}
		WeatherService weather = Hub.Weather;
		if (weather.HasData)
		{
			_wicon.Kind = weather.Kind;
			_temp.Text = WeatherService.Deg(weather.Temp);
			_wdesc.Text = weather.City + " · " + weather.Description.ToLower();
		}
		else
		{
			_temp.Text = "—";
			_wdesc.Text = "Погода";
		}
		MediaService media = Hub.Media;
		_musicCard.Visibility = ((!media.HasMedia) ? Visibility.Collapsed : Visibility.Visible);
		if (media.HasMedia)
		{
			_song.Text = Loc.Raw(media.Title);
			_artist.Text = Loc.Raw(Loc.T(media.IsPlaying ? "Играет" : "Пауза") + " · " + media.Artist);
			_art.Background = ((media.Art != null) ? ((System.Windows.Media.Brush)new ImageBrush(media.Art)
			{
				Stretch = Stretch.UniformToFill
			}) : ((System.Windows.Media.Brush)new SolidColorBrush(System.Windows.Media.Color.FromRgb(40, 40, 46))));
		}
		CalEvent calEvent = Hub.Calendar.Upcoming(1).FirstOrDefault();
		if (calEvent != null)
		{
			_eventTime.Text = calEvent.DayText + " · " + calEvent.TimeText;
			_event.Text = calEvent.Title;
		}
		else
		{
			_eventTime.Text = "Планы";
			_event.Text = "Ничего не запланировано";
		}
		if (flag)
		{
			_pet.Emote(Emotion.Sleep, 5.0);
		}
		else if (now.Second % 20 == 0)
		{
			_pet.Emote(Emotion.Happy, 1.5);
		}
	}

	private void ShowControls()
	{
		_lastMove = DateTime.Now;
		_startMouse = null;
		if (!_controls.IsHitTestVisible)
		{
			base.Cursor = System.Windows.Input.Cursors.Arrow;
			_controls.IsHitTestVisible = true;
			_controls.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(220L)));
		}
	}

	private void HideControls()
	{
		base.Cursor = System.Windows.Input.Cursors.None;
		_controls.IsHitTestVisible = false;
		_controls.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(400L)));
	}

	private static bool IsInside(DependencyObject d, DependencyObject parent)
	{
		for (DependencyObject dependencyObject = d; dependencyObject != null; dependencyObject = ((dependencyObject is Visual || dependencyObject is Visual3D) ? VisualTreeHelper.GetParent(dependencyObject) : LogicalTreeHelper.GetParent(dependencyObject)))
		{
			if (dependencyObject == parent)
			{
				return true;
			}
		}
		return false;
	}

	private Border Pill(string glyph, string text, System.Windows.Media.Color bg, System.Windows.Media.Color fg, Action click)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal
		};
		if (glyph != null)
		{
			stackPanel.Children.Add(new TextBlock
			{
				Text = glyph,
				FontFamily = new System.Windows.Media.FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
				FontSize = 18.0,
				Foreground = new SolidColorBrush(fg),
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(0.0, 0.0, 10.0, 0.0)
			});
		}
		stackPanel.Children.Add(new TextBlock
		{
			Text = text,
			FontFamily = (System.Windows.Media.FontFamily)System.Windows.Application.Current.FindResource("UiFont"),
			FontSize = 19.0,
			FontWeight = FontWeights.SemiBold,
			Foreground = new SolidColorBrush(fg),
			VerticalAlignment = VerticalAlignment.Center
		});
		Border b = new Border
		{
			Background = new SolidColorBrush(bg),
			CornerRadius = new CornerRadius(26.0),
			Padding = new Thickness(24.0, 14.0, 24.0, 14.0),
			Margin = new Thickness(4.0, 0.0, 4.0, 0.0),
			Child = stackPanel,
			Cursor = System.Windows.Input.Cursors.Hand
		};
		b.MouseEnter += delegate
		{
			b.Opacity = 0.85;
		};
		b.MouseLeave += delegate
		{
			b.Opacity = 1.0;
		};
		b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
		{
			e.Handled = true;
			click();
		};
		return b;
	}

	internal static System.Windows.Media.Color[] Palette()
	{
		List<System.Windows.Media.Color> list = new List<System.Windows.Media.Color>();
		GlowDef glowDef = ThemeManager.Glows.FirstOrDefault((GlowDef x) => x.Id == Settings.Current.Glow);
		System.Windows.Media.Color color = ThemeManager.C(ThemeManager.Current.Accent);
		if (!string.IsNullOrEmpty((Settings.Current.IslandColor ?? "")))
		{
			try
			{
				color = ThemeManager.C((Settings.Current.IslandColor ?? ""));
			}
			catch
			{
			}
		}
		if (glowDef != null && glowDef.Colors.Length > 1)
		{
			list.AddRange(glowDef.Colors.Distinct().Select(ThemeManager.C));
		}
		list.Insert(0, color);
		double[] array = new double[3] { 40.0, -45.0, 150.0 };
		foreach (double num in array)
		{
			if (list.Count < 4)
			{
				System.Windows.Media.Color c2 = color;
				double hueShift = num;
				list.Add(Hsl(c2, null, hueShift));
			}
		}
		return (from c in list.Take(4)
			select Hsl(c, 0.6, 0.0, 0.55)).ToArray();
	}

	internal static System.Windows.Media.Color Hsl(System.Windows.Media.Color c, double? l = null, double hueShift = 0.0, double minS = 0.0)
	{
		double num = (double)(int)c.R / 255.0;
		double num2 = (double)(int)c.G / 255.0;
		double num3 = (double)(int)c.B / 255.0;
		double num4 = Math.Max(num, Math.Max(num2, num3));
		double num5 = Math.Min(num, Math.Min(num2, num3));
		double num6 = 0.0;
		double num7 = (num4 + num5) / 2.0;
		double num8 = num4 - num5;
		double val;
		if (num8 < 1E-06)
		{
			val = 0.0;
		}
		else
		{
			val = ((num7 > 0.5) ? (num8 / (2.0 - num4 - num5)) : (num8 / (num4 + num5)));
			num6 = ((num4 == num) ? ((num2 - num3) / num8 + (double)((num2 < num3) ? 6 : 0)) : ((num4 == num2) ? ((num3 - num) / num8 + 2.0) : ((num - num2) / num8 + 4.0)));
			num6 *= 60.0;
		}
		num6 = ((num6 + hueShift) % 360.0 + 360.0) % 360.0;
		if (l.HasValue)
		{
			num7 = l.Value;
		}
		val = Math.Max(val, minS);
		double q = ((num7 < 0.5) ? (num7 * (1.0 + val)) : (num7 + val - num7 * val));
		double p = 2.0 * num7 - q;
		double num9 = num6 / 360.0;
		return System.Windows.Media.Color.FromRgb((byte)Math.Round(T(num9 + 1.0 / 3.0) * 255.0), (byte)Math.Round(T(num9) * 255.0), (byte)Math.Round(T(num9 - 1.0 / 3.0) * 255.0));
		double T(double t)
		{
			t = (t % 1.0 + 1.0) % 1.0;
			if (!(t < 1.0 / 6.0))
			{
				if (!(t < 0.5))
				{
					if (!(t < 2.0 / 3.0))
					{
						return p;
					}
					return p + (q - p) * (2.0 / 3.0 - t) * 6.0;
				}
				return q;
			}
			return p + (q - p) * 6.0 * t;
		}
	}

	public void Exit()
	{
		if (!_closing)
		{
			_closing = true;
			_t.Stop();
			DoubleAnimation doubleAnimation = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(260L));
			doubleAnimation.Completed += delegate
			{
				Close();
			};
			BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
		}
	}
}
