using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;
using ZXing;
using ZXing.Common;

namespace VisualWinda;

public sealed class ScreenTools
{
	public static string ScreenshotsDir
	{
		get
		{
			string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots");
			Directory.CreateDirectory(text);
			return text;
		}
	}

	public void SnipArea()
	{
		if (Pro.ScreenshotEditorOn)
		{
			ShotEditorWindow.Start();
		}
		else
		{
			Open("ms-screenclip:");
		}
	}

	public void FullScreen()
	{
		try
		{
			Rectangle area = CaptureArea.Bounds(Settings.Current.ShotScreen);
			using Bitmap bitmap = new Bitmap(area.Width, area.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				graphics.CopyFromScreen(area.Left, area.Top, 0, 0, area.Size);
			}
			new FlashWindow(area).Show();
			string path = Path.Combine(ScreenshotsDir, $"Visual Winda {DateTime.Now:yyyy-MM-dd HH-mm-ss}.png");
			bitmap.Save(path, ImageFormat.Png);
			Hub.Clipboard.SetImage(bitmap);
			BitmapSource thumb = ClipboardService.ToBitmapSource(bitmap, 240);
			Hub.Island.ShowActivity(null, "#BF7BFF", "Скриншот готов · нажмите, чтобы открыть", "Скопирован в буфер · Картинки › Screenshots", delegate
			{
				Open(path);
			}, 4.5, force: false, null, eyes: false, thumb);
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	public void TextFromScreen()
	{
		if (!Pro.Require("Текст с экрана"))
		{
			return;
		}
		RegionSelectWindow regionSelectWindow = new RegionSelectWindow("Выделите область с текстом", async delegate(Bitmap bmp)
		{
			try
			{
				Hub.Island.ShowActivity("\ue8d2", "#FF9F0A", "Распознаю текст…", null, null, 6.0);
				string text = await Ocr(bmp);
				if (string.IsNullOrWhiteSpace(text))
				{
					Hub.Island.ShowActivity("\ue8d2", "#FF9F0A", "Текст не найден", "Попробуйте выделить крупнее", null, 3.0, force: true);
				}
				else
				{
					Hub.Clipboard.SetText(text);
					Hub.Island.OcrP.SetText(text);
					Hub.Island.Expand(Hub.Island.OcrP);
				}
			}
			catch (Exception ex)
			{
				Log.Write(ex);
			}
			finally
			{
				bmp.Dispose();
			}
		});
		regionSelectWindow.Show();
		regionSelectWindow.Activate();
	}

	public void QrToPhone()
	{
		if (!Pro.Require("Файлы на телефон и с телефона"))
		{
			return;
		}
		try
		{
			if (Clipboard.ContainsFileDropList())
			{
				string[] array = Clipboard.GetFileDropList().Cast<string>().Where(File.Exists)
					.ToArray();
				if (array.Length != 0)
				{
					Hub.Island.SharePhone(array);
					return;
				}
			}
		}
		catch
		{
		}
		string text = null;
		try
		{
			if (Clipboard.ContainsText())
			{
				text = Clipboard.GetText().Trim();
			}
		}
		catch
		{
		}
		if (string.IsNullOrEmpty(text))
		{
			Hub.Island.ReceiveFromPhone();
			return;
		}
		if (text.Length > 1500)
		{
			text = text.Substring(0, 1500);
		}
		Hub.Island.QrP.SetText(text);
		Hub.Island.Expand(Hub.Island.QrP);
	}

	public void RecordScreen()
	{
		Hub.Recorder.Toggle();
	}

	public void CleanClipboardText()
	{
		try
		{
			if (!Clipboard.ContainsText())
			{
				Hub.Island.Collapse();
				Hub.Island.ShowActivity("\ue75c", "#64D2FF", "Сначала скопируйте текст", "Потом нажмите «Чистый текст» ещё раз", null, 3.5);
				return;
			}
			string text = TextTools.Clean(Clipboard.GetText());
			Hub.Clipboard.SetText(text);
			Hub.Island.Expand(Hub.Island.ClipP);
			Hub.Island.ClipP.ShowText(text);
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private static string Short(string s)
	{
		s = s.Replace("\r", " ").Replace("\n", " ");
		if (s.Length <= 60)
		{
			return s;
		}
		return s.Substring(0, 60) + "…";
	}

	public static async Task<string> Ocr(Bitmap bmp)
	{
		using MemoryStream ms = new MemoryStream();
		Bitmap bitmap = bmp;
		if (bmp.Width < 800)
		{
			double num = Math.Min(3.0, 1200.0 / (double)bmp.Width);
			bitmap = new Bitmap(bmp, (int)((double)bmp.Width * num), (int)((double)bmp.Height * num));
		}
		int maxImageDimension = (int)OcrEngine.MaxImageDimension;
		if (bitmap.Width > maxImageDimension || bitmap.Height > maxImageDimension)
		{
			double num2 = Math.Min((double)maxImageDimension / (double)bitmap.Width, (double)maxImageDimension / (double)bitmap.Height);
			bitmap = new Bitmap(bitmap, (int)((double)bitmap.Width * num2), (int)((double)bitmap.Height * num2));
		}
		bitmap.Save(ms, ImageFormat.Png);
		using InMemoryRandomAccessStream ras = new InMemoryRandomAccessStream();
		using (DataWriter dw = new DataWriter(ras))
		{
			dw.WriteBytes(ms.ToArray());
			await dw.StoreAsync();
			dw.DetachStream();
		}
		ras.Seek(0uL);
		using SoftwareBitmap sb = await (await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(ras)).GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
		OcrEngine ocrEngine = OcrEngine.TryCreateFromUserProfileLanguages() ?? OcrEngine.TryCreateFromLanguage(new Language("en-US"));
		if (ocrEngine == null)
		{
			return "";
		}
		return string.Join("\n", (await ocrEngine.RecognizeAsync(sb)).Lines.Select((OcrLine l) => l.Text));
	}

	public static string DecodeQr(Bitmap bmp)
	{
		using Bitmap bitmap = new Bitmap(bmp.Width, bmp.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
		using (Graphics graphics = Graphics.FromImage(bitmap))
		{
			graphics.DrawImage(bmp, 0, 0, bmp.Width, bmp.Height);
		}
		BitmapData bitmapData = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
		byte[] array = new byte[bitmapData.Stride * bitmap.Height];
		Marshal.Copy(bitmapData.Scan0, array, 0, array.Length);
		bitmap.UnlockBits(bitmapData);
		RGBLuminanceSource luminanceSource = new RGBLuminanceSource(array, bitmap.Width, bitmap.Height, RGBLuminanceSource.BitmapFormat.BGRA32);
		return new BarcodeReaderGeneric
		{
			AutoRotate = true,
			Options = new DecodingOptions
			{
				TryHarder = true,
				PossibleFormats = new List<BarcodeFormat>
				{
					BarcodeFormat.QR_CODE,
					BarcodeFormat.DATA_MATRIX,
					BarcodeFormat.AZTEC
				}
			}
		}.Decode(luminanceSource)?.Text;
	}

	public void PickColor()
	{
		new ColorPickerWindow().Show();
	}

	public static void Open(string target)
	{
		try
		{
			if (target.StartsWith("explorer.exe ", StringComparison.OrdinalIgnoreCase))
			{
				Process.Start(new ProcessStartInfo("explorer.exe", target.Substring("explorer.exe ".Length))
				{
					UseShellExecute = true
				});
			}
			else
			{
				Process.Start(new ProcessStartInfo(target)
				{
					UseShellExecute = true
				});
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	public static bool IsImage(string path)
	{
		string text = Path.GetExtension(path).ToLowerInvariant();
		if (text != null)
		{
			int length = text.Length;
			if (length != 4)
			{
				if (length == 5)
				{
					char c = text[1];
					if (c != 'j')
					{
						if (c != 't')
						{
							if (c == 'w' && text == ".webp")
							{
								goto IL_00e5;
							}
						}
						else if (text == ".tiff")
						{
							goto IL_00e5;
						}
					}
					else if (text == ".jpeg")
					{
						goto IL_00e5;
					}
				}
			}
			else
			{
				char c = text[1];
				if ((uint)c <= 103u)
				{
					if (c != 'b')
					{
						if (c == 'g' && text == ".gif")
						{
							goto IL_00e5;
						}
					}
					else if (text == ".bmp")
					{
						goto IL_00e5;
					}
				}
				else if (c != 'j')
				{
					if (c != 'p')
					{
						if (c == 't' && text == ".tif")
						{
							goto IL_00e5;
						}
					}
					else if (text == ".png")
					{
						goto IL_00e5;
					}
				}
				else if (text == ".jpg")
				{
					goto IL_00e5;
				}
			}
		}
		return false;
		IL_00e5:
		return true;
	}

	private static BitmapSource LoadUpright(string path)
	{
		using FileStream bitmapStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
		System.Windows.Media.Imaging.BitmapFrame bitmapFrame = System.Windows.Media.Imaging.BitmapDecoder.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
		int num = 1;
		try
		{
			if (bitmapFrame.Metadata is BitmapMetadata bitmapMetadata)
			{
				string[] array = new string[2] { "/app1/ifd/{ushort=274}", "/ifd/{ushort=274}" };
				foreach (string query in array)
				{
					if (bitmapMetadata.ContainsQuery(query))
					{
						num = System.Convert.ToInt32(bitmapMetadata.GetQuery(query));
						break;
					}
				}
			}
		}
		catch
		{
		}
		BitmapSource bitmapSource = bitmapFrame;
		if (num > 1 && num <= 8)
		{
			Matrix identity = Matrix.Identity;
			if ((num == 2 || num == 5 || num == 7) ? true : false)
			{
				identity.Scale(-1.0, 1.0);
			}
			if (num == 4)
			{
				identity.Scale(1.0, -1.0);
			}
			int i;
			switch (num)
			{
			case 3:
				i = 180;
				break;
			case 5:
			case 8:
				i = 270;
				break;
			case 6:
			case 7:
				i = 90;
				break;
			default:
				i = 0;
				break;
			}
			identity.Rotate(i);
			bitmapSource = new TransformedBitmap(bitmapFrame, new MatrixTransform(identity));
		}
		bitmapSource.Freeze();
		return bitmapSource;
	}

	private static BitmapSource OnWhite(BitmapSource src, double k)
	{
		int num = Math.Max(1, (int)Math.Round((double)src.PixelWidth * k));
		int num2 = Math.Max(1, (int)Math.Round((double)src.PixelHeight * k));
		DrawingVisual drawingVisual = new DrawingVisual();
		RenderOptions.SetBitmapScalingMode(drawingVisual, BitmapScalingMode.HighQuality);
		using (DrawingContext drawingContext = drawingVisual.RenderOpen())
		{
			Rect rectangle = new Rect(0.0, 0.0, num, num2);
			drawingContext.DrawRectangle(System.Windows.Media.Brushes.White, null, rectangle);
			drawingContext.DrawImage(src, rectangle);
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(num, num2, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(drawingVisual);
		renderTargetBitmap.Freeze();
		return renderTargetBitmap;
	}

	private static void SaveAs(BitmapSource src, System.Windows.Media.Imaging.BitmapEncoder enc, string path)
	{
		enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(src));
		using FileStream stream = File.Create(path);
		enc.Save(stream);
	}

	public static Bitmap LoadBitmap(string path)
	{
		MemoryStream memoryStream = new MemoryStream();
		PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
		pngBitmapEncoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(LoadUpright(path)));
		pngBitmapEncoder.Save(memoryStream);
		memoryStream.Position = 0L;
		return new Bitmap(memoryStream);
	}

	public static string Compress(string path)
	{
		BitmapSource bitmapSource = LoadUpright(path);
		double k = Math.Min(1.0, 2560.0 / (double)Math.Max(bitmapSource.PixelWidth, bitmapSource.PixelHeight));
		MemoryStream memoryStream = new MemoryStream();
		JpegBitmapEncoder jpegBitmapEncoder = new JpegBitmapEncoder();
		jpegBitmapEncoder.QualityLevel = 78;
		jpegBitmapEncoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(OnWhite(bitmapSource, k)));
		jpegBitmapEncoder.Save(memoryStream);
		if (memoryStream.Length >= new FileInfo(path).Length)
		{
			return null;
		}
		string text = Unique(Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + " (сжато).jpg"));
		File.WriteAllBytes(text, memoryStream.ToArray());
		return text;
	}

	public static string Convert(string path, string ext)
	{
		BitmapSource src = LoadUpright(path);
		string text = Unique(Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + ext));
		if (ext == ".jpg")
		{
			SaveAs(OnWhite(src, 1.0), new JpegBitmapEncoder
			{
				QualityLevel = 92
			}, text);
		}
		else
		{
			SaveAs(src, new PngBitmapEncoder(), text);
		}
		return text;
	}

	private static string Unique(string path)
	{
		if (!File.Exists(path))
		{
			return path;
		}
		string directoryName = Path.GetDirectoryName(path);
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
		string extension = Path.GetExtension(path);
		int num = 2;
		string text;
		while (true)
		{
			text = Path.Combine(directoryName, $"{fileNameWithoutExtension} {num}{extension}");
			if (!File.Exists(text))
			{
				break;
			}
			num++;
		}
		return text;
	}
}
