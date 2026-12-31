using System;
using System.Runtime.InteropServices;

namespace VisualWinda;

public static class StickyKeys
{
	private struct STICKYKEYS
	{
		public uint cbSize;

		public uint dwFlags;
	}

	private struct FILTERKEYS
	{
		public uint cbSize;

		public uint dwFlags;

		public uint iWaitMSec;

		public uint iDelayMSec;

		public uint iRepeatMSec;

		public uint iBounceMSec;
	}

	private struct TOGGLEKEYS
	{
		public uint cbSize;

		public uint dwFlags;
	}

	private const uint HOTKEYACTIVE = 4u;

	private const uint CONFIRMHOTKEY = 8u;

	private static uint? _sk;

	private static uint? _fk;

	private static uint? _tk;

	public static bool Suppressed => _sk.HasValue;

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool SystemParametersInfo(uint a, uint b, ref STICKYKEYS c, uint d);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool SystemParametersInfo(uint a, uint b, ref FILTERKEYS c, uint d);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool SystemParametersInfo(uint a, uint b, ref TOGGLEKEYS c, uint d);

	public static void Suppress(bool on)
	{
		try
		{
			STICKYKEYS sTICKYKEYS = default(STICKYKEYS);
			sTICKYKEYS.cbSize = (uint)Marshal.SizeOf<STICKYKEYS>();
			STICKYKEYS c = sTICKYKEYS;
			FILTERKEYS fILTERKEYS = default(FILTERKEYS);
			fILTERKEYS.cbSize = (uint)Marshal.SizeOf<FILTERKEYS>();
			FILTERKEYS c2 = fILTERKEYS;
			TOGGLEKEYS tOGGLEKEYS = default(TOGGLEKEYS);
			tOGGLEKEYS.cbSize = (uint)Marshal.SizeOf<TOGGLEKEYS>();
			TOGGLEKEYS c3 = tOGGLEKEYS;
			SystemParametersInfo(58u, c.cbSize, ref c, 0u);
			SystemParametersInfo(50u, c2.cbSize, ref c2, 0u);
			SystemParametersInfo(52u, c3.cbSize, ref c3, 0u);
			if (on)
			{
				if (!_sk.HasValue)
				{
					_sk = c.dwFlags;
					_fk = c2.dwFlags;
					_tk = c3.dwFlags;
					if ((c.dwFlags & 1) == 0)
					{
						c.dwFlags &= 4294967283u;
						SystemParametersInfo(59u, c.cbSize, ref c, 0u);
					}
					if ((c2.dwFlags & 1) == 0)
					{
						c2.dwFlags &= 4294967283u;
						SystemParametersInfo(51u, c2.cbSize, ref c2, 0u);
					}
					if ((c3.dwFlags & 1) == 0)
					{
						c3.dwFlags &= 4294967283u;
						SystemParametersInfo(53u, c3.cbSize, ref c3, 0u);
					}
				}
			}
			else if (_sk.HasValue)
			{
				c.dwFlags = _sk.Value;
				c2.dwFlags = _fk.Value;
				c3.dwFlags = _tk.Value;
				SystemParametersInfo(59u, c.cbSize, ref c, 0u);
				SystemParametersInfo(51u, c2.cbSize, ref c2, 0u);
				SystemParametersInfo(53u, c3.cbSize, ref c3, 0u);
				_sk = (_fk = (_tk = null));
			}
		}
		catch (Exception ex)
		{
			Log.Write("stickykeys: " + ex.Message);
		}
	}

	public static string Flags()
	{
		STICKYKEYS sTICKYKEYS = default(STICKYKEYS);
		sTICKYKEYS.cbSize = (uint)Marshal.SizeOf<STICKYKEYS>();
		STICKYKEYS c = sTICKYKEYS;
		FILTERKEYS fILTERKEYS = default(FILTERKEYS);
		fILTERKEYS.cbSize = (uint)Marshal.SizeOf<FILTERKEYS>();
		FILTERKEYS c2 = fILTERKEYS;
		TOGGLEKEYS tOGGLEKEYS = default(TOGGLEKEYS);
		tOGGLEKEYS.cbSize = (uint)Marshal.SizeOf<TOGGLEKEYS>();
		TOGGLEKEYS c3 = tOGGLEKEYS;
		SystemParametersInfo(58u, c.cbSize, ref c, 0u);
		SystemParametersInfo(50u, c2.cbSize, ref c2, 0u);
		SystemParametersInfo(52u, c3.cbSize, ref c3, 0u);
		return $"{c.dwFlags:X} {c2.dwFlags:X} {c3.dwFlags:X}";
	}
}
