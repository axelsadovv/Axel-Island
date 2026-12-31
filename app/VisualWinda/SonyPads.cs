using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace VisualWinda;

internal static class SonyPads
{
	private struct HIDD_ATTRIBUTES
	{
		public int Size;

		public ushort VendorID;

		public ushort ProductID;

		public ushort VersionNumber;
	}

	private struct HIDP_CAPS
	{
		public ushort Usage;

		public ushort UsagePage;

		public ushort InputReportByteLength;

		public ushort OutputReportByteLength;

		public ushort FeatureReportByteLength;

		[MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
		public ushort[] Reserved;

		public ushort a;

		public ushort b;

		public ushort c;

		public ushort d;

		public ushort e;

		public ushort f;

		public ushort g;

		public ushort h;

		public ushort i;

		public ushort j;
	}

	private struct SP_DEVICE_INTERFACE_DATA
	{
		public int cbSize;

		public Guid g;

		public int f;

		public IntPtr r;
	}

	private static readonly HashSet<ushort> DualSense = new HashSet<ushort> { 3302, 3570 };

	private static readonly HashSet<ushort> DualShock = new HashSet<ushort> { 1476, 2508 };

	[DllImport("hid.dll")]
	private static extern void HidD_GetHidGuid(out Guid g);

	[DllImport("hid.dll")]
	private static extern bool HidD_GetAttributes(SafeFileHandle h, ref HIDD_ATTRIBUTES a);

	[DllImport("hid.dll")]
	private static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);

	[DllImport("hid.dll")]
	private static extern bool HidD_FreePreparsedData(IntPtr p);

	[DllImport("hid.dll")]
	private static extern int HidP_GetCaps(IntPtr p, out HIDP_CAPS c);

	[DllImport("setupapi.dll", SetLastError = true)]
	private static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr e, IntPtr w, int f);

	[DllImport("setupapi.dll", SetLastError = true)]
	private static extern bool SetupDiEnumDeviceInterfaces(IntPtr s, IntPtr d, ref Guid g, int i, ref SP_DEVICE_INTERFACE_DATA o);

	[DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr s, ref SP_DEVICE_INTERFACE_DATA d, IntPtr detail, int size, out int req, IntPtr di);

	[DllImport("setupapi.dll")]
	private static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern SafeFileHandle CreateFile(string n, uint a, uint s, IntPtr sa, uint c, uint f, IntPtr t);

	private static List<string> Paths()
	{
		List<string> list = new List<string>();
		HidD_GetHidGuid(out var g);
		IntPtr intPtr = SetupDiGetClassDevs(ref g, IntPtr.Zero, IntPtr.Zero, 18);
		if (intPtr == IntPtr.Zero || intPtr == new IntPtr(-1))
		{
			return list;
		}
		try
		{
			for (int i = 0; i < 512; i++)
			{
				SP_DEVICE_INTERFACE_DATA sP_DEVICE_INTERFACE_DATA = default(SP_DEVICE_INTERFACE_DATA);
				sP_DEVICE_INTERFACE_DATA.cbSize = Marshal.SizeOf<SP_DEVICE_INTERFACE_DATA>();
				SP_DEVICE_INTERFACE_DATA o = sP_DEVICE_INTERFACE_DATA;
				if (!SetupDiEnumDeviceInterfaces(intPtr, IntPtr.Zero, ref g, i, ref o))
				{
					break;
				}
				SetupDiGetDeviceInterfaceDetail(intPtr, ref o, IntPtr.Zero, 0, out var req, IntPtr.Zero);
				if (req <= 0)
				{
					continue;
				}
				nint num = Marshal.AllocHGlobal(req);
				try
				{
					Marshal.WriteInt32(num, (IntPtr.Size == 8) ? 8 : 6);
					if (SetupDiGetDeviceInterfaceDetail(intPtr, ref o, num, req, out var _, IntPtr.Zero))
					{
						list.Add(Marshal.PtrToStringUni(num + 4));
					}
				}
				finally
				{
					Marshal.FreeHGlobal(num);
				}
			}
		}
		finally
		{
			SetupDiDestroyDeviceInfoList(intPtr);
		}
		return list;
	}

	public static async Task<List<DeviceBattery.Item>> Read()
	{
		List<DeviceBattery.Item> res = new List<DeviceBattery.Item>();
		try
		{
			foreach (string item in Paths())
			{
				if (!item.ToLowerInvariant().Contains("054c"))
				{
					continue;
				}
				try
				{
					HIDP_CAPS caps;
					using (SafeFileHandle info = CreateFile(item, 0u, 3u, IntPtr.Zero, 3u, 0u, IntPtr.Zero))
					{
						if (info.IsInvalid)
						{
							continue;
						}
						HIDD_ATTRIBUTES a = new HIDD_ATTRIBUTES
						{
							Size = Marshal.SizeOf<HIDD_ATTRIBUTES>()
						};
						if (!HidD_GetAttributes(info, ref a) || a.VendorID != 1356)
						{
							continue;
						}
						bool ds5 = DualSense.Contains(a.ProductID);
						bool flag = DualShock.Contains(a.ProductID);
						if ((!ds5 && !flag) || !HidD_GetPreparsedData(info, out var p))
						{
							continue;
						}
						HidP_GetCaps(p, out caps);
						HidD_FreePreparsedData(p);
						if (caps.InputReportByteLength < 32)
						{
							continue;
						}
						SafeFileHandle safeFileHandle = CreateFile(item, 2147483648u, 3u, IntPtr.Zero, 3u, 1073741824u, IntPtr.Zero);
						if (safeFileHandle.IsInvalid)
						{
							safeFileHandle.Dispose();
							continue;
						}
						using (FileStream fs = new FileStream(safeFileHandle, FileAccess.Read, caps.InputReportByteLength, isAsync: true))
						{
							byte[] buf = new byte[caps.InputReportByteLength];
							int? pct = null;
							bool charging = false;
							for (int tries = 0; tries < 4; tries++)
							{
								if (pct.HasValue)
								{
									break;
								}
								Task<int> t = fs.ReadAsync(buf, 0, buf.Length);
								if (await Task.WhenAny(t, Task.Delay(400)) != t)
								{
									break;
								}
								int result = t.Result;
								if (ds5)
								{
									int num = ((buf[0] == 1 && result >= 54 && caps.InputReportByteLength == 64) ? 53 : ((buf[0] == 49 && result >= 55) ? 54 : (-1)));
									if (num >= 0)
									{
										int num2 = buf[num] & 0xF;
										int num3 = buf[num] >> 4;
										charging = num3 == 1;
										pct = ((num3 == 2) ? 100 : Math.Min(100, num2 * 10 + 5));
									}
								}
								else
								{
									int num4 = ((buf[0] == 1 && result >= 31 && caps.InputReportByteLength == 64) ? 30 : ((buf[0] == 17 && result >= 33) ? 32 : (-1)));
									if (num4 >= 0)
									{
										int num5 = buf[num4] & 0xF;
										bool flag2 = (buf[num4] & 0x10) != 0;
										charging = flag2 && num5 < 11;
										pct = Math.Min(100, flag2 ? (num5 * 10) : (num5 * 10 + 5));
									}
								}
							}
							if (pct.HasValue)
							{
								int valueOrDefault = pct.GetValueOrDefault();
								if (valueOrDefault > 0)
								{
									res.Add(new DeviceBattery.Item((!ds5) ? "DualShock 4" : ((a.ProductID == 3570) ? "DualSense Edge" : "DualSense"), valueOrDefault, "\ue7fc", charging));
								}
							}
						}
						goto IL_0481;
					}
					IL_0481:
					caps = default(HIDP_CAPS);
				}
				catch
				{
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
		return res;
	}
}
