using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace VisualWinda;

public sealed class CountdownWidget : WidgetView
{
	private sealed class Data
	{
		public string Title { get; set; }

		public DateTime Date { get; set; }
	}

	private Data _d;

	private readonly TextBlock _title;

	private readonly TextBlock _days;

	private readonly TextBlock _daysWord;

	private readonly TextBlock _rest;

	private readonly StackPanel _view;

	private readonly StackPanel _edit;

	private readonly TextBox _tBox;

	private readonly TextBox _dBox;

	public CountdownWidget()
		: base(260.0, 160.0)
	{
		Grid grid = new Grid();
		_view = new StackPanel();
		Grid grid2 = new Grid();
		_title = Txt("", 13.0, "FgDimBrush", FontWeights.Medium);
		grid2.Children.Add(_title);
		Button button = IconButton("\ue70f", delegate
		{
			_tBox.Text = _d.Title;
			_dBox.Text = _d.Date.ToString("dd.MM.yyyy");
			_view.Visibility = Visibility.Collapsed;
			_edit.Visibility = Visibility.Visible;
		}, 24.0, 11.0);
		button.HorizontalAlignment = HorizontalAlignment.Right;
		grid2.Children.Add(button);
		_view.Children.Add(grid2);
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		_days = Big("", 54.0);
		_daysWord = Txt("", 16.0, "FgDimBrush", FontWeights.Medium);
		_daysWord.VerticalAlignment = VerticalAlignment.Bottom;
		_daysWord.Margin = new Thickness(8.0, 0.0, 0.0, 12.0);
		stackPanel.Children.Add(_days);
		stackPanel.Children.Add(_daysWord);
		_view.Children.Add(stackPanel);
		_rest = Txt("", 12.0, "FgFaintBrush");
		_view.Children.Add(_rest);
		grid.Children.Add(_view);
		_edit = new StackPanel
		{
			Visibility = Visibility.Collapsed
		};
		_tBox = new TextBox
		{
			Tag = "Название (например, Отпуск)"
		};
		_dBox = new TextBox
		{
			Tag = "Дата: 31.12.2026",
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
		};
		Button button2 = Chip("Сохранить", delegate
		{
			if (DateTime.TryParseExact(_dBox.Text.Trim(), new string[4] { "dd.MM.yyyy", "d.M.yyyy", "dd.MM.yy", "d.M.yy" }, WidgetView.Ru, DateTimeStyles.None, out var result))
			{
				_d = new Data
				{
					Title = (string.IsNullOrWhiteSpace(_tBox.Text) ? "Событие" : _tBox.Text.Trim()),
					Date = result
				};
				SaveData(_d);
			}
			_edit.Visibility = Visibility.Collapsed;
			_view.Visibility = Visibility.Visible;
			Tick();
		});
		button2.Margin = new Thickness(0.0, 8.0, 0.0, 0.0);
		button2.HorizontalAlignment = HorizontalAlignment.Left;
		_edit.Children.Add(_tBox);
		_edit.Children.Add(_dBox);
		_edit.Children.Add(button2);
		grid.Children.Add(_edit);
		Child = grid;
	}

	public override void Attached()
	{
		DateTime date = new DateTime(DateTime.Today.Year + 1, 1, 1);
		_d = LoadData(new Data
		{
			Title = Loc.T("До Нового года"),
			Date = date
		});
		Tick();
	}

	public override void Tick()
	{
		if (_d != null)
		{
			TimeSpan timeSpan = _d.Date - DateTime.Now;
			_title.Text = Loc.Raw(_d.Title);
			if (timeSpan <= TimeSpan.Zero)
			{
				_days.Text = "\ud83c\udf89";
				_daysWord.Text = "уже наступило!";
				_rest.Text = _d.Date.ToString("d MMMM yyyy", WidgetView.Ru);
				return;
			}
			int n = (int)timeSpan.TotalDays;
			_days.Text = n.ToString();
			_daysWord.Text = Plural(n, "день", "дня", "дней");
			_rest.Text = $"и {timeSpan.Hours} ч {timeSpan.Minutes} мин · {_d.Date.ToString("d MMMM yyyy", WidgetView.Ru)}";
		}
	}

	private static string Plural(int n, string one, string few, string many)
	{
		n = Math.Abs(n) % 100;
		int num = n % 10;
		if (n > 10 && n < 20)
		{
			return many;
		}
		if (num > 1 && num < 5)
		{
			return few;
		}
		if (num != 1)
		{
			return many;
		}
		return one;
	}
}
