using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Media;

namespace VisualWinda;

public static class BugReport
{
	public static string Build()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("Отчёт Visual Winda");
		stringBuilder.AppendLine("Версия: " + Updater.Full + " · " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
		stringBuilder.AppendLine("Windows: " + Environment.OSVersion.Version?.ToString() + (Environment.Is64BitOperatingSystem ? " x64" : " x86"));
		StringBuilder stringBuilder2;
		StringBuilder.AppendInterpolatedStringHandler handler;
		try
		{
			Screen[] allScreens = Screen.AllScreens;
			foreach (Screen screen in allScreens)
			{
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder3 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(32, 7, stringBuilder2);
				handler.AppendLiteral("Экран: ");
				handler.AppendFormatted(screen.Bounds.Width);
				handler.AppendLiteral("x");
				handler.AppendFormatted(screen.Bounds.Height);
				handler.AppendFormatted(screen.Primary ? " (главный)" : "");
				handler.AppendLiteral(" · рабочая область ");
				handler.AppendFormatted(screen.WorkingArea.Width);
				handler.AppendLiteral("x");
				handler.AppendFormatted(screen.WorkingArea.Height);
				handler.AppendLiteral(" @ ");
				handler.AppendFormatted(screen.Bounds.X);
				handler.AppendLiteral(",");
				handler.AppendFormatted(screen.Bounds.Y);
				stringBuilder3.AppendLine(ref handler);
			}
			if (Hub.Island != null)
			{
				DpiScale dpi = VisualTreeHelper.GetDpi(Hub.Island);
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder4 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(54, 3, stringBuilder2);
				handler.AppendLiteral("Масштаб Windows: ");
				handler.AppendFormatted(Math.Round(dpi.DpiScaleX * 100.0));
				handler.AppendLiteral("% · масштаб острова: ");
				handler.AppendFormatted(Math.Round(Settings.Current.Scale * 100.0));
				handler.AppendLiteral("% (фактически ");
				handler.AppendFormatted(Math.Round(Hub.Island.EffectiveScale * 100.0));
				handler.AppendLiteral("%)");
				stringBuilder4.AppendLine(ref handler);
			}
		}
		catch
		{
		}
		Settings current = Settings.Current;
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder5 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(29, 3, stringBuilder2);
		handler.AppendLiteral("Тема: ");
		handler.AppendFormatted(current.Theme);
		handler.AppendLiteral(" · стиль: ");
		handler.AppendFormatted(current.EdgeStyle ? "у края" : "плавающий");
		handler.AppendLiteral(" · персонаж: ");
		handler.AppendFormatted(current.Character);
		stringBuilder5.AppendLine(ref handler);
		stringBuilder.AppendLine("Отрисовка: " + (IslandWindow.Gpu ? "через видеокарту" : "по-старому (через процессор)"));
		try
		{
			using Process process = Process.GetCurrentProcess();
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder6 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(58, 4, stringBuilder2);
			handler.AppendLiteral("Память: ");
			handler.AppendFormatted(process.WorkingSet64 >> 20);
			handler.AppendLiteral(" МБ, выделено ");
			handler.AppendFormatted(process.PrivateMemorySize64 >> 20);
			handler.AppendLiteral(" МБ, из них данные ");
			handler.AppendFormatted(GC.GetTotalMemory(forceFullCollection: false) >> 20);
			handler.AppendLiteral(" МБ · работает ");
			handler.AppendFormatted((DateTime.Now - process.StartTime).TotalHours, "0.0");
			handler.AppendLiteral(" ч");
			stringBuilder6.AppendLine(ref handler);
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder7 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(106, 5, stringBuilder2);
			handler.AppendLiteral("Включено: обои ");
			handler.AppendFormatted(current.WallMode);
			handler.AppendLiteral(" · стекло ");
			handler.AppendFormatted(current.LiquidGlass ? "да" : "нет");
			handler.AppendLiteral(" · снег ");
			handler.AppendFormatted(current.ScreenSnow ? (current.SnowAmount + "%") : "нет");
			handler.AppendLiteral(" · производительность ");
			handler.AppendFormatted(current.EcoMode);
			handler.AppendLiteral(", сейчас уровень ");
			handler.AppendFormatted(Perf.Level);
			handler.AppendLiteral(" (0 красота, 1 баланс, 2 экономия)");
			stringBuilder7.AppendLine(ref handler);
		}
		catch
		{
		}
		try
		{
			stringBuilder.AppendLine("Автозапуск: " + Clean(Autostart.Describe()));
		}
		catch
		{
		}
		stringBuilder.AppendLine();
		try
		{
			stringBuilder.AppendLine(LagWatch.Report());
		}
		catch
		{
		}
		stringBuilder.AppendLine("Последние записи журнала:");
		try
		{
			string path = Path.Combine(Settings.Dir, "log.txt");
			if (File.Exists(path))
			{
				foreach (string item in (from l in File.ReadAllLines(path)
					where !l.Contains("hook connect")
					select l).TakeLast(60))
				{
					stringBuilder.AppendLine(Clean(item));
				}
			}
			else
			{
				stringBuilder.AppendLine("(ошибок не было)");
			}
		}
		catch (Exception ex)
		{
			stringBuilder.AppendLine("(не прочитать журнал: " + ex.Message + ")");
		}
		return stringBuilder.ToString();
	}

	private static string Clean(string s)
	{
		string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
		if (!string.IsNullOrEmpty(folderPath))
		{
			s = s.Replace(folderPath, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
		}
		if (s.Length <= 400)
		{
			return s;
		}
		return s.Substring(0, 400) + "…";
	}

	public static void Send()
	{
		try
		{
			string text = Build();
			Hub.Clipboard.SetText(text, remember: false);
			File.WriteAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Отчёт Visual Winda.txt"), text, Encoding.UTF8);
			Hub.Island?.ShowActivity("\ue8c8", "#0A84FF", "Отчёт скопирован", "Вставьте его в Telegram автору · файл тоже на рабочем столе", null, 5.0, force: true);
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}
}
