using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VisualWinda;

public static class WeekCard
{
	private static readonly CultureInfo Ru = Loc.Culture;

	private const double W = 1080.0;

	private const double H = 1920.0;

	private static readonly System.Windows.Media.Color Bg = C("#0F1014");

	private static readonly System.Windows.Media.Color Card = C("#1A1B21");

	private static readonly System.Windows.Media.Color Fg = C("#F4F5F7");

	private static readonly System.Windows.Media.Color Dim = C("#9A9DA8");

	private static readonly System.Windows.Media.Color Faint = C("#62656F");

	private static readonly System.Windows.Media.Color Accent = C("#FF9F0A");

	private static readonly System.Windows.Media.FontFamily Font = new System.Windows.Media.FontFamily("Segoe UI Variable Display, Segoe UI");

	public static bool HasData => Week().Sum((DateTime d) => ScreenTime.Total(d).TotalMinutes) >= 30.0;

	private static System.Windows.Media.Color C(string hex)
	{
		return (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex);
	}

	private static SolidColorBrush B(System.Windows.Media.Color c)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush(c);
		solidColorBrush.Freeze();
		return solidColorBrush;
	}

	public static DateTime[] Week()
	{
		DateTime[] array = new DateTime[7];
		for (int i = 0; i < 7; i++)
		{
			array[i] = DateTime.Today.AddDays(i - 6);
		}
		return array;
	}

	private static string Range(DateTime a, DateTime b)
	{
		if (a.Month == b.Month)
		{
			return $"{a.Day}–{b.Day} {Gen(b)}";
		}
		return $"{a.Day} {Gen(a)} – {b.Day} {Gen(b)}";
	}

	private static string Gen(DateTime d)
	{
		return d.ToString("d MMMM", Ru).Split(' ').Last();
	}

	private static string Hm(TimeSpan t)
	{
		int num = (int)t.TotalHours;
		int minutes = t.Minutes;
		if (num > 0)
		{
			if (minutes > 0)
			{
				return $"{num} ч {minutes} мин";
			}
			return $"{num} ч";
		}
		return $"{minutes} мин";
	}

	private static TextBlock T(string s, double size, System.Windows.Media.Color c, FontWeight? w = null, double top = 0.0)
	{
		return new TextBlock
		{
			Text = Loc.T(s),
			FontSize = size,
			Foreground = B(c),
			FontFamily = Font,
			FontWeight = (w ?? FontWeights.Normal),
			Margin = new Thickness(0.0, top, 0.0, 0.0),
			TextTrimming = TextTrimming.CharacterEllipsis
		};
	}

	private static Border Box(UIElement child, double bottom = 28.0)
	{
		return new Border
		{
			Background = B(Card),
			CornerRadius = new CornerRadius(40.0),
			Padding = new Thickness(52.0, 44.0, 52.0, 44.0),
			Margin = new Thickness(0.0, 0.0, 0.0, bottom),
			Child = child
		};
	}

	public static BitmapSource Render()
	{
		DateTime[] array = Week();
		TimeSpan[] array2 = array.Select(ScreenTime.Total).ToArray();
		TimeSpan t2 = TimeSpan.FromTicks(array2.Sum((TimeSpan t) => t.Ticks));
		int num = array2.Count((TimeSpan t) => t.TotalMinutes >= 5.0);
		Typing.Day[] source = array.Select(Typing.For).ToArray();
		long num2 = source.Sum((Typing.Day d) => d.Keys);
		long num3 = source.Sum((Typing.Day d) => d.Clicks);
		int num4 = (from d in source
			select d.BestCpm into c
			where c <= 900
			select c).DefaultIfEmpty(0).Max();
		int num5 = source.Sum((Typing.Day d) => d.Songs);
		(string, int) tuple = (from p in source.SelectMany((Typing.Day d) => d.Artists)
			group p by p.Key into g
			select (Key: g.Key, n: g.Sum((KeyValuePair<string, int> p) => p.Value)) into p
			orderby p.n descending
			select p).FirstOrDefault();
		(string, int) tuple2 = (from p in source.SelectMany((Typing.Day d) => d.Games)
			where !Friends.NotAGame(p.Key)
			group p by p.Key into g
			select (Key: g.Key, s: g.Sum((KeyValuePair<string, int> p) => p.Value)) into p
			orderby p.s descending
			select p).FirstOrDefault();
		List<(string, string, TimeSpan)> list = (from u in array.SelectMany(ScreenTime.Day)
			group u by u.Key into g
			select (name: g.First().Name, path: g.First().Path, time: TimeSpan.FromTicks(g.Sum((ScreenTime.Usage u) => u.Time.Ticks))) into a
			orderby a.time descending
			select a).Take(3).ToList();
		Grid grid = new Grid
		{
			Width = 1080.0,
			Height = 1920.0,
			Background = B(Bg)
		};
		grid.Children.Add(new Border
		{
			Background = new RadialGradientBrush(System.Windows.Media.Color.FromArgb(70, Accent.R, Accent.G, Accent.B), System.Windows.Media.Color.FromArgb(0, Accent.R, Accent.G, Accent.B))
			{
				Center = new System.Windows.Point(0.85, 0.02),
				GradientOrigin = new System.Windows.Point(0.85, 0.02),
				RadiusX = 0.8,
				RadiusY = 0.45
			}
		});
		grid.RowDefinitions.Add(new RowDefinition());
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(64.0, 64.0, 64.0, 0.0)
		};
		grid.Children.Add(stackPanel);
		stackPanel.Children.Add(T("Visual Winda · итоги недели", 34.0, Dim));
		stackPanel.Children.Add(T("Моя неделя за компом", 76.0, Fg, FontWeights.SemiBold, 10.0));
		stackPanel.Children.Add(T(Range(array[0], array[6]), 38.0, Dim, null, 4.0));
		StackPanel stackPanel2 = new StackPanel();
		stackPanel2.Children.Add(T("За компьютером", 34.0, Dim));
		stackPanel2.Children.Add(T(Hm(t2), 104.0, Fg, FontWeights.Bold, 2.0));
		if (num > 0)
		{
			stackPanel2.Children.Add(T("в среднем " + Hm(TimeSpan.FromTicks(t2.Ticks / num)) + " в день", 34.0, Dim));
		}
		Grid grid2 = new Grid
		{
			Height = 160.0,
			Margin = new Thickness(0.0, 24.0, 0.0, 0.0)
		};
		double num6 = Math.Max(1.0, array2.Max((TimeSpan t) => t.TotalMinutes));
		for (int i = 0; i < 7; i++)
		{
			grid2.ColumnDefinitions.Add(new ColumnDefinition());
			Grid grid3 = new Grid();
			grid3.RowDefinitions.Add(new RowDefinition());
			grid3.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			bool flag = i == 6;
			Border element = new Border
			{
				Width = 64.0,
				CornerRadius = new CornerRadius(16.0),
				VerticalAlignment = VerticalAlignment.Bottom,
				Height = Math.Max(10.0, 108.0 * array2[i].TotalMinutes / num6),
				Background = B(flag ? Accent : C("#34363F"))
			};
			grid3.Children.Add(element);
			TextBlock textBlock = T(array[i].ToString("ddd", Ru), 30.0, flag ? Fg : Faint, null, 12.0);
			textBlock.HorizontalAlignment = HorizontalAlignment.Center;
			Grid.SetRow(textBlock, 1);
			grid3.Children.Add(textBlock);
			Grid.SetColumn(grid3, i);
			grid2.Children.Add(grid3);
		}
		stackPanel2.Children.Add(grid2);
		Border border = Box(stackPanel2);
		border.Margin = new Thickness(0.0, 36.0, 0.0, 24.0);
		stackPanel.Children.Add(border);
		if (list.Count > 0)
		{
			StackPanel stackPanel3 = new StackPanel();
			stackPanel3.Children.Add(T("Больше всего времени", 34.0, Dim));
			foreach (var item in list)
			{
				Grid grid4 = new Grid
				{
					Margin = new Thickness(0.0, 20.0, 0.0, 0.0)
				};
				grid4.ColumnDefinitions.Add(new ColumnDefinition
				{
					Width = new GridLength(84.0)
				});
				grid4.ColumnDefinitions.Add(new ColumnDefinition());
				grid4.ColumnDefinitions.Add(new ColumnDefinition
				{
					Width = GridLength.Auto
				});
				ImageSource imageSource = null;
				imageSource = BigIcon(item.Item2);
				if (imageSource != null)
				{
					grid4.Children.Add(new System.Windows.Controls.Image
					{
						Source = imageSource,
						Width = 60.0,
						Height = 60.0,
						HorizontalAlignment = HorizontalAlignment.Left
					});
				}
				else
				{
					grid4.Children.Add(new Border
					{
						Width = 60.0,
						Height = 60.0,
						CornerRadius = new CornerRadius(14.0),
						Background = B(C("#34363F")),
						HorizontalAlignment = HorizontalAlignment.Left
					});
				}
				TextBlock textBlock2 = T(Pretty(item.Item1), 42.0, Fg, FontWeights.SemiBold);
				textBlock2.VerticalAlignment = VerticalAlignment.Center;
				Grid.SetColumn(textBlock2, 1);
				grid4.Children.Add(textBlock2);
				TextBlock textBlock3 = T(Hm(item.Item3), 38.0, Dim);
				textBlock3.VerticalAlignment = VerticalAlignment.Center;
				textBlock3.Margin = new Thickness(20.0, 0.0, 0.0, 0.0);
				Grid.SetColumn(textBlock3, 2);
				grid4.Children.Add(textBlock3);
				stackPanel3.Children.Add(grid4);
			}
			stackPanel.Children.Add(Box(stackPanel3));
		}
		List<(string, string)> list2 = new List<(string, string)>();
		if (num2 > 0)
		{
			list2.Add((Typing.N(num2), "нажатий клавиш"));
		}
		if (tuple2.Item1 != null)
		{
			list2.Add((Hm(TimeSpan.FromSeconds(tuple2.Item2)), "в " + Pretty(tuple2.Item1)));
		}
		if (num5 > 0)
		{
			list2.Add((Typing.N(num5), (tuple.Item1 != null) ? ("треков, чаще всех " + tuple.Item1) : "треков послушал"));
		}
		if (num4 > 0)
		{
			list2.Add((num4.ToString(), "знаков в минуту печатал"));
		}
		if (num3 > 0)
		{
			list2.Add((Typing.N(num3), "кликов мышкой"));
		}
		if (list2.Count > 4)
		{
			list2.RemoveRange(4, list2.Count - 4);
		}
		if (list2.Count % 2 == 1 && list2.Count > 1)
		{
			list2.RemoveAt(list2.Count - 1);
		}
		Grid grid5 = new Grid();
		grid5.ColumnDefinitions.Add(new ColumnDefinition());
		grid5.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(28.0)
		});
		grid5.ColumnDefinitions.Add(new ColumnDefinition());
		for (int j = 0; j < list2.Count && j < 4; j++)
		{
			if (j % 2 == 0)
			{
				grid5.RowDefinitions.Add(new RowDefinition());
			}
			StackPanel obj = new StackPanel
			{
				Children = { (UIElement)T(list2[j].Item1, 60.0, Fg, FontWeights.Bold) }
			};
			TextBlock element2 = T(list2[j].Item2, 30.0, Dim, null, 2.0);
			obj.Children.Add(element2);
			Border border2 = Box(obj);
			border2.Padding = new Thickness(44.0, 30.0, 36.0, 32.0);
			border2.CornerRadius = new CornerRadius(36.0);
			if (list2.Count == 1)
			{
				Grid.SetColumnSpan(border2, 3);
			}
			Grid.SetRow(border2, j / 2);
			Grid.SetColumn(border2, j % 2 * 2);
			grid5.Children.Add(border2);
		}
		stackPanel.Children.Add(grid5);
		Grid grid6 = new Grid
		{
			VerticalAlignment = VerticalAlignment.Bottom,
			Margin = new Thickness(64.0, 0.0, 64.0, 52.0)
		};
		Grid.SetRow(grid6, 1);
		StackPanel stackPanel4 = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Bottom
		};
		stackPanel4.Children.Add(T("Остров для Windows", 34.0, Dim));
		stackPanel4.Children.Add(T("t.me/visualwinda", 46.0, Accent, FontWeights.SemiBold, 4.0));
		grid6.Children.Add(stackPanel4);
		string perchPet = Pro.PerchPet;
		if (perchPet != "none")
		{
			DrawingGroup drawingGroup = new DrawingGroup();
			using (DrawingContext drawingContext = drawingGroup.Open())
			{
				drawingContext.DrawRectangle(System.Windows.Media.Brushes.Transparent, null, new Rect(-6.0, -6.0, 76.0, 82.0));
				CatArt.Draw(drawingContext, CatArt.For(perchPet), CatState.Idle, 0.4, "sit", 0.5, 1.0);
			}
			drawingGroup.Freeze();
			grid6.Children.Add(new System.Windows.Controls.Image
			{
				Source = new DrawingImage(drawingGroup),
				Height = 140.0,
				HorizontalAlignment = HorizontalAlignment.Right,
				VerticalAlignment = VerticalAlignment.Bottom
			});
		}
		grid.Children.Add(grid6);
		grid.Measure(new System.Windows.Size(1080.0, 1920.0));
		grid.Arrange(new Rect(0.0, 0.0, 1080.0, 1920.0));
		grid.UpdateLayout();
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(1080, 1920, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(grid);
		renderTargetBitmap.Freeze();
		return renderTargetBitmap;
	}

	private static string Pretty(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return name;
		}
		string[] array = new string[6] { "-Win64-Shipping", "-Win32-Shipping", "_Win64_Shipping", "-Shipping", "_x64", "64" };
		foreach (string text in array)
		{
			if (name.EndsWith(text, StringComparison.OrdinalIgnoreCase) && name.Length > text.Length + 2)
			{
				name = name.Substring(0, name.Length - text.Length);
			}
		}
		if (name.EndsWith("Client", StringComparison.Ordinal) && name.Length > 8 && !name.Contains(' '))
		{
			name = name.Substring(0, name.Length - 6);
		}
		return name;
	}

	private static ImageSource BigIcon(string path)
	{
		try
		{
			if (!string.IsNullOrEmpty(path) && File.Exists(path))
			{
				using Icon icon = Icon.ExtractIcon(path, 0, 128);
				if (icon != null)
				{
					BitmapSource bitmapSource = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
					bitmapSource.Freeze();
					return bitmapSource;
				}
			}
		}
		catch
		{
		}
		return IconCache.ForFile(path);
	}

	public static string Save(BitmapSource bmp)
	{
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Visual Winda");
		Directory.CreateDirectory(text);
		string text2 = Path.Combine(text, "Итоги недели " + DateTime.Today.ToString("yyyy-MM-dd") + ".png");
		PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
		pngBitmapEncoder.Frames.Add(BitmapFrame.Create(bmp));
		using FileStream stream = File.Create(text2);
		pngBitmapEncoder.Save(stream);
		return text2;
	}

	public static void SaveTo(string path)
	{
		PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
		pngBitmapEncoder.Frames.Add(BitmapFrame.Create(Render()));
		using FileStream stream = File.Create(path);
		pngBitmapEncoder.Save(stream);
	}
}
