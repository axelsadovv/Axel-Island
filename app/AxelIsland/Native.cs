using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace AxelIsland;

internal static class Native
{
	public struct POINT
	{
		public int X;

		public int Y;
	}

	public struct STYLESTRUCT
	{
		public uint styleOld;

		public uint styleNew;
	}

	public struct MARGINS
	{
		public int Left;

		public int Right;

		public int Top;

		public int Bottom;
	}

	public struct RECT
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;
	}

	public struct MONITORINFO
	{
		public int cbSize;

		public RECT rcMonitor;

		public RECT rcWork;

		public uint dwFlags;
	}

	public struct INPUT
	{
		public uint type;

		public InputUnion U;
	}

	[StructLayout(LayoutKind.Explicit)]
	public struct InputUnion
	{
		[FieldOffset(0)]
		public MOUSEINPUT mi;

		[FieldOffset(0)]
		public KEYBDINPUT ki;
	}

	public struct MOUSEINPUT
	{
		public int dx;

		public int dy;

		public uint mouseData;

		public uint dwFlags;

		public uint time;

		public IntPtr dwExtraInfo;
	}

	public struct KEYBDINPUT
	{
		public ushort wVk;

		public ushort wScan;

		public uint dwFlags;

		public uint time;

		public IntPtr dwExtraInfo;
	}

	public const int GWL_EXSTYLE = -20;

	public const int WS_EX_TOOLWINDOW = 128;

	public const int WS_EX_APPWINDOW = 262144;

	public const uint SWP_NOSIZE = 1u;

	public const uint SWP_NOMOVE = 2u;

	public const uint SWP_NOACTIVATE = 16u;

	public const uint SWP_NOZORDER = 4u;

	public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

	public const int WM_HOTKEY = 786;

	public const int WM_CLIPBOARDUPDATE = 797;

	public const uint MOD_ALT = 1u;

	public const uint MOD_CONTROL = 2u;

	public const uint MOD_SHIFT = 4u;

	public const uint MOD_WIN = 8u;

	public const uint MOD_NOREPEAT = 16384u;

	public static bool ExclusiveGame
	{
		get
		{
			try
			{
				int state;
				return SHQueryUserNotificationState(out state) == 0 && state == 3;
			}
			catch
			{
				return false;
			}
		}
	}

	[DllImport("dwmapi.dll")]
	public static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS m);

	[DllImport("gdi32.dll")]
	public static extern IntPtr CreateRectRgn(int l, int t, int r, int b);

	[DllImport("gdi32.dll")]
	public static extern int CombineRgn(IntPtr dst, IntPtr a, IntPtr b, int mode);

	[DllImport("gdi32.dll")]
	public static extern bool DeleteObject(IntPtr h);

	[DllImport("user32.dll")]
	public static extern int SetWindowRgn(IntPtr hwnd, IntPtr rgn, bool redraw);

	[DllImport("user32.dll")]
	public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint key, byte alpha, uint flags);

	[DllImport("shell32.dll")]
	private static extern int SHQueryUserNotificationState(out int state);

	[DllImport("user32.dll")]
	public static extern bool GetCursorPos(out POINT p);

	[DllImport("user32.dll")]
	public static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	public static extern bool GetWindowRect(IntPtr h, out RECT r);

	[DllImport("user32.dll")]
	public static extern bool IsWindowVisible(IntPtr h);

	[DllImport("user32.dll")]
	private static extern bool GetClientRect(IntPtr h, out RECT rect);

	[DllImport("user32.dll")]
	private static extern int MapWindowPoints(IntPtr from, IntPtr to, ref RECT rect, uint count);

	[DllImport("dwmapi.dll")]
	private static extern int DwmGetWindowAttribute(IntPtr h, int attribute, out int value, int size);

	// GetWindowRect includes the title bar and invisible resize borders.
	// Use client coordinates mapped to physical screen pixels on the same monitor.
	internal static bool IsFullscreenWindow(IntPtr window, IntPtr monitor)
	{
		const long Caption = 0x00C00000, ResizeFrame = 0x00040000, Maximized = 0x01000000, Minimized = 0x20000000;
		long style = (long)GetWindowLongPtr(window, -16);
		if ((style & Minimized) != 0 || !IsWindowVisible(window) ||
			((style & Maximized) != 0 && ((style & Caption) == Caption || (style & ResizeFrame) != 0)))
		{
			return false;
		}
		MONITORINFO info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
		if (!GetMonitorInfo(monitor, ref info) || !GetClientRect(window, out RECT client))
		{
			return false;
		}
		MapWindowPoints(window, IntPtr.Zero, ref client, 2);
		RECT screen = info.rcMonitor;
		if (client.Left != screen.Left || client.Top != screen.Top || client.Right != screen.Right || client.Bottom != screen.Bottom)
		{
			return false;
		}
		const int Cloaked = 14;
		return DwmGetWindowAttribute(window, Cloaked, out int cloaked, sizeof(int)) != 0 || cloaked == 0;
	}

	[DllImport("user32.dll")]
	public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

	[DllImport("user32.dll")]
	public static extern IntPtr GetKeyboardLayout(uint thread);

	[DllImport("user32.dll")]
	public static extern short GetKeyState(int vk);

	[DllImport("user32.dll")]
	public static extern short GetAsyncKeyState(int vk);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern int GetClassName(IntPtr h, StringBuilder sb, int max);

	[DllImport("user32.dll")]
	public static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern bool GetMonitorInfo(IntPtr mon, ref MONITORINFO mi);

	[DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
	public static extern IntPtr GetWindowLongPtr(IntPtr h, int idx);

	[DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
	public static extern IntPtr SetWindowLongPtr(IntPtr h, int idx, IntPtr v);

	[DllImport("user32.dll", EntryPoint = "SetWindowPos")]
	private static extern bool SetWindowPosRaw(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);

	public static bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags)
	{
		if (!GameGuard.Exclusive)
		{
			return SetWindowPosRaw(h, after, x, y, cx, cy, flags);
		}
		return false;
	}

	[DllImport("user32.dll")]
	public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);

	[DllImport("user32.dll")]
	public static extern bool UnregisterHotKey(IntPtr h, int id);

	[DllImport("user32.dll")]
	public static extern bool AddClipboardFormatListener(IntPtr h);

	[DllImport("user32.dll")]
	public static extern bool RemoveClipboardFormatListener(IntPtr h);

	[DllImport("user32.dll")]
	public static extern bool SetForegroundWindow(IntPtr h);

	[DllImport("user32.dll")]
	public static extern uint SendInput(uint n, INPUT[] inputs, int size);

	[DllImport("user32.dll")]
	public static extern IntPtr GetDC(IntPtr h);

	[DllImport("user32.dll")]
	public static extern int ReleaseDC(IntPtr h, IntPtr dc);

	[DllImport("gdi32.dll")]
	public static extern uint GetPixel(IntPtr dc, int x, int y);

	[DllImport("user32.dll")]
	public static extern bool DestroyIcon(IntPtr h);

	[DllImport("user32.dll")]
	public static extern IntPtr GetShellWindow();

	[DllImport("user32.dll")]
	public static extern IntPtr GetDesktopWindow();

	[DllImport("user32.dll")]
	public static extern bool SetWindowDisplayAffinity(IntPtr h, uint affinity);

	[DllImport("shell32.dll")]
	public static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, IntPtr token, out IntPtr path);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern int GetWindowText(IntPtr h, StringBuilder sb, int max);

	public static string WindowTitle(IntPtr h)
	{
		StringBuilder stringBuilder = new StringBuilder(256);
		GetWindowText(h, stringBuilder, stringBuilder.Capacity);
		return stringBuilder.ToString();
	}

	public static string ClassName(IntPtr h)
	{
		StringBuilder stringBuilder = new StringBuilder(256);
		GetClassName(h, stringBuilder, 256);
		return stringBuilder.ToString();
	}

	public static string DownloadsFolder()
	{
		try
		{
			if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0u, IntPtr.Zero, out var path) == 0)
			{
				string? result = Marshal.PtrToStringUni(path);
				Marshal.FreeCoTaskMem(path);
				return result;
			}
		}
		catch
		{
		}
		return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
	}

	public static void SendKeyUp(ushort vk)
	{
		INPUT[] inputs = new INPUT[1] { Key(vk, up: true) };
		SendInput(1u, inputs, Marshal.SizeOf<INPUT>());
	}

	public static void SendKeys(params ushort[] vks)
	{
		List<INPUT> list = new List<INPUT>();
		foreach (ushort vk in vks)
		{
			list.Add(Key(vk, up: false));
		}
		foreach (ushort item in vks.Reverse())
		{
			list.Add(Key(item, up: true));
		}
		SendInput((uint)list.Count, list.ToArray(), Marshal.SizeOf<INPUT>());
	}

	private static INPUT Key(ushort vk, bool up)
	{
		INPUT result = default(INPUT);
		result.type = 1u;
		result.U = new InputUnion
		{
			ki = new KEYBDINPUT
			{
				wVk = vk,
				dwFlags = (up ? 2u : 0u)
			}
		};
		return result;
	}
}
