using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Media.Core;
using Windows.Media.MediaProperties;
using Windows.Media.Transcoding;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Streams;

namespace VisualWinda;

public static class LiveWallLibrary
{
	public sealed class WallError : Exception
	{
		public WallError(string m)
			: base(m)
		{
		}
	}

	private sealed class Anim
	{
		private BitmapDecoder _dec;

		public int Count;

		public int W;

		public int H;

		private int[] _delay;

		private int[] _end;

		private int[] _left;

		private int[] _top;

		private int[] _disp;

		public long Total;

		public int MinDelay = 100;

		public byte[] Canvas;

		private byte[] _saved;

		private int _at = -1;

		private int _prevDisp;

		private (int x, int y, int w, int h) _prevRect;

		public static async Task<Anim> Open(BitmapDecoder dec)
		{
			Anim a = new Anim
			{
				_dec = dec,
				Count = (int)Math.Min(dec.FrameCount, 3000u)
			};
			BitmapPropertiesView cp = null;
			try
			{
				cp = dec.BitmapContainerProperties;
			}
			catch
			{
			}
			int num = ((!(cp == null)) ? (await Prop(cp, "/logscrdesc/Width", 0)) : 0);
			int lw = num;
			num = ((!(cp == null)) ? (await Prop(cp, "/logscrdesc/Height", 0)) : 0);
			int lh = num;
			a._delay = new int[a.Count];
			a._end = new int[a.Count];
			a._left = new int[a.Count];
			a._top = new int[a.Count];
			a._disp = new int[a.Count];
			int min = int.MaxValue;
			long sum = 0L;
			for (int i = 0; i < a.Count; i++)
			{
				BitmapFrame f = await dec.GetFrameAsync((uint)i);
				BitmapPropertiesView p = f.BitmapProperties;
				int num2 = await Prop(p, "/grctlext/Delay", 10) * 10;
				if (num2 <= 10)
				{
					num2 = 100;
				}
				a._delay[i] = num2;
				sum += num2;
				a._end[i] = (int)Math.Min(sum, 2147483647L);
				min = Math.Min(min, num2);
				int[] left = a._left;
				int num3 = i;
				left[num3] = await Prop(p, "/imgdesc/Left", 0);
				left = a._top;
				num3 = i;
				left[num3] = await Prop(p, "/imgdesc/Top", 0);
				left = a._disp;
				num3 = i;
				left[num3] = await Prop(p, "/grctlext/Disposal", 0);
				if (i == 0)
				{
					lw = Math.Max(lw, (int)f.PixelWidth);
					lh = Math.Max(lh, (int)f.PixelHeight);
				}
			}
			a.W = Math.Max(2, lw);
			a.H = Math.Max(2, lh);
			a.Total = Math.Max(1L, sum);
			a.MinDelay = ((min == int.MaxValue) ? 100 : min);
			a.Canvas = new byte[a.W * a.H * 4];
			return a;
		}

		private static async Task<int> Prop(BitmapPropertiesView v, string name, int def)
		{
			try
			{
				if ((await v.GetPropertiesAsync(new string[1] { name })).TryGetValue(name, out var value) && (object)value != null && value.Value != null)
				{
					return Convert.ToInt32(value.Value);
				}
			}
			catch
			{
			}
			return def;
		}

		public int FrameAt(long t)
		{
			int num = 0;
			int num2 = Count - 1;
			while (num < num2)
			{
				int num3 = (num + num2) / 2;
				if (_end[num3] > t)
				{
					num2 = num3;
				}
				else
				{
					num = num3 + 1;
				}
			}
			return num;
		}

		public async Task ComposeTo(int idx)
		{
			if (idx < _at)
			{
				Array.Clear(Canvas);
				_at = -1;
				_prevDisp = 0;
			}
			while (_at < idx)
			{
				await Step(_at + 1);
			}
		}

		private async Task Step(int i)
		{
			if (_at >= 0)
			{
				if (_prevDisp == 2)
				{
					Fill(_prevRect);
				}
				else if (_prevDisp == 3 && _saved != null)
				{
					System.Buffer.BlockCopy(_saved, 0, Canvas, 0, Canvas.Length);
				}
			}
			if (_disp[i] == 3)
			{
				if (_saved == null)
				{
					_saved = new byte[Canvas.Length];
				}
				System.Buffer.BlockCopy(Canvas, 0, _saved, 0, Canvas.Length);
			}
			BitmapFrame f = await _dec.GetFrameAsync((uint)i);
			byte[] array = (await f.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight, new BitmapTransform(), ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage)).DetachPixelData();
			int pixelWidth = (int)f.PixelWidth;
			int pixelHeight = (int)f.PixelHeight;
			int num = _left[i];
			int num2 = _top[i];
			if (pixelWidth >= W && pixelHeight >= H)
			{
				num = 0;
				num2 = 0;
			}
			for (int j = 0; j < pixelHeight; j++)
			{
				int num3 = num2 + j;
				if (num3 < 0 || num3 >= H)
				{
					continue;
				}
				for (int k = 0; k < pixelWidth; k++)
				{
					int num4 = num + k;
					if (num4 >= 0 && num4 < W)
					{
						int num5 = (j * pixelWidth + k) * 4;
						if (num5 + 3 < array.Length && array[num5 + 3] >= 128)
						{
							int num6 = (num3 * W + num4) * 4;
							Canvas[num6] = array[num5];
							Canvas[num6 + 1] = array[num5 + 1];
							Canvas[num6 + 2] = array[num5 + 2];
							Canvas[num6 + 3] = byte.MaxValue;
						}
					}
				}
			}
			_prevDisp = _disp[i];
			_prevRect = (x: num, y: num2, w: pixelWidth, h: pixelHeight);
			_at = i;
		}

		private void Fill((int x, int y, int w, int h) r)
		{
			for (int i = Math.Max(0, r.y); i < Math.Min(H, r.y + r.h); i++)
			{
				int num = Math.Max(0, r.x);
				int num2 = Math.Min(W, r.x + r.w);
				if (num2 > num)
				{
					Array.Clear(Canvas, (i * W + num) * 4, (num2 - num) * 4);
				}
			}
		}
	}

	public static readonly string[] AnimExts;

	public const int Keep = 12;

	public static string Dir => Path.Combine(Settings.Dir, "LiveWalls");

	public static bool Busy { get; private set; }

	public static event Action Changed;

	static LiveWallLibrary()
	{
		AnimExts = new string[3] { ".gif", ".webp", ".apng" };
		Task.Run((Action)CleanParts);
	}

	private static void CleanParts()
	{
		try
		{
			if (!Directory.Exists(Dir))
			{
				return;
			}
			DateTime dateTime = Process.GetCurrentProcess().StartTime.ToUniversalTime();
			FileInfo[] files = new DirectoryInfo(Dir).GetFiles("*.part");
			foreach (FileInfo fileInfo in files)
			{
				if (fileInfo.CreationTimeUtc < dateTime)
				{
					try
					{
						fileInfo.Delete();
					}
					catch
					{
					}
				}
			}
		}
		catch
		{
		}
	}

	private static void Prune()
	{
		try
		{
			if (!Directory.Exists(Dir))
			{
				return;
			}
			string b = Settings.Current.WallVideo ?? "";
			foreach (FileInfo item in (from f in new DirectoryInfo(Dir).GetFiles()
				where IsVideo(f.Name)
				orderby f.LastWriteTimeUtc descending
				select f).Skip(12))
			{
				if (!string.Equals(item.FullName, b, StringComparison.OrdinalIgnoreCase))
				{
					try
					{
						item.Delete();
					}
					catch (Exception ex)
					{
						Log.Write("live walls prune: " + ex.Message);
						continue;
					}
					try
					{
						File.Delete(item.FullName + ".thumb");
					}
					catch
					{
					}
				}
			}
		}
		catch (Exception ex2)
		{
			Log.Write("live walls prune: " + ex2.Message);
		}
	}

	public static bool IsVideo(string path)
	{
		return ((ReadOnlySpan<string>)LiveWall.Exts).Contains(Path.GetExtension(path ?? "").ToLowerInvariant());
	}

	public static bool IsAnim(string path)
	{
		string text = Path.GetExtension(path ?? "").ToLowerInvariant();
		if (!((ReadOnlySpan<string>)AnimExts).Contains(text))
		{
			if (text == ".png")
			{
				return IsApng(path);
			}
			return false;
		}
		return true;
	}

	public static bool CanUse(string path)
	{
		if (!IsVideo(path))
		{
			return IsAnim(path);
		}
		return true;
	}

	private static bool IsApng(string path)
	{
		try
		{
			using FileStream fileStream = File.OpenRead(path);
			byte[] array = new byte[Math.Min(fileStream.Length, 4096L)];
			int num = fileStream.Read(array, 0, array.Length);
			for (int i = 8; i + 4 <= num; i++)
			{
				if (array[i] == 97 && array[i + 1] == 99 && array[i + 2] == 84 && array[i + 3] == 76)
				{
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	private static bool InLibrary(string path)
	{
		try
		{
			return string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)), Path.GetFullPath(Dir), StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return false;
		}
	}

	public static List<string> Items(int max = 12)
	{
		try
		{
			if (!Directory.Exists(Dir))
			{
				return new List<string>();
			}
			return (from f in (from f in new DirectoryInfo(Dir).GetFiles()
					where IsVideo(f.Name)
					orderby f.LastWriteTimeUtc descending
					select f).Take(max)
				select f.FullName).ToList();
		}
		catch (Exception ex)
		{
			Log.Write("live walls list: " + ex.Message);
			return new List<string>();
		}
	}

	public static string Thumb(string path)
	{
		if (!File.Exists(path + ".thumb"))
		{
			return null;
		}
		return path + ".thumb";
	}

	public static bool Remove(string path)
	{
		if (!InLibrary(path) || string.Equals(path, Settings.Current.WallVideo, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		try
		{
			File.Delete(path);
		}
		catch (Exception ex)
		{
			Log.Write("live walls remove: " + ex.Message);
			return false;
		}
		try
		{
			File.Delete(path + ".thumb");
		}
		catch
		{
		}
		LiveWallLibrary.Changed?.Invoke();
		return true;
	}

	public static async void Use(string src)
	{
		if (!Pro.Require("Живые обои"))
		{
			return;
		}
		IslandWindow isl = Hub.Island;
		if (string.IsNullOrEmpty(src) || !CanUse(src))
		{
			isl?.ShowActivity("\ue7ba", "#FF9F0A", "Такой файл не подойдёт", "Нужно видео (MP4, MOV, MKV, WebM) или GIF", null, 4.0, force: true);
			return;
		}
		if (Busy)
		{
			isl?.ShowActivity("\ue895", "#BF5AF2", "Готовлю прошлые обои", "Подождите немного", null, 3.0, force: true);
			return;
		}
		bool slow = !InLibrary(src);
		if (slow)
		{
			isl?.ShowActivity("\ue895", "#BF5AF2", IsAnim(src) ? "Готовлю GIF для обоев" : "Копирую видео для обоев", Path.GetFileName(src), null, 900.0, force: true);
		}
		Busy = true;
		LiveWallLibrary.Changed?.Invoke();
		string text;
		try
		{
			text = await Task.Run(() => Import(src));
		}
		catch (Exception ex)
		{
			Log.Write("live walls: " + ex);
			isl?.ShowActivity("\ue783", "#FF453A", "Обои не поставились", (ex is WallError) ? ex.Message : "Не получилось подготовить файл", null, 5.0, force: true);
			return;
		}
		finally
		{
			Busy = false;
			LiveWallLibrary.Changed?.Invoke();
		}
		try
		{
			File.SetLastWriteTimeUtc(text, DateTime.UtcNow);
		}
		catch
		{
		}
		Settings current = Settings.Current;
		current.WallVideo = text;
		current.WallMode = "video";
		Settings.Save();
		Task.Run((Action)Prune).ContinueWith(delegate
		{
			LiveWallLibrary.Changed?.Invoke();
		});
		LiveWallLibrary.Changed?.Invoke();
		if (slow)
		{
			isl?.ShowActivity("\ue73e", "#30D158", "Живые обои стоят", Path.GetFileName(src), delegate
			{
				isl.OpenSettings("desktop");
			}, 3.0, force: true);
		}
	}

	public static async Task<string> Import(string src)
	{
		src = Path.GetFullPath(src);
		if (InLibrary(src) && IsVideo(src))
		{
			return src;
		}
		FileInfo fileInfo = new FileInfo(src);
		if (!fileInfo.Exists)
		{
			throw new WallError("Файл не нашёлся: его перенесли или удалили");
		}
		Directory.CreateDirectory(Dir);
		string text = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(src.ToLowerInvariant() + "|" + fileInfo.Length + "|" + fileInfo.LastWriteTimeUtc.Ticks))).Substring(0, 16).ToLowerInvariant();
		string part = Path.Combine(Dir, text + "." + Guid.NewGuid().ToString("N").Substring(0, 6) + ".part");
		try
		{
			if (IsAnim(src))
			{
				string dst = Path.Combine(Dir, text + ".mp4");
				if (File.Exists(dst))
				{
					return dst;
				}
				await AnimToMp4(src, part, dst + ".thumb");
				File.Move(part, dst, overwrite: true);
				if (Thumb(dst) == null)
				{
					await VideoThumb(dst);
				}
				Log.Write("live walls: GIF готов, " + Fmt.Size(new FileInfo(dst).Length));
				return dst;
			}
			string dv = Path.Combine(Dir, text + fileInfo.Extension.ToLowerInvariant());
			if (File.Exists(dv))
			{
				return dv;
			}
			try
			{
				if (new DriveInfo(Path.GetPathRoot(Dir)).AvailableFreeSpace < fileInfo.Length + 524288000)
				{
					throw new WallError("Мало места на диске для копии видео");
				}
			}
			catch (WallError)
			{
				throw;
			}
			catch
			{
			}
			FileStream i = new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1048576, useAsync: true);
			try
			{
				FileStream o = new FileStream(part, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1048576, useAsync: true);
				try
				{
					await i.CopyToAsync(o);
				}
				finally
				{
					if (o != null)
					{
						await o.DisposeAsync();
					}
				}
			}
			finally
			{
				if (i != null)
				{
					await i.DisposeAsync();
				}
			}
			File.Move(part, dv, overwrite: true);
			await VideoThumb(dv);
			return dv;
		}
		finally
		{
			try
			{
				if (File.Exists(part))
				{
					File.Delete(part);
				}
			}
			catch
			{
			}
		}
	}

	private static async Task VideoThumb(string path)
	{
		_ = 2;
		try
		{
			using StorageItemThumbnail th = await (await StorageFile.GetFileFromPathAsync(path)).GetThumbnailAsync(ThumbnailMode.VideosView, 320u, ThumbnailOptions.ResizeThumbnail);
			if (th == null || th.Size == 0L || th.Type == ThumbnailType.Icon)
			{
				return;
			}
			using Stream s = th.AsStreamForRead();
			using FileStream o = File.Create(path + ".thumb");
			await s.CopyToAsync(o);
		}
		catch (Exception ex)
		{
			Log.Write("live walls thumb: " + ex.Message);
		}
	}

	private static async Task SaveThumb(byte[] bgra, int w, int h, string path)
	{
		_ = 2;
		try
		{
			double i = Math.Min(1.0, 320.0 / (double)w);
			InMemoryRandomAccessStream ms = new InMemoryRandomAccessStream();
			BitmapEncoder obj = await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId, ms);
			obj.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, (uint)w, (uint)h, 96.0, 96.0, bgra);
			obj.BitmapTransform.ScaledWidth = (uint)Math.Max(1.0, (double)w * i);
			obj.BitmapTransform.ScaledHeight = (uint)Math.Max(1.0, (double)h * i);
			obj.BitmapTransform.InterpolationMode = BitmapInterpolationMode.Fant;
			await obj.FlushAsync();
			ms.Seek(0uL);
			using Stream s = ms.AsStreamForRead();
			using FileStream o = File.Create(path);
			await s.CopyToAsync(o);
		}
		catch (Exception ex)
		{
			Log.Write("live walls thumb: " + ex.Message);
		}
	}

	private static async Task AnimToMp4(string src, string dst, string thumb)
	{
		if (Path.GetExtension(src).ToLowerInvariant() != ".gif")
		{
			string text = ScreenRecorder.FindFfmpeg();
			bool flag = text != null;
			if (flag)
			{
				flag = await Ffmpeg(text, src, dst);
			}
			if (flag)
			{
				return;
			}
		}
		await FromFrames(src, dst, thumb);
	}

	private static async Task<bool> Ffmpeg(string exe, string src, string dst)
	{
		_ = 1;
		try
		{
			ProcessStartInfo startInfo = new ProcessStartInfo(exe, $"-hide_banner -loglevel error -y -i \"{src}\" -an -t 300 -vf \"scale=trunc(iw/2)*2:trunc(ih/2)*2,format=yuv420p\" -c:v libx264 -preset veryfast -crf 20 -movflags +faststart -f mp4 \"{dst}\"")
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardError = true
			};
			using Process p = Process.Start(startInfo);
			Task<string> err = p.StandardError.ReadToEndAsync();
			using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromMinutes(3L));
			try
			{
				await p.WaitForExitAsync(cts.Token);
			}
			catch (OperationCanceledException)
			{
				try
				{
					p.Kill(entireProcessTree: true);
				}
				catch
				{
				}
				Log.Write("live walls ffmpeg: долго");
				return false;
			}
			if (p.ExitCode == 0 && File.Exists(dst) && new FileInfo(dst).Length > 0)
			{
				return true;
			}
			Log.Write("live walls ffmpeg: " + (await err).Trim());
		}
		catch (Exception ex2)
		{
			Log.Write("live walls ffmpeg: " + ex2.Message);
		}
		return false;
	}

	private static async Task FromFrames(string src, string dst, string thumb)
	{
		using IRandomAccessStream input = await (await StorageFile.GetFileFromPathAsync(src)).OpenAsync(FileAccessMode.Read);
		BitmapDecoder dec;
		try
		{
			dec = await BitmapDecoder.CreateAsync(input);
		}
		catch
		{
			throw new WallError("Windows не смогла открыть эту картинку");
		}
		Anim a = await Anim.Open(dec);
		if (a.Count < 2)
		{
			throw new WallError((Path.GetExtension(src).ToLowerInvariant() == ".gif") ? "В этом GIF нет анимации" : "Такую анимацию Windows не читает. Сохраните её как GIF или MP4");
		}
		if (a.W > 3840 || a.H > 2160)
		{
			throw new WallError("GIF слишком большой. Подойдёт до 3840 × 2160");
		}
		int i = ((a.H >= 360) ? 1 : Math.Max(1, Math.Min((360 + a.H - 1) / a.H, 3840 / a.W)));
		int W = (a.W * i + 1) & -2;
		int H = (a.H * i + 1) & -2;
		int fps = Math.Clamp((int)Math.Round(1000.0 / (double)a.MinDelay), 5, 30);
		long loop = a.Total;
		int num = (int)Math.Clamp((4000 + loop - 1) / loop, 1L, 50L);
		long total = Math.Min(loop * num, 300000L);
		int frames = (int)Math.Max(1L, total * fps / 1000);
		await a.ComposeTo(0);
		await SaveThumb(a.Canvas, a.W, a.H, thumb);
		MediaEncodingProfile prof = MediaEncodingProfile.CreateMp4(VideoEncodingQuality.HD720p);
		prof.Audio = null;
		prof.Video.Width = (uint)W;
		prof.Video.Height = (uint)H;
		prof.Video.FrameRate.Numerator = (uint)fps;
		prof.Video.FrameRate.Denominator = 1u;
		prof.Video.PixelAspectRatio.Numerator = 1u;
		prof.Video.PixelAspectRatio.Denominator = 1u;
		prof.Video.Bitrate = (uint)Math.Clamp((long)W * (long)H * fps / 4, 1500000L, 16000000L);
		Exception broke = null;
		for (int pass = 0; pass < 2; pass++)
		{
			bool hw = pass == 0;
			broke = null;
			VideoEncodingProperties videoEncodingProperties = VideoEncodingProperties.CreateUncompressed(MediaEncodingSubtypes.Nv12, (uint)W, (uint)H);
			videoEncodingProperties.FrameRate.Numerator = (uint)fps;
			videoEncodingProperties.FrameRate.Denominator = 1u;
			videoEncodingProperties.PixelAspectRatio.Numerator = 1u;
			videoEncodingProperties.PixelAspectRatio.Denominator = 1u;
			MediaStreamSource mss = new MediaStreamSource(new VideoStreamDescriptor(videoEncodingProperties))
			{
				BufferTime = TimeSpan.Zero,
				Duration = TimeSpan.FromTicks((long)frames * 10000000L / fps)
			};
			int next = 0;
			int lastGif = -1;
			int lastLoop = -1;
			byte[] nv12 = null;
			mss.Starting += delegate(MediaStreamSource s, MediaStreamSourceStartingEventArgs e)
			{
				e.Request.SetActualStartPosition(TimeSpan.Zero);
			};
			mss.SampleRequested += async delegate(MediaStreamSource s, MediaStreamSourceSampleRequestedEventArgs e)
			{
				MediaStreamSourceSampleRequestDeferral def = e.Request.GetDeferral();
				try
				{
					if (next >= frames)
					{
						e.Request.Sample = null;
					}
					else
					{
						long num2 = (long)next * 1000L / fps;
						int lp = (int)(num2 / loop);
						int gi = a.FrameAt(num2 % loop);
						if (gi != lastGif || lp != lastLoop || nv12 == null)
						{
							await a.ComposeTo(gi);
							nv12 = ToNv12(a.Canvas, a.W, a.H, i, W, H);
							lastGif = gi;
							lastLoop = lp;
						}
						MediaStreamSample mediaStreamSample = MediaStreamSample.CreateFromBuffer(nv12.AsBuffer(), TimeSpan.FromTicks((long)next * 10000000L / fps));
						mediaStreamSample.Duration = TimeSpan.FromTicks(10000000L / (long)fps);
						e.Request.Sample = mediaStreamSample;
						next++;
					}
				}
				catch (Exception ex4)
				{
					broke = ex4;
					e.Request.Sample = null;
				}
				finally
				{
					def.Complete();
				}
			};
			using (File.Create(dst))
			{
			}
			using IRandomAccessStream output = await (await StorageFile.GetFileFromPathAsync(dst)).OpenAsync(FileAccessMode.ReadWrite);
			MediaTranscoder mediaTranscoder = new MediaTranscoder
			{
				HardwareAccelerationEnabled = hw,
				AlwaysReencode = true
			};
			PrepareTranscodeResult prepareTranscodeResult;
			try
			{
				prepareTranscodeResult = await mediaTranscoder.PrepareMediaStreamSourceTranscodeAsync(mss, output, prof);
			}
			catch (Exception ex) when (hw)
			{
				Log.Write($"live walls gif: видеокарта не взяла {W}x{H} ({ex.HResult:X8} {ex.Message.Trim()}), пробую без неё");
				goto end_IL_0894;
			}
			if (!prepareTranscodeResult.CanTranscode)
			{
				Log.Write("live walls gif: " + prepareTranscodeResult.FailureReason.ToString() + (hw ? ", пробую без видеокарты" : ""));
				if (!hw)
				{
					throw new WallError("Windows не смогла сделать видео из GIF");
				}
				continue;
			}
			Stopwatch sw = Stopwatch.StartNew();
			using (CancellationTokenSource stop = new CancellationTokenSource(TimeSpan.FromMinutes(5L)))
			{
				_ = 9;
				try
				{
					await prepareTranscodeResult.TranscodeAsync().AsTask(stop.Token);
				}
				catch (OperationCanceledException)
				{
					throw new WallError("GIF слишком длинный, не успел подготовить");
				}
				catch (Exception ex3) when (hw && broke == null)
				{
					Log.Write("live walls gif: с видеокартой не вышло (" + ex3.HResult.ToString("X8") + " " + ex3.Message.Trim() + "), пробую без неё");
					goto end_IL_0894;
				}
			}
			Log.Write($"live walls gif: {a.W}x{a.H} ×{i}, {a.Count} кадров, {fps} к/с, {(double)total / 1000.0:0.0} с, за {sw.Elapsed.TotalSeconds:0.0} с" + (hw ? "" : ", без видеокарты"));
			break;
			end_IL_0894:;
		}
		if (broke != null)
		{
			Log.Write("live walls gif frames: " + broke);
			throw new WallError("Не получилось прочитать кадры GIF");
		}
		if (new FileInfo(dst).Length == 0L)
		{
			throw new WallError("Windows не смогла сделать видео из GIF");
		}
	}

	private static byte[] ToNv12(byte[] bgra, int w, int h, int k, int W, int H)
	{
		byte[] array = new byte[W * H * 3 / 2];
		int num = W * H;
		for (int i = 0; i < H; i += 2)
		{
			for (int j = 0; j < W; j += 2)
			{
				int num2 = 0;
				int num3 = 0;
				for (int l = 0; l < 2; l++)
				{
					for (int m = 0; m < 2; m++)
					{
						int num4 = j + m;
						int num5 = i + l;
						int num6 = num4 / k;
						int num7 = num5 / k;
						int num8 = 0;
						int num9 = 0;
						int num10 = 0;
						if (num6 < w && num7 < h)
						{
							int num11 = (num7 * w + num6) * 4;
							num10 = bgra[num11];
							num9 = bgra[num11 + 1];
							num8 = bgra[num11 + 2];
						}
						array[num5 * W + num4] = (byte)((66 * num8 + 129 * num9 + 25 * num10 + 128 >> 8) + 16);
						num2 += (-38 * num8 - 74 * num9 + 112 * num10 + 128 >> 8) + 128;
						num3 += (112 * num8 - 94 * num9 - 18 * num10 + 128 >> 8) + 128;
					}
				}
				int num12 = num + i / 2 * W + j;
				array[num12] = (byte)Math.Clamp(num2 / 4, 0, 255);
				array[num12 + 1] = (byte)Math.Clamp(num3 / 4, 0, 255);
			}
		}
		return array;
	}
}
