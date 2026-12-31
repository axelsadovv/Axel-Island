using System;
using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace VisualWinda;

public abstract class WidgetView : Border
{
	protected static readonly CultureInfo Ru = Loc.Culture;

	public WidgetConfig Config { get; set; }

	public bool HasCard { get; }

	public virtual SnowTop SnowShape
	{
		get
		{
			if (!HasCard || base.ActualWidth < 20.0 || base.ActualHeight < 20.0)
			{
				return null;
			}
			double actualWidth = base.ActualWidth;
			double actualHeight = base.ActualHeight;
			double num = Math.Min(actualWidth, actualHeight) / 2.0;
			double num2 = Math.Min(Math.Max(base.CornerRadius.TopLeft, base.CornerRadius.TopRight), num);
			return new SnowTop(new Rect(0.0, 0.0, actualWidth, actualHeight), num2, num2 >= num - 1.0 && Math.Abs(actualWidth - actualHeight) < 2.0);
		}
	}

	protected WidgetView(double w, double h, bool card = true)
	{
		base.Width = w;
		base.Height = h;
		HasCard = card;
		if (card)
		{
			base.CornerRadius = new CornerRadius(26.0);
			SetResourceReference(Border.BackgroundProperty, "WidgetBrush");
			SetResourceReference(Border.BorderBrushProperty, "IslandBorderBrush");
			base.BorderThickness = new Thickness(1.0);
			base.Padding = new Thickness(18.0, 16.0, 18.0, 16.0);
			base.Effect = new DropShadowEffect
			{
				BlurRadius = 24.0,
				ShadowDepth = 5.0,
				Direction = 270.0,
				Opacity = 0.35,
				Color = Colors.Black,
				RenderingBias = RenderingBias.Performance
			};
		}
	}

	public virtual void Tick()
	{
	}

	public virtual void Attached()
	{
	}

	public virtual void Detached()
	{
	}

	public virtual void PreviewMode()
	{
	}

	public virtual void FillMenu(ContextMenu menu)
	{
	}

	public virtual void Rescaled()
	{
	}

	protected void SaveData(object data)
	{
		Config.Data = JsonSerializer.Serialize(data);
		Hub.Widgets?.Moved();
	}

	protected T LoadData<T>(T fallback)
	{
		try
		{
			if (!string.IsNullOrEmpty(Config?.Data))
			{
				return JsonSerializer.Deserialize<T>(Config.Data);
			}
		}
		catch
		{
		}
		return fallback;
	}

	protected TextBlock Txt(string text = "", double size = 13.0, string brush = "FgBrush", FontWeight? weight = null)
	{
		TextBlock textBlock = new TextBlock();
		textBlock.Text = text;
		textBlock.FontSize = size;
		textBlock.FontWeight = weight ?? FontWeights.Normal;
		textBlock.TextTrimming = TextTrimming.CharacterEllipsis;
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, brush);
		return textBlock;
	}

	protected TextBlock Big(string text, double size)
	{
		TextBlock textBlock = Txt(text, size, "FgBrush", FontWeights.SemiBold);
		textBlock.FontFamily = (FontFamily)FindResource("DisplayFont");
		return textBlock;
	}

	protected TextBlock Icon(string glyph, double size = 14.0, string color = null)
	{
		TextBlock textBlock = new TextBlock
		{
			Text = glyph,
			FontFamily = (FontFamily)FindResource("IconFont"),
			FontSize = size,
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		if (color != null)
		{
			textBlock.Foreground = new SolidColorBrush(ThemeManager.C(color));
		}
		else
		{
			textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		}
		return textBlock;
	}

	protected Button IconButton(string glyph, Action click, double size = 32.0, double font = 13.0)
	{
		Button button = new Button();
		button.Style = (Style)FindResource("Ghost");
		button.Width = size;
		button.Height = size;
		button.Padding = new Thickness(0.0);
		button.Content = Icon(glyph, font);
		button.Click += delegate
		{
			click();
		};
		return button;
	}

	protected Button Chip(string text, Action click)
	{
		Button button = new Button();
		button.Style = (Style)FindResource("Chip");
		button.Content = text;
		button.Margin = new Thickness(0.0, 0.0, 6.0, 0.0);
		button.Padding = new Thickness(10.0, 4.0, 10.0, 4.0);
		button.SetResourceReference(Control.ForegroundProperty, "FgBrush");
		button.Click += delegate
		{
			click();
		};
		return button;
	}

	protected Border Bar(out Border fill, string color, double height = 5.0)
	{
		Grid grid = new Grid
		{
			Height = height
		};
		Border border = new Border
		{
			CornerRadius = new CornerRadius(height / 2.0)
		};
		border.SetResourceReference(Border.BackgroundProperty, "TrackBrush");
		fill = new Border
		{
			CornerRadius = new CornerRadius(height / 2.0),
			Background = new SolidColorBrush(ThemeManager.C(color)),
			HorizontalAlignment = HorizontalAlignment.Left,
			Width = 0.0
		};
		grid.Children.Add(border);
		grid.Children.Add(fill);
		return new Border
		{
			Child = grid
		};
	}

	protected static void SetBar(Border fill, double v, double width)
	{
		fill.BeginAnimation(FrameworkElement.WidthProperty, new DoubleAnimation(Math.Max(3.0, width * Math.Clamp(v, 0.0, 1.0)), TimeSpan.FromMilliseconds(450L)));
	}
}
