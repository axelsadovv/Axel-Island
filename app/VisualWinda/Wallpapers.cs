using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace VisualWinda;

public static class Wallpapers
{
	private static readonly string[] Exts = new string[4] { ".jpg", ".jpeg", ".png", ".bmp" };

	private static DispatcherTimer _t;

	private static string _themeKey;

	public static bool Blocked;

	private static Task _setting;

	public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VisualWinda", "wallpapers");

	public static void Start()
	{
		if (App.TestMode)
		{
			return;
		}
		_themeKey = ThemeKey();
		_t = new DispatcherTimer
		{
			Interval = TimeSpan.FromMinutes(2L)
		};
		_t.Tick += delegate
		{
			Tick();
		};
		_t.Start();
		Settings.Changed += delegate
		{
			if (Pro.ThemeWallsOn)
			{
				string text = ThemeKey();
				if (!(text == _themeKey))
				{
					_themeKey = text;
					ApplyTheme();
				}
			}
		};
		Tick();
	}

	private static string ThemeKey()
	{
		return Pro.Theme(Settings.Current.Theme) + "|" + Settings.Current.WallStyle + "|" + PaletteId();
	}

	private static string PaletteId()
	{
		if (!string.IsNullOrEmpty(Settings.Current.WallPalette))
		{
			return Pro.Theme(Settings.Current.WallPalette);
		}
		return Pro.Theme(Settings.Current.Theme);
	}

	public static ThemeDef Palette()
	{
		string id = PaletteId();
		return ThemeManager.Themes.FirstOrDefault((ThemeDef x) => x.Id == id) ?? ThemeManager.Themes[0];
	}

	private static void Tick()
	{
		Settings current = Settings.Current;
		if (!(current.WallMode != "own") && !(current.WallEvery == "never"))
		{
			TimeSpan timeSpan = ((current.WallEvery == "hour") ? TimeSpan.FromHours(1) : TimeSpan.FromDays(1));
			if (DateTime.Now - current.WallChanged >= timeSpan)
			{
				Next();
			}
		}
	}

	public static List<string> OwnFiles()
	{
		string wallPath = Settings.Current.WallPath;
		try
		{
			if (string.IsNullOrEmpty(wallPath))
			{
				return new List<string>();
			}
			if (Directory.Exists(wallPath))
			{
				return (from f in Directory.EnumerateFiles(wallPath)
					where ((ReadOnlySpan<string>)Exts).Contains(Path.GetExtension(f).ToLowerInvariant())
					select f).OrderBy<string, string>((string f) => f, StringComparer.OrdinalIgnoreCase).ToList();
			}
			if (File.Exists(wallPath))
			{
				return new List<string> { wallPath };
			}
		}
		catch (Exception ex)
		{
			Log.Write("wall files: " + ex.Message);
		}
		return new List<string>();
	}

	public static void Next()
	{
		Settings current = Settings.Current;
		List<string> list = OwnFiles();
		if (list.Count != 0)
		{
			current.WallIndex = (current.WallIndex + 1) % list.Count;
			if (list.Count > 2 && Settings.Current.WallShuffle)
			{
				current.WallIndex = new Random().Next(list.Count);
			}
			current.WallChanged = DateTime.Now;
			Settings.SaveQuiet();
			Set(list[current.WallIndex]);
		}
	}

	public static void ApplyOwn()
	{
		Settings current = Settings.Current;
		List<string> list = OwnFiles();
		if (list.Count != 0)
		{
			if (current.WallIndex >= list.Count)
			{
				current.WallIndex = 0;
			}
			current.WallChanged = DateTime.Now;
			Settings.SaveQuiet();
			Set(list[current.WallIndex]);
		}
	}

	public static void ApplyTheme()
	{
		if (!Pro.Has)
		{
			return;
		}
		ThemeDef themeDef = Palette();
		(int w, int h) tuple = ScreenPx();
		int item = tuple.w;
		int item2 = tuple.h;
		string path = Path.Combine(Dir, $"v2-{themeDef.Id}-{Settings.Current.WallStyle}-{item}x{item2}.png");
		try
		{
			if (!File.Exists(path))
			{
				Save(WallArt.Render(themeDef, Settings.Current.WallStyle, item, item2), path);
			}
			Set(path);
		}
		catch (Exception ex)
		{
			Log.Write("wall theme: " + ex.Message);
		}
	}

	public static void Save(BitmapSource bmp, string path)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
		pngBitmapEncoder.Frames.Add(BitmapFrame.Create(bmp));
		using FileStream stream = File.Create(path);
		pngBitmapEncoder.Save(stream);
	}

	public static void BackupOnce()
	{
		Settings current = Settings.Current;
		if (current.WallBackupDone)
		{
			return;
		}
		try
		{
			_setting?.Wait(3000);
		}
		catch
		{
		}
		try
		{
			string text = Current();
			string text2 = "";
			Directory.CreateDirectory(Dir);
			if (!string.IsNullOrEmpty(current.WallBackup) && File.Exists(current.WallBackup) && string.Equals(text, current.WallBackup, StringComparison.OrdinalIgnoreCase))
			{
				text2 = current.WallBackup;
			}
			else if (!string.IsNullOrEmpty(text) && File.Exists(text) && !text.StartsWith(Dir, StringComparison.OrdinalIgnoreCase))
			{
				text2 = Path.Combine(Dir, "прежние обои" + Path.GetExtension(text));
				File.Copy(text, text2, overwrite: true);
			}
			else
			{
				string text3 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft\\Windows\\Themes\\TranscodedWallpaper");
				if (File.Exists(text3))
				{
					text2 = Path.Combine(Dir, "прежние обои.jpg");
					File.Copy(text3, text2, overwrite: true);
				}
			}
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Control Panel\\Desktop");
			current.WallBackup = text2;
			current.WallBackupStyle = ((registryKey?.GetValue("WallpaperStyle") as string) ?? "10") + "|" + ((registryKey?.GetValue("TileWallpaper") as string) ?? "0");
			current.WallBackupDone = true;
			Settings.SaveQuiet();
		}
		catch (Exception ex)
		{
			Log.Write("wall backup: " + ex.Message);
		}
	}

	public static void Restore()
	{
		Settings current = Settings.Current;
		if (current.WallBackupDone)
		{
			string[] array = (current.WallBackupStyle ?? "10|0").Split('|');
			Set(current.WallBackup ?? "", array[0], (array.Length > 1) ? array[1] : "0");
			current.WallBackupDone = false;
			Settings.SaveQuiet();
		}
	}

	public static string OtherApp()
	{
		try
		{
			(string, string)[] array = new(string, string)[3]
			{
				("wallpaper64", "Wallpaper Engine"),
				("wallpaper32", "Wallpaper Engine"),
				("Lively", "Lively Wallpaper")
			};
			for (int i = 0; i < array.Length; i++)
			{
				var (processName, result) = array[i];
				if (Process.GetProcessesByName(processName).Length != 0)
				{
					return result;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	public static void CloseOtherApp()
	{
		string[] array = new string[3] { "wallpaper64", "wallpaper32", "Lively" };
		foreach (string processName in array)
		{
			try
			{
				Process[] processesByName = Process.GetProcessesByName(processName);
				for (int j = 0; j < processesByName.Length; j++)
				{
					processesByName[j].Kill();
				}
			}
			catch (Exception ex)
			{
				Log.Write("close wall app: " + ex.Message);
			}
		}
	}

	public static string Current()
	{
		StringBuilder stringBuilder = new StringBuilder(520);
		SystemParametersInfo(115u, stringBuilder.Capacity, stringBuilder, 0u);
		return stringBuilder.ToString();
	}

	public static void Set(string path, string style = "10", string tile = "0")
	{
		if (App.TestMode || Blocked)
		{
			return;
		}
		Task before = _setting;
		_setting = Task.Run(delegate
		{
			try
			{
				before?.Wait(5000);
			}
			catch
			{
			}
			try
			{
				using (RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Control Panel\\Desktop"))
				{
					registryKey.SetValue("WallpaperStyle", style);
					registryKey.SetValue("TileWallpaper", tile);
				}
				bool flag = SystemParametersInfo(20u, 0, new StringBuilder(path), 3u);
				DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(11, 3);
				defaultInterpolatedStringHandler.AppendLiteral("wall set ");
				defaultInterpolatedStringHandler.AppendFormatted(flag ? "ok" : ("fail " + Marshal.GetLastWin32Error()));
				defaultInterpolatedStringHandler.AppendLiteral(": ");
				defaultInterpolatedStringHandler.AppendFormatted(Path.GetFileName(path));
				string text = OtherApp();
				defaultInterpolatedStringHandler.AppendFormatted((text != null) ? (" (поверх — " + text + ")") : "");
				Log.Write(defaultInterpolatedStringHandler.ToStringAndClear());
			}
			catch (Exception ex)
			{
				Log.Write("wall set: " + ex.Message);
			}
		});
	}

	public static (int w, int h) ScreenPx()
	{
		IntPtr dC = GetDC(IntPtr.Zero);
		try
		{
			int deviceCaps = GetDeviceCaps(dC, 118);
			int deviceCaps2 = GetDeviceCaps(dC, 117);
			if (deviceCaps < 800 || deviceCaps2 < 600)
			{
				return (w: 1920, h: 1080);
			}
			return (w: deviceCaps, h: deviceCaps2);
		}
		finally
		{
			ReleaseDC(IntPtr.Zero, dC);
		}
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern bool SystemParametersInfo(uint action, int param, StringBuilder value, uint flags);

	[DllImport("user32.dll")]
	private static extern IntPtr GetDC(IntPtr h);

	[DllImport("user32.dll")]
	private static extern int ReleaseDC(IntPtr h, IntPtr dc);

	[DllImport("gdi32.dll")]
	private static extern int GetDeviceCaps(IntPtr dc, int index);
}
