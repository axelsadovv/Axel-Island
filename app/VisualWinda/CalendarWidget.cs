using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace VisualWinda;

public sealed class CalendarWidget : WidgetView
{
	private readonly TextBlock _title;

	private readonly UniformGrid _grid = new UniformGrid
	{
		Columns = 7,
		Rows = 6
	};

	private DateTime _day;

	public CalendarWidget()
		: base(250.0, 262.0)
	{
		StackPanel stackPanel = new StackPanel();
		_title = Txt("", 14.0, "FgBrush", FontWeights.SemiBold);
		_title.Margin = new Thickness(2.0, 0.0, 0.0, 6.0);
		stackPanel.Children.Add(_title);
		UniformGrid uniformGrid = new UniformGrid
		{
			Columns = 7,
			Rows = 1
		};
		string[] array = new string[7] { "пн", "вт", "ср", "чт", "пт", "сб", "вс" };
		foreach (string text in array)
		{
			TextBlock textBlock = Txt(text, 10.5, "FgFaintBrush");
			textBlock.HorizontalAlignment = HorizontalAlignment.Center;
			uniformGrid.Children.Add(textBlock);
		}
		stackPanel.Children.Add(uniformGrid);
		stackPanel.Children.Add(_grid);
		Child = stackPanel;
		base.Cursor = Cursors.Hand;
		base.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
		{
			if (e.ClickCount == 1)
			{
				Hub.Island.Expand(Hub.Island.CalendarP);
			}
		};
		Hub.Calendar.Changed += Build;
		Build();
	}

	public override void Detached()
	{
		Hub.Calendar.Changed -= Build;
	}

	public override void Tick()
	{
		if (DateTime.Today != _day)
		{
			Build();
		}
	}

	private void Build()
	{
		_day = DateTime.Today;
		DateTime dateTime = new DateTime(_day.Year, _day.Month, 1);
		_title.Text = WidgetView.Ru.TextInfo.ToTitleCase(dateTime.ToString("MMMM", WidgetView.Ru)) + " " + dateTime.Year;
		_grid.Children.Clear();
		DateTime dateTime2 = dateTime.AddDays(-((int)(dateTime.DayOfWeek + 6) % 7));
		for (int i = 0; i < 42; i++)
		{
			DateTime dateTime3 = dateTime2.AddDays(i);
			Grid grid = new Grid
			{
				Height = 28.0
			};
			if (dateTime3 == _day)
			{
				Border border = new Border
				{
					Width = 25.0,
					Height = 25.0,
					CornerRadius = new CornerRadius(12.5)
				};
				border.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
				grid.Children.Add(border);
			}
			TextBlock textBlock = Txt(dateTime3.Day.ToString(), 11.5, (dateTime3 == _day) ? "FgBrush" : ((dateTime3.Month == dateTime.Month) ? "FgBrush" : "FgFaintBrush"), (dateTime3 == _day) ? FontWeights.Bold : FontWeights.Normal);
			textBlock.HorizontalAlignment = HorizontalAlignment.Center;
			if (dateTime3 == _day)
			{
				textBlock.Foreground = Brushes.White;
			}
			grid.Children.Add(textBlock);
			if (dateTime3 != _day && Hub.Calendar.HasEvents(dateTime3))
			{
				Border border2 = new Border
				{
					Width = 3.5,
					Height = 3.5,
					CornerRadius = new CornerRadius(2.0),
					VerticalAlignment = VerticalAlignment.Bottom,
					Margin = new Thickness(0.0, 0.0, 0.0, 2.0)
				};
				border2.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
				grid.Children.Add(border2);
			}
			_grid.Children.Add(grid);
		}
	}
}
