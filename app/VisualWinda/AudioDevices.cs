using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;

namespace VisualWinda;

public static class AudioDevices
{
	[ComImport]
	[Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
	private class PolicyConfigClient
	{
	}

	[ComImport]
	[Guid("f8679f50-850a-41cf-9c72-430f290290c8")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IPolicyConfig
	{
		[PreserveSig]
		int GetMixFormat(IntPtr a, IntPtr b);

		[PreserveSig]
		int GetDeviceFormat(IntPtr a, int b, IntPtr c);

		[PreserveSig]
		int ResetDeviceFormat(IntPtr a);

		[PreserveSig]
		int SetDeviceFormat(IntPtr a, IntPtr b, IntPtr c);

		[PreserveSig]
		int GetProcessingPeriod(IntPtr a, int b, IntPtr c, IntPtr d);

		[PreserveSig]
		int SetProcessingPeriod(IntPtr a, IntPtr b);

		[PreserveSig]
		int GetShareMode(IntPtr a, IntPtr b);

		[PreserveSig]
		int SetShareMode(IntPtr a, IntPtr b);

		[PreserveSig]
		int GetPropertyValue(IntPtr a, IntPtr b, IntPtr c);

		[PreserveSig]
		int SetPropertyValue(IntPtr a, IntPtr b, IntPtr c);

		[PreserveSig]
		int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);

		[PreserveSig]
		int SetEndpointVisibility(IntPtr a, int b);
	}

	private static readonly MMDeviceEnumerator En = new MMDeviceEnumerator();

	private static readonly object VmGate = new object();

	private static MMDeviceEnumerator _vmEn;

	private static MMDevice _vmDev;

	private static long _vmAt;

	public static bool IsMuted
	{
		get
		{
			try
			{
				return En.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia).AudioEndpointVolume.Mute;
			}
			catch
			{
				return false;
			}
		}
	}

	public static List<(string id, string name)> List()
	{
		List<(string, string)> list = new List<(string, string)>();
		try
		{
			foreach (MMDevice item in En.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
			{
				list.Add((item.ID, item.FriendlyName));
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
		return list;
	}

	public static (string id, string name) Default()
	{
		try
		{
			MMDevice defaultAudioEndpoint = En.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
			return (id: defaultAudioEndpoint.ID, name: defaultAudioEndpoint.FriendlyName);
		}
		catch
		{
			return (id: null, name: null);
		}
	}

	public static (double v, bool muted, string name) Snapshot()
	{
		try
		{
			using MMDeviceEnumerator mMDeviceEnumerator = new MMDeviceEnumerator();
			using MMDevice mMDevice = mMDeviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
			AudioEndpointVolume audioEndpointVolume = mMDevice.AudioEndpointVolume;
			return (v: audioEndpointVolume.MasterVolumeLevelScalar, muted: audioEndpointVolume.Mute, name: mMDevice.FriendlyName);
		}
		catch
		{
			return (v: 0.5, muted: false, name: null);
		}
	}

	public static (double v, bool muted) VolumeMute()
	{
		lock (VmGate)
		{
			try
			{
				long tickCount = Environment.TickCount64;
				if (_vmDev == null || tickCount - _vmAt > 5000)
				{
					if (_vmEn == null)
					{
						_vmEn = new MMDeviceEnumerator();
					}
					MMDevice defaultAudioEndpoint = _vmEn.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
					if (_vmDev == null || defaultAudioEndpoint.ID != _vmDev.ID)
					{
						MMDevice vmDev = _vmDev;
						_vmDev = defaultAudioEndpoint;
						try
						{
							vmDev?.Dispose();
						}
						catch
						{
						}
					}
					else
					{
						defaultAudioEndpoint.Dispose();
					}
					_vmAt = tickCount;
				}
				AudioEndpointVolume audioEndpointVolume = _vmDev.AudioEndpointVolume;
				return (v: audioEndpointVolume.MasterVolumeLevelScalar, muted: audioEndpointVolume.Mute);
			}
			catch
			{
				try
				{
					_vmDev?.Dispose();
				}
				catch
				{
				}
				_vmDev = null;
				_vmEn = null;
				return (v: 0.5, muted: false);
			}
		}
	}

	public static bool IsHeadphones(string name)
	{
		string text = (name ?? "").ToLowerInvariant();
		if (!text.Contains("наушник") && !text.Contains("headphone") && !text.Contains("headset") && !text.Contains("airpods") && !text.Contains("buds"))
		{
			return text.Contains("гарнитур");
		}
		return true;
	}

	public static void ToggleMute()
	{
		try
		{
			AudioEndpointVolume audioEndpointVolume = En.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia).AudioEndpointVolume;
			audioEndpointVolume.Mute = !audioEndpointVolume.Mute;
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	public static void SetDefault(string id)
	{
		try
		{
			IPolicyConfig policyConfig = (IPolicyConfig)new PolicyConfigClient();
			for (int i = 0; i < 3; i++)
			{
				policyConfig.SetDefaultEndpoint(id, i);
			}
			Marshal.ReleaseComObject(policyConfig);
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}
}
