using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Windows.Threading;
using Microsoft.Win32;

namespace VisualWinda;

public static class DayNight
{
	private static DispatcherTimer _t;

	private static bool? _lastDay;

	private static double _warm;

	private static bool _applied;

	public static void Start()
	{
		_t = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(30L)
		};
		_t.Tick += delegate
		{
			Tick();
		};
		_t.Start();
		Tick();
	}

	public static (DateTime rise, DateTime set) Sun()
	{
		WeatherService weather = Hub.Weather;
		DateTime today = DateTime.Today;
		if (weather != null && weather.HasData && weather.Sunrise != default(DateTime) && weather.Sunset != default(DateTime))
		{
			return (rise: today + weather.Sunrise.TimeOfDay, set: today + weather.Sunset.TimeOfDay);
		}
		return (rise: today.AddHours(7.5), set: today.AddHours(18.0));
	}

	private static void Tick()
	{
		Settings current = Settings.Current;
		DateTime now = DateTime.Now;
		(DateTime rise, DateTime set) tuple = Sun();
		DateTime item = tuple.rise;
		DateTime item2 = tuple.set;
		bool flag = now >= item && now < item2;
		if (current.AutoTheme || current.AutoWindowsTheme)
		{
			if (_lastDay != flag)
			{
				_lastDay = flag;
				if (current.AutoTheme && Hub.Island != null && ThemeManager.SavedLight != flag)
				{
					Hub.Island.ToggleLightDark();
				}
				if (current.AutoWindowsTheme)
				{
					WindowsTheme(flag);
				}
			}
		}
		else
		{
			_lastDay = null;
		}
		double num = 0.0;
		if (current.WarmEvening)
		{
			double totalMinutes = (now - item2).TotalMinutes;
			double totalMinutes2 = (item - now).TotalMinutes;
			if (now >= item2)
			{
				num = Math.Clamp(totalMinutes / 40.0, 0.0, 1.0);
			}
			else if (now < item)
			{
				num = Math.Clamp(totalMinutes2 / 40.0, 0.0, 1.0);
			}
		}
		if ((num > 0.0 || _applied) && Math.Abs(num - _warm) > 0.01)
		{
			_warm = num;
			Gamma(num * (double)Math.Clamp(current.WarmLevel, 1, 3) / 3.0);
			_applied = num > 0.0;
		}
	}

	public static void Refresh(bool theme = true)
	{
		if (theme)
		{
			_lastDay = null;
		}
		if (_applied)
		{
			_warm = -1.0;
		}
		Tick();
	}

	public static void WindowsTheme(bool light)
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize");
			int num = (light ? 1 : 0);
			string tbColor = Settings.Current.TbColor;
			bool flag = ((tbColor == "dark" || tbColor == "theme") ? true : false);
			int num2 = ((!flag) ? num : 0);
			if (!(registryKey.GetValue("AppsUseLightTheme") is int num3) || num3 != num || !(registryKey.GetValue("SystemUsesLightTheme") is int num4) || num4 != num2)
			{
				registryKey.SetValue("AppsUseLightTheme", num, RegistryValueKind.DWord);
				registryKey.SetValue("SystemUsesLightTheme", num2, RegistryValueKind.DWord);
				SendMessageTimeout((IntPtr)65535, 26u, IntPtr.Zero, "ImmersiveColorSet", 2u, 1000u, out var _);
			}
		}
		catch (Exception ex)
		{
			Log.Write("wintheme: " + ex.Message);
		}
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, string l, uint flags, uint timeout, out IntPtr res);

	[DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr CreateDC(string driver, string device, string output, IntPtr init);

	[DllImport("gdi32.dll")]
	private static extern bool DeleteDC(IntPtr dc);

	[DllImport("gdi32.dll")]
	private static extern bool SetDeviceGammaRamp(IntPtr dc, ushort[] ramp);

	public static void Gamma(double k)
	{
		k = Math.Clamp(k, 0.0, 1.0);
		double num = 1.0 - 0.12 * k;
		double num2 = 1.0 - 0.34 * k;
		ushort[] array = new ushort[768];
		for (int i = 0; i < 256; i++)
		{
			array[i] = (ushort)(i * 257);
			array[256 + i] = (ushort)Math.Round((double)(i * 257) * num);
			array[512 + i] = (ushort)Math.Round((double)(i * 257) * num2);
		}
		Screen[] allScreens = Screen.AllScreens;
		foreach (Screen screen in allScreens)
		{
			IntPtr intPtr = CreateDC(null, screen.DeviceName, null, IntPtr.Zero);
			if (intPtr == IntPtr.Zero)
			{
				continue;
			}
			try
			{
				if (!SetDeviceGammaRamp(intPtr, array))
				{
					Log.Write("gamma: не принял " + screen.DeviceName);
				}
			}
			finally
			{
				DeleteDC(intPtr);
			}
		}
	}

	public static void Reset()
	{
		if (_applied)
		{
			Gamma(0.0);
		}
		_warm = 0.0;
		_applied = false;
	}
}
