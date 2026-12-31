using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace VisualWinda;

public static class Installer
{
	private const string Title = "Visual Winda";

	private const string UninstallKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\VisualWinda";

	public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Visual Winda");

	public static string Exe => Path.Combine(Dir, "VisualWinda.exe");

	private static string StartLnk => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Visual Winda.lnk");

	private static string DeskLnk => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Visual Winda.lnk");

	public static bool TryRun(string[] args)
	{
		if (((ReadOnlySpan<string>)args).Contains("--uninstall"))
		{
			Uninstall();
			return true;
		}
		int num = Array.IndexOf(args, "--setupshot");
		if (num >= 0 && num + 2 < args.Length)
		{
			SetupWindow.DryRun = true;
			SetupWindow w = new SetupWindow("", int.Parse(args[num + 1]))
			{
				ShowActivated = false,
				Left = -3000.0,
				WindowStartupLocation = WindowStartupLocation.Manual
			};
			w.Show();
			string path = args[num + 2];
			DispatcherTimer t = new DispatcherTimer
			{
				Interval = TimeSpan.FromSeconds(1.2)
			};
			DispatcherFrame frame = new DispatcherFrame();
			t.Tick += delegate
			{
				t.Stop();
				w.SaveShot(path);
				w.Close();
				frame.Continue = false;
			};
			t.Start();
			Dispatcher.PushFrame(frame);
			return true;
		}
		if (((ReadOnlySpan<string>)args).Contains("--page"))
		{
			return false;
		}
		string text = Environment.ProcessPath ?? "";
		bool flag = Path.GetFileName(text).Contains("Setup", StringComparison.OrdinalIgnoreCase);
		bool flag2 = !File.Exists(Path.Combine(Path.GetDirectoryName(text) ?? "", "VisualWinda.dll"));
		bool flag3 = string.Equals(Path.GetFullPath(text), Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase);
		if (!flag && (!flag2 || flag3))
		{
			return false;
		}
		Install(text);
		return true;
	}

	private static void Install(string self)
	{
		new SetupWindow(self).ShowDialog();
	}

	public static void CopySelf(string self)
	{
		Directory.CreateDirectory(Dir);
		int num = 0;
		while (true)
		{
			try
			{
				File.Copy(self, Exe, overwrite: true);
			}
			catch (IOException) when (num < 10)
			{
				Thread.Sleep(400);
				goto IL_0040;
			}
			break;
			IL_0040:
			num++;
		}
		try
		{
			File.Delete(Exe + ":Zone.Identifier");
		}
		catch (Exception ex2)
		{
			Log.Write("motw: " + ex2.Message);
		}
	}

	public static void Shortcuts(bool desk, bool start)
	{
		if (start)
		{
			Shortcut(StartLnk);
		}
		if (desk)
		{
			Shortcut(DeskLnk);
		}
	}

	public static void Register()
	{
		using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\VisualWinda");
		registryKey.SetValue("DisplayName", "Visual Winda");
		registryKey.SetValue("DisplayIcon", Exe);
		registryKey.SetValue("Publisher", "Visual Winda");
		registryKey.SetValue("DisplayVersion", typeof(App).Assembly.GetName().Version?.ToString(3) ?? "1.0.0");
		registryKey.SetValue("InstallLocation", Dir);
		registryKey.SetValue("UninstallString", "\"" + Exe + "\" --uninstall");
		registryKey.SetValue("NoModify", 1, RegistryValueKind.DWord);
		registryKey.SetValue("NoRepair", 1, RegistryValueKind.DWord);
		registryKey.SetValue("EstimatedSize", (int)(new FileInfo(Exe).Length / 1024), RegistryValueKind.DWord);
	}

	public static void ApplyOptions(bool autostart)
	{
		Settings.Load();
		Settings.Current.Autostart = autostart;
		Settings.Current.TermsV = 1;
		Settings.Save();
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", writable: true);
		if (autostart)
		{
			registryKey?.SetValue("VisualWinda", "\"" + Exe + "\"");
		}
		else
		{
			registryKey?.DeleteValue("VisualWinda", throwOnMissingValue: false);
		}
	}

	private static void Uninstall()
	{
		if (MessageBox.Show(L("Удалить Visual Winda с компьютера?", "Remove Visual Winda from this PC?", "Видалити Visual Winda з комп’ютера?"), "Visual Winda", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
		{
			return;
		}
		try
		{
			KillPlain();
			Autostart.Apply(on: false);
			int[] array = Others();
			if (array.Length != 0 || Elevated.TaskExists)
			{
				Elevated.Remove(array);
				Thread.Sleep(500);
			}
			CursorHider.Restore(force: true);
			if (Others().Length != 0 || Elevated.TaskExists)
			{
				MessageBox.Show(L("Остров ещё работает: для удаления нужно нажать «Да» в окне Windows. Запустите удаление ещё раз.", "The island is still running: please click “Yes” in the Windows prompt. Run the uninstaller again.", "Острів ще працює: для видалення треба натиснути «Так» у вікні Windows. Запустіть видалення ще раз."), "Visual Winda", MessageBoxButton.OK, MessageBoxImage.Exclamation);
				return;
			}
			try
			{
				FolderWidget.ReturnEverything();
				Settings.Load();
				string wallMode = Settings.Current.WallMode;
				if ((!(wallMode == "off") && !(wallMode == "video")) || 1 == 0)
				{
					Wallpapers.Restore();
				}
				if (Settings.Current.TbColor != "windows")
				{
					TaskbarLook.ApplyColor("windows");
				}
				Thread.Sleep(1500);
			}
			catch (Exception ex)
			{
				Log.Write("uninstall restore: " + ex.Message);
			}
			try
			{
				if (Directory.Exists(AiPage.DataDir))
				{
					Directory.Delete(AiPage.DataDir, recursive: true);
				}
			}
			catch (Exception ex2)
			{
				Log.Write("uninstall ai: " + ex2.Message);
			}
			string[] array2 = new string[2] { StartLnk, DeskLnk };
			foreach (string path in array2)
			{
				try
				{
					if (File.Exists(path))
					{
						File.Delete(path);
					}
				}
				catch
				{
				}
			}
			try
			{
				Registry.CurrentUser.DeleteSubKeyTree("Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\VisualWinda", throwOnMissingSubKey: false);
			}
			catch
			{
			}
			ConfigShare.Unregister();
			MessageBox.Show(L("Visual Winda удалена. Заметки и настройки остались на компьютере на случай, если поставите её снова.", "Visual Winda has been removed. Your notes and settings are kept in case you install it again.", "Visual Winda видалено. Нотатки й налаштування залишилися на комп’ютері на випадок, якщо встановите її знову."), "Visual Winda", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			Process.Start(new ProcessStartInfo("cmd.exe", $"/c for /l %i in (1,1,20) do @if exist \"{Dir}\" (ping -n 2 127.0.0.1 >nul & rmdir /s /q \"{Dir}\")")
			{
				CreateNoWindow = true,
				UseShellExecute = false,
				WorkingDirectory = Path.GetTempPath()
			});
		}
		catch (Exception ex3)
		{
			Log.Write(ex3);
		}
	}

	private static string L(string ru, string en, string uk)
	{
		return Loc.Pick(ru, en, uk);
	}

	private static int[] Others()
	{
		return (from p in Process.GetProcessesByName("VisualWinda")
			select p.Id into id
			where id != Environment.ProcessId
			select id).ToArray();
	}

	private static void KillPlain()
	{
		Process[] processesByName = Process.GetProcessesByName("VisualWinda");
		foreach (Process process in processesByName)
		{
			try
			{
				if (process.Id != Environment.ProcessId)
				{
					process.Kill();
					process.WaitForExit(3000);
				}
			}
			catch
			{
			}
		}
	}

	public static void KillOthers()
	{
		KillPlain();
		int[] array = Others();
		if (array.Length != 0)
		{
			try
			{
				using Process process = Process.Start(new ProcessStartInfo("taskkill.exe", "/F " + string.Join(" ", array.Select((int id) => "/PID " + id)))
				{
					UseShellExecute = true,
					Verb = "runas",
					WindowStyle = ProcessWindowStyle.Hidden
				});
				process?.WaitForExit(10000);
				Thread.Sleep(500);
			}
			catch (Exception ex)
			{
				Log.Write("installer kill: " + ex.Message);
			}
		}
		CursorHider.Restore(force: true);
	}

	private static void Shortcut(string lnk)
	{
		try
		{
			dynamic val = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
			dynamic val2 = val.CreateShortcut(lnk);
			val2.TargetPath = Exe;
			val2.WorkingDirectory = Dir;
			val2.Description = "Visual Winda — остров для Windows";
			val2.IconLocation = Exe + ",0";
			val2.Save();
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}
}
