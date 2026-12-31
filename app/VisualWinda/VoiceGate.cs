using System;

namespace VisualWinda;

public sealed class VoiceGate
{
	public const double IgnoreMs = 450.0;

	private double _noise = -1.0;

	private int _above;

	public bool Heard { get; private set; }

	public double LastVoiceMs { get; private set; }

	public double MaxLevel { get; private set; }

	public double Threshold { get; private set; } = 0.004;


	public void Feed(double lvl, double ms)
	{
		if (ms < 450.0)
		{
			return;
		}
		if (lvl > MaxLevel)
		{
			MaxLevel = lvl;
		}
		if (_noise < 0.0)
		{
			_noise = lvl;
		}
		else if (lvl < _noise)
		{
			_noise = _noise * 0.6 + lvl * 0.4;
		}
		else if (lvl < Threshold)
		{
			_noise = _noise * 0.97 + lvl * 0.03;
		}
		Threshold = Math.Max(0.0035, _noise * 3.2);
		if (lvl > Threshold)
		{
			_above++;
			if (_above >= 3)
			{
				Heard = true;
			}
			if (Heard)
			{
				LastVoiceMs = ms;
			}
		}
		else
		{
			_above = 0;
		}
	}
}
