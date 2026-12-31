using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace VisualWinda;

public sealed class EchoMic : IDisposable
{
	private const int Rate = 16000;

	private const int B = 256;

	private const int Margin = 320;

	private const int Late = 2000;

	public readonly BlockingCollection<short[]> Out = new BlockingCollection<short[]>(100);

	private long _soundAt = -10000L;

	private readonly AudioClient _mic;

	private AudioClient _out;

	private readonly AudioCaptureClient _micCap;

	private AudioCaptureClient _outCap;

	private readonly EchoCancel _echo = new EchoCancel();

	private readonly Thread _t;

	private volatile bool _stop;

	private const int Ring = 32000;

	private readonly float[] _l = new float[32000];

	private readonly float[] _r = new float[32000];

	private long _next = -1L;

	private double _outOff;

	private double _micOff;

	private int _slip;

	private double _micRef;

	private readonly float[] _m = new float[16000];

	private int _mn;

	private long _mAt = -1L;

	public double Removed => _echo.Removed;

	public bool HasSpeakers => _outCap != null;

	public bool Playing => Environment.TickCount64 - Interlocked.Read(ref _soundAt) < 2000;

	public string OutId { get; private set; } = "";


	private static long Now => (long)((double)Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency * 16000.0);

	public event Action<Exception> Stopped;

	public EchoMic(MMDevice mic, MMDevice speakers, bool micIsLoopback = false)
	{
		_mic = mic.AudioClient;
		_mic.Initialize(AudioClientShareMode.Shared, AudioClientStreamFlags.SrcDefaultQuality | AudioClientStreamFlags.AutoConvertPcm | (micIsLoopback ? AudioClientStreamFlags.Loopback : AudioClientStreamFlags.None), 3000000L, 0L, new WaveFormat(16000, 16, 1), Guid.Empty);
		_micCap = _mic.AudioCaptureClient;
		if (speakers != null)
		{
			try
			{
				_out = speakers.AudioClient;
				_out.Initialize(AudioClientShareMode.Shared, AudioClientStreamFlags.Loopback | AudioClientStreamFlags.SrcDefaultQuality | AudioClientStreamFlags.AutoConvertPcm, 3000000L, 0L, new WaveFormat(16000, 16, 2), Guid.Empty);
				_outCap = _out.AudioCaptureClient;
				OutId = speakers.ID;
			}
			catch (Exception ex)
			{
				Log.Write("wake speakers: " + ex.Message);
				_outCap = null;
				_out?.Dispose();
				_out = null;
			}
		}
		_out?.Start();
		_mic.Start();
		_t = new Thread(Loop)
		{
			IsBackground = true,
			Name = "wake mic",
			Priority = ThreadPriority.AboveNormal
		};
		_t.Start();
	}

	private void Speakers(short[] s, int n, long at)
	{
		for (int i = 0; i < n * 2; i += 7)
		{
			short num = s[i];
			if ((num > 150 || num < -150) ? true : false)
			{
				Interlocked.Exchange(ref _soundAt, Environment.TickCount64);
				break;
			}
		}
		if (_next < 0 || Math.Abs((double)(at - _next) - _outOff) > 320.0)
		{
			if (_next < 0 || at - _next >= 32000 || at < _next - 32000)
			{
				Array.Clear(_l);
				Array.Clear(_r);
			}
			else
			{
				for (long num2 = _next; num2 < at; num2++)
				{
					_l[num2 % 32000] = (_r[num2 % 32000] = 0f);
				}
			}
			_next = at;
			_outOff = 0.0;
			_micRef = _micOff;
		}
		_outOff += 0.01 * ((double)(at - _next) - _outOff);
		double num3 = _outOff - (_micOff - _micRef);
		if (_slip == 0 && Math.Abs(num3) > 8.0)
		{
			_slip = Math.Sign(num3);
		}
		else if (_slip != 0 && num3 * (double)_slip < 1.0)
		{
			_slip = 0;
		}
		int num4 = 0;
		if (_slip > 0)
		{
			_l[_next % 32000] = (float)s[0] / 32768f;
			_r[_next % 32000] = (float)s[1] / 32768f;
			_next++;
			_outOff -= 1.0;
		}
		else if (_slip < 0)
		{
			num4 = 1;
			_outOff += 1.0;
		}
		int num5 = num4;
		while (num5 < n)
		{
			_l[_next % 32000] = (float)s[num5 * 2] / 32768f;
			_r[_next % 32000] = (float)s[num5 * 2 + 1] / 32768f;
			num5++;
			_next++;
		}
	}

	private void Take(long at, float[] l, float[] r)
	{
		int num = 0;
		while (num < 256)
		{
			bool flag = at >= 0 && at < _next && at >= _next - 32000;
			l[num] = (flag ? _l[at % 32000] : 0f);
			r[num] = (flag ? _r[at % 32000] : 0f);
			num++;
			at++;
		}
	}

	private void Mic(short[] s, int n, long at)
	{
		long num = _mAt + _mn;
		if (_mAt < 0 || Math.Abs((double)(at - num) - _micOff) > 320.0)
		{
			_mAt = at - _mn;
			_micOff = 0.0;
			_micRef = 0.0;
		}
		else
		{
			_micOff += 0.01 * ((double)(at - num) - _micOff);
			if (Math.Abs(_micOff) >= 4.0)
			{
				int num2 = (int)_micOff;
				_mAt += num2;
				_micOff -= num2;
			}
		}
		if (_mn + n > _m.Length)
		{
			int num3 = _mn + n - _m.Length;
			if (num3 > _mn)
			{
				return;
			}
			Array.Copy(_m, num3, _m, 0, _mn - num3);
			_mn -= num3;
			_mAt += num3;
		}
		for (int i = 0; i < n; i++)
		{
			_m[_mn + i] = (float)s[i] / 32768f;
		}
		_mn += n;
	}

	private static void Drain(AudioCaptureClient c, int ch, Action<short[], int, long> to)
	{
		while (c.GetNextPacketSize() > 0)
		{
			int numFramesToRead;
			AudioClientBufferFlags bufferFlags;
			long devicePosition;
			long qpcPosition;
			IntPtr buffer = c.GetBuffer(out numFramesToRead, out bufferFlags, out devicePosition, out qpcPosition);
			short[] array = new short[Math.Max(1, numFramesToRead * ch)];
			if ((bufferFlags & AudioClientBufferFlags.Silent) == 0 && numFramesToRead > 0)
			{
				Marshal.Copy(buffer, array, 0, numFramesToRead * ch);
			}
			c.ReleaseBuffer(numFramesToRead);
			long arg = (((bufferFlags & AudioClientBufferFlags.TimestampError) != 0 || qpcPosition <= 0) ? (Now - numFramesToRead) : ((long)((double)qpcPosition / 10000000.0 * 16000.0)));
			if (numFramesToRead > 0)
			{
				to(array, numFramesToRead, arg);
			}
		}
	}

	private void Loop()
	{
		float[] array = new float[256];
		float[] array2 = new float[256];
		float[] array3 = new float[256];
		Exception obj = null;
		try
		{
			while (!_stop)
			{
				Thread.Sleep(20);
				if (_outCap != null)
				{
					try
					{
						Drain(_outCap, 2, Speakers);
					}
					catch (Exception ex)
					{
						Log.Write("wake speakers: " + ex.Message);
						_outCap = null;
						OutId = "";
					}
				}
				Drain(_micCap, 1, Mic);
				int i = 0;
				long now = Now;
				for (; _mn - i >= 256; i += 256)
				{
					long num = _mAt + i + 320;
					if (_outCap != null && _next < num + 256 && now < num + 256 + 2000)
					{
						break;
					}
				}
				if (i == 0)
				{
					continue;
				}
				short[] array4 = new short[i];
				for (int j = 0; j < i; j += 256)
				{
					Array.Copy(_m, j, array, 0, 256);
					if (_outCap != null)
					{
						Take(_mAt + j + 320, array2, array3);
						_echo.Process(array, array2, array3);
					}
					for (int k = 0; k < 256; k++)
					{
						array4[j + k] = (short)Math.Clamp(array[k] * 32768f, -32768f, 32767f);
					}
				}
				_mn -= i;
				Array.Copy(_m, i, _m, 0, _mn);
				_mAt += i;
				Out.TryAdd(array4);
			}
		}
		catch (Exception ex2)
		{
			obj = ex2;
		}
		if (!_stop)
		{
			this.Stopped?.Invoke(obj);
		}
	}

	public void Dispose()
	{
		_stop = true;
		_t.Join(1000);
		try
		{
			_mic.Stop();
		}
		catch
		{
		}
		try
		{
			_out?.Stop();
		}
		catch
		{
		}
		try
		{
			_mic.Dispose();
		}
		catch
		{
		}
		try
		{
			_out?.Dispose();
		}
		catch
		{
		}
	}
}
