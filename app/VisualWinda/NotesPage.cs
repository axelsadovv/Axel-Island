using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace VisualWinda;

public partial class NotesPage : UserControl, IIslandPage
{
	private string _tab = "";

	private bool _addingTab;

	private Note _editing;

	private string _was;

	public string Title => "Заметки";

	public Size PageSize => new Size(660.0, 420.0);

	public NotesPage()
	{
		InitializeComponent();
		Hub.Notes.Items.CollectionChanged += delegate
		{
			if (base.IsVisible)
			{
				Build();
			}
		};
	}

	public void OnShown()
	{
		BuildTabs();
		Build();
	}

	public void OnHidden()
	{
		_addingTab = false;
	}

	private Style St(string k)
	{
		return (Style)FindResource(k);
	}

	private void BuildTabs()
	{
		Tabs.Children.Clear();
		Tab("", "Все");
		foreach (string noteTab in Settings.Current.NoteTabs)
		{
			Tab(noteTab, noteTab);
		}
		if (_addingTab)
		{
			TextBox box = new TextBox
			{
				Width = 130.0,
				Height = 30.0,
				Tag = "Название",
				VerticalContentAlignment = VerticalAlignment.Center
			};
			box.KeyDown += delegate(object s, KeyEventArgs e)
			{
				if (e.Key == Key.Return && !string.IsNullOrWhiteSpace(box.Text))
				{
					string text = box.Text.Trim();
					if (!Settings.Current.NoteTabs.Contains(text))
					{
						Settings.Current.NoteTabs.Add(text);
						Settings.Save();
					}
					_tab = text;
					_addingTab = false;
					BuildTabs();
					Build();
				}
				else if (e.Key == Key.Escape)
				{
					_addingTab = false;
					BuildTabs();
				}
			};
			Tabs.Children.Add(box);
			box.Loaded += delegate
			{
				box.Focus();
			};
		}
		else
		{
			Button button = Ui.Chip(this, "+", delegate
			{
				_addingTab = true;
				BuildTabs();
			});
			button.ToolTip = "Новая вкладка";
			Tabs.Children.Add(button);
		}
		void Tab(string id, string name)
		{
			int num = ((id == "") ? Hub.Notes.Items.Count : Hub.Notes.Items.Count((Note n) => n.Tab == id));
			Button button2 = Ui.Chip(this, (num > 0) ? $"{name}  {num}" : name, delegate
			{
				_tab = id;
				BuildTabs();
				Build();
			});
			button2.Margin = new Thickness(0.0, 0.0, 6.0, 0.0);
			if (_tab == id)
			{
				button2.SetResourceReference(Control.BackgroundProperty, "CardStrongBrush");
			}
			if (id != "")
			{
				ContextMenu contextMenu = new ContextMenu();
				MenuItem menuItem = new MenuItem
				{
					Header = "Удалить вкладку (заметки останутся во «Всех»)"
				};
				menuItem.Click += delegate
				{
					Settings.Current.NoteTabs.Remove(id);
					foreach (Note item in Hub.Notes.Items.Where((Note n) => n.Tab == id))
					{
						item.Tab = "";
					}
					Hub.Notes.Save();
					Settings.Save();
					if (_tab == id)
					{
						_tab = "";
					}
					BuildTabs();
					Build();
				};
				contextMenu.Items.Add(menuItem);
				button2.ContextMenu = contextMenu;
			}
			Tabs.Children.Add(button2);
		}
	}

	private void Build()
	{
		List.Children.Clear();
		List<Note> list = Hub.Notes.Items.Where((Note n) => _tab == "" || n.Tab == _tab).ToList();
		Empty.Visibility = ((list.Count != 0) ? Visibility.Collapsed : Visibility.Visible);
		Empty.Text = ((_tab == "") ? "Здесь будут ваши заметки" : string.Format(Loc.T("Во вкладке «{0}» пока пусто"), _tab));
		foreach (Note item in list)
		{
			List.Children.Add(Card(item));
		}
	}

	private UIElement Card(Note n)
	{
		Grid grid = new Grid();
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		StackPanel stackPanel = new StackPanel();
		if (n.IsChecklist)
		{
			string[] array = n.Text.Replace("\r\n", "\n").Split('\n');
			int num = array.Count((string l) => l.StartsWith("[x]", StringComparison.OrdinalIgnoreCase));
			int total = array.Count((string l) => l.StartsWith("[ ]") || l.StartsWith("[x]", StringComparison.OrdinalIgnoreCase));
			for (int i = 0; i < array.Length; i++)
			{
				string text = array[i];
				if (!text.StartsWith("[ ]") && !text.StartsWith("[x]", StringComparison.OrdinalIgnoreCase))
				{
					if (!string.IsNullOrWhiteSpace(text))
					{
						stackPanel.Children.Add(new TextBlock
						{
							Text = Loc.Raw(text),
							Style = St("T"),
							FontWeight = FontWeights.SemiBold,
							Margin = new Thickness(0.0, 0.0, 0.0, 4.0)
						});
					}
					continue;
				}
				bool flag = text.StartsWith("[x]", StringComparison.OrdinalIgnoreCase);
				int idx = i;
				StackPanel stackPanel2 = new StackPanel
				{
					Orientation = Orientation.Horizontal,
					Margin = new Thickness(0.0, 2.0, 0.0, 2.0),
					Cursor = Cursors.Hand,
					Background = Brushes.Transparent
				};
				Border border = new Border
				{
					Width = 17.0,
					Height = 17.0,
					CornerRadius = new CornerRadius(5.0),
					BorderThickness = new Thickness(flag ? 0.0 : 1.5),
					VerticalAlignment = VerticalAlignment.Center
				};
				if (flag)
				{
					border.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
					border.Child = new TextBlock
					{
						Text = "\ue73e",
						Style = St("Icon"),
						FontSize = 10.0,
						Foreground = Brushes.White
					};
				}
				else
				{
					border.SetResourceReference(Border.BorderBrushProperty, "FgDimBrush");
				}
				stackPanel2.Children.Add(border);
				TextBlock textBlock = new TextBlock
				{
					Text = text.Substring(3).Trim(),
					Style = St(flag ? "TFaint" : "T"),
					FontSize = 12.5,
					Margin = new Thickness(9.0, 0.0, 0.0, 0.0),
					VerticalAlignment = VerticalAlignment.Center,
					TextWrapping = TextWrapping.Wrap,
					MaxWidth = 480.0
				};
				if (flag)
				{
					textBlock.TextDecorations = TextDecorations.Strikethrough;
				}
				stackPanel2.Children.Add(textBlock);
				stackPanel2.MouseLeftButtonUp += delegate
				{
					string[] array2 = n.Text.Replace("\r\n", "\n").Split('\n');
					array2[idx] = (array2[idx].StartsWith("[ ]") ? "[x]" : "[ ]") + array2[idx].Substring(3);
					n.Text = string.Join("\n", array2);
					Hub.Notes.Save();
					Build();
					if (array2.All((string l) => !l.StartsWith("[ ]")) && total > 1)
					{
						Hub.Island.HeaderHappy();
					}
				};
				stackPanel.Children.Add(stackPanel2);
			}
			stackPanel.Children.Add(new TextBlock
			{
				Text = n.DateText + " · " + string.Format(Loc.T("готово {0} из {1}"), num, total),
				Style = St("TFaint"),
				Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
			});
		}
		else
		{
			stackPanel.Children.Add(new TextBlock
			{
				Text = Loc.Raw(n.Text),
				Style = St("T"),
				TextWrapping = TextWrapping.Wrap,
				TextTrimming = TextTrimming.CharacterEllipsis,
				MaxHeight = 58.0,
				FontSize = 12.5
			});
			stackPanel.Children.Add(new TextBlock
			{
				Text = n.DateText + ((string.IsNullOrEmpty(n.Tab) || _tab != "") ? "" : (" · " + n.Tab)),
				Style = St("TFaint"),
				Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
			});
		}
		grid.Children.Add(stackPanel);
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Top
		};
		Grid.SetColumn(stackPanel3, 1);
		stackPanel3.Children.Add(Btn("\ue8c8", "Скопировать", delegate
		{
			Hub.Clipboard.SetText(n.IsChecklist ? n.Text.Replace("[ ] ", "• ").Replace("[x] ", "✓ ") : n.Text);
		}));
		Button move = Btn("\ue8b7", "Во вкладку…", delegate
		{
		});
		move.Click += delegate
		{
			ContextMenu contextMenu = new ContextMenu
			{
				PlacementTarget = move,
				Placement = PlacementMode.Bottom
			};
			foreach (string item in new string[1] { "" }.Concat(Settings.Current.NoteTabs))
			{
				MenuItem menuItem = new MenuItem
				{
					Header = ((n.Tab == item) ? "✓  " : "     ") + ((item == "") ? "Без вкладки" : item)
				};
				string tab = item;
				menuItem.Click += delegate
				{
					n.Tab = tab;
					Hub.Notes.Save();
					BuildTabs();
					Build();
				};
				contextMenu.Items.Add(menuItem);
			}
			contextMenu.IsOpen = true;
		};
		stackPanel3.Children.Add(move);
		stackPanel3.Children.Add(Btn("\ue70f", "Изменить", delegate
		{
			if (_editing == n)
			{
				NewNote.Focus();
			}
			else
			{
				if (!string.IsNullOrWhiteSpace(NewNote.Text) && (_editing == null || NewNote.Text != _was || CheckMode.IsChecked != _editing.IsChecklist))
				{
					Add_Click(null, null);
				}
				CheckMode.IsChecked = n.IsChecklist;
				NewNote.Text = (n.IsChecklist ? string.Join("\n", from l in n.Text.Replace("\r\n", "\n").Split('\n')
					select (!l.StartsWith("[ ]") && !l.StartsWith("[x]", StringComparison.OrdinalIgnoreCase)) ? l : l.Substring(3).Trim()) : n.Text);
				_was = NewNote.Text;
				_tab = n.Tab ?? "";
				SetEditing(n);
				BuildTabs();
				Build();
				NewNote.Focus();
				NewNote.CaretIndex = NewNote.Text.Length;
			}
		}));
		stackPanel3.Children.Add(Btn("\ue74d", "Удалить", delegate
		{
			Hub.Notes.Remove(n);
		}));
		grid.Children.Add(stackPanel3);
		return new Border
		{
			Style = St("Card"),
			Padding = new Thickness(14.0, 10.0, 8.0, 10.0),
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0),
			Child = grid
		};
		Button Btn(string glyph, string tip, Action a)
		{
			Button button = new Button();
			button.Style = St("Ghost");
			button.Width = 30.0;
			button.Height = 30.0;
			button.Padding = new Thickness(0.0);
			button.ToolTip = tip;
			button.Content = new TextBlock
			{
				Text = glyph,
				Style = St("Icon"),
				FontSize = 12.0
			};
			button.Click += delegate
			{
				a();
			};
			return button;
		}
	}

	private void SetEditing(Note n)
	{
		_editing = n;
		AddBtn.Content = Loc.T((n == null) ? "Добавить" : "Сохранить");
		CancelBtn.Visibility = ((n == null) ? Visibility.Collapsed : Visibility.Visible);
	}

	private void CancelEdit_Click(object s, RoutedEventArgs e)
	{
		SetEditing(null);
		NewNote.Text = "";
		CheckMode.IsChecked = false;
		Build();
	}

	private void Add_Click(object s, RoutedEventArgs e)
	{
		string text = NewNote.Text;
		if (string.IsNullOrWhiteSpace(text))
		{
			return;
		}
		Note note = ((_editing != null && Hub.Notes.Items.Contains(_editing)) ? _editing : null);
		string[] source = ((note != null && note.IsChecklist) ? note.Text : "").Replace("\r\n", "\n").Split('\n');
		HashSet<string> ticked = (from l in source
			where l.StartsWith("[x]", StringComparison.OrdinalIgnoreCase)
			select l.Substring(3).Trim()).ToHashSet();
		HashSet<string> plain = (from l in source
			where l.Trim().Length > 0 && !l.StartsWith("[ ]") && !l.StartsWith("[x]", StringComparison.OrdinalIgnoreCase)
			select l.Trim()).ToHashSet();
		if (CheckMode.IsChecked.GetValueOrDefault())
		{
			List<string> lines = (from l in text.Replace("\r\n", "\n").Split('\n')
				select l.Trim() into l
				where l.Length > 0
				select l).ToList();
			text = string.Join("\n", lines.Select((string l, int i) => ((i != 0 || !l.EndsWith(":") || lines.Count <= 1) && !plain.Contains(l)) ? ((ticked.Contains(l) ? "[x] " : "[ ] ") + l.TrimStart('-', '•', '*', ' ')) : l));
		}
		if (note != null)
		{
			note.Text = text.Trim();
			Hub.Notes.Save();
		}
		else
		{
			Hub.Notes.Add(text, _tab);
		}
		SetEditing(null);
		NewNote.Text = "";
		CheckMode.IsChecked = false;
		BuildTabs();
		Build();
		NewNote.Focus();
	}

	private void CheckMode_Changed(object s, RoutedEventArgs e)
	{
		NewNote.Tag = (CheckMode.IsChecked.GetValueOrDefault() ? "Каждая строка — пункт списка (Enter — новая строка)" : "Новая заметка… (Ctrl+Enter — сохранить)");
	}

	private void NewNote_KeyDown(object s, KeyEventArgs e)
	{
		if (e.Key == Key.Return && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
		{
			Add_Click(s, e);
			e.Handled = true;
		}
	}
}
