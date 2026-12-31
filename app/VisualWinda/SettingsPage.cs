using System;
using System.CodeDom.Compiler;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace VisualWinda;

public partial class SettingsPage : System.Windows.Controls.UserControl, IIslandPage
{
	private sealed class CardWidth : IValueConverter
	{
		public object Convert(object v, Type t, object p, CultureInfo c)
		{
			return Math.Max(200.0, Math.Min(480.0, ((v is double num) ? num : 480.0) - 8.0));
		}

		public object ConvertBack(object v, Type t, object p, CultureInfo c)
		{
			throw new NotSupportedException();
		}
	}

	private sealed class Hit
	{
		public string Page;

		public string PageTitle;

		public string Card;

		public List<string> Lines = new List<string>();

		public string Hints = "";

		public bool InMore;
	}

	private sealed class Ellipse2 : FrameworkElement
	{
		private readonly System.Windows.Media.Brush _b;

		public Ellipse2(System.Windows.Media.Color c)
		{
			_b = new SolidColorBrush(c);
			base.Width = 5.0;
			base.Height = 5.0;
			base.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			base.Margin = new Thickness(7.0, 0.0, 0.0, 0.0);
		}

		protected override void OnRender(DrawingContext dc)
		{
			dc.DrawEllipse(_b, null, new System.Windows.Point(base.ActualWidth / 2.0, base.ActualHeight / 2.0), base.ActualWidth / 2.0, base.ActualHeight / 2.0);
		}
	}



	private static readonly HashSet<string> Acr = new HashSet<string> { "ИИ", "ПК", "СМС", "ОС", "VPN", "FPS", "WASD", "USB", "AI", "QR" };

	private static readonly Dictionary<string, string> Names = new Dictionary<string, string>
	{
		["IPHONE"] = "iPhone",
		["WINDOWS"] = "Windows",
		["TELEGRAM"] = "Telegram",
		["GOOGLE"] = "Google",
		["ANDROID"] = "Android",
		["CLAUDE"] = "Claude",
		["DISCORD"] = "Discord",
		["SPOTIFY"] = "Spotify",
		["YOUTUBE"] = "YouTube",
		["STEAM"] = "Steam",
		["PRO"] = "Pro"
	};

	private static readonly HashSet<string> Standalone = new HashSet<string> { "BehaviorExtra", "HotkeysBox", "DictateBox", "WakeBox", "MineBox", "GameModeBox", "PanelExtra" };

	private string _cfgSaid;

	private ConfigShare.Saved _cfgName;

	private static readonly Dictionary<string, BitmapSource> _wallPrev = new Dictionary<string, BitmapSource>();

	private static bool _liveHooked;

	private static bool _libHooked;

	private string _capKey;

	private string _capMsg;

	private Window _capWin;

	private readonly HashSet<string> _moreOpen = new HashSet<string>();

	private readonly Dictionary<string, Action> _moreExpand = new Dictionary<string, Action>();

	private bool _resetArmed;

	private long _resetAt;

	private readonly StackPanel _mineBox = new StackPanel
	{
		Name = "MineBox"
	};

	private MyCommand _mineEdit;

	private int _mineAt = -1;

	private string _mineAdd;

	private string _mineText = "";

	private string _mineNote;

	private long _mineSure;

	private readonly Dictionary<string, (System.Windows.Controls.RadioButton nav, Action<StackPanel> build)> _extra = new Dictionary<string, (System.Windows.Controls.RadioButton, Action<StackPanel>)>();

	private string _extraId;

	private FriendsView _friendsView;

	private WrapPanel _colors;

	private WrapPanel _textColors;

	private static readonly string[] TextHex = new string[9] { "#FFFFFF", "#FFD60A", "#FF9F0A", "#FF6482", "#BF5AF2", "#64D2FF", "#30D158", "#A2845E", "#1C1C1E" };

	private bool _proHooked;

	private bool _proChecking;

	private string _proNote;

	private TextBlock _proState;

	private TextBlock _proSub;

	private System.Windows.Controls.Button _proRetry;

	private readonly StackPanel _voiceLock = new StackPanel();

	private readonly List<(System.Windows.Controls.Panel panel, int at, string feature, bool all)> _gates = new List<(System.Windows.Controls.Panel, int, string, bool)>();

	private bool _lockBtn;

	private static readonly ConditionalWeakTable<UIElement, string> _gateWhat = new ConditionalWeakTable<UIElement, string>();

	private static string _buyId;

	private static string _buyUrl;

	private static string _buyError;

	private static bool _buyAgree;

	private static string _mailPlan;

	private static string _buyMail = "";

	private static int _mailPrice;

	private static bool _buyBusy;

	private static bool _codeOpen;

	private static bool _codeBusy;

	private static string _codeText = "";

	private static string _codeError;

	private static string _proCode;

	private static bool _proCodeTg;

	private static bool _codeCopied;

	private static DateTime _buyAt;

	private StackPanel _buyBox;

	private StackPanel _codeBox;

	private DispatcherTimer _buyTimer;

	private static readonly System.Windows.Media.Brush Red = Frozen("#FF6961");

	private List<Hit> _index;

	private static readonly Dictionary<string, string[]> Syn;

	private static readonly HashSet<string> Stop;

	private static readonly string[] Verbs;

	private static readonly string En;

	private static readonly string Ru;

	private bool _remoteQr;

	private bool _remoteBusy;

	private bool _remoteHooked;

	private string _remoteErr;

	private TextBlock _remoteState;

	private CatState _petPreview;

	private bool _loading;

	private readonly StackPanel _wakeBox = new StackPanel
	{
		Name = "WakeBox"
	};

	private TextBlock _wakeState;

	private readonly StackPanel _turboBox = new StackPanel();

	private bool _aboutResetArmed;

	public string Title => "Настройки";

	public System.Windows.Size PageSize => new System.Windows.Size(820.0, 520.0);

	private static string Pretty(string t)
	{
		if (string.IsNullOrEmpty(t) || t.Any(char.IsLower))
		{
			return t;
		}
		string[] array = t.Split(' ');
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i];
			string text2 = text.Trim('(', ')', '«', '»', ',', '.', ':', '—', '·');
			if (text2.Length != 0)
			{
				string value;
				string text3 = (Acr.Contains(text2) ? text2 : ((!Names.TryGetValue(text2, out value)) ? text2.ToLowerInvariant() : value));
				if ((i == 0 || text.StartsWith("«")) && !Acr.Contains(text2) && !Names.ContainsKey(text2))
				{
					char reference = char.ToUpperInvariant(text3[0]);
					text3 = string.Concat(new ReadOnlySpan<char>(ref reference), text3.Substring(1));
				}
				array[i] = text.Replace(text2, text3);
			}
		}
		return string.Join(" ", array);
	}

	private bool IsCard(UIElement e)
	{
		if (e is Border border)
		{
			if (!"vwcard".Equals(border.Tag))
			{
				return border.Style == (Style)FindResource("Card");
			}
			return true;
		}
		return false;
	}

	private void Cardify(System.Windows.Controls.Panel p)
	{
		if (p == null || p.Children.Count == 0)
		{
			return;
		}
		Style sec = (Style)FindResource("TSection");
		List<UIElement> flat = new List<UIElement>();
		List<UIElement> list = p.Children.Cast<UIElement>().ToList();
		if (list.All(IsCard))
		{
			return;
		}
		p.Children.Clear();
		foreach (UIElement item4 in list)
		{
			Add(item4);
		}
		StackPanel stackPanel = null;
		List<(Border card, StackPanel inner, bool titled)> made = new List<(Border, StackPanel, bool)>();
		foreach (UIElement item5 in flat)
		{
			if (item5 is TextBlock textBlock && textBlock.Style == sec)
			{
				stackPanel = NewCard(textBlock);
				continue;
			}
			if (IsCard(item5) || (item5 is FrameworkElement frameworkElement && Standalone.Contains(frameworkElement.Name)))
			{
				if (item5 is Border border && !"vwcard".Equals(border.Tag))
				{
					border.Padding = new Thickness(18.0, 16.0, 18.0, 14.0);
					border.Margin = new Thickness(0.0, 0.0, 0.0, 12.0);
				}
				stackPanel = null;
				p.Children.Add(item5);
				continue;
			}
			if (stackPanel == null)
			{
				if (item5.Visibility == Visibility.Collapsed)
				{
					p.Children.Add(item5);
					continue;
				}
				stackPanel = NewCard(null);
			}
			stackPanel.Children.Add(item5);
		}
		foreach (var item6 in made)
		{
			Border item = item6.card;
			StackPanel item2 = item6.inner;
			bool item3 = item6.titled;
			List<UIElement> list2 = item2.Children.Cast<UIElement>().Skip(item3 ? 1 : 0).ToList();
			if (list2.Count > 0 && list2.All((UIElement k) => k.Visibility == Visibility.Collapsed))
			{
				item.Visibility = Visibility.Collapsed;
			}
		}
		void Add(UIElement e)
		{
			if (e is StackPanel stackPanel3 && string.IsNullOrEmpty(stackPanel3.Name) && !IsCard(e) && stackPanel3.Orientation == System.Windows.Controls.Orientation.Vertical && stackPanel3.Children.OfType<TextBlock>().Any((TextBlock t) => t.Style == sec))
			{
				List<UIElement> list3 = stackPanel3.Children.Cast<UIElement>().ToList();
				stackPanel3.Children.Clear();
				{
					foreach (UIElement item7 in list3)
					{
						Add(item7);
					}
					return;
				}
			}
			flat.Add(e);
		}
		StackPanel NewCard(TextBlock title)
		{
			StackPanel stackPanel2 = new StackPanel();
			if (title != null)
			{
				title.Text = Pretty(title.Text);
				title.Style = (Style)FindResource("T");
				title.FontSize = 14.5;
				title.FontWeight = FontWeights.SemiBold;
				title.Margin = new Thickness(0.0, 0.0, 0.0, 10.0);
				stackPanel2.Children.Add(title);
			}
			Border border2 = new Border
			{
				Style = (Style)FindResource("Card"),
				Padding = new Thickness(18.0, 16.0, 18.0, 8.0),
				Margin = new Thickness(0.0, 0.0, 0.0, 12.0),
				Child = stackPanel2,
				Tag = "vwcard"
			};
			p.Children.Add(border2);
			made.Add((border2, stackPanel2, title != null));
			return stackPanel2;
		}
	}

	private TextBlock NavHead(string text, bool first = false)
	{
		return new TextBlock
		{
			Text = text.ToUpperInvariant(),
			Style = (Style)FindResource("TSection"),
			FontSize = 10.5,
			Margin = new Thickness(11.0, first ? 2 : 14, 0.0, 4.0)
		};
	}

	private TextBlock Label(StackPanel p, string text)
	{
		TextBlock textBlock = new TextBlock
		{
			Text = text,
			Style = (Style)FindResource("TDim"),
			Margin = new Thickness(2.0, 4.0, 0.0, 6.0)
		};
		p.Children.Add(textBlock);
		return textBlock;
	}

	private void BuildConfig(StackPanel p)
	{
		Section(p, "КОНФИГ");
		ConfigShare.Config pending = ConfigShare.Pending;
		if (pending != null)
		{
			ShowPending(p, pending);
		}
		else
		{
			Hint(p, "Сохраните несколько видов острова и меняйте их одной кнопкой. То, что стоит сейчас, перед сменой сохранится само.");
			if (ConfigShare.PendingError != null)
			{
				_cfgSaid = Loc.T(ConfigShare.PendingError);
				ConfigShare.PendingError = null;
			}
			Row(p, ("Сохранить текущий вид", delegate
			{
				_cfgSaid = (((_cfgName = ConfigShare.Keep()) != null) ? null : Loc.T((ConfigShare.List.Count >= 40) ? "Конфигов уже 40. Уберите лишние" : "Не получилось сохранить файл"));
				RebuildExtra();
			}, "AccentBrush"), ("Открыть файл", OpenConfig, "FgBrush"));
			foreach (ConfigShare.Saved item in ConfigShare.List)
			{
				ConfigRow(p, item);
			}
		}
		if (_cfgSaid != null)
		{
			p.Children.Add(new TextBlock
			{
				Text = Loc.Raw(_cfgSaid),
				Style = (Style)FindResource("T"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(2.0, 2.0, 0.0, 8.0)
			});
		}
		if (ConfigShare.Pending == null)
		{
			Row(p, ("Поделиться видом", delegate
			{
				SaveConfig(() => ConfigShare.SaveFile(mine: false));
			}, "FgBrush"), ("Сохранить всё себе", delegate
			{
				SaveConfig(() => ConfigShare.SaveFile(mine: true));
			}, "FgBrush"));
			Hint(p, "«Поделиться видом»: файл для друга, только внешний вид, без заметок, дел и города. «Сохранить всё себе»: ещё привычки, заметки, дела и все ваши конфиги. Пригодится после переустановки Windows, никому его не отправляйте.");
		}
		if (ConfigShare.Pending == null)
		{
			ConfigShare.Saved gone = ConfigShare.Gone;
			if (gone != null)
			{
				Btn(p, string.Format(Loc.T("Вернуть «{0}»"), gone.Name), delegate
				{
					ConfigShare.Restore();
					_cfgSaid = null;
					RebuildExtra();
				});
			}
		}
		if (ConfigShare.Pending != null || !ConfigShare.CanUndo)
		{
			return;
		}
		ConfigShare.Saved active = ConfigShare.Active;
		if (active == null || !active.Own)
		{
			Btn(p, "Вернуть как было до конфига", delegate
			{
				string text = ConfigShare.Back();
				_cfgSaid = Loc.T(text ?? "Вернул всё, как было");
				RebuildExtra();
			});
		}
	}

	private void ConfigRow(StackPanel p, ConfigShare.Saved x)
	{
		bool flag = ConfigShare.Active == x;
		bool flag2 = flag && ConfigShare.Touched;
		Border border = new Border
		{
			CornerRadius = new CornerRadius(14.0),
			Padding = new Thickness(14.0, 10.0, 8.0, 4.0),
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
		};
		border.SetResourceReference(Border.BackgroundProperty, "CardBrush");
		StackPanel stackPanel = (StackPanel)(border.Child = new StackPanel());
		p.Children.Add(border);
		if (_cfgName == x)
		{
			System.Windows.Controls.TextBox t2 = new System.Windows.Controls.TextBox
			{
				Text = x.Name,
				Tag = Loc.T("Название"),
				MaxLength = 40,
				Margin = new Thickness(0.0, 0.0, 6.0, 8.0)
			};
			t2.KeyDown += delegate(object o, System.Windows.Input.KeyEventArgs e)
			{
				if (e.Key == Key.Return)
				{
					e.Handled = true;
					Name(t2);
				}
				else if (e.Key == Key.Escape)
				{
					e.Handled = true;
					_cfgName = null;
					RebuildExtra();
				}
			};
			t2.Loaded += delegate
			{
				t2.Focus();
				t2.SelectAll();
			};
			stackPanel.Children.Add(t2);
			Row(stackPanel, ("Готово", delegate
			{
				Name(t2);
			}, "AccentBrush"), ("Отмена", delegate
			{
				_cfgName = null;
				RebuildExtra();
			}, "FgDimBrush"));
			return;
		}
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(2.0, 0.0, 0.0, 4.0)
		};
		wrapPanel.Children.Add(new TextBlock
		{
			Text = Loc.Raw(x.Name),
			Style = (Style)FindResource("T"),
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 0.0, 10.0, 0.0)
		});
		if (flag)
		{
			wrapPanel.Children.Add(new TextBlock
			{
				Text = Loc.T(flag2 ? "стоит сейчас, вы его поменяли" : "стоит сейчас"),
				Style = (Style)FindResource("TFaint"),
				VerticalAlignment = VerticalAlignment.Center
			});
		}
		stackPanel.Children.Add(wrapPanel);
		List<(string, Action, string)> list = new List<(string, Action, string)>();
		if (flag2 && x.Own)
		{
			list.Add(("Сохранить изменения", delegate
			{
				_cfgSaid = (ConfigShare.Update(x) ? null : Loc.T("Не получилось сохранить файл"));
				RebuildExtra();
			}, "AccentBrush"));
		}
		if (!flag || flag2)
		{
			list.Add((flag2 ? "Вернуть как сохранён" : "Включить", delegate
			{
				string text = ConfigShare.Use(x);
				List<string> list2;
				if (text == null)
				{
					ConfigShare.Config config = ConfigShare.Open(x);
					if (config != null)
					{
						list2 = ConfigShare.LockedNames(config);
						goto IL_002b;
					}
				}
				list2 = new List<string>();
				goto IL_002b;
				IL_002b:
				List<string> list3 = list2;
				_cfgSaid = ((text != null) ? Loc.T(text) : ((list3.Count > 0) ? (Loc.T("Откроется с Pro") + ": " + string.Join(", ", list3)) : null));
				RebuildExtra();
			}, (flag2 && x.Own) ? "FgBrush" : "AccentBrush"));
		}
		list.Add(("Поделиться", delegate
		{
			SaveConfig(() => ConfigShare.SaveFile(x));
		}, "FgBrush"));
		list.Add(("Переименовать", delegate
		{
			_cfgName = x;
			RebuildExtra();
		}, "FgDimBrush"));
		list.Add(("Убрать", delegate
		{
			ConfigShare.Remove(x);
			_cfgSaid = null;
			RebuildExtra();
		}, "FgDimBrush"));
		Row(stackPanel, list.ToArray());
		void Name(System.Windows.Controls.TextBox t)
		{
			ConfigShare.Rename(x, t.Text);
			_cfgName = null;
			RebuildExtra();
		}
	}

	private void Row(StackPanel p, params (string text, Action act, string fg)[] items)
	{
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 4.0, 0.0, 4.0)
		};
		for (int i = 0; i < items.Length; i++)
		{
			(string, Action, string) tuple = items[i];
			string item = tuple.Item1;
			Action act = tuple.Item2;
			string item2 = tuple.Item3;
			System.Windows.Controls.Button button = Ui.Chip(this, item, delegate
			{
				act();
			}, item2);
			button.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			wrapPanel.Children.Add(button);
		}
		p.Children.Add(wrapPanel);
	}

	private void ShowPending(StackPanel p, ConfigShare.Config c)
	{
		Line((c.Name.Length > 0) ? string.Format(Loc.T("Конфиг «{0}»"), c.Name) : Loc.T("Открыли конфиг")).FontWeight = FontWeights.SemiBold;
		List<string> list = ConfigShare.Changes(c);
		Line((list.Count > 0) ? (Loc.T("Поменяется") + ": " + string.Join(", ", list)) : Loc.T("Всё, что можно применить, у вас уже так"));
		List<string> list2 = ConfigShare.LockedNames(c);
		if (list2.Count > 0)
		{
			Line(Loc.T("Откроется с Pro") + ": " + string.Join(", ", list2), "TFaint");
		}
		if (list.Count > 0)
		{
			Hint(p, "Программ и команд в конфиге нет. Ваш вид сохранится в списке.");
		}
		List<(string, Action, string)> list3 = new List<(string, Action, string)>();
		if (list.Count > 0)
		{
			list3.Add(("Применить", delegate
			{
				string text2;
				if (c.Mine)
				{
					text2 = ConfigShare.UseMine(c);
				}
				else
				{
					ConfigShare.Saved saved = ConfigShare.AddFile(c);
					text2 = ((saved != null) ? ConfigShare.Use(saved) : "Не получилось сохранить файл");
				}
				if (text2 == null)
				{
					ConfigShare.Pending = null;
				}
				_cfgSaid = Loc.T(text2 ?? "Готово, вид применён");
				RebuildExtra();
			}, "AccentBrush"));
		}
		if (!c.Mine)
		{
			list3.Add(("Только в список", delegate
			{
				bool flag = ConfigShare.AddFile(c) != null;
				if (flag)
				{
					ConfigShare.Pending = null;
				}
				_cfgSaid = (flag ? null : Loc.T("Не получилось сохранить файл"));
				RebuildExtra();
			}, "FgBrush"));
		}
		if (list2.Count > 0)
		{
			list3.Add(("Что в Pro", delegate
			{
				OpenExtra("pro");
			}, "FgBrush"));
		}
		list3.Add(((list.Count > 0) ? "Не надо" : "Закрыть", delegate
		{
			ConfigShare.Pending = null;
			_cfgSaid = null;
			RebuildExtra();
		}, "FgDimBrush"));
		Row(p, list3.ToArray());
		TextBlock Line(string text, string style = "T")
		{
			TextBlock textBlock = new TextBlock
			{
				Text = Loc.Raw(text),
				Style = (Style)FindResource(style),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(2.0, 2.0, 0.0, 6.0)
			};
			p.Children.Add(textBlock);
			return textBlock;
		}
	}

	private void SaveConfig(Func<string> save)
	{
		try
		{
			string text = save();
			_cfgSaid = string.Format(Loc.T("Сохранил: {0}. Папка открыта."), System.IO.Path.GetFileName(text));
			ScreenTools.Open("explorer.exe /select,\"" + text + "\"");
		}
		catch (Exception ex)
		{
			Log.Write("config save: " + ex);
			_cfgSaid = Loc.T("Не получилось сохранить файл");
		}
		RebuildExtra();
	}

	private void OpenConfig()
	{
		Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog
		{
			Title = Loc.T("Открыть конфиг"),
			Filter = Loc.T("Конфиг Visual Winda") + "|*.vwinda"
		};
		if (openFileDialog.ShowDialog().GetValueOrDefault())
		{
			_cfgSaid = null;
			ConfigShare.Pending = ConfigShare.Read(openFileDialog.FileName, out ConfigShare.PendingError);
			RebuildExtra();
		}
	}

	private void SmallHead(StackPanel p, string text)
	{
		p.Children.Add(new TextBlock
		{
			Text = text,
			Style = (Style)FindResource("TDim"),
			Margin = new Thickness(2.0, 4.0, 0.0, 6.0)
		});
	}

	private void PickLiveVideo()
	{
		IEnumerable<string> values = from x in LiveWall.Exts.Concat(LiveWallLibrary.AnimExts)
			select "*" + x;
		Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog
		{
			Filter = Loc.T("Видео и GIF") + "|" + string.Join(";", values) + ";*.png",
			Title = Loc.T("Видео или GIF для живых обоев")
		};
		if (openFileDialog.ShowDialog().GetValueOrDefault())
		{
			LiveWallLibrary.Use(openFileDialog.FileName);
		}
	}

	private void BuildLiveList(StackPanel g)
	{
		List<string> list = LiveWallLibrary.Items();
		if (list.Count == 0)
		{
			return;
		}
		Settings current = Settings.Current;
		SmallHead(g, "Ваши обои");
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
		foreach (string item in list)
		{
			string file = item;
			bool cur = string.Equals(file, current.WallVideo, StringComparison.OrdinalIgnoreCase);
			Grid grid = new Grid
			{
				Width = 128.0,
				Height = 72.0
			};
			string text = LiveWallLibrary.Thumb(file);
			BitmapImage bitmapImage = null;
			if (text != null)
			{
				try
				{
					bitmapImage = new BitmapImage();
					bitmapImage.BeginInit();
					bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
					bitmapImage.DecodePixelWidth = 256;
					bitmapImage.UriSource = new Uri(text);
					bitmapImage.EndInit();
					bitmapImage.Freeze();
				}
				catch
				{
					bitmapImage = null;
				}
			}
			if (bitmapImage != null)
			{
				System.Windows.Controls.Image image = new System.Windows.Controls.Image
				{
					Source = bitmapImage,
					Stretch = Stretch.UniformToFill,
					Width = 124.0,
					Height = 68.0
				};
				image.Clip = new RectangleGeometry(new Rect(0.0, 0.0, 124.0, 68.0), 7.0, 7.0);
				grid.Children.Add(image);
			}
			else
			{
				Border border = new Border
				{
					CornerRadius = new CornerRadius(7.0),
					Width = 124.0,
					Height = 68.0
				};
				border.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
				border.Child = new TextBlock
				{
					Text = "\ue714",
					Style = (Style)FindResource("Icon"),
					FontSize = 20.0,
					HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center
				};
				grid.Children.Add(border);
			}
			Border border2 = new Border
			{
				CornerRadius = new CornerRadius(9.0),
				BorderThickness = new Thickness(2.0),
				Child = grid,
				Cursor = System.Windows.Input.Cursors.Hand,
				Margin = new Thickness(0.0, 0.0, 10.0, 10.0),
				ToolTip = Loc.T(cur ? "Стоят сейчас" : "Поставить")
			};
			if (cur)
			{
				border2.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
			}
			else
			{
				border2.BorderBrush = System.Windows.Media.Brushes.Transparent;
			}
			border2.MouseLeftButtonUp += delegate
			{
				if (!cur)
				{
					LiveWallLibrary.Use(file);
				}
			};
			if (!cur)
			{
				Border x = new Border
				{
					Width = 22.0,
					Height = 22.0,
					CornerRadius = new CornerRadius(11.0),
					Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(190, 0, 0, 0)),
					HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
					VerticalAlignment = VerticalAlignment.Top,
					Margin = new Thickness(0.0, 4.0, 4.0, 0.0),
					Cursor = System.Windows.Input.Cursors.Hand,
					ToolTip = Loc.T("Убрать из списка"),
					Visibility = Visibility.Hidden
				};
				x.Child = new TextBlock
				{
					Text = "\ue711",
					Style = (Style)FindResource("Icon"),
					FontSize = 9.0,
					Foreground = System.Windows.Media.Brushes.White,
					HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center
				};
				x.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e)
				{
					e.Handled = true;
					if (!LiveWallLibrary.Remove(file))
					{
						Hub.Island?.ShowActivity("\ue783", "#FF9F0A", "Не получилось убрать", "Файл сейчас занят, попробуйте позже", null, 3.0, force: true);
					}
					RebuildExtra();
				};
				grid.Children.Add(x);
				border2.MouseEnter += delegate
				{
					x.Visibility = Visibility.Visible;
				};
				border2.MouseLeave += delegate
				{
					x.Visibility = Visibility.Hidden;
				};
			}
			wrapPanel.Children.Add(border2);
		}
		g.Children.Add(wrapPanel);
	}

	private void BuildDesktopPanel(StackPanel p)
	{
		Settings s = Settings.Current;
		StackPanel stackPanel = new StackPanel();
		StackPanel stackPanel2 = Group(p, "Обои", "Живые из своего видео, 14 встроенных рисунков или свои картинки со сменой по расписанию", "\ue8b9", "#BF5AF2");
		Choice(stackPanel2, s.WallMode, delegate(string v)
		{
			if (!(v == s.WallMode) && (!(v == "video") || Pro.Require("Живые обои")) && (!(v == "theme") || Pro.Require("Встроенные обои")))
			{
				if ((!(v == "off") && !(v == "video")) || 1 == 0)
				{
					Wallpapers.BackupOnce();
				}
				s.WallMode = v;
				if (v == "off")
				{
					Wallpapers.Restore();
				}
				else if (v == "video" && string.IsNullOrEmpty(s.WallVideo))
				{
					List<string> list2 = LiveWallLibrary.Items(1);
					if (list2.Count > 0)
					{
						LiveWallLibrary.Use(list2[0]);
					}
					else
					{
						PickLiveVideo();
					}
				}
				else if (v == "theme")
				{
					Wallpapers.ApplyTheme();
				}
				else
				{
					Wallpapers.ApplyOwn();
				}
			}
		}, ("off", "Как в Windows"), ("own", "Свои картинки"), ("theme", "Встроенные"), ("video", "Живые"));
		string text2 = Wallpapers.OtherApp();
		if (text2 != null)
		{
			Border border = new Border
			{
				CornerRadius = new CornerRadius(10.0),
				Padding = new Thickness(12.0, 10.0, 12.0, 10.0),
				Margin = new Thickness(0.0, 2.0, 0.0, 10.0),
				Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, byte.MaxValue, 159, 10))
			};
			StackPanel stackPanel3 = new StackPanel();
			stackPanel3.Children.Add(new TextBlock
			{
				Text = string.Format(Loc.T((s.WallMode == "video") ? "Сейчас включён {0}. Вдвоём живые обои зря нагружают компьютер и могут закрывать друг друга." : "Сейчас включён {0}. Он показывает свои живые обои поверх обычных, поэтому обои отсюда не видно."), text2),
				Style = (Style)FindResource("T"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
			});
			System.Windows.Controls.Button button = Ui.Chip(this, string.Format(Loc.T("Закрыть {0}"), text2), delegate
			{
				Wallpapers.CloseOtherApp();
				Task.Delay(800).ContinueWith(delegate
				{
					base.Dispatcher.Invoke(RebuildExtra);
				});
			}, "AccentBrush");
			button.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			stackPanel3.Children.Add(button);
			border.Child = stackPanel3;
			stackPanel2.Children.Add(border);
		}
		WrapPanel row;
		if (s.WallMode == "own")
		{
			List<string> list = Wallpapers.OwnFiles();
			row = new WrapPanel
			{
				Margin = new Thickness(0.0, 0.0, 0.0, 4.0)
			};
			Btn("Выбрать картинку", delegate
			{
				Microsoft.Win32.OpenFileDialog openFileDialog2 = new Microsoft.Win32.OpenFileDialog
				{
					Filter = Loc.T("Картинки") + "|*.jpg;*.jpeg;*.png;*.bmp",
					Title = Loc.T("Картинка для рабочего стола")
				};
				if (openFileDialog2.ShowDialog().GetValueOrDefault())
				{
					s.WallPath = openFileDialog2.FileName;
					s.WallIndex = 0;
					Settings.Save();
					Wallpapers.ApplyOwn();
					RebuildExtra();
				}
			});
			Btn("Выбрать папку", delegate
			{
				OpenFolderDialog openFolderDialog = new OpenFolderDialog
				{
					Title = Loc.T("Папка с обоями")
				};
				if (openFolderDialog.ShowDialog().GetValueOrDefault())
				{
					s.WallPath = openFolderDialog.FolderName;
					s.WallIndex = 0;
					Settings.Save();
					Wallpapers.ApplyOwn();
					RebuildExtra();
				}
			});
			if (list.Count > 1)
			{
				Btn("Следующая", delegate
				{
					Wallpapers.Next();
				});
			}
			stackPanel2.Children.Add(row);
			if (string.IsNullOrEmpty(s.WallPath))
			{
				Hint(stackPanel2, "Выберите одну картинку или целую папку с картинками.");
			}
			else if (list.Count == 0)
			{
				Hint(stackPanel2, "В выбранном месте нет картинок (подходят JPG, PNG и BMP).");
			}
			else
			{
				string fileName = System.IO.Path.GetFileName(s.WallPath.TrimEnd('\\'));
				stackPanel2.Children.Add(new TextBlock
				{
					Text = Loc.Raw((list.Count == 1) ? string.Format(Loc.T("Картинка: {0}"), fileName) : string.Format(Loc.T("Папка, картинок: {0} · {1}"), list.Count, fileName)),
					Style = (Style)FindResource("TDim"),
					TextTrimming = TextTrimming.CharacterEllipsis,
					Margin = new Thickness(2.0, 0.0, 0.0, 10.0)
				});
				if (list.Count > 1)
				{
					SmallHead(stackPanel2, "Менять картинку");
					Choice(stackPanel2, s.WallEvery, delegate(string v)
					{
						s.WallEvery = v;
						s.WallChanged = DateTime.Now;
					}, ("never", "Не менять"), ("hour", "Каждый час"), ("day", "Каждый день"));
				}
			}
		}
		else if (s.WallMode == "theme")
		{
			ProLock(stackPanel2, "Встроенные обои");
			ThemeDef themeDef = Wallpapers.Palette();
			SmallHead(stackPanel2, "Рисунок");
			WrapPanel wrapPanel = new WrapPanel
			{
				Margin = new Thickness(0.0, 0.0, 0.0, 4.0)
			};
			(string, string)[] styles = WallArt.Styles;
			for (int i = 0; i < styles.Length; i++)
			{
				(string, string) tuple = styles[i];
				string item = tuple.Item1;
				string item2 = tuple.Item2;
				string style = item;
				string key = themeDef.Id + "|" + item;
				if (!_wallPrev.TryGetValue(key, out var value))
				{
					value = (_wallPrev[key] = WallArt.Render(themeDef, item, 344, 194));
				}
				StackPanel stackPanel4 = new StackPanel
				{
					Margin = new Thickness(0.0, 0.0, 10.0, 10.0)
				};
				System.Windows.Controls.Image image = new System.Windows.Controls.Image
				{
					Source = value,
					Width = 172.0,
					Height = 97.0,
					Stretch = Stretch.UniformToFill
				};
				image.Clip = new RectangleGeometry(new Rect(0.0, 0.0, 172.0, 97.0), 8.0, 8.0);
				Border border2 = new Border
				{
					CornerRadius = new CornerRadius(10.0),
					BorderThickness = new Thickness(2.0),
					Child = image,
					Cursor = System.Windows.Input.Cursors.Hand
				};
				if (s.WallStyle == item)
				{
					border2.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
				}
				else
				{
					border2.BorderBrush = System.Windows.Media.Brushes.Transparent;
				}
				border2.MouseLeftButtonUp += delegate
				{
					if (Pro.Require("Встроенные обои"))
					{
						s.WallStyle = style;
						Settings.Save();
						Wallpapers.ApplyTheme();
						RebuildExtra();
					}
				};
				stackPanel4.Children.Add(border2);
				stackPanel4.Children.Add(new TextBlock
				{
					Text = item2,
					Style = (Style)FindResource("TDim"),
					HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
					Margin = new Thickness(0.0, 5.0, 0.0, 0.0)
				});
				wrapPanel.Children.Add(stackPanel4);
			}
			stackPanel2.Children.Add(wrapPanel);
			Section(stackPanel, "ЦВЕТА ВСТРОЕННЫХ ОБОЕВ");
			WrapPanel wrapPanel2 = new WrapPanel
			{
				Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
			};
			System.Windows.Controls.Button button2 = Ui.Chip(this, "Как у острова", delegate
			{
				s.WallPalette = "";
				Settings.Save();
				Wallpapers.ApplyTheme();
				RebuildExtra();
			});
			button2.Margin = new Thickness(0.0, 0.0, 10.0, 6.0);
			if (string.IsNullOrEmpty(s.WallPalette))
			{
				Chosen(button2);
			}
			wrapPanel2.Children.Add(button2);
			ThemeDef[] themes = ThemeManager.Themes;
			foreach (ThemeDef themeDef2 in themes)
			{
				string id = themeDef2.Id;
				System.Windows.Media.Color color = ThemeManager.C(themeDef2.Bg2);
				color = System.Windows.Media.Color.FromRgb(color.R, color.G, color.B);
				Border border3 = new Border
				{
					Width = 30.0,
					Height = 30.0,
					CornerRadius = new CornerRadius(15.0),
					Margin = new Thickness(0.0, 0.0, 8.0, 6.0),
					BorderThickness = new Thickness(2.0),
					Background = new LinearGradientBrush(color, ThemeManager.C(themeDef2.Accent), 45.0),
					Cursor = System.Windows.Input.Cursors.Hand,
					ToolTip = Loc.T(themeDef2.Name) + ((Pro.Has || Pro.ThemeFree(id)) ? "" : " · Pro")
				};
				if (s.WallPalette == id)
				{
					border3.SetResourceReference(Border.BorderBrushProperty, "FgBrush");
				}
				else
				{
					border3.BorderBrush = System.Windows.Media.Brushes.Transparent;
				}
				border3.MouseLeftButtonUp += delegate
				{
					if (Pro.ThemeFree(id) || Pro.Require("Цвета обоев"))
					{
						s.WallPalette = id;
						Settings.Save();
						Wallpapers.ApplyTheme();
						RebuildExtra();
					}
				};
				wrapPanel2.Children.Add(border3);
			}
			stackPanel.Children.Add(wrapPanel2);
			Hint(stackPanel, string.Format(Loc.T(string.IsNullOrEmpty(s.WallPalette) ? "Сейчас в цветах темы острова «{0}». Смените тему острова, и обои перерисуются следом." : "Цвета «{0}». Обои рисуются под размер вашего экрана."), Loc.T(themeDef.Name)));
		}
		else if (s.WallMode == "video")
		{
			ProLock(stackPanel2, "Живые обои");
			if (!_liveHooked)
			{
				_liveHooked = true;
				LiveWall.Changed += delegate
				{
					base.Dispatcher.BeginInvoke((Action)delegate
					{
						if (Settings.Current.WallMode == "video" && base.IsVisible)
						{
							RebuildExtra();
						}
					});
				};
			}
			if (!_libHooked)
			{
				_libHooked = true;
				LiveWallLibrary.Changed += delegate
				{
					base.Dispatcher.BeginInvoke((Action)delegate
					{
						if (Settings.Current.WallMode == "video" && base.IsVisible)
						{
							RebuildExtra();
						}
					});
				};
			}
			WrapPanel wrapPanel3 = new WrapPanel
			{
				Margin = new Thickness(0.0, 0.0, 0.0, 4.0)
			};
			System.Windows.Controls.Button button3 = Ui.Chip(this, LiveWallLibrary.Busy ? "Готовлю файл…" : "Выбрать видео или GIF", delegate
			{
				if (Pro.Require("Живые обои"))
				{
					PickLiveVideo();
				}
			}, "AccentBrush");
			button3.IsEnabled = !LiveWallLibrary.Busy;
			button3.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			wrapPanel3.Children.Add(button3);
			if (!string.IsNullOrEmpty(s.WallVideo))
			{
				System.Windows.Controls.Button button4 = Ui.Chip(this, "Убрать живые обои", delegate
				{
					Settings.Current.WallMode = "off";
					Wallpapers.Restore();
					Settings.Save();
					RebuildExtra();
				});
				button4.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
				wrapPanel3.Children.Add(button4);
			}
			if (LiveWall.Problem != null && !string.IsNullOrEmpty(s.WallVideo))
			{
				System.Windows.Controls.Button button5 = Ui.Chip(this, "Попробовать ещё раз", delegate
				{
					LiveWall.Retry();
				});
				button5.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
				wrapPanel3.Children.Add(button5);
			}
			stackPanel2.Children.Add(Free(wrapPanel3));
			BuildLiveList(stackPanel2);
			if (string.IsNullOrEmpty(s.WallVideo))
			{
				Hint(stackPanel2, "Выберите видео или GIF с компьютера, и оно будет играть по кругу на рабочем столе, под ярлыками. Ещё можно перетащить файл на остров и нажать «Поставить обоями».");
			}
			else
			{
				stackPanel2.Children.Add(new TextBlock
				{
					Text = ((LiveWall.Problem != null) ? Loc.T(LiveWall.Problem) : (LiveWall.Preparing ? Loc.T("Готовлю видео…") : (Loc.T("Стоят живые обои") + (s.WallVideo.StartsWith(LiveWallLibrary.Dir, StringComparison.OrdinalIgnoreCase) ? "" : (" · " + System.IO.Path.GetFileName(s.WallVideo)))))),
					Style = (Style)FindResource("TDim"),
					TextTrimming = TextTrimming.CharacterEllipsis,
					Margin = new Thickness(2.0, 0.0, 0.0, 10.0)
				});
				Hint(stackPanel2, "Играет без звука. Когда рабочий стол закрыт игрой или развёрнутым окном, обои стоят и компьютер не нагружают. Копии файлов лежат в папке острова, поэтому исходник можно перенести или удалить.");
			}
		}
		else if (s.WallBackupDone)
		{
			Hint(stackPanel2, "Стоят ваши прежние обои.");
		}
		else
		{
			Hint(stackPanel2, "Остров не трогает обои, пока вы не выберете вариант. Прежние обои он запомнит и вернёт этой же кнопкой.");
		}
		stackPanel2 = Group(p, "Панель задач", "Цвет панели и где стоят значки", "\ue790", "#0A84FF");
		SmallHead(stackPanel2, "Цвет");
		Choice(stackPanel2, s.TbColor, delegate(string v)
		{
			if (!(v == s.TbColor))
			{
				s.TbColor = v;
				TaskbarLook.ApplyColor(v);
			}
		}, ("windows", "Как в Windows"), ("dark", "Тёмная"), ("theme", "В цвет острова"));
		if (s.TbColor == "theme")
		{
			Hint(stackPanel2, "Цвет выделения в Windows (кнопки, ссылки, меню «Пуск») тоже станет как у острова. «Как в Windows» вернёт всё как было.");
		}
		if (TaskbarLook.IsWin11)
		{
			Section(stackPanel, "ЗНАЧКИ НА ПАНЕЛИ ЗАДАЧ");
			Choice(stackPanel, TaskbarLook.IconsLeft ? "left" : "center", delegate(string v)
			{
				TaskbarLook.SetIconsLeft(v == "left");
			}, ("center", "По центру"), ("left", "Слева"));
		}
		stackPanel2 = Group(p, "Ярлыки", "Чистый стол: видны только обои и виджеты", "\ue8fc", "#5E5CE6");
		System.Windows.Controls.CheckBox icons = new System.Windows.Controls.CheckBox
		{
			Style = (Style)FindResource("Switch"),
			Content = "Спрятать ярлыки на рабочем столе",
			IsChecked = DesktopIcons.Hidden
		};
		icons.Click += async delegate
		{
			icons.IsEnabled = false;
			bool num = await DesktopIcons.SetHidden(icons.IsChecked.GetValueOrDefault());
			icons.IsEnabled = true;
			icons.IsChecked = DesktopIcons.Hidden;
			if (!num)
			{
				Hub.Island?.ShowActivity("\ue783", "#FF9F0A", "Windows не переключила ярлыки", "Правый клик по столу › Вид › Отображать значки", null, 4.0, force: true);
			}
		};
		stackPanel2.Children.Add(icons);
		Hint(stackPanel2, "Файлы остаются на месте. Вернуть ярлыки можно здесь же или правым кликом по столу: Вид › Отображать значки рабочего стола.");
		stackPanel2 = Group(p, "Фон виджетов", "Прозрачные или цветные виджеты, чтобы не закрывали обои", "\ue8a9", "#30D158");
		ProLock(stackPanel2, "Фон и прозрачность виджетов");
		SmallHead(stackPanel2, "Прозрачность");
		SliderRow(stackPanel2, 0.0, 100.0, 5.0, 100 - Math.Clamp(s.WidgetBgOpacity, 0, 100), (double v) => (!(v <= 0.0)) ? ((!(v >= 100.0)) ? ((int)v + "%") : Loc.T("без фона")) : Loc.T("нет"), delegate(double v)
		{
			s.WidgetBgOpacity = 100 - (int)v;
			Hub.Widgets?.RefreshLook();
		});
		Section(stackPanel, "ЦВЕТ ФОНА ВИДЖЕТОВ");
		ProLock(stackPanel, "Фон и прозрачность виджетов");
		WrapPanel wrapPanel4 = new WrapPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
		};
		System.Windows.Controls.Button button6 = Ui.Chip(this, "Как у темы", delegate
		{
			s.WidgetBgColor = "";
			Settings.Save();
			Hub.Widgets?.RefreshLook();
			RebuildExtra();
		});
		button6.Margin = new Thickness(0.0, 0.0, 10.0, 6.0);
		if (string.IsNullOrEmpty(s.WidgetBgColor))
		{
			Chosen(button6);
		}
		wrapPanel4.Children.Add(button6);
		(string, string)[] bgColors = DesktopWidgetWindow.BgColors;
		for (int i = 0; i < bgColors.Length; i++)
		{
			(string, string) tuple2 = bgColors[i];
			string item3 = tuple2.Item1;
			string item4 = tuple2.Item2;
			string h = item3;
			Border border4 = new Border
			{
				Width = 30.0,
				Height = 30.0,
				CornerRadius = new CornerRadius(15.0),
				Margin = new Thickness(0.0, 0.0, 8.0, 6.0),
				BorderThickness = new Thickness(2.0),
				Background = new SolidColorBrush(ThemeManager.C(item3)),
				Cursor = System.Windows.Input.Cursors.Hand,
				ToolTip = item4
			};
			if (string.Equals(s.WidgetBgColor, item3, StringComparison.OrdinalIgnoreCase))
			{
				border4.SetResourceReference(Border.BorderBrushProperty, "FgBrush");
			}
			else
			{
				border4.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(50, 128, 128, 128));
			}
			border4.MouseLeftButtonUp += delegate
			{
				s.WidgetBgColor = h;
				Settings.Save();
				Hub.Widgets?.RefreshLook();
				RebuildExtra();
			};
			wrapPanel4.Children.Add(border4);
		}
		stackPanel.Children.Add(wrapPanel4);
		WidgetManager widgets = Hub.Widgets;
		if (widgets != null && widgets.AnyOwnLook)
		{
			System.Windows.Controls.Button button7 = Ui.Chip(this, "Сбросить свой фон у отдельных виджетов", delegate
			{
				Hub.Widgets?.ResetLooks();
				RebuildExtra();
			});
			button7.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			button7.Margin = new Thickness(0.0, 0.0, 0.0, 10.0);
			stackPanel.Children.Add(button7);
		}
		Hint(stackPanel2, "Так выглядят все виджеты. Свой фон у одного виджета: правый клик по нему → «Фон и прозрачность…». На светлом цвете текст становится тёмным.");
		stackPanel2 = Group(p, "Тёплый экран вечером", "Меньше синего света после заката, чтобы меньше уставали глаза", "\ue706", "#FF9F0A");
		var (dateTime, dateTime2) = DayNight.Sun();
		Switch(stackPanel2, "Включать после заката", s.WarmEvening, delegate(bool v)
		{
			s.WarmEvening = v;
			DayNight.Refresh(theme: false);
			RebuildExtra();
		});
		if (s.WarmEvening)
		{
			Choice(stackPanel2, s.WarmLevel.ToString(), delegate(string v)
			{
				s.WarmLevel = int.Parse(v);
				DayNight.Refresh(theme: false);
			}, ("1", "Чуть теплее"), ("2", "Тёплый"), ("3", "Очень тёплый"));
		}
		Hint(stackPanel2, string.Format(Loc.T("Сегодня восход в {0}, закат в {1} (по погоде для вашего города). Если тёплый экран не меняется, может быть включён ночной свет Windows, он главнее."), dateTime.ToString("HH:mm"), dateTime2.ToString("HH:mm")));
		stackPanel2 = Group(p, "Режим ожидания (как на iPhone)", "Когда компьютер простаивает, экран показывает большие часы, погоду, музыку и ближайшее дело. Двиньте мышь — всё вернётся.", "\ue916", "#5E5CE6");
		Adopt(stackPanel2, StandByChips);
		BuildStandBy();
		Label(stackPanel2, "Фон экрана ожидания");
		Choice(stackPanel2, s.StandByBg, delegate(string v)
		{
			if (v == "photo")
			{
				Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog
				{
					Filter = Loc.T("Картинки") + "|*.jpg;*.jpeg;*.png;*.bmp",
					Title = Loc.T("Фон экрана ожидания")
				};
				if (openFileDialog.ShowDialog().GetValueOrDefault())
				{
					s.StandByPhoto = openFileDialog.FileName;
				}
				else if (string.IsNullOrEmpty(s.StandByPhoto))
				{
					base.Dispatcher.BeginInvoke(new Action(RebuildExtra));
					return;
				}
			}
			s.StandByBg = v;
		}, ("aurora", "Переливы"), ("black", "Чёрный"), ("photo", "Своя картинка"));
		Switch(stackPanel2, "Погода на экране ожидания", s.StandByWeather, delegate(bool v)
		{
			s.StandByWeather = v;
		});
		Switch(stackPanel2, "Музыка на экране ожидания", s.StandByMusic, delegate(bool v)
		{
			s.StandByMusic = v;
		});
		Switch(stackPanel2, "Ближайшее дело на экране ожидания", s.StandByEvent, delegate(bool v)
		{
			s.StandByEvent = v;
		});
		Section(stackPanel, "ТЕМА WINDOWS");
		Switch(stackPanel, "Тёмная тема Windows после заката, светлая днём", s.AutoWindowsTheme, delegate(bool v)
		{
			s.AutoWindowsTheme = v;
			DayNight.Refresh();
		});
		More(p, "desktop", stackPanel);
		System.Windows.Controls.Button Btn(string text, RoutedEventHandler click)
		{
			System.Windows.Controls.Button button8 = Ui.Chip(this, text, click, "AccentBrush");
			button8.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			row.Children.Add(button8);
			return button8;
		}
	}

	private void BuildHotkeys()
	{
		if (GesturesText != null)
		{
			GesturesText.Text = "• Нажмите на остров, чтобы открыть\n• Правый клик по острову — меню\n• " + Hotkeys.Text("hide") + " — спрятать или вернуть\n• " + Hotkeys.Text("launcher") + " — командная строка\n• Перетащите файл на остров — действия с файлом\n• Колёсико мыши над шапкой — листать страницы";
		}
		if (HotkeysBox == null)
		{
			return;
		}
		StackPanel hotkeysBox = HotkeysBox;
		hotkeysBox.Children.Clear();
		Settings s = Settings.Current;
		MoreHead(hotkeysBox, "Горячие клавиши");
		Hotkeys.Def[] all = Hotkeys.All;
		foreach (Hotkeys.Def def in all)
		{
			Grid grid = new Grid
			{
				Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
			};
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			bool flag = (def.Key == "launcher" && !s.LauncherHotkey) || ((def.Key == "voice" || def.Key == "dictate") && !s.VoiceEnabled) || (def.Key == "translate" && !s.QuickTranslate);
			TextBlock textBlock = new TextBlock
			{
				Text = def.Name + (flag ? " (выключено)" : ""),
				Style = (Style)FindResource("T"),
				VerticalAlignment = VerticalAlignment.Center,
				TextWrapping = TextWrapping.Wrap
			};
			if (flag)
			{
				textBlock.Opacity = 0.5;
			}
			grid.Children.Add(textBlock);
			bool flag2 = _capKey == def.Key;
			bool flag3 = !flag && Hotkeys.Busy.Contains(def.Key);
			object obj;
			if (!flag2)
			{
				string text = Hotkeys.Text(def.Key);
				obj = ((text != null && text.Length > 0) ? text : "Назначить") + (flag3 ? " · занято другой программой" : "");
			}
			else
			{
				obj = "Нажмите новое сочетание…";
			}
			string text2 = (string)obj;
			string key = def.Key;
			System.Windows.Controls.Button button = Ui.Chip(this, text2, delegate
			{
				if (_capKey == key)
				{
					EndCapture();
				}
				else
				{
					StartCapture(key);
				}
			}, (flag2 || flag3) ? "AccentBrush" : "FgBrush");
			button.Margin = new Thickness(10.0, 0.0, 0.0, 0.0);
			button.MinWidth = 130.0;
			if (flag2)
			{
				button.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "CardStrongBrush");
			}
			Grid.SetColumn(button, 1);
			grid.Children.Add(button);
			hotkeysBox.Children.Add(grid);
		}
		if (!string.IsNullOrEmpty(_capMsg))
		{
			hotkeysBox.Children.Add(new TextBlock
			{
				Text = _capMsg,
				Style = (Style)FindResource("TFaint"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(2.0, 2.0, 0.0, 6.0)
			});
		}
		Hint(hotkeysBox, (_capKey != null) ? "Зажмите, например, Ctrl + Shift + K или Alt + Q. Нужен Ctrl, Alt или Win (F1–F12 можно и без них). Esc — отмена." : "Нажмите на сочетание справа и зажмите новые клавиши.");
		if (s.Hotkeys.Count > 0 && _capKey == null)
		{
			Btn(hotkeysBox, "Вернуть сочетания как было", delegate
			{
				s.Hotkeys.Clear();
				_capMsg = null;
				Settings.Save();
				BuildHotkeys();
			});
		}
	}

	private void StartCapture(string key)
	{
		if (_capKey == null)
		{
			_capWin = Window.GetWindow(this);
			if (_capWin == null)
			{
				return;
			}
			_capWin.PreviewKeyDown += CapKeyDown;
			_capWin.Deactivated += CapLost;
			Hub.Island?.SuspendHotkeys();
		}
		_capKey = key;
		_capMsg = null;
		BuildHotkeys();
		Keyboard.Focus(_capWin);
		_capWin.Focus();
	}

	private void CapLost(object sender, EventArgs e)
	{
		EndCapture();
	}

	private void EndCapture()
	{
		if (_capWin != null)
		{
			_capWin.PreviewKeyDown -= CapKeyDown;
			_capWin.Deactivated -= CapLost;
			_capWin = null;
		}
		bool num = _capKey != null;
		_capKey = null;
		if (num)
		{
			Hub.Island?.RegisterHotkeys();
		}
		BuildHotkeys();
	}

	private void CapKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
	{
		if (_capKey == null)
		{
			return;
		}
		e.Handled = true;
		Key key = ((e.Key == Key.System) ? e.SystemKey : e.Key);
		ModifierKeys modifiers = Keyboard.Modifiers;
		if (key == Key.Escape && modifiers == ModifierKeys.None)
		{
			_capMsg = null;
			EndCapture();
			return;
		}
		string combo = Hotkeys.FromKeys(modifiers, key);
		if (combo == null)
		{
			return;
		}
		Hotkeys.Def def = Hotkeys.All.FirstOrDefault((Hotkeys.Def d) => d.Key != _capKey && Hotkeys.Get(d.Key) == combo);
		if (def != null)
		{
			_capMsg = Hotkeys.Pretty(combo) + " уже стоит на «" + def.Name + "». Выберите другое.";
			BuildHotkeys();
			return;
		}
		Hotkeys.Def def2 = Hotkeys.All.First((Hotkeys.Def d) => d.Key == _capKey);
		Settings current = Settings.Current;
		if (combo == def2.Default)
		{
			current.Hotkeys.Remove(_capKey);
		}
		else
		{
			current.Hotkeys[_capKey] = combo;
		}
		string name = def2.Name;
		string capKey = _capKey;
		if (_capWin != null)
		{
			_capWin.PreviewKeyDown -= CapKeyDown;
			_capWin.Deactivated -= CapLost;
			_capWin = null;
		}
		_capKey = null;
		Settings.Save();
		_capMsg = (Hotkeys.Busy.Contains(capKey) ? (Hotkeys.Pretty(combo) + " уже держит другая программа. Выберите другое сочетание.") : ("Готово: «" + name + "» теперь " + Hotkeys.Pretty(combo) + "."));
		BuildHotkeys();
		if (CbLauncher != null)
		{
			CbLauncher.Content = "Командная строка по " + Hotkeys.Text("launcher");
		}
		if (CbVoice != null)
		{
			CbVoice.Content = "Слушать по " + Hotkeys.Text("voice");
		}
	}

	private static string MapNav(string id)
	{
		switch (id)
		{
		case "look":
		case "pill":
		case "city":
		case "home":
			return "island";
		case "pet":
			return "char";
		case "vpn":
		case "about":
		case "agents":
		case "update":
		case "behavior":
			return "system";
		case "shots":
		case "helpers":
			return "tools";
		case "lab":
			return "music";
		default:
			return id;
		}
	}

	private StackPanel More(StackPanel p, string id, StackPanel body = null)
	{
		if (body == null)
		{
			body = new StackPanel();
		}
		if (body.Parent is System.Windows.Controls.Panel panel)
		{
			panel.Children.Remove(body);
		}
		bool flag = _moreOpen.Contains(id);
		body.Tag = "vwmore";
		body.Margin = new Thickness(0.0, 12.0, 0.0, 0.0);
		body.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		TextBlock arrow = new TextBlock
		{
			Text = (flag ? "\ue70e" : "\ue70d"),
			Style = (Style)FindResource("Icon"),
			FontSize = 11.0,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 10.0, 0.0)
		};
		arrow.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
		TextBlock element = new TextBlock
		{
			Text = "Ещё",
			Tag = "vwmorehead",
			Style = (Style)FindResource("T"),
			FontSize = 14.5,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center
		};
		TextBlock element2 = new TextBlock
		{
			Text = "Редкие настройки",
			Tag = "vwmorehead",
			Style = (Style)FindResource("TFaint"),
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(10.0, 1.0, 0.0, 0.0)
		};
		StackPanel stackPanel = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal,
			Background = System.Windows.Media.Brushes.Transparent,
			Cursor = System.Windows.Input.Cursors.Hand
		};
		stackPanel.Children.Add(arrow);
		stackPanel.Children.Add(element);
		stackPanel.Children.Add(element2);
		stackPanel.MouseLeftButtonUp += delegate
		{
			Set(body.Visibility != Visibility.Visible);
		};
		_moreExpand[id] = delegate
		{
			Set(on: true);
		};
		StackPanel stackPanel2 = new StackPanel();
		stackPanel2.Children.Add(stackPanel);
		stackPanel2.Children.Add(body);
		p.Children.Add(new Border
		{
			Style = (Style)FindResource("Card"),
			Padding = new Thickness(18.0, 14.0, 18.0, 14.0),
			Margin = new Thickness(0.0, 0.0, 0.0, 12.0),
			Child = stackPanel2,
			Tag = "vwcard"
		});
		return body;
		void Set(bool on)
		{
			if (on)
			{
				_moreOpen.Add(id);
			}
			else
			{
				_moreOpen.Remove(id);
			}
			body.Visibility = ((!on) ? Visibility.Collapsed : Visibility.Visible);
			arrow.Text = (on ? "\ue70e" : "\ue70d");
		}
	}

	private void ExpandMore(string id)
	{
		_moreOpen.Add(id);
		if (_moreExpand.TryGetValue(id, out var value))
		{
			value();
		}
	}

	private void StyleMore(DependencyObject root)
	{
		if (root == null)
		{
			return;
		}
		Style sec = (Style)FindResource("TSection");
		foreach (StackPanel item in (from x in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>().SelectMany(Self)
				.OfType<StackPanel>()
			where "vwmore".Equals(x.Tag)
			select x).ToList())
		{
			foreach (TextBlock item2 in (from t in item.Children.OfType<TextBlock>()
				where t.Style == sec
				select t).ToList())
			{
				item2.Text = Pretty(item2.Text);
				item2.Style = (Style)FindResource("T");
				item2.FontSize = 14.0;
				item2.FontWeight = FontWeights.SemiBold;
				item2.Margin = new Thickness(0.0, (item.Children.IndexOf(item2) != 0) ? 10 : 0, 0.0, 8.0);
			}
		}
		static IEnumerable<DependencyObject> Self(DependencyObject d)
		{
			yield return d;
			foreach (DependencyObject child in LogicalTreeHelper.GetChildren(d).OfType<DependencyObject>())
			{
				foreach (DependencyObject item in Self(child))
				{
					yield return item;
				}
			}
		}
	}

	private void MoreHead(StackPanel p, string text)
	{
		p.Children.Add(new TextBlock
		{
			Text = text,
			Style = (Style)FindResource("T"),
			FontSize = 14.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 10.0, 0.0, 8.0)
		});
	}

	private T Adopt<T>(System.Windows.Controls.Panel p, T el) where T : UIElement
	{
		if (el == null)
		{
			return null;
		}
		DependencyObject dependencyObject = LogicalTreeHelper.GetParent(el) ?? VisualTreeHelper.GetParent(el);
		if (dependencyObject is System.Windows.Controls.Panel panel)
		{
			panel.Children.Remove(el);
		}
		else if (dependencyObject is Decorator decorator && decorator.Child == el)
		{
			decorator.Child = null;
		}
		else if (dependencyObject is ContentControl contentControl && contentControl.Content == el)
		{
			contentControl.Content = null;
		}
		p.Children.Add(el);
		return el;
	}

	private void BuildIslandPanel(StackPanel p)
	{
		Settings s = Settings.Current;
		Section(p, "СВЁРНУТЫЙ ОСТРОВ — КАК СЕЙЧАС");
		p.Children.Add(IslandPreview());
		Hint(p, "Это живое превью: меняете настройку — сразу видно, как выглядит остров.");
		Section(p, "ТЕМА");
		BuildThemes();
		Adopt(p, Themes);
		ThemeLiteHint(p);
		Adopt(p, Materials);
		Section(p, "ЦВЕТ ОСТРОВА");
		Adopt(p, _colors);
		Hint(p, "Наведите — остров примерит цвет. " + Hotkeys.Text("theme") + " — быстро переключить светлую и тёмную тему.");
		if (!Pro.Has && !string.IsNullOrEmpty(s.IslandColor))
		{
			Hint(p, "Свой цвет острова сохранён и вернётся с Pro.");
		}
		Section(p, "ЦВЕТ НАДПИСЕЙ");
		Adopt(p, BuildTextColors());
		Hint(p, "Если цвет сливается с фоном острова, надписи останутся как в теме.");
		Section(p, "ВИД");
		SyncStyleCards();
		if (StyleEdge.Parent is UIElement el)
		{
			Adopt(p, el);
		}
		Section(p, "РАЗМЕР ОСТРОВА");
		SliderRow(p, 80.0, 130.0, 1.0, Math.Round(s.Scale * 100.0), (double v) => (int)v + "%", delegate(double v)
		{
			s.Scale = v / 100.0;
			Hub.Island?.ApplyScale();
		}, null, quiet: true);
		Section(p, "РАСКРЫВАТЬ");
		Choice(p, s.ExpandOnHover ? "hover" : "click", delegate(string v)
		{
			s.ExpandOnHover = v == "hover";
		}, ("hover", "Наведением"), ("click", "Кликом"));
		Switch(p, "Тянуться к мышке, когда она рядом", s.PullToMouse, delegate(bool v)
		{
			s.PullToMouse = v;
		});
		Switch(p, "Окна программ поверх острова, как у виджетов", s.UnderWindows, delegate(bool v)
		{
			s.UnderWindows = v;
			Hub.Island?.ApplyLayer();
		});
		Hint(p, "Свёрнутый остров не закрывает окна: он виден, когда вверху экрана свободно. Уведомления и открытый остров по-прежнему поверх всего.");
		StackPanel p2 = More(p, "island");
		Section(p2, "ПРИ РАСКРЫТИИ ОТКРЫВАТЬ");
		Choice(p2, s.OpenOnExpand ?? "music", delegate(string v)
		{
			s.OpenOnExpand = v;
		}, ("home", "Главную"), ("last", "Последнюю вкладку"), ("music", "Плеер, если играет музыка"), ("player", "Всегда плеер"));
		Section(p2, "ЧТО ВИДНО В СВЁРНУТОМ ОСТРОВЕ");
		Switch(p2, "Мини-остров: в покое только часы, остальное выезжает сбоку", s.MiniIsland, delegate(bool v)
		{
			s.MiniIsland = v;
		});
		Switch(p2, "Секунды в часах", s.PillSeconds, delegate(bool v)
		{
			s.PillSeconds = v;
		});
		Switch(p2, "Дата и день недели рядом со временем", s.PillDate, delegate(bool v)
		{
			s.PillDate = v;
		});
		Switch(p2, "Раскладка клавиатуры (RU / EN)", s.PillLayout, delegate(bool v)
		{
			s.PillLayout = v;
		});
		Switch(p2, "Погода, когда ничего не происходит", s.WeatherInPill, delegate(bool v)
		{
			s.WeatherInPill = v;
		});
		Section(p2, "ГОРОД ДЛЯ ПОГОДЫ");
		if (CityBox.Parent is UIElement el2)
		{
			Adopt(p2, el2);
		}
		Section(p2, "ПРОЗРАЧНОСТЬ ОСТРОВА");
		SliderRow(p2, 20.0, 100.0, 5.0, Math.Clamp(s.IslandOpacity, 20, 100), (double v) => (int)v + "%", delegate(double v)
		{
			s.IslandOpacity = (int)v;
			IslandWindow.OpacityPreviewUntil = DateTime.Now.AddSeconds(1.2);
		});
		Hint(p2, "Так остров выглядит в покое. Наведёте мышь или откроете — станет обычным.");
		Section(p2, "ПЕРЕЛИВАНИЕ РАМКИ");
		Adopt(p2, Glows);
		Section(p2, "ДЕНЬ И НОЧЬ");
		Switch(p2, "Остров светлый днём и тёмный после заката", s.AutoTheme, delegate(bool v)
		{
			s.AutoTheme = v;
			DayNight.Refresh();
		});
		Section(p2, "ЧТО ПОКАЗЫВАТЬ НА ГЛАВНОЙ");
		(string, string)[] allBlocks = HomePage.AllBlocks;
		for (int i = 0; i < allBlocks.Length; i++)
		{
			(string, string) tuple = allBlocks[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			string bid = item;
			Switch(p2, item2, s.HomeBlocks.Contains(bid), delegate(bool v)
			{
				if (v && !s.HomeBlocks.Contains(bid))
				{
					s.HomeBlocks.Insert(Math.Min(Array.FindIndex(HomePage.AllBlocks, ((string id, string name) b) => b.id == bid), s.HomeBlocks.Count), bid);
				}
				if (!v)
				{
					s.HomeBlocks.Remove(bid);
				}
			});
		}
		Hint(p2, "Убрать и вернуть блоки можно и прямо на Главной: кнопка «Настроить» вверху справа.");
	}

	private void BuildCharPanel(StackPanel p)
	{
		Section(p, "КТО ЖИВЁТ В ПИЛЮЛЕ");
		Adopt(p, CharGrid);
		Settings s = Settings.Current;
		Section(p, "ПРОГУЛКА ПО ЭКРАНУ");
		ProLock(p, "Персонаж гуляет по экрану");
		Switch(p, "Персонаж гуляет по экрану (ходит по окнам и панели задач)", s.PetWalk, delegate(bool v)
		{
			s.PetWalk = v;
			base.Dispatcher.BeginInvoke(new Action(RebuildExtra));
		});
		if (s.PetWalk)
		{
			Switch(p, "Персонаж убегает от курсора", s.PetFlee, delegate(bool v)
			{
				s.PetFlee = v;
			});
		}
		StackPanel stackPanel = new StackPanel();
		Section(stackPanel, "ЭМОЦИИ");
		if (CharPreview.Parent is UIElement el)
		{
			Adopt(stackPanel, el);
		}
		BuildPetPanel(p, stackPanel);
		More(p, "char", stackPanel);
	}

	private void BuildMusicPanel(StackPanel p)
	{
		Settings s = Settings.Current;
		Section(p, "МУЗЫКА В ПИЛЮЛЕ");
		Choice(p, s.MusicInPill ? s.MusicPillMode : "off", delegate(string v)
		{
			s.MusicInPill = v != "off";
			if (!(v == "off"))
			{
				s.MusicPillMode = v;
				s.LyricsInPill = v == "lyrics";
			}
		}, ("normal", "Обычная"), ("title", "С названием"), ("mini", "Мини-плеер"), ("lyrics", "С текстом песни"), ("off", "Не показывать"));
		string text = (s.MusicInPill ? (s.MusicPillMode switch
		{
			"normal" => "Обложка слева, эквалайзер справа, по центру — время.", 
			"title" => "Обложка, название песни и эквалайзер.", 
			"mini" => "Обложка, название и кнопки ⏮ ⏯ ⏭ прямо в пилюле — можно управлять, не открывая остров.", 
			_ => "Строчки песни бегут прямо в пилюле. Если текста нет — показывается название.", 
		}) : "Музыку в покое не видно: только часы и таймер, когда он идёт.");
		Hint(p, text);
		Section(p, "ОСТРОВ И МУЗЫКА");
		Switch(p, "Рамка острова светится и «танцует» в такт музыке", s.MusicReactive, delegate(bool v)
		{
			s.MusicReactive = v;
		});
		Switch(p, "Ставить музыку на паузу, пока идёт звонок (Telegram, Discord, Zoom)", s.PauseOnCall, delegate(bool v)
		{
			s.PauseOnCall = v;
		});
		Section(p, "МУЗЫКА ИЗ БРАУЗЕРА");
		Switch(p, "Музыка из Яндекс Браузера, ВК и других сайтов, которые Windows не видит", s.BrowserMusic, delegate(bool v)
		{
			s.BrowserMusic = v;
		});
		Hint(p, "Это проба: работает, но не всегда идеально.");
		Hint(p, "Остров смотрит, какой браузер сейчас звучит, и берёт песню из названия вкладки. Перемотки и длины трека нет. Пауза и переключение работают, если сайт слушается медиаклавиш.");
		StackPanel p2 = More(p, "music");
		Section(p2, "КАКОЙ ПЛЕЕР ПОКАЗЫВАТЬ");
		List<(string, string, bool)> source = Hub.Media.Sources();
		List<(string, string)> list = new List<(string, string)> { ("", "Автоматически") };
		list.AddRange(source.Select<(string, string, bool), (string, string)>(((string id, string name, bool playing) x) => (id: x.id, name: x.name)));
		if (!string.IsNullOrEmpty(s.PlayerSource) && !source.Any<(string, string, bool)>(((string id, string name, bool playing) x) => x.id == s.PlayerSource))
		{
			list.Add((s.PlayerSource, MediaService.Friendly(s.PlayerSource)));
		}
		Choice(p2, s.PlayerSource ?? "", delegate(string v)
		{
			Hub.Media.Choose(v);
		}, list.ToArray());
		Hint(p2, "«Автоматически» — остров сам переключается на тот плеер, где сейчас играет звук. Громкость плеера отдельно от общей — в разделе «Музыка» на острове (нажмите на подпись у ползунка).");
		Section(p2, "КРУГИ ПОД БИТЫ");
		Switch(p2, "Световые круги от обложки на каждый удар", s.BeatCircles, delegate(bool v)
		{
			s.BeatCircles = v;
		});
		Hint(p2, "Видно в плеере острова. Иногда удары пропускаются.");
	}

	private void BuildNotifyPanel(StackPanel p)
	{
		Settings s = Settings.Current;
		Section(p, "СООБЩЕНИЯ ИЗ ПРИЛОЖЕНИЙ");
		Switch(p, "Показывать сообщения Telegram, Discord, WhatsApp…", s.AppNotifications, delegate(bool v)
		{
			s.AppNotifications = v;
		});
		Label(p, "Не показывать сообщения от:");
		Adopt(p, MutedApps);
		Adopt(p, MutedHint);
		BuildMuted();
		Section(p, "ЗВОНКИ, ЗВУК И БАТАРЕЯ");
		Switch(p, "Звонки и микрофон — отдельным островком рядом", s.CallIsland, delegate(bool v)
		{
			s.CallIsland = v;
			Hub.Island?.RefreshMini();
		});
		Switch(p, "Громкость и яркость на острове", s.VolumeOsd && s.BrightnessOsd, delegate(bool v)
		{
			s.VolumeOsd = v;
			s.BrightnessOsd = v;
		});
		Switch(p, "Колёсико мыши над островом меняет громкость", s.WheelVolume, delegate(bool v)
		{
			s.WheelVolume = v;
		});
		Hint(p, "Ползунок яркости есть на главной острова. На ПК он двигает яркость самого монитора — если монитор это умеет (DDC/CI, обычно включено в меню монитора). Над плашкой яркости можно крутить колёсико.");
		Switch(p, "Батарея: зарядка, низкий заряд, садятся наушники, мышь или геймпад", s.BatteryNotify && s.DeviceBatteryNotify, delegate(bool v)
		{
			s.BatteryNotify = v;
			s.DeviceBatteryNotify = v;
		});
		Hint(p, "Заряд беспроводных устройств виден во вкладке «Компьютер». Windows знает его у большинства Bluetooth-устройств и геймпадов Xbox. Игровые мыши с отдельным приёмником часто не сообщают заряд.");
		StackPanel p2 = More(p, "notify");
		Section(p2, "ПЛАШКИ");
		Switch(p2, "Подключение наушников и колонок", s.DeviceNotify, delegate(bool v)
		{
			s.DeviceNotify = v;
		});
		Switch(p2, "Плашка «Скопировано» с кнопками: QR-код, в заметку, на полку", s.CopiedToast && s.CopyActions, delegate(bool v)
		{
			s.CopiedToast = v;
			s.CopyActions = v;
		});
		Switch(p2, "Смена раскладки и Caps Lock", s.ShowLayout && s.ShowCapsLock, delegate(bool v)
		{
			s.ShowLayout = v;
			s.ShowCapsLock = v;
		});
		Switch(p2, "Файл скачался: плашка и ход загрузки", s.ShowDownloads, delegate(bool v)
		{
			s.ShowDownloads = v;
		});
	}

	private void BuildGamesPanel(StackPanel p)
	{
		Settings s = Settings.Current;
		StackPanel p2 = Group(p, "Когда запущена игра", "Что делает остров, пока вы играете", "\ue7fc", "#30D158");
		ProLock(p2, "FPS и нагрузка в играх", gate: false);
		Adopt(p2, GameModeBox);
		BuildGames();
		p2 = Group(p, "Клавиатура в играх", null, "\ue765", "#0A84FF");
		ProLock(p2, "Клавиши WASD поверх игры");
		Switch(p2, "Показывать клавиши WASD поверх игры", s.KeysInGame, delegate(bool v)
		{
			s.KeysInGame = v;
		});
		Hint(p2, "Клики проходят в игру насквозь. С зажатым Ctrl клавиши можно перетащить, а правым кликом убрать.");
		p2 = Group(p, "Матч найден", "Пока вы в браузере или Discord, остров позовёт, когда игра нашла матч", "\uea8f", "#30D158");
		ProLock(p2, "«Матч найден!»");
		Switch(p2, "Показывать «Матч найден!» на острове со звуком", s.MatchFoundAlert, delegate(bool v)
		{
			s.MatchFoundAlert = v;
		});
		Hint(p2, "Работает с CS2, Dota 2, Valorant, League of Legends, Deadlock, Apex, Fortnite, PUBG, Rainbow Six, Overwatch 2, Marvel Rivals и другими. Нажмите на плашку — игра откроется, останется принять матч.");
		p2 = Group(p, "Интернет в играх", "Пинг рядом с FPS и подсказка, когда интернет начинает лагать", "\ue701", "#0A84FF");
		ProLock(p2, "Пинг, лаги, счёт и K/D");
		Switch(p2, "Показывать пинг и лаги", s.PingInGame && s.PingAlerts, delegate(bool v)
		{
			s.PingInGame = v;
			s.PingAlerts = v;
		});
		Hint(p2, "Остров подскажет, кто виноват: слабый Wi-Fi или роутер, провайдер, или что-то качается в фоне (Steam, торрент, обновление Windows). В итогах игры будет средний пинг и сколько раз лагало.");
		Switch(p2, "Счёт и K/D в CS2 и Dota 2, итог после матча", s.MatchStats, delegate(bool v)
		{
			s.MatchStats = v;
			if (v)
			{
				MatchStats.Start();
			}
		});
		Hint(p2, "Игра сама присылает острову счёт через официальную функцию Valve. Видите только вы. Включится со следующего запуска игры. В Dota 2 добавьте в параметры запуска: -gamestateintegration");
		StackPanel stackPanel = More(p, "games");
		Section(stackPanel, "ПРОВЕРИТЬ ИНТЕРНЕТ");
		TextBlock res = new TextBlock
		{
			Style = (Style)FindResource("TDim"),
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(2.0, 0.0, 0.0, 10.0),
			Visibility = Visibility.Collapsed
		};
		System.Windows.Controls.Button chk = null;
		chk = Ui.Chip(this, "Проверить интернет сейчас", async delegate
		{
			chk.IsEnabled = false;
			res.Visibility = Visibility.Visible;
			res.Text = Loc.T("Проверяю…");
			TextBlock textBlock = res;
			textBlock.Text = await NetPing.Check();
			chk.IsEnabled = true;
		}, "AccentBrush");
		chk.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
		chk.Margin = new Thickness(0.0, 0.0, 0.0, 8.0);
		stackPanel.Children.Add(chk);
		stackPanel.Children.Add(res);
		Section(stackPanel, "СВОИ КЛАВИШИ");
		Btn(stackPanel, "Свои клавиши (например C вместо Ctrl)…", delegate
		{
			if (Pro.Require("Клавиши WASD поверх игры"))
			{
				KeysSetupWindow.ShowOne();
			}
		});
		Section(stackPanel, "ЗАГРУЗКИ STEAM");
		ProLock(stackPanel, "Загрузки Steam");
		Switch(stackPanel, "Проценты загрузки в пилюле, а потом кнопка «Играть»", s.SteamDownloads, delegate(bool v)
		{
			s.SteamDownloads = v;
		});
	}

	private void BuildToolsPanel(StackPanel p)
	{
		Settings s = Settings.Current;
		Section(p, "СКРИНШОТ ОБЛАСТИ");
		ProLock(p, "Свой редактор скриншотов", gate: false);
		Choice(p, Pro.ScreenshotEditorOn ? "own" : "win", delegate(string v)
		{
			if (!(v == "own") || Pro.Require("Свой редактор скриншотов"))
			{
				s.ScreenshotEditor = v == "own";
			}
		}, ("own", "Свой редактор"), ("win", "Ножницы Windows"));
		Hint(p, Pro.ScreenshotEditorOn ? "Экран замирает, выделяете область и сразу рисуете: карандаш, маркер, линия, стрелка, рамка, текст, номера шагов, размытие. Enter — готово: картинка в буфере и в папке Картинки › Screenshots. Горячие клавиши: P, M, L, A, R, T, N, B, Ctrl+Z, Ctrl+C, Ctrl+S." : "Откроются стандартные «Ножницы» Windows.");
		System.Windows.Controls.Button button = Ui.Chip(this, "Попробовать сейчас", delegate
		{
			Hub.Island.Collapse();
			DispatcherTimer t = new DispatcherTimer
			{
				Interval = TimeSpan.FromMilliseconds(300L)
			};
			t.Tick += delegate
			{
				t.Stop();
				Hub.Screen.SnipArea();
			};
			t.Start();
		}, "AccentBrush");
		button.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
		button.Margin = new Thickness(0.0, 0.0, 0.0, 14.0);
		p.Children.Add(button);
		string text = Hotkeys.Text("shot");
		Hint(p, (text.Length > 0) ? string.Format(Loc.T("Быстро открыть: {0}. Сменить: «Система › Ещё › Горячие клавиши»."), text) : Loc.T("Можно открывать своим сочетанием, например Ctrl + Shift + S. Назначить: «Система › Ещё › Горячие клавиши»."));
		Screen[] screens = CaptureArea.Screens;
		if (screens.Length > 1)
		{
			Section(p, "СКРИНШОТ · МОНИТОР");
			Choice(p, s.ShotScreen, delegate(string v)
			{
				s.ShotScreen = v;
			}, Monitors(new(string, string)[3]
			{
				("all", "Все сразу"),
				("main", "Главный"),
				("mouse", "Где мышка")
			}));
			Hint(p, "Для скриншота области в своём редакторе и для скриншота всего экрана. «Ножницы» Windows всегда берут все мониторы.");
			Section(p, "ЗАПИСЬ ЭКРАНА · МОНИТОР");
			Choice(p, s.RecordScreen, delegate(string v)
			{
				s.RecordScreen = v;
			}, Monitors(new(string, string)[3]
			{
				("main", "Главный"),
				("mouse", "Где мышка"),
				("all", "Все сразу")
			}));
			Hint(p, "«Где мышка» — монитор, на котором мышка стоит в момент начала записи.");
		}
		Section(p, "ЗАПИСЬ ЭКРАНА · ЗВУК");
		ProLock(p, "Запись экрана");
		Choice(p, s.RecordAudio, delegate(string v)
		{
			s.RecordAudio = v;
		}, ("none", "Без звука"), ("system", "Звук компьютера"), ("both", "Компьютер и микрофон"));
		Hint(p, "Записи сохраняются в папку Видео › Visual Winda.");
		Section(p, "ПЕРЕВОД");
		ProLock(p, "Быстрый перевод");
		Switch(p, string.Format(Loc.T("{0} — перевести выделенный текст"), Hotkeys.Text("translate")), s.QuickTranslate, delegate(bool v)
		{
			s.QuickTranslate = v;
		});
		Choice(p, s.ToLang, delegate(string v)
		{
			s.TranslateTo = v;
			s.TranslateToSet = true;
		}, ("ru", "На русский"), ("uk", "На украинский"), ("en", "На английский"), ("de", "На немецкий"), ("es", "На испанский"), ("zh-CN", "На китайский"));
		Hint(p, "Выделите слово или фразу в браузере, игре, где угодно и нажмите " + Hotkeys.Text("translate") + " — перевод выедет в острове. Буфер обмена не меняется.");
		Hint(p, "Русский текст всегда переводится на английский, остальной — на выбранный язык. Переводит бесплатный Google Переводчик.");
		Section(p, "ЖИВЫЕ СУБТИТРЫ");
		ProLock(p, "Живые субтитры");
		Switch(p, "Переводить чужую речь", s.SubsTranslate, delegate(bool v)
		{
			s.SubsTranslate = v;
		});
		Hint(p, "Включаются кнопкой «Субтитры» на Главной или " + Hotkeys.Text("subs") + ". Речь распознаётся прямо на компьютере, в интернет уходит только текст для перевода. Подвинуть полосу: зажмите Ctrl и тащите.");
		Section(p, "РАСКЛАДКА");
		ProLock(p, "Раскладка сама");
		Switch(p, "Исправлять раскладку сама", s.AutoLayout, delegate(bool v)
		{
			s.AutoLayout = v;
		});
		Hint(p, ((AutoLayout.Problem != null) ? (AutoLayout.Problem + " ") : "") + "Набрали слово не в той раскладке, после пробела оно исправится. Исправило зря, сразу нажмите Backspace, и слово вернётся. " + Hotkeys.Text("fixlayout") + " переделывает последнее слово вручную. В играх не работает.");
		StackPanel p2 = More(p, "tools");
		Section(p2, "НАСТРОЙКА СУБТИТРОВ");
		Switch(p2, "Показывать оригинал под переводом", s.SubsOriginal, delegate(bool v)
		{
			s.SubsOriginal = v;
		});
		if (LiveSubs.WindowsCaptionsAvailable)
		{
			Switch(p2, "Свой Whisper вместо субтитров Windows (на 2-3 секунды медленнее)", s.SubsWhisper, delegate(bool v)
			{
				s.SubsWhisper = v;
				if (LiveSubs.Running)
				{
					LiveSubs.Stop();
					LiveSubs.Start();
				}
			});
		}
		Section(p2, "ПРИВАТНОСТЬ");
		Switch(p2, "Прятать остров на скриншотах и записи экрана", s.HideFromCapture, delegate(bool v)
		{
			s.HideFromCapture = v;
			Settings.RaiseChanged();
		});
		Hint(p2, "Остров не попадёт в скриншоты и видео. Пока включено, запись NVIDIA и Xbox может ругаться на «защищённое приложение».");
		Btn(p2, "Открыть папку со скриншотами", delegate
		{
			ScreenTools.Open(ScreenTools.ScreenshotsDir);
		});
		Section(p2, "НЕ СПАТЬ");
		Switch(p2, "Не давать компьютеру уснуть", KeepAwake.On, delegate(bool v)
		{
			KeepAwake.Set(v);
		});
		Hint(p2, "То же самое — плитка «Не спать» в пункте управления. Пока включено, в свёрнутом острове горит чашка ☕. После перезапуска острова выключается.");
		Section(p2, "ВСТАВКА БЕЗ ОФОРМЛЕНИЯ");
		Hint(p2, "Скопировали текст с сайта или из Word, а он вставляется с чужим шрифтом и цветом? Нажмите " + Hotkeys.Text("pasteplain") + " вместо Ctrl+V, и вставится только текст.");
		Section(p2, "СТАТИСТИКА И ИТОГИ НЕДЕЛИ");
		Switch(p2, "Считать время за компьютером и в программах", s.ScreenTime, delegate(bool v)
		{
			s.ScreenTime = v;
		});
		Hint(p2, "Считается только, пока вы за компьютером или что-то играет. Хранится только на этом компьютере, никуда не отправляется.");
		Hint(p2, "Цифры за сегодня — в пункте управления, плитка «Сегодня за ПК». В воскресенье вечером остров сам предложит итоги недели: красивую картинку, которую можно сохранить или отправить другу.");
		ProLock(p2, "Итоги недели");
		Btn(p2, "Показать итоги недели", delegate
		{
			WeekCardWindow.ShowCard();
		}, "AccentBrush");
		(string, string)[] Monitors(params (string, string)[] first)
		{
			List<(string, string)> list = new List<(string, string)>(first);
			for (int i = 0; i < screens.Length; i++)
			{
				list.Add(((i + 1).ToString(), Loc.T("Монитор") + " " + (i + 1) + " · " + screens[i].Bounds.Width + "×" + screens[i].Bounds.Height));
			}
			return list.ToArray();
		}
	}

	private void DisarmReset()
	{
		if (_resetArmed || _aboutResetArmed)
		{
			_resetArmed = (_aboutResetArmed = false);
			ResetBtn.Content = Loc.T("Сбросить настройки");
		}
	}

	private void BuildSystemPanel(StackPanel p)
	{
		Settings s = Settings.Current;
		if ((VersionText.Parent as FrameworkElement)?.Parent is UIElement el)
		{
			Adopt(p, el);
		}
		Section(p, "ЗАПУСК");
		Switch(p, "Запускать вместе с Windows", s.Autostart, delegate(bool v)
		{
			s.Autostart = v;
			Autostart.Apply(v, byUser: true);
		});
		Section(p, "ПРОИЗВОДИТЕЛЬНОСТЬ");
		Hint(p, Perf.WeakPc ? "Компьютер похож на слабый: в режиме «Авто» включается экономия" : "Компьютер мощный: в режиме «Авто» всё красиво");
		Choice(p, s.EcoMode ?? "auto", delegate(string v)
		{
			s.EcoMode = v;
		}, ("auto", "Авто"), ("off", "Красота"), ("balance", "Баланс"), ("on", "Экономия"));
		Hint(p, "Баланс: без теней, размытия, волнистого края и свечения под музыку, снега по экрану меньше. Подойдёт, если остров иногда подлагивает.");
		Hint(p, "Экономия: всё то же, плюс 30 кадров, без гирлянды, шапки и снега, короткие анимации и реже замеры в фоне. Для слабых компьютеров.");
		int num = ((s.EcoMode == "on") ? 2 : ((s.EcoMode == "balance") ? 1 : ((!(s.EcoMode == "off")) ? (Perf.WeakPc ? 2 : (Perf.AutoLite ? 1 : 0)) : 0)));
		if (Perf.AutoLite)
		{
			Hint(p, "Сейчас включена облегчённая графика: остров заметил, что анимации идут рывками.");
			Btn(p, "Вернуть эффекты", delegate
			{
				Perf.RestoreEffects();
				RebuildExtra();
			});
		}
		else if (num != Perf.Level)
		{
			System.Windows.Controls.Button button = Ui.Primary(this, "Перезапустить остров, чтобы применить", delegate
			{
				Settings.Save();
				App.Restart();
			});
			button.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			button.Margin = new Thickness(0.0, 6.0, 0.0, 10.0);
			p.Children.Add(button);
		}
		Section(p, "НА ВЕСЬ ЭКРАН");
		Choice(p, s.ShowInFullscreen ? "show" : "hide", delegate(string v)
		{
			s.ShowInFullscreen = v == "show";
		}, ("hide", "Прятать остров"), ("show", "Не прятать"));
		Hint(p, s.ShowInFullscreen ? "Остров останется сверху, даже когда программа развёрнута на весь экран. В играх он только показывает, а клики проходят в игру." : ("Спрятанный остров достаётся сочетанием " + Hotkeys.Text("hide") + "."));
		Screen[] array = (from x in Screen.AllScreens
			orderby x.Bounds.X, x.Bounds.Y
			select x).ToArray();
		if (array.Length > 1)
		{
			Section(p, "МОНИТОР");
			List<(string, string)> list = new List<(string, string)> { ("0", "Всегда главный") };
			for (int i = 0; i < array.Length; i++)
			{
				list.Add(((i + 1).ToString(), Loc.T("Монитор") + " " + (i + 1) + " · " + array[i].Bounds.Width + "×" + array[i].Bounds.Height));
			}
			Choice(p, s.MonitorIndex.ToString(), delegate(string v)
			{
				s.MonitorIndex = int.Parse(v);
			}, list.ToArray());
			Hint(p, "«Всегда главный» идёт за Windows: смените главный монитор в Windows, и остров переедет туда же. Номер оставит остров на одном экране.");
		}
		BuildConfig(p);
		Section(p, "ОБНОВЛЕНИЕ");
		BuildUpdateBlock(p, version: false);
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 4.0, 0.0, 4.0)
		};
		(string, Action, string)[] array2 = new(string, Action, string)[3]
		{
			("Наш Telegram-канал", delegate
			{
				App.OpenTelegram();
			}, "AccentBrush"),
			("Сообщить о баге", delegate
			{
				BugReport.Send();
			}, "AccentBrush"),
			("Выйти из Visual Winda", delegate
			{
				((App)System.Windows.Application.Current).Quit();
			}, "FgDimBrush")
		};
		for (int j = 0; j < array2.Length; j++)
		{
			(string, Action, string) tuple = array2[j];
			string item = tuple.Item1;
			Action item2 = tuple.Item2;
			string item3 = tuple.Item3;
			Action a = item2;
			System.Windows.Controls.Button button2 = Ui.Chip(this, item, delegate
			{
				a();
			}, item3);
			button2.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			wrapPanel.Children.Add(button2);
		}
		p.Children.Add(wrapPanel);
		StackPanel stackPanel = More(p, "system");
		Section(stackPanel, "ЖЕСТЫ И КЛАВИШИ");
		Adopt(stackPanel, GesturesText);
		Switch(stackPanel, "Командная строка по " + Hotkeys.Text("launcher"), s.LauncherHotkey, delegate(bool v)
		{
			s.LauncherHotkey = v;
		});
		Adopt(stackPanel, HotkeysBox);
		BuildHotkeys();
		Section(stackPanel, "ПРЯТАТЬ ОСТРОВ");
		Label(stackPanel, "В браузере (Chrome, Яндекс, Edge, Opera, Firefox…)");
		Choice(stackPanel, (!s.HideInBrowser) ? "no" : (s.BrowserHideNear ? "near" : "yes"), delegate(string v)
		{
			s.HideInBrowser = v != "no";
			s.BrowserHideNear = v == "near";
		}, ("no", "Не прятать"), ("yes", "Прятать"), ("near", "Только когда мышь у вкладок"));
		Switch(stackPanel, "Прятать, когда любое окно развёрнуто", s.HideWhenMaximized, delegate(bool v)
		{
			s.HideWhenMaximized = v;
		});
		Label(stackPanel, "Поверх этих программ:");
		Adopt(stackPanel, HiddenApps);
		if (HideBox.Parent is UIElement el2)
		{
			Adopt(stackPanel, el2);
		}
		Hint(stackPanel, "Сейчас открыты (нажмите, чтобы добавить):");
		Adopt(stackPanel, Running);
		BuildHidden();
		BuildRunning();
		Section(stackPanel, "МЕСТО НА ЭКРАНЕ");
		if (array.Length > 1)
		{
			Label(stackPanel, "Показывать остров ещё и на других мониторах");
			string deviceName = IslandWindow.IslandScreen.DeviceName;
			List<(string, string)> list2 = new List<(string, string)>
			{
				("", "Нет"),
				("all", (array.Length > 2) ? "На всех" : "Да")
			};
			if (array.Length > 2)
			{
				for (int k = 0; k < array.Length; k++)
				{
					if (array[k].DeviceName != deviceName)
					{
						list2.Add(((k + 1).ToString(), Loc.T("Монитор") + " " + (k + 1)));
					}
				}
			}
			string current = (list2.Any(((string, string) c) => c.Item1 == (s.MirrorScreens ?? "")) ? (s.MirrorScreens ?? "") : "all");
			Choice(stackPanel, current, delegate(string v)
			{
				s.MirrorScreens = v;
			}, list2.ToArray());
			Hint(stackPanel, "На другом мониторе появится копия пилюли: время, музыка, таймер, FPS в игре. Нажмите на неё, и остров откроется прямо там.");
		}
		Switch(stackPanel, "Закрепить остров на месте", s.IslandLocked, delegate(bool v)
		{
			s.IslandLocked = v;
		});
		Hint(stackPanel, "Остров можно двигать вдоль верхнего края: зажмите его и потяните в сторону. У середины он прилипает. В игре (режим «Показывать FPS») зажмите Ctrl и тащите: место в играх запомнится отдельно, на рабочем столе остров вернётся на своё.");
		if (s.IslandPosXGame > -2.0)
		{
			Btn(stackPanel, "В играх — как на рабочем столе", delegate
			{
				s.IslandPosXGame = -9.0;
				Settings.Save();
				RebuildExtra();
			});
		}
		if (Math.Abs(s.IslandPosX) > 0.001)
		{
			Btn(stackPanel, "Вернуть в центр", delegate
			{
				Hub.Island?.CenterIsland();
				RebuildExtra();
			});
		}
		Section(stackPanel, "КУРСОР");
		Hint(stackPanel, "Если мышь не трогать, курсор сам исчезнет. Шевельните мышь, и он вернётся");
		Choice(stackPanel, s.HideCursorSec.ToString(), delegate(string v)
		{
			s.HideCursorSec = int.Parse(v);
		}, ("0", "Не прятать"), ("3", "Через 3 с"), ("5", "Через 5 с"), ("10", "Через 10 с"));
		Section(stackPanel, "ПРИЛОЖЕНИЕ VPN (ПЛИТКА В ПУНКТЕ УПРАВЛЕНИЯ)");
		if (VpnBox.Parent is UIElement el3)
		{
			Adopt(stackPanel, el3);
		}
		Section(stackPanel, "ЧАСТОТА КАДРОВ");
		int hz = Perf.MonitorHz();
		int maxV = Math.Max(30, hz);
		SliderRow(stackPanel, 30.0, maxV, 5.0, (s.FpsLimit <= 0) ? maxV : Math.Min(s.FpsLimit, maxV), (double v) => (!(v >= (double)maxV)) ? ((int)v).ToString() : (Loc.T("макс") + " · " + hz), null, delegate(double v)
		{
			s.FpsLimit = ((!(v >= (double)maxV)) ? ((int)v) : 0);
		});
		Hint(stackPanel, string.Format(Loc.T("Справа — как у вашего монитора ({0} Гц), так плавнее всего. Если остров грузит компьютер, поставьте 60 или 30. Меняется после перезапуска."), hz));
		Switch(stackPanel, "Отрисовка через видеокарту", s.GpuRender, delegate(bool v)
		{
			s.GpuRender = v;
		});
		Hint(stackPanel, "Остров и виджеты рисуются видеокартой: плавнее, особенно когда открыта игра или видео. Если остров пропал, мигает или не нажимается, выключите. Меняется после перезапуска.");
		Btn(stackPanel, "Перезапустить остров", delegate
		{
			App.Restart();
		}, "AccentBrush");
		Section(stackPanel, "ДАННЫЕ");
		Btn(stackPanel, "Открыть папку с данными", delegate
		{
			Directory.CreateDirectory(Settings.Dir);
			ScreenTools.Open(Settings.Dir);
		});
		Hint(stackPanel, "Там лежат настройки, заметки, виджеты, полка и календарь.");
		Btn(stackPanel, _resetArmed ? "Точно сбросить? Нажмите ещё раз" : "Сбросить все настройки", delegate(object o, RoutedEventArgs e)
		{
			if (!_resetArmed)
			{
				_resetArmed = true;
				_resetAt = Environment.TickCount64;
				RebuildExtra();
			}
			else if (Environment.TickCount64 - _resetAt >= 800)
			{
				_resetArmed = false;
				Reset_Click(o, e);
				RebuildExtra();
				ResetDone();
			}
		}, _resetArmed ? "AccentBrush" : "FgBrush");
		Hint(stackPanel, "Всё вернётся как после установки. Заметки, полка, виджеты, календарь и вход в «Сообщество» останутся.");
		Section(stackPanel, Loc.Raw(Loc.Uk ? "Мова · Language" : "Язык · Language"));
		BuildLanguage(stackPanel);
	}

	private void InitMine()
	{
		PanelVoice.Children.Insert(PanelVoice.Children.IndexOf(DictateBox), _mineBox);
	}

	private void RedrawMine(bool sure = false)
	{
		if (!sure)
		{
			_mineSure = 0L;
		}
		BuildMine();
		Cardify(_mineBox);
		ApplyMineLock();
	}

	private void ApplyMineLock()
	{
		Gate(_mineBox, "Свои голосовые команды", !Pro.Has);
	}

	private void BuildMine()
	{
		StackPanel mineBox = _mineBox;
		mineBox.Children.Clear();
		Section(mineBox, "МОИ КОМАНДЫ");
		if (_mineEdit != null)
		{
			BuildMineEditor(mineBox);
			return;
		}
		Hint(mineBox, "Скажите своё слово, и остров откроет всё по порядку. Например, «Винда, фильм»: сначала папка, потом сам файл.");
		if (Settings.Current.WakeWord && !VoiceService.ModelReady)
		{
			Hint(mineBox, "По имени остров пока понимает только обычные русские слова. Для названий вроде «дискорд» скачайте распознавание речи здесь же, в разделе «Голос».");
		}
		List<MyCommand> myCommands = Settings.Current.MyCommands;
		for (int i = 0; i < myCommands.Count; i++)
		{
			int at = i;
			MyCommand c = myCommands[i];
			Border border = MineRow();
			StackPanel stackPanel = new StackPanel
			{
				VerticalAlignment = VerticalAlignment.Center
			};
			stackPanel.Children.Add(new TextBlock
			{
				Style = (Style)FindResource("T"),
				Text = "«" + c.Phrase + "»",
				FontWeight = FontWeights.SemiBold,
				TextTrimming = TextTrimming.CharacterEllipsis
			});
			stackPanel.Children.Add(new TextBlock
			{
				Style = (Style)FindResource("TDim"),
				Text = string.Join(" → ", c.Steps.Select((MyStep s) => s.Name)),
				TextTrimming = TextTrimming.CharacterEllipsis,
				Margin = new Thickness(0.0, 2.0, 8.0, 0.0)
			});
			((Grid)border.Child).Children.Add(stackPanel);
			Grid.SetColumn(stackPanel, 1);
			StackPanel stackPanel2 = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal,
				VerticalAlignment = VerticalAlignment.Center
			};
			stackPanel2.Children.Add(MineIcon("\ue768", "Проверить", delegate
			{
				MyCommands.Run(c);
			}));
			stackPanel2.Children.Add(MineIcon("\ue70f", "Изменить", delegate
			{
				_mineAt = at;
				OpenMine(c.Copy());
			}));
			((Grid)border.Child).Children.Add(stackPanel2);
			Grid.SetColumn(stackPanel2, 2);
			mineBox.Children.Add(border);
		}
		if (myCommands.Count < 50)
		{
			System.Windows.Controls.Button button = Ui.Chip(this, "Добавить команду", delegate
			{
				_mineAt = -1;
				OpenMine(new MyCommand());
			}, "AccentBrush");
			button.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			button.Margin = new Thickness(0.0, 4.0, 0.0, 10.0);
			mineBox.Children.Add(button);
		}
		else
		{
			Hint(mineBox, "Больше 50 команд добавить нельзя.");
		}
	}

	private void OpenMine(MyCommand c)
	{
		_mineEdit = c;
		_mineAdd = (_mineNote = null);
		_mineText = "";
		RedrawMine();
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			_mineBox.BringIntoView(new Rect(0.0, -20.0, 10.0, 420.0));
		}, DispatcherPriority.Loaded);
	}

	private void CloseMine()
	{
		_mineEdit = null;
		_mineAdd = (_mineNote = null);
		_mineText = "";
		RedrawMine();
	}

	private void BuildMineEditor(StackPanel p)
	{
		MyCommand c = _mineEdit;
		Label(p, "Что сказать");
		System.Windows.Controls.TextBox phrase = new System.Windows.Controls.TextBox
		{
			Text = c.Phrase,
			Tag = Loc.T("Например: фильм"),
			MaxLength = 40,
			Margin = new Thickness(0.0, 0.0, 0.0, 12.0)
		};
		TextBlock note = null;
		phrase.TextChanged += delegate
		{
			c.Phrase = phrase.Text;
			_mineNote = null;
			if (note != null)
			{
				note.Visibility = Visibility.Collapsed;
			}
		};
		p.Children.Add(phrase);
		Label(p, "Что сделать по порядку");
		for (int i = 0; i < c.Steps.Count; i++)
		{
			int at = i;
			MyStep s = c.Steps[i];
			Border border = MineRow();
			StackPanel stackPanel = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal,
				VerticalAlignment = VerticalAlignment.Center
			};
			stackPanel.Children.Add(new TextBlock
			{
				Style = (Style)FindResource("TDim"),
				Text = (i + 1).ToString(),
				Width = 20.0,
				VerticalAlignment = VerticalAlignment.Center
			});
			stackPanel.Children.Add(new TextBlock
			{
				Style = (Style)FindResource("Icon"),
				Text = MyCommands.Glyph(s.Kind),
				FontSize = 15.0,
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(0.0, 0.0, 10.0, 0.0)
			});
			((Grid)border.Child).Children.Add(stackPanel);
			TextBlock element = new TextBlock
			{
				Style = (Style)FindResource("T"),
				Text = s.Name,
				ToolTip = s.Target,
				VerticalAlignment = VerticalAlignment.Center,
				TextTrimming = TextTrimming.CharacterEllipsis,
				Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
			};
			Grid.SetColumn(element, 1);
			((Grid)border.Child).Children.Add(element);
			StackPanel stackPanel2 = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal
			};
			if (i > 0)
			{
				stackPanel2.Children.Add(MineIcon("\ue70e", "Выше", delegate
				{
					Move(-1);
				}));
			}
			if (i < c.Steps.Count - 1)
			{
				stackPanel2.Children.Add(MineIcon("\ue70d", "Ниже", delegate
				{
					Move(1);
				}));
			}
			stackPanel2.Children.Add(MineIcon("\ue711", "Убрать шаг", delegate
			{
				c.Steps.RemoveAt(at);
				RedrawMine();
			}));
			Grid.SetColumn(stackPanel2, 2);
			((Grid)border.Child).Children.Add(stackPanel2);
			p.Children.Add(border);
			void Move(int d)
			{
				c.Steps.RemoveAt(at);
				c.Steps.Insert(at + d, s);
				RedrawMine();
			}
		}
		WrapPanel wrap;
		if (c.Steps.Count < 10)
		{
			wrap = new WrapPanel
			{
				Margin = new Thickness(0.0, 4.0, 0.0, 6.0)
			};
			Add("Папка", delegate
			{
				OpenFolderDialog openFolderDialog = new OpenFolderDialog
				{
					Title = Loc.T("Какую папку открыть")
				};
				if (openFolderDialog.ShowDialog().GetValueOrDefault())
				{
					AddMine("folder", openFolderDialog.FolderName, FileTitle(openFolderDialog.FolderName));
				}
			});
			Add("Файл", delegate
			{
				Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog
				{
					Title = Loc.T("Какой файл открыть"),
					DereferenceLinks = false
				};
				if (openFileDialog.ShowDialog().GetValueOrDefault())
				{
					AddMine("file", openFileDialog.FileName, FileTitle(openFileDialog.FileName));
				}
			});
			Add("Программа", delegate
			{
				Field("app");
			}, "app");
			Add("Сайт", delegate
			{
				Field("site");
			}, "site");
			Add("Команда острова", delegate
			{
				Field("say");
			}, "say");
			p.Children.Add(wrap);
			if (_mineAdd != null)
			{
				BuildMineField(p);
			}
		}
		if (_mineNote != null)
		{
			note = new TextBlock
			{
				Style = (Style)FindResource("T"),
				Text = Loc.T(_mineNote),
				Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(byte.MaxValue, 159, 10)),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(2.0, 0.0, 0.0, 10.0)
			};
			p.Children.Add(note);
		}
		WrapPanel row = new WrapPanel
		{
			Margin = new Thickness(0.0, 4.0, 0.0, 4.0)
		};
		Btn("Сохранить", SaveMine, "AccentBrush");
		if (c.Steps.Count > 0)
		{
			Btn("Проверить", delegate
			{
				MyCommands.Run(c.Copy());
			});
		}
		Btn("Отмена", CloseMine);
		if (_mineAt >= 0)
		{
			Btn((_mineSure > 0) ? "Точно удалить?" : "Удалить", delegate
			{
				if (_mineSure == 0L)
				{
					_mineSure = Environment.TickCount64;
					RedrawMine(sure: true);
				}
				else if (Environment.TickCount64 - _mineSure >= 800)
				{
					if (_mineAt < Settings.Current.MyCommands.Count)
					{
						Settings.Current.MyCommands.RemoveAt(_mineAt);
					}
					Settings.Save();
					CloseMine();
				}
			});
		}
		p.Children.Add(row);
		void Add(string text, Action go, string kind = null)
		{
			System.Windows.Controls.Button button2 = Ui.Chip(this, text, delegate
			{
				go();
			});
			button2.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			if (kind != null && _mineAdd == kind)
			{
				Chosen(button2);
			}
			wrap.Children.Add(button2);
		}
		void Btn(string text, Action go, string fg = "FgBrush")
		{
			System.Windows.Controls.Button button = Ui.Chip(this, text, delegate
			{
				go();
			}, fg);
			button.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			row.Children.Add(button);
		}
		void Field(string kind)
		{
			_mineAdd = ((_mineAdd == kind) ? null : kind);
			_mineText = "";
			_mineNote = null;
			RedrawMine();
		}
	}

	private void BuildMineField(StackPanel p)
	{
		string kind = _mineAdd;
		System.Windows.Controls.TextBox box = new System.Windows.Controls.TextBox
		{
			Text = _mineText,
			Tag = Loc.T((kind == "app") ? "Название программы" : ((kind == "site") ? "Адрес сайта, например kinopoisk.ru" : "Что сказать острову, например: громкость 30")),
			MaxLength = 400,
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
		};
		p.Children.Add(box);
		WrapPanel under = new WrapPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
		p.Children.Add(under);
		box.TextChanged += delegate
		{
			_mineText = box.Text;
			if (kind == "app")
			{
				Fill();
			}
		};
		box.KeyDown += delegate(object o, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Return)
			{
				e.Handled = true;
				Go();
			}
		};
		Fill();
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			box.Focus();
		}, DispatcherPriority.Loaded);
		void Fill()
		{
			under.Children.Clear();
			if (kind != "app")
			{
				System.Windows.Controls.Button button = Ui.Chip(this, "Добавить", delegate
				{
					Go();
				}, "AccentBrush");
				button.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
				under.Children.Add(button);
			}
			else
			{
				string text = box.Text.Trim();
				List<AppEntry> list = Hub.Apps?.Search(text).Take(8).ToList();
				if (text.Length <= 0 || (list != null && list.Count != 0))
				{
					foreach (AppEntry a in list ?? new List<AppEntry>())
					{
						System.Windows.Controls.Button button2 = Ui.Chip(this, (a.Name.Length > 34) ? (a.Name.Substring(0, 34) + "…") : a.Name, delegate
						{
							AddMine("app", a.Path, a.Name);
						});
						button2.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
						under.Children.Add(button2);
					}
					return;
				}
				under.Children.Add(new TextBlock
				{
					Style = (Style)FindResource("TDim"),
					Text = Loc.T("Не нашёл такую программу. Её можно выбрать через «Файл»."),
					TextWrapping = TextWrapping.Wrap,
					Margin = new Thickness(2.0, 0.0, 0.0, 6.0)
				});
			}
		}
		void Go()
		{
			if (box.Text.Trim().Length > 0)
			{
				TakeMine();
				RedrawMine();
			}
		}
	}

	private bool TakeMine()
	{
		string text = _mineText.Trim();
		if (_mineAdd == null || text.Length == 0)
		{
			return true;
		}
		if (_mineAdd == "app")
		{
			AppEntry appEntry = Hub.Apps?.Search(text).FirstOrDefault();
			if (appEntry == null)
			{
				_mineNote = "Не нашёл такую программу. Её можно выбрать через «Файл».";
				return false;
			}
			AddMine("app", appEntry.Path, appEntry.Name);
		}
		else if (_mineAdd == "site")
		{
			string text2 = MyCommands.SiteUrl(text);
			if (text2 == null)
			{
				_mineNote = "Это не похоже на адрес сайта";
				return false;
			}
			AddMine("site", text2, new Uri(text2).Host.Replace("www.", ""));
		}
		else
		{
			if (MyCommands.Find(text) != null)
			{
				_mineNote = "Это другая ваша команда. Команду из команды запустить нельзя.";
				return false;
			}
			AddMine("say", text, "«" + text + "»");
		}
		return true;
	}

	private void AddMine(string kind, string target, string name)
	{
		if (_mineEdit != null && _mineEdit.Steps.Count < 10)
		{
			_mineEdit.Steps.Add(new MyStep
			{
				Kind = kind,
				Target = target,
				Name = name
			});
			_mineAdd = (_mineNote = null);
			_mineText = "";
			RedrawMine();
		}
	}

	private void SaveMine()
	{
		if (!Pro.Require("Свои голосовые команды"))
		{
			return;
		}
		if (!TakeMine())
		{
			RedrawMine();
			return;
		}
		MyCommand mineEdit = _mineEdit;
		List<MyCommand> myCommands = Settings.Current.MyCommands;
		mineEdit.Phrase = mineEdit.Phrase.Trim();
		string key = MyCommands.Key(mineEdit.Phrase);
		_mineNote = ((key.Length == 0) ? "Напишите, что говорить острову" : ((mineEdit.Steps.Count == 0) ? "Добавьте хотя бы один шаг" : (myCommands.Where((MyCommand x, int i) => i != _mineAt).Any((MyCommand x) => MyCommands.Key(x.Phrase) == key) ? "Такая команда уже есть" : null)));
		if (_mineNote != null)
		{
			RedrawMine();
			return;
		}
		if (_mineAt >= 0 && _mineAt < myCommands.Count)
		{
			myCommands[_mineAt] = mineEdit;
		}
		else
		{
			myCommands.Add(mineEdit);
		}
		Settings.Save();
		CloseMine();
	}

	private static string FileTitle(string path)
	{
		string fileName = System.IO.Path.GetFileName(path.TrimEnd('\\', '/'));
		if (!string.IsNullOrEmpty(fileName))
		{
			return fileName;
		}
		return path;
	}

	private Border MineRow()
	{
		Grid grid = new Grid();
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		Border border = new Border();
		border.CornerRadius = new CornerRadius(12.0);
		border.Padding = new Thickness(12.0, 7.0, 6.0, 7.0);
		border.MinHeight = 44.0;
		border.Margin = new Thickness(0.0, 0.0, 0.0, 6.0);
		border.Child = grid;
		border.SetResourceReference(Border.BackgroundProperty, "CardBrush");
		return border;
	}

	private System.Windows.Controls.Button MineIcon(string glyph, string tip, Action go)
	{
		System.Windows.Controls.Button button = new System.Windows.Controls.Button();
		button.Style = (Style)FindResource("Ghost");
		button.Content = new TextBlock
		{
			Style = (Style)FindResource("Icon"),
			Text = glyph,
			FontSize = 13.0
		};
		button.ToolTip = Loc.T(tip);
		button.Width = 32.0;
		button.Height = 30.0;
		button.Padding = new Thickness(0.0);
		button.Click += delegate
		{
			go();
		};
		return button;
	}

	private void InitExtraNavs()
	{
		AddExtraNav("pro", "\ue734", "Visual Winda Pro", BuildProPanel, 99);
		AddExtraNav("friends", "\ue716", "Сообщество", BuildFriendsPanel, 99);
		AddExtraNav("island", "\ue7f4", "Остров", BuildIslandPanel, 99);
		AddExtraNav("char", "\ue77b", "Персонаж и питомец", BuildCharPanel, 99);
		AddExtraNav("holiday", "\ue706", "Праздники", BuildHoliday, 99);
		AddExtraNav("desktop", "\ue771", "Рабочий стол", BuildDesktopPanel, 99);
		AddExtraNav("music", "\ue8d6", "Музыка", BuildMusicPanel, 99);
		AddExtraNav("notify", "\uea8f", "Уведомления", BuildNotifyPanel, 99);
		AddExtraNav("games", "\ue7fc", "Игры", BuildGamesPanel, 99);
		AddExtraNav("tools", "\uea80", "Инструменты", BuildToolsPanel, 99);
		AddExtraNav("phone", "\ue8ea", "Телефон", BuildPhonePanel, 99);
		AddExtraNav("system", "\ue770", "Система", BuildSystemPanel, 99);
		PanelBehavior.Children.Remove(GameModeBox);
		ReorderNav();
	}

	private void AddExtraNav(string id, string icon, string title, Action<StackPanel> build, int index)
	{
		System.Windows.Controls.RadioButton radioButton = new System.Windows.Controls.RadioButton
		{
			GroupName = "nav",
			Style = (Style)FindResource("Nav")
		};
		StackPanel stackPanel = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal
		};
		TextBlock textBlock = new TextBlock
		{
			Text = icon,
			FontSize = 14.0,
			Style = (Style)FindResource("Icon")
		};
		textBlock.SetBinding(TextBlock.ForegroundProperty, new System.Windows.Data.Binding("Foreground")
		{
			RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(System.Windows.Controls.RadioButton), 1)
		});
		stackPanel.Children.Add(textBlock);
		stackPanel.Children.Add(new TextBlock
		{
			Text = title,
			Margin = new Thickness(10.0, 0.0, 0.0, 0.0)
		});
		radioButton.Content = stackPanel;
		radioButton.Checked += delegate
		{
			ShowExtra(id);
		};
		NavList.Children.Insert(Math.Min(index, NavList.Children.Count), radioButton);
		_extra[id] = (radioButton, build);
	}

	private void ShowExtra(string id)
	{
		DisarmReset();
		_extraId = id;
		UIElement[] array = new UIElement[6] { PanelLook, PanelBehavior, PanelNotify, PanelAbout, PanelChar, PanelVoice };
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Visibility = Visibility.Collapsed;
		}
		RebuildExtra();
		PanelExtra.Visibility = Visibility.Visible;
		Scroll.ScrollToTop();
	}

	private void RebuildExtra()
	{
		if (_extraId != null && _extra.TryGetValue(_extraId, out (System.Windows.Controls.RadioButton, Action<StackPanel>) value))
		{
			double verticalOffset = Scroll.VerticalOffset;
			PanelExtra.Children.Clear();
			_gates.Clear();
			_lockBtn = false;
			value.Item2(PanelExtra);
			ApplyProGates();
			Cardify(PanelExtra);
			StyleMore(PanelExtra);
			Scroll.ScrollToVerticalOffset(verticalOffset);
		}
	}

	private void BuildFriendsPanel(StackPanel p)
	{
		if (_friendsView == null)
		{
			_friendsView = new FriendsView(this);
		}
		if (_friendsView.Parent is System.Windows.Controls.Panel panel)
		{
			panel.Children.Remove(_friendsView);
		}
		p.Children.Add(_friendsView);
	}

	private bool OpenExtra(string id)
	{
		id = MapNav(id);
		if (id == null || !_extra.TryGetValue(id, out (System.Windows.Controls.RadioButton, Action<StackPanel>) value))
		{
			return false;
		}
		if (value.Item1.IsChecked.GetValueOrDefault())
		{
			ShowExtra(id);
		}
		else
		{
			value.Item1.IsChecked = true;
		}
		return true;
	}

	private void BuildIslandColors()
	{
		if (_colors == null)
		{
			_colors = new WrapPanel
			{
				Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
			};
		}
		_colors.Children.Clear();
		string cur = Pro.IslandColor;
		TextBlock textBlock = new TextBlock
		{
			Text = "\ue790",
			FontFamily = new System.Windows.Media.FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
			FontSize = 13.0,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		FrameworkElement element = Swatch("", "Как в теме", (System.Windows.Media.Brush)FindResource("CardStrongBrush"), textBlock);
		_colors.Children.Add(element);
		string[] islandColors = ThemeManager.IslandColors;
		foreach (string text in islandColors)
		{
			_colors.Children.Add(Swatch(text, text, new SolidColorBrush(ThemeManager.C(text))));
		}
		bool customSel = !string.IsNullOrEmpty(cur) && !((ReadOnlySpan<string>)ThemeManager.IslandColors).Contains(cur, (IEqualityComparer<string>?)StringComparer.OrdinalIgnoreCase);
		TextBlock child2 = new TextBlock
		{
			Text = "\ue710",
			FontFamily = new System.Windows.Media.FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
			FontSize = 12.0,
			Foreground = System.Windows.Media.Brushes.White,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush(new GradientStopCollection
		{
			new GradientStop(ThemeManager.C("#FF3B30"), 0.0),
			new GradientStop(ThemeManager.C("#FFD60A"), 0.33),
			new GradientStop(ThemeManager.C("#30D158"), 0.55),
			new GradientStop(ThemeManager.C("#0A84FF"), 0.8),
			new GradientStop(ThemeManager.C("#BF5AF2"), 1.0)
		}, 45.0);
		Border border = new Border
		{
			Width = 30.0,
			Height = 30.0,
			CornerRadius = new CornerRadius(15.0),
			Background = (customSel ? ((System.Windows.Media.Brush)new SolidColorBrush(ThemeManager.C(cur))) : ((System.Windows.Media.Brush)linearGradientBrush)),
			Child = child2,
			Margin = new Thickness(0.0, 0.0, 8.0, 8.0),
			Cursor = System.Windows.Input.Cursors.Hand,
			ToolTip = "Любой свой цвет",
			BorderThickness = new Thickness(customSel ? 2.5 : 0.0),
			BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(10, 132, byte.MaxValue))
		};
		border.MouseLeftButtonUp += delegate
		{
			if (!Pro.Require("Свой цвет острова"))
			{
				return;
			}
			using ColorDialog colorDialog = new ColorDialog
			{
				FullOpen = true,
				AnyColor = true
			};
			if (customSel)
			{
				System.Windows.Media.Color color = ThemeManager.C(cur);
				colorDialog.Color = System.Drawing.Color.FromArgb(color.R, color.G, color.B);
			}
			if (colorDialog.ShowDialog() == DialogResult.OK)
			{
				Settings.Current.IslandColor = $"#{colorDialog.Color.R:X2}{colorDialog.Color.G:X2}{colorDialog.Color.B:X2}";
				ThemeManager.Apply();
				Settings.Save();
				BuildIslandColors();
			}
		};
		_colors.Children.Add(border);
		FrameworkElement Swatch(string hex, string tip, System.Windows.Media.Brush fill, UIElement child = null)
		{
			bool flag = string.Equals(cur, hex, StringComparison.OrdinalIgnoreCase);
			Border border2 = new Border();
			border2.Width = 30.0;
			border2.Height = 30.0;
			border2.CornerRadius = new CornerRadius(15.0);
			border2.Background = fill;
			border2.Margin = new Thickness(0.0, 0.0, 8.0, 8.0);
			border2.Cursor = System.Windows.Input.Cursors.Hand;
			border2.BorderThickness = new Thickness(flag ? 2.5 : 1.0);
			border2.ToolTip = tip;
			border2.Child = child;
			border2.BorderBrush = (flag ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(10, 132, byte.MaxValue)) : new SolidColorBrush(System.Windows.Media.Color.FromArgb(60, 128, 128, 128)));
			border2.MouseEnter += delegate
			{
				ThemeManager.PreviewColor = hex;
				ThemeManager.Apply();
			};
			border2.MouseLeave += delegate
			{
				if (ThemeManager.PreviewColor == hex)
				{
					ThemeManager.PreviewColor = null;
					ThemeManager.Apply();
				}
			};
			border2.MouseLeftButtonUp += delegate
			{
				if (!(hex != "") || Pro.Require("Свой цвет острова"))
				{
					ThemeManager.PreviewColor = null;
					if (!Pro.Has)
					{
						ThemeManager.Apply();
					}
					else
					{
						Settings.Current.IslandColor = hex;
						ThemeManager.Apply();
						Settings.Save();
						BuildIslandColors();
					}
				}
			};
			return border2;
		}
	}

	private FrameworkElement BuildTextColors()
	{
		if (_textColors == null)
		{
			_textColors = new WrapPanel
			{
				Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
			};
		}
		_textColors.Children.Clear();
		string textColor = Pro.TextColor;
		Dot(null, Loc.T("Как в теме"), textColor == "", delegate
		{
			Set("");
		}, "\ue8d2");
		string[] textHex = TextHex;
		foreach (string hex2 in textHex)
		{
			Dot(new SolidColorBrush(ThemeManager.C(hex2)), hex2, string.Equals(textColor, hex2, StringComparison.OrdinalIgnoreCase), delegate
			{
				Set(hex2);
			});
		}
		bool flag = textColor != "" && !((ReadOnlySpan<string>)TextHex).Contains(textColor, (IEqualityComparer<string>?)StringComparer.OrdinalIgnoreCase);
		System.Windows.Media.Brush fill2 = (flag ? ((System.Windows.Media.Brush)new SolidColorBrush(ThemeManager.C(textColor))) : ((System.Windows.Media.Brush)new LinearGradientBrush(ThemeManager.C("#FF3B30"), ThemeManager.C("#0A84FF"), 45.0)));
		Dot(fill2, Loc.T("Любой свой цвет"), flag, delegate
		{
			if (!Pro.Require("Свой цвет надписей"))
			{
				return;
			}
			using ColorDialog colorDialog = new ColorDialog
			{
				FullOpen = true,
				AnyColor = true
			};
			if (colorDialog.ShowDialog() == DialogResult.OK)
			{
				Set($"#{colorDialog.Color.R:X2}{colorDialog.Color.G:X2}{colorDialog.Color.B:X2}");
			}
		}, "\ue710");
		return _textColors;
		void Dot(System.Windows.Media.Brush fill, string tip, bool sel, Action click, string glyph = null)
		{
			Border border = new Border
			{
				Width = 30.0,
				Height = 30.0,
				CornerRadius = new CornerRadius(15.0),
				Margin = new Thickness(0.0, 0.0, 8.0, 8.0),
				Cursor = System.Windows.Input.Cursors.Hand,
				ToolTip = tip,
				BorderThickness = new Thickness(sel ? 2.5 : 1.0),
				BorderBrush = new SolidColorBrush(sel ? System.Windows.Media.Color.FromRgb(10, 132, byte.MaxValue) : System.Windows.Media.Color.FromArgb(60, 128, 128, 128))
			};
			if (fill == null)
			{
				border.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
			}
			else
			{
				border.Background = fill;
			}
			if (glyph != null)
			{
				TextBlock textBlock = new TextBlock
				{
					Text = glyph,
					FontFamily = new System.Windows.Media.FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
					FontSize = 12.0,
					HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center
				};
				if (fill == null)
				{
					textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
				}
				else
				{
					textBlock.Foreground = System.Windows.Media.Brushes.White;
				}
				border.Child = textBlock;
			}
			border.MouseLeftButtonUp += delegate
			{
				click();
			};
			_textColors.Children.Add(border);
		}
		void Set(string hex)
		{
			if ((!(hex != "") || Pro.Require("Свой цвет надписей")) && Pro.Has)
			{
				Settings.Current.TextColor = hex;
				ThemeManager.Apply();
				Settings.Save();
				BuildTextColors();
			}
		}
	}

	private void BuildLanguage(StackPanel _lang)
	{
		string text = Settings.Current.Language ?? "";
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
		(string, string)[] array = new(string, string)[4]
		{
			("", "Как в Windows · System"),
			("ru", Loc.Raw("Русский")),
			("en", "English"),
			("uk", Loc.Raw("Українська"))
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string) tuple = array[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			string lang = item;
			System.Windows.Controls.Button button = new System.Windows.Controls.Button
			{
				Style = (Style)FindResource("Chip"),
				Content = item2,
				Margin = new Thickness(0.0, 0.0, 6.0, 6.0)
			};
			button.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "FgBrush");
			if (text == item)
			{
				Chosen(button);
			}
			button.Click += delegate
			{
				if (!(Settings.Current.Language == lang))
				{
					Settings.Current.Language = lang;
					Settings.Save();
					try
					{
						Process.Start(new ProcessStartInfo("cmd.exe", "/c timeout /t 2 /nobreak >nul & start \"\" \"" + Environment.ProcessPath + "\"")
						{
							CreateNoWindow = true,
							UseShellExecute = false
						});
					}
					catch
					{
					}
					((App)System.Windows.Application.Current).Quit();
				}
			};
			wrapPanel.Children.Add(button);
		}
		_lang.Children.Add(wrapPanel);
		_lang.Children.Add(new TextBlock
		{
			Text = (Loc.Uk ? "Острів перезапуститься · The island will restart" : "Остров перезапустится · The island will restart"),
			Style = (Style)FindResource("TFaint"),
			Margin = new Thickness(2.0, 0.0, 0.0, 10.0)
		});
	}

	private TextBlock Section(StackPanel p, string text)
	{
		TextBlock textBlock = new TextBlock
		{
			Text = text,
			Style = (Style)FindResource("TSection")
		};
		p.Children.Add(textBlock);
		return textBlock;
	}

	private TextBlock Hint(StackPanel p, string text)
	{
		TextBlock textBlock = new TextBlock
		{
			Text = text,
			Style = (Style)FindResource("TFaint"),
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(2.0, 0.0, 0.0, 10.0)
		};
		p.Children.Add(textBlock);
		return textBlock;
	}

	private static T Free<T>(T e) where T : FrameworkElement
	{
		e.Tag = "profree";
		return e;
	}

	private void Switch(StackPanel p, string text, bool value, Action<bool> set)
	{
		System.Windows.Controls.CheckBox cb = new System.Windows.Controls.CheckBox
		{
			Style = (Style)FindResource("Switch"),
			Content = text,
			IsChecked = value
		};
		cb.Click += delegate
		{
			set(cb.IsChecked.GetValueOrDefault());
			Settings.Save();
		};
		p.Children.Add(cb);
	}

	private void Choice(StackPanel p, string current, Action<string> set, params (string id, string text)[] items)
	{
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
		};
		for (int i = 0; i < items.Length; i++)
		{
			(string, string) tuple = items[i];
			string id = tuple.Item1;
			string item = tuple.Item2;
			System.Windows.Controls.Button button = Ui.Chip(this, item, delegate
			{
				set(id);
				Settings.Save();
				RebuildExtra();
			});
			button.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			if (current == id)
			{
				Chosen(button);
			}
			wrapPanel.Children.Add(button);
		}
		p.Children.Add(wrapPanel);
	}

	private static void Chosen(System.Windows.Controls.Button b)
	{
		if (System.Windows.Application.Current?.TryFindResource("ChipOn") is Style style)
		{
			b.Style = style;
		}
		b.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "AccentBrush");
		b.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "OnAccentBrush");
		b.FontWeight = FontWeights.SemiBold;
		if (b.Content is string s)
		{
			b.Content = "✓  " + Loc.T(s);
		}
		else if (b.Content is System.Windows.Controls.Panel panel && (panel.Children.Count <= 0 || !(panel.Children[0] is TextBlock { Text: "✓" })))
		{
			panel.Children.Insert(0, new TextBlock
			{
				Text = "✓",
				Margin = new Thickness(0.0, 0.0, 6.0, 0.0),
				VerticalAlignment = VerticalAlignment.Center
			});
		}
	}

	private StackPanel Group(StackPanel p, string title, string sub = null, string icon = null, string color = null)
	{
		StackPanel stackPanel = new StackPanel();
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal,
			Margin = new Thickness(0.0, 0.0, 0.0, (sub == null) ? 10 : 2)
		};
		if (icon != null)
		{
			TextBlock child = new TextBlock
			{
				Text = icon,
				Style = (Style)FindResource("Icon"),
				FontSize = 13.0,
				Foreground = System.Windows.Media.Brushes.White,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
			stackPanel2.Children.Add(new Border
			{
				Width = 26.0,
				Height = 26.0,
				CornerRadius = new CornerRadius(8.0),
				Background = new SolidColorBrush(ThemeManager.C(color ?? "#0A84FF")),
				Child = child,
				Margin = new Thickness(0.0, 0.0, 10.0, 0.0)
			});
		}
		stackPanel2.Children.Add(new TextBlock
		{
			Text = title,
			Style = (Style)FindResource("T"),
			FontSize = 14.5,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center
		});
		stackPanel.Children.Add(stackPanel2);
		if (sub != null)
		{
			stackPanel.Children.Add(new TextBlock
			{
				Text = sub,
				Style = (Style)FindResource("TFaint"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness((icon != null) ? 36 : 0, 0.0, 0.0, 12.0)
			});
		}
		Border element = new Border
		{
			Style = (Style)FindResource("Card"),
			Padding = new Thickness(18.0, 16.0, 18.0, 8.0),
			Margin = new Thickness(0.0, 0.0, 0.0, 12.0),
			Child = stackPanel,
			Tag = "vwcard"
		};
		p.Children.Add(element);
		return stackPanel;
	}

	private void BuildHoliday(StackPanel p)
	{
		Settings s = Settings.Current;
		ProLock(p, "Снег и праздничные украшения", gate: true, all: true);
		Section(p, "НОВЫЙ ГОД НА ОСТРОВЕ");
		Choice(p, s.HolidayMode, delegate(string v)
		{
			s.HolidayMode = v;
		}, ("dates", "По датам"), ("always", "Всегда"), ("off", "Нет"));
		Hint(p, (!Pro.Has) ? "Украшения включатся с Pro." : ((s.HolidayMode == "dates") ? "С 1 декабря по 15 января остров сам наряжается: снег, шапка Деда Мороза и гирлянда." : ((s.HolidayMode == "always") ? "Украшения включены прямо сейчас." : "Украшения выключены.")));
		if (Perf.UserEco)
		{
			Hint(p, "Сейчас уровень «Экономия» (Система › Производительность): украшения и снег выключены, чтобы остров не тормозил.");
		}
		Section(p, "СНЕГ");
		Switch(p, "Снег на рабочем столе (окна и игры его закрывают)", s.ScreenSnow, delegate(bool v)
		{
			s.ScreenSnow = v;
		});
		Section(p, "СКОЛЬКО СНЕГА");
		SliderRow(p, 20.0, 200.0, 10.0, s.SnowAmount, (double v) => (int)v + "%", delegate(double v)
		{
			s.SnowAmount = (int)v;
		});
		Section(p, "НОВЫЙ ГОД");
		Switch(p, "Шапка Деда Мороза на острове и на питомце", s.SantaHat, delegate(bool v)
		{
			s.SantaHat = v;
		});
		Switch(p, "Обратный отсчёт и салют в полночь 31 декабря", s.NewYearFireworks, delegate(bool v)
		{
			s.NewYearFireworks = v;
		});
		UIElementCollection children = p.Children;
		((FrameworkElement)children[children.Count - 1]).Tag = "profree";
		System.Windows.Controls.Button button = Ui.Chip(this, "Показать салют", delegate
		{
			if (Pro.Require("Салют"))
			{
				Hub.Island.Collapse();
				NewYearMidnight.Celebrate(DateTime.Now.Year + ((DateTime.Now.Month == 12) ? 1 : 0), demo: true);
			}
		}, "AccentBrush");
		button.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
		button.Margin = new Thickness(0.0, 0.0, 0.0, 14.0);
		p.Children.Add(button);
		Hint(p, "Попробуйте новогоднюю тему: «Остров» › «Тема».");
		Section(p, "ГИРЛЯНДА");
		Choice(p, s.Garland, delegate(string v)
		{
			s.Garland = v;
		}, ("off", "Нет"), ("blink", "Мигает"), ("wave", "Бежит волной"), ("music", "Под музыку"));
		StackPanel stackPanel = More(p, "holiday");
		ProGateAll(stackPanel, "Снег и праздничные украшения");
		Section(stackPanel, "СУГРОБЫ И ТРАКТОР");
		Switch(stackPanel, "Снег за панелью задач (если панель прозрачная)", s.SnowBehindBar, delegate(bool v)
		{
			s.SnowBehindBar = v;
		});
		Switch(stackPanel, "Сугробы на окнах (снег понемногу насыпается)", s.SnowPiles, delegate(bool v)
		{
			s.SnowPiles = v;
		});
		Switch(stackPanel, "Заметать рабочий стол (сугроб растёт почти до верха)", s.SnowDrift, delegate(bool v)
		{
			s.SnowDrift = v;
		});
		Hint(stackPanel, "На открытом рабочем столе снег минут за 10 заносит почти весь экран, а пока вы в окнах, копится вдвое медленнее. Значки под снегом всё равно нажимаются.");
		Switch(stackPanel, "Трактор убирает снег", s.SnowTractors, delegate(bool v)
		{
			s.SnowTractors = v;
		});
		Hint(stackPanel, "Снег внизу стола растёт до высоты трактора, потом он выезжает и всё сгребает. Чтобы замело почти до верха, выключите трактор.");
		System.Windows.Controls.Button button2 = Ui.Chip(this, "Расчистить стол", delegate
		{
			string text2 = NoSnow();
			if (text2 != null)
			{
				Hub.Island?.ShowActivity("\ue9ca", "#40C8FF", "Расчищать нечего", text2, null, 3.0, force: true);
			}
			else
			{
				DesktopSnowWindow.Shovel();
			}
		}, "AccentBrush");
		button2.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
		button2.Margin = new Thickness(0.0, 0.0, 0.0, 14.0);
		System.Windows.Controls.Button button3 = Ui.Chip(this, "Позвать трактор", delegate
		{
			string text = NoSnow() ?? (DesktopSnowWindow.Running ? null : "Включите снег на рабочем столе");
			if (text == null)
			{
				DesktopSnowWindow.CallTractor();
			}
			else
			{
				Hub.Island?.ShowActivity("\ue9ca", "#40C8FF", "Трактору нечего убирать", text, null, 3.0, force: true);
			}
		}, "AccentBrush");
		button3.Margin = new Thickness(0.0, 0.0, 8.0, 14.0);
		stackPanel.Children.Add(Free(new WrapPanel
		{
			Children = 
			{
				(UIElement)button3,
				(UIElement)button2
			}
		}));
		Section(stackPanel, "СНЕГОВИКИ");
		Switch(stackPanel, "Лепить снеговиков мышкой", s.SnowmanMaking, delegate(bool v)
		{
			s.SnowmanMaking = v;
		});
		System.Windows.Controls.Button button4 = Ui.Chip(this, "Убрать всех снеговиков", delegate
		{
			int num = DesktopSnowWindow.ClearMen();
			Hub.Island?.ShowActivity("\ue9ca", "#40C8FF", (num > 0) ? "Снеговики убраны" : "Снеговиков нет", (num > 0) ? "Стол снова чистый" : "Убирать нечего", null, 3.0, force: true);
		}, "AccentBrush");
		button4.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
		button4.Margin = new Thickness(0.0, 0.0, 0.0, 10.0);
		stackPanel.Children.Add(Free(button4));
		Hint(stackPanel, "Зажмите левую кнопку на сугробе внизу и тяните: покатится ком. Поставьте три кома друг на друга, получится снеговик. Убрать одного: правый клик по нему → «Убрать». «Расчистить стол» снеговиков не трогает.");
		Hint(stackPanel, "Снежок: слепите маленький комок, поднимите, замахнитесь мышкой и отпустите. Попадёт в край экрана, останется след.");
		Section(stackPanel, "КАК ВИСИТ ГИРЛЯНДА");
		Choice(stackPanel, s.GarlandStyle ?? "sag", delegate(string v)
		{
			s.GarlandStyle = v;
		}, ("sag", "Обвивает остров"), ("edge", "По краю"));
		Choice(stackPanel, s.GarlandColors ?? "warm", delegate(string v)
		{
			s.GarlandColors = v;
		}, ("warm", "Тёплые огоньки"), ("multi", "Разноцветные"));
		string NoSnow()
		{
			if (Pro.Has)
			{
				if (!Perf.UserEco)
				{
					if (Holiday.Active)
					{
						if (s.ScreenSnow)
						{
							return null;
						}
						return "Включите снег на рабочем столе";
					}
					return "Снег идёт с 1 декабря по 15 января";
				}
				return "Сейчас уровень «Экономия»";
			}
			return "Снег в Pro";
		}
	}

	private void InitPro()
	{
		PanelVoice.Children.Insert(Math.Min(1, PanelVoice.Children.Count), _voiceLock);
		Pro.Bought += OnProBought;
		Pro.HasChanged += OnProHasChanged;
		Pro.LaunchedChanged += delegate
		{
			try
			{
				UpdateProNav();
				UpdateProLocks();
			}
			catch (Exception ex)
			{
				Log.Write(ex);
			}
		};
		UpdateProLocks();
		UpdateProNav();
		base.IsVisibleChanged += delegate
		{
			if (base.IsVisible)
			{
				UpdateProNav();
			}
		};
	}

	private void UpdateProNav()
	{
		try
		{
			if (_extra.TryGetValue("pro", out (System.Windows.Controls.RadioButton, Action<StackPanel>) value))
			{
				bool launched = Pro.Launched;
				value.Item1.Visibility = ((!launched) ? Visibility.Collapsed : Visibility.Visible);
				if (!launched && value.Item1.IsChecked.GetValueOrDefault())
				{
					OpenExtra("island");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private void OnProHasChanged()
	{
		try
		{
			UpdateProLocks();
			UpdateProNav();
			bool loading = _loading;
			_loading = true;
			BuildThemes();
			BuildMaterials();
			_loading = loading;
			RebuildExtra();
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private void UpdateProLocks()
	{
		VersionText.Text = Loc.T("Версия") + " " + Updater.Full + (Pro.Launched ? (" · " + (Pro.Has ? "Pro" : ("Lite, " + Loc.T("бесплатная версия")))) : "");
		_voiceLock.Children.Clear();
		bool lockBtn = _lockBtn;
		_lockBtn = false;
		ProLock(_voiceLock, "Голосовые команды и диктовка", gate: false);
		_lockBtn = lockBtn;
		UIElement[] array = new UIElement[5] { CbVoice, VoiceTryBtn, DictateBox, _wakeBox, _mineBox };
		foreach (UIElement uIElement in array)
		{
			if (uIElement != null)
			{
				Gate(uIElement, "Голосовые команды и диктовка", !Pro.Has);
			}
		}
		System.Windows.Controls.RadioButton[] array2 = new System.Windows.Controls.RadioButton[2]
		{
			NavVoice,
			ExtraNav("holiday")
		};
		for (int i = 0; i < array2.Length; i++)
		{
			if (!(array2[i]?.Content is System.Windows.Controls.Panel panel))
			{
				continue;
			}
			foreach (Border item in panel.Children.OfType<Border>().ToList())
			{
				if ("prolock".Equals(item.Tag))
				{
					panel.Children.Remove(item);
				}
			}
			if (!Pro.Has)
			{
				TextBlock textBlock = new TextBlock
				{
					Text = "\ue72e",
					FontFamily = (System.Windows.Media.FontFamily)FindResource("IconFont"),
					FontSize = 10.5,
					VerticalAlignment = VerticalAlignment.Center
				};
				textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgFaintBrush");
				panel.Children.Add(new Border
				{
					Tag = "prolock",
					Child = textBlock,
					Margin = new Thickness(8.0, 1.0, 0.0, 0.0),
					VerticalAlignment = VerticalAlignment.Center,
					ToolTip = Loc.T("Это в Pro")
				});
			}
		}
	}

	private System.Windows.Controls.RadioButton ExtraNav(string id)
	{
		if (!_extra.TryGetValue(id, out (System.Windows.Controls.RadioButton, Action<StackPanel>) value))
		{
			return null;
		}
		return value.Item1;
	}

	private bool ProLock(System.Windows.Controls.Panel p, string feature = null, bool gate = true, bool all = false)
	{
		if (Pro.Has)
		{
			return false;
		}
		Grid grid = new Grid
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 10.0),
			Tag = "prolock",
			Background = System.Windows.Media.Brushes.Transparent,
			Cursor = System.Windows.Input.Cursors.Hand
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		TextBlock element = new TextBlock
		{
			Text = "\ue72e",
			FontFamily = (System.Windows.Media.FontFamily)FindResource("IconFont"),
			FontSize = 13.0,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(2.0, 0.0, 8.0, 0.0),
			Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(byte.MaxValue, 159, 10))
		};
		string text = (string.IsNullOrEmpty(feature) ? null : Loc.T(feature));
		TextBlock element2 = new TextBlock
		{
			Text = ((text == null) ? Loc.T("Это в Pro") : string.Format(Loc.T("Это в Pro: {0}"), Lower1(text))),
			TextWrapping = TextWrapping.Wrap,
			Style = (Style)FindResource("T"),
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center
		};
		Grid.SetColumn(element2, 1);
		grid.Children.Add(element);
		grid.Children.Add(element2);
		if (!_lockBtn)
		{
			_lockBtn = true;
			System.Windows.Controls.Button button = Ui.Chip(this, Loc.T("Что в Pro"), delegate
			{
				OpenExtra("pro");
			}, "AccentBrush");
			button.Margin = new Thickness(12.0, 0.0, 0.0, 0.0);
			button.VerticalAlignment = VerticalAlignment.Center;
			Grid.SetColumn(button, 2);
			grid.Children.Add(button);
		}
		grid.MouseLeftButtonUp += delegate
		{
			OpenExtra("pro");
		};
		p.Children.Add(grid);
		if (gate)
		{
			_gates.Add((p, p.Children.Count, feature, all));
		}
		return true;
	}

	private void ProGateAll(System.Windows.Controls.Panel p, string feature)
	{
		if (!Pro.Has)
		{
			_gates.Add((p, p.Children.Count, feature, true));
		}
	}

	private static string Lower1(string s)
	{
		if (Loc.En || string.IsNullOrEmpty(s) || s.Length < 2 || !char.IsUpper(s[0]) || char.IsUpper(s[1]))
		{
			return s;
		}
		char reference = char.ToLower(s[0]);
		return string.Concat(new ReadOnlySpan<char>(ref reference), s.Substring(1));
	}

	private void ApplyProGates()
	{
		try
		{
			if (Pro.Has)
			{
				return;
			}
			Style style = (Style)FindResource("TSection");
			foreach (var gate in _gates)
			{
				System.Windows.Controls.Panel item = gate.panel;
				int item2 = gate.at;
				string item3 = gate.feature;
				bool item4 = gate.all;
				for (int i = item2; i < item.Children.Count; i++)
				{
					UIElement uIElement = item.Children[i];
					if (uIElement is FrameworkElement frameworkElement && ("prolock".Equals(frameworkElement.Tag) || "profree".Equals(frameworkElement.Tag) || "vwcard".Equals(frameworkElement.Tag)))
					{
						if ("prolock".Equals(frameworkElement.Tag))
						{
							break;
						}
					}
					else if (uIElement is TextBlock textBlock)
					{
						if (textBlock.Style == style && !item4)
						{
							break;
						}
					}
					else
					{
						Gate(uIElement, item3);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
		finally
		{
			_gates.Clear();
		}
	}

	private void Gate(UIElement e, string feature, bool on = true)
	{
		e.PreviewMouseLeftButtonDown -= GateDown;
		e.PreviewMouseLeftButtonUp -= GateUp;
		e.PreviewKeyDown -= GateKey;
		_gateWhat.AddOrUpdate(e, feature ?? "");
		if (!on)
		{
			e.ClearValue(UIElement.OpacityProperty);
			return;
		}
		e.Opacity = 0.45;
		e.PreviewMouseLeftButtonDown += GateDown;
		e.PreviewMouseLeftButtonUp += GateUp;
		e.PreviewKeyDown += GateKey;
	}

	private static void GateAsk(object s)
	{
		Pro.Require((s is UIElement key && _gateWhat.TryGetValue(key, out var value) && value != "") ? value : null);
	}

	private static void GateDown(object s, MouseButtonEventArgs e)
	{
		if (!Pro.Has)
		{
			e.Handled = true;
			GateAsk(s);
		}
	}

	private static void GateUp(object s, MouseButtonEventArgs e)
	{
		if (!Pro.Has)
		{
			e.Handled = true;
		}
	}

	private static void GateKey(object s, System.Windows.Input.KeyEventArgs e)
	{
		bool flag = Pro.Has;
		if (!flag)
		{
			Key key = e.Key;
			bool flag2 = ((key == Key.Return || key == Key.Space) ? true : false);
			flag = !flag2;
		}
		if (!flag)
		{
			e.Handled = true;
			GateAsk(s);
		}
	}

	private void ThemeLiteHint(StackPanel p)
	{
		if (Pro.Has)
		{
			return;
		}
		Settings s = Settings.Current;
		List<string> list = new List<string>();
		if (!Pro.ThemeFree(s.Theme))
		{
			ThemeDef themeDef = Array.Find(ThemeManager.Themes, (ThemeDef x) => x.Id == s.Theme);
			if ((object)themeDef != null)
			{
				ThemeDef themeDef2 = Array.Find(ThemeManager.Themes, (ThemeDef x) => x.Id == Pro.Theme(s.Theme));
				list.Add(string.Format(Loc.T("Сейчас действует тема «{0}». «{1}» вернётся с Pro."), Loc.T(themeDef2?.Name ?? "Полночь"), Loc.T(themeDef.Name)));
				goto IL_00db;
			}
		}
		ThemeDef themeDef3 = Array.Find(ThemeManager.Themes, (ThemeDef x) => x.Id == s.ProTheme);
		if ((object)themeDef3 != null)
		{
			list.Add(string.Format(Loc.T("Тема «{0}» вернётся с Pro."), Loc.T(themeDef3.Name)));
		}
		goto IL_00db;
		IL_00db:
		if (s.LiquidGlass)
		{
			list.Add(Loc.T("Жидкое стекло тоже вернётся с Pro."));
		}
		if (list.Count > 0)
		{
			Hint(p, string.Join(" ", list));
		}
	}

	private void BuildProPanel(StackPanel p)
	{
		if (!_proHooked)
		{
			_proHooked = true;
			Pro.PricesChanged += delegate
			{
				if (_extraId == "pro" && !_codeOpen)
				{
					RebuildExtra();
				}
			};
			Pro.Changed += delegate
			{
				if (!Pro.Watching)
				{
					_proNote = null;
				}
				UpdateProState();
				UpdateProLocks();
			};
		}
		Section(p, "Visual Winda Pro");
		_proState = new TextBlock
		{
			Style = (Style)FindResource("T"),
			FontSize = 20.0,
			FontWeight = FontWeights.SemiBold,
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(2.0, 0.0, 0.0, 4.0)
		};
		_proSub = new TextBlock
		{
			Style = (Style)FindResource("TDim"),
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(2.0, 0.0, 0.0, 12.0)
		};
		p.Children.Add(_proState);
		p.Children.Add(_proSub);
		_proRetry = Ui.Chip(this, Loc.T("Проверить"), delegate
		{
			ProCheck();
		}, "AccentBrush");
		_proRetry.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
		_proRetry.Margin = new Thickness(0.0, 0.0, 0.0, 12.0);
		p.Children.Add(_proRetry);
		UpdateProState();
		if (Pro.Paid)
		{
			BuildProCode(p);
		}
		if (!Pro.Forever)
		{
			BuildProBuy(p);
		}
		Section(p, "БЕСПЛАТНО");
		ProList(p, false, "Главный экран, музыка и текст песен", "Погода, буфер обмена, таймер и секундомер", "Вкладка «Компьютер» и уведомления", "Один виджет на столе и «Папка»", "Темы Полночь, Графит и Светлая", "Свои картинки на обоях и цвет панели задач", "Режим ожидания и тёплый экран вечером", "Несколько мониторов и «Сообщество»");
		Section(p, "В PRO");
		ProList(p, true, "Снег, гирлянда и другие украшения", "Питомец и живые обои", "Все темы, свой цвет острова и жидкое стекло", "Заметки, календарь и поиск по Alt + Пробел", "Действия с файлами, перетащенными на остров", "Всё для игр: FPS, пинг, «Матч найден», WASD", "Виджеты FACEIT и «День недели»", "Перевод, текст с экрана и живые субтитры", "Голосовые команды, диктовка и запись экрана", "Свои голосовые команды: одно слово открывает папки, файлы и программы", "Пульт и файлы с телефона");
		Hint(p, "Ваши настройки не пропадают: включите Pro, и всё вернётся как было.");
	}

	private void ProList(StackPanel p, bool pro, params string[] lines)
	{
		foreach (string s in lines)
		{
			Grid grid = new Grid
			{
				Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
			};
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(22.0)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			TextBlock textBlock = new TextBlock
			{
				Text = "\ue73e",
				FontFamily = (System.Windows.Media.FontFamily)FindResource("IconFont"),
				FontSize = 11.0,
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(2.0, 1.0, 0.0, 0.0)
			};
			textBlock.SetResourceReference(TextBlock.ForegroundProperty, pro ? "AccentBrush" : "FgDimBrush");
			TextBlock element = new TextBlock
			{
				Text = Loc.T(s),
				Style = (Style)FindResource("T"),
				TextWrapping = TextWrapping.Wrap
			};
			Grid.SetColumn(element, 1);
			grid.Children.Add(textBlock);
			grid.Children.Add(element);
			p.Children.Add(grid);
		}
	}

	private void BuildProBuy(StackPanel p)
	{
		Section(p, Loc.T(Pro.Paid ? "Продлить" : "Тарифы"));
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 2.0)
		};
		Pro.RefreshPrices();
		Pro.PromoInfo promoOn = Pro.PromoOn;
		int[] pricesNow = Pro.PricesNow;
		int[] oldNow = Pro.OldNow;
		string text = ((promoOn != null) ? Pro.WallText(promoOn.Till) : Pro.SaleEnd);
		if (oldNow != null && text != "")
		{
			TextBlock textBlock = new TextBlock
			{
				Text = ((promoOn != null) ? string.Format(Loc.T("Промокод {0} включён, скидка {1}% до {2}"), promoOn.Code, promoOn.Off, text) : string.Format(Loc.T("Скидка до {0}"), text)),
				Style = (Style)FindResource("T"),
				FontWeight = FontWeights.SemiBold,
				Margin = new Thickness(2.0, 0.0, 0.0, 10.0)
			};
			textBlock.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
			p.Children.Add(textBlock);
		}
		int num = 0;
		string item = Math.Round((double)pricesNow[1] / 3.0) + " " + Loc.T("₽ в месяц");
		(string, int, string, string)[] array = new(string, int, string, string)[3]
		{
			("m1", pricesNow[0], "в месяц", " "),
			("m3", pricesNow[1], "за 3 месяца", item),
			("forever", pricesNow[2], "навсегда", Loc.T("платите один раз"))
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, int, string, string) tuple = array[i];
			string plan = tuple.Item1;
			int price = tuple.Item2;
			string item2 = tuple.Item3;
			string item3 = tuple.Item4;
			StackPanel stackPanel = new StackPanel();
			StackPanel stackPanel2 = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal
			};
			stackPanel2.Children.Add(new TextBlock
			{
				Text = price + " ₽",
				Style = (Style)FindResource("T"),
				FontSize = 22.0,
				FontWeight = FontWeights.SemiBold
			});
			if (oldNow != null)
			{
				stackPanel2.Children.Add(new TextBlock
				{
					Text = oldNow[num] + " ₽",
					Style = (Style)FindResource("TDim"),
					TextDecorations = TextDecorations.Strikethrough,
					VerticalAlignment = VerticalAlignment.Bottom,
					Margin = new Thickness(8.0, 0.0, 0.0, 4.0)
				});
			}
			num++;
			stackPanel.Children.Add(stackPanel2);
			stackPanel.Children.Add(new TextBlock
			{
				Text = Loc.T(item2),
				Style = (Style)FindResource("TDim"),
				Margin = new Thickness(0.0, 2.0, 0.0, 0.0)
			});
			stackPanel.Children.Add(new TextBlock
			{
				Text = item3,
				Style = (Style)FindResource("TFaint"),
				Margin = new Thickness(0.0, 2.0, 0.0, 10.0)
			});
			System.Windows.Controls.Button button = Ui.Primary(this, Loc.T("Купить"), delegate
			{
				AskMail(plan, price);
			});
			button.Margin = new Thickness(0.0);
			button.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
			stackPanel.Children.Add(button);
			Border border = new Border
			{
				CornerRadius = new CornerRadius(14.0),
				Padding = new Thickness(16.0, 12.0, 16.0, 14.0),
				Margin = new Thickness(0.0, 0.0, 8.0, 8.0),
				MinWidth = 140.0,
				Child = stackPanel
			};
			border.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
			wrapPanel.Children.Add(border);
		}
		p.Children.Add(wrapPanel);
		p.Children.Add(_buyBox = new StackPanel());
		DrawBuy();
		Hint(p, Loc.T("Откроется страница оплаты, после неё Pro включится сам. Одна покупка работает на одном компьютере."));
		p.Children.Add(_codeBox = new StackPanel());
		DrawCode();
	}

	private void AskMail(string plan, int price)
	{
		if (!_buyBusy)
		{
			_buyTimer?.Stop();
			_mailPlan = plan;
			_mailPrice = price;
			_buyAgree = false;
			_buyId = (_buyUrl = (_buyError = null));
			DrawBuy();
		}
	}

	private static bool MailOk(string m)
	{
		if (m.Length <= 100 && !m.Contains(".."))
		{
			return Regex.IsMatch(m, "^[A-Za-z0-9_%+-][A-Za-z0-9._%+-]*@[A-Za-z0-9-]+(\\.[A-Za-z0-9-]+)*\\.[A-Za-z]{2,}\\z");
		}
		return false;
	}

	private void SendMail()
	{
		if (!_buyBusy && _mailPlan != null && _buyAgree)
		{
			_buyMail = _buyMail.Trim();
			if (!MailOk(_buyMail))
			{
				_buyError = Loc.T("Похоже, в почте опечатка. Проверьте её.");
				DrawBuy();
			}
			else
			{
				StartBuy(_mailPlan, _mailPrice);
			}
		}
	}

	private async void StartBuy(string plan, int price)
	{
		if (!_buyBusy)
		{
			_buyBusy = true;
			_buyId = (_buyUrl = (_buyError = null));
			DrawBuy();
			(string, string, string) obj = await Pro.Order(plan, price, _buyMail);
			string item = obj.Item1;
			string item2 = obj.Item2;
			string item3 = obj.Item3;
			_buyBusy = false;
			if (item3 != "mail")
			{
				_mailPlan = null;
			}
			if (item3 == null)
			{
				_buyId = item;
				_buyUrl = item2;
				_buyAt = DateTime.Now;
				WatchOrder();
				Pro.OpenPay(item2);
			}
			else
			{
				_buyError = Loc.T(item3 switch
				{
					"soon" => "Оплата откроется в ближайшие дни. Загляните сюда чуть позже.", 
					"many" => "Слишком много попыток. Подождите немного и попробуйте снова.", 
					"price" => "Цена изменилась, выше уже новая. Нажмите «Купить» ещё раз.", 
					"forever" => "У вас уже Pro навсегда, покупать ничего не нужно.", 
					"mail" => "Похоже, в почте опечатка. Проверьте её.", 
					"net" => "Нет связи с сервером. Проверьте интернет и попробуйте ещё раз.", 
					_ => "Не получилось создать оплату. Попробуйте ещё раз чуть позже.", 
				});
			}
			DrawBuy();
		}
	}

	private void WatchOrder()
	{
		_buyTimer?.Stop();
		DispatcherTimer t = (_buyTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(6L)
		});
		t.Tick += async delegate
		{
			string id = _buyId;
			if (id == null || DateTime.Now - _buyAt > TimeSpan.FromMinutes(60L))
			{
				t.Stop();
				_buyId = (_buyUrl = null);
				DrawBuy();
			}
			else if (!(await Pro.OrderState(id) != "canceled") && !(_buyId != id))
			{
				t.Stop();
				_buyId = (_buyUrl = null);
				Pro.StopBuyWatch();
				_buyError = Loc.T("Оплата не прошла, деньги не списались. Можно попробовать ещё раз.");
				DrawBuy();
			}
		};
		t.Start();
	}

	private void DrawBuy()
	{
		if (_buyBox == null)
		{
			return;
		}
		_buyBox.Children.Clear();
		WrapPanel row;
		if (_mailPlan != null && !_buyBusy)
		{
			DrawMail();
		}
		else if (_buyBusy || _buyError != null)
		{
			_buyBox.Children.Add(new TextBlock
			{
				Text = (_buyBusy ? Loc.T("Готовлю оплату…") : _buyError),
				Style = (Style)FindResource("T"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(2.0, 4.0, 0.0, 12.0)
			});
		}
		else if (_buyUrl != null)
		{
			Grid grid = new Grid
			{
				Margin = new Thickness(0.0, 4.0, 0.0, 12.0)
			};
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			System.Windows.Controls.Image image = new System.Windows.Controls.Image
			{
				Width = 132.0,
				Height = 132.0,
				Source = TextTools.MakeQr(_buyUrl, 396)
			};
			RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
			grid.Children.Add(new Border
			{
				Background = System.Windows.Media.Brushes.White,
				CornerRadius = new CornerRadius(14.0),
				Padding = new Thickness(8.0),
				Child = image,
				VerticalAlignment = VerticalAlignment.Top
			});
			StackPanel stackPanel = new StackPanel
			{
				Margin = new Thickness(16.0, 2.0, 0.0, 0.0)
			};
			Grid.SetColumn(stackPanel, 1);
			stackPanel.Children.Add(new TextBlock
			{
				Text = Loc.T("Жду оплату"),
				Style = (Style)FindResource("T"),
				FontSize = 16.0,
				FontWeight = FontWeights.SemiBold
			});
			stackPanel.Children.Add(new TextBlock
			{
				Text = Loc.T("Страница открыта в браузере. Удобнее с телефона? Наведите камеру на код. Нажимать потом ничего не нужно, Pro включится сам."),
				Style = (Style)FindResource("TDim"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(0.0, 4.0, 0.0, 12.0)
			});
			row = new WrapPanel();
			Add(Ui.Chip(this, Loc.T("Открыть страницу ещё раз"), delegate
			{
				Pro.OpenPay(_buyUrl);
			}, "AccentBrush"));
			Add(Ui.Chip(this, Loc.T("Отмена"), delegate
			{
				_buyTimer?.Stop();
				_buyId = (_buyUrl = null);
				DrawBuy();
			}));
			stackPanel.Children.Add(row);
			grid.Children.Add(stackPanel);
			_buyBox.Children.Add(grid);
		}
		void Add(System.Windows.Controls.Button b)
		{
			b.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			row.Children.Add(b);
		}
	}

	private static Hyperlink LawLink(string text, string page)
	{
		Hyperlink hyperlink = new Hyperlink(new Run(text));
		hyperlink.Cursor = System.Windows.Input.Cursors.Hand;
		hyperlink.SetResourceReference(TextElement.ForegroundProperty, "AccentBrush");
		hyperlink.Click += delegate
		{
			LawLinks.Open(page);
		};
		return hyperlink;
	}

	private void DrawMail()
	{
		StackPanel stackPanel = new StackPanel();
		string mailPlan = _mailPlan;
		string s = ((mailPlan == "m1") ? "Pro на месяц" : ((!(mailPlan == "m3")) ? "Pro навсегда" : "Pro на 3 месяца"));
		string text2 = Loc.T(s);
		Grid grid = new Grid();
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		TextBlock textBlock = Txt(text2, "T", 17.0, FontWeights.SemiBold);
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		TextBlock element = Txt(_mailPrice + " ₽", "T", 22.0, FontWeights.SemiBold, new Thickness(12.0, 0.0, 0.0, 0.0));
		Grid.SetColumn(element, 1);
		grid.Children.Add(textBlock);
		grid.Children.Add(element);
		stackPanel.Children.Add(grid);
		stackPanel.Children.Add(Txt(Loc.T("Один платёж, один компьютер"), "TDim", 0.0, null, new Thickness(0.0, 2.0, 0.0, 14.0)));
		stackPanel.Children.Add(Txt(Loc.T("Почта для чека"), "TDim", 0.0, null, new Thickness(0.0, 0.0, 0.0, 6.0)));
		System.Windows.Controls.TextBox box = new System.Windows.Controls.TextBox
		{
			Tag = Loc.T("Ваша почта"),
			Text = _buyMail,
			MaxLength = 100,
			FontSize = 16.0
		};
		AutomationProperties.SetName(box, Loc.T("Почта для чека"));
		stackPanel.Children.Add(box);
		TextBlock tick = new TextBlock
		{
			Text = "\ue73e",
			FontFamily = new System.Windows.Media.FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
			FontSize = 13.0,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		tick.SetResourceReference(TextBlock.ForegroundProperty, "InvFgBrush");
		Border square = new Border
		{
			Width = 22.0,
			Height = 22.0,
			CornerRadius = new CornerRadius(7.0),
			BorderThickness = new Thickness(1.5),
			Child = tick,
			VerticalAlignment = VerticalAlignment.Center
		};
		TextBlock textBlock2 = Txt(null, "T", 14.0);
		textBlock2.VerticalAlignment = VerticalAlignment.Center;
		textBlock2.Margin = new Thickness(12.0, 0.0, 0.0, 0.0);
		textBlock2.Inlines.Add(Loc.T("Я прочитал условия и согласен с ними:") + " ");
		textBlock2.Inlines.Add(LawLink(Loc.T("Оферта"), "oferta"));
		Grid grid2 = new Grid();
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition());
		Grid.SetColumn(textBlock2, 1);
		grid2.Children.Add(square);
		grid2.Children.Add(textBlock2);
		Border agree = new Border
		{
			CornerRadius = new CornerRadius(12.0),
			BorderThickness = new Thickness(1.5),
			Padding = new Thickness(12.0, 11.0, 12.0, 11.0),
			Margin = new Thickness(0.0, 12.0, 0.0, 0.0),
			Child = grid2,
			Cursor = System.Windows.Input.Cursors.Hand,
			Focusable = true,
			FocusVisualStyle = null
		};
		agree.SetResourceReference(Border.BackgroundProperty, "CardBrush");
		KeyboardNavigation.SetIsTabStop(agree, isTabStop: true);
		AutomationProperties.SetName(agree, Loc.T("Я прочитал условия и согласен с ними:") + " " + Loc.T("Оферта"));
		TextBlock note = Txt(_buyError, "T", 13.0, null, new Thickness(2.0, 8.0, 0.0, 0.0));
		note.Foreground = Red;
		note.Visibility = ((_buyError == null) ? Visibility.Collapsed : Visibility.Visible);
		Grid grid3 = new Grid
		{
			Margin = new Thickness(0.0, 12.0, 0.0, 0.0)
		};
		grid3.ColumnDefinitions.Add(new ColumnDefinition());
		grid3.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		bool warned = false;
		System.Windows.Controls.Button ok = null;
		ok = Ui.Primary(this, Loc.T("Перейти к оплате"), delegate
		{
			Go();
		});
		ok.Margin = new Thickness(0.0, 0.0, 8.0, 0.0);
		ok.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
		System.Windows.Controls.Button button = Ui.Chip(this, Loc.T("Отмена"), delegate
		{
			_mailPlan = null;
			_buyError = null;
			DrawBuy();
		});
		button.Margin = new Thickness(0.0);
		button.VerticalAlignment = VerticalAlignment.Center;
		Grid.SetColumn(button, 1);
		grid3.Children.Add(ok);
		grid3.Children.Add(button);
		box.TextChanged += delegate
		{
			_buyMail = box.Text;
		};
		box.KeyDown += delegate(object o, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Return)
			{
				e.Handled = true;
				Go();
			}
		};
		agree.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e)
		{
			e.Handled = true;
			Toggle();
		};
		agree.KeyDown += delegate(object o, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Space && e.OriginalSource == agree)
			{
				e.Handled = true;
				Toggle();
			}
		};
		agree.IsKeyboardFocusedChanged += delegate
		{
			Paint();
		};
		Paint();
		stackPanel.Children.Add(agree);
		stackPanel.Children.Add(note);
		stackPanel.Children.Add(grid3);
		TextBlock textBlock3 = Txt(null, "TDim", 12.0, null, new Thickness(0.0, 12.0, 0.0, 0.0));
		textBlock3.Inlines.Add(Loc.T("Карту вводите на странице ЮKassa.") + " ");
		textBlock3.Inlines.Add(LawLink(Loc.T("Какие данные мы храним"), "privacy"));
		stackPanel.Children.Add(textBlock3);
		Border card = new Border
		{
			CornerRadius = new CornerRadius(16.0),
			Padding = new Thickness(18.0, 14.0, 18.0, 16.0),
			Margin = new Thickness(0.0, 4.0, 8.0, 12.0),
			MaxWidth = 480.0,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
			Child = stackPanel
		};
		card.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
		card.SetBinding(FrameworkElement.WidthProperty, new System.Windows.Data.Binding("ActualWidth")
		{
			Source = _buyBox,
			Converter = new CardWidth()
		});
		_buyBox.Children.Add(card);
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			box.Focus();
			box.CaretIndex = box.Text.Length;
			card.BringIntoView();
		}, DispatcherPriority.Input);
		void Go()
		{
			if (_buyAgree)
			{
				SendMail();
			}
			else
			{
				warned = true;
				note.Text = Loc.T("Поставьте галочку, чтобы продолжить");
				note.Visibility = Visibility.Visible;
				Paint();
			}
		}
		void Paint()
		{
			tick.Visibility = ((!_buyAgree) ? Visibility.Hidden : Visibility.Visible);
			if (_buyAgree)
			{
				square.SetResourceReference(Border.BackgroundProperty, "InvBgBrush");
			}
			else
			{
				square.Background = System.Windows.Media.Brushes.Transparent;
			}
			if (warned && !_buyAgree)
			{
				Border border = square;
				System.Windows.Media.Brush borderBrush = (agree.BorderBrush = Red);
				border.BorderBrush = borderBrush;
			}
			else
			{
				square.SetResourceReference(Border.BorderBrushProperty, _buyAgree ? "InvBgBrush" : "FgFaintBrush");
				agree.SetResourceReference(Border.BorderBrushProperty, agree.IsKeyboardFocused ? "AccentBrush" : (_buyAgree ? "FgFaintBrush" : "DividerBrush"));
			}
			if (ok != null)
			{
				ok.Opacity = (_buyAgree ? 1.0 : 0.45);
			}
		}
		void Toggle()
		{
			_buyAgree = !_buyAgree;
			warned = false;
			_buyError = null;
			note.Visibility = Visibility.Collapsed;
			Paint();
		}
		TextBlock Txt(string text, string style, double size = 0.0, FontWeight? weight = null, Thickness? margin = null)
		{
			TextBlock textBlock4 = new TextBlock
			{
				Text = text,
				Style = (Style)FindResource(style),
				TextWrapping = TextWrapping.Wrap,
				Margin = (margin ?? new Thickness(0.0))
			};
			if (size > 0.0)
			{
				textBlock4.FontSize = size;
			}
			if (weight.HasValue)
			{
				textBlock4.FontWeight = weight.Value;
			}
			return textBlock4;
		}
	}

	private static System.Windows.Media.Brush Frozen(string c)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(c));
		solidColorBrush.Freeze();
		return solidColorBrush;
	}

	private void DrawCode()
	{
		if (_codeBox == null)
		{
			return;
		}
		_codeBox.Children.Clear();
		WrapPanel row;
		if (!_codeOpen)
		{
			row = new WrapPanel();
			Add(Ui.Chip(this, Loc.T("Ввести код"), delegate
			{
				_codeOpen = true;
				_codeError = null;
				DrawCode();
			}));
			Add(Ui.Chip(this, Loc.T("Купить в Телеграме"), delegate
			{
				Pro.Buy();
				_proNote = Loc.T("Открыл бота. Нажмите «Старт» внизу чата и оплатите, Pro включится сам.");
				UpdateProState();
			}));
			_codeBox.Children.Add(row);
			return;
		}
		_codeBox.Children.Add(new TextBlock
		{
			Text = Loc.T("Код приходит после покупки в боте. Им же Pro переносят на новый компьютер."),
			Style = (Style)FindResource("TDim"),
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(2.0, 0.0, 0.0, 8.0)
		});
		System.Windows.Controls.TextBox box = new System.Windows.Controls.TextBox
		{
			Tag = Loc.T("Код из 12 цифр"),
			Text = _codeText,
			MaxLength = 60,
			FontSize = 16.0,
			IsEnabled = !_codeBusy,
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
		};
		box.TextChanged += delegate
		{
			_codeText = box.Text;
		};
		box.KeyDown += delegate(object o, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Return)
			{
				e.Handled = true;
				UseCode();
			}
		};
		_codeBox.Children.Add(box);
		if (_codeBusy || _codeError != null)
		{
			_codeBox.Children.Add(new TextBlock
			{
				Text = (_codeBusy ? Loc.T("Проверяю…") : _codeError),
				Style = (Style)FindResource("T"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(2.0, 0.0, 0.0, 8.0)
			});
		}
		WrapPanel wrapPanel = new WrapPanel();
		System.Windows.Controls.Button button = Ui.Chip(this, Loc.T("Включить Pro"), delegate
		{
			UseCode();
		}, "AccentBrush");
		button.Margin = new Thickness(0.0, 0.0, 6.0, 8.0);
		System.Windows.Controls.Button button2 = Ui.Chip(this, Loc.T("Отмена"), delegate
		{
			_codeOpen = false;
			_codeText = "";
			_codeError = null;
			DrawCode();
		});
		button2.Margin = new Thickness(0.0, 0.0, 6.0, 8.0);
		wrapPanel.Children.Add(button);
		wrapPanel.Children.Add(button2);
		_codeBox.Children.Add(wrapPanel);
		if (!_codeBusy)
		{
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				box.Focus();
				box.CaretIndex = box.Text.Length;
			}, DispatcherPriority.Input);
		}
		void Add(System.Windows.Controls.Button b)
		{
			b.Margin = new Thickness(0.0, 0.0, 6.0, 8.0);
			row.Children.Add(b);
		}
	}

	private async void UseCode()
	{
		if (_codeBusy)
		{
			return;
		}
		if (Pro.IsPromo(_codeText))
		{
			if (Pro.PromoOn != null)
			{
				_codeOpen = false;
				_codeText = "";
				_codeError = null;
				RebuildExtra();
			}
			else
			{
				_codeError = Loc.T("Этот промокод сейчас не действует.");
				DrawCode();
			}
			return;
		}
		int num = 0;
		string codeText = _codeText;
		foreach (char c in codeText)
		{
			if (c >= '0' && c <= '9')
			{
				num++;
			}
		}
		string text = ((num == 12) ? null : "bad");
		if (text == null)
		{
			_codeBusy = true;
			_codeError = null;
			DrawCode();
			text = await Pro.Activate(_codeText);
			_codeBusy = false;
		}
		if (text == null)
		{
			_codeOpen = false;
			_codeText = "";
			_codeError = null;
		}
		else
		{
			_codeError = Loc.T(text switch
			{
				"bad" => "Такого кода нет. Проверьте цифры, их должно быть 12.", 
				"ended" => "Срок по этому коду кончился.", 
				"limit" => "Этот код слишком часто переносили между компьютерами. Напишите автору, он поможет.", 
				"have" => "На этом компьютере Pro уже есть. Код пригодится на другом.", 
				"many" => "Слишком много попыток. Подождите немного и попробуйте снова.", 
				_ => "Нет связи с сервером. Проверьте интернет и попробуйте ещё раз.", 
			});
		}
		DrawCode();
	}

	private void BuildProCode(StackPanel p)
	{
		Section(p, Loc.T("Ваш код Pro"));
		TextBlock text = new TextBlock
		{
			Text = (_proCode ?? "····-····-····"),
			Style = (Style)FindResource("T"),
			FontSize = 20.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(2.0, 0.0, 0.0, 6.0)
		};
		p.Children.Add(text);
		Hint(p, Loc.T("Сохраните его. Если смените компьютер или переустановите Windows, введите код, и Pro вернётся. На прежнем компьютере он выключится."));
		WrapPanel wrapPanel = new WrapPanel();
		System.Windows.Controls.Button button = Ui.Chip(this, Loc.T(_codeCopied ? "Скопировано" : "Скопировать код"), CopyProCode, "AccentBrush");
		button.Margin = new Thickness(0.0, 0.0, 6.0, 8.0);
		wrapPanel.Children.Add(button);
		System.Windows.Controls.Button link = Ui.Chip(this, Loc.T("Привязать Телеграм"), delegate
		{
			Pro.Buy();
			_proNote = Loc.T("Открыл бота. Нажмите «Старт» внизу чата, и код сохранится в нём.");
			UpdateProState();
		});
		link.Margin = new Thickness(0.0, 0.0, 6.0, 8.0);
		link.Visibility = ((_proCode == null || _proCodeTg) ? Visibility.Collapsed : Visibility.Visible);
		wrapPanel.Children.Add(link);
		p.Children.Add(wrapPanel);
		Load();
		async void Load()
		{
			var (text2, flag) = await Pro.Code();
			if (text2 == null)
			{
				if (_proCode == null)
				{
					text.Text = Loc.T("Код появится, когда будет связь с сервером");
				}
			}
			else
			{
				_proCode = text2;
				_proCodeTg = flag;
				text.Text = text2;
				link.Visibility = (flag ? Visibility.Collapsed : Visibility.Visible);
			}
		}
	}

	private void CopyProCode(object s, RoutedEventArgs e)
	{
		if (_proCode != null)
		{
			Hub.Clipboard.SetText(_proCode);
			_codeCopied = true;
			((System.Windows.Controls.Button)s).Content = Loc.T("Скопировано");
		}
	}

	private void OnProBought()
	{
		_buyTimer?.Stop();
		_buyId = (_buyUrl = (_buyError = (_proNote = (_proCode = null))));
		_codeCopied = false;
		_codeOpen = false;
		_codeText = "";
		_codeError = null;
		if (_extraId == "pro")
		{
			RebuildExtra();
		}
	}

	private async void ProCheck()
	{
		if (_proChecking)
		{
			return;
		}
		_proChecking = true;
		_proNote = Loc.T("Проверяю…");
		UpdateProState();
		try
		{
			bool was = Pro.Has;
			_proNote = ((!(await Pro.CheckNow())) ? Loc.T("Нет связи с сервером. Проверьте интернет и попробуйте ещё раз.") : ((!Pro.Has) ? Loc.T("Покупки пока нет. Если оплатили только что, подождите минуту.") : (was ? Loc.T("Всё в порядке, Pro на месте.") : Loc.T("Pro включён, спасибо!"))));
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			_proNote = null;
		}
		finally
		{
			_proChecking = false;
		}
		UpdateProState();
	}

	private void UpdateProState()
	{
		if (_proState != null)
		{
			bool unconfirmed = Pro.Unconfirmed;
			_proState.Text = Pro.StatusText;
			if (!Pro.Has && !unconfirmed)
			{
				_proState.Text = "Lite · " + Loc.T("бесплатная версия");
			}
			_proState.SetResourceReference(TextBlock.ForegroundProperty, Pro.Has ? "AccentBrush" : "FgBrush");
			string text = _proNote;
			if (text == null)
			{
				text = (Pro.Has ? Loc.T("Все функции острова открыты.") : (unconfirmed ? Loc.T("Подключитесь к интернету и нажмите «Проверить». Как только сервер ответит, Pro вернётся сам.") : Loc.T("Ниже видно, что есть бесплатно и что откроет Pro.")));
			}
			_proSub.Text = text;
			if (_proRetry != null)
			{
				_proRetry.Visibility = ((!unconfirmed) ? Visibility.Collapsed : Visibility.Visible);
			}
		}
	}

	public void DebugSearch(string queries, string outPath, string shotPath)
	{
		StringBuilder stringBuilder = new StringBuilder();
		if (_index == null)
		{
			_index = BuildIndex();
		}
		stringBuilder.AppendLine("index: " + _index.Count);
		string text = null;
		string[] array = queries.Split('|');
		foreach (string text2 in array)
		{
			List<(Hit, string)> list = Find(text2);
			if (list.Count == 0)
			{
				string text3 = SwapLayout(text2);
				if (text3 != text2)
				{
					list = Find(text3);
				}
			}
			stringBuilder.AppendLine("> " + text2);
			foreach (var (hit, text4) in list)
			{
				stringBuilder.AppendLine("   " + (text4 ?? hit.Card) + "   [" + hit.PageTitle + " › " + hit.Card + "]");
			}
			text = text2;
		}
		File.WriteAllText(outPath, stringBuilder.ToString());
		SearchBox.Text = text;
		DispatcherTimer t = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(1L)
		};
		t.Tick += delegate
		{
			t.Stop();
			FrameworkElement frameworkElement = (FrameworkElement)SearchBox.Parent;
			RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap((int)frameworkElement.ActualWidth, (int)frameworkElement.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
			DrawingVisual drawingVisual = new DrawingVisual();
			using (DrawingContext drawingContext = drawingVisual.RenderOpen())
			{
				drawingContext.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromRgb(22, 23, 28)), null, new Rect(0.0, 0.0, frameworkElement.ActualWidth, frameworkElement.ActualHeight));
				drawingContext.DrawRectangle(new VisualBrush(frameworkElement), null, new Rect(0.0, 0.0, frameworkElement.ActualWidth, frameworkElement.ActualHeight));
			}
			renderTargetBitmap.Render(drawingVisual);
			PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder
			{
				Frames = { BitmapFrame.Create(renderTargetBitmap) }
			};
			using (FileStream stream = File.Create(shotPath))
			{
				pngBitmapEncoder.Save(stream);
			}
			System.Windows.Controls.Button button = SearchResults.Children.OfType<System.Windows.Controls.Button>().FirstOrDefault();
			if (button != null)
			{
				button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
				DispatcherTimer t2 = new DispatcherTimer
				{
					Interval = TimeSpan.FromMilliseconds(500L)
				};
				t2.Tick += delegate
				{
					t2.Stop();
					ScrollViewer scroll = Scroll;
					RenderTargetBitmap renderTargetBitmap2 = new RenderTargetBitmap((int)scroll.ActualWidth, (int)scroll.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
					DrawingVisual drawingVisual2 = new DrawingVisual();
					using (DrawingContext drawingContext2 = drawingVisual2.RenderOpen())
					{
						drawingContext2.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromRgb(22, 23, 28)), null, new Rect(0.0, 0.0, scroll.ActualWidth, scroll.ActualHeight));
						drawingContext2.DrawRectangle(new VisualBrush(scroll), null, new Rect(0.0, 0.0, scroll.ActualWidth, scroll.ActualHeight));
					}
					renderTargetBitmap2.Render(drawingVisual2);
					PngBitmapEncoder pngBitmapEncoder2 = new PngBitmapEncoder
					{
						Frames = { BitmapFrame.Create(renderTargetBitmap2) }
					};
					using FileStream stream2 = File.Create(shotPath.Replace(".png", "_go.png"));
					pngBitmapEncoder2.Save(stream2);
				};
				t2.Start();
			}
		};
		t.Start();
	}

	private void InitSearch()
	{
		base.PreviewKeyDown += delegate(object s, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.F && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
			{
				SearchBox.Focus();
				SearchBox.SelectAll();
				e.Handled = true;
			}
		};
	}

	private void SearchBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
	{
		if (e.Key == Key.Escape && SearchBox.Text.Length > 0)
		{
			SearchBox.Text = "";
			e.Handled = true;
		}
		else if (e.Key == Key.Return)
		{
			System.Windows.Controls.Button button = SearchResults.Children.OfType<System.Windows.Controls.Button>().FirstOrDefault();
			if (button != null)
			{
				button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
				e.Handled = true;
			}
		}
	}

	private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		string text = SearchBox.Text.Trim();
		if (text.Length == 0)
		{
			SearchResults.Visibility = Visibility.Collapsed;
			NavList.Visibility = Visibility.Visible;
			return;
		}
		if (_index == null)
		{
			_index = BuildIndex();
		}
		List<(Hit, string)> list = Find(text);
		if (list.Count == 0)
		{
			string text2 = SwapLayout(text);
			if (text2 != text)
			{
				list = Find(text2);
			}
		}
		ShowResults(list);
	}

	private void ShowResults(List<(Hit hit, string line)> res)
	{
		SearchResults.Children.Clear();
		NavList.Visibility = Visibility.Collapsed;
		SearchResults.Visibility = Visibility.Visible;
		if (res.Count == 0)
		{
			SearchResults.Children.Add(new TextBlock
			{
				Text = "Ничего не нашлось. Попробуйте другое слово: например, «звук», «тема», «игры».",
				Style = (Style)FindResource("TFaint"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(11.0, 4.0, 4.0, 0.0)
			});
			return;
		}
		foreach (var re in res)
		{
			Hit item = re.hit;
			string item2 = re.line;
			StackPanel stackPanel = new StackPanel
			{
				Width = 180.0
			};
			stackPanel.Children.Add(new TextBlock
			{
				Text = (item2 ?? item.Card),
				Style = (Style)FindResource("T"),
				FontSize = 13.0,
				TextWrapping = TextWrapping.Wrap
			});
			stackPanel.Children.Add(new TextBlock
			{
				Text = ((item2 != null) ? (item.PageTitle + " › " + item.Card) : item.PageTitle),
				Style = (Style)FindResource("TFaint"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(0.0, 2.0, 0.0, 0.0)
			});
			System.Windows.Controls.Button button = new System.Windows.Controls.Button
			{
				Content = stackPanel,
				Style = (Style)FindResource("Ghost"),
				HorizontalContentAlignment = System.Windows.HorizontalAlignment.Left,
				Padding = new Thickness(11.0, 8.0, 8.0, 8.0),
				Margin = new Thickness(0.0, 0.0, 0.0, 3.0)
			};
			Hit h = item;
			button.Click += delegate
			{
				GoTo(h);
			};
			SearchResults.Children.Add(button);
		}
	}

	private List<Hit> BuildIndex()
	{
		List<Hit> list = new List<Hit>();
		try
		{
			Walk("voice", NavTitle(NavVoice), PanelVoice);
		}
		catch (Exception ex)
		{
			Log.Write("search index voice: " + ex.Message);
		}
		foreach (var (text2, tuple2) in _extra)
		{
			if (tuple2.Item1.Visibility != 0)
			{
				continue;
			}
			try
			{
				StackPanel stackPanel = new StackPanel();
				(TextBlock, TextBlock, System.Windows.Controls.Button, StackPanel, StackPanel) tuple3 = (_proState, _proSub, _proRetry, _buyBox, _codeBox);
				try
				{
					tuple2.Item2(stackPanel);
				}
				finally
				{
					(_proState, _proSub, _proRetry, _buyBox, _codeBox) = tuple3;
				}
				Walk(text2, NavTitle(tuple2.Item1), stackPanel);
				stackPanel.Children.Clear();
			}
			catch (Exception ex2)
			{
				Log.Write("search index " + text2 + ": " + ex2.Message);
			}
		}
		foreach (IGrouping<string, Hit> item in (from h in list
			group h by h.Page).ToList())
		{
			list.Add(new Hit
			{
				Page = item.Key,
				PageTitle = item.First().PageTitle,
				Card = null,
				Lines = { item.First().PageTitle }
			});
		}
		if (_extraId != null && PanelExtra.Visibility == Visibility.Visible)
		{
			RebuildExtra();
		}
		return list.Where((Hit h) => h.Lines.Count > 0 || h.Card != null).ToList();
		static string NavTitle(System.Windows.Controls.RadioButton r)
		{
			return (r.Content as System.Windows.Controls.Panel)?.Children.OfType<TextBlock>().LastOrDefault()?.Text ?? "";
		}
		void Walk(string page, string title, DependencyObject root)
		{
			Hit cur = null;
			bool inMore = false;
			Visit(root);
			void Visit(object o)
			{
				bool flag = o is FrameworkElement frameworkElement && "vwmore".Equals(frameworkElement.Tag);
				if (o == root || flag || !(o is UIElement { Visibility: Visibility.Collapsed }))
				{
					if (flag)
					{
						bool flag2 = inMore;
						inMore = true;
						cur = null;
						foreach (object child in LogicalTreeHelper.GetChildren((DependencyObject)o))
						{
							Visit(child);
						}
						inMore = flag2;
						cur = null;
					}
					else if (!(o is TextBlock textBlock) || !"vwmorehead".Equals(textBlock.Tag))
					{
						if (o is TextBlock textBlock2 && !string.IsNullOrWhiteSpace(textBlock2.Text))
						{
							if (textBlock2.Style == (Style)FindResource("TSection") || (textBlock2.FontWeight == FontWeights.SemiBold && textBlock2.FontSize >= 14.0))
							{
								cur = new Hit
								{
									Page = page,
									PageTitle = title,
									Card = Pretty(textBlock2.Text),
									InMore = inMore
								};
								list.Add(cur);
							}
							else
							{
								if (cur == null)
								{
									cur = NewHit(list, page, title);
									cur.InMore = inMore;
								}
								if (textBlock2.Style == (Style)FindResource("TFaint") || textBlock2.Style == (Style)FindResource("TDim"))
								{
									Hit hit = cur;
									hit.Hints = hit.Hints + " " + textBlock2.Text;
								}
								else
								{
									cur.Lines.Add(textBlock2.Text);
								}
							}
						}
						else if (o is ContentControl { Content: string content } && !string.IsNullOrWhiteSpace(content))
						{
							if (cur == null)
							{
								cur = NewHit(list, page, title);
								cur.InMore = inMore;
							}
							cur.Lines.Add(content);
						}
						else
						{
							if (o is System.Windows.Controls.TextBox { Tag: string tag })
							{
								if (cur == null)
								{
									cur = NewHit(list, page, title);
								}
								Hit hit2 = cur;
								hit2.Hints = hit2.Hints + " " + tag;
							}
							if (o is DependencyObject current3)
							{
								foreach (object child2 in LogicalTreeHelper.GetChildren(current3))
								{
									Visit(child2);
								}
							}
						}
					}
				}
			}
		}
	}

	private static Hit NewHit(List<Hit> list, string page, string title)
	{
		Hit hit = new Hit
		{
			Page = page,
			PageTitle = title,
			Card = title
		};
		list.Add(hit);
		return hit;
	}

	private static string Norm(string s)
	{
		return (s ?? "").ToLowerInvariant().Replace('ё', 'е').Replace("-", "")
			.Replace("—", " ");
	}

	private static string[] Words(string s)
	{
		return Norm(s).Split(new char[15]
		{
			' ', ',', '.', ':', '(', ')', '«', '»', '?', '!',
			'/', '·', '›', '+', '"'
		}, StringSplitOptions.RemoveEmptyEntries);
	}

	private static string Stem(string w)
	{
		if (w.Length < 6)
		{
			if (w.Length < 4)
			{
				return w;
			}
			return w.Substring(0, w.Length - 1);
		}
		return w.Substring(0, w.Length - 2);
	}

	private static bool WordMatch(string q, string w, bool fuzzy = false)
	{
		string text = Stem(q);
		int num = ((text.Length <= 3) ? 2 : ((text.Length <= 5) ? 4 : 6));
		if (w.StartsWith(text) && w.Length - text.Length <= num)
		{
			return true;
		}
		if (fuzzy && text.Length >= 5 && w.Length >= text.Length && w[0] == text[0])
		{
			return Lev(text, w.Substring(0, text.Length)) <= 1;
		}
		return false;
	}

	private static int Lev(string a, string b)
	{
		int[,] array = new int[a.Length + 1, b.Length + 1];
		for (int i = 0; i <= a.Length; i++)
		{
			array[i, 0] = i;
		}
		for (int j = 0; j <= b.Length; j++)
		{
			array[0, j] = j;
		}
		for (int k = 1; k <= a.Length; k++)
		{
			for (int l = 1; l <= b.Length; l++)
			{
				array[k, l] = Math.Min(Math.Min(array[k - 1, l] + 1, array[k, l - 1] + 1), array[k - 1, l - 1] + ((a[k - 1] != b[l - 1]) ? 1 : 0));
			}
		}
		return array[a.Length, b.Length];
	}

	private static int Score(string qword, string text, bool fuzzy)
	{
		string[] words = Words(text);
		if (Loc.Translated)
		{
			words = (from x in words.Concat(Words(Loc.T(text))).Concat(Words(Loc.T((text ?? "").ToUpperInvariant())))
				where !Stop.Contains(x)
				select x).ToArray();
		}
		if (words.Any((string w) => WordMatch(qword, w, fuzzy)))
		{
			return 3;
		}
		foreach (KeyValuePair<string, string[]> item in Syn)
		{
			item.Deconstruct(out var key, out var value);
			string s = key;
			string[] array = value;
			string text2 = Norm(s);
			if (!text2.StartsWith(Stem(qword)) && !WordMatch(qword, text2, fuzzy))
			{
				continue;
			}
			value = array;
			for (int i = 0; i < value.Length; i++)
			{
				string[] array2 = (from x in Words(value[i])
					where !Stop.Contains(x)
					select x).ToArray();
				if (array2.Length != 0 && array2.All((string x) => words.Any((string w) => WordMatch(x, w))))
				{
					return 2;
				}
			}
		}
		return 0;
	}

	private List<(Hit hit, string line)> Find(string q)
	{
		List<(Hit, string)> list = Find(q, fuzzy: false);
		if (list.Count <= 0)
		{
			return Find(q, fuzzy: true);
		}
		return list;
	}

	private List<(Hit hit, string line)> Find(string q, bool fuzzy)
	{
		string[] array = Words(q);
		string[] qw = array.Where((string w) => !Stop.Contains(w)).ToArray();
		if (qw.Length == 0)
		{
			qw = array;
		}
		string[] array2 = qw.Where((string w) => !Verbs.Any((string v) => (v.Length > 3) ? w.StartsWith(v) : (w == v))).ToArray();
		if (array2.Length != 0)
		{
			qw = array2;
		}
		if (qw.Length == 0)
		{
			return new List<(Hit, string)>();
		}
		List<(Hit hit, string line, double score)> list = new List<(Hit, string, double)>();
		foreach (Hit item3 in _index)
		{
			double num = 0.0;
			string text = null;
			double num2 = 0.0;
			bool flag = true;
			string[] array3 = qw;
			foreach (string qword in array3)
			{
				double val = 0.0;
				if (item3.Card != null)
				{
					int num3 = Score(qword, item3.Card, fuzzy);
					val = Math.Max(val, (double)num3 * 1.5);
				}
				foreach (string line in item3.Lines)
				{
					int num4 = Score(qword, line, fuzzy);
					if (num4 > 0 && (double)num4 > num2)
					{
						num2 = num4;
						text = line;
					}
					val = Math.Max(val, num4);
				}
				val = Math.Max(val, (double)Score(qword, item3.Hints, fuzzy) * 0.5);
				if (val <= 0.0)
				{
					flag = false;
					break;
				}
				num += val;
			}
			if (!flag)
			{
				continue;
			}
			string item = ((text != null && (item3.Card == null || (num2 >= 2.0 && !Words(item3.Card).Any((string cw) => qw.Any((string x) => WordMatch(x, cw)))))) ? text : null);
			if (item3.Card == null)
			{
				item = null;
			}
			list.Add((item3, item, num));
		}
		if (((list.Count > 0) ? list.Max<(Hit, string, double)>(((Hit hit, string line, double score) x) => x.score / (double)qw.Length) : 0.0) >= 3.0)
		{
			list = list.Where<(Hit, string, double)>(((Hit hit, string line, double score) x) => x.score / (double)qw.Length >= 2.0).ToList();
		}
		return (from x in list
			orderby x.score descending, (x.hit.Card == null) ? 1 : 0
			group x by x.hit.Page + "|" + x.hit.Card + "|" + x.line into g
			select g.First()).Take(8).Select(delegate((Hit hit, string line, double score) x)
		{
			object item2;
			if (x.hit.Card != null)
			{
				(item2, _, _) = x;
			}
			else
			{
				item2 = new Hit
				{
					Page = x.hit.Page,
					PageTitle = "Раздел",
					Card = x.hit.PageTitle
				};
			}
			return ((Hit)item2, line: x.line);
		}).ToList();
	}

	private static string SwapLayout(string s)
	{
		string source = s.ToLowerInvariant();
		bool flag = source.Any((char c) => c >= 'a' && c <= 'z');
		string from = (flag ? En : Ru);
		string to = (flag ? Ru : En);
		return new string(source.Select(delegate(char c)
		{
			int num = from.IndexOf(c);
			return (num < 0) ? c : to[num];
		}).ToArray());
	}

	private void GoTo(Hit h)
	{
		SearchBox.Text = "";
		if (h.InMore)
		{
			ExpandMore(h.Page);
		}
		if (h.Page == "voice")
		{
			NavVoice.IsChecked = true;
		}
		else
		{
			OpenExtra(h.Page);
		}
		if (h.Card != null && !(h.PageTitle == "Раздел"))
		{
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				Highlight(h.Card);
			}, DispatcherPriority.Loaded);
		}
	}

	private void Highlight(string card)
	{
		if (!(Scroll.Content is FrameworkElement frameworkElement))
		{
			return;
		}
		TextBlock textBlock = Descend(frameworkElement).OfType<TextBlock>().FirstOrDefault((TextBlock t) => t.IsVisible && Pretty(t.Text) == card);
		if (textBlock == null)
		{
			return;
		}
		DependencyObject dependencyObject = textBlock;
		Border box = null;
		bool flag = false;
		while (dependencyObject != null && dependencyObject != frameworkElement)
		{
			if (dependencyObject is FrameworkElement frameworkElement2 && "vwmore".Equals(frameworkElement2.Tag))
			{
				flag = true;
			}
			if (dependencyObject is Border border && "vwcard".Equals(border.Tag))
			{
				box = border;
				break;
			}
			dependencyObject = VisualTreeHelper.GetParent(dependencyObject);
		}
		double y = ((flag || box == null) ? ((UIElement)textBlock) : ((UIElement)box)).TranslatePoint(new System.Windows.Point(0.0, 0.0), frameworkElement).Y;
		Scroll.ScrollToVerticalOffset(Math.Max(0.0, y - 8.0));
		if (box != null)
		{
			System.Windows.Media.Brush borderBrush = (System.Windows.Media.Brush)FindResource("AccentBrush");
			System.Windows.Media.Brush oldBrush = box.BorderBrush;
			Thickness oldTh = box.BorderThickness;
			box.BorderBrush = borderBrush;
			box.BorderThickness = new Thickness(2.0);
			DispatcherTimer t2 = new DispatcherTimer
			{
				Interval = TimeSpan.FromSeconds(1.6)
			};
			t2.Tick += delegate
			{
				t2.Stop();
				box.BorderBrush = oldBrush;
				box.BorderThickness = oldTh;
			};
			t2.Start();
		}
	}

	private static IEnumerable<DependencyObject> Descend(DependencyObject root)
	{
		int count = VisualTreeHelper.GetChildrenCount(root);
		for (int i = 0; i < count; i++)
		{
			DependencyObject child = VisualTreeHelper.GetChild(root, i);
			yield return child;
			foreach (DependencyObject item in Descend(child))
			{
				yield return item;
			}
		}
	}

	private void ReorderNav()
	{
		Border border = new Border
		{
			Height = 1.0,
			Margin = new Thickness(11.0, 12.0, 11.0, 8.0),
			Opacity = 0.5
		};
		border.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
		List<UIElement> list = new UIElement[16]
		{
			X("pro"),
			X("friends"),
			NavHead("Как выглядит"),
			X("island"),
			X("char"),
			X("holiday"),
			X("desktop"),
			NavHead("Что умеет"),
			X("music"),
			X("notify"),
			X("games"),
			X("tools"),
			NavVoice,
			X("phone"),
			border,
			X("system")
		}.Where((UIElement e) => e != null).ToList();
		foreach (UIElement item in list)
		{
			NavList.Children.Remove(item);
		}
		foreach (UIElement item2 in list)
		{
			NavList.Children.Add(item2);
		}
		UIElement X(string id)
		{
			if (!_extra.TryGetValue(id, out (System.Windows.Controls.RadioButton, Action<StackPanel>) value))
			{
				return null;
			}
			return value.Item1;
		}
	}

	private void SliderRow(StackPanel p, double min, double max, double step, double value, Func<double, string> fmt, Action<double> live, Action<double> done = null, bool quiet = false)
	{
		Grid grid = new Grid
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(86.0)
		});
		Slider sl = new Slider
		{
			Minimum = min,
			Maximum = max,
			TickFrequency = step,
			IsSnapToTickEnabled = true,
			Value = Math.Clamp(value, min, max),
			VerticalAlignment = VerticalAlignment.Center
		};
		TextBlock val = new TextBlock
		{
			Text = fmt(sl.Value),
			Style = (Style)FindResource("TDim"),
			HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center
		};
		Grid.SetColumn(val, 1);
		sl.ValueChanged += delegate
		{
			val.Text = fmt(sl.Value);
			live?.Invoke(sl.Value);
		};
		sl.IsMoveToPointEnabled = false;
		bool dragging = false;
		sl.PreviewMouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e)
		{
			dragging = true;
			sl.CaptureMouse();
			SetFromMouse(e);
			e.Handled = true;
		};
		sl.PreviewMouseMove += delegate(object o, System.Windows.Input.MouseEventArgs e)
		{
			if (dragging && e.LeftButton == MouseButtonState.Pressed)
			{
				SetFromMouse(e);
			}
		};
		sl.PreviewMouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e)
		{
			if (dragging)
			{
				dragging = false;
				sl.ReleaseMouseCapture();
				Commit();
				e.Handled = true;
			}
		};
		sl.LostMouseCapture += delegate
		{
			if (dragging)
			{
				dragging = false;
				Commit();
			}
		};
		sl.KeyUp += delegate
		{
			Commit();
		};
		grid.Children.Add(sl);
		grid.Children.Add(val);
		p.Children.Add(grid);
		void Commit()
		{
			done?.Invoke(sl.Value);
			if (quiet)
			{
				Settings.SaveQuiet();
			}
			else
			{
				Settings.Save();
			}
		}
		void SetFromMouse(System.Windows.Input.MouseEventArgs e)
		{
			if (sl.Template?.FindName("PART_Track", sl) is Track { ActualWidth: 0 } track)
			{
				double num = track.ValueFromPoint(e.GetPosition(track));
				num = Math.Clamp(Math.Round((num - min) / step) * step + min, min, max);
				if (Math.Abs(num - sl.Value) > 1E-09)
				{
					sl.Value = num;
				}
			}
		}
	}

	private System.Windows.Controls.Button Btn(StackPanel p, string text, RoutedEventHandler click, string fg = "FgBrush")
	{
		System.Windows.Controls.Button button = Ui.Chip(this, text, click, fg);
		button.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
		button.Margin = new Thickness(0.0, 0.0, 6.0, 8.0);
		p.Children.Add(button);
		return button;
	}

	private FrameworkElement IslandPreview()
	{
		Border border = new Border
		{
			Height = 112.0,
			CornerRadius = new CornerRadius(16.0),
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0),
			ClipToBounds = true
		};
		border.Background = new LinearGradientBrush(new GradientStopCollection
		{
			new GradientStop(System.Windows.Media.Color.FromRgb(29, 43, 100), 0.0),
			new GradientStop(System.Windows.Media.Color.FromRgb(74, 44, 122), 0.55),
			new GradientStop(System.Windows.Media.Color.FromRgb(164, 74, 110), 1.0)
		}, 20.0);
		IslandWindow island = Hub.Island;
		if (island == null)
		{
			return border;
		}
		Grid root = island.Root;
		System.Windows.Shapes.Rectangle rect = new System.Windows.Shapes.Rectangle
		{
			Height = 96.0,
			VerticalAlignment = VerticalAlignment.Top,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch
		};
		Update();
		border.Child = rect;
		return border;
		void Update()
		{
			double num = Math.Max(400.0, root.ActualWidth);
			VisualBrush fill = new VisualBrush(root)
			{
				ViewboxUnits = BrushMappingMode.Absolute,
				Viewbox = new Rect(num / 2.0 - 300.0, 0.0, 600.0, 96.0),
				Stretch = Stretch.Uniform,
				AlignmentY = AlignmentY.Top
			};
			rect.Fill = fill;
		}
	}

	private void BuildUpdateBlock(StackPanel p, bool version = true)
	{
		Settings current = Settings.Current;
		if (version)
		{
			Hint(p, "Visual Winda " + Updater.Full + " · бесплатно");
		}
		string ready = Updater.Ready;
		if (ready != null)
		{
			Btn(p, "Обновить сейчас до " + ready, delegate(object o, RoutedEventArgs e)
			{
				if (o is System.Windows.Controls.Button button2)
				{
					button2.IsEnabled = false;
					button2.Content = Loc.T("Обновляю…");
				}
				try
				{
					Updater.Apply();
				}
				catch (Exception ex)
				{
					Log.Write(ex);
				}
			}, "AccentBrush");
			string[] array = (current.UpdateNotes ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries);
			if (array.Length != 0)
			{
				Hint(p, string.Format(Loc.T("В версии {0}: {1}"), ready, string.Join(" · ", array)));
			}
			Hint(p, "Остров перезапустится за пару секунд, настройки и виджеты останутся. Если не нажать, обновится сам, когда вы отойдёте от компьютера.");
			return;
		}
		bool flag = Updater.Status.EndsWith("…");
		Btn(p, string.IsNullOrEmpty(Updater.Status) ? "Проверить обновления" : (flag ? Updater.Status : "Проверить обновления"), async delegate(object o, RoutedEventArgs e)
		{
			if (o is System.Windows.Controls.Button button)
			{
				button.IsEnabled = false;
				button.Content = Loc.T("Проверяю…");
			}
			await Updater.CheckAsync(manual: true);
		}, "AccentBrush").IsEnabled = !flag;
		if (!flag && !string.IsNullOrEmpty(Updater.Status))
		{
			Hint(p, Updater.Status);
		}
		if (!flag && Updater.Failed)
		{
			Btn(p, "Скачать вручную с GitHub", delegate
			{
				try
				{
					Process.Start(new ProcessStartInfo("https://github.com/ankrivtpleytop/visual-winda/releases/latest")
					{
						UseShellExecute = true
					});
				}
				catch
				{
				}
			});
			Btn(p, "Скачать в Телеграме", delegate
			{
				try
				{
					Process.Start(new ProcessStartInfo("https://t.me/visualwinda")
					{
						UseShellExecute = true
					});
				}
				catch
				{
				}
			});
			Hint(p, "Скачайте файл VisualWinda и запустите: он встанет поверх, настройки останутся. Если GitHub не открывается, файл есть в нашем Телеграм-канале.");
		}
		Hint(p, "Новые версии остров ищет и скачивает сам, раз в час. Потом предложит обновиться, а если не нажать, обновится сам, когда вы отойдёте от компьютера.");
		if (!string.IsNullOrWhiteSpace(current.LastNotes))
		{
			Hint(p, string.Format(Loc.T("Что нового в {0}: {1}"), Updater.Current, string.Join(" · ", current.LastNotes.Split('\n', StringSplitOptions.RemoveEmptyEntries))));
		}
	}

	private void BuildPhonePanel(StackPanel p)
	{
		BuildRemote(p);
		Section(p, "С КОМПЬЮТЕРА НА ТЕЛЕФОН");
		ProLock(p, "Файлы на телефон и с телефона");
		Hint(p, "Выберите файл — остров покажет QR-код. Наведите камеру телефона, и файл скачается. Ещё можно просто перетащить файл на остров.");
		Btn(p, "Отправить файл на телефон", delegate
		{
			Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog
			{
				Multiselect = true,
				Title = Loc.T("Что отправить на телефон")
			};
			if (openFileDialog.ShowDialog().GetValueOrDefault())
			{
				Hub.Island.SharePhone(openFileDialog.FileNames);
			}
		}, "AccentBrush");
		Section(p, "С ТЕЛЕФОНА НА КОМПЬЮТЕР");
		ProLock(p, "Файлы на телефон и с телефона");
		Hint(p, "Остров покажет QR-код. Откройте его на телефоне и выберите фото, файл или напишите текст — всё придёт на компьютер, в папку Загрузки › С телефона и на полку.");
		Btn(p, "Принять с телефона", delegate
		{
			Hub.Island.ReceiveFromPhone();
		}, "AccentBrush");
		Hint(p, "Телефон и компьютер должны быть в одной сети Wi-Fi. С включённым VPN домашняя сеть бывает закрыта.");
	}

	private void BuildRemote(StackPanel p)
	{
		Section(p, "ТЕЛЕФОН КАК ПУЛЬТ");
		Hint(p, "Выключайте и блокируйте компьютер с телефона, переключайте музыку, гасите экран, ставьте таймер выключения, смотрите, что на экране, и отправляйте текст и ссылки на компьютер. Работает через интернет, телефон может быть где угодно. Приложение ставить не нужно.");
		if (ProLock(p, "Телефон как пульт"))
		{
			if (PhoneRemote.Paired)
			{
				Hint(p, "Телефон привязан. Пульт заработает снова, когда включится Pro.");
				Free(Btn(p, "Отвязать телефон", delegate
				{
					PhoneRemote.Unpair();
					_remoteQr = false;
					_remoteErr = null;
					RebuildExtra();
				}));
			}
			return;
		}
		if (!_remoteHooked)
		{
			_remoteHooked = true;
			PhoneRemote.Changed += delegate
			{
				base.Dispatcher.BeginInvoke((Action)delegate
				{
					if (_remoteState != null)
					{
						_remoteState.Text = RemoteStateText();
					}
				});
			};
		}
		_remoteState = null;
		if (!PhoneRemote.Paired)
		{
			_remoteQr = false;
			Btn(p, _remoteBusy ? "Подключаюсь…" : "Привязать телефон", async delegate
			{
				if (!_remoteBusy)
				{
					_remoteBusy = true;
					_remoteErr = null;
					RebuildExtra();
					string obj = await PhoneRemote.Pair();
					_remoteBusy = false;
					if (obj == null)
					{
						_remoteErr = (PhoneRemote.ServerBusy ? "Сервер сейчас перегружен. Интернет у вас работает, попробуйте позже." : "Нет связи с сервером. Проверьте интернет и попробуйте ещё раз.");
					}
					else
					{
						_remoteQr = true;
					}
					RebuildExtra();
				}
			}, "AccentBrush").IsEnabled = !_remoteBusy;
			if (_remoteErr != null)
			{
				Hint(p, _remoteErr);
			}
			goto IL_02ad;
		}
		_remoteState = new TextBlock
		{
			Text = RemoteStateText(),
			Style = (Style)FindResource("T"),
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(2.0, 0.0, 0.0, 10.0)
		};
		p.Children.Add(_remoteState);
		if (_remoteQr)
		{
			string url = PhoneRemote.Url;
			if (url != null)
			{
				System.Windows.Controls.Image image = new System.Windows.Controls.Image
				{
					Source = TextTools.MakeQr(url, 400),
					Width = 200.0,
					Height = 200.0
				};
				RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
				p.Children.Add(new Border
				{
					Background = System.Windows.Media.Brushes.White,
					CornerRadius = new CornerRadius(16.0),
					Padding = new Thickness(10.0),
					Child = image,
					HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
					Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
				});
				Hint(p, "Наведите камеру телефона на код. Откроется страница пульта: добавьте её на главный экран, чтобы пульт был под рукой. Код не показывайте чужим: по нему можно управлять компьютером.");
				Btn(p, "Скрыть QR-код", delegate
				{
					_remoteQr = false;
					RebuildExtra();
				});
				goto IL_0282;
			}
		}
		Btn(p, "Показать QR-код", delegate
		{
			_remoteQr = true;
			RebuildExtra();
		}, "AccentBrush");
		goto IL_0282;
		IL_0282:
		Btn(p, "Отвязать телефон", delegate
		{
			PhoneRemote.Unpair();
			_remoteQr = false;
			_remoteErr = null;
			RebuildExtra();
		});
		Hint(p, "После «Отвязать» старая ссылка на телефоне перестанет работать. Привязать снова можно в любой момент, будет новый QR-код.");
		goto IL_02ad;
		IL_02ad:
		Hint(p, "Выключение и перезагрузка идут не сразу: на острове 45 секунд и кнопка «Отмена». Включить компьютер с телефона нельзя: выключенный компьютер не слышит интернет.");
	}

	private static string RemoteStateText()
	{
		if (!PhoneRemote.Paired)
		{
			return "";
		}
		if (!PhoneRemote.LastOk.HasValue)
		{
			return Loc.T(PhoneRemote.Failing ? "Нет связи с сервером" : "Подключаюсь…");
		}
		string text = Loc.T("последний ответ в") + " " + PhoneRemote.LastOk.Value.ToString("HH:mm:ss");
		if (PhoneRemote.Failing)
		{
			return Loc.T("Нет связи с сервером") + " · " + text;
		}
		return "● " + Loc.T("На связи") + " · " + text + (PhoneRemote.PhoneActive ? (" · " + Loc.T("пульт открыт на телефоне")) : "");
	}

	private void BuildPetPanel(StackPanel p, StackPanel m)
	{
		Settings s = Settings.Current;
		Section(p, "ПИТОМЕЦ НА ОСТРОВЕ");
		bool flag = ProLock(p, "Питомец");
		Hint(p, "Нарисованный питомец живёт на острове и реагирует на то, что происходит: спит, когда вы отошли, качает головой под музыку, стучит лапками, пока вы печатаете, пугается будильника.");
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
		};
		(string, string)[] array = new(string, string)[6]
		{
			("coal", "Уголёк"),
			("ginger", "Мандарин"),
			("snow", "Пломбир"),
			("dog", "Бублик"),
			("monkey", "Банан"),
			("none", "Без питомца")
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string) tuple = array[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			bool flag2 = (s.PerchPet ?? "none") == item;
			StackPanel stackPanel = new StackPanel
			{
				Width = 104.0
			};
			if (item != "none")
			{
				stackPanel.Children.Add(new CatView
				{
					Kind = item,
					Height = 92.0,
					State = (flag2 ? _petPreview : CatState.Idle)
				});
			}
			else
			{
				stackPanel.Children.Add(new TextBlock
				{
					Text = "\ue711",
					FontFamily = (System.Windows.Media.FontFamily)FindResource("IconFont"),
					FontSize = 22.0,
					Height = 92.0,
					Padding = new Thickness(0.0, 34.0, 0.0, 0.0),
					TextAlignment = TextAlignment.Center,
					Foreground = (System.Windows.Media.Brush)FindResource("FgFaintBrush")
				});
			}
			stackPanel.Children.Add(new TextBlock
			{
				Text = item2,
				Style = (Style)FindResource("T"),
				FontWeight = (flag2 ? FontWeights.SemiBold : FontWeights.Normal),
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
				Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
			});
			Border border = new Border
			{
				CornerRadius = new CornerRadius(14.0),
				Padding = new Thickness(6.0, 6.0, 6.0, 10.0),
				Margin = new Thickness(0.0, 0.0, 8.0, 8.0),
				Child = stackPanel,
				Cursor = System.Windows.Input.Cursors.Hand,
				BorderThickness = new Thickness(1.5)
			};
			border.SetResourceReference(Border.BackgroundProperty, flag2 ? "CardStrongBrush" : "CardBrush");
			if (flag2)
			{
				border.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
			}
			else
			{
				border.BorderBrush = System.Windows.Media.Brushes.Transparent;
			}
			string cid = item;
			border.MouseLeftButtonUp += delegate
			{
				s.PerchPet = cid;
				Settings.Save();
				RebuildExtra();
			};
			wrapPanel.Children.Add(border);
		}
		p.Children.Add(wrapPanel);
		if ((s.PerchPet ?? "none") == "none" || flag)
		{
			return;
		}
		Section(p, "ГДЕ ЖИВЁТ");
		Choice(p, s.PerchPlace ?? "under", delegate(string v)
		{
			s.PerchPlace = v;
		}, ("under", "Висит под островом"), ("side", "Сидит сбоку"), ("inside", "В пилюле, вместо глазок"));
		p = m;
		Section(p, "ПИТОМЕЦ ПОДРОБНЕЕ");
		Label(p, "Размер питомца");
		SliderRow(p, 60.0, 160.0, 5.0, s.PerchSize, (double v) => (int)v + "%", delegate(double v)
		{
			s.PerchSize = (int)v;
		});
		Section(p, "СОСТОЯНИЯ");
		Hint(p, "Питомец сам выбирает состояние. Нажмите, чтобы посмотреть: он покажет его на острове и здесь.");
		CatView big = new CatView
		{
			Kind = s.PerchPet,
			Height = 150.0,
			Width = 150.0,
			State = _petPreview,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Left
		};
		TextBlock when = new TextBlock
		{
			Style = (Style)FindResource("TDim"),
			TextWrapping = TextWrapping.Wrap,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(12.0, 0.0, 0.0, 0.0)
		};
		SetWhen();
		Grid grid = new Grid
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		Border border2 = new Border
		{
			CornerRadius = new CornerRadius(16.0),
			Child = big
		};
		border2.SetResourceReference(Border.BackgroundProperty, "CardBrush");
		grid.Children.Add(border2);
		Grid.SetColumn(when, 1);
		grid.Children.Add(when);
		p.Children.Add(grid);
		WrapPanel wrapPanel2 = new WrapPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
		};
		List<System.Windows.Controls.Button> all = new List<System.Windows.Controls.Button>();
		(CatState, string, string)[] states = CatArt.States;
		for (int i = 0; i < states.Length; i++)
		{
			(CatState, string, string) tuple2 = states[i];
			CatState item3 = tuple2.Item1;
			string item4 = tuple2.Item2;
			CatState cst = item3;
			System.Windows.Controls.Button b = null;
			b = Ui.Chip(this, item4, delegate
			{
				_petPreview = cst;
				big.State = cst;
				SetWhen();
				foreach (System.Windows.Controls.Button item5 in all)
				{
					item5.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "CardBrush");
				}
				b.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "CardStrongBrush");
				PerchLayer.Instance?.Trigger(cst, 6.0);
			});
			b.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			if (cst == _petPreview)
			{
				b.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "CardStrongBrush");
			}
			all.Add(b);
			wrapPanel2.Children.Add(b);
		}
		p.Children.Add(wrapPanel2);
		Hint(p, "Шарф питомец носит с ноября по март.");
		void SetWhen()
		{
			(CatState, string, string) tuple3 = Array.Find(CatArt.States, ((CatState st, string name, string when) z) => z.st == _petPreview);
			when.Text = tuple3.Item2 + ": " + tuple3.Item3 + ".";
		}
	}

	public SettingsPage()
	{
		InitializeComponent();
		InitExtraNavs();
		InitSearch();
		System.Windows.Controls.RadioButton[] array = new System.Windows.Controls.RadioButton[5] { NavLook, NavChar, NavBehavior, NavNotify, NavAbout };
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Visibility = Visibility.Collapsed;
		}
		InitWake();
		InitMine();
		InitPro();
		InitVoiceMore();
		BuildVoiceHelp();
		Action onUpd = delegate
		{
			base.Dispatcher.BeginInvoke(new Action(RefreshUpdate));
		};
		base.Loaded += delegate
		{
			Updater.Changed -= onUpd;
			Updater.Changed += onUpd;
			RefreshUpdate();
		};
		base.Unloaded += delegate
		{
			Updater.Changed -= onUpd;
		};
	}

	public void OnShown()
	{
		_index = null;
		Load();
		if (Hub.DebugNav != null)
		{
			OpenNav(Hub.DebugNav);
		}
		StackPanel[] array = new StackPanel[4] { PanelVoice, _wakeBox, _mineBox, DictateBox };
		foreach (StackPanel p in array)
		{
			Cardify(p);
		}
		ApplyMineLock();
		string stest = Environment.GetEnvironmentVariable("VW_SEARCHTEST");
		if (App.TestMode && !string.IsNullOrEmpty(stest))
		{
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				DebugSearch(stest, System.IO.Path.Combine(System.IO.Path.GetTempPath(), "vw_search.txt"), System.IO.Path.Combine(System.IO.Path.GetTempPath(), "vw_search.png"));
			}, DispatcherPriority.ApplicationIdle);
		}
		string shot = Environment.GetEnvironmentVariable("VW_SETSHOT");
		if (!App.TestMode || string.IsNullOrEmpty(shot))
		{
			return;
		}
		DispatcherTimer t = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(3L)
		};
		t.Tick += delegate
		{
			t.Stop();
			if (!(Scroll.Content is FrameworkElement frameworkElement))
			{
				return;
			}
			new System.Windows.Shapes.Rectangle().Fill = System.Windows.Media.Brushes.Black;
			RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap((int)frameworkElement.ActualWidth, (int)frameworkElement.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
			DrawingVisual drawingVisual = new DrawingVisual();
			using (DrawingContext drawingContext = drawingVisual.RenderOpen())
			{
				drawingContext.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromRgb(22, 23, 28)), null, new Rect(0.0, 0.0, frameworkElement.ActualWidth, frameworkElement.ActualHeight));
				drawingContext.DrawRectangle(new VisualBrush(frameworkElement), null, new Rect(0.0, 0.0, frameworkElement.ActualWidth, frameworkElement.ActualHeight));
			}
			renderTargetBitmap.Render(drawingVisual);
			PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder
			{
				Frames = { BitmapFrame.Create(renderTargetBitmap) }
			};
			using FileStream stream = File.Create(shot);
			pngBitmapEncoder.Save(stream);
		};
		t.Start();
	}

	public void OnHidden()
	{
		DisarmReset();
	}

	private void Load()
	{
		_loading = true;
		Settings current = Settings.Current;
		StyleEdge.IsChecked = current.EdgeStyle;
		StyleFloat.IsChecked = !current.EdgeStyle;
		ScaleSlider.Value = Math.Round(current.Scale * 100.0);
		ScaleText.Text = Math.Round(current.Scale * 100.0) + "%";
		CbHover.IsChecked = current.ExpandOnHover;
		CbLauncher.IsChecked = current.LauncherHotkey;
		CbLauncher.Content = "Командная строка по " + Hotkeys.Text("launcher");
		CbAppNotes.IsChecked = current.AppNotifications;
		CbVolume.IsChecked = current.VolumeOsd;
		CbDevice.IsChecked = current.DeviceNotify;
		CbVoice.IsChecked = current.VoiceEnabled;
		CbVoice.Content = "Слушать по " + Hotkeys.Text("voice");
		VoiceHelpHint.Text = string.Format(Loc.T("Зажмите {0}, скажите и отпустите. Или позовите остров по имени, если включили это выше. Работает без интернета."), Hotkeys.Text("voice"));
		BuildDictate();
		BuildWake();
		BuildMine();
		BuildStandBy();
		UpdateVoice();
		CbCalls.IsChecked = current.CallIsland;
		CbPauseCall.IsChecked = current.PauseOnCall;
		VpnBox.Text = current.VpnApp;
		BuildChars();
		BuildEmotions();
		BuildGames();
		BuildMuted();
		CityBox.Text = current.City;
		BuildThemes();
		BuildGlows();
		BuildMaterials();
		BuildHidden();
		_loading = false;
	}

	private void Nav_Checked(object sender, RoutedEventArgs e)
	{
		if (PanelLook != null)
		{
			DisarmReset();
			if (PanelExtra != null && !_extra.Values.Any(((System.Windows.Controls.RadioButton nav, Action<StackPanel> build) v) => v.nav.IsChecked.GetValueOrDefault()))
			{
				PanelExtra.Visibility = Visibility.Collapsed;
				_extraId = null;
			}
			PanelLook.Visibility = ((!NavLook.IsChecked.GetValueOrDefault()) ? Visibility.Collapsed : Visibility.Visible);
			PanelBehavior.Visibility = ((!NavBehavior.IsChecked.GetValueOrDefault()) ? Visibility.Collapsed : Visibility.Visible);
			PanelNotify.Visibility = ((!NavNotify.IsChecked.GetValueOrDefault()) ? Visibility.Collapsed : Visibility.Visible);
			PanelAbout.Visibility = ((!NavAbout.IsChecked.GetValueOrDefault()) ? Visibility.Collapsed : Visibility.Visible);
			PanelChar.Visibility = ((!NavChar.IsChecked.GetValueOrDefault()) ? Visibility.Collapsed : Visibility.Visible);
			PanelVoice.Visibility = ((!NavVoice.IsChecked.GetValueOrDefault()) ? Visibility.Collapsed : Visibility.Visible);
			if (NavVoice.IsChecked.GetValueOrDefault())
			{
				UpdateVoice();
			}
			if (NavNotify.IsChecked.GetValueOrDefault())
			{
				BuildMuted();
			}
			Scroll.ScrollToTop();
		}
	}

	private void BuildThemes()
	{
		Themes.Children.Clear();
		ThemeDef[] themes = ThemeManager.Themes;
		foreach (ThemeDef t in themes)
		{
			bool flag = t.Id == Pro.Theme(Settings.Current.Theme);
			Border border = new Border
			{
				Width = 104.0,
				Height = 52.0,
				CornerRadius = new CornerRadius(14.0),
				Background = new LinearGradientBrush(ThemeManager.C(t.Bg), ThemeManager.C(t.Bg2), 90.0),
				BorderThickness = new Thickness(2.0),
				BorderBrush = (flag ? new SolidColorBrush(ThemeManager.C(t.Accent)) : new SolidColorBrush(System.Windows.Media.Color.FromArgb(30, byte.MaxValue, byte.MaxValue, byte.MaxValue)))
			};
			Border border2 = new Border
			{
				Width = 50.0,
				Height = 14.0,
				CornerRadius = new CornerRadius(7.0),
				Background = (t.Light ? System.Windows.Media.Brushes.White : new SolidColorBrush(System.Windows.Media.Color.FromArgb(byte.MaxValue, 10, 10, 12))),
				VerticalAlignment = VerticalAlignment.Top,
				Margin = new Thickness(0.0, 9.0, 0.0, 0.0)
			};
			border2.Child = new Ellipse2(ThemeManager.C(t.Accent));
			if (t.Glass)
			{
				border.Background = new LinearGradientBrush(System.Windows.Media.Color.FromRgb(58, 123, 213), System.Windows.Media.Color.FromRgb(155, 89, 182), 45.0);
				border2.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(150, 20, 20, 24));
				border2.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(120, byte.MaxValue, byte.MaxValue, byte.MaxValue));
				border2.BorderThickness = new Thickness(1.0);
			}
			if (t.Season != null)
			{
				Grid grid = new Grid();
				grid.Children.Add(border2);
				Random random = new Random(t.Id.GetHashCode());
				Canvas canvas = new Canvas
				{
					IsHitTestVisible = false
				};
				System.Windows.Media.Color c = ((t.Season == "winter") ? Colors.White : ((t.Season == "summer") ? ThemeManager.C("#FFD60A") : ThemeManager.C(t.Accent)));
				for (int j = 0; j < 7; j++)
				{
					int num = ((!(t.Season == "summer")) ? (3 + random.Next(0, 3)) : ((j == 0) ? 12 : 0));
					if (num != 0)
					{
						Ellipse2 element = new Ellipse2(c)
						{
							Width = num,
							Height = num,
							Margin = new Thickness(0.0)
						};
						Canvas.SetLeft(element, (t.Season == "summer") ? 78 : (8 + random.Next(0, 84)));
						Canvas.SetTop(element, (t.Season == "summer") ? 26 : (20 + random.Next(0, 24)));
						canvas.Children.Add(element);
					}
				}
				grid.Children.Add(canvas);
				border.Child = grid;
			}
			else
			{
				border.Child = border2;
			}
			bool flag2 = !Pro.Has && !Pro.ThemeFree(t.Id);
			TextBlock textBlock = new TextBlock
			{
				Text = t.Name + (flag2 ? " · Pro" : ""),
				Style = (Style)FindResource("TDim"),
				FontSize = 11.5,
				Margin = new Thickness(3.0, 5.0, 0.0, 0.0)
			};
			if (flag)
			{
				textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
			}
			StackPanel stackPanel = new StackPanel
			{
				Margin = new Thickness(0.0, 0.0, 10.0, 10.0),
				Cursor = System.Windows.Input.Cursors.Hand,
				Background = System.Windows.Media.Brushes.Transparent
			};
			stackPanel.Children.Add(border);
			stackPanel.Children.Add(textBlock);
			string id = t.Id;
			stackPanel.MouseEnter += delegate
			{
				ThemeManager.PreviewId = id;
				ThemeManager.Apply();
			};
			stackPanel.MouseLeave += delegate
			{
				if (ThemeManager.PreviewId == id)
				{
					ThemeManager.PreviewId = null;
					ThemeManager.Apply();
				}
			};
			stackPanel.MouseLeftButtonUp += delegate
			{
				if (Pro.ThemeFree(id) || Pro.Require(Loc.T("Тема") + " «" + Loc.T(t.Name) + "»"))
				{
					ThemeManager.PreviewId = null;
					Pro.PickTheme(id, t.Light);
					ThemeManager.Apply();
					Settings.Save();
					BuildThemes();
					BuildIslandColors();
				}
			};
			Themes.Children.Add(stackPanel);
		}
		BuildIslandColors();
	}

	private void BuildChars()
	{
		CharGrid.Children.Clear();
		Add("none", "Без персонажа", new TextBlock
		{
			Text = "—",
			FontSize = 22.0,
			Foreground = (System.Windows.Media.Brush)FindResource("FgDimBrush"),
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		});
		Add("eyes", "Глазки", new EyesControl(12.0, 15.0));
		CharacterDef[] all = Characters.All;
		foreach (CharacterDef characterDef in all)
		{
			Add(characterDef.Id, characterDef.Name, new CharacterControl(3.4)
			{
				Kind = characterDef.Id
			});
		}
		void Add(string id, string name, FrameworkElement visual)
		{
			bool flag = Settings.Current.Character == id;
			Border border = new Border
			{
				Width = 74.0,
				Height = 64.0,
				CornerRadius = new CornerRadius(14.0),
				BorderThickness = new Thickness(2.0),
				Child = visual
			};
			border.SetResourceReference(Border.BackgroundProperty, "CardBrush");
			border.BorderBrush = (flag ? new SolidColorBrush(ThemeManager.C("#0A84FF")) : System.Windows.Media.Brushes.Transparent);
			visual.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			visual.VerticalAlignment = VerticalAlignment.Center;
			TextBlock element = new TextBlock
			{
				Text = name,
				Style = (Style)FindResource(flag ? "T" : "TDim"),
				FontSize = 11.0,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
				Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
			};
			StackPanel stackPanel = new StackPanel
			{
				Margin = new Thickness(0.0, 0.0, 8.0, 8.0),
				Cursor = System.Windows.Input.Cursors.Hand,
				Background = System.Windows.Media.Brushes.Transparent
			};
			stackPanel.Children.Add(border);
			stackPanel.Children.Add(element);
			stackPanel.MouseLeftButtonUp += delegate
			{
				Settings.Current.Character = id;
				Settings.Save();
				BuildChars();
				BuildEmotions();
			};
			CharGrid.Children.Add(stackPanel);
		}
	}

	private void BuildEmotions()
	{
		string character = Settings.Current.Character;
		CharacterDef characterDef = Characters.Find(character);
		EmotionChips.Children.Clear();
		if (characterDef == null)
		{
			EyesControl eyes = new EyesControl(18.0, 22.0);
			CharPreview.Content = eyes;
			System.Windows.Controls.Button button = Ui.Chip(this, "Радость", delegate
			{
				eyes.Happy();
			});
			button.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			EmotionChips.Children.Add(button);
			return;
		}
		CharacterControl preview = new CharacterControl(6.0)
		{
			Kind = character
		};
		CharPreview.Content = preview;
		(Emotion, string)[] emotions = Characters.Emotions;
		for (int i = 0; i < emotions.Length; i++)
		{
			(Emotion, string) tuple = emotions[i];
			Emotion item = tuple.Item1;
			string item2 = tuple.Item2;
			Emotion em = item;
			System.Windows.Controls.Button button2 = Ui.Chip(this, item2, delegate
			{
				preview.Emote(em, 2.5);
			});
			button2.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			EmotionChips.Children.Add(button2);
		}
		System.Windows.Controls.Button button3 = Ui.Chip(this, "Печатает", delegate
		{
			preview.Typing = !preview.Typing;
		});
		button3.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
		EmotionChips.Children.Add(button3);
	}

	public void OpenNav(string nav)
	{
		switch (nav)
		{
		case "voice":
			NavVoice.IsChecked = true;
			return;
		case "commands":
			NavVoice.IsChecked = true;
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				VoiceHelpHint.BringIntoView(new Rect(0.0, -50.0, 10.0, 480.0));
			}, DispatcherPriority.Loaded);
			return;
		case "mycommands":
			NavVoice.IsChecked = true;
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				_mineBox.BringIntoView();
			}, DispatcherPriority.Loaded);
			return;
		case "mic":
			ExpandMore("voice");
			NavVoice.IsChecked = true;
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				MicChips.BringIntoView();
			}, DispatcherPriority.Loaded);
			return;
		}
		string text = MapNav(nav ?? "island");
		if (text == "pro" && !Pro.Launched)
		{
			text = "island";
		}
		if (nav == "vpn" || nav == "city")
		{
			ExpandMore(text);
		}
		if (!OpenExtra(text))
		{
			OpenExtra("island");
		}
		if (nav == "vpn")
		{
			VpnBox.Tag = Loc.T("Не нашёл VPN сам. Впишите название, как в меню Пуск, например Happ");
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				VpnBox.BringIntoView();
				VpnBox.Focus();
			}, DispatcherPriority.Loaded);
		}
		else if (nav == "city")
		{
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				CityBox.BringIntoView();
				CityBox.Focus();
			}, DispatcherPriority.Loaded);
		}
	}

	private void BuildVoiceHelp()
	{
		(string, string)[] help = VoiceDo.Help;
		for (int i = 0; i < help.Length; i++)
		{
			(string, string) tuple = help[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			TextBlock textBlock = new TextBlock
			{
				Style = (Style)FindResource("T"),
				Text = Loc.T(item),
				FontSize = 13.0,
				FontWeight = FontWeights.SemiBold,
				Margin = new Thickness(0.0, 4.0, 0.0, 3.0)
			};
			textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
			VoiceHelpBox.Children.Add(textBlock);
			VoiceHelpBox.Children.Add(new TextBlock
			{
				Style = (Style)FindResource("TDim"),
				Text = item2,
				TextWrapping = TextWrapping.Wrap,
				LineHeight = 19.0,
				Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
			});
		}
	}

	private void Game_Click(object sender, RoutedEventArgs e)
	{
		Hub.Island.OpenGame();
	}

	private void BuildStandBy()
	{
		StandByChips.Children.Clear();
		Add(0, "Выключен");
		Add(5, "Через 5 мин");
		Add(10, "Через 10 мин");
		Add(20, "Через 20 мин");
		System.Windows.Controls.Button button = Ui.Chip(this, "Показать сейчас", delegate
		{
			Hub.Island.Collapse();
			Hub.Idle.Show();
		}, "AccentBrush");
		button.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
		StandByChips.Children.Add(button);
		void Add(int min, string text)
		{
			System.Windows.Controls.Button button2 = Ui.Chip(this, text, delegate
			{
				Settings.Current.StandByMinutes = min;
				Settings.Save();
				BuildStandBy();
			});
			button2.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			if (Settings.Current.StandByMinutes == min)
			{
				Chosen(button2);
			}
			StandByChips.Children.Add(button2);
		}
	}

	private void InitVoiceMore()
	{
		int num = PanelVoice.Children.IndexOf(MicChips);
		if (num < 1)
		{
			return;
		}
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(_turboBox);
		foreach (UIElement item in PanelVoice.Children.Cast<UIElement>().Skip(num - 1).Take(3)
			.ToList())
		{
			PanelVoice.Children.Remove(item);
			stackPanel.Children.Add(item);
		}
		More(PanelVoice, "voice", stackPanel);
		StyleMore(PanelVoice);
	}

	private void UpdateVoice()
	{
		bool modelReady = VoiceService.ModelReady;
		VoiceStatus.Text = (modelReady ? "Готово к работе · без интернета" : "Нужно один раз скачать распознавание речи");
		VoiceDownload.Visibility = (modelReady ? Visibility.Collapsed : Visibility.Visible);
		VoiceTryBtn.Visibility = ((!modelReady) ? Visibility.Collapsed : Visibility.Visible);
		BuildMics();
	}

	private void BuildMics()
	{
		MicChips.Children.Clear();
		List<(string, string)> list = VoiceService.Mics();
		string cur = Settings.Current.MicId ?? "";
		if (cur != "" && !list.Any<(string, string)>(((string Id, string Name) m) => m.Id == cur))
		{
			cur = "";
		}
		Add("", Loc.T("Как в Windows"));
		foreach (var (id2, text2) in list)
		{
			Add(id2, (text2.Length > 40) ? (text2.Substring(0, 40) + "…") : text2);
		}
		void Add(string id, string text)
		{
			System.Windows.Controls.Button button = Ui.Chip(this, text, delegate
			{
				Settings.Current.MicId = id;
				Settings.Save();
				BuildMics();
			});
			button.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			button.ToolTip = text;
			if (cur == id)
			{
				Chosen(button);
			}
			MicChips.Children.Add(button);
		}
	}

	private void InitWake()
	{
		PanelVoice.Children.Insert(PanelVoice.Children.IndexOf(DictateBox), _wakeBox);
		WakeWord.StatusChanged += delegate
		{
			if (_wakeState != null)
			{
				ShowWakeState();
			}
		};
	}

	private void ShowWakeState()
	{
		_wakeState.Text = Loc.T(WakeWord.Status);
		_wakeState.Visibility = ((!Settings.Current.WakeWord || !(WakeWord.Status != "")) ? Visibility.Collapsed : Visibility.Visible);
	}

	private void BuildWake()
	{
		StackPanel p = _wakeBox;
		p.Children.Clear();
		Settings s = Settings.Current;
		Section(p, "ОТЗЫВАЕТСЯ НА ИМЯ");
		if (!WakeWord.Ready)
		{
			StackPanel stackPanel = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal,
				Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
			};
			TextBlock status = new TextBlock
			{
				Style = (Style)FindResource("TDim"),
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(12.0, 0.0, 0.0, 0.0),
				TextWrapping = TextWrapping.Wrap,
				MaxWidth = 330.0
			};
			System.Windows.Controls.Button btn = null;
			btn = Ui.Chip(this, "Скачать и включить (60 МБ)", async delegate
			{
				if (Pro.Require("Отзывается на имя"))
				{
					btn.IsEnabled = false;
					bool num = await WakeWord.Download(new Progress<double>(delegate(double v)
					{
						status.Text = Math.Round(v * 100.0) + "%";
					}));
					btn.IsEnabled = true;
					if (!num)
					{
						status.Text = "Не получилось: " + VoiceService.LastDownloadError + ". Нажмите ещё раз, докачаю с того же места";
					}
					else
					{
						Settings.Current.WakeWord = true;
						Settings.Save();
						BuildWake();
						Cardify(p);
					}
				}
			}, "AccentBrush");
			stackPanel.Children.Add(btn);
			stackPanel.Children.Add(status);
			p.Children.Add(stackPanel);
		}
		else
		{
			Switch(p, "Отзываться на имя", s.WakeWord, delegate(bool v)
			{
				s.WakeWord = v;
			});
			WrapPanel wrapPanel = new WrapPanel
			{
				Margin = new Thickness(0.0, 0.0, 0.0, 4.0)
			};
			(string, string, string, bool)[] names = WakeEngine.Names;
			for (int j = 0; j < names.Length; j++)
			{
				(string Id, string Title, string Main, bool Ey) i = names[j];
				System.Windows.Controls.Button button = Ui.Chip(this, i.Title, delegate
				{
					Settings.Current.WakeName = i.Id;
					Settings.Save();
					BuildWake();
					Cardify(p);
				});
				button.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
				if (s.WakeName == i.Id)
				{
					Chosen(button);
				}
				wrapPanel.Children.Add(button);
			}
			p.Children.Add(wrapPanel);
			_wakeState = new TextBlock
			{
				Style = (Style)FindResource("TDim"),
				Margin = new Thickness(2.0, 0.0, 0.0, 8.0),
				TextWrapping = TextWrapping.Wrap
			};
			p.Children.Add(_wakeState);
			ShowWakeState();
		}
		Hint(p, "Скажите «Винда, сделай потише» или «Винда, включи музыку», клавиши нажимать не надо. Лучше всего слышит, когда вы сидите за компьютером. Микрофон при этом включён всё время, и Windows покажет его значок. Звук разбирается на вашем компьютере и никуда не отправляется.");
	}

	private void BuildDictate()
	{
		BuildDictate(DictateBox);
	}

	private void BuildDictate(StackPanel p, bool title = true)
	{
		p.Children.Clear();
		Settings s = Settings.Current;
		StackPanel main = p;
		if (p == DictateBox)
		{
			p = _turboBox;
			p.Children.Clear();
		}
		if (title)
		{
			Section(main, "ДИКТОВКА");
		}
		Switch(main, "Зажать Ctrl + Win и говорить", s.DictateCtrlWin, delegate(bool v)
		{
			s.DictateCtrlWin = v;
		});
		Hint(main, "Зажмите Ctrl и Win (обе слева внизу), говорите, отпустите: текст сам напечатается там, где курсор, в любой программе. Ещё можно " + Hotkeys.Text("dictate") + ", это сочетание меняется в «Система › Ещё › Горячие клавиши».");
		if (p != main)
		{
			MoreHead(p, "Точное распознавание");
		}
		StackPanel stackPanel = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal,
			Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
		};
		if (VoiceService.TurboReady)
		{
			p.Children.Add(new TextBlock
			{
				Text = "Точное распознавание включено: диктовка разбирает речь лучше.",
				Style = (Style)FindResource("TDim"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(2.0, 0.0, 0.0, 12.0)
			});
			return;
		}
		TextBlock status = new TextBlock
		{
			Style = (Style)FindResource("TDim"),
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(12.0, 0.0, 0.0, 0.0),
			TextWrapping = TextWrapping.Wrap,
			MaxWidth = 330.0
		};
		System.Windows.Controls.Button btn = null;
		btn = Ui.Chip(this, "Скачать точное распознавание (550 МБ)", async delegate
		{
			if (Pro.Require("Диктовка"))
			{
				btn.IsEnabled = false;
				bool flag = await VoiceService.DownloadTurbo(new Progress<double>(delegate(double v)
				{
					status.Text = Math.Round(v * 100.0) + "%";
				}));
				status.Text = (flag ? "Готово!" : ("Не получилось: " + VoiceService.LastDownloadError + ". Нажмите ещё раз, докачаю с того же места"));
				btn.IsEnabled = true;
				if (flag)
				{
					BuildDictate(main, title);
					if (title)
					{
						Cardify(main);
					}
				}
			}
		}, "AccentBrush");
		stackPanel.Children.Add(btn);
		stackPanel.Children.Add(status);
		p.Children.Add(stackPanel);
		Hint(p, "Если диктовка путает слова, скачайте модель поточнее. Она работает тоже без интернета, текст появляется на секунду-две позже.");
	}

	private async void VoiceDownload_Click(object sender, RoutedEventArgs e)
	{
		if (Pro.Require("Голосовые команды"))
		{
			VoiceDownloadBtn.IsEnabled = false;
			bool flag = await VoiceService.DownloadModel(new Progress<double>(delegate(double v)
			{
				VoiceProgress.Text = Math.Round(v * 100.0) + "%";
			}));
			VoiceProgress.Text = (flag ? "Готово!" : ("Не получилось: " + VoiceService.LastDownloadError + ". Нажмите ещё раз, докачаю с того же места"));
			VoiceProgress.TextWrapping = TextWrapping.Wrap;
			if (flag && ScreenRecorder.WhisperFfmpeg() == null)
			{
				VoiceService.PrepareModule();
			}
			VoiceDownloadBtn.IsEnabled = true;
			UpdateVoice();
		}
	}

	private void VoiceTry_Click(object sender, RoutedEventArgs e)
	{
		Hub.Island.Collapse();
		Hub.Voice.Begin(holdKey: false);
	}

	private void BuildGames()
	{
		GameChips.Children.Clear();
		string mode = Pro.GameMode;
		Add("fps", "Показывать FPS и нагрузку");
		Add("corner", "Маленькая плашка сбоку");
		Add("hide", "Прятать остров");
		bool isAdmin = GameMonitor.IsAdmin;
		GameHint.Text = ((!(mode == "corner")) ? ((mode == "hide") ? "В полноэкранных играх остров спрячется." : (isAdmin ? "FPS включён: программа запущена от имени администратора. Перетаскивание файлов на остров в этом режиме не работает — так устроена защита Windows." : "Нагрузка процессора и видеокарты видна всегда. Чтобы видеть FPS, Windows требует запуск от имени администратора.")) : (isAdmin ? "Остров в игре прячется и не закрывает таймер и счёт сверху, а FPS, нагрузку и пинг показывает маленькая плашка." : "Остров в игре прячется и не закрывает таймер и счёт сверху, а нагрузку и пинг показывает маленькая плашка. Чтобы видеть в ней FPS, Windows требует запуск от имени администратора."));
		BuildHud(mode == "corner");
		GameFullHint.Visibility = ((mode == "hide") ? Visibility.Collapsed : Visibility.Visible);
		FpsAdminBtn.Visibility = ((isAdmin || !(mode != "hide")) ? Visibility.Collapsed : Visibility.Visible);
		void Add(string id, string text)
		{
			bool paid = id != "hide";
			System.Windows.Controls.Button button = Ui.Chip(this, text, delegate
			{
				if ((!paid || Pro.Require("FPS и нагрузка в играх")) && (Pro.Has || !(Pro.GameMode == id)))
				{
					Settings.Current.GameMode = id;
					Settings.Save();
					BuildGames();
				}
			});
			button.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			if (paid && !Pro.Has)
			{
				button.Opacity = 0.45;
			}
			if (mode == id)
			{
				Chosen(button);
			}
			GameChips.Children.Add(button);
		}
	}

	private void BuildHud(bool show)
	{
		HudBox.Children.Clear();
		HudBox.Visibility = ((!show) ? Visibility.Collapsed : Visibility.Visible);
		GameHud.EditChanged -= HudChanged;
		if (!show)
		{
			GameHud.EndEdit();
			return;
		}
		GameHud.EditChanged += HudChanged;
		Settings s = Settings.Current;
		WrapPanel w2 = Row("Где стоит плашка");
		bool flag = string.IsNullOrEmpty(s.HudCorner) && s.HudX >= 0.0;
		(string, string)[] array = new(string, string)[6]
		{
			("l", "Слева"),
			("tl", "Слева сверху"),
			("bl", "Слева снизу"),
			("r", "Справа"),
			("tr", "Справа сверху"),
			("br", "Справа снизу")
		};
		for (int j = 0; j < array.Length; j++)
		{
			var (id, text2) = array[j];
			Add(w2, text2, s.HudCorner == id || (id == "l" && !flag && string.IsNullOrEmpty(s.HudCorner)), delegate
			{
				s.HudCorner = id;
				Settings.Save();
				GameHud.Edit(GameHud.Editing ? 60 : 6);
			});
		}
		Add(w2, GameHud.Editing ? "Готово" : "Подвинуть мышкой", GameHud.Editing || flag, delegate
		{
			if (GameHud.Editing)
			{
				GameHud.EndEdit();
			}
			else
			{
				GameHud.Edit();
			}
		});
		WrapPanel w3 = Row("Размер плашки");
		(double, string)[] array2 = new(double, string)[4]
		{
			(0.8, "Мелкая"),
			(1.0, "Обычная"),
			(1.4, "Крупная"),
			(1.9, "Огромная")
		};
		for (int j = 0; j < array2.Length; j++)
		{
			var (i, text3) = array2[j];
			Add(w3, text3, Math.Abs(s.HudScale - i) < 0.05, delegate
			{
				s.HudScale = i;
				Settings.Save();
				GameHud.Edit(GameHud.Editing ? 60 : 6);
			});
		}
		Row("Во время матча мышка занята прицелом, поэтому двигайте плашку здесь или в меню игры с зажатым Ctrl. Колёсико над плашкой меняет размер.");
		void Add(WrapPanel w, string text, bool on, Action act)
		{
			System.Windows.Controls.Button button = Ui.Chip(this, text, delegate
			{
				act();
			});
			button.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			if (on)
			{
				Chosen(button);
			}
			w.Children.Add(button);
		}
		WrapPanel Row(string title)
		{
			TextBlock textBlock = new TextBlock
			{
				Text = title,
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(2.0, 6.0, 0.0, 6.0)
			};
			textBlock.SetResourceReference(FrameworkElement.StyleProperty, "TFaint");
			HudBox.Children.Add(textBlock);
			WrapPanel wrapPanel = new WrapPanel();
			HudBox.Children.Add(wrapPanel);
			return wrapPanel;
		}
	}

	private void HudChanged()
	{
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			if (base.IsLoaded)
			{
				BuildHud(Pro.GameMode == "corner");
			}
		});
	}

	private void FpsAdmin_Click(object sender, RoutedEventArgs e)
	{
		GameMonitor.RestartAsAdmin();
	}

	private void VpnPick_Click(object sender, RoutedEventArgs e)
	{
		Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog
		{
			Filter = Loc.T("Программы") + "|*.exe;*.lnk",
			Title = Loc.T("Программа VPN")
		};
		if (openFileDialog.ShowDialog().GetValueOrDefault())
		{
			VpnBox.Text = openFileDialog.FileName;
			VpnSave_Click(sender, e);
		}
	}

	private void VpnSave_Click(object sender, RoutedEventArgs e)
	{
		Settings.Current.VpnApp = VpnBox.Text.Trim();
		Settings.Save();
		AppEntry appEntry = SystemControl.VpnApp();
		VpnBox.Text = Settings.Current.VpnApp;
		Hub.Island.ShowActivity("\ue705", "#30D158", (appEntry != null) ? ("VPN: " + appEntry.Name) : "Приложение не найдено", (appEntry != null) ? "Готово, плитка VPN откроет его" : "Проверьте название, как в меню Пуск", null, 2.5);
	}

	private void BuildMuted()
	{
		MutedApps.Children.Clear();
		List<string> list = (from a in (Hub.Notifications?.SeenApps ?? new HashSet<string>()).Union<string>(Settings.Current.MutedApps, StringComparer.OrdinalIgnoreCase)
			orderby a
			select a).ToList();
		MutedHint.Visibility = ((list.Count != 0) ? Visibility.Collapsed : Visibility.Visible);
		foreach (string item in list)
		{
			bool muted = Settings.Current.MutedApps.Contains<string>(item, StringComparer.OrdinalIgnoreCase);
			string name = item;
			System.Windows.Controls.Button button = Ui.Chip(this, (muted ? "\ud83d\udd15 " : "\ud83d\udd14 ") + item, delegate
			{
				if (muted)
				{
					Settings.Current.MutedApps.RemoveAll((string x) => string.Equals(x, name, StringComparison.OrdinalIgnoreCase));
				}
				else
				{
					Settings.Current.MutedApps.Add(name);
				}
				Settings.Save();
				BuildMuted();
			}, muted ? "FgFaintBrush" : "FgBrush");
			button.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			MutedApps.Children.Add(button);
		}
	}

	private void BuildGlows()
	{
		Glows.Children.Clear();
		GlowDef[] glows = ThemeManager.Glows;
		foreach (GlowDef glowDef in glows)
		{
			bool flag = glowDef.Id == Settings.Current.Glow;
			StackPanel stackPanel = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal
			};
			Border border = new Border
			{
				Width = 12.0,
				Height = 12.0,
				CornerRadius = new CornerRadius(6.0),
				Margin = new Thickness(0.0, 0.0, 7.0, 0.0)
			};
			if (glowDef.Colors.Length == 0)
			{
				border.BorderThickness = new Thickness(1.5);
				border.SetResourceReference(Border.BorderBrushProperty, "FgFaintBrush");
			}
			else
			{
				LinearGradientBrush linearGradientBrush = new LinearGradientBrush
				{
					StartPoint = new System.Windows.Point(0.0, 0.0),
					EndPoint = new System.Windows.Point(1.0, 1.0)
				};
				for (int j = 0; j < glowDef.Colors.Length - 1; j++)
				{
					linearGradientBrush.GradientStops.Add(new GradientStop(ThemeManager.C(glowDef.Colors[j]), (double)j / (double)(glowDef.Colors.Length - 2)));
				}
				border.Background = linearGradientBrush;
			}
			stackPanel.Children.Add(border);
			stackPanel.Children.Add(new TextBlock
			{
				Text = glowDef.Name
			});
			System.Windows.Controls.Button button = new System.Windows.Controls.Button
			{
				Style = (Style)FindResource("Chip"),
				Content = stackPanel
			};
			button.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "FgBrush");
			if (flag)
			{
				Chosen(button);
			}
			string id = glowDef.Id;
			button.Click += delegate
			{
				Settings.Current.Glow = id;
				Settings.Save();
				BuildGlows();
			};
			Glows.Children.Add(button);
		}
	}

	private void BuildMaterials()
	{
		Materials.Children.Clear();
		(bool, string)[] array = new(bool, string)[2]
		{
			(false, "Обычный"),
			(true, Pro.Has ? "Жидкое стекло" : (Loc.T("Жидкое стекло") + " · Pro"))
		};
		for (int i = 0; i < array.Length; i++)
		{
			(bool, string) tuple = array[i];
			bool item = tuple.Item1;
			string item2 = tuple.Item2;
			bool on = item;
			System.Windows.Controls.Button button = Ui.Chip(this, item2, delegate
			{
				if ((!on || Pro.Require("Жидкое стекло")) && Pro.Has && Settings.Current.LiquidGlass != on)
				{
					Settings.Current.LiquidGlass = on;
					Settings.Save();
					BuildMaterials();
				}
			});
			button.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			if (Pro.LiquidGlass == item)
			{
				Chosen(button);
			}
			Materials.Children.Add(button);
		}
	}

	private void Style_Checked(object sender, RoutedEventArgs e)
	{
		if (!_loading)
		{
			Settings.Current.EdgeStyle = StyleEdge.IsChecked.GetValueOrDefault();
			Settings.Save();
		}
	}

	private void SyncStyleCards()
	{
		bool loading = _loading;
		_loading = true;
		StyleEdge.IsChecked = Settings.Current.EdgeStyle;
		StyleFloat.IsChecked = !Settings.Current.EdgeStyle;
		_loading = loading;
	}

	private void Scale_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
	{
		if (ScaleText != null)
		{
			ScaleText.Text = Math.Round(ScaleSlider.Value) + "%";
		}
	}

	private void Scale_MouseUp(object sender, MouseButtonEventArgs e)
	{
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			if (!_loading)
			{
				double num = Math.Round(ScaleSlider.Value) / 100.0;
				if (!(Math.Abs(num - Settings.Current.Scale) < 0.001))
				{
					Settings.Current.Scale = num;
					Settings.Save();
				}
			}
		}, DispatcherPriority.Background);
	}

	private void Toggle_Click(object sender, RoutedEventArgs e)
	{
		if (!_loading)
		{
			Settings current = Settings.Current;
			bool flag = (sender as System.Windows.Controls.CheckBox)?.IsChecked.GetValueOrDefault() ?? false;
			if (sender == CbHover)
			{
				current.ExpandOnHover = flag;
			}
			else if (sender == CbLauncher)
			{
				current.LauncherHotkey = flag;
			}
			else if (sender == CbAppNotes)
			{
				current.AppNotifications = flag;
			}
			else if (sender == CbVolume)
			{
				current.VolumeOsd = flag;
			}
			else if (sender == CbDevice)
			{
				current.DeviceNotify = flag;
			}
			else if (sender == CbVoice)
			{
				current.VoiceEnabled = flag;
			}
			else if (sender == CbCalls)
			{
				current.CallIsland = flag;
				Hub.Island?.RefreshMini();
			}
			else if (sender == CbPauseCall)
			{
				current.PauseOnCall = flag;
			}
			Settings.Save();
		}
	}

	private void BuildHidden()
	{
		HiddenApps.Children.Clear();
		foreach (string item in Settings.Current.HiddenApps.ToList())
		{
			StackPanel stackPanel = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal
			};
			stackPanel.Children.Add(new TextBlock
			{
				Text = item
			});
			TextBlock element = new TextBlock
			{
				Text = "\ue711",
				FontFamily = (System.Windows.Media.FontFamily)FindResource("IconFont"),
				FontSize = 9.0,
				Margin = new Thickness(8.0, 1.0, 0.0, 0.0),
				VerticalAlignment = VerticalAlignment.Center
			};
			stackPanel.Children.Add(element);
			System.Windows.Controls.Button button = new System.Windows.Controls.Button
			{
				Style = (Style)FindResource("Chip"),
				Content = stackPanel,
				ToolTip = "Убрать"
			};
			button.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "FgBrush");
			string name = item;
			button.Click += delegate
			{
				Settings.Current.HiddenApps.Remove(name);
				Settings.Save();
				BuildHidden();
			};
			HiddenApps.Children.Add(button);
		}
	}

	private void BuildRunning()
	{
		Running.Children.Clear();
		try
		{
			foreach (string item in (from n in (from p in Process.GetProcesses().Where(delegate(Process p)
					{
						try
						{
							return p.MainWindowHandle != IntPtr.Zero && !string.IsNullOrEmpty(p.MainWindowTitle);
						}
						catch
						{
							return false;
						}
					})
					select p.ProcessName into n
					where !n.Equals("VisualWinda", StringComparison.OrdinalIgnoreCase) && !n.Equals("explorer", StringComparison.OrdinalIgnoreCase) && !n.Equals("TextInputHost", StringComparison.OrdinalIgnoreCase)
					select n).Distinct<string>(StringComparer.OrdinalIgnoreCase)
				where !Settings.Current.HiddenApps.Contains<string>(n, StringComparer.OrdinalIgnoreCase)
				orderby n
				select n).Take(14))
			{
				System.Windows.Controls.Button button = new System.Windows.Controls.Button
				{
					Style = (Style)FindResource("Chip"),
					Content = "+ " + item
				};
				button.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "FgDimBrush");
				string name = item;
				button.Click += delegate
				{
					AddHidden(name);
				};
				Running.Children.Add(button);
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private void AddHidden(string name)
	{
		name = (name ?? "").Trim();
		if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
		{
			string text = name;
			name = text.Substring(0, text.Length - 4);
		}
		if (name.Length != 0 && !Settings.Current.HiddenApps.Contains<string>(name, StringComparer.OrdinalIgnoreCase))
		{
			Settings.Current.HiddenApps.Add(name);
			Settings.Save();
			BuildHidden();
			BuildRunning();
		}
	}

	private void HideAdd_Click(object sender, RoutedEventArgs e)
	{
		AddHidden(HideBox.Text);
		HideBox.Text = "";
	}

	private void HideBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
	{
		if (e.Key == Key.Return)
		{
			HideAdd_Click(sender, e);
		}
	}

	private void CitySave_Click(object sender, RoutedEventArgs e)
	{
		Settings.Current.City = CityBox.Text.Trim();
		Settings.Save();
		Hub.Weather.RefreshAsync();
		Hub.Island.ShowActivity("\ue81d", "#0A84FF", "Город сохранён", string.IsNullOrEmpty(Settings.Current.City) ? "Определю автоматически" : Settings.Current.City, null, 2.0);
	}

	private void BugReport_Click(object sender, RoutedEventArgs e)
	{
		BugReport.Send();
	}

	private void Telegram_Click(object sender, RoutedEventArgs e)
	{
		App.OpenTelegram();
	}

	private void Privacy_Click(object sender, RoutedEventArgs e)
	{
		LawLinks.Open("privacy");
	}

	private void RefreshUpdate()
	{
		if (_extraId == "system" && PanelExtra.Visibility == Visibility.Visible)
		{
			RebuildExtra();
		}
	}

	private void OpenFolder_Click(object sender, RoutedEventArgs e)
	{
		Directory.CreateDirectory(Settings.Dir);
		ScreenTools.Open(Settings.Dir);
	}

	private void Reset_Click(object sender, RoutedEventArgs e)
	{
		if (sender is System.Windows.Controls.Button button && button == ResetBtn && !_aboutResetArmed)
		{
			_aboutResetArmed = true;
			_resetAt = Environment.TickCount64;
			button.Content = Loc.T("Точно сбросить? Нажмите ещё раз");
		}
		else if (sender != ResetBtn || Environment.TickCount64 - _resetAt >= 800)
		{
			_aboutResetArmed = false;
			ResetBtn.Content = Loc.T("Сбросить настройки");
			Settings current = Settings.Current;
			if (current.WallMode != "off")
			{
				Wallpapers.Restore();
			}
			if (current.TbColor != "windows")
			{
				TaskbarLook.ApplyColor("windows");
			}
			if (current.SoftBrightness < 100)
			{
				MonitorBrightness.Set(100);
			}
			Settings.Reset();
			KeysLayout.Notify();
			ThemeManager.Apply();
			Autostart.Apply(Settings.Current.Autostart, byUser: true);
			Load();
			StackPanel[] array = new StackPanel[3] { _wakeBox, _mineBox, DictateBox };
			foreach (StackPanel p in array)
			{
				Cardify(p);
			}
			ApplyMineLock();
			RebuildExtra();
			if (sender == ResetBtn)
			{
				ResetDone();
			}
		}
	}

	private static void ResetDone()
	{
		Hub.Island.ShowActivity("\ue777", "#0A84FF", "Настройки сброшены", "Заметки, полка, виджеты и вход в «Сообщество» на месте", null, 2.5, force: true);
	}

	private void Quit_Click(object sender, RoutedEventArgs e)
	{
		((App)System.Windows.Application.Current).Quit();
	}

	static SettingsPage()
	{
		Dictionary<string, string[]> dictionary = new Dictionary<string, string[]>();
		dictionary["перенести"] = new string[1] { "конфиг" };
		dictionary["бэкап"] = new string[1] { "конфиг" };
		dictionary["поделиться"] = new string[1] { "конфиг" };
		dictionary["автозагрузка"] = new string[1] { "запускать вместе с windows" };
		dictionary["автозапуск"] = new string[1] { "запускать вместе с windows" };
		dictionary["обнова"] = new string[2] { "обновления", "версия" };
		dictionary["апдейт"] = new string[2] { "обновления", "версия" };
		dictionary["запуск"] = new string[1] { "запускать вместе с windows" };
		dictionary["пинг"] = new string[2] { "интернет", "лагает" };
		dictionary["лаг"] = new string[2] { "интернет", "пинг" };
		dictionary["лагает"] = new string[2] { "интернет", "пинг" };
		dictionary["интернет"] = new string[3] { "пинг", "vpn", "сеть" };
		dictionary["сеть"] = new string[2] { "интернет", "пинг" };
		dictionary["wifi"] = new string[2] { "интернет", "пинг" };
		dictionary["вайфай"] = new string[2] { "интернет", "пинг" };
		dictionary["впн"] = new string[1] { "vpn" };
		dictionary["микрофон"] = new string[3] { "микрофон", "голос", "диктовка" };
		dictionary["говорить"] = new string[2] { "диктовка", "голос" };
		dictionary["надиктовать"] = new string[1] { "диктовка" };
		dictionary["голосовой"] = new string[2] { "голос", "диктовка" };
		dictionary["речь"] = new string[3] { "диктовка", "голос", "распознавание" };
		dictionary["обои"] = new string[1] { "обои" };
		dictionary["фон"] = new string[2] { "обои", "фон виджетов" };
		dictionary["виджет"] = new string[1] { "фон виджетов" };
		dictionary["виджеты"] = new string[1] { "фон виджетов" };
		dictionary["wallpaper"] = new string[1] { "обои" };
		dictionary["картинка"] = new string[1] { "обои" };
		dictionary["таскбар"] = new string[1] { "панель задач" };
		dictionary["пуск"] = new string[1] { "панель задач" };
		dictionary["тема"] = new string[4] { "тема", "светлая", "тёмная", "день и ночь" };
		dictionary["темная"] = new string[3] { "тёмная", "тема", "день и ночь" };
		dictionary["светлая"] = new string[2] { "тема", "день и ночь" };
		dictionary["цвет"] = new string[3] { "цвет острова", "тема", "переливание" };
		dictionary["прозрачный"] = new string[2] { "прозрачность", "жидкое стекло" };
		dictionary["стекло"] = new string[2] { "жидкое стекло", "материал острова" };
		dictionary["блик"] = new string[1] { "жидкое стекло" };
		dictionary["материал"] = new string[1] { "материал острова" };
		dictionary["размер"] = new string[1] { "размер острова" };
		dictionary["масштаб"] = new string[1] { "размер острова" };
		dictionary["больше"] = new string[1] { "размер острова" };
		dictionary["меньше"] = new string[1] { "размер острова" };
		dictionary["раскладка"] = new string[2] { "раскладка", "ghbdtn" };
		dictionary["язык"] = new string[3] { "язык", "language", "раскладка" };
		dictionary["английский"] = new string[3] { "язык", "раскладка", "перевод" };
		dictionary["украинский"] = new string[3] { "язык", "language", "перевод" };
		dictionary["мова"] = new string[2] { "язык", "language" };
		dictionary["українська"] = new string[2] { "язык", "language" };
		dictionary["переводчик"] = new string[1] { "перевод" };
		dictionary["перевести"] = new string[1] { "перевод" };
		dictionary["громкость"] = new string[2] { "громкость", "звук" };
		dictionary["звук"] = new string[2] { "громкость", "звук" };
		dictionary["музыка"] = new string[3] { "музыка", "трек", "плеер" };
		dictionary["песня"] = new string[3] { "музыка", "трек", "текст песни" };
		dictionary["трек"] = new string[2] { "музыка", "трек" };
		dictionary["плеер"] = new string[2] { "музыка", "плеер" };
		dictionary["спотифай"] = new string[1] { "музыка" };
		dictionary["кот"] = new string[2] { "питомец", "персонаж" };
		dictionary["кошка"] = new string[2] { "питомец", "персонаж" };
		dictionary["собака"] = new string[2] { "питомец", "персонаж" };
		dictionary["животное"] = new string[1] { "питомец" };
		dictionary["лапки"] = new string[2] { "питомец", "лапками" };
		dictionary["глазки"] = new string[1] { "персонаж" };
		dictionary["маскот"] = new string[1] { "персонаж" };
		dictionary["спать"] = new string[3] { "не спать", "уснуть", "ожидания" };
		dictionary["сон"] = new string[3] { "не спать", "уснуть", "ожидания" };
		dictionary["уснуть"] = new string[1] { "не спать" };
		dictionary["заставка"] = new string[1] { "режим ожидания" };
		dictionary["друзья"] = new string[2] { "сообщество", "друга" };
		dictionary["друг"] = new string[2] { "сообщество", "друга" };
		dictionary["чат"] = new string[1] { "сообщество" };
		dictionary["сообщения"] = new string[1] { "сообщество" };
		dictionary["позвать"] = new string[1] { "сообщество" };
		dictionary["скрин"] = new string[1] { "скриншот" };
		dictionary["скриншот"] = new string[2] { "скриншот", "область" };
		dictionary["снимок"] = new string[1] { "скриншот" };
		dictionary["запись"] = new string[2] { "запись экрана", "запись" };
		dictionary["видео"] = new string[2] { "запись экрана", "видео" };
		dictionary["клавиши"] = new string[2] { "горячие клавиши", "сочетание" };
		dictionary["сочетания"] = new string[1] { "горячие клавиши" };
		dictionary["хоткеи"] = new string[1] { "горячие клавиши" };
		dictionary["кнопки"] = new string[1] { "горячие клавиши" };
		dictionary["бинды"] = new string[1] { "горячие клавиши" };
		dictionary["уведомления"] = new string[2] { "сообщения", "уведомления" };
		dictionary["сообщения"] = new string[2] { "сообщения", "не показывать сообщения" };
		dictionary["телеграм"] = new string[2] { "telegram", "сообщения" };
		dictionary["дискорд"] = new string[2] { "discord", "звонки" };
		dictionary["звонок"] = new string[2] { "звонки", "звонок" };
		dictionary["игра"] = new string[3] { "игры", "игре", "fps" };
		dictionary["игры"] = new string[3] { "игры", "игре", "fps" };
		dictionary["фпс"] = new string[1] { "fps" };
		dictionary["кадры"] = new string[2] { "fps", "частота кадров" };
		dictionary["wasd"] = new string[1] { "wasd" };
		dictionary["ночь"] = new string[2] { "день и ночь", "тёплый экран" };
		dictionary["глаза"] = new string[2] { "тёплый экран", "день и ночь" };
		dictionary["теплый"] = new string[1] { "тёплый экран" };
		dictionary["закат"] = new string[1] { "день и ночь" };
		dictionary["погода"] = new string[2] { "погода", "город" };
		dictionary["город"] = new string[1] { "город для погоды" };
		dictionary["обновление"] = new string[2] { "обновления", "версия" };
		dictionary["версия"] = new string[1] { "версия" };
		dictionary["монитор"] = new string[2] { "монитор", "место на экране" };
		dictionary["мониторы"] = new string[2] { "других мониторах", "место на экране" };
		dictionary["мониторах"] = new string[2] { "других мониторах", "место на экране" };
		dictionary["копия"] = new string[1] { "других мониторах" };
		dictionary["второй"] = new string[2] { "других мониторах", "монитор" };
		dictionary["экран"] = new string[3] { "место на экране", "монитор", "полноэкранный" };
		dictionary["передвинуть"] = new string[2] { "место на экране", "закрепить" };
		dictionary["двигать"] = new string[2] { "место на экране", "закрепить" };
		dictionary["мышь"] = new string[2] { "курсор", "мышь" };
		dictionary["курсор"] = new string[2] { "курсор", "мышке" };
		dictionary["притягивается"] = new string[1] { "мышке" };
		dictionary["шрифт"] = new string[1] { "надписей" };
		dictionary["шрифта"] = new string[1] { "надписей" };
		dictionary["шрифтов"] = new string[1] { "надписей" };
		dictionary["перекрывает"] = new string[1] { "поверх" };
		dictionary["закрывает"] = new string[1] { "поверх" };
		dictionary["магнит"] = new string[1] { "мышке" };
		dictionary["pull"] = new string[1] { "мышке" };
		dictionary["статистика"] = new string[3] { "статистика", "итоги недели", "время за компьютером" };
		dictionary["итоги"] = new string[1] { "итоги недели" };
		dictionary["клики"] = new string[2] { "статистика", "итоги недели" };
		dictionary["нажатия"] = new string[2] { "статистика", "итоги недели" };
		dictionary["скорость"] = new string[2] { "статистика", "время за компьютером" };
		dictionary["печать"] = new string[2] { "статистика", "диктовка" };
		dictionary["вставка"] = new string[1] { "вставка без оформления" };
		dictionary["вставить"] = new string[1] { "вставка без оформления" };
		dictionary["копировать"] = new string[2] { "копирование", "вставка" };
		dictionary["буфер"] = new string[2] { "копирование", "вставка" };
		dictionary["батарея"] = new string[2] { "батарея", "заряд" };
		dictionary["зарядка"] = new string[2] { "батарея", "заряд" };
		dictionary["наушники"] = new string[3] { "наушники", "заряд", "подключение наушников" };
		dictionary["телефон"] = new string[2] { "телефон", "пульт" };
		dictionary["пульт"] = new string[2] { "пульт", "телефон" };
		dictionary["удаленно"] = new string[1] { "пульт" };
		dictionary["удалённо"] = new string[1] { "пульт" };
		dictionary["дистанционно"] = new string[1] { "пульт" };
		dictionary["праздник"] = new string[2] { "праздники", "новый год" };
		dictionary["снег"] = new string[2] { "снег", "сколько снега" };
		dictionary["гирлянда"] = new string[1] { "гирлянда" };
		dictionary["снеговик"] = new string[1] { "снеговиков" };
		dictionary["новый"] = new string[1] { "новый год" };
		dictionary["спрятать"] = new string[1] { "прятать" };
		dictionary["скрыть"] = new string[1] { "прятать" };
		dictionary["прятать"] = new string[1] { "прятать" };
		dictionary["тормозит"] = new string[2] { "производительность", "экономия" };
		dictionary["лагает комп"] = new string[1] { "производительность" };
		dictionary["слабый"] = new string[2] { "производительность", "экономия" };
		dictionary["нагрузка"] = new string[2] { "производительность", "fps" };
		dictionary["сброс"] = new string[2] { "сброс", "сбросить" };
		dictionary["удалить"] = new string[2] { "сброс", "удалить" };
		dictionary["пилюля"] = new string[1] { "свёрнутый остров" };
		dictionary["свернутый"] = new string[1] { "свёрнутый остров" };
		dictionary["часы"] = new string[2] { "часы", "секунды" };
		dictionary["секунды"] = new string[1] { "секунды" };
		Syn = dictionary;
		Stop = new HashSet<string>
		{
			"в", "и", "і", "й", "та", "з", "із", "що", "на", "по",
			"для", "с", "со", "к", "о", "об", "а", "у", "из", "от",
			"до", "как", "где", "что", "мне", "мой", "моя", "это", "the", "a",
			"to", "of", "in", "on", "my", "how", "i", "them", "mode"
		};
		Verbs = new string[25]
		{
			"включ", "выключ", "отключ", "убра", "убер", "постав", "измен", "поменя", "смени", "сделат",
			"настро", "показ", "найти", "хочу", "можно", "turn", "off", "enable", "disable", "change",
			"set", "remove", "show", "hide", "mute"
		};
		En = "qwertyuiop[]asdfghjkl;'zxcvbnm,.`";
		Ru = "йцукенгшщзхъфывапролджэячсмитьбюё";
	}

}
