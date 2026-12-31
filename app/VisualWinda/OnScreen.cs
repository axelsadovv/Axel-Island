using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace VisualWinda;

internal static class OnScreen
{
	public static Screen Find(string name)
	{
		return Screen.AllScreens.FirstOrDefault((Screen s) => s.DeviceName == name) ?? Screen.PrimaryScreen;
	}

	public static void Place(IntPtr h, Rectangle area, double fx, double fy, double ax, double ay)
	{
		if (h != IntPtr.Zero && Native.GetWindowRect(h, out var r))
		{
			int num = r.Right - r.Left;
			int num2 = r.Bottom - r.Top;
			int val = (int)Math.Round((double)area.Left + (double)area.Width * fx - (double)num * ax);
			int val2 = (int)Math.Round((double)area.Top + (double)area.Height * fy - (double)num2 * ay);
			val = Math.Max(area.Left, Math.Min(area.Right - num, val));
			val2 = Math.Max(area.Top, Math.Min(area.Bottom - num2, val2));
			if (val != r.Left || val2 != r.Top)
			{
				Native.SetWindowPos(h, IntPtr.Zero, val, val2, 0, 0, 21u);
			}
		}
	}

	public static (double fx, double fy) Read(IntPtr h, Rectangle area, double ax, double ay)
	{
		Native.GetWindowRect(h, out var r);
		return (fx: ((double)r.Left + (double)(r.Right - r.Left) * ax - (double)area.Left) / (double)area.Width, fy: ((double)r.Top + (double)(r.Bottom - r.Top) * ay - (double)area.Top) / (double)area.Height);
	}
}
