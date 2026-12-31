using System;

namespace VisualWinda;

internal static class FxExt
{
	public static T Also<T>(this T o, Action<T> a)
	{
		a(o);
		return o;
	}
}
