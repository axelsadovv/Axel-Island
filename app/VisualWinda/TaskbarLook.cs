using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace VisualWinda;

public static class TaskbarLook
{
	private struct RECT
	{
		public int L;

		public int T;

		public int R;

		public int B;
	}

	private struct APPBARDATA
	{
		public int cbSize;

		public IntPtr hWnd;

		public uint msg;

		public uint edge;

		public RECT rc;

		public IntPtr lParam;
	}

	private struct ColorPref
	{
		public int Start;

		public int Accent;
	}

	private const string Personalize = "Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize";

	private const string Dwm = "Software\\Microsoft\\Windows\\DWM";

	private const string AccentKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Accent";

	private const string Advanced = "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced";

	private static readonly object ColorLock = new object();

	private static readonly (string key, string name)[] Saved = new(string, string)[9]
	{
		("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "SystemUsesLightTheme"),
		("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "ColorPrevalence"),
		("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Accent", "AccentPalette"),
		("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Accent", "AccentColorMenu"),
		("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Accent", "StartColorMenu"),
		("Software\\Microsoft\\Windows\\DWM", "AccentColor"),
		("Software\\Microsoft\\Windows\\DWM", "ColorizationColor"),
		("Software\\Microsoft\\Windows\\DWM", "ColorizationAfterglow"),
		("Control Panel\\Desktop", "AutoColorization")
	};

	public static bool IsWin11 => Environment.OSVersion.Version.Build >= 22000;

	public static bool IconsLeft
	{
		get
		{
			try
			{
				using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced");
				return registryKey?.GetValue("TaskbarAl") is int num && num == 0;
			}
			catch
			{
				return false;
			}
		}
	}

	public static bool AutoHide
	{
		get
		{
			APPBARDATA aPPBARDATA = default(APPBARDATA);
			aPPBARDATA.cbSize = Marshal.SizeOf<APPBARDATA>();
			APPBARDATA data = aPPBARDATA;
			return ((ulong)(nint)SHAppBarMessage(4u, ref data) & 1uL) != 0;
		}
	}

	public static void SetIconsLeft(bool left)
	{
		if (App.TestMode)
		{
			return;
		}
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced");
			registryKey.SetValue("TaskbarAl", (!left) ? 1 : 0, RegistryValueKind.DWord);
			Task.Run(delegate
			{
				Broadcast("TraySettings");
			});
		}
		catch (Exception ex)
		{
			Log.Write("tb align: " + ex.Message);
		}
	}

	[DllImport("shell32.dll")]
	private static extern IntPtr SHAppBarMessage(uint msg, ref APPBARDATA data);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr FindWindow(string cls, string name);

	public static void SetAutoHide(bool on)
	{
		if (App.TestMode)
		{
			return;
		}
		Dictionary<string, (int x, int y)> icons = DesktopIcons.Save();
		Send(FindWindow("Shell_TrayWnd", null));
		int step = 0;
		DispatcherTimer t = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(700L)
		};
		t.Tick += delegate
		{
			step++;
			if (step == 1 && AutoHide != on)
			{
				Send(IntPtr.Zero);
				Log.Write("tb autohide retry");
			}
			if (step == 2)
			{
				DesktopIcons.Restore(icons);
				t.Stop();
			}
		};
		t.Start();
		Log.Write($"tb autohide → {on}, icons saved: {icons.Count}");
		void Send(IntPtr h)
		{
			APPBARDATA aPPBARDATA = default(APPBARDATA);
			aPPBARDATA.cbSize = Marshal.SizeOf<APPBARDATA>();
			aPPBARDATA.hWnd = h;
			aPPBARDATA.lParam = (IntPtr)(on ? 1 : 2);
			APPBARDATA data = aPPBARDATA;
			SHAppBarMessage(10u, ref data);
		}
	}

	public static void ApplyColor(string mode)
	{
		if (App.TestMode)
		{
			return;
		}
		string themeId = Pro.Theme(Settings.Current.Theme);
		Task.Run(delegate
		{
			lock (ColorLock)
			{
				if (mode != "windows")
				{
					BackupOnce();
				}
				ApplyColorNow(mode, themeId);
			}
		});
	}

	private static void ApplyColorNow(string mode, string themeId)
	{
		try
		{
			if (mode == "windows")
			{
				Restore();
				Settings.Current.TbBackup = "";
				Settings.SaveQuiet();
				return;
			}
			using (RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize"))
			{
				registryKey.SetValue("SystemUsesLightTheme", 0, RegistryValueKind.DWord);
				registryKey.SetValue("ColorPrevalence", (mode == "theme") ? 1 : 0, RegistryValueKind.DWord);
			}
			if (mode == "theme")
			{
				SetAccent(ThemeManager.C((ThemeManager.Themes.FirstOrDefault((ThemeDef x) => x.Id == themeId) ?? ThemeManager.Themes[0]).Accent));
				using RegistryKey registryKey2 = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize");
				registryKey2.SetValue("ColorPrevalence", 1, RegistryValueKind.DWord);
			}
			Broadcast("ImmersiveColorSet");
			Log.Write("tb color → " + mode);
		}
		catch (Exception ex)
		{
			Log.Write("tb color: " + ex.Message);
		}
	}

	private static void SetAccent(Color acc)
	{
		byte[] array = new byte[32];
		Color[] array2 = new double[8] { 0.45, 0.3, 0.15, 0.0, -0.25, -0.45, -0.62, -0.75 }.Select(Shade).ToArray();
		for (int i = 0; i < 8; i++)
		{
			array[i * 4] = array2[i].R;
			array[i * 4 + 1] = array2[i].G;
			array[i * 4 + 2] = array2[i].B;
			array[i * 4 + 3] = 0;
		}
		using (RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Accent"))
		{
			registryKey.SetValue("AccentPalette", array, RegistryValueKind.Binary);
			registryKey.SetValue("AccentColorMenu", Abgr(array2[3]), RegistryValueKind.DWord);
			registryKey.SetValue("StartColorMenu", Abgr(array2[5]), RegistryValueKind.DWord);
		}
		using (RegistryKey registryKey2 = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\DWM"))
		{
			registryKey2.SetValue("AccentColor", Abgr(array2[3]), RegistryValueKind.DWord);
			registryKey2.SetValue("ColorizationColor", Argb(array2[3], 196), RegistryValueKind.DWord);
			registryKey2.SetValue("ColorizationAfterglow", Argb(array2[3], 196), RegistryValueKind.DWord);
		}
		using (RegistryKey registryKey3 = Registry.CurrentUser.CreateSubKey("Control Panel\\Desktop"))
		{
			registryKey3.SetValue("AutoColorization", "0");
		}
		Commit(Abgr(array2[5]), Abgr(array2[3]));
		static int Abgr(Color c)
		{
			return -16777216 | (c.B << 16) | (c.G << 8) | c.R;
		}
		static int Argb(Color c, byte a)
		{
			return (a << 24) | (c.R << 16) | (c.G << 8) | c.B;
		}
		Color Shade(double k)
		{
			if (!(k >= 0.0))
			{
				return Color.FromRgb((byte)((double)(int)acc.R * (1.0 + k)), (byte)((double)(int)acc.G * (1.0 + k)), (byte)((double)(int)acc.B * (1.0 + k)));
			}
			return Color.FromRgb((byte)((double)(int)acc.R + (double)(255 - acc.R) * k), (byte)((double)(int)acc.G + (double)(255 - acc.G) * k), (byte)((double)(int)acc.B + (double)(255 - acc.B) * k));
		}
	}

	[DllImport("uxtheme.dll", EntryPoint = "#122")]
	private static extern int SetUserColorPreference(ref ColorPref pref, bool commit);

	private static void Commit(int start, int accent)
	{
		try
		{
			ColorPref colorPref = default(ColorPref);
			colorPref.Start = start;
			colorPref.Accent = accent;
			ColorPref pref = colorPref;
			int num = SetUserColorPreference(ref pref, commit: true);
			if (num != 0)
			{
				Log.Write("tb color commit: " + num);
			}
		}
		catch (Exception ex)
		{
			Log.Write("tb color commit: " + ex.Message);
		}
	}

	private static void BackupOnce()
	{
		Settings current = Settings.Current;
		if (!string.IsNullOrEmpty(current.TbBackup))
		{
			return;
		}
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		(string, string)[] saved = Saved;
		for (int i = 0; i < saved.Length; i++)
		{
			var (text, text2) = saved[i];
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey(text);
			object obj = registryKey?.GetValue(text2);
			string key = text + "|" + text2;
			string value = ((obj is int num) ? ("d:" + num) : ((obj is byte[] inArray) ? ("b:" + Convert.ToBase64String(inArray)) : ((!(obj is string text3)) ? "-" : ("s:" + text3))));
			dictionary[key] = value;
		}
		current.TbBackup = JsonSerializer.Serialize(dictionary);
		Settings.SaveQuiet();
	}

	private static void Restore()
	{
		Settings current = Settings.Current;
		if (string.IsNullOrEmpty(current.TbBackup))
		{
			return;
		}
		Dictionary<string, string> dictionary = JsonSerializer.Deserialize<Dictionary<string, string>>(current.TbBackup);
		foreach (KeyValuePair<string, string> item in dictionary)
		{
			item.Deconstruct(out var key, out var value);
			string text = key;
			string text2 = value;
			string[] array = text.Split('|');
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey(array[0]);
			if (text2 == "-")
			{
				try
				{
					registryKey.DeleteValue(array[1], throwOnMissingValue: false);
				}
				catch
				{
				}
				continue;
			}
			string text3 = text2.Substring(2);
			if (text2.StartsWith("d:"))
			{
				registryKey.SetValue(array[1], int.Parse(text3), RegistryValueKind.DWord);
			}
			else if (text2.StartsWith("b:"))
			{
				registryKey.SetValue(array[1], Convert.FromBase64String(text3), RegistryValueKind.Binary);
			}
			else
			{
				registryKey.SetValue(array[1], text3);
			}
		}
		if (dictionary.TryGetValue("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Accent|AccentColorMenu", out var value2) && value2.StartsWith("d:") && dictionary.TryGetValue("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Accent|StartColorMenu", out var value3) && value3.StartsWith("d:"))
		{
			Commit(int.Parse(value3.Substring(2)), int.Parse(value2.Substring(2)));
		}
		using (RegistryKey registryKey2 = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize"))
		{
			if (dictionary.TryGetValue("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize|ColorPrevalence", out var value4) && value4.StartsWith("d:"))
			{
				registryKey2.SetValue("ColorPrevalence", int.Parse(value4.Substring(2)), RegistryValueKind.DWord);
			}
		}
		Broadcast("ImmersiveColorSet");
		Log.Write("tb color → windows (restored)");
	}

	public static void Start()
	{
		if (App.TestMode)
		{
			return;
		}
		string last = Pro.Theme(Settings.Current.Theme);
		Settings.Changed += delegate
		{
			if (!(Pro.Theme(Settings.Current.Theme) == last))
			{
				last = Pro.Theme(Settings.Current.Theme);
				if (Settings.Current.TbColor == "theme")
				{
					ApplyColor("theme");
				}
			}
		};
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, string l, uint flags, uint timeout, out IntPtr res);

	private static void Broadcast(string what)
	{
		SendMessageTimeout((IntPtr)65535, 26u, IntPtr.Zero, what, 2u, 300u, out var _);
	}
}
