using System.Windows;
using System.Windows.Controls;

namespace VisualWinda;

internal static class Ui
{
	public static Button Chip(FrameworkElement owner, string text, RoutedEventHandler click, string fgKey = "FgBrush")
	{
		Button button = new Button();
		button.Style = (Style)owner.FindResource("Chip");
		button.Content = text;
		button.Margin = new Thickness(0.0, 0.0, 8.0, 0.0);
		button.SetResourceReference(Control.ForegroundProperty, fgKey);
		button.Click += click;
		return button;
	}

	public static Button Primary(FrameworkElement owner, string text, RoutedEventHandler click)
	{
		Button button = new Button();
		button.Style = (Style)owner.FindResource("Primary");
		button.Content = text;
		button.Margin = new Thickness(0.0, 0.0, 8.0, 0.0);
		button.Click += click;
		return button;
	}
}
