using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class ClipboardService
{
	private int _suppress;

	private DateTime _ownUntil;

	private DateTime _quietUntil;

	private readonly BlockingCollection<bool> _reads = new BlockingCollection<bool>();

	private Thread _reader;

	private uint _lastSeq;

	public ObservableCollection<ClipItem> History { get; } = new ObservableCollection<ClipItem>();


	public ObservableCollection<ShelfItem> Shelf { get; } = new ObservableCollection<ShelfItem>();


	public event Action<ClipItem> Copied;

	public void DebugCopied(ClipItem i)
	{
		this.Copied?.Invoke(i);
	}

	public void Attach(IntPtr hwnd)
	{
		Native.AddClipboardFormatListener(hwnd);
		HwndSource.FromHwnd(hwnd)?.AddHook(Hook);
		LoadShelf();
	}

	private IntPtr Hook(IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled)
	{
		if (msg == 797)
		{
			System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(Read), DispatcherPriority.Background);
		}
		return IntPtr.Zero;
	}

	public void Quiet(int ms)
	{
		_quietUntil = DateTime.Now.AddMilliseconds(ms);
	}

	[DllImport("user32.dll")]
	private static extern uint GetClipboardSequenceNumber();

	private void Read()
	{
		if (DateTime.Now < _quietUntil)
		{
			return;
		}
		if (_suppress > 0)
		{
			_suppress--;
			return;
		}
		if (_reader == null)
		{
			_reader = new Thread(ReadLoop)
			{
				IsBackground = true,
				Name = "VW clipboard"
			};
			_reader.SetApartmentState(ApartmentState.STA);
			_reader.Start();
		}
		_reads.Add(DateTime.Now < _ownUntil);
	}

	private void ReadLoop()
	{
		foreach (bool own in _reads.GetConsumingEnumerable())
		{
			try
			{
				uint clipboardSequenceNumber = GetClipboardSequenceNumber();
				if (clipboardSequenceNumber != 0 && clipboardSequenceNumber == _lastSeq)
				{
					continue;
				}
				ClipItem item = ReadNow();
				_lastSeq = clipboardSequenceNumber;
				if (item != null)
				{
					System.Windows.Application.Current?.Dispatcher.BeginInvoke((Action)delegate
					{
						Add(item, own);
					}, DispatcherPriority.Background);
				}
			}
			catch (Exception ex)
			{
				Log.Write(ex);
			}
		}
	}

	private static bool IsSecret()
	{
		if (System.Windows.Clipboard.ContainsData("ExcludeClipboardContentFromMonitorProcessing") || System.Windows.Clipboard.ContainsData("Clipboard Viewer Ignore"))
		{
			return true;
		}
		if (!System.Windows.Clipboard.ContainsData("CanIncludeInClipboardHistory"))
		{
			return false;
		}
		try
		{
			return System.Windows.Clipboard.GetData("CanIncludeInClipboardHistory") is MemoryStream memoryStream && memoryStream.Length >= 4 && BitConverter.ToInt32(memoryStream.ToArray(), 0) == 0;
		}
		catch (ExternalException)
		{
			throw;
		}
		catch
		{
			return false;
		}
	}

	private static ClipItem ReadNow()
	{
		for (int i = 0; i < 5; i++)
		{
			try
			{
				if (IsSecret())
				{
					return null;
				}
				if (System.Windows.Clipboard.ContainsText())
				{
					string text = System.Windows.Clipboard.GetText();
					return string.IsNullOrWhiteSpace(text) ? null : new ClipItem
					{
						Text = text
					};
				}
				if (!System.Windows.Forms.Clipboard.ContainsImage())
				{
					return null;
				}
				using Image image = System.Windows.Forms.Clipboard.GetImage();
				if (image == null)
				{
					return null;
				}
				return FromImage(image);
			}
			catch (ExternalException)
			{
				Thread.Sleep(80);
			}
		}
		return null;
	}

	private static ClipItem FromImage(Image img)
	{
		using MemoryStream memoryStream = new MemoryStream();
		img.Save(memoryStream, ImageFormat.Png);
		memoryStream.Position = 0L;
		BitmapImage bitmapImage = new BitmapImage();
		bitmapImage.BeginInit();
		bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
		if (img.Width > 220)
		{
			bitmapImage.DecodePixelWidth = 220;
		}
		bitmapImage.StreamSource = memoryStream;
		bitmapImage.EndInit();
		bitmapImage.Freeze();
		return new ClipItem
		{
			Image = bitmapImage,
			Full = ((memoryStream.Length < 25000000) ? memoryStream.ToArray() : null)
		};
	}

	public async Task<string> DebugRead()
	{
		Stopwatch sw = Stopwatch.StartNew();
		double last = 0.0;
		double gap = 0.0;
		DispatcherTimer t = new DispatcherTimer(DispatcherPriority.Send)
		{
			Interval = TimeSpan.FromMilliseconds(5L)
		};
		t.Tick += delegate
		{
			double totalMilliseconds2 = sw.Elapsed.TotalMilliseconds;
			gap = Math.Max(gap, totalMilliseconds2 - last);
			last = totalMilliseconds2;
		};
		t.Start();
		int before = History.Count;
		Read();
		Read();
		double own = sw.Elapsed.TotalMilliseconds;
		await Task.Delay(1500);
		t.Stop();
		string text = $"буфер: вызов {own:0.0} мс, самая долгая пауза окна {gap:0} мс, записей добавлено {History.Count - before}\r\n";
		using Bitmap bitmap = new Bitmap(2560, 1440);
		using (Graphics graphics = Graphics.FromImage(bitmap))
		{
			for (int i = 0; i < 400; i++)
			{
				graphics.FillRectangle(new SolidBrush(Color.FromArgb(i * 7 % 255, i * 13 % 255, i * 29 % 255)), i * 37 % 2500, i * 53 % 1400, 160, 90);
			}
		}
		sw.Restart();
		ClipItem clipItem = FromImage(bitmap);
		double totalMilliseconds = sw.Elapsed.TotalMilliseconds;
		BitmapSource bitmapSource = FullImage(clipItem);
		return text + $"картинка 2560x1440: разбор {totalMilliseconds:0} мс, в списке {clipItem.Image.PixelWidth}x{clipItem.Image.PixelHeight}, обратно в буфер {bitmapSource.PixelWidth}x{bitmapSource.PixelHeight}\r\n";
	}

	private void Add(ClipItem item, bool own)
	{
		if (item.Text != null)
		{
			ClipItem clipItem = History.FirstOrDefault((ClipItem h) => h.Text == item.Text);
			if (clipItem != null)
			{
				History.Remove(clipItem);
			}
		}
		History.Insert(0, item);
		while (History.Count > 40)
		{
			History.RemoveAt(History.Count - 1);
		}
		foreach (ClipItem item2 in History.Where((ClipItem h) => h.Full != null).Skip(8))
		{
			item2.Full = null;
		}
		if (!own)
		{
			this.Copied?.Invoke(item);
		}
	}

	public static BitmapSource FullImage(ClipItem item)
	{
		if (item.Full == null)
		{
			return item.Image;
		}
		try
		{
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
			bitmapImage.StreamSource = new MemoryStream(item.Full);
			bitmapImage.EndInit();
			bitmapImage.Freeze();
			return bitmapImage;
		}
		catch
		{
			return item.Image;
		}
	}

	public void SetText(string text, bool remember = true)
	{
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		if (!remember)
		{
			_suppress++;
		}
		_ownUntil = DateTime.Now.AddMilliseconds(900.0);
		for (int i = 0; i < 6; i++)
		{
			try
			{
				System.Windows.Clipboard.SetDataObject(text, copy: true);
				break;
			}
			catch (ExternalException)
			{
				Thread.Sleep(60);
			}
		}
	}

	public void SetImage(Image img)
	{
		_ownUntil = DateTime.Now.AddMilliseconds(900.0);
		for (int i = 0; i < 6; i++)
		{
			try
			{
				System.Windows.Forms.Clipboard.SetImage(img);
				break;
			}
			catch (ExternalException)
			{
				Thread.Sleep(60);
			}
		}
	}

	public void SetFiles(IEnumerable<string> files)
	{
		StringCollection stringCollection = new StringCollection();
		stringCollection.AddRange(files.ToArray());
		for (int i = 0; i < 6; i++)
		{
			try
			{
				_suppress++;
				System.Windows.Clipboard.SetFileDropList(stringCollection);
				break;
			}
			catch (ExternalException)
			{
				Thread.Sleep(60);
			}
		}
	}

	public void CopyItem(ClipItem item)
	{
		if (item.IsImage)
		{
			_suppress++;
			try
			{
				System.Windows.Clipboard.SetImage(FullImage(item));
			}
			catch
			{
			}
		}
		else
		{
			SetText(item.Text, remember: false);
		}
		History.Remove(item);
		History.Insert(0, item);
	}

	public void AddToShelf(string path, string source = "")
	{
		if (!Shelf.Any((ShelfItem s) => string.Equals(s.Path, path, StringComparison.OrdinalIgnoreCase)))
		{
			Shelf.Insert(0, new ShelfItem
			{
				Path = path,
				Source = (source ?? "")
			});
			SaveShelf();
		}
	}

	public void RemoveFromShelf(ShelfItem item)
	{
		Shelf.Remove(item);
		SaveShelf();
	}

	private void SaveShelf()
	{
		if (App.TestMode)
		{
			return;
		}
		try
		{
			Directory.CreateDirectory(Settings.Dir);
			SafeFile.Write(Path.Combine(Settings.Dir, "shelf.json"), JsonSerializer.Serialize(Shelf.Select((ShelfItem s) => new { s.Path, s.Source, s.Added }).ToList()));
		}
		catch
		{
		}
	}

	private void LoadShelf()
	{
		try
		{
			string path = Path.Combine(Settings.Dir, "shelf.json");
			if (!File.Exists(path))
			{
				return;
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(path));
			foreach (JsonElement item in jsonDocument.RootElement.EnumerateArray())
			{
				JsonElement value;
				JsonElement value2;
				DateTime value3;
				ShelfItem shelfItem = ((item.ValueKind == JsonValueKind.String) ? new ShelfItem
				{
					Path = item.GetString(),
					Added = DateTime.Now
				} : new ShelfItem
				{
					Path = item.GetProperty("Path").GetString(),
					Source = (item.TryGetProperty("Source", out value) ? (value.GetString() ?? "") : ""),
					Added = ((item.TryGetProperty("Added", out value2) && value2.TryGetDateTime(out value3)) ? value3 : DateTime.Now)
				});
				if (File.Exists(shelfItem.Path) || Directory.Exists(shelfItem.Path))
				{
					Shelf.Add(shelfItem);
				}
			}
		}
		catch
		{
		}
	}

	public static BitmapSource ToBitmapSource(Bitmap bmp, int maxWidth = 0)
	{
		using MemoryStream memoryStream = new MemoryStream();
		bmp.Save(memoryStream, ImageFormat.Png);
		memoryStream.Position = 0L;
		BitmapImage bitmapImage = new BitmapImage();
		bitmapImage.BeginInit();
		bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
		if (maxWidth > 0 && bmp.Width > maxWidth)
		{
			bitmapImage.DecodePixelWidth = maxWidth;
		}
		bitmapImage.StreamSource = memoryStream;
		bitmapImage.EndInit();
		bitmapImage.Freeze();
		return bitmapImage;
	}
}
