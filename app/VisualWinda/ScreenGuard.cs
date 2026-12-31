using System;
using System.Windows.Threading;
using Microsoft.Win32;

namespace VisualWinda;

public static class ScreenGuard
{
	private static DispatcherTimer _t;

	private static Func<bool> _busy;

	private static bool _dirty;

	private static int _waits;

	public static event Action Settled;

	public static void Start(Func<bool> busy, Action duringGame)
	{
		_busy = busy;
		_t = new DispatcherTimer();
		_t.Tick += delegate
		{
			_t.Stop();
			if (_busy())
			{
				_dirty = true;
				_waits = 0;
				duringGame();
			}
			else if (GameGuard.Exclusive || (GameGuard.Anywhere && _waits++ < 8))
			{
				_dirty = true;
				Again(1000);
			}
			else
			{
				_dirty = false;
				_waits = 0;
				ScreenGuard.Settled?.Invoke();
			}
		};
		Dispatcher d = _t.Dispatcher;
		SystemEvents.DisplaySettingsChanged += delegate
		{
			GameGuard.ScreenChanged();
			d.BeginInvoke((Action)delegate
			{
				_waits = 0;
				Again(700);
			});
		};
	}

	private static void Again(int ms)
	{
		_t.Stop();
		_t.Interval = TimeSpan.FromMilliseconds(ms);
		_t.Start();
	}

	public static void GameOver()
	{
		if (_dirty)
		{
			Again(1200);
		}
	}

	public static void DebugChange()
	{
		Again(700);
	}
}
