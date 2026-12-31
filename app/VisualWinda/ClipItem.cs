using System;
using System.Windows.Media.Imaging;

namespace VisualWinda;

public sealed class ClipItem
{
	public string Text { get; set; }

	public BitmapSource Image { get; set; }

	public byte[] Full { get; set; }

	public DateTime Time { get; set; } = DateTime.Now;


	public bool IsImage => Image != null;

	public string Preview
	{
		get
		{
			if (!IsImage)
			{
				return (Text ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
			}
			return "Изображение";
		}
	}

	public string TimeText => Time.ToString("HH:mm");
}
