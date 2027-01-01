using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AxelIsland;

public partial class MusicPage : UserControl, IIslandPage
{
	public static bool ForceListen;

	private bool _listenBuilt;

	private bool _radioTab;

	private TextBox _query;

	private StackPanel _servicesView;

	private StackPanel _radioList;

	private ScrollViewer _radioView;

	private Button _tabServices;

	private Button _tabRadio;

	private TextBlock _hint;

	private Brush _artOrig;

	private object _artChildOrig;

	private AudioPulse _beat;

	private readonly DispatcherTimer _beatT = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(33L)
	};

	private double _bAvg;

	private DateTime _lastRing;

	private bool _beatHooked;

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(200L)
	};

	private bool _seeking;

	private bool _settingVolume;

	private int _lastIdx = -2;

	private bool _playerVol;

	private bool _shown;

	private string _volFor;

	private string _srcKey;

	private static bool RadioMode
	{
		get
		{
			if (IslandRadio.Active || (IslandRadio.Error != null && IslandRadio.Current != null && !Hub.Media.HasMedia))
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

	public string Title => "Музыка";

	public Size PageSize => new Size(720.0, (Hub.Media.Sources().Count > 1) ? 340 : 304);

	private void InitListen()
	{
		IslandRadio.Changed += delegate
		{
			if (_shown)
			{
				UpdateInfo();
				RefreshRadioList();
			}
		};
	}

	private bool FillRadio()
	{
		if (_artOrig == null)
		{
			_artOrig = ArtImage.Background;
			_artChildOrig = ArtImage.Child;
		}
		if (!RadioMode)
		{
			if (ArtImage.Background != _artOrig)
			{
				ArtImage.Background = _artOrig;
				ArtImage.Child = (UIElement)_artChildOrig;
			}
			return false;
		}
		IslandRadio.Station station = IslandRadio.Current ?? IslandRadio.Last;
		Color startColor = ThemeManager.C(station.Color);
		SongTitle.Text = station.Name;
		SongArtist.Text = (IslandRadio.Loading ? Loc.T("Подключаюсь к станции…") : (IslandRadio.Error ?? Loc.T(station.Genre)));
		SongSource.Text = Loc.T(IslandRadio.Playing ? "Радио · SomaFM · в эфире" : "Радио · SomaFM");
		LinearGradientBrush background = new LinearGradientBrush(startColor, Color.FromRgb((byte)(startColor.R / 3), (byte)(startColor.G / 3), (byte)(startColor.B / 3)), 45.0);
		ArtImage.Background = background;
		ArtImage.Child = new TextBlock
		{
			Text = "\uec05",
			FontFamily = (FontFamily)FindResource("IconFont"),
			FontSize = 30.0,
			Foreground = Brushes.White,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		ArtImage.Visibility = Visibility.Visible;
		ArtGlowBrush.ImageSource = null;
		PlayIcon.Text = (IslandRadio.Active ? "\ue769" : "\ue768");
		PosText.Text = "";
		RemText.Text = "";
		Progress.Value = 0.0;
		Progress.IsHitTestVisible = false;
		Progress.Opacity = 0.2;
		Progress.ToolTip = null;
		Sources.Visibility = Visibility.Collapsed;
		return true;
	}

	private void ShowListen(bool on)
	{
		ListenHost.Visibility = ((!on) ? Visibility.Collapsed : Visibility.Visible);
		if (on)
		{
			SyncedPanel.Visibility = Visibility.Collapsed;
			PlainScroll.Visibility = Visibility.Collapsed;
			NoLyrics.Visibility = Visibility.Collapsed;
			if (!_listenBuilt)
			{
				BuildListen();
				_listenBuilt = true;
				_radioTab = IslandRadio.Active;
			}
			SetTab(_radioTab);
		}
	}

	private void BuildListen()
	{
		Grid grid = new Grid();
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid.RowDefinitions.Add(new RowDefinition());
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
		};
		_tabServices = Ui.Chip(this, Loc.T("Найти музыку"), delegate
		{
			SetTab(radio: false);
		});
		_tabRadio = Ui.Chip(this, Loc.T("Радио"), delegate
		{
			SetTab(radio: true);
		});
		Button[] array = new Button[2] { _tabServices, _tabRadio };
		foreach (Button button in array)
		{
			button.Margin = new Thickness(0.0, 0.0, 6.0, 0.0);
			button.Padding = new Thickness(11.0, 3.0, 11.0, 3.0);
			stackPanel.Children.Add(button);
		}
		grid.Children.Add(stackPanel);
		_servicesView = new StackPanel();
		_query = new TextBox
		{
			Tag = Loc.T("Песня или исполнитель"),
			Padding = new Thickness(12.0, 0.0, 12.0, 0.0),
			Height = 34.0,
			FontSize = 12.5,
			VerticalContentAlignment = VerticalAlignment.Center
		};
		_query.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Return)
			{
				IslandRadio.Open(IslandRadio.Services.FirstOrDefault((IslandRadio.Service x) => x.Id == Settings.Current.MusicService) ?? IslandRadio.Services[0], _query.Text);
				Hub.Island.Collapse();
				e.Handled = true;
			}
		};
		Grid grid2 = new Grid();
		grid2.ColumnDefinitions.Add(new ColumnDefinition());
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid2.Children.Add(_query);
		Button button2 = Ui.Chip(this, "", delegate
		{
			IslandRadio.OpenMyMusic();
			Hub.Island.Collapse();
		});
		button2.Content = new TextBlock
		{
			Text = "\ue8b7",
			FontFamily = (FontFamily)FindResource("IconFont"),
			FontSize = 14.0
		};
		((TextBlock)button2.Content).SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		button2.Width = 34.0;
		button2.Height = 34.0;
		button2.Padding = new Thickness(0.0);
		button2.Margin = new Thickness(6.0, 0.0, 0.0, 0.0);
		button2.ToolTip = Loc.T("Открыть папку «Музыка» со своими файлами");
		Grid.SetColumn(button2, 1);
		grid2.Children.Add(button2);
		_servicesView.Children.Add(grid2);
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 9.0, 0.0, 0.0)
		};
		IslandRadio.Service[] services = IslandRadio.Services;
		foreach (IslandRadio.Service service in services)
		{
			IslandRadio.Service svc = service;
			wrapPanel.Children.Add(ServiceChip(svc.Name, svc.Color, delegate
			{
				IslandRadio.Open(svc, _query.Text);
				Hub.Island.Collapse();
			}));
		}
		_servicesView.Children.Add(wrapPanel);
		_hint = new TextBlock();
		Grid.SetRow(_servicesView, 1);
		grid.Children.Add(_servicesView);
		_radioList = new StackPanel();
		_radioView = new ScrollViewer
		{
			Content = _radioList,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto
		};
		Grid.SetRow(_radioView, 1);
		grid.Children.Add(_radioView);
		RefreshRadioList();
		ListenHost.Children.Add(grid);
	}

	private Button ServiceChip(string name, string color, Action click)
	{
		Button button = Ui.Chip(this, "", delegate
		{
			click();
		});
		button.Margin = new Thickness(0.0, 0.0, 5.0, 5.0);
		button.Padding = new Thickness(8.0, 3.0, 9.0, 3.0);
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		if (color != null)
		{
			stackPanel.Children.Add(new Ellipse
			{
				Width = 7.0,
				Height = 7.0,
				Fill = new SolidColorBrush(ThemeManager.C(color)),
				Margin = new Thickness(0.0, 0.0, 6.0, 0.0),
				VerticalAlignment = VerticalAlignment.Center
			});
		}
		else
		{
			stackPanel.Children.Add(new TextBlock
			{
				Text = "\ue8b7",
				FontFamily = (FontFamily)FindResource("IconFont"),
				FontSize = 11.0,
				Margin = new Thickness(0.0, 0.0, 6.0, 0.0),
				VerticalAlignment = VerticalAlignment.Center,
				Foreground = (Brush)FindResource("FgDimBrush")
			});
		}
		TextBlock textBlock = new TextBlock
		{
			Text = name,
			FontSize = 12.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		stackPanel.Children.Add(textBlock);
		button.Content = stackPanel;
		return button;
	}

	private void SetTab(bool radio)
	{
		_radioTab = radio;
		if (_tabServices != null)
		{
			_servicesView.Visibility = (radio ? Visibility.Collapsed : Visibility.Visible);
			_radioView.Visibility = ((!radio) ? Visibility.Collapsed : Visibility.Visible);
			_tabServices.SetResourceReference(Control.BackgroundProperty, radio ? "CardBrush" : "CardStrongBrush");
			_tabRadio.SetResourceReference(Control.BackgroundProperty, radio ? "CardStrongBrush" : "CardBrush");
			IslandRadio.Service service = IslandRadio.Services.FirstOrDefault((IslandRadio.Service x) => x.Id == Settings.Current.MusicService) ?? IslandRadio.Services[0];
			_query.Tag = Loc.T("Найти песню или артиста");
			_query.ToolTip = Loc.T("Enter ищет в ") + service.Name;
		}
	}

	private void RefreshRadioList()
	{
		if (_radioList == null)
		{
			return;
		}
		_radioList.Children.Clear();
		IslandRadio.Station[] all = IslandRadio.All;
		foreach (IslandRadio.Station station in all)
		{
			IslandRadio.Station s = station;
			bool flag = IslandRadio.Current == s && IslandRadio.Active;
			Border row = new Border
			{
				CornerRadius = new CornerRadius(10.0),
				Padding = new Thickness(8.0, 5.0, 8.0, 5.0),
				Margin = new Thickness(0.0, 0.0, 0.0, 2.0),
				Cursor = Cursors.Hand,
				Background = Brushes.Transparent
			};
			if (flag)
			{
				row.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
			}
			row.MouseEnter += delegate
			{
				if (!(IslandRadio.Current == s) || !IslandRadio.Active)
				{
					row.SetResourceReference(Border.BackgroundProperty, "CardHoverBrush");
				}
			};
			row.MouseLeave += delegate
			{
				if (!(IslandRadio.Current == s) || !IslandRadio.Active)
				{
					row.Background = Brushes.Transparent;
				}
			};
			row.MouseLeftButtonUp += delegate
			{
				if (IslandRadio.Current == s && IslandRadio.Active)
				{
					IslandRadio.Stop();
				}
				else
				{
					IslandRadio.Play(s);
				}
			};
			Grid grid = new Grid();
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(20.0)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			FrameworkElement element = (flag ? ((FrameworkElement)new TextBlock
			{
				Text = (IslandRadio.Loading ? "\ue895" : "\ue769"),
				FontFamily = (FontFamily)FindResource("IconFont"),
				FontSize = 11.0,
				Foreground = new SolidColorBrush(ThemeManager.C(s.Color)),
				VerticalAlignment = VerticalAlignment.Center
			}) : ((FrameworkElement)new Ellipse
			{
				Width = 8.0,
				Height = 8.0,
				Fill = new SolidColorBrush(ThemeManager.C(s.Color)),
				VerticalAlignment = VerticalAlignment.Center,
				HorizontalAlignment = HorizontalAlignment.Left
			}));
			grid.Children.Add(element);
			TextBlock textBlock = new TextBlock
			{
				Text = s.Name,
				FontSize = 12.5,
				FontWeight = (flag ? FontWeights.SemiBold : FontWeights.Normal),
				VerticalAlignment = VerticalAlignment.Center
			};
			textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
			Grid.SetColumn(textBlock, 1);
			grid.Children.Add(textBlock);
			TextBlock textBlock2 = new TextBlock
			{
				Text = Loc.T(s.Genre),
				FontSize = 11.0,
				Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
				TextTrimming = TextTrimming.CharacterEllipsis,
				VerticalAlignment = VerticalAlignment.Center
			};
			textBlock2.SetResourceReference(TextBlock.ForegroundProperty, "FgFaintBrush");
			Grid.SetColumn(textBlock2, 2);
			grid.Children.Add(textBlock2);
			row.Child = grid;
			_radioList.Children.Add(row);
			if (flag)
			{
				row.Loaded += delegate
				{
					row.BringIntoView();
				};
			}
		}
	}

	private void UpdateBeat()
	{
		bool flag = _shown && base.IsVisible && !Perf.Eco && ((Hub.Media.HasMedia && Hub.Media.IsPlaying) || IslandRadio.Playing);
		if (!_beatHooked)
		{
			_beatT.Tick += delegate
			{
				BeatTick();
			};
			_beatHooked = true;
		}
		Wave.Active = flag;
		if (flag && _beat == null)
		{
			_beat = new AudioPulse();
			_beat.Start();
			_beatT.Start();
		}
		else if (!flag && _beat != null)
		{
			_beatT.Stop();
			_beat.Stop();
			_beat = null;
			BeatLayer.Children.Clear();
			for (int i = 0; i < 16; i++)
			{
				Wave.Step(0.0);
			}
		}
		else if (!flag)
		{
			for (int j = 0; j < 16; j++)
			{
				Wave.Step(0.0);
			}
		}
	}

	private void BeatTick()
	{
		if (_beat != null)
		{
			double rms = _beat.Rms;
			Wave.Progress = (RadioMode ? 1.0 : ((Progress.Maximum > 1.0) ? (Progress.Value / Progress.Maximum) : 0.0));
			Wave.Step(rms);
			_bAvg = _bAvg * 0.95 + rms * 0.05;
			if (Settings.Current.BeatCircles && rms > _bAvg * 1.4 && rms > 0.03 && (DateTime.Now - _lastRing).TotalMilliseconds > 230.0)
			{
				_lastRing = DateTime.Now;
				Ring(Math.Clamp(rms * 2.5, 0.35, 1.0));
			}
		}
	}

	public void Ring(double strength)
	{
		Color color = ((!RadioMode) ? ((Hub.Media.Art == null) ? ThemeManager.C("#BF7BFF") : (AudioPulse.DominantColor(Hub.Media.Art) ?? ThemeManager.C("#BF7BFF"))) : ThemeManager.C((IslandRadio.Current ?? IslandRadio.Last).Color));
		Rectangle r = new Rectangle
		{
			Width = 76.0,
			Height = 76.0,
			RadiusX = 16.0,
			RadiusY = 16.0,
			Stroke = new SolidColorBrush(color),
			StrokeThickness = 2.2,
			RenderTransformOrigin = new Point(0.5, 0.5)
		};
		ScaleTransform scaleTransform = new ScaleTransform(1.0, 1.0);
		r.RenderTransform = scaleTransform;
		BeatLayer.Children.Add(r);
		TimeSpan timeSpan = TimeSpan.FromMilliseconds(900L);
		double toValue = 1.35 + strength * 0.55;
		CubicEase easingFunction = new CubicEase
		{
			EasingMode = EasingMode.EaseOut
		};
		scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, toValue, timeSpan)
		{
			EasingFunction = easingFunction
		});
		scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, toValue, timeSpan)
		{
			EasingFunction = easingFunction
		});
		DoubleAnimation doubleAnimation = new DoubleAnimation(0.55 + strength * 0.4, 0.0, timeSpan);
		doubleAnimation.Completed += delegate
		{
			BeatLayer.Children.Remove(r);
		};
		r.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
	}

	public MusicPage()
	{
		InitializeComponent();
		if (Perf.Lite)
		{
			ArtGlow.Effect = null;
			ArtGlow.Visibility = Visibility.Collapsed;
		}
		_t.Tick += delegate
		{
			Tick();
		};
		Progress.AddHandler(UIElement.PreviewMouseDownEvent, new MouseButtonEventHandler(Progress_MouseDown), handledEventsToo: true);
		Progress.AddHandler(UIElement.PreviewMouseUpEvent, new MouseButtonEventHandler(Progress_MouseUp), handledEventsToo: true);
		Hub.Media.Changed += delegate
		{
			if (_shown)
			{
				UpdateInfo();
			}
		};
		Hub.Media.LyricsChanged += delegate
		{
			_lastIdx = -2;
			if (_shown)
			{
				UpdateLyrics();
			}
		};
		InitListen();
		SliderDrag.Wheel((Grid)((Grid)Volume.Parent).Parent, Volume);
	}

	public void OnShown()
	{
		_shown = true;
		UpdateInfo();
		ShowVolume();
		_lastIdx = -2;
		UpdateLyrics();
		_t.Start();
		base.Dispatcher.BeginInvoke(new Action(UpdateBeat), DispatcherPriority.Background);
	}

	public void OnHidden()
	{
		_shown = false;
		_t.Stop();
		UpdateBeat();
	}

	private void UpdateInfo()
	{
		MediaService media = Hub.Media;
		UpdateBeat();
		if (FillRadio())
		{
			ShowVolume();
			UpdateLyrics();
			return;
		}
		SongTitle.Text = (media.HasMedia ? Loc.Raw(media.Title) : "Ничего не играет");
		SongArtist.Text = (media.HasMedia ? Loc.Raw(media.Artist) : "Включите музыку в любом плеере");
		SongSource.Text = media.Source;
		ArtBrush.ImageSource = media.Art;
		ArtGlowBrush.ImageSource = (Settings.Current.CoverMirror ? media.Art : null);
		BuildSources();
		if (_volFor != "player:" + media.SourceId)
		{
			ShowVolume();
		}
		ArtImage.Visibility = ((media.Art == null) ? Visibility.Collapsed : Visibility.Visible);
		PlayIcon.Text = (media.IsPlaying ? "\ue769" : "\ue768");
		Tick();
	}

	private void Tick()
	{
		MediaService media = Hub.Media;
		if (RadioMode)
		{
			UpdateLyrics();
			return;
		}
		TimeSpan timeSpan = (media.HasMedia ? media.Position : TimeSpan.Zero);
		TimeSpan timeSpan2 = (media.HasMedia ? media.Duration : TimeSpan.Zero);
		if (!_seeking)
		{
			Progress.Maximum = Math.Max(1.0, timeSpan2.TotalSeconds);
			Progress.Value = ((timeSpan2 <= TimeSpan.Zero) ? 0.0 : Math.Min(timeSpan.TotalSeconds, Progress.Maximum));
		}
		PosText.Text = Fmt.Time(_seeking ? TimeSpan.FromSeconds(Progress.Value) : timeSpan);
		RemText.Text = ((timeSpan2 <= TimeSpan.Zero) ? "" : ("-" + Fmt.Time(timeSpan2 - (_seeking ? TimeSpan.FromSeconds(Progress.Value) : timeSpan))));
		Progress.IsHitTestVisible = !media.NoTimeline && media.CanSeek;
		Progress.ToolTip = ((media.CanSeek && !media.NoTimeline) ? null : Loc.T("Этот плеер не даёт перематывать — перемотайте в самом плеере"));
		Progress.Opacity = ((!media.NoTimeline) ? 1.0 : ((timeSpan2 > TimeSpan.Zero) ? 0.6 : 0.25));
		UpdateLyrics();
	}

	private void UpdateLyrics()
	{
		MediaService media = Hub.Media;
		List<LyricLine> lines = media.Lyrics;
		bool flag = !media.HasMedia || RadioMode || ForceListen;
		ShowListen(flag);
		if (flag)
		{
			return;
		}
		if (lines == null || lines.Count == 0)
		{
			SyncedPanel.Visibility = Visibility.Collapsed;
			PlainScroll.Visibility = Visibility.Collapsed;
			NoLyrics.Visibility = Visibility.Visible;
			NoLyricsText.Text = ((!media.HasMedia) ? "Текст песни появится здесь" : (media.LyricsLoading ? "Ищу текст песни…" : "Текст для этой песни не найден"));
			return;
		}
		NoLyrics.Visibility = Visibility.Collapsed;
		if (!media.LyricsSynced)
		{
			SyncedPanel.Visibility = Visibility.Collapsed;
			PlainScroll.Visibility = Visibility.Visible;
			PlainText.Text = string.Join("\n", lines.Select((LyricLine l) => l.Text));
			return;
		}
		PlainScroll.Visibility = Visibility.Collapsed;
		SyncedPanel.Visibility = Visibility.Visible;
		int num = media.CurrentLyricIndex();
		if (num != _lastIdx)
		{
			_lastIdx = num;
			LPrev.Text = L(num - 1);
			LCur.Text = ((num < 0) ? "♪" : L(num));
			LNext1.Text = L(num + 1);
			LNext2.Text = L(num + 2);
			TranslateTransform translateTransform = new TranslateTransform();
			SyncedPanel.RenderTransform = translateTransform;
			translateTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14.0, 0.0, TimeSpan.FromMilliseconds(300L))
			{
				EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseOut
				}
			});
			LCur.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.3, 1.0, TimeSpan.FromMilliseconds(300L)));
		}
		string L(int i)
		{
			if (i < 0 || i >= lines.Count)
			{
				return "";
			}
			if (!string.IsNullOrWhiteSpace(lines[i].Text))
			{
				return lines[i].Text;
			}
			return "♪";
		}
	}

	private void Progress_MouseDown(object s, MouseButtonEventArgs e)
	{
		_seeking = true;
	}

	private void Progress_MouseUp(object s, MouseButtonEventArgs e)
	{
		if (_seeking)
		{
			TimeSpan to = TimeSpan.FromSeconds(Progress.Value);
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				Hub.Media.Seek(to);
				_seeking = false;
				_lastIdx = -2;
			}, DispatcherPriority.Background);
		}
	}

	private void Volume_Changed(object s, RoutedPropertyChangedEventArgs<double> e)
	{
		if (!_settingVolume)
		{
			if (RadioMode)
			{
				IslandRadio.Volume = Volume.Value;
				VolText.Text = Loc.T("Радио") + $" · {Math.Round(Volume.Value * 100.0)}%";
			}
			else if (_playerVol)
			{
				PlayerVolume.Set(Hub.Media.SourceId, Volume.Value);
				VolText.Text = $"{Hub.Media.Source} · {Math.Round(Volume.Value * 100.0)}%";
			}
			else
			{
				Hub.Audio?.Quiet();
				AudioVolume.Set01(Volume.Value);
				VolText.Text = $"Общая · {Math.Round(Volume.Value * 100.0)}%";
			}
		}
	}

	public void ShowVolume()
	{
		_settingVolume = true;
		_volFor = (RadioMode ? "radio" : ("player:" + Hub.Media.SourceId));
		if (RadioMode)
		{
			Volume.Value = IslandRadio.Volume;
			VolText.Text = Loc.T("Радио") + $" · {Math.Round(IslandRadio.Volume * 100.0)}%";
			_settingVolume = false;
			return;
		}
		double num = -1.0;
		if (_playerVol)
		{
			num = PlayerVolume.Get(Hub.Media.SourceId);
		}
		if (num < 0.0)
		{
			_playerVol = false;
			num = AudioVolume.Get01();
		}
		Volume.Value = num;
		VolText.Text = (_playerVol ? Hub.Media.Source : "Общая") + $" · {Math.Round(num * 100.0)}%";
		_settingVolume = false;
	}

	private void VolMode_Click(object s, MouseButtonEventArgs e)
	{
		if (!RadioMode)
		{
			_playerVol = !_playerVol;
			if (_playerVol && PlayerVolume.Get(Hub.Media.SourceId) < 0.0)
			{
				_playerVol = false;
				VolText.Text = "Плеер молчит — только общая";
			}
			else
			{
				ShowVolume();
			}
		}
	}

	private void BuildSources()
	{
		List<(string, string, bool)> list = Hub.Media.Sources();
		string text2 = string.Join("|", list.Select<(string, string, bool), string>(((string id, string name, bool playing) x) => x.id)) + "#" + Settings.Current.PlayerSource + "#" + Hub.Media.SourceId;
		if (text2 == _srcKey)
		{
			return;
		}
		_srcKey = text2;
		Sources.Children.Clear();
		if (list.Count < 2 && string.IsNullOrEmpty(Settings.Current.PlayerSource))
		{
			Sources.Visibility = Visibility.Collapsed;
			return;
		}
		Sources.Visibility = Visibility.Visible;
		Add("", "Авто");
		foreach (var (id2, text3, flag) in list)
		{
			Add(id2, (flag ? "▶ " : "") + text3);
		}
		void Add(string id, string text)
		{
			bool num = (Settings.Current.PlayerSource ?? "") == (id ?? "");
			Button button = Ui.Chip(this, text, delegate
			{
				Hub.Media.Choose(id);
				_srcKey = null;
				UpdateInfo();
			});
			button.Margin = new Thickness(3.0, 0.0, 3.0, 4.0);
			button.Padding = new Thickness(10.0, 3.0, 10.0, 3.0);
			if (num)
			{
				button.SetResourceReference(Control.BackgroundProperty, "CardStrongBrush");
			}
			Sources.Children.Add(button);
		}
	}

	private void Prev_Click(object s, RoutedEventArgs e) => PreviousTrack();

	internal static void PreviousTrack()
	{
		if (RadioMode)
		{
			IslandRadio.Step(-1);
		}
		else
		{
			Hub.Media.Previous();
		}
	}

	private void Play_Click(object s, RoutedEventArgs e) => TogglePlayback();

	internal static void TogglePlayback()
	{
		if (RadioMode || !Hub.Media.HasMedia)
		{
			IslandRadio.Toggle();
		}
		else
		{
			Hub.Media.PlayPause();
		}
	}

	private void Next_Click(object s, RoutedEventArgs e) => NextTrack();

	internal static void NextTrack()
	{
		if (RadioMode)
		{
			IslandRadio.Step(1);
		}
		else
		{
			Hub.Media.Next();
		}
	}
}
