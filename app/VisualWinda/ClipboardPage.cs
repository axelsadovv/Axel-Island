using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace VisualWinda;

public partial class ClipboardPage : UserControl, IIslandPage
{

	public string Title => "Буфер";

	public Size PageSize => new Size(680.0, TabText.IsChecked.GetValueOrDefault() ? 412 : 380);

	public ClipboardPage()
	{
		InitializeComponent();
		HistoryList.ItemsSource = Hub.Clipboard.History;
		ShelfList.ItemsSource = Hub.Clipboard.Shelf;
		Hub.Clipboard.History.CollectionChanged += delegate
		{
			UpdateEmpty();
		};
		Hub.Clipboard.Shelf.CollectionChanged += delegate
		{
			UpdateEmpty();
		};
		AddChip("Раскладка", TextTools.FixLayout, "Ghbdtn → Привет");
		AddChip("ВЕРХНИЙ", (string t) => t.ToUpper());
		AddChip("нижний", (string t) => t.ToLower());
		AddChip("Как в предложении", TextTools.Sentence);
		AddChip("Каждое Слово", TextTools.TitleCase);
		AddChip("Убрать переносы", TextTools.JoinLines, "Склеить строки внутри абзацев (после копирования из PDF)");
		AddChip("Лишние пробелы", TextTools.Spaces);
		AddChip("JSON в строку", TextTools.JsonString, "Экранировать кавычки и переносы");
		AddChip("Транслит", TextTools.Translit, "Привет → Privet");
		AddChip("Чистый текст", TextTools.Clean, "Убрать лишние пробелы и невидимые символы");
		AddChip("JSON", TextTools.Json, "Красиво оформить JSON");
		AddChip("→ Base64", TextTools.ToBase64);
		AddChip("Base64 →", TextTools.FromBase64);
		AddChip("→ URL", TextTools.ToUrl);
		AddChip("URL →", TextTools.FromUrl);
		Button button = new Button
		{
			Style = (Style)FindResource("Chip"),
			Content = "QR-код",
			ToolTip = "Сделать QR-код из текста"
		};
		button.SetResourceReference(Control.ForegroundProperty, "AccentBrush");
		button.Click += delegate
		{
			if (string.IsNullOrWhiteSpace(Editor.Text))
			{
				return;
			}
			try
			{
				QrImage.Source = TextTools.MakeQr(Editor.Text, 340);
				QrPanel.Visibility = Visibility.Visible;
			}
			catch (Exception ex2)
			{
				Log.Write(ex2);
			}
		};
		Chips.Children.Add(button);
		Button trb = new Button
		{
			Style = (Style)FindResource("Chip"),
			Content = "Перевод",
			ToolTip = "Русский ↔ английский через Google Переводчик"
		};
		trb.SetResourceReference(Control.ForegroundProperty, "AccentBrush");
		trb.Click += async delegate
		{
			if (!string.IsNullOrWhiteSpace(Editor.Text) && Pro.Require("Перевод текста"))
			{
				bool sel = Editor.SelectionLength > 0;
				string text = (sel ? Editor.SelectedText : Editor.Text);
				trb.Content = "Перевожу…";
				try
				{
					string text2 = await TextTools.Translate(text);
					if (sel)
					{
						Editor.SelectedText = text2;
					}
					else
					{
						Editor.Text = text2;
					}
				}
				catch (Exception ex)
				{
					Log.Write(ex);
					Hub.Island.ShowActivity("", "#FF453A", "Нет связи с переводчиком", null, null, 2.5);
				}
				trb.Content = "Перевод";
			}
		};
		Chips.Children.Add(trb);
		UpdateEmpty();
	}

	private void AddChip(string name, Func<string, string> f, string tip = null)
	{
		Button button = new Button
		{
			Style = (Style)FindResource("Chip"),
			Content = name,
			ToolTip = tip
		};
		button.SetResourceReference(Control.ForegroundProperty, "FgBrush");
		button.Click += delegate
		{
			if (!string.IsNullOrEmpty(Editor.Text))
			{
				if (Editor.SelectionLength > 0)
				{
					Editor.SelectedText = f(Editor.SelectedText);
				}
				else
				{
					Editor.Text = f(Editor.Text);
				}
			}
		};
		Chips.Children.Add(button);
	}

	public void OnShown()
	{
		UpdateEmpty();
		if (TabText.IsChecked.GetValueOrDefault() && string.IsNullOrEmpty(Editor.Text))
		{
			PasteIn_Click(null, null);
		}
	}

	public void OnHidden()
	{
		QrPanel.Visibility = Visibility.Collapsed;
	}

	public void ShowShelf()
	{
		TabShelf.IsChecked = true;
	}

	public void ShowText(string text)
	{
		TabText.IsChecked = true;
		Editor.Text = text;
		Hub.Island?.RefreshSize();
	}

	private void FromPhone_Click(object s, RoutedEventArgs e)
	{
		Hub.Island.ReceiveFromPhone();
	}

	private void Search_Changed(object s, TextChangedEventArgs e)
	{
		string q = (SearchBox.Text ?? "").Trim();
		ICollectionView defaultView = CollectionViewSource.GetDefaultView(Hub.Clipboard.History);
		defaultView.Filter = ((q.Length == 0) ? null : ((Predicate<object>)((object o) => o is ClipItem clipItem && ((!clipItem.IsImage) ? (clipItem.Text ?? "").Contains(q, StringComparison.OrdinalIgnoreCase) : "картинка изображение".Contains(q.ToLowerInvariant())))));
		HistoryEmpty.Text = ((q.Length == 0) ? "Скопируйте что-нибудь, и оно появится здесь" : "Ничего не найдено");
		HistoryEmpty.Visibility = ((!defaultView.IsEmpty) ? Visibility.Collapsed : Visibility.Visible);
	}

	private void UpdateEmpty()
	{
		HistoryEmpty.Visibility = ((Hub.Clipboard.History.Count != 0) ? Visibility.Collapsed : Visibility.Visible);
		ShelfEmpty.Visibility = ((Hub.Clipboard.Shelf.Count != 0) ? Visibility.Collapsed : Visibility.Visible);
	}

	private void Tab_Checked(object s, RoutedEventArgs e)
	{
		if (HistoryView != null)
		{
			HistoryView.Visibility = ((!TabHistory.IsChecked.GetValueOrDefault()) ? Visibility.Collapsed : Visibility.Visible);
			ShelfView.Visibility = ((!TabShelf.IsChecked.GetValueOrDefault()) ? Visibility.Collapsed : Visibility.Visible);
			TextView.Visibility = ((!TabText.IsChecked.GetValueOrDefault()) ? Visibility.Collapsed : Visibility.Visible);
			ClearBtn.Visibility = (TabText.IsChecked.GetValueOrDefault() ? Visibility.Collapsed : Visibility.Visible);
			if (SearchBox != null)
			{
				SearchBox.Visibility = ((!TabHistory.IsChecked.GetValueOrDefault()) ? Visibility.Collapsed : Visibility.Visible);
			}
			if (PhoneBtn != null)
			{
				PhoneBtn.Visibility = ((!TabShelf.IsChecked.GetValueOrDefault()) ? Visibility.Collapsed : Visibility.Visible);
			}
			if (TabText.IsChecked.GetValueOrDefault() && string.IsNullOrEmpty(Editor.Text))
			{
				PasteIn_Click(null, null);
			}
			Hub.Island?.RefreshSize();
		}
	}

	private void Clear_Click(object s, RoutedEventArgs e)
	{
		if (TabHistory.IsChecked.GetValueOrDefault())
		{
			Hub.Clipboard.History.Clear();
			return;
		}
		foreach (ShelfItem item in Hub.Clipboard.Shelf.ToList())
		{
			Hub.Clipboard.RemoveFromShelf(item);
		}
	}

	private void HistoryItem_Click(object s, RoutedEventArgs e)
	{
		if ((s as FrameworkElement)?.Tag is ClipItem item)
		{
			Hub.Clipboard.CopyItem(item);
			HistoryList.ScrollIntoView(item);
		}
	}

	private static ShelfItem Item(object s)
	{
		return (s as FrameworkElement)?.Tag as ShelfItem;
	}

	private void ShelfOpen_Click(object s, RoutedEventArgs e)
	{
		ShelfItem shelfItem = Item(s);
		if (shelfItem != null)
		{
			ScreenTools.Open(shelfItem.Path);
		}
	}

	private void ShelfFolder_Click(object s, RoutedEventArgs e)
	{
		ShelfItem shelfItem = Item(s);
		if (shelfItem != null)
		{
			Process.Start("explorer.exe", "/select,\"" + shelfItem.Path + "\"");
		}
	}

	private void ShelfCopy_Click(object s, RoutedEventArgs e)
	{
		ShelfItem shelfItem = Item(s);
		if (shelfItem != null)
		{
			Hub.Clipboard.SetFiles(new string[1] { shelfItem.Path });
		}
	}

	private void ShelfRemove_Click(object s, RoutedEventArgs e)
	{
		ShelfItem shelfItem = Item(s);
		if (shelfItem != null)
		{
			Hub.Clipboard.RemoveFromShelf(shelfItem);
		}
	}

	private void ShelfItem_MouseMove(object s, MouseEventArgs e)
	{
		if (e.LeftButton == MouseButtonState.Pressed && (!(e.OriginalSource is DependencyObject d) || FindParent<Button>(d) == null))
		{
			ShelfItem shelfItem = Item(s);
			if (shelfItem != null)
			{
				DataObject data = new DataObject(DataFormats.FileDrop, new string[1] { shelfItem.Path });
				DragDrop.DoDragDrop((DependencyObject)s, data, DragDropEffects.Copy | DragDropEffects.Move);
			}
		}
	}

	private static T FindParent<T>(DependencyObject d) where T : DependencyObject
	{
		while (d != null)
		{
			if (d is T result)
			{
				return result;
			}
			d = VisualTreeHelper.GetParent(d);
		}
		return null;
	}

	private void Editor_TextChanged(object s, TextChangedEventArgs e)
	{
		string text = Editor.Text ?? "";
		int n = text.Split(new char[4] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
		int n2 = ((text.Length != 0) ? text.Split('\n').Length : 0);
		Stats.Text = Loc.Count(text.Length, "знак", "знака", "знаков", "character") + " · " + Loc.Count(n, "слово", "слова", "слов", "word") + " · " + Loc.Count(n2, "строка", "строки", "строк", "line");
	}

	private void PasteIn_Click(object s, RoutedEventArgs e)
	{
		try
		{
			if (Clipboard.ContainsText())
			{
				Editor.Text = Clipboard.GetText();
			}
		}
		catch
		{
		}
	}

	private void CopyOut_Click(object s, RoutedEventArgs e)
	{
		if (!string.IsNullOrEmpty(Editor.Text))
		{
			Hub.Clipboard.SetText(Editor.Text);
			Hub.Island.Collapse();
			Hub.Island.ShowActivity("\ue8c8", "#30D158", "Скопировано", (Editor.Text.Length > 50) ? (Editor.Text.Substring(0, 50).Replace("\n", " ") + "…") : Editor.Text.Replace("\n", " "));
		}
	}

	private void QrPanel_Click(object s, MouseButtonEventArgs e)
	{
		QrPanel.Visibility = Visibility.Collapsed;
	}
}
