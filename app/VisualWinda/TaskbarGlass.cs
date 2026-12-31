using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

namespace VisualWinda;

public static class TaskbarGlass
{
	private const string Family = "28017CharlesMilette.TranslucentTB_v826wp6bftszj";

	private const string StoreId = "9PF4KZ2VN4W9";

	private const string Rules = ", \"rules\": { \"window_class\": {}, \"window_title\": {}, \"process_name\": {} }";

	private static string PackageDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages", "28017CharlesMilette.TranslucentTB_v826wp6bftszj");

	private static string ConfigPath => Path.Combine(PackageDir, "RoamingState", "settings.json");

	public static bool Installed => Directory.Exists(PackageDir);

	public static void Uninstall()
	{
		try
		{
			Process[] processesByName = Process.GetProcessesByName("TranslucentTB");
			foreach (Process obj in processesByName)
			{
				obj.Kill();
				obj.WaitForExit(3000);
			}
		}
		catch
		{
		}
		try
		{
			using Process process = Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -Command \"Get-AppxPackage *TranslucentTB* | Remove-AppxPackage\"")
			{
				UseShellExecute = false,
				CreateNoWindow = true
			});
			process.WaitForExit(60000);
			Log.Write("translucenttb removed: " + !Installed);
		}
		catch (Exception ex)
		{
			Log.Write("translucenttb remove: " + ex.Message);
		}
	}

	public static async Task<bool> Install()
	{
		if (Installed)
		{
			return true;
		}
		try
		{
			ProcessStartInfo startInfo = new ProcessStartInfo("winget", "install --id 9PF4KZ2VN4W9 --source msstore --accept-package-agreements --accept-source-agreements --silent")
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			};
			Process p = Process.Start(startInfo);
			try
			{
				p.StandardOutput.ReadToEndAsync();
				p.StandardError.ReadToEndAsync();
				await Task.Run(() => p.WaitForExit(240000));
			}
			finally
			{
				if (p != null)
				{
					((IDisposable)p).Dispose();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ttb install: " + ex.Message);
		}
		return Installed;
	}

	private static string Look(bool enabled, string accent, string color, bool line, double blur = 12.0)
	{
		return $"\"enabled\": {(enabled ? "true" : "false")}, \"accent\": \"{accent}\", \"color\": \"{color}\", \"show_peek\": false, \"show_line\": {(line ? "true" : "false")}, \"blur_radius\": {blur.ToString(CultureInfo.InvariantCulture)}";
	}

	public static void Apply(string mode)
	{
		if (!Installed)
		{
			return;
		}
		try
		{
			string text2;
			string text3;
			string text;
			if (!(mode == "clear"))
			{
				if (mode == "glass")
				{
					text = Look(enabled: true, "acrylic", "#10101020", line: false, 16.0);
					text2 = Look(enabled: true, "acrylic", "#10101030", line: false, 16.0);
					text3 = Look(enabled: true, "acrylic", "#16161A50", line: false, 16.0);
				}
				else
				{
					text = Look(enabled: true, "normal", "#00000000", line: true);
					text2 = Look(enabled: false, "normal", "#00000000", line: true);
					text3 = Look(enabled: false, "normal", "#00000000", line: true);
				}
			}
			else
			{
				text = Look(enabled: true, "clear", "#00000000", line: false);
				text2 = Look(enabled: true, "acrylic", "#10101018", line: false, 14.0);
				text3 = Look(enabled: true, "acrylic", "#16161A40", line: false, 14.0);
			}
			text = text.Replace("\"enabled\": true, ", "");
			string contents = "{\n  \"$schema\": \"https://TranslucentTB.github.io/settings.schema.json\",\n  \"desktop_appearance\": { " + text + " },\n  \"visible_window_appearance\": { " + text2 + ", \"rules\": { \"window_class\": {}, \"window_title\": {}, \"process_name\": {} } },\n  \"maximized_window_appearance\": { " + text3 + ", \"rules\": { \"window_class\": {}, \"window_title\": {}, \"process_name\": {} } },\n  \"start_opened_appearance\": { " + Look(enabled: false, "normal", "#00000000", line: true) + " },\n  \"search_opened_appearance\": { " + Look(enabled: false, "normal", "#00000000", line: true) + " },\n  \"task_view_opened_appearance\": { " + Look(enabled: true, "normal", "#00000000", line: true) + " },\n  \"battery_saver_appearance\": { " + Look(enabled: false, "opaque", "#00000000", line: false) + " },\n  \"ignored_windows\": { \"window_class\": [], \"window_title\": [], \"process_name\": [] },\n  \"disable_saving\": false,\n  \"verbosity\": \"warn\"\n}\n";
			Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
			string text4 = Path.Combine(Path.GetDirectoryName(ConfigPath), "settings.before-visualwinda.json");
			if (File.Exists(ConfigPath) && !File.Exists(text4))
			{
				File.Copy(ConfigPath, text4);
			}
			File.WriteAllText(ConfigPath, contents);
			Restart();
		}
		catch (Exception ex)
		{
			Log.Write("ttb apply: " + ex.Message);
		}
	}

	private static void Restart()
	{
		try
		{
			Process[] processesByName = Process.GetProcessesByName("TranslucentTB");
			foreach (Process obj in processesByName)
			{
				obj.Kill();
				obj.WaitForExit(3000);
			}
		}
		catch
		{
		}
		try
		{
			Process.Start(new ProcessStartInfo("explorer.exe", "shell:AppsFolder\\28017CharlesMilette.TranslucentTB_v826wp6bftszj!TranslucentTB")
			{
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}
}
