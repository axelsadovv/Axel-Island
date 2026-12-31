using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VisualWinda;

public static class SleepTime
{
	private static long _readAt;

	private static int _sec;

	public static bool Away
	{
		get
		{
			int num = Seconds();
			if (num > 0 && !KeepAwake.On && IdleWatcher.IdleSeconds() > (double)Math.Max(60, num - 30))
			{
				MediaService media = Hub.Media;
				if (media == null)
				{
					return true;
				}
				return !media.IsPlaying;
			}
			return false;
		}
	}

	[DllImport("powrprof.dll")]
	private static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr scheme);

	[DllImport("powrprof.dll")]
	private static extern uint PowerReadACValueIndex(IntPtr root, IntPtr scheme, ref Guid sub, ref Guid setting, out uint value);

	[DllImport("powrprof.dll")]
	private static extern uint PowerReadDCValueIndex(IntPtr root, IntPtr scheme, ref Guid sub, ref Guid setting, out uint value);

	[DllImport("kernel32.dll")]
	private static extern IntPtr LocalFree(IntPtr p);

	public static int Seconds()
	{
		if (_readAt != 0L && Environment.TickCount64 - _readAt < 60000)
		{
			return _sec;
		}
		_readAt = Environment.TickCount64;
		try
		{
			if (PowerGetActiveScheme(IntPtr.Zero, out var scheme) != 0)
			{
				return _sec = 0;
			}
			try
			{
				Guid sub = new Guid("238c9fa8-0aad-41ed-83f4-97be242c8f20");
				Guid setting = new Guid("29f6c1db-86da-48c5-9fdb-f2b67b1f44da");
				_sec = (int)((((SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline) ? PowerReadDCValueIndex(IntPtr.Zero, scheme, ref sub, ref setting, out var value) : PowerReadACValueIndex(IntPtr.Zero, scheme, ref sub, ref setting, out value)) == 0 && value < 1000000) ? value : 0);
			}
			finally
			{
				LocalFree(scheme);
			}
		}
		catch
		{
			_sec = 0;
		}
		return _sec;
	}
}
