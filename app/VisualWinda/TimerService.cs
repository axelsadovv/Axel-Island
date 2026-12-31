using System;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class TimerService
{
	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(250L)
	};

	private DateTime _endAt;

	public TimeSpan Total { get; private set; }

	public TimeSpan Remaining { get; private set; }

	public bool Running { get; private set; }

	public bool Active
	{
		get
		{
			if (Total > TimeSpan.Zero)
			{
				if (!Running)
				{
					return Remaining > TimeSpan.Zero;
				}
				return true;
			}
			return false;
		}
	}

	public double Progress
	{
		get
		{
			if (!(Total.TotalSeconds <= 0.0))
			{
				return 1.0 - Remaining.TotalSeconds / Total.TotalSeconds;
			}
			return 0.0;
		}
	}

	public TimeSpan LastTotal { get; private set; }

	public event Action Changed;

	public event Action Finished;

	public TimerService()
	{
		_t.Tick += delegate
		{
			Remaining = _endAt - DateTime.Now;
			if (Remaining <= TimeSpan.Zero)
			{
				Remaining = TimeSpan.Zero;
				Running = false;
				Total = TimeSpan.Zero;
				_t.Stop();
				this.Changed?.Invoke();
				this.Finished?.Invoke();
			}
			else
			{
				this.Changed?.Invoke();
			}
		};
	}

	public void Start(TimeSpan d)
	{
		LastTotal = d;
		Total = d;
		Remaining = d;
		_endAt = DateTime.Now + d;
		Running = true;
		_t.Start();
		this.Changed?.Invoke();
	}

	public void AddMinute()
	{
		if (!Active)
		{
			Start(TimeSpan.FromMinutes(1L));
			return;
		}
		Total += TimeSpan.FromMinutes(1L);
		Remaining += TimeSpan.FromMinutes(1L);
		_endAt = _endAt.AddMinutes(1.0);
		this.Changed?.Invoke();
	}

	public void Add(TimeSpan d)
	{
		if (!Active)
		{
			Start(d);
			return;
		}
		Total += d;
		Remaining += d;
		_endAt += d;
		this.Changed?.Invoke();
	}

	public void Pause()
	{
		if (Running)
		{
			Running = false;
			_t.Stop();
			Remaining = _endAt - DateTime.Now;
			this.Changed?.Invoke();
		}
	}

	public void Resume()
	{
		if (!Running && !(Remaining <= TimeSpan.Zero))
		{
			_endAt = DateTime.Now + Remaining;
			Running = true;
			_t.Start();
			this.Changed?.Invoke();
		}
	}

	public void Reset()
	{
		_t.Stop();
		Running = false;
		Total = TimeSpan.Zero;
		Remaining = TimeSpan.Zero;
		this.Changed?.Invoke();
	}
}
