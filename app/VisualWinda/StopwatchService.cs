using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace VisualWinda;

public sealed class StopwatchService
{
	private readonly Stopwatch _sw = new Stopwatch();

	public List<TimeSpan> Laps { get; } = new List<TimeSpan>();


	public bool Running => _sw.IsRunning;

	public bool Active
	{
		get
		{
			if (!_sw.IsRunning)
			{
				return _sw.Elapsed > TimeSpan.Zero;
			}
			return true;
		}
	}

	public TimeSpan Elapsed => _sw.Elapsed;

	public event Action Changed;

	public void Toggle()
	{
		if (_sw.IsRunning)
		{
			_sw.Stop();
		}
		else
		{
			_sw.Start();
		}
		this.Changed?.Invoke();
	}

	public void Reset()
	{
		_sw.Reset();
		Laps.Clear();
		this.Changed?.Invoke();
	}

	public void Lap()
	{
		if (_sw.IsRunning)
		{
			Laps.Insert(0, _sw.Elapsed);
			this.Changed?.Invoke();
		}
	}

	public static string Fmt2(TimeSpan t)
	{
		if (t.TotalHours >= 1.0)
		{
			return $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}";
		}
		return $"{t.Minutes}:{t.Seconds:00}.{t.Milliseconds / 100}";
	}
}
