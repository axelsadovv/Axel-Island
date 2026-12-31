using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;

namespace VisualWinda;

public static class ScreenTime
{
	private sealed class Data
	{
		public Dictionary<string, Dictionary<string, int>> Days { get; set; } = new Dictionary<string, Dictionary<string, int>>();


		public Dictionary<string, string> Paths { get; set; } = new Dictionary<string, string>();


		public Dictionary<string, string> Names { get; set; } = new Dictionary<string, string>();

	}

	public sealed record Usage(string Key, string Name, string Path, TimeSpan Time);

	private const int Step = 5;

	private static Data _d = new Data();

	private static DispatcherTimer _t;

	private static DateTime _last = DateTime.Now;

	private static DateTime _saved = DateTime.Now;

	private static int _cachedPid;

	private static string _cachedKey;

	private static readonly HashSet<string> Players = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"chrome", "msedge", "firefox", "opera", "opera_gx", "browser", "yandex", "brave", "vivaldi", "arc",
		"chromium", "zen", "floorp", "vlc", "mpc-hc", "mpc-hc64", "mpc-be", "mpc-be64", "potplayermini", "potplayermini64",
		"mpv", "kmplayer", "wmplayer", "Video.UI", "Microsoft.Media.Player"
	};

	private static string FilePath => Path.Combine(Settings.Dir, "screentime.json");

	public static event Action Changed;

	private static string Key(DateTime d)
	{
		return d.ToString("yyyy-MM-dd");
	}

	public static void Start()
	{
		if (_t != null)
		{
			return;
		}
		try
		{
			_d = SafeFile.Load<Data>(FilePath) ?? new Data();
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			_d = new Data();
		}
		Data d = _d;
		if (d.Days == null)
		{
			Dictionary<string, Dictionary<string, int>> dictionary2 = (d.Days = new Dictionary<string, Dictionary<string, int>>());
		}
		d = _d;
		if (d.Paths == null)
		{
			Dictionary<string, string> dictionary4 = (d.Paths = new Dictionary<string, string>());
		}
		d = _d;
		if (d.Names == null)
		{
			Dictionary<string, string> dictionary4 = (d.Names = new Dictionary<string, string>());
		}
		foreach (string item in _d.Names.Keys.ToList())
		{
			if (_d.Names[item] == item)
			{
				_d.Names[item] = NiceName(item, _d.Paths.GetValueOrDefault(item));
			}
		}
		_t = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(5L)
		};
		_t.Tick += delegate
		{
			Tick();
		};
		_t.Start();
		try
		{
			Application.Current.SessionEnding += delegate
			{
				Save();
			};
		}
		catch
		{
		}
	}

	public static void Save()
	{
		if (App.TestMode)
		{
			return;
		}
		try
		{
			string cut = Key(DateTime.Today.AddDays(-31.0));
			foreach (string item in _d.Days.Keys.Where((string k) => string.CompareOrdinal(k, cut) < 0).ToList())
			{
				_d.Days.Remove(item);
			}
			Directory.CreateDirectory(Settings.Dir);
			SafeFile.Write(FilePath, JsonSerializer.Serialize(_d));
			_saved = DateTime.Now;
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private static void Tick()
	{
		DateTime now = DateTime.Now;
		double totalSeconds = (now - _last).TotalSeconds;
		_last = now;
		if (!Settings.Current.ScreenTime || totalSeconds > 20.0)
		{
			return;
		}
		int num = (int)Math.Round(Math.Clamp(totalSeconds, 1.0, 15.0));
		try
		{
			double num2 = IdleWatcher.IdleSeconds();
			IntPtr foregroundWindow = Native.GetForegroundWindow();
			if (foregroundWindow == IntPtr.Zero)
			{
				return;
			}
			Native.GetWindowThreadProcessId(foregroundWindow, out var pid);
			int num3 = (int)pid;
			string text;
			if (num3 == _cachedPid && _cachedKey != null)
			{
				text = _cachedKey;
			}
			else
			{
				text = null;
				try
				{
					using Process process = Process.GetProcessById(num3);
					text = process.ProcessName;
					if (!_d.Paths.ContainsKey(text))
					{
						try
						{
							string value = process.MainModule?.FileName;
							if (!string.IsNullOrEmpty(value))
							{
								_d.Paths[text] = value;
							}
						}
						catch
						{
						}
					}
					if (!_d.Names.ContainsKey(text))
					{
						_d.Names[text] = NiceName(text, _d.Paths.GetValueOrDefault(text));
					}
				}
				catch
				{
				}
				_cachedPid = num3;
				_cachedKey = text;
			}
			if (string.IsNullOrEmpty(text) || text.Equals("Idle", StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			if (num2 > 180.0)
			{
				IslandWindow island = Hub.Island;
				bool num4 = (island != null && island.FullscreenNow) || (Hub.Island?.InGame ?? false);
				MediaService media = Hub.Media;
				bool flag = media != null && media.IsPlaying && Players.Contains(text) && num2 < 10800.0;
				if (!num4 && !flag)
				{
					return;
				}
			}
			if (text.Equals("LockApp", StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			if (text.Equals("ApplicationFrameHost", StringComparison.OrdinalIgnoreCase))
			{
				string text2 = Native.WindowTitle(foregroundWindow);
				if (string.IsNullOrWhiteSpace(text2))
				{
					return;
				}
				int num5 = text2.LastIndexOf(" - ", StringComparison.Ordinal);
				text = "uwp:" + ((num5 > 0) ? text2.Substring(num5 + 3) : text2).Trim();
				if (!_d.Names.ContainsKey(text))
				{
					_d.Names[text] = text.Substring(4);
				}
			}
			string key = Key(now);
			if (!_d.Days.TryGetValue(key, out var value2))
			{
				value2 = (_d.Days[key] = new Dictionary<string, int>());
			}
			value2[text] = value2.GetValueOrDefault(text) + num;
			if ((now - _saved).TotalSeconds > 60.0)
			{
				Save();
			}
			ScreenTime.Changed?.Invoke();
		}
		catch
		{
		}
	}

	private static string NiceName(string proc, string path)
	{
		string text;
		switch (proc.ToLowerInvariant())
		{
		case "explorer":
			text = "Проводник";
			break;
		case "msedge":
			text = "Microsoft Edge";
			break;
		case "chrome":
			text = "Google Chrome";
			break;
		case "firefox":
			text = "Firefox";
			break;
		case "browser":
			text = "Яндекс Браузер";
			break;
		case "opera_gx":
		case "opera":
			text = "Opera";
			break;
		case "telegram":
			text = "Telegram";
			break;
		case "ayugram":
			text = "Telegram";
			break;
		case "discord":
		case "vesktop":
			text = "Discord";
			break;
		case "steam":
		case "steamwebhelper":
			text = "Steam";
			break;
		case "code":
			text = "VS Code";
			break;
		case "windowsterminal":
			text = "Терминал";
			break;
		case "visualwinda":
			text = "Visual Winda";
			break;
		case "searchapp":
		case "searchhost":
			text = "Поиск Windows";
			break;
		case "shellhost":
		case "startmenuexperiencehost":
		case "shellexperiencehost":
			text = "Меню Пуск";
			break;
		case "systemsettings":
			text = "Параметры Windows";
			break;
		default:
			text = null;
			break;
		}
		string text2 = text;
		if (text2 != null)
		{
			return text2;
		}
		try
		{
			if (!string.IsNullOrEmpty(path))
			{
				string fileDescription = FileVersionInfo.GetVersionInfo(path).FileDescription;
				if (!string.IsNullOrWhiteSpace(fileDescription) && fileDescription.Length <= 40)
				{
					return fileDescription.Trim();
				}
			}
		}
		catch
		{
		}
		return proc;
	}

	public static void DebugFill()
	{
		Dictionary<string, int> value = new Dictionary<string, int>
		{
			["chrome"] = 9600,
			["cs2"] = 6900,
			["Telegram"] = 4200,
			["Code"] = 2880,
			["steam"] = 1320,
			["explorer"] = 720
		};
		_d.Days[Key(DateTime.Today)] = value;
		int[] array = new int[6] { 312, 254, 401, 188, 466, 359 };
		for (int i = 1; i <= 6; i++)
		{
			int num = array[i - 1] * 60;
			_d.Days[Key(DateTime.Today.AddDays(-i))] = new Dictionary<string, int>
			{
				["chrome"] = num * 45 / 100,
				["cs2"] = ((i % 2 == 0) ? (num * 30 / 100) : (num * 8 / 100)),
				["Telegram"] = num * 15 / 100,
				["Code"] = num * 10 / 100
			};
		}
		_d.Names["chrome"] = "Google Chrome";
		_d.Names["cs2"] = "Counter-Strike 2";
		_d.Names["Telegram"] = "Telegram";
		_d.Names["Code"] = "VS Code";
		_d.Names["steam"] = "Steam";
		_d.Names["explorer"] = "Проводник";
		_d.Paths["chrome"] = "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe";
		_d.Paths["cs2"] = "C:\\Program Files (x86)\\Steam\\steamapps\\common\\Counter-Strike Global Offensive\\game\\bin\\win64\\cs2.exe";
		_d.Paths["Telegram"] = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Telegram Desktop", "Telegram.exe");
		_d.Paths["Code"] = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Microsoft VS Code", "Code.exe");
		_d.Paths["steam"] = "C:\\Program Files (x86)\\Steam\\steam.exe";
		_d.Paths["explorer"] = "C:\\Windows\\explorer.exe";
		_t?.Stop();
	}

	public static List<Usage> Day(DateTime day)
	{
		if (!_d.Days.TryGetValue(Key(day), out var value))
		{
			return new List<Usage>();
		}
		return (from u in (from kv in value
				group kv by _d.Names.GetValueOrDefault(kv.Key) ?? kv.Key).Select(delegate(IGrouping<string, KeyValuePair<string, int>> g)
			{
				string key = g.OrderByDescending((KeyValuePair<string, int> kv) => kv.Value).First().Key;
				return new Usage(key, g.Key, _d.Paths.GetValueOrDefault(key), TimeSpan.FromSeconds(g.Sum((KeyValuePair<string, int> kv) => kv.Value)));
			})
			orderby u.Time descending
			select u).ToList();
	}

	public static TimeSpan Total(DateTime day)
	{
		if (!_d.Days.TryGetValue(Key(day), out var value))
		{
			return TimeSpan.Zero;
		}
		return TimeSpan.FromSeconds(value.Values.Sum());
	}

	public static string Fmt(TimeSpan t)
	{
		int num = (int)t.TotalHours;
		int minutes = t.Minutes;
		if (num > 0)
		{
			if (minutes > 0)
			{
				return $"{num} ч {minutes} мин";
			}
			return $"{num} ч";
		}
		if (!(t.TotalMinutes >= 1.0))
		{
			return "меньше минуты";
		}
		return $"{(int)t.TotalMinutes} мин";
	}

	public static string Short(TimeSpan t)
	{
		return $"{(int)t.TotalHours}:{t.Minutes:00}";
	}
}
