using System;
using System.Collections.Generic;
using System.Linq;

namespace VisualWinda;

public sealed class FrameRate
{
	private const double Wait = 1200.0;

	private const double Span = 1500.0;

	private const double Gone = 4000.0;

	private readonly Dictionary<ulong, List<double>> _chains = new Dictionary<ulong, List<double>>();

	private double _first;

	private double _newest;

	private int _min;

	private int _max;

	private int _shown;

	private int _late;

	public void Reset()
	{
		lock (_chains)
		{
			_chains.Clear();
			_first = (_newest = 0.0);
			_min = (_max = (_shown = (_late = 0)));
		}
	}

	public void Add(ulong chain, double ms)
	{
		lock (_chains)
		{
			if (_first == 0.0)
			{
				_first = ms;
			}
			if (ms > _newest)
			{
				_newest = ms;
			}
			if (!_chains.TryGetValue(chain, out var value))
			{
				value = (_chains[chain] = new List<double>());
			}
			value.Add(ms);
		}
	}

	public int? Now(double now)
	{
		lock (_chains)
		{
			if (_newest == 0.0 || now - _newest > 4000.0)
			{
				_chains.Clear();
				return null;
			}
			if (now - _newest > 1200.0)
			{
				_late++;
			}
			double end = Math.Min(now - 1200.0, _newest);
			double start = Math.Max(end - 1500.0, _first);
			if (end - start < 500.0)
			{
				return null;
			}
			int num = 0;
			ulong[] array = _chains.Keys.ToArray();
			foreach (ulong key in array)
			{
				List<double> list = _chains[key];
				list.RemoveAll((double x) => x <= start);
				if (list.Count == 0)
				{
					_chains.Remove(key);
					continue;
				}
				num = Math.Max(num, list.Count((double x) => x <= end));
			}
			int num2 = (int)Math.Round((double)(num * 1000) / (end - start));
			if (num2 == 0 || num2 > 1000)
			{
				return null;
			}
			_min = ((_shown == 0) ? num2 : Math.Min(_min, num2));
			_max = Math.Max(_max, num2);
			_shown++;
			return num2;
		}
	}

	public string Summary()
	{
		lock (_chains)
		{
			return (_shown == 0) ? null : $"от {_min} до {_max}, показано {_shown} раз, записи опаздывали {_late} раз, цепочек {_chains.Count}";
		}
	}
}
