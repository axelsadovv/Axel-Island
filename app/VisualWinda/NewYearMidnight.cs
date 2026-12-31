using System;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace VisualWinda;

public static class NewYearMidnight
{
	private static DispatcherTimer _t;

	private static int _firedYear;

	private static int _lastCount = -1;

	private static int _waitYear;

	private static DateTime _waitTill;

	private static CountRing _ring;

	public static bool Busy
	{
		get
		{
			IslandWindow island = Hub.Island;
			if (island == null || !island.InGame)
			{
				return GameGuard.Anywhere;
			}
			return true;
		}
	}

	public static bool Showing { get; private set; }

	public static void Start()
	{
		_t = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(100L)
		};
		_t.Tick += delegate
		{
			DateTime now = DateTime.Now;
			bool flag = (now.Month == 12 && now.Day == 31 && now.Hour == 23 && now.Minute >= 59) || (now.Month == 1 && now.Day == 1 && now.Hour == 0 && now.Minute == 0);
			_t.Interval = TimeSpan.FromMilliseconds(flag ? 100 : ((now.Second >= 44 && now.Second < 59) ? ((59 - now.Second) * 1000 + 500) : 15000));
			Tick(now);
		};
		_t.Start();
		SystemEvents.TimeChanged += delegate
		{
			TimeZoneInfo.ClearCachedData();
		};
	}

	internal static void Tick(DateTime now)
	{
		if (_waitYear != 0 && (now > _waitTill || !Busy))
		{
			int waitYear = _waitYear;
			_waitYear = 0;
			Showing = false;
			if (now <= _waitTill)
			{
				Celebrate(waitYear);
			}
		}
		if (!Settings.Current.NewYearFireworks || Settings.Current.HolidayMode == "off")
		{
			return;
		}
		if (now.Month == 12 && now.Day == 31 && now.Hour == 23 && now.Minute == 59 && now.Second >= 50)
		{
			int num = 60 - now.Second;
			if (num != _lastCount)
			{
				_lastCount = num;
				Count(num);
			}
		}
		else if (now.Month == 1 && now.Day == 1 && now.Hour == 0 && now.Minute == 0 && _firedYear != now.Year)
		{
			_firedYear = now.Year;
			if (Busy)
			{
				_waitYear = now.Year;
				_waitTill = now.AddHours(3.0);
				Showing = true;
			}
			else
			{
				Celebrate(now.Year);
			}
		}
	}

	private static void Count(int left)
	{
		IslandWindow island = Hub.Island;
		if (island != null)
		{
			if (_ring == null || !island.HasActivityIcon(_ring))
			{
				island.ShowActivity("", "#FF3B3B", "До Нового года", null, null, (double)left + 0.8, force: true);
				island.SetActivityIcon(_ring = new CountRing());
			}
			_ring.Set(left);
		}
	}

	public static void Celebrate(int year, bool demo = false)
	{
		Showing = !demo;
		bool num = FireworksWindow.Launch(25.0, year, demo ? null : new Action(After));
		IslandWindow island = Hub.Island;
		island?.ShowActivity("", "#FFD60A", "С Новым годом!", year + " " + Loc.T("уже здесь"), null, 9.4, force: true);
		island?.SetActivityIcon(new HeartEyes(), new SolidColorBrush(Color.FromRgb(byte.MaxValue, 179, 0)));
		island?.PillEyes.Emote(Emotion.Love);
		if (!num && !demo)
		{
			After();
		}
	}

	private static void After()
	{
		Showing = false;
		try
		{
			if (Pro.Has)
			{
				Hub.Island?.ShowActivity("\ueb52", "#FF5A7A", "Спасибо, что вы с нами!", "Пусть год будет добрым", null, 5.0, force: true);
			}
			else
			{
				Pro.ShowPromo();
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}
}
