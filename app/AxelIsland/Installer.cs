using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace AxelIsland;

public static class Installer
{
	private const string Title = "Axel Island";

	private const string UninstallKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\AxelIsland";

	public static string DefaultDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "AxelIsland");

	public static string RegisteredDirectory
	{
		get
		{
			using RegistryKey key = Registry.CurrentUser.OpenSubKey(UninstallKey);
			return key?.GetValue("InstallLocation") as string;
		}
	}

	public static string Executable(string directory) => Path.Combine(directory, "AxelIsland.exe");

	public static string ValidateDirectory(string directory, string source)
	{
		directory = Environment.ExpandEnvironmentVariables(directory.Trim());
		if (!Path.IsPathFullyQualified(directory))
		{
			throw new ArgumentException(Loc.T("Укажите полный путь к папке установки."));
		}
		directory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
		string target = Executable(directory);
		if (SamePath(target, source))
		{
			throw new IOException(Loc.T("Выберите папку, отличную от папки этого установщика."));
		}
		if (File.Exists(target) && FileVersionInfo.GetVersionInfo(target).ProductName != Title)
		{
			throw new IOException(Loc.T("В выбранной папке уже есть другой файл AxelIsland.exe."));
		}
		Directory.CreateDirectory(directory);
		using (File.Create(Path.Combine(directory, Path.GetRandomFileName()), 1, FileOptions.DeleteOnClose))
		{
		}
		return directory;
	}

	private static bool SamePath(string first, string second) =>
		string.Equals(Path.GetFullPath(first), Path.GetFullPath(second), StringComparison.OrdinalIgnoreCase);

	private static string StartLnk => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Axel Island.lnk");

	private static string DeskLnk => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Axel Island.lnk");

	public static bool TryRun(string[] args)
	{
		if (((ReadOnlySpan<string>)args).Contains("--uninstall"))
		{
			Loc.Init();
			Uninstall();
			return true;
		}
		int num = Array.IndexOf(args, "--setupshot");
		if (num >= 0 && num + 2 < args.Length)
		{
			SetupWindow.DryRun = true;
			int language = Array.IndexOf(args, "--lang");
			if (language >= 0 && language + 1 < args.Length)
			{
				Settings.Current.Language = args[language + 1];
			}
			Loc.Init();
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
		string source = Environment.ProcessPath;
		if (!Path.GetFileName(source).StartsWith("AxelIsland-Setup-", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		Loc.Init();
		new SetupWindow(source).ShowDialog();
		return true;
	}

	public static void CopySelf(string source, string directory)
	{
		string destination = Executable(directory);
		string temporary = Path.Combine(directory, Path.GetRandomFileName());
		try
		{
			File.Copy(source, temporary);
			for (int attempt = 0; ; attempt++)
			{
				try
				{
					File.Move(temporary, destination, overwrite: true);
					break;
				}
				catch (IOException) when (attempt < 10)
				{
					Thread.Sleep(400);
				}
			}
		}
		finally
		{
			File.Delete(temporary);
		}
	}

	public static void Shortcuts(string directory, bool desk, bool start)
	{
		SetShortcut(StartLnk, directory, start);
		SetShortcut(DeskLnk, directory, desk);
	}

	public static void Register(string directory)
	{
		string exe = Executable(directory);
		using RegistryKey key = Registry.CurrentUser.CreateSubKey(UninstallKey);
		key.SetValue("DisplayName", Title);
		key.SetValue("DisplayIcon", exe);
		key.SetValue("Publisher", Title);
		key.SetValue("DisplayVersion", typeof(App).Assembly.GetName().Version.ToString(3));
		key.SetValue("InstallLocation", directory);
		key.SetValue("UninstallString", "\"" + exe + "\" --uninstall");
		key.SetValue("NoModify", 1, RegistryValueKind.DWord);
		key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
		key.SetValue("EstimatedSize", (int)(new FileInfo(exe).Length / 1024), RegistryValueKind.DWord);
	}

	public static void ApplyOptions(string directory, bool autostart)
	{
		Settings.Load();
		Settings.Current.Autostart = autostart;
		Settings.Current.AutostartVersion = 1;
		Settings.Save();
		Autostart.Apply(autostart, byUser: true, executable: Executable(directory));
	}

	private static void Uninstall()
	{
		string installedDirectory = RegisteredDirectory;
		string executable = Environment.ProcessPath;
		if (string.IsNullOrWhiteSpace(installedDirectory) || !SamePath(Executable(installedDirectory), executable))
		{
			MessageBox.Show(Loc.T("Запустите удаление Axel Island через список установленных приложений Windows."), Title);
			return;
		}
		if (MessageBox.Show(L("Удалить Axel Island с компьютера?", "Remove Axel Island from this PC?", "Видалити Axel Island з комп’ютера?"), "Axel Island", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
		{
			return;
		}
		try
		{
			CloseRunning(executable);
			int[] array = RunningInstances(executable).Select(process => process.Id).ToArray();
			if (array.Length != 0 || Elevated.TaskExists)
			{
				Elevated.Remove(array);
				Thread.Sleep(500);
			}
			CursorHider.Restore(force: true);
			if (RunningInstances(executable).Any() || Elevated.TaskExists)
			{
				MessageBox.Show(L("Остров ещё работает: для удаления нужно нажать «Да» в окне Windows. Запустите удаление ещё раз.", "The island is still running: please click “Yes” in the Windows prompt. Run the uninstaller again.", "Острів ще працює: для видалення треба натиснути «Так» у вікні Windows. Запустіть видалення ще раз."), "Axel Island", MessageBoxButton.OK, MessageBoxImage.Exclamation);
				return;
			}
			Autostart.Apply(on: false);
			try
			{
				FolderWidget.ReturnEverything();
				Settings.Load();
				string wallMode = Settings.Current.WallMode;
				if (wallMode is not ("off" or "video"))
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
			File.Delete(StartLnk);
			File.Delete(DeskLnk);
			ConfigShare.Unregister();
			if (MessageBox.Show(Loc.T("Удалить также профиль Axel Island, включая заметки и настройки?"), Title,
				MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
			{
				if (Directory.Exists(Settings.Dir))
				{
					Directory.Delete(Settings.Dir, recursive: true);
				}
			}
			ScheduleRemoval(executable);
			Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, throwOnMissingSubKey: false);
		}
		catch (Exception ex3)
		{
			Log.Write(ex3);
			MessageBox.Show(Loc.T("Ошибка удаления Axel Island.") + "\n" + ex3.Message, Title,
				MessageBoxButton.OK, MessageBoxImage.Warning);
		}
	}

	private static string L(string ru, string en, string uk)
	{
		return Loc.Pick(ru, en, uk);
	}

	private static Process[] RunningInstances(string executable)
	{
		using Process current = Process.GetCurrentProcess();
		return Process.GetProcessesByName("AxelIsland").Where(process =>
		{
			try
			{
				if (process.Id != current.Id && process.SessionId == current.SessionId &&
					string.Equals(StartGuard.PathOf(process.Id), executable, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
			catch (System.ComponentModel.Win32Exception)
			{
			}
			catch (InvalidOperationException)
			{
			}
			process.Dispose();
			return false;
		}).ToArray();
	}

	private static void CloseRunning(string executable)
	{
		foreach (Process process in RunningInstances(executable))
		{
			using (process)
			{
				if (process.CloseMainWindow() && process.WaitForExit(3000))
				{
					continue;
				}
				process.Kill();
				process.WaitForExit(3000);
			}
		}
	}

	public static void PrepareInstall(string directory, bool fps)
	{
		string previous = RegisteredDirectory;
		if (!string.IsNullOrEmpty(previous))
		{
			CloseRunning(Executable(previous));
		}
		if (Elevated.TaskExists && (!fps || string.IsNullOrEmpty(previous) || !SamePath(previous, directory)))
		{
			Elevated.Remove();
			if (Elevated.TaskExists)
			{
				throw new IOException(Loc.T("Не удалось обновить задачу запуска с правами администратора."));
			}
		}
	}

	public static void RemovePreviousExecutable(string previous, string directory)
	{
		if (!string.IsNullOrEmpty(previous) && !SamePath(previous, directory))
		{
			string executable = Executable(previous);
			if (File.Exists(executable) && FileVersionInfo.GetVersionInfo(executable).ProductName == Title)
			{
				File.Delete(executable);
			}
		}
	}

	private static void SetShortcut(string link, string directory, bool enabled)
	{
		if (!enabled)
		{
			File.Delete(link);
			return;
		}
		dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
		dynamic shortcut = shell.CreateShortcut(link);
		shortcut.TargetPath = Executable(directory);
		shortcut.WorkingDirectory = directory;
		shortcut.Description = Title;
		shortcut.IconLocation = Executable(directory) + ",0";
		shortcut.Save();
	}

	private static void ScheduleRemoval(string executable)
	{
		string literalPath = "'" + executable.Replace("'", "''") + "'";
		string command = $"Wait-Process -Id {Environment.ProcessId} -ErrorAction SilentlyContinue; Remove-Item -LiteralPath {literalPath} -Force";
		string encoded = Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(command));
		using Process cleanup = Process.Start(new ProcessStartInfo(
			Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"),
			"-NoProfile -NonInteractive -EncodedCommand " + encoded)
		{
			CreateNoWindow = true,
			UseShellExecute = false,
			WorkingDirectory = Path.GetTempPath()
		});
	}
}
