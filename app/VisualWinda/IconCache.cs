using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace VisualWinda;

public static class IconCache
{
	private static readonly Dictionary<string, ImageSource> Cache = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, ImageSource> Letters = new Dictionary<string, ImageSource>();

	public static ImageSource ForFile(string path)
	{
		if (string.IsNullOrEmpty(path))
		{
			return null;
		}
		if (Cache.TryGetValue(path, out var value))
		{
			return value;
		}
		ImageSource imageSource = null;
		try
		{
			if (path.StartsWith("shell:", StringComparison.OrdinalIgnoreCase))
			{
				imageSource = ShellIcons.Get(path);
			}
			else if (path.StartsWith("steam://", StringComparison.OrdinalIgnoreCase))
			{
				imageSource = SteamIcon(path);
			}
			else
			{
				if (!File.Exists(path))
				{
					goto IL_006f;
				}
				ImageSource imageSource2 = FromShortcut(path) ?? ShellIcons.Get(path);
				if (imageSource2 == null)
				{
					goto IL_006f;
				}
				imageSource = imageSource2;
			}
			goto end_IL_001d;
			IL_006f:
			if (File.Exists(path))
			{
				using Icon icon = Icon.ExtractAssociatedIcon(path);
				if (icon != null)
				{
					BitmapSource bitmapSource = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
					bitmapSource.Freeze();
					imageSource = bitmapSource;
				}
			}
			end_IL_001d:;
		}
		catch
		{
		}
		if (imageSource != null)
		{
			Cache[path] = imageSource;
		}
		return imageSource;
	}

	private static ImageSource FromShortcut(string path)
	{
		if (!path.EndsWith(".url", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		string text = File.ReadLines(path).FirstOrDefault((string l) => l.StartsWith("IconFile=", StringComparison.OrdinalIgnoreCase))?.Substring(9).Trim();
		if (string.IsNullOrEmpty(text) || !File.Exists(text))
		{
			return null;
		}
		if (!text.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
		{
			return ShellIcons.Get(text);
		}
		return FromIco(text);
	}

	private static ImageSource FromIco(string ico)
	{
		try
		{
			using FileStream bitmapStream = File.OpenRead(ico);
			ReadOnlyCollection<BitmapFrame> frames = new IconBitmapDecoder(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames;
			WriteableBitmap writeableBitmap = new WriteableBitmap(new FormatConvertedBitmap((from f in frames
				where f.PixelWidth >= 48
				orderby f.PixelWidth, f.Format.BitsPerPixel descending
				select f).FirstOrDefault() ?? (from f in frames
				orderby f.PixelWidth descending, f.Format.BitsPerPixel descending
				select f).First(), PixelFormats.Bgra32, null, 0.0));
			writeableBitmap.Freeze();
			return writeableBitmap;
		}
		catch
		{
			return null;
		}
	}

	private static ImageSource SteamIcon(string path)
	{
		string text = path.Split('/').Last();
		string text2 = Registry.GetValue("HKEY_CURRENT_USER\\Software\\Valve\\Steam", "SteamPath", null) as string;
		if (string.IsNullOrEmpty(text2) || !text.All(char.IsDigit))
		{
			return null;
		}
		string path2 = Path.Combine(text2.Replace('/', '\\'), "appcache", "librarycache");
		string text3 = Path.Combine(path2, text + "_icon.jpg");
		if (!File.Exists(text3))
		{
			text3 = (Directory.Exists(Path.Combine(path2, text)) ? Directory.EnumerateFiles(Path.Combine(path2, text), "*.jpg").FirstOrDefault((string f) => Path.GetFileNameWithoutExtension(f).Length == 40) : null);
		}
		if (text3 == null)
		{
			return null;
		}
		BitmapImage bitmapImage = new BitmapImage();
		bitmapImage.BeginInit();
		bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
		bitmapImage.UriSource = new Uri(text3);
		bitmapImage.EndInit();
		bitmapImage.Freeze();
		return bitmapImage;
	}

	public static ImageSource Letter(string name)
	{
		string text = (name ?? "").Trim();
		string text2 = ((text != null && text.Length > 0) ? char.ToUpperInvariant(text[0]).ToString() : "?");
		if (Letters.TryGetValue(text2, out var value))
		{
			return value;
		}
		string[] array = new string[7] { "#5E5CE6", "#0A84FF", "#30B0C7", "#34A853", "#FF9F0A", "#FF6482", "#BF5AF2" };
		DrawingVisual drawingVisual = new DrawingVisual();
		using (DrawingContext drawingContext = drawingVisual.RenderOpen())
		{
			drawingContext.DrawRoundedRectangle(new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(array[text2[0] % array.Length])), null, new Rect(2.0, 2.0, 60.0, 60.0), 15.0, 15.0);
			FormattedText formattedText = new FormattedText(text2, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(new System.Windows.Media.FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 34.0, System.Windows.Media.Brushes.White, 1.0);
			drawingContext.DrawText(formattedText, new System.Windows.Point(32.0 - formattedText.Width / 2.0, 32.0 - formattedText.Height / 2.0));
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(64, 64, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(drawingVisual);
		renderTargetBitmap.Freeze();
		return Letters[text2] = renderTargetBitmap;
	}
}
