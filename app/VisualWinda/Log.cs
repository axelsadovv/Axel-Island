using System;
using System.IO;

namespace VisualWinda;

public static class Log
{
	public static void Write(Exception ex)
	{
		Write(ex?.ToString() ?? "null exception");
	}

	public static void Write(string text)
	{
		try
		{
			Directory.CreateDirectory(Settings.Dir);
			string text2 = Path.Combine(Settings.Dir, "log.txt");
			if (File.Exists(text2) && new FileInfo(text2).Length > 524288)
			{
				File.Delete(text2);
			}
			File.AppendAllText(text2, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {text}{Environment.NewLine}");
		}
		catch
		{
		}
	}
}
