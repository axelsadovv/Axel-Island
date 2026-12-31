using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;

namespace VisualWinda;

public static class Typing
{
	public sealed class Day
	{
		public long Keys { get; set; }

		public long Clicks { get; set; }

		public int BestCpm { get; set; }

		public int Songs { get; set; }

		public Dictionary<string, int> Artists { get; set; } = new Dictionary<string, int>();


		public Dictionary<string, int> Games { get; set; } = new Dictionary<string, int>();

	}

	private sealed class Data
	{
		public Dictionary<string, Day> Days { get; set; } = new Dictionary<string, Day>();


		public Dictionary<string, string> GamePaths { get; set; } = new Dictionary<string, string>();

	}

	private static Data _d = new Data();

	private static readonly object _lk = new object();

	private static readonly Queue<long> _recent = new Queue<long>();

	private static DispatcherTimer _save;

	public static long LastKeyTicks;

	public static long LeftHit;

	public static long RightHit;

	private static bool _side;

	public const int MaxCpm = 900;

	private static int _lastVk;

	private static long _lastVkAt;

	private static readonly Queue<int> _recentVk = new Queue<int>();

	private static string _lastSong = "";

	private static string FilePath => Path.Combine(Settings.Dir, "typing.json");

	public static bool Active => DateTime.Now.Ticks - LastKeyTicks < 12000000;

	private static string Key(DateTime d)
	{
		return d.ToString("yyyy-MM-dd");
	}

	public static void Start()
	{
		try
		{
			if (File.Exists(FilePath))
			{
				_d = JsonSerializer.Deserialize<Data>(File.ReadAllText(FilePath)) ?? new Data();
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			_d = new Data();
		}
		Data d = _d;
		if (d.Days == null)
		{
			Dictionary<string, Day> dictionary2 = (d.Days = new Dictionary<string, Day>());
		}
		d = _d;
		if (d.GamePaths == null)
		{
			Dictionary<string, string> dictionary4 = (d.GamePaths = new Dictionary<string, string>());
		}
		foreach (Day value in _d.Days.Values)
		{
			Day current;
			Day day = (current = value);
			if (current.Artists == null)
			{
				Dictionary<string, int> dictionary6 = (current.Artists = new Dictionary<string, int>());
			}
			current = day;
			if (current.Games == null)
			{
				Dictionary<string, int> dictionary6 = (current.Games = new Dictionary<string, int>());
			}
		}
		KeyHook.Typed += OnKey;
		if (Hub.Media != null)
		{
			Hub.Media.Changed += OnMedia;
		}
		KeyHook.MouseDown += delegate
		{
			lock (_lk)
			{
				Today().Clicks++;
			}
		};
		_save = new DispatcherTimer
		{
			Interval = TimeSpan.FromMinutes(1L)
		};
		_save.Tick += delegate
		{
			Save();
			WeekReminder();
		};
		_save.Start();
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

	private static Day Today()
	{
		string key = Key(DateTime.Today);
		if (!_d.Days.TryGetValue(key, out var value))
		{
			value = (_d.Days[key] = new Day());
		}
		return value;
	}

	private static bool IsChar(int vk)
	{
		switch (vk)
		{
		default:
			if ((vk < 65 || vk > 90) && (vk < 186 || vk > 192))
			{
				if (vk >= 219)
				{
					return vk <= 222;
				}
				return false;
			}
			break;
		case 32:
		case 48:
		case 49:
		case 50:
		case 51:
		case 52:
		case 53:
		case 54:
		case 55:
		case 56:
		case 57:
			break;
		}
		return true;
	}

	private static void OnKey(int vk)
	{
		long tickCount = Environment.TickCount64;
		LastKeyTicks = DateTime.Now.Ticks;
		if (_side)
		{
			LeftHit = LastKeyTicks;
		}
		else
		{
			RightHit = LastKeyTicks;
		}
		_side = !_side;
		lock (_lk)
		{
			Day day = Today();
			day.Keys++;
			if (!IsChar(vk))
			{
				return;
			}
			bool num = vk == _lastVk && tickCount - _lastVkAt < 90;
			_lastVk = vk;
			_lastVkAt = tickCount;
			if (num)
			{
				return;
			}
			_recent.Enqueue(tickCount);
			_recentVk.Enqueue(vk);
			while (_recent.Count > 0 && tickCount - _recent.Peek() > 15000)
			{
				_recent.Dequeue();
				_recentVk.Dequeue();
			}
			if (_recent.Count >= 30 && tickCount - _recent.Peek() > 12000 && _recentVk.Distinct().Count() >= 12)
			{
				int num2 = _recent.Count * 4;
				if (num2 <= 900 && num2 > day.BestCpm)
				{
					day.BestCpm = num2;
				}
			}
		}
	}

	private static void OnMedia()
	{
		MediaService media = Hub.Media;
		if (media == null || !media.IsPlaying || string.IsNullOrWhiteSpace(media.Title))
		{
			return;
		}
		string text = media.Title + "|" + media.Artist;
		if (text == _lastSong)
		{
			return;
		}
		_lastSong = text;
		lock (_lk)
		{
			Day day = Today();
			day.Songs++;
			if (!string.IsNullOrWhiteSpace(media.Artist))
			{
				day.Artists[media.Artist] = day.Artists.GetValueOrDefault(media.Artist) + 1;
			}
		}
	}

	public static void AddGame(string name, string path, TimeSpan dur)
	{
		if (string.IsNullOrWhiteSpace(name) || dur.TotalMinutes < 2.0 || Friends.NotAGame(name))
		{
			return;
		}
		lock (_lk)
		{
			Day day = Today();
			day.Games[name] = day.Games.GetValueOrDefault(name) + (int)dur.TotalSeconds;
			if (!string.IsNullOrEmpty(path))
			{
				_d.GamePaths[name] = path;
			}
		}
	}

	public static string GamePath(string name)
	{
		lock (_lk)
		{
			return _d.GamePaths.GetValueOrDefault(name);
		}
	}

	private static void WeekReminder()
	{
		DateTime now = DateTime.Now;
		if (now.DayOfWeek != 0 || now.Hour < 19 || App.TestMode)
		{
			return;
		}
		Settings current = Settings.Current;
		string text = now.ToString("yyyy-MM-dd");
		if (!(current.LastWeekCard == text) && Settings.Current.ScreenTime && WeekCard.HasData && Pro.Has && Hub.Island != null && !Hub.Island.InGame)
		{
			current.LastWeekCard = text;
			Settings.SaveQuiet();
			Hub.Island.ShowActivity("\ue9d2", "#FF9F0A", "Итоги недели готовы", "Нажмите, чтобы посмотреть картинку", delegate
			{
				WeekCardWindow.ShowCard();
			}, 8.0, force: true);
		}
	}

	public static Day For(DateTime day)
	{
		lock (_lk)
		{
			Day value;
			return _d.Days.TryGetValue(Key(day), out value) ? new Day
			{
				Keys = value.Keys,
				Clicks = value.Clicks,
				BestCpm = value.BestCpm,
				Songs = value.Songs,
				Artists = new Dictionary<string, int>(value.Artists),
				Games = new Dictionary<string, int>(value.Games)
			} : new Day();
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
			string text;
			lock (_lk)
			{
				string cut = Key(DateTime.Today.AddDays(-62.0));
				foreach (string item in _d.Days.Keys.Where((string k) => string.CompareOrdinal(k, cut) < 0).ToList())
				{
					_d.Days.Remove(item);
				}
				text = JsonSerializer.Serialize(_d);
			}
			Directory.CreateDirectory(Settings.Dir);
			SafeFile.Write(FilePath, text);
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	public static void DebugFill()
	{
		Random random = new Random(7);
		lock (_lk)
		{
			for (int i = 0; i < 7; i++)
			{
				Day day = new Day
				{
					Keys = random.Next(6000, 26000),
					Clicks = random.Next(2000, 9000),
					BestCpm = random.Next(180, 320),
					Songs = random.Next(10, 60)
				};
				day.Artists["Мот"] = random.Next(3, 12);
				day.Artists["Скриптонит"] = random.Next(1, 8);
				if (i % 2 == 0)
				{
					day.Games["Counter-Strike 2"] = random.Next(3600, 10800);
				}
				if (i % 3 == 1)
				{
					day.Games["Dota 2"] = random.Next(1800, 7200);
				}
				_d.Days[Key(DateTime.Today.AddDays(-i))] = day;
			}
		}
	}

	public static string N(long n)
	{
		return n.ToString("#,0", new CultureInfo("ru-RU")).Replace('\u00a0', ' ');
	}
}
