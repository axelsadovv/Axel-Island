using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace VisualWinda;

public static class DesktopIcons
{
	private delegate bool EnumProc(IntPtr h, IntPtr l);

	public static bool Hidden
	{
		get
		{
			IntPtr intPtr = ListView();
			if (intPtr != IntPtr.Zero)
			{
				return !IsWindowVisible(intPtr);
			}
			return false;
		}
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string name);

	[DllImport("user32.dll")]
	private static extern bool EnumWindows(EnumProc cb, IntPtr l);

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

	[DllImport("user32.dll")]
	private static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);

	[DllImport("kernel32.dll")]
	private static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);

	[DllImport("kernel32.dll")]
	private static extern IntPtr VirtualAllocEx(IntPtr p, IntPtr addr, IntPtr size, uint type, uint protect);

	[DllImport("kernel32.dll")]
	private static extern bool VirtualFreeEx(IntPtr p, IntPtr addr, IntPtr size, uint type);

	[DllImport("kernel32.dll")]
	private static extern bool ReadProcessMemory(IntPtr p, IntPtr addr, byte[] buf, IntPtr size, out IntPtr read);

	[DllImport("kernel32.dll")]
	private static extern bool WriteProcessMemory(IntPtr p, IntPtr addr, byte[] buf, IntPtr size, out IntPtr written);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(IntPtr h);

	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(IntPtr h);

	[DllImport("user32.dll")]
	private static extern IntPtr GetParent(IntPtr h);

	[DllImport("user32.dll")]
	private static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, IntPtr l, uint flags, uint ms, out IntPtr res);

	public static async Task<bool> SetHidden(bool hide)
	{
		IntPtr intPtr = ListView();
		if (intPtr == IntPtr.Zero)
		{
			return false;
		}
		if (!IsWindowVisible(intPtr) == hide)
		{
			return true;
		}
		IntPtr view = GetParent(intPtr);
		await Task.Run(() => SendMessageTimeout(view, 273u, (IntPtr)29698, IntPtr.Zero, 2u, 2000u, out var _));
		for (int i = 0; i < 20; i++)
		{
			if (Hidden == hide)
			{
				return true;
			}
			await Task.Delay(100);
		}
		Log.Write("desktop icons: Windows did not switch");
		return false;
	}

	private static IntPtr ListView()
	{
		IntPtr lv = IntPtr.Zero;
		EnumWindows(delegate(IntPtr h, IntPtr l)
		{
			IntPtr intPtr = FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null);
			if (intPtr == IntPtr.Zero)
			{
				return true;
			}
			lv = FindWindowEx(intPtr, IntPtr.Zero, "SysListView32", null);
			return lv == IntPtr.Zero;
		}, IntPtr.Zero);
		return lv;
	}

	public static Dictionary<string, (int x, int y)> Save()
	{
		return Read().ToDictionary(((string key, int idx, int x, int y) r) => r.key, ((string key, int idx, int x, int y) r) => (x: r.x, y: r.y));
	}

	private static List<(string key, int idx, int x, int y)> Read()
	{
		List<(string, int, int, int)> list = new List<(string, int, int, int)>();
		HashSet<string> hashSet = new HashSet<string>();
		try
		{
			IntPtr intPtr = ListView();
			if (intPtr == IntPtr.Zero)
			{
				return list;
			}
			GetWindowThreadProcessId(intPtr, out var pid);
			IntPtr intPtr2 = OpenProcess(1080u, inherit: false, pid);
			if (intPtr2 == IntPtr.Zero)
			{
				return list;
			}
			nint num = VirtualAllocEx(intPtr2, IntPtr.Zero, (IntPtr)4096, 12288u, 4u);
			try
			{
				int num2 = (int)(nint)SendMessage(intPtr, 4100u, IntPtr.Zero, IntPtr.Zero);
				byte[] array = new byte[8];
				byte[] array2 = new byte[520];
				for (int i = 0; i < num2 && i < 2000; i++)
				{
					if (SendMessage(intPtr, 4112u, (IntPtr)i, num) != IntPtr.Zero)
					{
						ReadProcessMemory(intPtr2, num, array, (IntPtr)8, out var read);
						byte[] array3 = new byte[96];
						BitConverter.GetBytes(1).CopyTo(array3, 0);
						BitConverter.GetBytes(i).CopyTo(array3, 4);
						BitConverter.GetBytes((long)num + 1024L).CopyTo(array3, 24);
						BitConverter.GetBytes(260).CopyTo(array3, 32);
						WriteProcessMemory(intPtr2, num + 256, array3, (IntPtr)array3.Length, out read);
						int value = (int)(nint)SendMessage(intPtr, 4211u, (IntPtr)i, num + 256);
						Array.Clear(array2);
						ReadProcessMemory(intPtr2, num + 1024, array2, (IntPtr)520, out read);
						string @string = Encoding.Unicode.GetString(array2, 0, Math.Clamp(value, 0, 260) * 2);
						string text = @string;
						int num3 = 1;
						while (!hashSet.Add(text))
						{
							int num4 = ++num3;
							text = @string + "#" + num4;
						}
						list.Add((text, i, BitConverter.ToInt32(array, 0), BitConverter.ToInt32(array, 4)));
					}
				}
			}
			finally
			{
				VirtualFreeEx(intPtr2, num, IntPtr.Zero, 32768u);
				CloseHandle(intPtr2);
			}
		}
		catch (Exception ex)
		{
			Log.Write("icons save: " + ex.Message);
		}
		return list;
	}

	public static void Restore(Dictionary<string, (int x, int y)> saved)
	{
		if (saved == null || saved.Count == 0)
		{
			return;
		}
		try
		{
			IntPtr intPtr = ListView();
			if (intPtr == IntPtr.Zero)
			{
				return;
			}
			int num = 0;
			foreach (var (key, num2, num3, num4) in Read())
			{
				if (saved.TryGetValue(key, out (int, int) value) && (value.Item1 != num3 || value.Item2 != num4))
				{
					SendMessage(intPtr, 4111u, (IntPtr)num2, (IntPtr)((value.Item2 << 16) | (value.Item1 & 0xFFFF)));
					num++;
				}
			}
			if (num > 0)
			{
				Log.Write("icons restored: " + num);
			}
		}
		catch (Exception ex)
		{
			Log.Write("icons restore: " + ex.Message);
		}
	}
}
