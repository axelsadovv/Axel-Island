using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace VisualWinda;

public sealed class WeekdayWidget : WidgetView
{
	private static readonly FontFamily Wide = new FontFamily(new Uri("pack://application:,,,/"), "./Assets/Fonts/#Michroma");

	private static readonly FontFamily Plain = new FontFamily("Segoe UI Variable Display, Segoe UI");

	private readonly StackPanel _day = new StackPanel
	{
		Orientation = Orientation.Horizontal,
		HorizontalAlignment = HorizontalAlignment.Center
	};

	private readonly StackPanel _date = new StackPanel
	{
		Orientation = Orientation.Horizontal,
		HorizontalAlignment = HorizontalAlignment.Center,
		Margin = new Thickness(0.0, 14.0, 0.0, 0.0)
	};

	private readonly StackPanel _time = new StackPanel
	{
		Orientation = Orientation.Horizontal,
		HorizontalAlignment = HorizontalAlignment.Center,
		Margin = new Thickness(0.0, 14.0, 0.0, 0.0)
	};

	private string _dayText;

	private string _dateText;

	private string _timeText;

	internal static string DebugDay;

	public WeekdayWidget()
		: base(520.0, 190.0, card: false)
	{
		StackPanel stackPanel = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		stackPanel.Children.Add(new Viewbox
		{
			Child = _day,
			StretchDirection = StretchDirection.DownOnly,
			Stretch = Stretch.Uniform,
			MaxWidth = 490.0
		});
		stackPanel.Children.Add(_date);
		stackPanel.Children.Add(_time);
		stackPanel.Effect = new DropShadowEffect
		{
			BlurRadius = 14.0,
			ShadowDepth = 1.0,
			Direction = 270.0,
			Opacity = 0.55,
			Color = Colors.Black,
			RenderingBias = RenderingBias.Performance
		};
		Child = stackPanel;
		base.Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
		Tick();
	}

	public override void Tick()
	{
		DateTime now = DateTime.Now;
		string text = (DebugDay ?? now.ToString("dddd", CultureInfo.InvariantCulture)).ToUpperInvariant();
		if (text != _dayText)
		{
			_dayText = text;
			Spaced(_day, text, Wide, 50.0, 16.0, FontWeights.Normal);
		}
		CultureInfo culture = Loc.Culture;
		string text2 = (now.ToString("d MMMM", culture) + ", " + now.ToString("yyyy", culture) + ".").ToUpper(culture);
		if (text2 != _dateText)
		{
			_dateText = text2;
			Spaced(_date, text2, Plain, 15.0, 2.5, FontWeights.Medium);
		}
		string text3 = "-  " + now.ToString("HH:mm") + "  -";
		if (text3 != _timeText)
		{
			_timeText = text3;
			Spaced(_time, text3, Plain, 15.0, 2.5, FontWeights.Medium);
		}
	}

	private static void Spaced(StackPanel row, string text, FontFamily font, double size, double gap, FontWeight weight)
	{
		row.Children.Clear();
		for (int i = 0; i < text.Length; i++)
		{
			char c = text[i];
			row.Children.Add(new TextBlock
			{
				Text = Loc.Raw(c.ToString()),
				FontFamily = font,
				FontSize = size,
				FontWeight = weight,
				Foreground = Brushes.White,
				Margin = new Thickness(0.0, 0.0, (i < text.Length - 1) ? gap : 0.0, 0.0),
				Width = ((c == ' ') ? (size * 0.3) : double.NaN)
			});
		}
	}
}
