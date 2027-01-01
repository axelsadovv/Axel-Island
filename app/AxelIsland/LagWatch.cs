using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Media;
using System.Windows.Threading;

namespace AxelIsland;

public static class LagWatch
{
	private sealed class Stat
	{
		public int Count;

		public double Total;

		public double Max;
	}

	private static readonly Dictionary<string, Stat> _slow = new Dictionary<string, Stat>();

	private static readonly Dictionary<DispatcherOperation, long> _started = new Dictionary<DispatcherOperation, long>();

	private static readonly FieldInfo MethodField = typeof(DispatcherOperation).GetField("_method", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly FieldInfo ArgsField = typeof(DispatcherOperation).GetField("_args", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly FieldInfo TickField = typeof(DispatcherTimer).GetField("Tick", BindingFlags.Instance | BindingFlags.NonPublic);

	private static DateTime _since = DateTime.Now;

	private static int _frames;

	private static int _gaps28;

	private static int _gaps50;

	private static int _gaps100;

	private static double _worstGap;

	private static TimeSpan _lastRender;

	private const double SlowMs = 12.0;

	public static bool Detail;

	private static readonly Dictionary<string, (int n, double ms)> _all = new Dictionary<string, (int, double)>();

	public static string FilePath
	{
		get
		{
			if (!App.TestMode)
			{
				return Path.Combine(Settings.Dir, "lag.txt");
			}
			return Path.Combine(Path.GetTempPath(), "axelisland_lag.txt");
		}
	}

	public static void Start()
	{
		Dispatcher currentDispatcher = Dispatcher.CurrentDispatcher;
		currentDispatcher.Hooks.OperationStarted += delegate(object s, DispatcherHookEventArgs e)
		{
			_started[e.Operation] = Stopwatch.GetTimestamp();
		};
		currentDispatcher.Hooks.OperationCompleted += delegate(object s, DispatcherHookEventArgs e)
		{
			Done(e.Operation);
		};
		currentDispatcher.Hooks.OperationAborted += delegate(object s, DispatcherHookEventArgs e)
		{
			_started.Remove(e.Operation);
		};
		DispatcherTimer dispatcherTimer = new DispatcherTimer();
		dispatcherTimer.Interval = TimeSpan.FromMinutes(App.TestMode ? 0.5 : 5.0);
		dispatcherTimer.Tick += delegate
		{
			Save();
		};
		dispatcherTimer.Start();
	}

	public static void Frame(TimeSpan renderingTime)
	{
		if (_lastRender != TimeSpan.Zero)
		{
			double totalMilliseconds = (renderingTime - _lastRender).TotalMilliseconds;
			if (totalMilliseconds > 0.0 && totalMilliseconds < 1000.0)
			{
				_frames++;
				if (totalMilliseconds > Math.Max(28.0, Perf.VsyncMs * 1.7))
				{
					_gaps28++;
				}
				if (totalMilliseconds > 50.0)
				{
					_gaps50++;
				}
				if (totalMilliseconds > 100.0)
				{
					_gaps100++;
				}
				_worstGap = Math.Max(_worstGap, totalMilliseconds);
			}
		}
		_lastRender = renderingTime;
	}

	public static void FrameReset()
	{
		_lastRender = TimeSpan.Zero;
	}

	private static void Done(DispatcherOperation op)
	{
		if (!_started.Remove(op, out var value))
		{
			return;
		}
		double num = (double)(Stopwatch.GetTimestamp() - value) * 1000.0 / (double)Stopwatch.Frequency;
		if (Detail)
		{
			string key = Describe(op);
			_all.TryGetValue(key, out (int, double) value2);
			_all[key] = (value2.Item1 + 1, value2.Item2 + num);
		}
		if (!(num < 12.0))
		{
			string key2 = Describe(op);
			if (!_slow.TryGetValue(key2, out var value3))
			{
				value3 = (_slow[key2] = new Stat());
			}
			value3.Count++;
			value3.Total += num;
			value3.Max = Math.Max(value3.Max, num);
		}
	}

	private static string Describe(DispatcherOperation op)
	{
		try
		{
			if (!(MethodField?.GetValue(op) is Delegate @delegate))
			{
				return "?";
			}
			DispatcherTimer dispatcherTimer = (@delegate.Target as DispatcherTimer) ?? (ArgsField?.GetValue(op) as DispatcherTimer);
			if (dispatcherTimer == null && @delegate.Target != null)
			{
				FieldInfo[] fields = @delegate.Target.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				for (int i = 0; i < fields.Length; i++)
				{
					if (fields[i].GetValue(@delegate.Target) is DispatcherTimer dispatcherTimer2)
					{
						dispatcherTimer = dispatcherTimer2;
						break;
					}
				}
			}
			if (dispatcherTimer != null && TickField?.GetValue(dispatcherTimer) is Delegate delegate2)
			{
				return "таймер " + dispatcherTimer.Interval.TotalMilliseconds + "мс: " + string.Join(", ", delegate2.GetInvocationList().Select(Name));
			}
			return Name(@delegate);
		}
		catch
		{
			return "?";
		}
	}

	private static string Name(Delegate d)
	{
		MethodInfo method = d.Method;
		Type declaringType = method.DeclaringType;
		while (declaringType?.DeclaringType != null && declaringType.Name.StartsWith("<"))
		{
			declaringType = declaringType.DeclaringType;
		}
		return (declaringType?.Name ?? "?") + "." + method.Name;
	}

	public static string Report()
	{
		StringBuilder stringBuilder = new StringBuilder();
		double totalMinutes = (DateTime.Now - _since).TotalMinutes;
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder3 = stringBuilder2;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(104, 4, stringBuilder2);
		handler.AppendLiteral("Замер лагов за ");
		handler.AppendFormatted(totalMinutes, "F0");
		handler.AppendLiteral(" мин · видеокарта для WPF: уровень ");
		handler.AppendFormatted(RenderCapability.Tier >> 16);
		handler.AppendLiteral(" (2 — видеокарта, 0 — процессор) · монитор ");
		handler.AppendFormatted(Perf.MonitorHz());
		handler.AppendLiteral(" Гц · ядер ");
		handler.AppendFormatted(Environment.ProcessorCount);
		stringBuilder3.AppendLine(ref handler);
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder4 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(74, 5, stringBuilder2);
		handler.AppendLiteral("Кадры анимации острова: ");
		handler.AppendFormatted(_frames);
		handler.AppendLiteral(", опоздало ");
		handler.AppendFormatted(_gaps28);
		handler.AppendLiteral(", паузы >50 мс: ");
		handler.AppendFormatted(_gaps50);
		handler.AppendLiteral(", >100 мс: ");
		handler.AppendFormatted(_gaps100);
		handler.AppendLiteral(", худшая ");
		handler.AppendFormatted(_worstGap, "F0");
		handler.AppendLiteral(" мс");
		stringBuilder4.AppendLine(ref handler);
		stringBuilder.AppendLine("Медленные действия (дольше " + 12.0 + " мс): раз · всего мс · худшее мс");
		foreach (KeyValuePair<string, Stat> item in _slow.OrderByDescending((KeyValuePair<string, Stat> k) => k.Value.Total).Take(25))
		{
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder5 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(10, 4, stringBuilder2);
			handler.AppendLiteral("  ");
			handler.AppendFormatted(item.Value.Count, 5);
			handler.AppendLiteral(" · ");
			handler.AppendFormatted(item.Value.Total, 8, "F0");
			handler.AppendLiteral(" · ");
			handler.AppendFormatted(item.Value.Max, 6, "F0");
			handler.AppendLiteral("  ");
			handler.AppendFormatted(item.Key);
			stringBuilder5.AppendLine(ref handler);
		}
		if (Detail)
		{
			double num = Math.Max(1.0, (DateTime.Now - _since).TotalSeconds);
			stringBuilder.AppendLine("Все действия: в секунду · мс в секунду");
			foreach (KeyValuePair<string, (int, double)> item2 in _all.OrderByDescending((KeyValuePair<string, (int n, double ms)> k) => k.Value.ms).Take(40))
			{
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder6 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(7, 3, stringBuilder2);
				handler.AppendLiteral("  ");
				handler.AppendFormatted((double)item2.Value.Item1 / num, 7, "F1");
				handler.AppendLiteral(" · ");
				handler.AppendFormatted(item2.Value.Item2 / num, 7, "F2");
				handler.AppendLiteral("  ");
				handler.AppendFormatted(item2.Key);
				stringBuilder6.AppendLine(ref handler);
			}
		}
		return stringBuilder.ToString();
	}

	public static void Save()
	{
		try
		{
			File.WriteAllText(FilePath, $"Axel Island {ProductVersion.Current} · {DateTime.Now:yyyy-MM-dd HH:mm}\n" + Report());
		}
		catch
		{
		}
	}
}
