using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Windows.Devices.Radios;

namespace VisualWinda;

public partial class HomePage : UserControl, IIslandPage
{
	private bool _adding;

	private bool _customizing;

	private bool _settingVol;

	public static readonly (string id, string name)[] AllBlocks = new(string, string)[7]
	{
		("greeting", "Приветствие"),
		("toggles", "Управление: Wi-Fi, Bluetooth, VPN…"),
		("actions", "Инструменты"),
		("player", "Плеер и погода"),
		("recent", "Недавно скопированное"),
		("volume", "Громкость и устройство"),
		("shortcuts", "Ярлыки приложений")
	};

	private readonly List<UIElement> _proBadges = new List<UIElement>();

	private readonly string _subsTip;

	private readonly string _commandTip;

	private readonly DispatcherTimer _toggleTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(2.5)
	};

	private bool _togglesBusy;

	private string _toggleSig;

	private bool _ptHooked;

	private static (double v, bool muted, string name) _vol = (v: -1.0, muted: false, name: null);

	private int _volReq;

	private bool _settingBright;

	public string Title => "Главная";

	public Size PageSize
	{
		get
		{
			Blocks.Measure(new Size(720.0, double.PositiveInfinity));
			return new Size(720.0, Math.Max(160.0, Blocks.DesiredSize.Height + 48.0));
		}
	}

	private static bool RadioHere
	{
		get
		{
			if (IslandRadio.Active)
			{
				if (Hub.Media.HasMedia)
				{
					return !Hub.Media.IsPlaying;
				}
				return true;
			}
			return false;
		}
	}

	public HomePage()
	{
		InitializeComponent();
		if (Perf.Lite)
		{
			HomeArtGlow.Effect = null;
			HomeArtGlow.Visibility = Visibility.Collapsed;
		}
		Hub.Media.Changed += UpdateMusic;
		Hub.Weather.Changed += UpdateWeather;
		_subsTip = (string)SubsBtn.ToolTip;
		_commandTip = (string)CommandBtn.ToolTip;
		LiveSubs.StateChanged += delegate(bool on)
		{
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				UpdateSubs(on);
			});
		};
		Hub.Recorder.Changed += delegate
		{
			RecLabel.Text = (Hub.Recorder.Recording ? "Стоп" : "Запись");
		};
		_toggleTimer.Tick += delegate
		{
			UpdateToggles();
			CheckSizeSoon();
		};
		Hub.Clipboard.History.CollectionChanged += delegate
		{
			if (base.IsVisible)
			{
				UpdateRecent();
				CheckSizeSoon();
			}
		};
		UpdateMusic();
		UpdateWeather();
		SliderDrag.Wheel(BlockVolume, HomeVol);
		SliderDrag.Wheel(BlockBright, HomeBright);
		Friends.Changed += delegate
		{
			if (base.IsVisible)
			{
				UpdateFriendsMini();
			}
		};
		Pro.HasChanged += delegate
		{
			if (base.IsLoaded)
			{
				UpdateProBadges();
			}
		};
	}

	private void UpdateFriendsMini()
	{
		FriendsMiniAvas.Children.Clear();
		if (!Friends.HasProfile)
		{
			FriendsMini.Visibility = Visibility.Collapsed;
			return;
		}
		List<FriendInfo> list = (from f in Friends.List
			where f.Online
			orderby f.Game != null descending, f.Login
			select f).ToList();
		int unreadTotal = Friends.UnreadTotal;
		if (list.Count == 0 && unreadTotal == 0)
		{
			FriendsMini.Visibility = Visibility.Collapsed;
			return;
		}
		FriendsMini.Visibility = Visibility.Visible;
		int num = 0;
		foreach (FriendInfo item in list.Take(4))
		{
			FrameworkElement frameworkElement = FriendsView.AvatarCircle(item.Login, item.Ava, 20.0, big: false);
			frameworkElement.Margin = new Thickness((num++ != 0) ? (-6) : 0, 0.0, 0.0, 0.0);
			FriendsMiniAvas.Children.Add(frameworkElement);
		}
		FriendsMiniText.Text = ((unreadTotal > 0) ? ("\ud83d\udcac " + unreadTotal) : (list.Count + " в сети"));
		FriendsMini.ToolTip = ((list.Count == 0) ? "Новые сообщения" : string.Join("\n", list.Select((FriendInfo f) => f.Login + ((f.Game != null) ? (" — " + f.Game) : " — в сети"))));
	}

	private void FriendsMini_Click(object sender, RoutedEventArgs e)
	{
		Hub.Island.Expand(Hub.Island.FriendsP);
	}

	private void UpdateProBadges()
	{
		if (_proBadges.Count == 0)
		{
			UniformGrid uniformGrid = (BlockActions.Child as StackPanel)?.Children.OfType<UniformGrid>().FirstOrDefault();
			if (uniformGrid != null)
			{
				int[] array = new int[5] { 2, 3, 4, 6, 8 };
				foreach (int num in array)
				{
					if (num < uniformGrid.Children.Count && uniformGrid.Children[num] is Button { Content: StackPanel content } && content.Children.Count != 0 && content.Children[0] is FrameworkElement element)
					{
						TextBlock child = new TextBlock
						{
							Text = "\ue72e",
							FontFamily = (FontFamily)FindResource("IconFont"),
							FontSize = 8.0,
							Foreground = Brushes.White,
							HorizontalAlignment = HorizontalAlignment.Center,
							VerticalAlignment = VerticalAlignment.Center
						};
						Border border = new Border
						{
							Width = 16.0,
							Height = 16.0,
							CornerRadius = new CornerRadius(8.0),
							Background = new SolidColorBrush(Color.FromRgb(byte.MaxValue, 159, 10)),
							HorizontalAlignment = HorizontalAlignment.Right,
							VerticalAlignment = VerticalAlignment.Bottom,
							Margin = new Thickness(0.0, 0.0, -4.0, -2.0),
							Child = child,
							IsHitTestVisible = false
						};
						content.Children.RemoveAt(0);
						Grid grid = new Grid
						{
							HorizontalAlignment = HorizontalAlignment.Center
						};
						grid.Children.Add(element);
						grid.Children.Add(border);
						content.Children.Insert(0, grid);
						_proBadges.Add(border);
					}
				}
			}
		}
		Visibility visibility = (Pro.Has ? Visibility.Collapsed : Visibility.Visible);
		foreach (UIElement proBadge in _proBadges)
		{
			proBadge.Visibility = visibility;
		}
		UpdateToolTips();
	}

	private void UpdateToolTips()
	{
		SubsBtn.ToolTip = Loc.T(_subsTip) + " (" + Hotkeys.Text("subs") + ")";
		CommandBtn.ToolTip = Loc.T(_commandTip) + ((Pro.Has && Settings.Current.LauncherHotkey) ? (" (" + Hotkeys.Text("launcher") + ")") : "");
		AreaBtn.ToolTip = Loc.T(Pro.ScreenshotEditorOn ? "Скриншот области со своим редактором" : "Скриншот области");
	}

	private void ApplyToolColors()
	{
		bool isLight = ThemeManager.IsLight;
		OcrIcon.Foreground = B(isLight ? "#C76E00" : "#FFB340");
		CleanIcon.Foreground = B(isLight ? "#0A7FB5" : "#64D2FF");
		TimerIcon.Foreground = B(isLight ? "#00968F" : "#3DD9D0");
		UpdateSubs(LiveSubs.Running);
		static SolidColorBrush B(string c)
		{
			return new SolidColorBrush(ThemeManager.C(c));
		}
	}

	public void OnShown()
	{
		UpdateProBadges();
		UpdateToolTips();
		ApplyToolColors();
		ApplyBlocks();
		UpdateGreeting();
		UpdateFriendsMini();
		UpdateMusic();
		UpdateWeather();
		LoadFavs();
		UpdateRecent();
		UpdateVolume();
		UpdateBrightness();
		UpdateToggles();
		_toggleTimer.Start();
		int[] array = new int[4] { 150, 500, 1200, 2500 };
		foreach (int num in array)
		{
			DispatcherTimer t = new DispatcherTimer
			{
				Interval = TimeSpan.FromMilliseconds(num)
			};
			t.Tick += delegate
			{
				t.Stop();
				CheckSizeSoon();
			};
			t.Start();
		}
	}

	private void CheckSizeSoon()
	{
		if (base.IsVisible)
		{
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				Hub.Island?.RefreshSizeIfNeeded();
			}, DispatcherPriority.Loaded);
		}
	}

	public void OnHidden()
	{
		_toggleTimer.Stop();
		if (_adding)
		{
			_adding = false;
			AddPanel.Visibility = Visibility.Collapsed;
		}
		if (_customizing)
		{
			_customizing = false;
			CustomizePanel.Visibility = Visibility.Collapsed;
			ApplyBlocks();
		}
	}

	private void ApplyBlocks()
	{
		List<string> on = Settings.Current.HomeBlocks ?? new List<string>();
		TextBlock greeting = Greeting;
		Visibility visibility2 = (GreetingSub.Visibility = Vis(on.Contains("greeting")));
		greeting.Visibility = visibility2;
		BlockGreeting.Height = (on.Contains("greeting") ? 30 : 26);
		bool flag = V("toggles");
		bool flag2 = V("player");
		BlockToggles.Visibility = Vis(flag);
		BlockVolume.Visibility = Vis(on.Contains("volume"));
		BlockPlayer.Visibility = Vis(flag2);
		Grid.SetColumnSpan(BlockToggles, flag2 ? 1 : 3);
		Grid.SetColumn(BlockPlayer, flag ? 2 : 0);
		Grid.SetColumnSpan(BlockPlayer, flag ? 1 : 3);
		TopRow.Visibility = Vis(flag || flag2);
		BlockActions.Visibility = Vis(V("actions"));
		bool flag3 = V("recent");
		bool flag4 = V("shortcuts");
		BlockRecent.Visibility = Vis(flag3);
		BlockShortcuts.Visibility = Vis(flag4);
		Grid.SetColumnSpan(BlockRecent, flag4 ? 1 : 3);
		Grid.SetColumn(BlockShortcuts, flag3 ? 2 : 0);
		Grid.SetColumnSpan(BlockShortcuts, flag3 ? 1 : 3);
		BottomRow.Visibility = Vis(flag3 || flag4);
		CustomizeLabel.Text = (_customizing ? "Готово" : "Настроить");
		bool V(string id)
		{
			if (on.Contains(id))
			{
				return !_customizing;
			}
			return false;
		}
		static Visibility Vis(bool b)
		{
			if (!b)
			{
				return Visibility.Collapsed;
			}
			return Visibility.Visible;
		}
	}

	private void UpdateGreeting()
	{
		int hour = DateTime.Now.Hour;
		string text = ((hour < 5) ? "Доброй ночи" : ((hour < 12) ? "Доброе утро" : ((hour < 18) ? "Добрый день" : ((hour < 23) ? "Добрый вечер" : "Доброй ночи"))));
		Greeting.Text = text;
		GreetingSub.Text = DateTime.Now.ToString("dddd, d MMMM", Loc.Culture);
	}

	private void Customize_Click(object s, RoutedEventArgs e)
	{
		_customizing = !_customizing;
		CustomizePanel.Visibility = ((!_customizing) ? Visibility.Collapsed : Visibility.Visible);
		if (_customizing)
		{
			BuildCustomize();
		}
		ApplyBlocks();
		Hub.Island.RefreshSize();
	}

	private void BuildCustomize()
	{
		CustomizeList.Children.Clear();
		List<string> order = Settings.Current.HomeBlocks;
		List<string> all = order.Where((string id) => AllBlocks.Any(((string id, string name) b) => b.id == id)).Concat(from b in AllBlocks
			select b.id into id
			where !order.Contains(id)
			select id).ToList();
		foreach (string id2 in all)
		{
			string item = AllBlocks.First(((string id, string name) b) => b.id == id2).name;
			bool value = order.Contains(id2);
			Grid grid = new Grid
			{
				Height = 34.0
			};
			CheckBox cb = new CheckBox
			{
				Style = (Style)FindResource("Switch"),
				Content = item,
				IsChecked = value,
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(0.0)
			};
			cb.Click += delegate
			{
				List<string> homeBlocks = Settings.Current.HomeBlocks;
				if (cb.IsChecked.GetValueOrDefault() && !homeBlocks.Contains(id2))
				{
					homeBlocks.Insert(Math.Min(all.IndexOf(id2), homeBlocks.Count), id2);
				}
				if (!cb.IsChecked.GetValueOrDefault())
				{
					homeBlocks.Remove(id2);
				}
				Settings.Save();
				ApplyBlocks();
				Hub.Island.RefreshSize();
			};
			grid.Children.Add(cb);
			CustomizeList.Children.Add(grid);
		}
	}

	private async void UpdateToggles()
	{
		if (_togglesBusy)
		{
			return;
		}
		_togglesBusy = true;
		try
		{
			bool? wifi = await SystemControl.GetRadioOn(RadioKind.WiFi);
			bool? bt = await SystemControl.GetRadioOn(RadioKind.Bluetooth);
			string kind;
			(string, bool, (string, bool)?) obj = await Task.Run(() => (SystemControl.WifiName(), SystemControl.VpnActive(out kind), SystemControl.Mic()));
			string item = obj.Item1;
			bool item2 = obj.Item2;
			(string, bool)? item3 = obj.Item3;
			Settings s = Settings.Current;
			if (!_ptHooked)
			{
				_ptHooked = true;
				PowerTimer.Changed += delegate
				{
					base.Dispatcher.Invoke(UpdateToggles);
				};
			}
			string text = $"{wifi}|{item}|{bt}|{item2}|{item3?.Item1}|{item3?.Item2}|{ThemeManager.IsLight}|{s.Dnd}|{s.DndUntil}|{PowerTimer.At}|{PowerTimer.Mode}";
			if (!(text == _toggleSig) || Toggles.Children.Count <= 0)
			{
				_toggleSig = text;
				Toggles.Children.Clear();
				string text2 = ((item == null) ? "Нет сети" : (item.StartsWith("Кабель") ? "Кабель" : item));
				Toggles.Children.Add(Toggle("\ue701", (!wifi.HasValue) ? "Интернет" : "Wi-Fi", (wifi == false) ? "Выкл" : text2, wifi.GetValueOrDefault() || (!wifi.HasValue && item != null), "#0A84FF", delegate
				{
					Hub.Island.Expand(Hub.Island.ControlP);
					Hub.Island.ControlP.OpenWifi();
				}));
				Toggles.Children.Add(Toggle("\ue702", "Bluetooth", (!bt.HasValue) ? "Нет" : (bt.GetValueOrDefault() ? "Вкл" : "Выкл"), bt.GetValueOrDefault(), "#0A84FF", delegate
				{
					Hub.Island.Expand(Hub.Island.ControlP);
					Hub.Island.ControlP.OpenBt();
				}));
				Toggles.Children.Add(Toggle("\ue8d7", "VPN", item2 ? "Включён" : "Выкл", item2, "#30D158", delegate
				{
					SystemControl.OpenVpn();
				}));
				Toggles.Children.Add(Toggle("\ue793", "Тёмная тема", ThemeManager.IsLight ? "Выкл" : "Вкл", !ThemeManager.IsLight, "#5E5CE6", delegate
				{
					Hub.Island.ToggleLightDark();
					UpdateToggles();
				}));
				Toggles.Children.Add(Toggle("\ue708", "Не беспокоить", s.Dnd ? ("до " + s.DndUntil.ToString("HH:mm")) : "Выкл", s.Dnd, "#BF5AF2", delegate
				{
					s.DndUntil = (s.Dnd ? DateTime.MinValue : DateTime.Now.AddHours(1.0));
					Settings.Save();
					UpdateToggles();
				}));
				UIElementCollection children = Toggles.Children;
				if (children[children.Count - 1] is FrameworkElement frameworkElement)
				{
					frameworkElement.ToolTip = "Не беспокоить: уведомления программ не показываются час. Таймер, звонки и батарея остаются";
				}
				Toggles.Children.Add(Toggle("\ue720", "Микрофон", (!item3.HasValue) ? "Нет" : (item3.Value.Item2 ? "Выключен" : "Включён"), item3.HasValue && !item3.Value.Item2, "#FF9F0A", delegate
				{
					SystemControl.ToggleMic();
					UpdateToggles();
				}));
				Toggles.Children.Add(Toggle("\ue7e8", "Питание", PowerTimer.Active ? (((PowerTimer.Mode == "sleep") ? "Сон в " : ((PowerTimer.Mode == "restart") ? "Перезагр. в " : "Выкл. в ")) + PowerTimer.At.Value.ToString("HH:mm")) : "Сон, выкл., таймер", PowerTimer.Active, "#FF9F0A", delegate
				{
					Hub.Island.Expand(Hub.Island.ControlP);
				}));
				Toggles.Children.Add(Toggle("\ue7f4", "Ожидание", "Экран-часы", on: false, null, delegate
				{
					Hub.Island.Collapse();
					Hub.Idle.Show();
				}));
				if (base.IsVisible)
				{
					Hub.Island.RefreshSize();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
		finally
		{
			_togglesBusy = false;
		}
	}

	private UIElement Toggle(string glyph, string label, string status, bool on, string color, Action click)
	{
		TextBlock textBlock = new TextBlock
		{
			Text = glyph,
			Style = (Style)FindResource("Icon"),
			FontSize = 15.0
		};
		Border border = new Border
		{
			Width = 40.0,
			Height = 40.0,
			CornerRadius = new CornerRadius(20.0),
			Child = textBlock,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		if (on && color != null)
		{
			border.Background = new SolidColorBrush(ThemeManager.C(color));
			textBlock.Foreground = Brushes.White;
		}
		else
		{
			border.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
			textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		}
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(border);
		stackPanel.Children.Add(new TextBlock
		{
			Text = label,
			Style = (Style)FindResource("T"),
			FontSize = 11.0,
			FontWeight = FontWeights.Medium,
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0),
			TextTrimming = TextTrimming.CharacterEllipsis,
			MaxWidth = 84.0
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = status,
			Style = (Style)FindResource("TFaint"),
			FontSize = 10.0,
			HorizontalAlignment = HorizontalAlignment.Center,
			TextTrimming = TextTrimming.CharacterEllipsis,
			MaxWidth = 84.0
		});
		Button button = new Button();
		button.Style = (Style)FindResource("Ghost");
		button.Content = stackPanel;
		button.Padding = new Thickness(2.0, 4.0, 2.0, 4.0);
		button.ToolTip = label;
		button.Click += delegate
		{
			click();
		};
		return button;
	}

	private void UpdateMusic()
	{
		MediaService media = Hub.Media;
		bool radioHere = RadioHere;
		if (radioHere)
		{
			SongTitle.Text = (IslandRadio.Current ?? IslandRadio.Last).Name;
			SongArtist.Text = Loc.T(IslandRadio.Loading ? "Подключаюсь к станции…" : "Радио · SomaFM");
		}
		else if (media.HasMedia)
		{
			SongTitle.Text = Loc.Raw(media.Title);
			SongArtist.Text = (string.IsNullOrEmpty(media.Artist) ? media.Source : Loc.Raw(media.Artist));
		}
		else
		{
			SongTitle.Text = "Ничего не играет";
			SongArtist.Text = "Включите музыку в любом плеере";
		}
		ArtBrush.ImageSource = media.Art;
		ArtImage.Visibility = ((media.Art == null || radioHere) ? Visibility.Collapsed : Visibility.Visible);
		HomeArtGlowBrush.ImageSource = ((Settings.Current.CoverMirror && media.HasMedia) ? media.Art : null);
		PlayIcon.Text = ((radioHere || media.IsPlaying) ? "\ue769" : "\ue768");
	}

	private void UpdateWeather()
	{
		WeatherService weather = Hub.Weather;
		if (weather.HasData)
		{
			WIcon.Kind = weather.Kind;
			WTemp.Text = WeatherService.Deg(weather.Temp);
			WDesc.Text = weather.Description + " · " + weather.City;
		}
	}

	private void UpdateRecent()
	{
		RecentItems.Children.Clear();
		List<ClipItem> list = Hub.Clipboard.History.Take(3).ToList();
		if (list.Count == 0)
		{
			RecentItems.Children.Add(new TextBlock
			{
				Style = (Style)FindResource("TFaint"),
				Text = "Пока пусто",
				VerticalAlignment = VerticalAlignment.Center
			});
			return;
		}
		foreach (ClipItem it in list)
		{
			FrameworkElement frameworkElement;
			if (it.IsImage)
			{
				frameworkElement = new Border
				{
					Width = 40.0,
					Height = 24.0,
					CornerRadius = new CornerRadius(5.0),
					Background = new ImageBrush(it.Image)
					{
						Stretch = Stretch.UniformToFill
					}
				};
			}
			else
			{
				string preview = it.Preview;
				frameworkElement = new TextBlock
				{
					Text = Loc.Raw((preview.Length > 16) ? (preview.Substring(0, 16) + "…") : preview),
					FontSize = 12.0,
					VerticalAlignment = VerticalAlignment.Center
				};
				((TextBlock)frameworkElement).SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
			}
			Button obj = new Button
			{
				Style = (Style)FindResource("Chip"),
				Content = frameworkElement,
				Margin = new Thickness(0.0, 0.0, 6.0, 0.0)
			};
			object toolTip;
			if (!it.IsImage)
			{
				string text = it.Text;
				toolTip = ((text != null && text.Length > 300) ? (it.Text.Substring(0, 300) + "…") : it.Text);
			}
			else
			{
				toolTip = "Картинка · " + it.TimeText;
			}
			obj.ToolTip = toolTip;
			obj.Padding = new Thickness(it.IsImage ? 4 : 10, 3.0, it.IsImage ? 4 : 10, 3.0);
			Button button = obj;
			button.Click += delegate
			{
				try
				{
					if (it.IsImage)
					{
						Hub.Clipboard.CopyItem(it);
					}
					else
					{
						Hub.Clipboard.SetText(it.Text);
					}
					Hub.Island.Collapse();
					Hub.Island.ShowActivity("", "#30D158", "Снова в буфере", it.IsImage ? "Картинка" : Loc.Raw((it.Preview.Length > 50) ? (it.Preview.Substring(0, 50) + "…") : it.Preview));
				}
				catch (Exception ex)
				{
					Log.Write(ex);
				}
			};
			RecentItems.Children.Add(button);
		}
	}

	private void ClipAll_Click(object s, RoutedEventArgs e)
	{
		Hub.Island.Expand(Hub.Island.ClipP);
	}

	public void UpdateVolume()
	{
		if (_vol.v >= 0.0)
		{
			ApplyVolume(_vol.v, _vol.muted, _vol.name);
		}
		int req = ++_volReq;
		Task.Run(delegate
		{
			(double v, bool muted, string name) snap = AudioDevices.Snapshot();
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				_vol = snap;
				if (req == _volReq)
				{
					ApplyVolume(snap.v, snap.muted, snap.name);
				}
			});
		});
	}

	private void ApplyVolume(double v, bool muted, string name)
	{
		_settingVol = true;
		HomeVol.Value = v;
		HomeVolText.Text = Math.Round(v * 100.0) + "%";
		_settingVol = false;
		VolIcon.Text = ((muted || v < 0.005) ? "\ue74f" : ((v < 0.34) ? "\ue993" : ((v < 0.67) ? "\ue994" : "\ue995")));
		DeviceName.Text = name ?? "Нет устройства";
		DeviceIcon.Text = (AudioDevices.IsHeadphones(name) ? "\ue7f6" : "\ue7f5");
	}

	private void HomeVol_Changed(object s, RoutedPropertyChangedEventArgs<double> e)
	{
		if (!_settingVol)
		{
			Hub.Audio?.Quiet();
			AudioVolume.Set01(HomeVol.Value);
			HomeVolText.Text = Math.Round(HomeVol.Value * 100.0) + "%";
			double value = HomeVol.Value;
			VolIcon.Text = ((value < 0.005) ? "\ue74f" : ((value < 0.34) ? "\ue993" : ((value < 0.67) ? "\ue994" : "\ue995")));
		}
	}

	public async void UpdateBrightness()
	{
		int? num = await MonitorBrightness.GetAsync();
		BlockBright.Visibility = ((!num.HasValue) ? Visibility.Collapsed : Visibility.Visible);
		if (num.HasValue)
		{
			_settingBright = true;
			HomeBright.Value = num.Value;
			_settingBright = false;
			HomeBrightText.Text = num.Value + "%";
		}
	}

	private void HomeBright_Changed(object s, RoutedPropertyChangedEventArgs<double> e)
	{
		HomeBrightText.Text = Math.Round(HomeBright.Value) + "%";
		if (!_settingBright)
		{
			MonitorBrightness.Set((int)Math.Round(HomeBright.Value));
		}
	}

	private void Mute_Click(object s, MouseButtonEventArgs e)
	{
		Hub.Audio?.Quiet();
		AudioDevices.ToggleMute();
		UpdateVolume();
	}

	private void Device_Click(object s, RoutedEventArgs e)
	{
		ContextMenu contextMenu = new ContextMenu
		{
			PlacementTarget = (UIElement)s,
			Placement = PlacementMode.Bottom
		};
		string item = AudioDevices.Default().id;
		foreach (var item3 in AudioDevices.List())
		{
			string id = item3.id;
			string item2 = item3.name;
			MenuItem menuItem = new MenuItem
			{
				Header = ((id == item) ? "✓  " : "     ") + item2
			};
			menuItem.Click += delegate
			{
				AudioDevices.SetDefault(id);
				UpdateVolume();
			};
			contextMenu.Items.Add(menuItem);
		}
		if (contextMenu.Items.Count == 0)
		{
			contextMenu.Items.Add(new MenuItem
			{
				Header = "Устройств не найдено",
				IsEnabled = false
			});
		}
		contextMenu.IsOpen = true;
	}

	private async void RunAfterCollapse(Action a, int delay = 260)
	{
		Hub.Island.Collapse();
		await Task.Delay(delay);
		await Hub.Island.Folded();
		a();
	}

	private void Area_Click(object s, RoutedEventArgs e)
	{
		RunAfterCollapse(Hub.Screen.SnipArea, 250);
	}

	private void Full_Click(object s, RoutedEventArgs e)
	{
		RunAfterCollapse(Hub.Screen.FullScreen, 450);
	}

	private void Ocr_Click(object s, RoutedEventArgs e)
	{
		RunAfterCollapse(Hub.Screen.TextFromScreen, 300);
	}

	private void Qr_Click(object s, RoutedEventArgs e)
	{
		Hub.Screen.QrToPhone();
	}

	private void Subs_Click(object s, RoutedEventArgs e)
	{
		Hub.Island.Collapse();
		LiveSubs.Toggle();
	}

	private void UpdateSubs(bool on)
	{
		SubsLabel.Text = (on ? "Выключить" : "Субтитры");
		SubsCircle.Background = new SolidColorBrush(ThemeManager.C(on ? "#FFD60A" : "#26FFD60A"));
		((TextBlock)SubsCircle.Child).Foreground = new SolidColorBrush(ThemeManager.C(on ? "#1C1C1E" : (ThemeManager.IsLight ? "#B38F00" : "#FFD60A")));
	}

	private void Pipette_Click(object s, RoutedEventArgs e)
	{
		RunAfterCollapse(Hub.Screen.PickColor, 250);
	}

	private void Clean_Click(object s, RoutedEventArgs e)
	{
		Hub.Screen.CleanClipboardText();
	}

	private void Record_Click(object s, RoutedEventArgs e)
	{
		RunAfterCollapse(Hub.Recorder.Toggle, 300);
	}

	private void Command_Click(object s, RoutedEventArgs e)
	{
		Hub.Island.OpenLauncher();
	}

	private void Timer_Click(object s, RoutedEventArgs e)
	{
		Hub.Island.Expand(Hub.Island.TimerP);
	}

	private void Game_Click(object s, RoutedEventArgs e)
	{
		Hub.Island.OpenGame();
	}

	private void MusicCard_Click(object s, RoutedEventArgs e)
	{
		Hub.Island.Expand(Hub.Island.Music);
	}

	private void WeatherCard_Click(object s, RoutedEventArgs e)
	{
		Hub.Island.Expand(Hub.Island.WeatherP);
	}

	private void Prev_Click(object s, RoutedEventArgs e)
	{
		if (RadioHere)
		{
			IslandRadio.Step(-1);
		}
		else
		{
			Hub.Media.Previous();
		}
		e.Handled = true;
	}

	private void Play_Click(object s, RoutedEventArgs e)
	{
		if (RadioHere || !Hub.Media.HasMedia)
		{
			IslandRadio.Toggle();
		}
		else
		{
			Hub.Media.PlayPause();
		}
		e.Handled = true;
	}

	private void Next_Click(object s, RoutedEventArgs e)
	{
		if (RadioHere)
		{
			IslandRadio.Step(1);
		}
		else
		{
			Hub.Media.Next();
		}
		e.Handled = true;
	}

	private void FavScroll_Wheel(object s, MouseWheelEventArgs e)
	{
		if (!(FavScroll.ScrollableWidth <= 0.0))
		{
			FavScroll.ScrollToHorizontalOffset(FavScroll.HorizontalOffset - (double)(Math.Sign(e.Delta) * 70));
			e.Handled = true;
		}
	}

	private void LoadFavs()
	{
		List<AppEntry> list = Hub.Apps.Favorites();
		Favs.ItemsSource = list;
		FavScroll.ToolTip = ((list.Count > 5) ? "Листайте колёсиком мыши" : null);
		FavHint.Visibility = ((list.Count != 0) ? Visibility.Collapsed : Visibility.Visible);
	}

	private void Fav_Click(object s, RoutedEventArgs e)
	{
		if ((s as FrameworkElement)?.Tag is AppEntry appEntry)
		{
			Hub.Island.Collapse();
			AppIndex.Launch(appEntry.Path);
		}
	}

	private void Fav_RightClick(object s, MouseButtonEventArgs e)
	{
		if ((s as FrameworkElement)?.Tag is AppEntry appEntry)
		{
			Settings.Current.FavoriteApps.Remove(appEntry.Fav ?? appEntry.Path);
			Settings.Save();
			LoadFavs();
			e.Handled = true;
		}
	}

	private void AddFav_Click(object s, RoutedEventArgs e)
	{
		_adding = !_adding;
		AddPanel.Visibility = ((!_adding) ? Visibility.Collapsed : Visibility.Visible);
		AddBox.Text = "";
		AddResults.ItemsSource = null;
		Hub.Island.RefreshSize();
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			Hub.Island?.RefreshSizeIfNeeded();
		}, DispatcherPriority.Loaded);
		if (_adding)
		{
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				AddBox.Focus();
			}, DispatcherPriority.Input);
		}
	}

	private void AddBox_TextChanged(object s, TextChangedEventArgs e)
	{
		AddResults.ItemsSource = Hub.Apps.Search(AddBox.Text).Take(8).ToList();
		Hub.Island.RefreshSize();
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			Hub.Island?.RefreshSizeIfNeeded();
		}, DispatcherPriority.Loaded);
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			Hub.Island?.RefreshSizeIfNeeded();
		}, DispatcherPriority.ApplicationIdle);
	}

	private void AddBox_KeyDown(object s, KeyEventArgs e)
	{
		if (e.Key == Key.Return && AddResults.Items.Count > 0)
		{
			AddApp((AppEntry)AddResults.Items[0]);
			e.Handled = true;
		}
	}

	private void AddResult_Click(object s, RoutedEventArgs e)
	{
		if ((s as FrameworkElement)?.Tag is AppEntry a)
		{
			AddApp(a);
		}
	}

	private void AddApp(AppEntry a)
	{
		if (!Settings.Current.FavoriteApps.Contains(a.Path) && Settings.Current.FavoriteApps.Count < 12)
		{
			Settings.Current.FavoriteApps.Add(a.Path);
			Settings.Save();
		}
		_adding = false;
		AddPanel.Visibility = Visibility.Collapsed;
		LoadFavs();
		Hub.Island.RefreshSize();
	}
}
