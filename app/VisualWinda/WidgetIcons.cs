using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace VisualWinda;

public static class WidgetIcons
{
	private static readonly Dictionary<string, string> Paths = new Dictionary<string, string>
	{
		["clock"] = "M12,3 A9,9 0 1 1 11.99,3 Z M12,7 L12,12 L15.5,14",
		["analog"] = "M12,3 A9,9 0 1 1 11.99,3 Z M12,5.6 L12,6.8 M18.4,12 L17.2,12 M12,18.4 L12,17.2 M5.6,12 L6.8,12 M12,12 L9.2,8.8 M12,12 L15.4,10.6",
		["world"] = "M12,3 A9,9 0 1 1 11.99,3 Z M3.2,12 L20.8,12 M12,3 C8.3,6.6 8.3,17.4 12,21 M12,3 C15.7,6.6 15.7,17.4 12,21 M5,7 L19,7 M5,17 L19,17",
		["weather"] = "M8.5,3 L8.5,4.3 M3.6,5 L4.5,5.9 M2,10 L3.3,10 M13.4,5 L12.5,5.9 M5.4,11.6 A3.6,3.6 0 1 1 12.2,8.4 M7.5,20 L17,20 A3.8,3.8 0 0 0 17,12.4 A5,5 0 0 0 8.4,13.6 A3.2,3.2 0 0 0 7.5,20 Z",
		["forecast"] = "M6.5,15 L17,15 A3.8,3.8 0 0 0 17,7.4 A5,5 0 0 0 8.4,8.6 A3.2,3.2 0 0 0 6.5,15 Z M8.5,18 L7.5,20.5 M12.5,18 L11.5,20.5 M16.5,18 L15.5,20.5",
		["calendar"] = "M5,5.5 L19,5.5 A1.5,1.5 0 0 1 20.5,7 L20.5,19 A1.5,1.5 0 0 1 19,20.5 L5,20.5 A1.5,1.5 0 0 1 3.5,19 L3.5,7 A1.5,1.5 0 0 1 5,5.5 Z M3.5,10 L20.5,10 M8,3 L8,7 M16,3 L16,7 M8,14 L8.01,14 M12,14 L12.01,14 M16,14 L16.01,14 M8,17 L8.01,17 M12,17 L12.01,17",
		["agenda"] = "M9,6 L20,6 M9,12 L20,12 M9,18 L16,18 M4.5,6 L4.51,6 M4.5,12 L4.51,12 M4.5,18 L4.51,18",
		["todo"] = "M6,4 L18,4 A2,2 0 0 1 20,6 L20,18 A2,2 0 0 1 18,20 L6,20 A2,2 0 0 1 4,18 L4,6 A2,2 0 0 1 6,4 Z M8,12.2 L11,15.2 L16.5,9",
		["note"] = "M5.5,4 L18.5,4 A1.5,1.5 0 0 1 20,5.5 L20,14 L14,20 L5.5,20 A1.5,1.5 0 0 1 4,18.5 L4,5.5 A1.5,1.5 0 0 1 5.5,4 Z M14,20 L14,14 L20,14 M8,8.5 L16,8.5 M8,11.5 L12.5,11.5",
		["countdown"] = "M6,3 L18,3 M6,21 L18,21 M7.5,3 L7.5,6.5 L12,12 L7.5,17.5 L7.5,21 M16.5,3 L16.5,6.5 L12,12 L16.5,17.5 L16.5,21 M10,18.5 L14,18.5",
		["timer"] = "M12,8 A6.8,6.8 0 1 1 11.99,8 Z M9.8,2.8 L14.2,2.8 M12,2.8 L12,8 M12,14.8 L12,11.4 M17.6,7.6 L19,6.2",
		["focus"] = "M12,3 A9,9 0 1 1 11.99,3 Z M12,7.5 A4.5,4.5 0 1 1 11.99,7.5 Z M12,11.6 L12.01,11.6",
		["music"] = "M9,17.5 L9,5.5 L19.5,3.5 L19.5,15.5 M9,17.5 A2.6,2.6 0 1 1 3.8,17.5 A2.6,2.6 0 1 1 9,17.5 Z M19.5,15.5 A2.6,2.6 0 1 1 14.3,15.5 A2.6,2.6 0 1 1 19.5,15.5 Z M9,9 L19.5,7",
		["system"] = "M8,6.5 L16,6.5 A1.5,1.5 0 0 1 17.5,8 L17.5,16 A1.5,1.5 0 0 1 16,17.5 L8,17.5 A1.5,1.5 0 0 1 6.5,16 L6.5,8 A1.5,1.5 0 0 1 8,6.5 Z M10,10 L14,10 L14,14 L10,14 Z M9.5,3 L9.5,6.5 M14.5,3 L14.5,6.5 M9.5,17.5 L9.5,21 M14.5,17.5 L14.5,21 M3,9.5 L6.5,9.5 M3,14.5 L6.5,14.5 M17.5,9.5 L21,9.5 M17.5,14.5 L21,14.5",
		["network"] = "M8,20 L8,4 M4,8 L8,4 L12,8 M16,4 L16,20 M12,16 L16,20 L20,16",
		["disks"] = "M4,6 A8,2.8 0 1 0 20,6 A8,2.8 0 1 0 4,6 Z M4,6 L4,18 A8,2.8 0 0 0 20,18 L20,6 M4,12 A8,2.8 0 0 0 20,12",
		["keys"] = "M4,6 L20,6 A1.5,1.5 0 0 1 21.5,7.5 L21.5,16.5 A1.5,1.5 0 0 1 20,18 L4,18 A1.5,1.5 0 0 1 2.5,16.5 L2.5,7.5 A1.5,1.5 0 0 1 4,6 Z M6.5,10 L6.51,10 M10,10 L10.01,10 M13.5,10 L13.51,10 M17,10 L17.01,10 M8,14.2 L16,14.2",
		["folder"] = "M3,7 A1.5,1.5 0 0 1 4.5,5.5 L9,5.5 L11,8 L19.5,8 A1.5,1.5 0 0 1 21,9.5 L21,17.5 A1.5,1.5 0 0 1 19.5,19 L4.5,19 A1.5,1.5 0 0 1 3,17.5 Z M3,11 L21,11",
		["apps"] = "M5,4 L9,4 A1,1 0 0 1 10,5 L10,9 A1,1 0 0 1 9,10 L5,10 A1,1 0 0 1 4,9 L4,5 A1,1 0 0 1 5,4 Z M15,4 L19,4 A1,1 0 0 1 20,5 L20,9 A1,1 0 0 1 19,10 L15,10 A1,1 0 0 1 14,9 L14,5 A1,1 0 0 1 15,4 Z M5,14 L9,14 A1,1 0 0 1 10,15 L10,19 A1,1 0 0 1 9,20 L5,20 A1,1 0 0 1 4,19 L4,15 A1,1 0 0 1 5,14 Z M17,13.5 L17,20.5 M13.5,17 L20.5,17",
		["photo"] = "M5,5 L19,5 A2,2 0 0 1 21,7 L21,17 A2,2 0 0 1 19,19 L5,19 A2,2 0 0 1 3,17 L3,7 A2,2 0 0 1 5,5 Z M3.5,16.5 L9,11 L13.5,15.5 L16,13 L20.5,17.5 M15.5,8.2 A1.4,1.4 0 1 1 15.49,8.2 Z",
		["gif"] = "M5,5 L19,5 A2,2 0 0 1 21,7 L21,17 A2,2 0 0 1 19,19 L5,19 A2,2 0 0 1 3,17 L3,7 A2,2 0 0 1 5,5 Z M10,9 L15,12 L10,15 Z M3,9 L5.5,9 M3,15 L5.5,15 M18.5,9 L21,9 M18.5,15 L21,15",
		["quote"] = "M5,18 C7.6,16.8 9.5,14.6 9.5,11 L9.5,7 L5,7 L5,11 L9,11 M14,18 C16.6,16.8 18.5,14.6 18.5,11 L18.5,7 L14,7 L14,11 L18,11",
		["dice"] = "M6,4 L18,4 A2,2 0 0 1 20,6 L20,18 A2,2 0 0 1 18,20 L6,20 A2,2 0 0 1 4,18 L4,6 A2,2 0 0 1 6,4 Z M8.5,8.5 L8.51,8.5 M12,12 L12.01,12 M15.5,15.5 L15.51,15.5 M15.5,8.5 L15.51,8.5 M8.5,15.5 L8.51,15.5",
		["currency"] = "M12,3 A9,9 0 1 1 11.99,3 Z M10,16.5 L10,7.5 L13.2,7.5 A2.4,2.4 0 0 1 13.2,12.3 L8.5,12.3 M8.5,14.5 L13.5,14.5",
		["moon"] = "M19.5,14.5 A8.3,8.3 0 1 1 9.5,4.5 A6.6,6.6 0 0 0 19.5,14.5 Z",
		["weekday"] = "M3,10 L21,10 M5,14 L7,14 M9,14 L11,14 M13,14 L15,14 M17,14 L19,14",
		["faceit"] = "M20,4 L20,20 L15.5,15.5 L4,15.5 Z M20,4 L9,15.5",
		["ping"] = "M5,19 L5,15.5 M9.5,19 L9.5,12 M14,19 L14,8.5 M18.5,19 L18.5,5",
		["pet"] = "M12,12.5 C9,12.5 6.4,15.6 6.9,18.3 C7.4,20.6 10,19.9 12,19.9 C14,19.9 16.6,20.6 17.1,18.3 C17.6,15.6 15,12.5 12,12.5 Z M4.2,10.5 A1.9,1.9 0 1 0 8,10.5 A1.9,1.9 0 1 0 4.2,10.5 Z M7.6,6.2 A1.9,1.9 0 1 0 11.4,6.2 A1.9,1.9 0 1 0 7.6,6.2 Z M12.6,6.2 A1.9,1.9 0 1 0 16.4,6.2 A1.9,1.9 0 1 0 12.6,6.2 Z M16,10.5 A1.9,1.9 0 1 0 19.8,10.5 A1.9,1.9 0 1 0 16,10.5 Z"
	};

	private static readonly Dictionary<string, Geometry> Cache = new Dictionary<string, Geometry>();

	private static Geometry Geo(string type)
	{
		if (Cache.TryGetValue(type, out var value))
		{
			return value;
		}
		value = Geometry.Parse(Paths.TryGetValue(type, out var value2) ? value2 : Paths["apps"]);
		value.Freeze();
		Cache[type] = value;
		return value;
	}

	private static Color Mix(Color a, Color b, double t)
	{
		return Color.FromRgb((byte)((double)(int)a.R + (double)(b.R - a.R) * t), (byte)((double)(int)a.G + (double)(b.G - a.G) * t), (byte)((double)(int)a.B + (double)(b.B - a.B) * t));
	}

	public static FrameworkElement Make(WidgetInfo info, double size)
	{
		Color a = ThemeManager.C(info.Color);
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush(Mix(a, Colors.White, 0.28), Mix(a, Colors.Black, 0.22), new Point(0.0, 0.0), new Point(1.0, 1.0));
		linearGradientBrush.Freeze();
		LinearGradientBrush linearGradientBrush2 = new LinearGradientBrush(Color.FromArgb(70, byte.MaxValue, byte.MaxValue, byte.MaxValue), Color.FromArgb(0, byte.MaxValue, byte.MaxValue, byte.MaxValue), new Point(0.5, 0.0), new Point(0.5, 0.6));
		linearGradientBrush2.Freeze();
		Path element = new Path
		{
			Data = Geo(info.Type),
			Stroke = Brushes.White,
			StrokeThickness = 2.0,
			StrokeStartLineCap = PenLineCap.Round,
			StrokeEndLineCap = PenLineCap.Round,
			StrokeLineJoin = PenLineJoin.Round
		};
		Grid child = new Grid
		{
			Width = 24.0,
			Height = 24.0,
			Children = { (UIElement)element }
		};
		CornerRadius cornerRadius = new CornerRadius(size * 0.3);
		return new Grid
		{
			Width = size,
			Height = size,
			IsHitTestVisible = false,
			Children = 
			{
				(UIElement)new Border
				{
					CornerRadius = cornerRadius,
					Background = linearGradientBrush
				},
				(UIElement)new Border
				{
					CornerRadius = cornerRadius,
					Background = linearGradientBrush2
				},
				(UIElement)new Viewbox
				{
					Width = size * 0.6,
					Height = size * 0.6,
					Child = child
				}
			}
		};
	}
}
