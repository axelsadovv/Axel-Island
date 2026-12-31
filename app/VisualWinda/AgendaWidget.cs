using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VisualWinda;

public sealed class AgendaWidget : WidgetView
{
	private readonly StackPanel _list = new StackPanel();

	private int _minute = -1;

	public AgendaWidget()
		: base(290.0, 210.0)
	{
		StackPanel stackPanel = new StackPanel();
		Grid grid = new Grid
		{
			Children = { (UIElement)Txt("БЛИЖАЙШИЕ ДЕЛА", 11.0, "FgFaintBrush", FontWeights.SemiBold) }
		};
		Button button = IconButton("\ue710", delegate
		{
			Hub.Island.Expand(Hub.Island.CalendarP);
		}, 24.0, 11.0);
		button.HorizontalAlignment = HorizontalAlignment.Right;
		button.ToolTip = "Добавить в календарь";
		grid.Children.Add(button);
		stackPanel.Children.Add(grid);
		_list.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
		stackPanel.Children.Add(_list);
		Child = stackPanel;
		Hub.Calendar.Changed += Fill;
		Fill();
	}

	public override void Detached()
	{
		Hub.Calendar.Changed -= Fill;
	}

	public override void Tick()
	{
		if (DateTime.Now.Minute != _minute)
		{
			Fill();
		}
	}

	private void Fill()
	{
		_minute = DateTime.Now.Minute;
		_list.Children.Clear();
		List<CalEvent> list = Hub.Calendar.Upcoming(4).ToList();
		if (list.Count == 0)
		{
			TextBlock textBlock = Txt("Ничего не запланировано.\nДобавьте в календаре острова или по Alt + Пробел: «напомни завтра в 10 …»", 12.0, "FgFaintBrush");
			textBlock.TextWrapping = TextWrapping.Wrap;
			textBlock.TextTrimming = TextTrimming.None;
			textBlock.Margin = new Thickness(0.0, 10.0, 0.0, 0.0);
			_list.Children.Add(textBlock);
			return;
		}
		foreach (CalEvent item in list)
		{
			Grid grid = new Grid
			{
				Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
			};
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(4.0)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			grid.Children.Add(new Border
			{
				CornerRadius = new CornerRadius(2.0),
				Background = new SolidColorBrush(ThemeManager.C(item.FromIcs ? "#0A84FF" : "#FF9F0A"))
			});
			StackPanel stackPanel = new StackPanel
			{
				Margin = new Thickness(10.0, 0.0, 0.0, 0.0)
			};
			stackPanel.Children.Add(Txt(item.Title, 13.0, "FgBrush", FontWeights.Medium));
			stackPanel.Children.Add(Txt(item.DayText + " · " + item.TimeText, 11.0, "FgDimBrush"));
			Grid.SetColumn(stackPanel, 1);
			grid.Children.Add(stackPanel);
			_list.Children.Add(grid);
		}
	}
}
