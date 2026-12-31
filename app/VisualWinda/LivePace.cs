using System;
using System.Collections.Generic;

namespace VisualWinda;

public sealed class LivePace
{
	private readonly Queue<(int Seq, long At)> _way = new Queue<(int, long)>();

	private readonly long _born = Environment.TickCount64;

	private long _changed;

	private long _goodFrom;

	private long _rtt = -1L;

	private int _drops;

	public int Step { get; private set; }

	public int Waiting => _way.Count;

	public LivePace(int step)
	{
		Step = step;
	}

	public void Sent(int seq, long now)
	{
		_way.Enqueue((seq, now));
	}

	public void Ack(int seq, long now)
	{
		while (_way.Count > 0 && _way.Peek().Seq <= seq)
		{
			(int, long) tuple = _way.Dequeue();
			if (tuple.Item1 == seq || _way.Count == 0)
			{
				_rtt = now - tuple.Item2;
			}
		}
	}

	public long Lag(long now)
	{
		if (_way.Count != 0)
		{
			return now - _way.Peek().At;
		}
		return 0L;
	}

	public void Slow(long now)
	{
		_goodFrom = now;
		if (now - _changed >= 3000 && Step != 0)
		{
			Step--;
			_changed = now;
			_drops++;
		}
	}

	public void Tune(long now)
	{
		if (_goodFrom == 0L)
		{
			_goodFrom = now;
		}
		if (_rtt > 700 || Lag(now) > 700)
		{
			_goodFrom = now;
			if (_rtt > 1000)
			{
				Slow(now);
			}
		}
		else if (_rtt >= 0 && Step < PhoneLive.Steps.Length - 1 && now - _goodFrom >= 5000 + 15000L * (long)Math.Min(_drops, 6))
		{
			Step++;
			_changed = (_goodFrom = now);
		}
	}
}
