using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace VisualWinda;

public static class KeyHook
{
	public delegate bool KeyHandler(int vk, bool injected, IntPtr extra);

	private delegate IntPtr Proc(int code, IntPtr w, IntPtr l);

	private struct KBD
	{
		public uint vk;

		public uint scan;

		public uint flags;

		public uint time;

		public IntPtr extra;
	}

	private struct MSG
	{
		public IntPtr hwnd;

		public uint message;

		public IntPtr w;

		public IntPtr l;

		public uint time;

		public int x;

		public int y;
	}

	private sealed class RawMouse : NativeWindow
	{
		private struct RID
		{
			public ushort Page;

			public ushort Usage;

			public uint Flags;

			public IntPtr Target;
		}

		private static readonly IntPtr Buf = Marshal.AllocHGlobal(128);

		private static readonly uint Header = (uint)(8 + 2 * IntPtr.Size);

		[DllImport("user32.dll", SetLastError = true)]
		private static extern bool RegisterRawInputDevices(RID[] d, uint n, uint size);

		[DllImport("user32.dll")]
		private static extern uint GetRawInputData(IntPtr h, uint cmd, IntPtr data, ref uint size, uint header);

		public RawMouse()
		{
			CreateHandle(new CreateParams
			{
				Parent = new IntPtr(-3)
			});
			if (!RegisterRawInputDevices(new RID[1]
			{
				new RID
				{
					Page = 1,
					Usage = 2,
					Flags = 256u,
					Target = base.Handle
				}
			}, 1u, (uint)Marshal.SizeOf<RID>()))
			{
				Log.Write("keyhook: raw mouse " + Marshal.GetLastWin32Error());
			}
		}

		protected override void WndProc(ref Message m)
		{
			if (m.Msg == 255)
			{
				uint size = 128u;
				if (GetRawInputData(m.LParam, 268435459u, Buf, ref size, Header) != uint.MaxValue && Marshal.ReadInt32(Buf) == 0 && ((ushort)Marshal.ReadInt16(Buf, (int)(Header + 4)) & 0x15u) != 0)
				{
					Interlocked.Increment(ref Clicks);
					try
					{
						KeyHook.MouseDown?.Invoke();
					}
					catch
					{
					}
				}
			}
			base.WndProc(ref m);
		}
	}

	public static KeyHandler OnKeyDown;

	public static long Keys;

	public static long Clicks;

	private static Thread _t;

	private static Proc _kb;

	private static Proc _ms;

	private static RawMouse _raw;

	public static event Action MouseDown;

	public static event Action<int> Typed;

	public static event Action Ready;

	[DllImport("user32.dll", SetLastError = true)]
	private static extern IntPtr SetWindowsHookEx(int id, Proc fn, IntPtr mod, uint thread);

	[DllImport("user32.dll")]
	private static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);

	[DllImport("user32.dll")]
	private static extern int GetMessage(out MSG m, IntPtr h, uint min, uint max);

	[DllImport("user32.dll")]
	private static extern bool TranslateMessage(ref MSG m);

	[DllImport("user32.dll")]
	private static extern IntPtr DispatchMessage(ref MSG m);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr GetModuleHandle(string name);

	public static void Start()
	{
		if (_t == null)
		{
			_t = new Thread(Run)
			{
				IsBackground = true,
				Name = "VW key hook",
				Priority = ThreadPriority.AboveNormal
			};
			_t.SetApartmentState(ApartmentState.MTA);
			_t.Start();
		}
	}

	private static void Run()
	{
		try
		{
			KeyHook.Ready?.Invoke();
			_kb = KbProc;
			_ms = MsProc;
			IntPtr moduleHandle = GetModuleHandle(null);
			if (SetWindowsHookEx(13, _kb, moduleHandle, 0u) == IntPtr.Zero)
			{
				Log.Write("keyhook: клавиатура " + Marshal.GetLastWin32Error());
			}
			try
			{
				_raw = new RawMouse();
			}
			catch (Exception ex)
			{
				Log.Write("keyhook: raw mouse " + ex.Message);
			}
			MSG m;
			while (GetMessage(out m, IntPtr.Zero, 0u, 0u) > 0)
			{
				TranslateMessage(ref m);
				DispatchMessage(ref m);
			}
		}
		catch (Exception ex2)
		{
			Log.Write(ex2);
		}
	}

	private static IntPtr KbProc(int code, IntPtr w, IntPtr l)
	{
		if (code >= 0)
		{
			int num = (int)(nint)w;
			if (num == 256 || num == 260)
			{
				KBD kBD = Marshal.PtrToStructure<KBD>(l);
				bool flag = (kBD.flags & 0x10) != 0;
				if (!flag || (App.TestMode && kBD.extra == IntPtr.Zero && kBD.vk != 231))
				{
					Interlocked.Increment(ref Keys);
					try
					{
						KeyHook.Typed?.Invoke((int)kBD.vk);
					}
					catch
					{
					}
				}
				try
				{
					KeyHandler onKeyDown = OnKeyDown;
					if (onKeyDown != null && onKeyDown((int)kBD.vk, flag, kBD.extra))
					{
						return (IntPtr)1;
					}
				}
				catch (Exception ex)
				{
					Log.Write("keyhook: " + ex.Message);
				}
			}
		}
		return CallNextHookEx(IntPtr.Zero, code, w, l);
	}

	private static IntPtr MsProc(int code, IntPtr w, IntPtr l)
	{
		if (code >= 0)
		{
			int num = (int)(nint)w;
			if (num == 513 || num == 516 || num == 519)
			{
				Interlocked.Increment(ref Clicks);
				try
				{
					KeyHook.MouseDown?.Invoke();
				}
				catch
				{
				}
			}
		}
		return CallNextHookEx(IntPtr.Zero, code, w, l);
	}
}
