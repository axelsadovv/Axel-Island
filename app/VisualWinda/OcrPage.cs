using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace VisualWinda;

public sealed class OcrPage : UserControl, IIslandPage
{
	private readonly TextBox _box = new TextBox
	{
		AcceptsReturn = true,
		TextWrapping = TextWrapping.Wrap,
		VerticalScrollBarVisibility = ScrollBarVisibility.Auto
	};

	private readonly TextBlock _stats;

	private readonly TextBlock _status;

	private readonly Button _tabText;

	private readonly Button _tabTr;

	private readonly Button _langBtn;

	private readonly Button _go;

	private readonly WrapPanel _tools;

	private string _orig = "";

	private string _lang;

	private bool _tr;

	private bool _busy;

	private bool _langPick;

	private string _shown;

	private string _keep;

	private string _keepFor;

	private string _loading;

	private int _job;

	private static string Home
	{
		get
		{
			string toLang = Settings.Current.ToLang;
			if ((!(toLang == "uk") && !(toLang == "ru")) || 1 == 0)
			{
				if (!Loc.Uk)
				{
					return "ru";
				}
				return "uk";
			}
			return Settings.Current.ToLang;
		}
	}

	private bool Typed
	{
		get
		{
			if (_tr && _box.Text != _shown)
			{
				return !string.IsNullOrWhiteSpace(_box.Text);
			}
			return false;
		}
	}

	public string Title => "Текст";

	public Size PageSize => new Size(680.0, 400.0);

	public OcrPage()
	{
		Grid grid = new Grid
		{
			Margin = new Thickness(16.0, 0.0, 16.0, 16.0)
		};
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = new GridLength(1.0, GridUnitType.Star)
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		Grid grid2 = new Grid
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
		};
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		_tabText = Ui.Chip(this, "Текст", delegate
		{
			SetMode(tr: false);
		});
		_tabTr = Ui.Chip(this, "Перевод", delegate
		{
			SetMode(tr: true);
		});
		_tabText.Margin = new Thickness(0.0, 0.0, 6.0, 0.0);
		stackPanel.Children.Add(_tabText);
		stackPanel.Children.Add(_tabTr);
		_langBtn = Ui.Chip(this, "", delegate
		{
			Take();
			_lang = ((_lang == "en") ? Home : "en");
			_langPick = true;
			Translate();
		});
		_langBtn.Margin = new Thickness(10.0, 0.0, 0.0, 0.0);
		stackPanel.Children.Add(_langBtn);
		_go = Ui.Chip(this, "Перевести", delegate
		{
			Go();
		}, "AccentBrush");
		_go.Margin = new Thickness(6.0, 0.0, 0.0, 0.0);
		stackPanel.Children.Add(_go);
		_status = new TextBlock
		{
			Style = (Style)FindResource("TFaint"),
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(10.0, 0.0, 0.0, 0.0)
		};
		stackPanel.Children.Add(_status);
		grid2.Children.Add(stackPanel);
		_stats = new TextBlock
		{
			Style = (Style)FindResource("TFaint"),
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center
		};
		grid2.Children.Add(_stats);
		grid.Children.Add(grid2);
		Grid.SetRow(_box, 1);
		grid.Children.Add(_box);
		_tools = new WrapPanel
		{
			Margin = new Thickness(0.0, 10.0, 0.0, 0.0)
		};
		Grid.SetRow(_tools, 2);
		Tool("Каждое Слово", TextTools.TitleCase);
		Tool("Как в предложении", TextTools.Sentence);
		Tool("Убрать переносы", TextTools.JoinLines);
		Tool("Лишние пробелы", TextTools.Spaces);
		Tool("JSON в строку", TextTools.JsonString);
		Tool("Транслит", TextTools.Translit);
		Tool("Раскладка", TextTools.FixLayout);
		grid.Children.Add(_tools);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
		};
		Grid.SetRow(stackPanel2, 3);
		stackPanel2.Children.Add(Ui.Primary(this, "Копировать", delegate
		{
			Hub.Clipboard.SetText(_box.Text);
			Hub.Island.Collapse();
			Hub.Island.ShowActivity("", "#30D158", "Текст скопирован", Loc.Raw(Short(_box.Text)));
		}));
		stackPanel2.Children.Add(Ui.Chip(this, "В заметки", delegate
		{
			Hub.Notes.Add(_box.Text);
			Hub.Island.Collapse();
			Hub.Island.ShowActivity("", "#FFD60A", "Сохранено в заметки", Loc.Raw(Short(_box.Text)));
		}));
		stackPanel2.Children.Add(Ui.Chip(this, "Найти в интернете", delegate
		{
			Hub.Island.Collapse();
			ScreenTools.Open("https://www.google.com/search?q=" + Uri.EscapeDataString((_box.Text.Length > 300) ? _box.Text.Substring(0, 300) : _box.Text));
		}));
		grid.Children.Add(stackPanel2);
		base.Content = grid;
		_box.TextChanged += delegate
		{
			_stats.Text = string.Format(Loc.T("{0} симв. · {1} сл."), _box.Text.Length, Regex.Matches(_box.Text, "\\w+").Count);
			if (!_busy)
			{
				if (_tr)
				{
					_status.Text = "";
				}
				if (!_tr || _shown == null)
				{
					_orig = _box.Text;
					if (!_langPick)
					{
						_lang = (_tr ? TextTools.TargetFor(_orig, Home) : null);
					}
				}
			}
			if (_tr)
			{
				UpdateTabs();
			}
		};
		_box.PreviewKeyDown += delegate(object s, KeyEventArgs e)
		{
			if (_tr && _shown == null && e.Key == Key.Return && Keyboard.Modifiers == ModifierKeys.None)
			{
				e.Handled = true;
				Go();
			}
		};
		UpdateTabs();
		void Tool(string name, Func<string, string> f)
		{
			Button button = Ui.Chip(this, name, delegate
			{
				_box.Text = f(_box.Text);
				if (!_tr)
				{
					_orig = _box.Text;
				}
			});
			button.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
			_tools.Children.Add(button);
		}
	}

	private void UpdateTabs()
	{
		_tabText.SetResourceReference(Control.BackgroundProperty, _tr ? "CardBrush" : "CardStrongBrush");
		_tabTr.SetResourceReference(Control.BackgroundProperty, _tr ? "CardStrongBrush" : "CardBrush");
		_langBtn.Visibility = ((!_tr) ? Visibility.Collapsed : Visibility.Visible);
		_go.Visibility = ((!Typed || !(_box.Text != _loading)) ? Visibility.Collapsed : Visibility.Visible);
		_langBtn.Content = ((_lang == "en") ? "→ English" : Loc.Raw(Loc.Uk ? "→ Українська" : "→ Русский"));
	}

	private void Take()
	{
		if (Typed)
		{
			_orig = _box.Text;
			_shown = null;
		}
	}

	private void Go()
	{
		if (Typed)
		{
			Take();
			if (!_langPick)
			{
				_lang = TextTools.TargetFor(_orig, Home);
			}
			Translate();
		}
	}

	private void SetMode(bool tr)
	{
		if (_tr == tr)
		{
			return;
		}
		_tr = tr;
		if (tr)
		{
			_shown = null;
			if (_lang == null)
			{
				_lang = TextTools.TargetFor(_orig, Home);
			}
			if (_keep != null && _keepFor == _orig)
			{
				_shown = "";
				_busy = true;
				_box.Text = _keep;
				_busy = false;
			}
			else
			{
				Translate();
			}
		}
		else
		{
			if (_shown != null && _box.Text != _shown && !string.IsNullOrWhiteSpace(_box.Text))
			{
				_keep = _box.Text;
				_keepFor = _orig;
			}
			else
			{
				_keep = null;
			}
			_busy = true;
			_box.Text = _orig;
			_busy = false;
			_status.Text = "";
		}
		UpdateTabs();
	}

	private async void Translate()
	{
		int job = ++_job;
		string before = (_loading = (string.IsNullOrWhiteSpace(_orig) ? null : _box.Text));
		UpdateTabs();
		if (before == null)
		{
			return;
		}
		_status.Text = "Перевожу…";
		try
		{
			string text = await TextTools.Translate(_orig, _lang);
			if (!Late())
			{
				_shown = text;
				_langPick = false;
				_busy = true;
				_box.Text = text;
				_busy = false;
				_shown = _box.Text;
				_status.Text = "Google Переводчик";
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			if (!Late())
			{
				_status.Text = "Нет связи с переводчиком";
			}
		}
		finally
		{
			if (job == _job)
			{
				_loading = null;
				UpdateTabs();
			}
		}
		bool Late()
		{
			if (job == _job && _tr)
			{
				return _box.Text != before;
			}
			return true;
		}
	}

	public void ShowTranslation()
	{
		_lang = null;
		_langPick = false;
		_keep = null;
		_tr = false;
		SetMode(tr: true);
	}

	private static string Short(string t)
	{
		t = (t ?? "").Replace("\r", " ").Replace("\n", " ");
		if (t.Length <= 55)
		{
			return t;
		}
		return t.Substring(0, 55) + "…";
	}

	public void SetText(string t)
	{
		_tr = false;
		_lang = null;
		_langPick = false;
		_shown = (_keep = null);
		_busy = true;
		_box.Text = t;
		_orig = t;
		_busy = false;
		_status.Text = "";
		UpdateTabs();
	}

	public void OnShown()
	{
	}

	public void OnHidden()
	{
	}
}
