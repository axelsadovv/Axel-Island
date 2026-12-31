using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

namespace VisualWinda;

public static class CursorHider
{
	private static readonly uint[] Ids = new uint[16]
	{
		32512u, 32513u, 32514u, 32515u, 32516u, 32642u, 32643u, 32644u, 32645u, 32646u,
		32648u, 32649u, 32650u, 32651u, 32671u, 32672u
	};

	private const uint SPI_SETCURSORS = 87u;

	private static DispatcherTimer _t;

	private static Native.POINT _last;

	private static DateTime _moved = DateTime.Now;

	private static bool _hidden;

	private static string Marker => Path.Combine(Settings.Dir, "cursor-hidden.flag");

	public static bool Hidden => _hidden;

	[DllImport("user32.dll")]
	private static extern bool SetSystemCursor(IntPtr hcur, uint id);

	[DllImport("user32.dll")]
	private static extern IntPtr CreateCursor(IntPtr hInst, int x, int y, int w, int h, byte[] and, byte[] xor);

	[DllImport("user32.dll")]
	private static extern bool SystemParametersInfo(uint action, uint param, IntPtr pv, uint winIni);

	public static void Start()
	{
		if (File.Exists(Marker))
		{
			Restore(force: true);
		}
		_t = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(150L)
		};
		_t.Tick += delegate
		{
			Tick();
		};
		_t.Start();
		Application.Current.Exit += delegate
		{
			Restore();
		};
		AppDomain.CurrentDomain.ProcessExit += delegate
		{
			Restore();
		};
		AppDomain.CurrentDomain.UnhandledException += delegate
		{
			Restore();
		};
		Application.Current.SessionEnding += delegate
		{
			Restore();
		};
	}

	private static bool AnyButton()
	{
		if ((Native.GetAsyncKeyState(1) & 0x8000) == 0 && (Native.GetAsyncKeyState(2) & 0x8000) == 0)
		{
			return (Native.GetAsyncKeyState(4) & 0x8000) != 0;
		}
		return true;
	}

	private static void Tick()
	{
		int hideCursorSec = Settings.Current.HideCursorSec;
		if (!Native.GetCursorPos(out var p))
		{
			return;
		}
		bool num = p.X != _last.X || p.Y != _last.Y || AnyButton();
		_last = p;
		if (num)
		{
			_moved = DateTime.Now;
			if (_hidden)
			{
				Restore();
			}
		}
		else if (hideCursorSec <= 0)
		{
			if (_hidden)
			{
				Restore();
			}
		}
		else if (!_hidden && (DateTime.Now - _moved).TotalSeconds >= (double)hideCursorSec)
		{
			Hide();
		}
	}

	private static void Hide()
	{
		try
		{
			Directory.CreateDirectory(Settings.Dir);
			File.WriteAllText(Marker, DateTime.Now.ToString("o"));
			byte[] array = new byte[128];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = byte.MaxValue;
			}
			byte[] xor = new byte[128];
			uint[] ids = Ids;
			foreach (uint id in ids)
			{
				IntPtr intPtr = CreateCursor(IntPtr.Zero, 0, 0, 32, 32, array, xor);
				if (intPtr != IntPtr.Zero)
				{
					SetSystemCursor(intPtr, id);
				}
			}
			_hidden = true;
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			Restore(force: true);
		}
	}

	public static void Restore(bool force = false)
	{
		if (!_hidden && !force)
		{
			return;
		}
		_hidden = false;
		try
		{
			SystemParametersInfo(87u, 0u, IntPtr.Zero, 0u);
		}
		catch
		{
		}
		try
		{
			if (File.Exists(Marker))
			{
				File.Delete(Marker);
			}
		}
		catch
		{
		}
	}
}
