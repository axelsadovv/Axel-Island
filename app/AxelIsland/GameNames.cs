using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace AxelIsland;

internal static class GameNames
{
	private static readonly string[] NotGameWords = new string[]
	{
		"snipping", "screenclipping", "screensketch", "ножницы", "набросок", "explorer", "проводник", "applicationframehost", "gamebar", "xbox game bar",
		"sharex", "lightshot", "greenshot", "obs", "nvidia", "overlay", "steamwebhelper", "steam", "chrome", "msedge",
		"firefox", "opera", "yandex", "browser", "discord", "telegram", "axelisland", "searchhost", "shellexperiencehost",
		"startmenuexperiencehost", "lockapp", "logonui", "taskmgr", "диспетчер задач", "windows"
	};

	public static bool NotAGame(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return true;
		}
		string i = name.Trim().ToLowerInvariant();
		return NotGameWords.Any((string w) => i == w || i.StartsWith(w + " ") || i.StartsWith(w + ".") || (i.Contains(w) && w.Length >= 6));
	}

	public static string CleanGameName(string n)
	{
		if (string.IsNullOrWhiteSpace(n))
		{
			return null;
		}
		n = n.Trim();
		if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
		{
			string text = n;
			n = text.Substring(0, text.Length - 4);
		}
		n = Regex.Replace(n, "[-_ ]?(Win64|Win32|x64|x86|DX11|DX12|Vulkan|Shipping|_BE|_EAC|EAC)\\b", "", RegexOptions.IgnoreCase);
		n = Regex.Replace(n, "(?<=\\w)Client$", "");
		n = n.Replace("™", "").Replace("®", "").Replace("(TM)", "")
			.Replace("(R)", "");
		if (!n.Contains(' ') && (n.Contains('-') || n.Contains('_')))
		{
			n = n.Replace('-', ' ').Replace('_', ' ');
		}
		n = Regex.Replace(n, "\\s+", " ").Trim(' ', '-', '_', ':');
		if (n.Length >= 2 && n.Length <= 40)
		{
			return n;
		}
		return null;
	}

}
