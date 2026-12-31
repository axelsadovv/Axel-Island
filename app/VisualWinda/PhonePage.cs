using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VisualWinda;

public sealed class PhonePage : UserControl, IIslandPage
{
	private readonly PhoneShare _share = new PhoneShare();

	private readonly PhoneRelay _relay = new PhoneRelay();

	private int _gen;

	private bool _phoneOpened;

	private const string HintWeb = "Работает и с VPN, и с мобильным интернетом. Файл зашифрован, через 15 минут ссылка перестанет работать.";

	private readonly Image _qr = new Image
	{
		Width = 188.0,
		Height = 188.0
	};

	private readonly TextBlock _name;

	private readonly TextBlock _size;

	private readonly TextBlock _status;

	private readonly TextBlock _hint;

	private readonly TextBlock _sub;

	private readonly Border _dot;

	private readonly Border _barHost;

	private readonly Border _bar;

	private string _url;

	private string _local;

	public string Url => _url;

	public string Title => "На телефон";

	public Size PageSize => new Size(640.0, 300.0);

	private static Style S(FrameworkElement o, string k)
	{
		return (Style)o.FindResource(k);
	}

	public PhonePage()
	{
		RenderOptions.SetBitmapScalingMode(_qr, BitmapScalingMode.NearestNeighbor);
		Grid grid = new Grid
		{
			Margin = new Thickness(18.0, 0.0, 18.0, 18.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.Children.Add(new Border
		{
			Background = Brushes.White,
			CornerRadius = new CornerRadius(18.0),
			Padding = new Thickness(10.0),
			Child = _qr,
			VerticalAlignment = VerticalAlignment.Top
		});
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(20.0, 2.0, 0.0, 0.0)
		};
		Grid.SetColumn(stackPanel, 1);
		stackPanel.Children.Add(new TextBlock
		{
			Text = "Наведите камеру телефона",
			Style = S(this, "T"),
			FontSize = 16.0,
			FontWeight = FontWeights.SemiBold
		});
		UIElementCollection children = stackPanel.Children;
		TextBlock obj = new TextBlock
		{
			Text = "Без приложений: откроется в браузере телефона",
			Style = S(this, "TDim"),
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 4.0, 0.0, 12.0)
		};
		TextBlock element = obj;
		_sub = obj;
		children.Add(element);
		Border border = new Border
		{
			Style = S(this, "Card"),
			Padding = new Thickness(12.0, 9.0, 12.0, 9.0),
			CornerRadius = new CornerRadius(12.0)
		};
		StackPanel stackPanel2 = new StackPanel();
		_name = new TextBlock
		{
			Style = S(this, "T"),
			FontWeight = FontWeights.Medium
		};
		_size = new TextBlock
		{
			Style = S(this, "TFaint")
		};
		stackPanel2.Children.Add(_name);
		stackPanel2.Children.Add(_size);
		border.Child = stackPanel2;
		stackPanel.Children.Add(border);
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(2.0, 12.0, 0.0, 0.0)
		};
		_dot = new Border
		{
			Width = 8.0,
			Height = 8.0,
			CornerRadius = new CornerRadius(4.0),
			Background = new SolidColorBrush(ThemeManager.C("#FF9F0A")),
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
		};
		_status = new TextBlock
		{
			Style = S(this, "T"),
			FontSize = 12.5
		};
		stackPanel3.Children.Add(_dot);
		stackPanel3.Children.Add(_status);
		stackPanel.Children.Add(stackPanel3);
		Grid grid2 = new Grid
		{
			Height = 5.0
		};
		Border border2 = new Border
		{
			CornerRadius = new CornerRadius(2.5)
		};
		border2.SetResourceReference(Border.BackgroundProperty, "TrackBrush");
		_bar = new Border
		{
			CornerRadius = new CornerRadius(2.5),
			Background = new SolidColorBrush(ThemeManager.C("#30D158")),
			HorizontalAlignment = HorizontalAlignment.Left,
			Width = 0.0
		};
		grid2.Children.Add(border2);
		grid2.Children.Add(_bar);
		_barHost = new Border
		{
			Child = grid2,
			Margin = new Thickness(0.0, 8.0, 0.0, 0.0),
			Visibility = Visibility.Collapsed
		};
		stackPanel.Children.Add(_barHost);
		_hint = new TextBlock
		{
			Style = S(this, "TFaint"),
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(2.0, 10.0, 0.0, 0.0),
			Text = "Телефон и компьютер должны быть в одной сети. Если Windows спросит про доступ к сети — нажмите «Разрешить»."
		};
		stackPanel.Children.Add(_hint);
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 10.0, 0.0, 0.0)
		};
		wrapPanel.Children.Add(Ui.Chip(this, "Скопировать ссылку", delegate
		{
			if (_url != null)
			{
				Hub.Clipboard.SetText(_url);
			}
		}));
		wrapPanel.Children.Add(Ui.Chip(this, "Закрыть", delegate
		{
			_share.Stop();
			_relay.Stop();
			_gen++;
			Hub.Island.Collapse();
		}));
		stackPanel.Children.Add(wrapPanel);
		grid.Children.Add(stackPanel);
		base.Content = grid;
		_share.Status += OnStatus;
		_relay.Status += OnStatus;
	}

	public bool Receive()
	{
		string local = _share.Start(Array.Empty<string>());
		BeginWeb(Array.Empty<string>(), local, "Откройте камеру телефона, наведите на код и нажмите «Выбрать фото или файлы».");
		_name.Text = "С телефона на компьютер";
		_size.Text = "Фото, видео, файлы или текст · лягут на полку";
		_barHost.Visibility = Visibility.Collapsed;
		return true;
	}

	public bool Share(string[] files)
	{
		string text = _share.Start(files);
		long num = files.Where(File.Exists).Sum((string f) => new FileInfo(f).Length);
		if (num > 104857600)
		{
			_relay.Stop();
			_gen++;
			_url = text;
			if (_url == null)
			{
				return false;
			}
			_qr.Source = TextTools.MakeQr(_url, 376);
			_sub.Text = "Файл больше 100 МБ — передам напрямую по Wi-Fi";
			SetStatus("#FF9F0A", "Ждём телефон…");
		}
		else
		{
			BeginWeb(files, text, "Работает и с VPN, и с мобильным интернетом. Файл зашифрован, через 15 минут ссылка перестанет работать.");
		}
		FileInfo fileInfo = new FileInfo(files[0]);
		_name.Text = ((files.Length == 1) ? fileInfo.Name : string.Format(Loc.T("{0} и ещё {1}"), fileInfo.Name, files.Length - 1));
		long bytes = files.Where(File.Exists).Sum((string f) => new FileInfo(f).Length);
		_size.Text = Fmt.Size(bytes) + ((files.Length > 1) ? (" · " + Loc.Count(files.Length, "файл", "файла", "файлов", "file")) : "");
		_barHost.Visibility = Visibility.Collapsed;
		if (num > 104857600)
		{
			_hint.Text = (SystemControl.VpnActive(out var _) ? "Сейчас включён VPN — он часто закрывает домашнюю сеть. Если телефон не открывает ссылку, выключите VPN на минуту или разрешите в нём «локальную сеть»." : "Телефон и компьютер должны быть в одной сети. Если Windows спросит про доступ к сети — нажмите «Разрешить».");
		}
		return true;
	}

	private async void BeginWeb(string[] files, string local, string hint)
	{
		int gen = ++_gen;
		_phoneOpened = false;
		_local = local;
		_url = null;
		_qr.Source = null;
		_sub.Text = "Без приложений: откроется в браузере телефона";
		_hint.Text = hint;
		SetStatus("#FF9F0A", "Готовлю ссылку…");
		string text = await _relay.Start(files, local);
		if (gen != _gen)
		{
			return;
		}
		if (text != null)
		{
			_url = text;
			_qr.Source = TextTools.MakeQr(text, 376);
			_hint.Text = ((hint == "Работает и с VPN, и с мобильным интернетом. Файл зашифрован, через 15 минут ссылка перестанет работать.") ? Loc.T("Работает и с VPN, и с мобильным интернетом. Файл зашифрован, через 15 минут ссылка перестанет работать.") : (Loc.T(hint) + " " + Loc.T("Работает и с VPN, и с мобильным интернетом.")));
			SetStatus("#FF9F0A", "Ждём телефон…");
			return;
		}
		_url = local;
		if (local == null)
		{
			SetStatus("#FF453A", "Нет интернета и домашней сети");
			return;
		}
		_qr.Source = TextTools.MakeQr(local, 376);
		_hint.Text = "Интернета нет, передам по домашней сети: телефон и компьютер должны быть в одном Wi-Fi.";
		SetStatus("#FF9F0A", "Ждём телефон…");
	}

	private void OnStatus(string s)
	{
		if (App.TestMode)
		{
			try
			{
				File.AppendAllText(Path.Combine(Path.GetTempPath(), "vw_phone.txt"), DateTime.Now.ToString("HH:mm:ss ") + s + "\n");
			}
			catch
			{
			}
		}
		if (s == "waiting")
		{
			SetStatus("#FF9F0A", "Ждём телефон…");
		}
		else if (s == "opened")
		{
			_phoneOpened = true;
			SetStatus("#0A84FF", "Телефон открыл ссылку — нажмите «Скачать»");
		}
		else if (s.StartsWith("webup:"))
		{
			if (!_phoneOpened && _url != null)
			{
				SetStatus("#FF9F0A", (s == "webup:100") ? "Ждём телефон…" : string.Format(Loc.T("Ждём телефон · готовлю файл {0}%"), s.Substring(6)));
			}
		}
		else if (s.StartsWith("recvfail:"))
		{
			SetStatus("#FF453A", "Связь оборвалась, файл пришёл не целиком. Отправьте его ещё раз");
		}
		else if (s == "weberr")
		{
			if (_local != null && _url != _local)
			{
				_url = _local;
				_qr.Source = TextTools.MakeQr(_local, 376);
				_hint.Text = "Интернет не пропустил файл. Телефон и компьютер должны быть в одном Wi-Fi, наведите камеру на новый код.";
				SetStatus("#FF9F0A", "Код сменился, отсканируйте ещё раз");
			}
			else
			{
				SetStatus("#FF453A", "Файл не загрузился — откройте заново");
			}
		}
		else if (s == "expired")
		{
			SetStatus("#FF453A", "Ссылка устарела — откройте заново");
		}
		else if (s.StartsWith("progress:"))
		{
			int num = int.Parse(s.Split(':')[1]);
			SetStatus("#30D158", string.Format(Loc.T("Передаю… {0}%"), num));
			_barHost.Visibility = Visibility.Visible;
			double val = ((_barHost.ActualWidth > 0.0) ? _barHost.ActualWidth : 300.0) * (double)num / 100.0;
			_bar.Width = Math.Max(3.0, val);
		}
		else if (s.StartsWith("done:"))
		{
			SetStatus("#30D158", "Готово! Файл на телефоне");
			_bar.Width = ((_barHost.ActualWidth > 0.0) ? _barHost.ActualWidth : 300.0);
			if (!base.IsVisible)
			{
				Hub.Island.ShowActivity("\ue8ea", "#30D158", "Телефон забрал файл", s.Substring(5), null, 3.5, force: true);
			}
		}
		else if (s.StartsWith("uploading:"))
		{
			string[] array = s.Split(':', 3);
			int num2 = int.Parse(array[1]);
			SetStatus("#0A84FF", string.Format(Loc.T("Телефон присылает {0}… {1}%"), array[2], num2));
			_barHost.Visibility = Visibility.Visible;
			_bar.Width = Math.Max(3.0, ((_barHost.ActualWidth > 0.0) ? _barHost.ActualWidth : 300.0) * (double)num2 / 100.0);
		}
		else if (s.StartsWith("recv:"))
		{
			string text = s.Substring(5);
			string fileName = Path.GetFileName(text);
			Hub.Clipboard.AddToShelf(text, "С телефона");
			SetStatus("#30D158", string.Format(Loc.T("Получено: {0}"), fileName));
			_bar.Width = ((_barHost.ActualWidth > 0.0) ? _barHost.ActualWidth : 300.0);
			ImageSource imageSource = null;
			bool flag;
			switch (Path.GetExtension(text).ToLowerInvariant())
			{
			case ".jpg":
			case ".jpeg":
			case ".png":
			case ".webp":
			case ".gif":
			case ".bmp":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				try
				{
					BitmapImage bitmapImage = new BitmapImage();
					bitmapImage.BeginInit();
					bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
					bitmapImage.DecodePixelWidth = 160;
					bitmapImage.UriSource = new Uri(text);
					bitmapImage.EndInit();
					bitmapImage.Freeze();
					imageSource = bitmapImage;
				}
				catch
				{
				}
			}
			if (!base.IsVisible)
			{
				Hub.Island.ShowActivity("\ue8ea", "#0A84FF", Loc.T((imageSource != null) ? "Телефон прислал фото" : "Телефон прислал файл"), fileName + " · " + Loc.T("на полке"), delegate
				{
					Hub.Island.Expand(Hub.Island.ClipP);
					Hub.Island.ClipP.ShowShelf();
				}, 4.0, force: true, null, eyes: false, imageSource);
			}
		}
		else if (s.StartsWith("text:"))
		{
			string text2 = s.Substring(5);
			Hub.Clipboard.SetText(text2);
			SetStatus("#30D158", "Текст с телефона — в буфере");
			string text3 = text2.Replace("\r", " ").Replace("\n", " ");
			if (text3.Length > 60)
			{
				text3 = text3.Substring(0, 60) + "…";
			}
			if (!base.IsVisible)
			{
				Hub.Island.ShowActivity("\ue8ea", "#30D158", "Текст с телефона скопирован", text3, null, 3.5, force: true);
			}
		}
	}

	private void SetStatus(string color, string text)
	{
		_dot.Background = new SolidColorBrush(ThemeManager.C(color));
		_status.Text = text;
	}

	public void OnShown()
	{
	}

	public void OnHidden()
	{
	}
}
