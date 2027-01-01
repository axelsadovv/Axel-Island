using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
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

	internal const string InstanceName = "AxelIsland.SingleInstance";

	internal static bool IsRunning()
	{
		try
		{
			if (!Mutex.TryOpenExisting(InstanceName, out var instance)) return false;
			using (instance)
			{
				try
				{
					if (!instance.WaitOne(0)) return true;
				}
				catch (AbandonedMutexException)
				{
					// WaitOne grants ownership when the previous process crashes.
				}
				instance.ReleaseMutex();
				return false;
			}
		}
		catch (UnauthorizedAccessException)
		{
			return true;
		}
	}

	// True: another copy keeps running. False: nothing runs, or a stale copy was closed.
	internal static bool ShowRunning()
	{
		if (!IsRunning()) return false;
		var copies = OtherCopies();
		var targets = copies.FindAll(c => c.Path != Environment.ProcessPath && VersionOf(c.Path) is string version && version != ProductVersion.Current);
		if (targets.Count == 0)
		{
			RequestShow();
			// The island polls the flag every second; a copy that never takes it is hung.
			for (var until = DateTime.UtcNow.AddSeconds(20); DateTime.UtcNow < until; Thread.Sleep(150))
			{
				if (!File.Exists(Flag)) return true;
			}
			Asked();
			targets = copies;
		}
		foreach (var (process, path) in targets)
		{
			try
			{
				process.Kill();
				process.WaitForExit(4000);
				Log.Write("startup: закрыл зависшую или старую копию: " + path);
			}
			catch (Exception ex)
			{
				Log.Write(ex);
			}
		}
		return IsRunning();
	}

	// Only processes with this exact name in this session; never a name prefix.
	private static List<(Process Process, string Path)> OtherCopies()
	{
		var copies = new List<(Process, string)>();
		using var current = Process.GetCurrentProcess();
		foreach (var process in Process.GetProcessesByName("AxelIsland"))
		{
			string path = process.Id == current.Id || process.SessionId != current.SessionId ? null : PathOf(process.Id);
			if (path != null) copies.Add((process, path));
			else process.Dispose();
		}
		return copies;
	}

	private static string VersionOf(string path)
	{
		try
		{
			// ProductVersion may carry a "+commit" suffix.
			return FileVersionInfo.GetVersionInfo(path).ProductVersion?.Split('+')[0];
		}
		catch (IOException)
		{
			return null;
		}
	}

	internal static void RequestShow()
	{
		try
		{
			Directory.CreateDirectory(Settings.Dir);
			File.WriteAllText(Flag, "1");
		}
		catch (Exception ex)
		{
			Log.Write(ex);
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
