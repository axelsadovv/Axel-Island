using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Threading;

namespace AxelIsland;

public static class StartGuard
{
	private static bool _marked;

	public static bool SafeMode { get; private set; }

	private static string Flag => Path.Combine(Settings.Dir, "show.flag");

	private static string Mark => Path.Combine(Settings.Dir, "starting");

	public static bool SafeIgnored { get; private set; }

	public static List<Process> Twins()
	{
		List<Process> list = new List<Process>();
		string text = Environment.ProcessPath ?? "";
		Process[] processesByName = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(text));
		foreach (Process process in processesByName)
		{
			if (process.Id != Environment.ProcessId && string.Equals(PathOf(process.Id), text, StringComparison.OrdinalIgnoreCase))
			{
				list.Add(process);
			}
		}
		return list;
	}

	public static bool ShowRunning()
	{
		List<Process> list = Twins();
		if (list.Count == 0)
		{
			return false;
		}
		try
		{
			Directory.CreateDirectory(Settings.Dir);
			File.WriteAllText(Flag, "1");
		}
		catch
		{
			return false;
		}
		bool flag = list.Any(delegate(Process p)
		{
			try
			{
				return (DateTime.Now - p.StartTime).TotalSeconds < 40.0;
			}
			catch
			{
				return false;
			}
		});
		DateTime dateTime = DateTime.UtcNow.AddSeconds(flag ? 30 : 10);
		while (DateTime.UtcNow < dateTime)
		{
			if (!File.Exists(Flag))
			{
				return true;
			}
			if (list.All(Gone))
			{
				break;
			}
			Thread.Sleep(150);
		}
		try
		{
			File.Delete(Flag);
		}
		catch
		{
		}
		foreach (Process item in list.Where((Process p) => !Gone(p)))
		{
			try
			{
				item.Kill();
				item.WaitForExit(4000);
				Log.Write("startup: остров завис и не отвечал, закрыл его и запускаю заново");
			}
			catch (Exception ex)
			{
				Log.Write("startup: зависший остров не закрылся: " + ex.Message);
			}
		}
		return false;
	}

	private static bool Gone(Process p)
	{
		try
		{
			return p.HasExited;
		}
		catch
		{
			return PathOf(p.Id) == null;
		}
	}

	public static bool Asked()
	{
		try
		{
			if (!File.Exists(Flag))
			{
				return false;
			}
			File.Delete(Flag);
			return true;
		}
		catch
		{
			return false;
		}
	}

	public static void Begin(string[] args)
	{
		int result = 0;
		bool flag = Array.IndexOf(args, "--safe") >= 0;
		try
		{
			string[] array = (File.Exists(Mark) ? File.ReadAllText(Mark).Split(' ') : new string[1] { "" });
			if (array.Length == 2 && array[1] == ProductVersion.Current)
			{
				int.TryParse(array[0], out result);
			}
		}
		catch
		{
		}
		try
		{
			Directory.CreateDirectory(Settings.Dir);
			File.WriteAllText(Mark, result + 1 + " " + ProductVersion.Current);
			_marked = true;
		}
		catch
		{
		}
		SafeIgnored = flag && _marked && result == 0 && File.Exists(Environment.ProcessPath + ".old");
		SafeMode = result >= 2 || (flag && !SafeIgnored);
		if (SafeIgnored)
		{
			Log.Write("startup: безопасный запуск не нужен, это обновление");
		}
		if (SafeMode)
		{
			Log.Write($"startup: безопасный запуск (неудачных подряд: {result})");
		}
		DispatcherTimer t = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(20L)
		};
		t.Tick += delegate
		{
			t.Stop();
			Alive();
		};
		t.Start();
	}

	public static void Alive()
	{
		if (!_marked)
		{
			return;
		}
		_marked = false;
		try
		{
			File.Delete(Mark);
		}
		catch
		{
		}
	}

	[DllImport("kernel32.dll")]
	private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(IntPtr h);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern bool QueryFullProcessImageName(IntPtr h, uint flags, StringBuilder name, ref int size);

	internal static string PathOf(int pid)
	{
		IntPtr intPtr = OpenProcess(4096u, inherit: false, pid);
		if (intPtr == IntPtr.Zero)
		{
			return null;
		}
		try
		{
			int size = 1024;
			StringBuilder stringBuilder = new StringBuilder(size);
			return QueryFullProcessImageName(intPtr, 0u, stringBuilder, ref size) ? stringBuilder.ToString() : null;
		}
		finally
		{
			CloseHandle(intPtr);
		}
	}
}
