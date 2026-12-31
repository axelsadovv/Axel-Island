using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VisualWinda;

public static class CaptureArea
{
	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate int EnumFn(IntPtr self, uint i, out IntPtr item);

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate int DescFn(IntPtr self, IntPtr desc);

	public static Screen[] Screens => (from x in Screen.AllScreens
		orderby x.Bounds.X, x.Bounds.Y
		select x).ToArray();

	public static Screen Pick(string v)
	{
		Screen[] screens = Screens;
		if (screens.Length < 2)
		{
			return Screen.PrimaryScreen;
		}
		if (v == "all")
		{
			return null;
		}
		if (v == "mouse")
		{
			return Screen.FromPoint(Cursor.Position);
		}
		if (int.TryParse(v, out var result) && result >= 1 && result <= screens.Length)
		{
			return screens[result - 1];
		}
		return Screen.PrimaryScreen;
	}

	public static Rectangle Bounds(string v)
	{
		return Pick(v)?.Bounds ?? SystemInformation.VirtualScreen;
	}

	public static List<string> FfmpegInputs(string v)
	{
		List<string> list = new List<string>();
		Screen screen = Pick(v);
		string text = "";
		if (screen != null)
		{
			int num = DxgiOutput(screen.DeviceName);
			if (num >= 0)
			{
				list.Add($"-f lavfi -i ddagrab=output_idx={num}:framerate=30 -c:v h264_nvenc -cq 24 -preset p4");
				list.Add($"-f lavfi -i ddagrab=output_idx={num}:framerate=30 -c:v h264_amf -quality speed -rc cqp -qp_i 24 -qp_p 26");
			}
			Rectangle bounds = screen.Bounds;
			text = $"-offset_x {bounds.Left} -offset_y {bounds.Top} -video_size {bounds.Width}x{bounds.Height} ";
		}
		list.Add("-f gdigrab -framerate 30 -draw_mouse 1 " + text + "-i desktop -vf crop=trunc(iw/2)*2:trunc(ih/2)*2 -c:v libx264 -preset ultrafast -crf 24 -pix_fmt yuv420p");
		return list;
	}

	[DllImport("dxgi.dll")]
	private static extern int CreateDXGIFactory1(ref Guid iid, out IntPtr factory);

	private static T Fn<T>(IntPtr obj, int slot) where T : Delegate
	{
		return Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj), slot * IntPtr.Size));
	}

	public static int DxgiOutput(string device)
	{
		IntPtr factory = IntPtr.Zero;
		IntPtr item = IntPtr.Zero;
		IntPtr intPtr = IntPtr.Zero;
		try
		{
			Guid iid = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
			if (CreateDXGIFactory1(ref iid, out factory) < 0)
			{
				return -1;
			}
			if (Fn<EnumFn>(factory, 7)(factory, 0u, out item) < 0)
			{
				return -1;
			}
			intPtr = Marshal.AllocHGlobal(96);
			IntPtr item2;
			for (uint num = 0u; num < 16 && Fn<EnumFn>(item, 7)(item, num, out item2) >= 0; num++)
			{
				try
				{
					if (Fn<DescFn>(item2, 7)(item2, intPtr) < 0 || !string.Equals(Marshal.PtrToStringUni(intPtr), device, StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
					return (Marshal.ReadInt32(intPtr, 84) > 1) ? (-1) : ((int)num);
				}
				finally
				{
					Marshal.Release(item2);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("dxgi: " + ex.Message);
		}
		finally
		{
			if (intPtr != IntPtr.Zero)
			{
				Marshal.FreeHGlobal(intPtr);
			}
			if (item != IntPtr.Zero)
			{
				Marshal.Release(item);
			}
			if (factory != IntPtr.Zero)
			{
				Marshal.Release(factory);
			}
		}
		return -1;
	}
}
