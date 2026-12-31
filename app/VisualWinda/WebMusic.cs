using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using NAudio.CoreAudioApi;

namespace VisualWinda;

public static class WebMusic
{
	public sealed record Found(string Title, string Artist, string Source, string Process);

	private static readonly Dictionary<string, string> Browsers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["browser"] = "Яндекс Браузер",
		["chrome"] = "Chrome",
		["msedge"] = "Edge",
		["opera"] = "Opera",
		["firefox"] = "Firefox",
		["vivaldi"] = "Vivaldi",
		["brave"] = "Brave",
		["vk"] = "VK"
	};

	private static readonly (string re, string name)[] Sites = new(string, string)[8]
	{
		("Яндекс[\\s.]*Музык[аи]|Yandex[\\s.]*Music", "Яндекс Музыка"),
		("VK\\s*Музыка|VK\\s*Music|ВКонтакте|\\bVK\\b", "VK Музыка"),
		("SoundCloud", "SoundCloud"),
		("Звук|Zvuk", "Звук"),
		("YouTube\\s*Music", "YouTube Music"),
		("Spotify", "Spotify"),
		("Deezer", "Deezer"),
		("YouTube", "YouTube")
	};

	public static Found Scan()
	{
		try
		{
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			using (MMDeviceEnumerator mMDeviceEnumerator = new MMDeviceEnumerator())
			{
				SessionCollection sessions = mMDeviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia).AudioSessionManager.Sessions;
				for (int i = 0; i < sessions.Count; i++)
				{
					AudioSessionControl audioSessionControl = sessions[i];
					try
					{
						if (audioSessionControl.IsSystemSoundsSession || audioSessionControl.AudioMeterInformation.MasterPeakValue < 0.003f)
						{
							continue;
						}
						int getProcessID = (int)audioSessionControl.GetProcessID;
						if (getProcessID != 0)
						{
							string processName = Process.GetProcessById(getProcessID).ProcessName;
							if (Browsers.ContainsKey(processName))
							{
								hashSet.Add(processName);
							}
						}
					}
					catch
					{
					}
				}
			}
			foreach (string item in hashSet)
			{
				Process[] processesByName = Process.GetProcessesByName(item);
				foreach (Process process in processesByName)
				{
					string mainWindowTitle;
					try
					{
						mainWindowTitle = process.MainWindowTitle;
					}
					catch
					{
						continue;
					}
					if (!string.IsNullOrWhiteSpace(mainWindowTitle))
					{
						Found found = Parse(mainWindowTitle, Browsers[item]);
						if (found != null)
						{
							return found with
							{
								Process = item
							};
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("webmusic: " + ex.Message);
		}
		return null;
	}

	public static Found Parse(string title, string browser)
	{
		string input = title.Trim();
		input = Regex.Replace(input, "\\s*[-—–|]\\s*(Яндекс Браузер|Yandex Browser|Яндекс|Google Chrome|Microsoft\u200b?\\s*Edge|Opera|Mozilla Firefox|Vivaldi|Brave)\\s*$", "", RegexOptions.IgnoreCase);
		input = Regex.Replace(input, "\\s+и ещё \\d+ (страниц[аы]?|вкладк[аи]?).*$", "", RegexOptions.IgnoreCase);
		input = Regex.Replace(input, "\\s+and \\d+ more pages?.*$", "", RegexOptions.IgnoreCase);
		string source = browser;
		(string, string)[] sites = Sites;
		for (int i = 0; i < sites.Length; i++)
		{
			(string, string) tuple = sites[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			Match match = Regex.Match(input, "\\s*[-—–|·]\\s*(" + item + ")\\s*$", RegexOptions.IgnoreCase);
			if (match.Success)
			{
				source = item2;
				input = input.Substring(0, match.Index);
				break;
			}
			if (Regex.IsMatch(input, "^(" + item + ")$", RegexOptions.IgnoreCase))
			{
				return null;
			}
		}
		input = Regex.Replace(input, "^\\(\\d+\\)\\s*", "").Trim();
		if (input.Length < 2 || input.Equals("Новая вкладка", StringComparison.OrdinalIgnoreCase) || input.Equals("New Tab", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		string title2 = input;
		string artist = "";
		string[] array = Regex.Split(input, "\\s+[—–-]\\s+");
		if (array.Length >= 2)
		{
			title2 = array[0].Trim();
			artist = string.Join(", ", array.Skip(1)).Trim();
		}
		return new Found(title2, artist, source, null);
	}

	[DllImport("user32.dll")]
	private static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);

	private static void Key(byte vk)
	{
		keybd_event(vk, 0, 1u, UIntPtr.Zero);
		keybd_event(vk, 0, 3u, UIntPtr.Zero);
	}

	public static void PlayPause()
	{
		Key(179);
	}

	public static void Next()
	{
		Key(176);
	}

	public static void Previous()
	{
		Key(177);
	}
}
