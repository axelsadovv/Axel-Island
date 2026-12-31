using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using NAudio.CoreAudioApi;

namespace VisualWinda;

public static class AudioVolume
{
	[ComImport]
	[Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
	private class MMDeviceEnumeratorCom
	{
	}

	[ComImport]
	[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IMMDeviceEnumerator
	{
		int NotImpl1();

		[PreserveSig]
		int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
	}

	[ComImport]
	[Guid("D666063F-1587-4E43-81F1-B948E807363F")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IMMDevice
	{
		[PreserveSig]
		int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
	}

	[ComImport]
	[Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IAudioEndpointVolume
	{
		int RegisterControlChangeNotify(IntPtr p);

		int UnregisterControlChangeNotify(IntPtr p);

		int GetChannelCount(out uint c);

		int SetMasterVolumeLevel(float level, ref Guid ctx);

		int SetMasterVolumeLevelScalar(float level, ref Guid ctx);

		int GetMasterVolumeLevel(out float level);

		int GetMasterVolumeLevelScalar(out float level);
	}

	private static MMDeviceEnumerator _en;

	private static double _last = -1.0;

	private static int _errors;

	private static double _want;

	private static int _busy;

	private static bool _toldOther;

	private static IAudioEndpointVolume Get()
	{
		((IMMDeviceEnumerator)new MMDeviceEnumeratorCom()).GetDefaultAudioEndpoint(0, 1, out var device);
		Guid iid = typeof(IAudioEndpointVolume).GUID;
		device.Activate(ref iid, 23, IntPtr.Zero, out var iface);
		return (IAudioEndpointVolume)iface;
	}

	private static AudioEndpointVolume Endpoint()
	{
		if (_en == null)
		{
			_en = new MMDeviceEnumerator();
		}
		try
		{
			return _en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia).AudioEndpointVolume;
		}
		catch
		{
			_en = new MMDeviceEnumerator();
			return _en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console).AudioEndpointVolume;
		}
	}

	private static void Fail(string where, Exception ex)
	{
		if (_errors++ < 5)
		{
			Log.Write("volume " + where + ": " + ex.Message);
		}
	}

	private static void Playing(double v)
	{
		_want = v;
		if (Interlocked.Exchange(ref _busy, 1) == 1)
		{
			return;
		}
		Task.Run(async delegate
		{
			_ = 2;
			try
			{
				double done = -1.0;
				List<MMDevice> others = new List<MMDevice>();
				using MMDeviceEnumerator en = new MMDeviceEnumerator();
				using MMDevice def = en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
				bool flag = def.AudioMeterInformation.MasterPeakValue < 0.0005f;
				if (flag)
				{
					await Task.Delay(60);
					flag = def.AudioMeterInformation.MasterPeakValue < 0.0005f;
				}
				if (flag)
				{
					foreach (MMDevice item in en.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
					{
						if (item.ID != def.ID && item.DeviceFriendlyName == def.DeviceFriendlyName && item.AudioMeterInformation.MasterPeakValue >= 0.0005f)
						{
							others.Add(item);
						}
						else
						{
							item.Dispose();
						}
					}
				}
				if (others.Count > 0 && !_toldOther)
				{
					_toldOther = true;
					Log.Write("volume: звук идёт не через основное устройство, меняю громкость и там");
				}
				int still = 0;
				while (others.Count > 0 && still < 10)
				{
					double want = _want;
					if (want == done)
					{
						still++;
						await Task.Delay(100);
					}
					else
					{
						foreach (MMDevice item2 in others)
						{
							item2.AudioEndpointVolume.MasterVolumeLevelScalar = (float)want;
						}
						done = want;
						still = 0;
						await Task.Delay(40);
					}
				}
				foreach (MMDevice item3 in others)
				{
					item3.Dispose();
				}
				float masterVolumeLevelScalar = def.AudioEndpointVolume.MasterVolumeLevelScalar;
				if (Math.Abs((double)masterVolumeLevelScalar - _want) > 0.05 && _errors++ < 5)
				{
					Log.Write($"volume: устройство не послушалось, просили {_want:0.00}, стоит {masterVolumeLevelScalar:0.00}");
				}
			}
			catch (Exception ex)
			{
				Fail("playing", ex);
			}
			finally
			{
				Interlocked.Exchange(ref _busy, 0);
			}
		});
	}

	public static double Get01()
	{
		try
		{
			return _last = Endpoint().MasterVolumeLevelScalar;
		}
		catch (Exception ex)
		{
			Fail("get", ex);
		}
		try
		{
			Get().GetMasterVolumeLevelScalar(out var level);
			_last = level;
			return level;
		}
		catch (Exception ex2)
		{
			Fail("get2", ex2);
		}
		if (!(_last >= 0.0))
		{
			return 0.5;
		}
		return _last;
	}

	public static void Set01(double v)
	{
		v = Math.Clamp(v, 0.0, 1.0);
		_last = v;
		try
		{
			Endpoint().MasterVolumeLevelScalar = (float)v;
			Playing(v);
			return;
		}
		catch (Exception ex)
		{
			Fail("set", ex);
		}
		try
		{
			Guid ctx = Guid.Empty;
			Get().SetMasterVolumeLevelScalar((float)v, ref ctx);
		}
		catch (Exception ex2)
		{
			Fail("set2", ex2);
		}
	}
}
