using System;
using System.Collections.Generic;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace VisualWinda;

public static class MonitorBrightness
{
	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct PHYSICAL_MONITOR
	{
		public IntPtr h;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string desc;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct MONITORINFOEX
	{
		public int cbSize;

		public RECT rc;

		public RECT work;

		public uint flags;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string dev;
	}

	private struct RECT
	{
		public int l;

		public int t;

		public int r;

		public int b;
	}

	private delegate bool MonitorEnumProc(IntPtr hMon, IntPtr hdc, IntPtr rect, IntPtr data);

	private sealed class Ddc
	{
		public IntPtr H;

		public string Name;

		public uint Max = 100u;
	}

	private enum Kind
	{
		Unknown,
		Laptop,
		Ddc,
		Gamma
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct DISPLAY_DEVICE
	{
		public int cb;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string Name;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string Text;

		public int Flags;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string Id;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string Key;
	}

	private static readonly object _hw = new object();

	private static List<Ddc> _ddc = new List<Ddc>();

	private static PHYSICAL_MONITOR[][] _raw = Array.Empty<PHYSICAL_MONITOR[]>();

	private static Kind _kind = Kind.Unknown;

	private static readonly Dictionary<string, ushort[]> _orig = new Dictionary<string, ushort[]>();

	private static int _pending = -1;

	private static int _busy;

	public static string LastSet = "";

	private static string _seen;

	public static int Current { get; private set; } = -1;


	public static string Mode => _kind.ToString();

	[DllImport("user32.dll")]
	private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc cb, IntPtr data);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern bool GetMonitorInfo(IntPtr hMon, ref MONITORINFOEX mi);

	[DllImport("dxva2.dll")]
	private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMon, out uint n);

	[DllImport("dxva2.dll")]
	private static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMon, uint n, [Out] PHYSICAL_MONITOR[] arr);

	[DllImport("dxva2.dll")]
	private static extern bool DestroyPhysicalMonitors(uint n, PHYSICAL_MONITOR[] arr);

	[DllImport("dxva2.dll")]
	private static extern bool GetVCPFeatureAndVCPFeatureReply(IntPtr h, byte code, IntPtr type, out uint cur, out uint max);

	[DllImport("dxva2.dll")]
	private static extern bool SetVCPFeature(IntPtr h, byte code, uint value);

	[DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr CreateDC(string drv, string dev, string o, IntPtr init);

	[DllImport("gdi32.dll")]
	private static extern bool DeleteDC(IntPtr dc);

	[DllImport("gdi32.dll")]
	private static extern bool GetDeviceGammaRamp(IntPtr dc, ushort[] ramp);

	[DllImport("gdi32.dll")]
	private static extern bool SetDeviceGammaRamp(IntPtr dc, ushort[] ramp);

	public static Task<int?> GetAsync()
	{
		return Task.Run((Func<int?>)delegate
		{
			lock (_hw)
			{
				Detect();
				uint cur;
				uint max;
				if (_kind == Kind.Laptop)
				{
					int? num = LaptopGet();
					if (num.HasValue)
					{
						Current = num.Value;
					}
				}
				else if (_kind == Kind.Ddc && _ddc.Count > 0 && GetVCPFeatureAndVCPFeatureReply(_ddc[0].H, 16, IntPtr.Zero, out cur, out max) && max != 0)
				{
					Current = (int)Math.Round((double)cur * 100.0 / (double)max);
				}
				else
				{
					Current = Settings.Current.SoftBrightness;
				}
				return Current;
			}
		});
	}

	public static void Set(int v)
	{
		v = Math.Clamp(v, 0, 100);
		Current = v;
		Interlocked.Exchange(ref _pending, v);
		if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
		{
			return;
		}
		Task.Run(delegate
		{
			while (true)
			{
				int num = Interlocked.Exchange(ref _pending, -1);
				if (num < 0)
				{
					Interlocked.Exchange(ref _busy, 0);
					if (Volatile.Read(ref _pending) < 0 || Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
					{
						break;
					}
				}
				else
				{
					lock (_hw)
					{
						try
						{
							Apply(num);
						}
						catch (Exception ex)
						{
							LastSet = ex.Message;
						}
					}
				}
			}
		});
	}

	public static void Step(int delta)
	{
		Set(((Current >= 0) ? Current : Settings.Current.SoftBrightness) + delta);
		PowerWatch.ShowBrightness(Current, force: true);
	}

	public static void Restore()
	{
		if (Settings.Current.SoftBrightness < 100)
		{
			Set(Settings.Current.SoftBrightness);
		}
	}

	public static void Reset()
	{
		lock (_hw)
		{
			foreach (KeyValuePair<string, ushort[]> item in _orig)
			{
				GammaSet(item.Key, item.Value);
			}
		}
	}

	private static void Apply(int want)
	{
		Detect();
		if (_kind == Kind.Laptop)
		{
			LaptopSet(want);
			LastSet = "laptop";
			return;
		}
		if (_kind == Kind.Ddc)
		{
			foreach (Ddc item in _ddc)
			{
				SetVCPFeature(item.H, 16, (uint)Math.Round((double)(want * item.Max) / 100.0));
			}
			for (int i = 0; i < 3; i++)
			{
				Thread.Sleep(250 + i * 250);
				if (_ddc.Count > 0 && GetVCPFeatureAndVCPFeatureReply(_ddc[0].H, 16, IntPtr.Zero, out var cur, out var max) && max != 0 && Math.Abs((double)cur * 100.0 / (double)max - (double)want) <= 3.0)
				{
					if (Settings.Current.SoftBrightness < 100)
					{
						GammaAll(100);
						Settings.Current.SoftBrightness = 100;
					}
					LastSet = "ddc";
					return;
				}
			}
			Settings.Current.DdcBrokenFor = Monitors();
			_kind = Kind.Gamma;
		}
		GammaAll(want);
		Settings.Current.SoftBrightness = want;
		LastSet = "gamma";
	}

	private static void Detect()
	{
		if (_kind != 0)
		{
			return;
		}
		if (LaptopGet().HasValue)
		{
			_kind = Kind.Laptop;
			return;
		}
		if (Settings.Current.DdcBrokenFor != Monitors())
		{
			ScanDdc();
		}
		_kind = ((_ddc.Count > 0) ? Kind.Ddc : Kind.Gamma);
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern bool EnumDisplayDevices(string dev, uint i, ref DISPLAY_DEVICE d, uint flags);

	private static string Monitors()
	{
		List<string> list = new List<string>();
		foreach (string item in Screens())
		{
			for (uint num = 0u; num < 4; num++)
			{
				DISPLAY_DEVICE dISPLAY_DEVICE = default(DISPLAY_DEVICE);
				dISPLAY_DEVICE.cb = Marshal.SizeOf<DISPLAY_DEVICE>();
				DISPLAY_DEVICE d = dISPLAY_DEVICE;
				if (!EnumDisplayDevices(item, num, ref d, 0u))
				{
					break;
				}
				if (((uint)d.Flags & (true ? 1u : 0u)) != 0)
				{
					list.Add((d.Id ?? "").Split('{')[0]);
				}
			}
		}
		list.Sort(StringComparer.Ordinal);
		if (list.Count <= 0)
		{
			return "?";
		}
		return string.Join("|", list);
	}

	public static void ScreensChanged()
	{
		Task.Run(delegate
		{
			lock (_hw)
			{
				try
				{
					string text = Monitors();
					if (_seen == null || !(_seen == text) || _kind == Kind.Ddc)
					{
						_seen = text;
						_kind = Kind.Unknown;
					}
				}
				catch
				{
				}
			}
		});
	}

	private static void ScanDdc()
	{
		PHYSICAL_MONITOR[][] raw = _raw;
		foreach (PHYSICAL_MONITOR[] array in raw)
		{
			try
			{
				DestroyPhysicalMonitors((uint)array.Length, array);
			}
			catch
			{
			}
		}
		List<Ddc> list = new List<Ddc>();
		List<PHYSICAL_MONITOR[]> raws = new List<PHYSICAL_MONITOR[]>();
		EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr h, IntPtr dc, IntPtr rc, IntPtr d)
		{
			try
			{
				if (!GetNumberOfPhysicalMonitorsFromHMONITOR(h, out var n) || n == 0)
				{
					return true;
				}
				PHYSICAL_MONITOR[] array2 = new PHYSICAL_MONITOR[n];
				if (!GetPhysicalMonitorsFromHMONITOR(h, n, array2))
				{
					return true;
				}
				raws.Add(array2);
				PHYSICAL_MONITOR[] array3 = array2;
				for (int j = 0; j < array3.Length; j++)
				{
					PHYSICAL_MONITOR pHYSICAL_MONITOR = array3[j];
					if (GetVCPFeatureAndVCPFeatureReply(pHYSICAL_MONITOR.h, 16, IntPtr.Zero, out var _, out var max) && max != 0)
					{
						list.Add(new Ddc
						{
							H = pHYSICAL_MONITOR.h,
							Name = pHYSICAL_MONITOR.desc,
							Max = max
						});
					}
				}
			}
			catch
			{
			}
			return true;
		}, IntPtr.Zero);
		_ddc = list;
		_raw = raws.ToArray();
	}

	private static List<string> Screens()
	{
		List<string> res = new List<string>();
		EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr h, IntPtr dc, IntPtr rc, IntPtr d)
		{
			MONITORINFOEX mONITORINFOEX = default(MONITORINFOEX);
			mONITORINFOEX.cbSize = Marshal.SizeOf<MONITORINFOEX>();
			MONITORINFOEX mi = mONITORINFOEX;
			if (GetMonitorInfo(h, ref mi))
			{
				res.Add(mi.dev);
			}
			return true;
		}, IntPtr.Zero);
		return res;
	}

	private static void GammaAll(int v)
	{
		foreach (string item in Screens())
		{
			if (!_orig.ContainsKey(item))
			{
				ushort[] array = new ushort[768];
				IntPtr intPtr = CreateDC(null, item, null, IntPtr.Zero);
				bool num = intPtr != IntPtr.Zero && GetDeviceGammaRamp(intPtr, array);
				if (intPtr != IntPtr.Zero)
				{
					DeleteDC(intPtr);
				}
				if (!num)
				{
					for (int i = 0; i < 256; i++)
					{
						array[i] = (array[256 + i] = (array[512 + i] = (ushort)(i * 257)));
					}
				}
				_orig[item] = array;
			}
			ushort[] array2 = _orig[item];
			for (double num2 = 0.3 + 0.7 * (double)v / 100.0; num2 <= 1.0001; num2 += 0.05)
			{
				ushort[] array3 = new ushort[768];
				for (int j = 0; j < 768; j++)
				{
					array3[j] = (ushort)Math.Clamp((double)(int)array2[j] * Math.Min(1.0, num2), 0.0, 65535.0);
				}
				if (GammaSet(item, array3))
				{
					break;
				}
			}
		}
	}

	private static bool GammaSet(string dev, ushort[] ramp)
	{
		IntPtr intPtr = CreateDC(null, dev, null, IntPtr.Zero);
		if (intPtr == IntPtr.Zero)
		{
			return false;
		}
		try
		{
			return SetDeviceGammaRamp(intPtr, ramp);
		}
		finally
		{
			DeleteDC(intPtr);
		}
	}

	public static double GammaFactor()
	{
		foreach (string item in Screens())
		{
			ushort[] array = new ushort[768];
			IntPtr intPtr = CreateDC(null, item, null, IntPtr.Zero);
			if (intPtr == IntPtr.Zero)
			{
				continue;
			}
			try
			{
				if (!GetDeviceGammaRamp(intPtr, array))
				{
					continue;
				}
			}
			finally
			{
				DeleteDC(intPtr);
			}
			ushort[] value;
			double num = (_orig.TryGetValue(item, out value) ? value[200] : 51400);
			return (num > 0.0) ? Math.Round((double)(int)array[200] / num, 2) : 1.0;
		}
		return -1.0;
	}

	private static int? LaptopGet()
	{
		try
		{
			using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("root\\WMI", "SELECT CurrentBrightness FROM WmiMonitorBrightness");
			using ManagementObjectCollection.ManagementObjectEnumerator managementObjectEnumerator = managementObjectSearcher.Get().GetEnumerator();
			if (managementObjectEnumerator.MoveNext())
			{
				return Convert.ToInt32(((ManagementObject)managementObjectEnumerator.Current)["CurrentBrightness"]);
			}
		}
		catch
		{
		}
		return null;
	}

	private static void LaptopSet(int v)
	{
		try
		{
			using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM WmiMonitorBrightnessMethods");
			foreach (ManagementObject item in managementObjectSearcher.Get())
			{
				item.InvokeMethod("WmiSetBrightness", new object[2]
				{
					1u,
					(byte)v
				});
			}
		}
		catch
		{
		}
	}
}
