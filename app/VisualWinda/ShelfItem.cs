using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VisualWinda;

public sealed class ShelfItem
{
	private ImageSource _thumb;

	public string Path { get; set; }

	public string Source { get; set; } = "";


	public DateTime Added { get; set; } = DateTime.Now;


	public string Name => System.IO.Path.GetFileName(Path);

	private string Ext => System.IO.Path.GetExtension(Path).TrimStart('.').ToLowerInvariant();

	public bool IsImage
	{
		get
		{
			bool flag;
			switch (Ext)
			{
			case "jpg":
			case "jpeg":
			case "png":
			case "gif":
			case "bmp":
			case "webp":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (!flag)
			{
				return Ext == "heic";
			}
			return true;
		}
	}

	public string ExtText
	{
		get
		{
			if (!Directory.Exists(Path))
			{
				if (Ext.Length != 0)
				{
					return Ext.ToUpperInvariant();
				}
				return "ФАЙЛ";
			}
			return "ПАПКА";
		}
	}

	public string Meta
	{
		get
		{
			string text = ((Added.Date == DateTime.Today) ? Added.ToString("HH:mm") : ((Added.Date == DateTime.Today.AddDays(-1.0)) ? "вчера" : Added.ToString("d MMM", Loc.Culture)));
			if (!string.IsNullOrEmpty(Source))
			{
				return Source + " · " + text;
			}
			return text;
		}
	}

	public Brush Color
	{
		get
		{
			string value;
			if (Directory.Exists(Path))
			{
				value = "#FFB020";
			}
			else
			{
				string text;
				switch (Ext)
				{
				case "pdf":
					text = "#FF453A";
					break;
				case "rtf":
				case "doc":
				case "docx":
					text = "#0A84FF";
					break;
				case "xls":
				case "csv":
				case "xlsx":
					text = "#30D158";
					break;
				case "ppt":
				case "key":
				case "pptx":
					text = "#FF9F0A";
					break;
				case "zip":
				case "rar":
				case "7z":
					text = "#8E8E93";
					break;
				case "mov":
				case "mkv":
				case "mp4":
				case "avi":
					text = "#BF5AF2";
					break;
				case "wav":
				case "mp3":
				case "m4a":
				case "flac":
					text = "#FF375F";
					break;
				case "txt":
				case "json":
				case "md":
					text = "#64D2FF";
					break;
				case "msi":
				case "exe":
					text = "#5E5CE6";
					break;
				default:
					text = "#636366";
					break;
				}
				value = text;
			}
			SolidColorBrush solidColorBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));
			solidColorBrush.Freeze();
			return solidColorBrush;
		}
	}

	public ImageSource Thumb
	{
		get
		{
			if (_thumb != null || !IsImage || Ext == "heic")
			{
				return _thumb;
			}
			try
			{
				BitmapImage bitmapImage = new BitmapImage();
				bitmapImage.BeginInit();
				bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
				bitmapImage.DecodePixelWidth = 240;
				bitmapImage.UriSource = new Uri(Path);
				bitmapImage.EndInit();
				bitmapImage.Freeze();
				_thumb = bitmapImage;
			}
			catch
			{
			}
			return _thumb;
		}
	}

	public Visibility ThumbVisible
	{
		get
		{
			if (!IsImage || Thumb == null)
			{
				return Visibility.Collapsed;
			}
			return Visibility.Visible;
		}
	}

	public Visibility DocVisible
	{
		get
		{
			if (!IsImage || Thumb == null)
			{
				return Visibility.Visible;
			}
			return Visibility.Collapsed;
		}
	}

	public string Info
	{
		get
		{
			try
			{
				if (Directory.Exists(Path))
				{
					return "Папка";
				}
				return Fmt.Size(new FileInfo(Path).Length) + " · " + System.IO.Path.GetExtension(Path).TrimStart('.').ToUpperInvariant();
			}
			catch
			{
				return "Файл не найден";
			}
		}
	}

	public ImageSource Icon => IconCache.ForFile(Path);
}
