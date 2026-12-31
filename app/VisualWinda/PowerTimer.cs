using System;
using System.Collections.Generic;
using System.Media;
using System.Windows;
using System.Windows.Threading;

namespace VisualWinda;

public static class PowerTimer
{
	public static bool DryRun;

	private static DispatcherTimer _t;

	private static bool _warned;

	private static long? _end;

	private static long _lastTick;

	private static string _keepMode;

	private static long? _keepEnd;

	private static string _onceKeep;

	private static string _plaque;

	private static long _reshown;

	public static DateTime? At { get; private set; }

	public static string Mode { get; private set; } = "off";


	public static string From { get; private set; }

	public static bool Active => _end.HasValue;

	public static string Picked
	{
		get
		{
			object obj;
			if (From == null)
			{
				obj = _onceKeep;
				if (obj == null)
				{
					return Mode;
				}
			}
			else
			{
				obj = _keepMode ?? "off";
			}
			return (string)obj;
		}
	}

	public static TimeSpan Remaining
	{
		get
		{
			long? end = _end;
			if (end.HasValue)
			{
				long valueOrDefault = end.GetValueOrDefault();
				if (valueOrDefault > Now)
				{
					return TimeSpan.FromMilliseconds(valueOrDefault - Now);
				}
			}
			return TimeSpan.Zero;
		}
	}

	private static long Now => Environment.TickCount64;

	public static event Action Changed;

	private static void SetEnd(long? end)
	{
		_end = end;
		DateTime? at;
		if (end.HasValue)
		{
			long valueOrDefault = end.GetValueOrDefault();
			at = DateTime.Now.AddMilliseconds(valueOrDefault - Now);
		}
		else
		{
			at = null;
		}
		At = at;
	}

	public static string Verb(string mode = null)
	{
		string text = mode ?? Mode;
		if (!(text == "sleep"))
		{
			if (text == "restart")
			{
				return Loc.T("Перезагрузка");
			}
			return Loc.T("Выключение");
		}
		return Loc.T("Сон");
	}

	public static void Start(int minutes, string mode = null, bool once = false)
	{
		EndShort();
		_keepEnd = null;
		EndOnce();
		if (mode != null)
		{
			if (once && mode != Mode)
			{
				_onceKeep = Mode;
			}
			Mode = mode;
		}
		SetEnd(Now + (long)minutes * 60000L);
		_warned = false;
		_lastTick = Now;
		if (_t == null)
		{
			_t = new DispatcherTimer
			{
				Interval = TimeSpan.FromSeconds(1L)
			};
			_t.Tick += delegate
			{
				Tick();
			};
		}
		_t.Start();
		Log.Write($"power timer: {Mode} in {minutes} min" + (once ? " (once)" : ""));
		PowerTimer.Changed?.Invoke();
	}

	public static void StartSeconds(int seconds, string mode, string from)
	{
		if (From == null)
		{
			_keepMode = Mode;
			_keepEnd = _end;
		}
		Mode = mode;
		From = from;
		SetEnd(Now + (long)seconds * 1000L);
		_warned = false;
		_lastTick = Now;
		if (_t == null)
		{
			_t = new DispatcherTimer
			{
				Interval = TimeSpan.FromSeconds(1L)
			};
			_t.Tick += delegate
			{
				Tick();
			};
		}
		_t.Start();
		Log.Write($"power timer: {mode} in {seconds} s ({from})");
		PowerTimer.Changed?.Invoke();
		Tick();
	}

	private static void EndShort()
	{
		if (From != null)
		{
			From = null;
			Mode = _keepMode ?? "off";
		}
	}

	private static void EndOnce()
	{
		if (_onceKeep != null && From == null)
		{
			Mode = _onceKeep;
		}
		_onceKeep = null;
	}

	private static string CountText(string mode, TimeSpan? left)
	{
		string text = ((mode == "restart") ? Loc.T("Перезагрузка через") : ((mode == "sleep") ? Loc.T("Сон через") : Loc.T("Выключение через")));
		if (left.HasValue)
		{
			return text + " " + (int)Math.Ceiling(left.Value.TotalSeconds) + " " + Loc.T("сек");
		}
		return text;
	}

	public static void SetMode(string mode)
	{
		if (From != null)
		{
			_keepMode = mode;
		}
		else
		{
			Mode = mode;
		}
		_onceKeep = null;
		PowerTimer.Changed?.Invoke();
	}

	public static void Cancel()
	{
		if (_end.HasValue)
		{
			DropPlaque();
			if (From != null && _keepEnd.HasValue)
			{
				long now = Now;
				SetEnd((_keepEnd.Value < now + 60000) ? new long?(now + 60000) : _keepEnd);
				_keepEnd = null;
				EndShort();
				_warned = false;
				_lastTick = now;
				Log.Write("power timer: short countdown cancelled, back to " + Mode + " at " + At.Value.ToString("HH:mm"));
				PowerTimer.Changed?.Invoke();
			}
			else
			{
				SetEnd(null);
				_keepEnd = null;
				_t?.Stop();
				EndShort();
				EndOnce();
				Log.Write("power timer: cancelled");
				PowerTimer.Changed?.Invoke();
			}
		}
	}

	public static void Extend(int minutes)
	{
		if (_end.HasValue)
		{
			DropPlaque();
			SetEnd(Math.Max(_end.Value, Now) + (long)minutes * 60000L);
			_warned = false;
			PowerTimer.Changed?.Invoke();
		}
	}

	private static void DropPlaque()
	{
		string p = _plaque;
		_plaque = null;
		if (!string.IsNullOrEmpty(p))
		{
			Application.Current?.Dispatcher.BeginInvoke((Func<bool?>)(() => Hub.Island?.CloseActivity(p)), DispatcherPriority.Background);
		}
	}

	private static void Tick()
	{
		if (!_end.HasValue)
		{
			_t.Stop();
			return;
		}
		TimeSpan remaining = Remaining;
		long now = Now;
		long num = now - _lastTick;
		_lastTick = now;
		if (num > 30000 && remaining <= TimeSpan.Zero)
		{
			_keepEnd = null;
			Cancel();
			Hub.Island?.ShowActivity("\ue7e8", "#FF9F0A", "Таймер выключения отменён", "Его время вышло, пока компьютер спал", null, 6.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			return;
		}
		if (!_warned && remaining.TotalSeconds <= 60.0)
		{
			_warned = true;
			SystemSounds.Exclamation.Play();
			ShowCountdown(remaining);
		}
		else if (_warned && remaining > TimeSpan.Zero && Hub.Island != null)
		{
			if (_plaque != null && Hub.Island.RetitleActivity(_plaque, CountText(Mode, remaining)))
			{
				_plaque = CountText(Mode, null);
			}
			else
			{
				bool flag = Hub.Island.UrgentBusy || Hub.Island.IsExpandedNow;
				if (now - _reshown >= 4000 && (!flag || remaining.TotalSeconds <= 20.0))
				{
					_reshown = now;
					ShowCountdown(remaining);
				}
			}
		}
		if (remaining <= TimeSpan.Zero)
		{
			Fire();
		}
	}

	private static void ShowCountdown(TimeSpan left)
	{
		_plaque = CountText(Mode, null);
		List<(string, Action, bool)> list = new List<(string, Action, bool)>();
		if (From == null)
		{
			list.Add((Loc.T("+15 мин"), delegate
			{
				Extend(15);
				if (At.HasValue)
				{
					Told(Verb() + " " + Loc.T("в") + " " + At.Value.ToString("HH:mm"));
				}
			}, false));
		}
		string done = ((From == null) ? Loc.T("Таймер отменён") : Loc.T("Отменено"));
		list.Add((Loc.T("Отмена"), delegate
		{
			Cancel();
			Told(done);
		}, true));
		Hub.Island?.ShowActivity("\ue7e8", "#FF9F0A", CountText(Mode, left), From ?? Loc.T("Таймер выключения"), null, left.TotalSeconds + 5.0, force: true, null, eyes: false, null, round: false, claude: false, list.ToArray(), startled: false, urgent: true);
	}

	private static void Told(string text)
	{
		Hub.Island?.ShowActivity("\ue73e", "#30D158", text, null, null, 2.5, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
	}

	private static void Fire()
	{
		string mode = Mode;
		SetEnd(null);
		_keepEnd = null;
		_plaque = null;
		_t.Stop();
		EndShort();
		EndOnce();
		PowerTimer.Changed?.Invoke();
		Log.Write("power timer: fire " + mode + (DryRun ? " (dry run)" : ""));
		if (DryRun)
		{
			Hub.Island?.ShowActivity("\ue7e8", "#30D158", "Проверка: тут был бы " + ((mode == "sleep") ? "сон" : ((mode == "restart") ? "перезагрузка" : "выключение")), "--powertest", null, 4.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			return;
		}
		try
		{
			if (mode == "sleep")
			{
				SystemControl.Sleep();
			}
			else if (mode == "restart")
			{
				SystemControl.Restart();
			}
			else
			{
				SystemControl.Shutdown();
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}
}
