using System;
using System.Globalization;

namespace VisualWinda;

public static class Fmt
{
	public static string Time(TimeSpan t)
	{
		if (t < TimeSpan.Zero)
		{
			t = TimeSpan.Zero;
		}
		if (t.TotalHours >= 1.0)
		{
			return $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}";
		}
		return $"{(int)t.TotalMinutes}:{t.Seconds:00}";
	}

	public static string PillDate(DateTime d)
	{
		CultureInfo culture = Loc.Culture;
		string text = d.ToString("ddd", culture).TrimEnd('.');
		string text2 = d.ToString("d MMM", culture).TrimEnd('.');
		string text3;
		if (text.Length <= 0)
		{
			text3 = text;
		}
		else
		{
			char reference = char.ToUpper(text[0], culture);
			text3 = string.Concat(new ReadOnlySpan<char>(ref reference), text.Substring(1));
		}
		return text3 + ", " + text2;
	}

	public static string Size(long bytes)
	{
		if (bytes < 1024)
		{
			return bytes + " Б";
		}
		if (bytes < 1048576)
		{
			return ((double)bytes / 1024.0).ToString("0") + " КБ";
		}
		if (bytes < 1073741824)
		{
			return ((double)bytes / 1024.0 / 1024.0).ToString("0.0") + " МБ";
		}
		return ((double)bytes / 1024.0 / 1024.0 / 1024.0).ToString("0.00") + " ГБ";
	}
}
