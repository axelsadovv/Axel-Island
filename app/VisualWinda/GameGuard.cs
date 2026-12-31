using System;
using System.Runtime.InteropServices;

namespace VisualWinda;

public static class GameGuard
{
	private const int StartMs = 4000;

	internal static Func<(bool exclusive, bool starting)> Probe;

	internal static Func<IntPtr> FgProbe;

	private static readonly object _lock = new object();

	private static IntPtr _fg;

	private static IntPtr _calm;

	private static long _fgAt = -4000L;

	private static long _modeAt = -4000L;

	internal static IntPtr Foreground
	{
		get
		{
			if (FgProbe == null)
			{
				return Native.GetForegroundWindow();
			}
			return FgProbe();
		}
	}

	public static bool Anywhere => Check(IntPtr.Zero);

	public static bool Exclusive
	{
		get
		{
			if (Probe == null)
			{
				return Native.ExclusiveGame;
			}
			return Probe().Item1;
		}
	}

	public static bool Starting
	{
		get
		{
			if (Probe == null)
			{
				return IsStarting(Foreground);
			}
			return Probe().Item2;
		}
	}

	private static bool ModeJustChanged
	{
		get
		{
			lock (_lock)
			{
				return Environment.TickCount64 - _modeAt < 4000;
			}
		}
	}

	public static void ScreenChanged()
	{
		lock (_lock)
		{
			_modeAt = Environment.TickCount64;
		}
	}

	public static bool Busy(IntPtr win)
	{
		return Check((win == IntPtr.Zero) ? IntPtr.Zero : Native.MonitorFromWindow(win, 2u));
	}

	private static bool Check(IntPtr mon)
	{
		try
		{
			if (Probe != null)
			{
				(bool, bool) tuple = Probe();
				return tuple.Item1 || tuple.Item2;
			}
			if (Native.ExclusiveGame)
			{
				lock (_lock)
				{
					_calm = IntPtr.Zero;
				}
				return true;
			}
			IntPtr foreground = Foreground;
			bool flag = IsStarting(foreground);
			if (flag && foreground != IntPtr.Zero && mon != IntPtr.Zero && Native.MonitorFromWindow(foreground, 2u) != mon)
			{
				return ModeJustChanged;
			}
			return flag;
		}
		catch
		{
			return false;
		}
	}

	private static bool IsStarting(IntPtr fg)
	{
		long tickCount = Environment.TickCount64;
		bool flag;
		lock (_lock)
		{
			if (fg != _fg)
			{
				_fg = fg;
				_fgAt = tickCount;
			}
			flag = tickCount - _modeAt < 4000;
			if (!flag && fg != IntPtr.Zero && fg == _calm)
			{
				return false;
			}
			if (!flag && tickCount - _fgAt >= 4000)
			{
				if (fg != IntPtr.Zero)
				{
					_calm = fg;
				}
				return false;
			}
		}
		if (fg == IntPtr.Zero)
		{
			return flag;
		}
		return Covers(fg);
	}

	private static bool Covers(IntPtr h)
	{
		if (h == Native.GetShellWindow() || h == Native.GetDesktopWindow())
		{
			return false;
		}
		Native.GetWindowThreadProcessId(h, out var pid);
		if (pid == Environment.ProcessId)
		{
			return false;
		}
		bool flag;
		switch (Native.ClassName(h))
		{
		case "Progman":
		case "WorkerW":
		case "Shell_TrayWnd":
		case "Shell_SecondaryTrayWnd":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return false;
		}
		long num = (long)Native.GetWindowLongPtr(h, -16);
		if (((num & 0xC00000) == 12582912 || (num & 0x40000) != 0) && (num & 0x1000000) != 0L)
		{
			return false;
		}
		if (!Native.GetWindowRect(h, out var r))
		{
			return false;
		}
		Native.MONITORINFO mONITORINFO = default(Native.MONITORINFO);
		mONITORINFO.cbSize = Marshal.SizeOf<Native.MONITORINFO>();
		Native.MONITORINFO mi = mONITORINFO;
		if (!Native.GetMonitorInfo(Native.MonitorFromWindow(h, 2u), ref mi))
		{
			return false;
		}
		Native.RECT rcMonitor = mi.rcMonitor;
		if (r.Left <= rcMonitor.Left && r.Top <= rcMonitor.Top && r.Right >= rcMonitor.Right)
		{
			return r.Bottom >= rcMonitor.Bottom;
		}
		return false;
	}
}
