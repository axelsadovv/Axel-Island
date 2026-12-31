using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VisualWinda;

public partial class FileDropPage : UserControl, IIslandPage
{
	private string[] _files = Array.Empty<string>();

	public string Title
	{
		get
		{
			if (_files.Length <= 1)
			{
				return "Файл";
			}
			return "Файлы";
		}
	}

	public System.Windows.Size PageSize => new System.Windows.Size(580.0, 284 + ((FriendsRow.Visibility == Visibility.Visible) ? 92 : 0));

	public FileDropPage()
	{
		InitializeComponent();
	}

	public void OnShown()
	{
	}

	public void OnHidden()
	{
	}

	public void SetFiles(string[] files)
	{
		_files = files;
		string text = files[0];
		FileName.Text = ((files.Length == 1) ? Path.GetFileName(text) : $"{Path.GetFileName(text)} и ещё {files.Length - 1}");
		long num = 0L;
		foreach (string text2 in files)
		{
			try
			{
				if (File.Exists(text2))
				{
					num += new FileInfo(text2).Length;
				}
			}
			catch
			{
			}
		}
		FileInfoText.Text = ((files.Length == 1) ? (Fmt.Size(num) + " · " + Path.GetDirectoryName(text)) : $"{files.Length} файлов · {Fmt.Size(num)}");
		FileIcon.Source = IconCache.ForFile(text);
		bool flag = files.Length == 1 && ScreenTools.IsImage(text);
		Thumb.Visibility = Visibility.Collapsed;
		if (flag)
		{
			try
			{
				BitmapImage bitmapImage = new BitmapImage();
				bitmapImage.BeginInit();
				bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
				bitmapImage.DecodePixelWidth = 120;
				bitmapImage.UriSource = new Uri(text);
				bitmapImage.EndInit();
				bitmapImage.Freeze();
				ThumbBrush.ImageSource = bitmapImage;
				Thumb.Visibility = Visibility.Visible;
			}
			catch
			{
			}
		}
		BuildActions(flag);
		BuildFriends();
	}

	private void BuildFriends()
	{
		FriendsList.Children.Clear();
		List<FriendInfo> list = (Friends.HasProfile ? (from f in Friends.List
			orderby f.Online descending, f.Seen descending
			select f).Take(7).ToList() : new List<FriendInfo>());
		FriendsRow.Visibility = ((list.Count <= 0) ? Visibility.Collapsed : Visibility.Visible);
		foreach (FriendInfo item in list)
		{
			StackPanel sp = new StackPanel
			{
				Width = 62.0,
				Margin = new Thickness(0.0, 0.0, 8.0, 0.0),
				Cursor = Cursors.Hand,
				Background = System.Windows.Media.Brushes.Transparent
			};
			FrameworkElement frameworkElement = FriendsView.AvatarCircle(item.Login, item.Ava, 44.0, big: false);
			frameworkElement.HorizontalAlignment = HorizontalAlignment.Center;
			if (!item.Online)
			{
				frameworkElement.Opacity = 0.6;
			}
			sp.Children.Add(frameworkElement);
			TextBlock element = new TextBlock
			{
				Text = item.Login,
				Style = (Style)FindResource("TDim"),
				FontSize = 10.5,
				TextTrimming = TextTrimming.CharacterEllipsis,
				HorizontalAlignment = HorizontalAlignment.Center,
				Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
			};
			sp.Children.Add(element);
			sp.ToolTip = "Отправить " + item.Login + (item.Online ? "" : " (сейчас не в сети, файл подождёт сутки)");
			string login = item.Login;
			int av = item.Ava;
			string[] files = _files;
			sp.MouseEnter += delegate
			{
				sp.RenderTransform = new ScaleTransform(1.08, 1.08, 31.0, 26.0);
			};
			sp.MouseLeave += delegate
			{
				sp.RenderTransform = null;
			};
			sp.MouseLeftButtonUp += delegate
			{
				SendTo(login, av, files);
			};
			FriendsList.Children.Add(sp);
		}
	}

	private static async void SendTo(string login, int ava, string[] files)
	{
		IslandWindow isl = Hub.Island;
		isl.Collapse();
		ImageSource pic = Friends.AvatarOf(login, ava);
		isl.ShowActivity("", "#0A84FF", "Отправляю " + login, (files.Length == 1) ? Path.GetFileName(files[0]) : Loc.Count(files.Length, "файл", "файла", "файлов", "file"), null, 60.0, force: true, null, eyes: false, pic, round: true);
		string text = await FriendFiles.Send(login, files);
		if (text == null)
		{
			isl.ShowActivity("", "#30D158", "Отправлено " + login, "Файл ждёт его сутки", null, 3.0, force: true, null, eyes: false, pic, round: true);
		}
		else
		{
			isl.ShowActivity("", "#FF453A", "Не отправилось", text, null, 4.0, force: true);
		}
	}

	private void Add(string glyph, string text, Action run, string color = null)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		TextBlock textBlock = new TextBlock
		{
			Text = glyph,
			Style = (Style)FindResource("Icon"),
			FontSize = 13.0,
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
		};
		if (color != null)
		{
			textBlock.Foreground = new SolidColorBrush(ThemeManager.C(color));
		}
		stackPanel.Children.Add(textBlock);
		stackPanel.Children.Add(new TextBlock
		{
			Text = text
		});
		Button button = new Button
		{
			Style = (Style)FindResource("Chip"),
			Content = stackPanel,
			Padding = new Thickness(13.0, 8.0, 13.0, 8.0),
			Margin = new Thickness(0.0, 0.0, 8.0, 8.0)
		};
		button.SetResourceReference(Control.ForegroundProperty, "FgBrush");
		button.Click += delegate
		{
			try
			{
				run();
			}
			catch (Exception ex)
			{
				Log.Write(ex);
				Hub.Island.Collapse();
				Hub.Island.ShowActivity("\ue783", "#FF453A", "Не получилось", ex.Message);
			}
		};
		Actions.Children.Add(button);
	}

	private void Done(string glyph, string color, string title, string sub, Action click = null)
	{
		Hub.Island.Collapse();
		Hub.Island.ShowActivity(glyph, color, title, sub, click, 3.0);
	}

	private void BuildActions(bool img)
	{
		Actions.Children.Clear();
		Add("\ue8b7", "На полку", delegate
		{
			string[] files = _files;
			foreach (string path in files)
			{
				Hub.Clipboard.AddToShelf(path, "Перетащили");
			}
			Done("\ue8b7", "#30D158", "Положил на полку", "Буфер › Полка", delegate
			{
				Hub.Island.Expand(Hub.Island.ClipP);
				Hub.Island.ClipP.ShowShelf();
			});
		}, "#30D158");
		Add("\ue8ea", "На телефон", delegate
		{
			Hub.Island.SharePhone(_files);
		}, "#30D158");
		Add("\ue724", "В Telegram", delegate
		{
			Hub.Clipboard.SetFiles(_files);
			ScreenTools.Open("tg://");
			Done("\ue724", "#2AABEE", "Файл скопирован", "Откройте чат и нажмите Ctrl + V");
		}, "#2AABEE");
		if (img)
		{
			Add("\ue91b", "Сжать фото", delegate
			{
				long length = new FileInfo(_files[0]).Length;
				string outp = ScreenTools.Compress(_files[0]);
				if (outp == null)
				{
					Done("\ue73e", "#FF9F0A", "Фото и так маленькое", Fmt.Size(length) + " · " + Loc.T("меньше без потери качества не сделать"));
				}
				else
				{
					long length2 = new FileInfo(outp).Length;
					Done("\ue91b", "#FF9F0A", "Фото сжато", Fmt.Size(length) + " → " + Fmt.Size(length2), delegate
					{
						Process.Start("explorer.exe", "/select,\"" + outp + "\"");
					});
				}
			}, "#FF9F0A");
			string text = Path.GetExtension(_files[0]).ToLowerInvariant();
			if (text != ".png")
			{
				Add("\ue8ab", "В PNG", delegate
				{
					string o2 = ScreenTools.Convert(_files[0], ".png");
					Done("\ue8ab", "#BF7BFF", "Готово: PNG", Path.GetFileName(o2), delegate
					{
						Process.Start("explorer.exe", "/select,\"" + o2 + "\"");
					});
				}, "#BF7BFF");
			}
			if (text != ".jpg" && text != ".jpeg")
			{
				Add("\ue8ab", "В JPG", delegate
				{
					string o = ScreenTools.Convert(_files[0], ".jpg");
					Done("\ue8ab", "#BF7BFF", "Готово: JPG", Path.GetFileName(o), delegate
					{
						Process.Start("explorer.exe", "/select,\"" + o + "\"");
					});
				}, "#BF7BFF");
			}
			Add("\ue8d2", "Текст с картинки", async delegate
			{
				string text2;
				try
				{
					using Bitmap bmp = ScreenTools.LoadBitmap(_files[0]);
					text2 = await ScreenTools.Ocr(bmp);
				}
				catch (Exception ex)
				{
					Log.Write(ex);
					Done("\ue783", "#FF453A", "Не получилось прочитать картинку", "Возможно, файл повреждён");
					return;
				}
				if (string.IsNullOrWhiteSpace(text2))
				{
					Done("\ue8d2", "#FF9F0A", "Текст не найден", "");
				}
				else
				{
					Hub.Clipboard.SetText(text2);
					Done("\ue8d2", "#FF9F0A", "Текст скопирован", text2.Replace("\n", " ").Substring(0, Math.Min(60, text2.Replace("\n", " ").Length)));
				}
			}, "#FF9F0A");
		}
		if (_files.Length == 1 && LiveWallLibrary.CanUse(_files[0]))
		{
			Add("\ue7f4", "Поставить обоями", delegate
			{
				if (Pro.Require("Живые обои"))
				{
					string src = _files[0];
					Hub.Island.Collapse();
					LiveWallLibrary.Use(src);
				}
			}, "#BF5AF2");
		}
		Add("\ue8c8", "Копировать путь", delegate
		{
			Hub.Clipboard.SetText(string.Join(Environment.NewLine, _files));
			Done("\ue8c8", "#0A84FF", "Путь скопирован", _files[0]);
		}, "#0A84FF");
		Add("\ue838", "Показать в папке", delegate
		{
			Hub.Island.Collapse();
			Process.Start("explorer.exe", "/select,\"" + _files[0] + "\"");
		});
		Add("\ue711", "Закрыть", delegate
		{
			Hub.Island.Collapse();
		});
	}
}
