using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class NoteWidget : WidgetView
{
	private readonly TextBox _box;

	private readonly DispatcherTimer _save = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(600L)
	};

	public NoteWidget()
		: base(250.0, 220.0)
	{
		base.Background = new LinearGradientBrush(ThemeManager.C("#FFE58F"), ThemeManager.C("#FFD45C"), 90.0);
		base.BorderBrush = new SolidColorBrush(Color.FromArgb(60, 0, 0, 0));
		base.CornerRadius = new CornerRadius(20.0);
		base.Padding = new Thickness(14.0, 12.0, 14.0, 12.0);
		SolidColorBrush solidColorBrush = new SolidColorBrush(Color.FromRgb(59, 47, 10));
		Grid grid = new Grid
		{
			RowDefinitions = 
			{
				new RowDefinition
				{
					Height = GridLength.Auto
				},
				new RowDefinition()
			}
		};
		TextBlock element = new TextBlock
		{
			Text = "Заметка",
			FontSize = 11.0,
			FontWeight = FontWeights.SemiBold,
			Foreground = new SolidColorBrush(Color.FromArgb(140, 59, 47, 10)),
			Margin = new Thickness(2.0, 0.0, 0.0, 4.0)
		};
		grid.Children.Add(element);
		_box = new TextBox
		{
			AcceptsReturn = true,
			TextWrapping = TextWrapping.Wrap,
			Background = Brushes.Transparent,
			Foreground = solidColorBrush,
			CaretBrush = solidColorBrush,
			FontSize = 14.0,
			Padding = new Thickness(0.0),
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			Tag = ""
		};
		Grid.SetRow(_box, 1);
		grid.Children.Add(_box);
		Child = grid;
		_save.Tick += delegate
		{
			_save.Stop();
			SaveData(_box.Text);
		};
		_box.TextChanged += delegate
		{
			_save.Stop();
			_save.Start();
		};
	}

	public override void Attached()
	{
		_box.Text = LoadData("Пишите здесь — сохранится само ✏\ufe0f");
	}
}
