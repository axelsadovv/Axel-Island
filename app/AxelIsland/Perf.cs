using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;

namespace AxelIsland;

public static class Perf
{
	private struct PowerThrottling
	{
		public uint Version;

		public uint Control;

		public uint State;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct DEVMODE
	{
		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string dmDeviceName;

		public short dmSpecVersion;

		public short dmDriverVersion;

		public short dmSize;

		public short dmDriverExtra;

		public int dmFields;

		public int dmPositionX;

		public int dmPositionY;

		public int dmDisplayOrientation;

		public int dmDisplayFixedOutput;

		public short dmColor;

		public short dmDuplex;

		public short dmYResolution;

		public short dmTTOption;

		public short dmCollate;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string dmFormName;

		public short dmLogPixels;

		public int dmBitsPerPel;

		public int dmPelsWidth;

		public int dmPelsHeight;

		public int dmDisplayFlags;

		public int dmDisplayFrequency;

		public int dmICMMethod;

		public int dmICMIntent;

		public int dmMediaType;

		public int dmDitherType;

		public int dmReserved1;

		public int dmReserved2;

		public int dmPanningWidth;

		public int dmPanningHeight;
	}

	private struct MARGINS
	{
		public int L;

		public int R;

		public int T;

		public int B;
	}

	private static uint _throttleMask = 5u;

	private static bool _auto;

	private static int _n;

	private static int _late;

	private static int _badRow;

	private static readonly long _born = Environment.TickCount64;

	public const int DefaultFps = 60;

	public static int Level { get; private set; }

	public static bool Eco => Level >= 2;

	public static bool Lite => Level >= 1;

	public static bool NoShadows => Lite || !Settings.Current.Shadows;

	public static double AnimK
	{
		get
		{
			if (Level < 2)
			{
				return 1.0;
			}
			return 0.6;
		}
	}

	public static bool WeakPc { get; private set; }

	public static bool UserEco => Settings.Current.EcoMode == "on";

	public static bool FullSpeed { get; private set; }

	public static bool AutoLite { get; private set; }

	public static double VsyncMs { get; private set; } = 16.7;


	public static double FrameMs { get; private set; }

	public static event Action LiteChanged;

	public static TimeSpan Slow(TimeSpan t)
	{
		if (Level < 2)
		{
			return t;
		}
		return TimeSpan.FromTicks(t.Ticks * 2);
	}

	[DllImport("kernel32.dll")]
	private static extern IntPtr GetCurrentProcess();

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool SetProcessInformation(IntPtr p, int cls, ref PowerThrottling info, int size);

	public static void SetFullSpeed(bool on)
	{
		if (FullSpeed == on || _throttleMask == 0)
		{
			return;
		}
		FullSpeed = on;
		try
		{
			PowerThrottling powerThrottling = default(PowerThrottling);
			powerThrottling.Version = 1u;
			powerThrottling.Control = (on ? _throttleMask : 0u);
			powerThrottling.State = 0u;
			PowerThrottling info = powerThrottling;
			if (!SetProcessInformation(GetCurrentProcess(), 4, ref info, Marshal.SizeOf<PowerThrottling>()))
			{
				int lastWin32Error = Marshal.GetLastWin32Error();
				_throttleMask = ((_throttleMask == 5) ? 1u : 0u);
				FullSpeed = false;
				Log.Write($"full speed: код {lastWin32Error}, дальше маска {_throttleMask}");
				if (_throttleMask != 0)
				{
					SetFullSpeed(on);
				}
			}
		}
		catch (Exception ex)
		{
			_throttleMask = 0u;
			FullSpeed = false;
			Log.Write(ex);
		}
	}

	[DllImport("kernel32.dll")]
	private static extern bool GetProcessInformation(IntPtr p, int cls, ref PowerThrottling info, int size);

	public static string DebugThrottle()
	{
		PowerThrottling powerThrottling = default(PowerThrottling);
		powerThrottling.Version = 1u;
		PowerThrottling info = powerThrottling;
		if (!GetProcessInformation(GetCurrentProcess(), 4, ref info, Marshal.SizeOf<PowerThrottling>()))
		{
			return "не прочитать";
		}
		return $"полная скорость={FullSpeed} управляем={info.Control} замедлять={info.State}";
	}

	public static void AnimFrame(double ms, bool busy)
	{
		if (!_auto || Level != 0 || ms <= 0.0 || ms > 500.0)
		{
			return;
		}
		if (busy || Environment.TickCount64 - _born < ((!App.TestMode) ? 60000 : 0))
		{
			_n = (_late = (_badRow = 0));
			return;
		}
		_n++;
		if (ms > Math.Max(28.0, VsyncMs * 1.7))
		{
			_late++;
		}
		if (_n >= 120)
		{
			bool num = (double)_late > (double)_n * 0.25;
			_badRow = (num ? (_badRow + 1) : 0);
			if (num)
			{
				Log.Write($"анимация: опоздало {_late} из {_n} кадров");
			}
			_n = (_late = 0);
			if (_badRow >= 2)
			{
				Level = 1;
				AutoLite = true;
				Log.Write("включаю облегчённую графику");
				Perf.LiteChanged?.Invoke();
			}
		}
	}

	public static void RestoreEffects()
	{
		Settings.Current.EcoMode = "off";
		Settings.Save();
		_auto = false;
		if (AutoLite)
		{
			AutoLite = false;
			Level = 0;
			Perf.LiteChanged?.Invoke();
		}
	}

	public static void Init()
	{
		long num = 0L;
		try
		{
			num = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
		}
		catch
		{
		}
		WeakPc = Environment.ProcessorCount <= 4 || (num > 0 && num <= 8589934592L);
		if (!WeakPc && OldCpu())
		{
			WeakPc = true;
		}
		string text = Environment.GetEnvironmentVariable("AXELISLAND_PERF") ?? Settings.Current.EcoMode ?? "auto";
		_auto = text == "auto";
		if (Settings.Current.HighPriority)
		{
			RaisePriority();
		}
		Level = text switch
		{
			"off" => 0, 
			"balance" => 1, 
			"on" => 2, 
			_ => WeakPc ? 2 : 0, 
		};
		int num2 = ((Settings.Current.FpsLimit > 0) ? Settings.Current.FpsLimit : 0);
		if (Eco)
		{
			num2 = ((num2 > 0) ? Math.Min(num2, 30) : 30);
		}
		int num3 = MonitorHz();
		// Without an override WPF animations run at 60 fps even on a faster monitor.
		if (num2 <= 0 || num2 >= num3 - 2)
		{
			num2 = num3;
		}
		int num4 = Math.Max(1, (int)Math.Round((double)num3 / (double)num2));
		FrameMs = ((num4 <= 1) ? 0.0 : (1000.0 * (double)num4 / (double)num3));
		VsyncMs = 1000.0 / (double)num3;
		int num5 = (int)Math.Round((double)num3 / (double)num4);
		try
		{
			Timeline.DesiredFrameRateProperty.OverrideMetadata(typeof(Timeline), new FrameworkPropertyMetadata
			{
				DefaultValue = num5
			});
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private static void RaisePriority()
	{
		try
		{
			using var process = Process.GetCurrentProcess();
			process.PriorityClass = ProcessPriorityClass.AboveNormal;
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private static bool OldCpu()
	{
		try
		{
			using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0");
			return Regex.IsMatch((registryKey?.GetValue("ProcessorNameString") as string) ?? "", "AMD FX|Phenom|Athlon(?!.*(Gold|Silver|3000G|200GE|300GE|PRO 3))|Opteron|Sempron|Turion|\\bA(4|6|8|9|10|12)-\\d|E\\d-\\d{3,4}|Celeron|Pentium(?!.*Gold)|Atom|Core\\(TM\\)2|Core 2|i[357]-[23]\\d{3}[^\\d]|Xeon\\(R\\) CPU +[EWX]\\d{4}\\b|Xeon.*v[12]\\b", RegexOptions.IgnoreCase);
		}
		catch
		{
			return false;
		}
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern bool EnumDisplaySettings(string dev, int mode, ref DEVMODE dm);

	[DllImport("dwmapi.dll")]
	private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS m);

	public static void GpuTransparent(IntPtr hwnd)
	{
		try
		{
			HwndSource hwndSource = HwndSource.FromHwnd(hwnd);
			if (hwndSource?.CompositionTarget != null)
			{
				hwndSource.CompositionTarget.BackgroundColor = Colors.Transparent;
			}
			MARGINS mARGINS = default(MARGINS);
			mARGINS.L = -1;
			mARGINS.R = -1;
			mARGINS.T = -1;
			mARGINS.B = -1;
			MARGINS m = mARGINS;
			DwmExtendFrameIntoClientArea(hwnd, ref m);
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	public static int MonitorHz()
	{
		try
		{
			DEVMODE dEVMODE = default(DEVMODE);
			dEVMODE.dmSize = (short)Marshal.SizeOf<DEVMODE>();
			DEVMODE dm = dEVMODE;
			if (EnumDisplaySettings(null, -1, ref dm) && dm.dmDisplayFrequency > 1)
			{
				return dm.dmDisplayFrequency;
			}
		}
		catch
		{
		}
		return 60;
	}
}
