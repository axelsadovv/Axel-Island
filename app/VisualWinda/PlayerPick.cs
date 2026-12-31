using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace VisualWinda;

public static class PlayerPick
{
	public static bool IsBrowser(string id)
	{
		string text = (id ?? "").ToLowerInvariant();
		if (text.Contains("music") || text.Contains("spotify"))
		{
			return false;
		}
		return Regex.IsMatch(text, "chrome|msedge|firefox|308046b0af4a39cb|opera|yandex|brave|vivaldi|browser|chromium|zen");
	}

	public static int Choose(IReadOnlyList<(string Id, bool Playing)> all, string current)
	{
		int num = -1;
		int num2 = -1;
		int num3 = -1;
		for (int i = 0; i < all.Count; i++)
		{
			if (all[i].Playing)
			{
				if (num3 < 0)
				{
					num3 = i;
				}
				if (num2 < 0 && !IsBrowser(all[i].Id))
				{
					num2 = i;
				}
				if (num < 0 && !string.IsNullOrEmpty(current) && all[i].Id == current)
				{
					num = i;
				}
			}
		}
		if (num >= 0 && (!IsBrowser(current) || num2 < 0))
		{
			return num;
		}
		if (num2 < 0)
		{
			return num3;
		}
		return num2;
	}

	public static bool Renamed(string was, string now)
	{
		if (string.IsNullOrEmpty(was) || string.IsNullOrEmpty(now))
		{
			return false;
		}
		string[] array = was.Split('|', 2);
		string[] array2 = now.Split('|', 2);
		if (array.Length < 2 || array2.Length < 2 || array[1] != array2[1] || array[0].Length < 3 || array2[0].Length < 3)
		{
			return false;
		}
		string text = ((array[0].Length < array2[0].Length) ? array[0] : array2[0]);
		string text2 = ((text == array[0]) ? array2[0] : array[0]);
		if (!text2.StartsWith(text + " (") && !text2.StartsWith(text + " ["))
		{
			return text2.EndsWith(") " + text);
		}
		return true;
	}

	public static bool Stale(DateTimeOffset at, DateTimeOffset knownAt, DateTimeOffset stateAt, TimeSpan pos, TimeSpan mine)
	{
		if (stateAt > DateTimeOffset.MinValue && at < stateAt.AddMilliseconds(-400.0))
		{
			return true;
		}
		if (at < knownAt.AddMilliseconds(-400.0))
		{
			return Math.Abs((pos - mine).TotalSeconds) > 1.5;
		}
		return false;
	}
}
