using System;
using System.Collections.Generic;

namespace VisualWinda;

public sealed class LyricCursor
{
	private List<LyricLine> _for;

	private int _i = -1;

	private TimeSpan _at;

	public int Index(List<LyricLine> lines, TimeSpan p)
	{
		int num = -1;
		for (int i = 0; i < lines.Count && lines[i].Time <= p; i++)
		{
			num = i;
		}
		if (_for == lines && num < _i && _at - p < TimeSpan.FromSeconds(2L))
		{
			return _i;
		}
		_for = lines;
		_i = num;
		_at = p;
		return num;
	}

	public static string ForPill(List<LyricLine> lines, int i)
	{
		if (!string.IsNullOrWhiteSpace(lines[i].Text))
		{
			return lines[i].Text;
		}
		int num = i;
		int j = i;
		while (num > 0 && string.IsNullOrWhiteSpace(lines[num - 1].Text))
		{
			num--;
		}
		for (; j < lines.Count && string.IsNullOrWhiteSpace(lines[j].Text); j++)
		{
		}
		if (num == 0 || j >= lines.Count)
		{
			return null;
		}
		if (!(lines[j].Time - lines[num].Time <= TimeSpan.FromSeconds(8L)))
		{
			return null;
		}
		return lines[num - 1].Text;
	}
}
