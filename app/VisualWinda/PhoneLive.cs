using System;
using System.Buffers.Binary;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using System.Threading;
using System.Windows;

namespace VisualWinda;

public static class PhoneLive
{
	public static readonly (int W, int Fps, int Bps)[] Steps = new(int, int, int)[4]
	{
		(640, 10, 350000),
		(960, 15, 800000),
		(1280, 20, 1600000),
		(1600, 24, 3000000)
	};

	private const int QuietMs = 8000;

	private const int StallMs = 1500;

	private static readonly object _lk = new object();

	private static Thread _th;

	private static volatile bool _run;

	private static volatile int _gen;

	private static volatile int _mon;

	private static volatile bool _jpeg;

	private static volatile bool _key;

	private static long _heard;

	private static long _toldAt;

	private static long _mutedTill;

	private static volatile int _acked;

	private static readonly ImageCodecInfo JpegCodec = Array.Find(ImageCodecInfo.GetImageEncoders(), (ImageCodecInfo c) => c.MimeType == "image/jpeg");

	public static bool Active => _run;

	public static void Take(JsonObject o)
	{
		if (!((bool?)o["on"]).GetValueOrDefault())
		{
			Stop();
		}
		else
		{
			if (!Pro.Has || App.TestMode)
			{
				return;
			}
			long tickCount = Environment.TickCount64;
			if (tickCount < Interlocked.Read(ref _mutedTill))
			{
				PhoneRemote.LiveSay("stopped");
				return;
			}
			Interlocked.Exchange(ref _heard, tickCount);
			int valueOrDefault = ((int?)o["m"]).GetValueOrDefault();
			if (valueOrDefault >= 0 && valueOrDefault < 100)
			{
				_mon = valueOrDefault;
			}
			_jpeg = ((bool?)o["j"]).GetValueOrDefault();
			if (((bool?)o["k"]).GetValueOrDefault())
			{
				_key = true;
			}
			int valueOrDefault2 = ((int?)o["a"]).GetValueOrDefault();
			lock (_lk)
			{
				if (_run)
				{
					if (valueOrDefault2 > _acked)
					{
						_acked = valueOrDefault2;
					}
					return;
				}
				_run = true;
				_acked = 0;
				_key = true;
				int id = ++_gen;
				_th = new Thread((ThreadStart)delegate
				{
					Work(id);
				})
				{
					IsBackground = true,
					Name = "PhoneLive",
					Priority = ThreadPriority.BelowNormal
				};
				_th.Start();
			}
			Tell();
		}
	}

	public static void Stop()
	{
		_run = false;
	}

	private static void Tell()
	{
		long tickCount = Environment.TickCount64;
		if (_toldAt != 0L && tickCount - _toldAt < 60000)
		{
			return;
		}
		_toldAt = tickCount;
		Application.Current?.Dispatcher.InvokeAsync(delegate
		{
			Hub.Island?.ShowActivity("\ue7f4", "#0A84FF", Loc.T("Телефон смотрит экран"), Loc.T("Прямой эфир"), null, 8.0, force: true, null, eyes: false, null, round: false, claude: false, Native.ExclusiveGame ? null : new(string, Action, bool)[1] { (Loc.T("Остановить"), delegate
			{
				Interlocked.Exchange(ref _mutedTill, Environment.TickCount64 + 60000);
				Stop();
				PhoneRemote.LiveSay("stopped");
			}, false) }, startled: false, urgent: true);
		});
	}

	private static void Work(int id)
	{
		Log.Write("remote live: start");
		ScreenGrab screenGrab = null;
		H264 h = null;
		LivePace livePace = new LivePace(1);
		int num = 0;
		int num2 = -1;
		int num3 = 0;
		int num4 = 0;
		bool flag = false;
		bool flag2 = true;
		long num5 = 0L;
		long num6 = 0L;
		long tickCount = Environment.TickCount64;
		Rectangle rectangle = Rectangle.Empty;
		timeBeginPeriod(1u);
		try
		{
			while (_run && _gen == id)
			{
				long tickCount2 = Environment.TickCount64;
				if (tickCount2 - Interlocked.Read(ref _heard) > 8000 || !PhoneRemote.Fast || !Pro.Has)
				{
					break;
				}
				bool flag3 = _jpeg || flag;
				Rectangle rectangle2 = PhoneRemote.ScreenOf(_mon);
				if (rectangle2 != rectangle || num2 != livePace.Step || flag2 || screenGrab == null)
				{
					screenGrab?.Dispose();
					h?.Dispose();
					h = null;
					screenGrab = null;
					rectangle = rectangle2;
					num2 = livePace.Step;
					flag2 = false;
					(int, int, int) tuple = Steps[livePace.Step];
					screenGrab = new ScreenGrab(rectangle, tuple.Item1);
					if (!flag3)
					{
						try
						{
							h = new H264(screenGrab.W, screenGrab.H, tuple.Item2, tuple.Item3);
						}
						catch (Exception ex)
						{
							Log.Write("remote live: no h264, " + ex.Message);
							flag = (flag3 = true);
						}
					}
					_key = true;
					num3 = 0;
				}
				if (flag3 && h != null)
				{
					h.Dispose();
					h = null;
				}
				if (!flag3 && h == null)
				{
					flag2 = true;
					continue;
				}
				int num7 = (flag3 ? 4 : Steps[livePace.Step].Fps);
				livePace.Ack(_acked, tickCount2);
				if (livePace.Lag(tickCount2) > 1500 || (flag3 && livePace.Waiting > 1))
				{
					livePace.Slow(tickCount2);
					Thread.Sleep(15);
					continue;
				}
				livePace.Tune(tickCount2);
				if (!screenGrab.Take(out var changed))
				{
					if (++num4 % 10 == 1)
					{
						PhoneRemote.LiveSay("locked");
					}
					Thread.Sleep(300);
					continue;
				}
				if (num4 > 0)
				{
					num4 = 0;
					_key = true;
				}
				num3 = ((!changed) ? (num3 + 1) : 0);
				if (!_key && num3 > ((!flag3) ? (num7 / 2) : 0) && tickCount2 - num6 < 2000)
				{
					Wait(tickCount2, Math.Min(num7, 6));
					continue;
				}
				bool isKey = true;
				byte[] array;
				if (flag3)
				{
					array = Jpeg(screenGrab);
				}
				else
				{
					bool key = _key;
					_key = false;
					array = h.Encode(screenGrab.Nv12, key, out isKey);
				}
				if (flag3)
				{
					_key = false;
				}
				if (array != null && array.Length != 0)
				{
					num++;
					if (!PhoneRemote.LiveSend(Pack(num, tickCount2 - tickCount, screenGrab.W, screenGrab.H, isKey, flag3, array)))
					{
						break;
					}
					long num8 = Environment.TickCount64 - tickCount2;
					livePace.Sent(num, tickCount2);
					num6 = tickCount2;
					num5 += array.Length;
					if (num8 > 250)
					{
						livePace.Slow(tickCount2 + num8);
					}
				}
				Wait(tickCount2, num7);
			}
		}
		catch (Exception ex2)
		{
			Log.Write("remote live: " + ex2.Message);
			PhoneRemote.LiveSay("fail");
		}
		finally
		{
			timeEndPeriod(1u);
			try
			{
				screenGrab?.Dispose();
				h?.Dispose();
			}
			catch
			{
			}
			lock (_lk)
			{
				if (_gen == id)
				{
					_run = false;
				}
			}
			Log.Write($"remote live: end, {num} кадров, {(double)num5 / 1048576.0:0.0} МБ за {(Environment.TickCount64 - tickCount) / 1000} с");
		}
	}

	private static void Wait(long from, int fps)
	{
		long num = Environment.TickCount64 - from;
		int num2 = (int)Math.Max(1000 / fps - num, Math.Min(num, 100L));
		if (num2 > 0)
		{
			Thread.Sleep(num2);
		}
	}

	public static byte[] Pack(int seq, long ms, int w, int h, bool key, bool jpeg, byte[] data)
	{
		byte[] array = new byte[13 + data.Length];
		array[0] = (byte)((key ? 1u : 0u) | (jpeg ? 2u : 0u));
		BinaryPrimitives.WriteUInt32BigEndian(array.AsSpan(1), (uint)seq);
		BinaryPrimitives.WriteUInt32BigEndian(array.AsSpan(5), (uint)ms);
		BinaryPrimitives.WriteUInt16BigEndian(array.AsSpan(9), (ushort)w);
		BinaryPrimitives.WriteUInt16BigEndian(array.AsSpan(11), (ushort)h);
		data.CopyTo(array, 13);
		return array;
	}

	private static byte[] Jpeg(ScreenGrab g)
	{
		using Bitmap bitmap = g.Copy();
		using MemoryStream memoryStream = new MemoryStream();
		using EncoderParameters encoderParameters = new EncoderParameters(1);
		encoderParameters.Param[0] = new EncoderParameter(Encoder.Quality, 48L);
		bitmap.Save(memoryStream, JpegCodec, encoderParameters);
		return memoryStream.ToArray();
	}

	[DllImport("winmm.dll")]
	private static extern uint timeBeginPeriod(uint ms);

	[DllImport("winmm.dll")]
	private static extern uint timeEndPeriod(uint ms);
}
