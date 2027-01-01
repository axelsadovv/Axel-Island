using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Enumeration;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace AxelIsland;

public sealed class SystemWatchers
{
	private readonly Dictionary<string, (long size, DateTime at, DateTime changed)> _dl = new Dictionary<string, (long, DateTime, DateTime)>(StringComparer.OrdinalIgnoreCase);

	private bool? _caps;

	private int _lang = -1;

	private bool _fullscreen;

	private IntPtr _lastFg;

	private int _again;

	private readonly IntPtr _own;

	private FileSystemWatcher _fsw;

	private readonly Dictionary<string, DateTime> _recent = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

	private IntPtr _fgMonitor;

	private long? _noForegroundSince;

	private static readonly HashSet<string> CaptureTools = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"ScreenClippingHost", "SnippingTool", "ScreenSketch", "GameBar", "GameBarFTServer", "XboxGameBarWidgets", "ShareX", "Lightshot", "Greenshot", "PicPick",
		"Snagit32", "SnagitCapture", "SnagitEditor", "flameshot", "Joxi", "Monosnap", "FSCapture", "ScreenRec", "Screenpresso", "NVIDIA Overlay",
		"bdcam", "Bandicam"
	};

	private static readonly HashSet<string> WallpaperApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "wallpaper32", "wallpaper64", "wallpaperservice32", "webwallpaper32", "ui32", "Lively", "Lively.UI", "Lively.Player", "livelywpf", "LivelyCefSharp" };

	private int _wallPid = -1;

	private bool _wallIs;

	private int _dlBusy;

	private int _downloadsDirty = 1;

	private long _nextDownloadScan;

	private static readonly string[] TempExt = new string[6] { ".crdownload", ".part", ".tmp", ".opdownload", ".download", ".partial" };

	public string LayoutCode { get; private set; } = "";


	public bool Fullscreen => _fullscreen;

	public int DesktopIndex { get; private set; }

	public int DesktopCount { get; private set; } = 1;


	public (string name, long bytes, double speed)? Download { get; private set; }

	public int FgPid { get; private set; }

	public string FgName { get; private set; } = "";


	public bool FgHiddenApp { get; private set; }

	public event Action<bool> CapsChanged;

	public event Action<string, string> LayoutChanged;

	public event Action<string, string> DownloadFinished;

	public event Action<bool> FullscreenChanged;

	public event Action DownloadProgress;

	public event Action<int, int> DesktopChanged;

	public void PollNow()
	{
		PollFullscreen();
	}

	public SystemWatchers(IntPtr ownHwnd)
	{
		_own = ownHwnd;
		DispatcherTimer dispatcherTimer = new DispatcherTimer();
		dispatcherTimer.Interval = TimeSpan.FromMilliseconds(150L);
		dispatcherTimer.Tick += delegate
		{
			PollKeys();
		};
		dispatcherTimer.Start();
		DispatcherTimer dispatcherTimer2 = new DispatcherTimer();
		dispatcherTimer2.Interval = TimeSpan.FromMilliseconds(Perf.Eco ? 1500 : 1000);
		dispatcherTimer2.Tick += delegate
		{
			PollFullscreen();
			PollDesktops();
			PollDownloads();
		};
		dispatcherTimer2.Start();
		StartDownloads();
	}

	private void PollKeys()
	{
		try
		{
			bool flag = (Native.GetKeyState(20) & 1) != 0;
			if (_caps.HasValue && _caps.Value != flag)
			{
				this.CapsChanged?.Invoke(flag);
			}
			_caps = flag;
			IntPtr foregroundWindow = GameGuard.Foreground;
			if (foregroundWindow != _lastFg)
			{
				_lastFg = foregroundWindow;
				_again = 2;
			}
			else if (_again > 0 && --_again == 0)
			{
				PollFullscreen();
			}
			uint pid;
			int num = (int)((long)(nint)Native.GetKeyboardLayout(Native.GetWindowThreadProcessId(foregroundWindow, out pid)) & 0xFFFFL);
			if (num == 0)
			{
				return;
			}
			if (num != _lang || LayoutCode == "")
			{
				try
				{
					LayoutCode = new CultureInfo(num).TwoLetterISOLanguageName.ToUpperInvariant();
				}
				catch
				{
				}
			}
			if (_lang != -1 && num != _lang)
			{
				try
				{
					CultureInfo cultureInfo = new CultureInfo(num);
					char reference = char.ToUpper(cultureInfo.NativeName[0]);
					string text = string.Concat(new ReadOnlySpan<char>(ref reference), cultureInfo.NativeName.Substring(1));
					int num2 = text.IndexOf(" (", StringComparison.Ordinal);
					if (num2 > 0)
					{
						text = text.Substring(0, num2);
					}
					this.LayoutChanged?.Invoke(cultureInfo.TwoLetterISOLanguageName.ToUpperInvariant(), text);
				}
				catch
				{
				}
			}
			_lang = num;
		}
		catch
		{
		}
	}

	[DllImport("user32.dll")]
	private static extern IntPtr GetAncestor(IntPtr h, uint flags);

	[DllImport("user32.dll")]
	private static extern IntPtr GetWindow(IntPtr h, uint cmd);

	[DllImport("kernel32.dll")]
	private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(IntPtr h);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder name, ref int size);

	private bool IsWallpaperWindow(IntPtr fg, int pid)
	{
		IntPtr[] array = new IntPtr[2]
		{
			GetAncestor(fg, 1u),
			GetWindow(fg, 4u)
		};
		foreach (IntPtr intPtr in array)
		{
			bool flag = intPtr != IntPtr.Zero;
			if (flag)
			{
				string text = Native.ClassName(intPtr);
				bool flag2 = ((text == "WorkerW" || text == "Progman") ? true : false);
				flag = flag2;
			}
			if (flag)
			{
				return true;
			}
		}
		if (pid == _wallPid)
		{
			return _wallIs;
		}
		bool flag3 = false;
		IntPtr intPtr2 = OpenProcess(4096u, inherit: false, pid);
		if (intPtr2 != IntPtr.Zero)
		{
			try
			{
				StringBuilder stringBuilder = new StringBuilder(1024);
				int size = stringBuilder.Capacity;
				if (QueryFullProcessImageName(intPtr2, 0, stringBuilder, ref size))
				{
					string text2 = stringBuilder.ToString();
					flag3 = text2.Contains("wallpaper_engine", StringComparison.OrdinalIgnoreCase) || text2.Contains("Lively Wallpaper", StringComparison.OrdinalIgnoreCase) || text2.Contains("LivelyWallpaper", StringComparison.OrdinalIgnoreCase);
				}
			}
			catch
			{
			}
			finally
			{
				CloseHandle(intPtr2);
			}
		}
		_wallPid = pid;
		_wallIs = flag3;
		return flag3;
	}

	public void ResetFullscreen()
	{
		SetForeground(0, "", IntPtr.Zero, fullscreen: false, hiddenApp: false);
	}

	private void SetForeground(int pid, string name, IntPtr monitor, bool fullscreen, bool hiddenApp)
	{
		bool active = fullscreen || hiddenApp;
		bool changed = active != _fullscreen || (active && (pid != FgPid || monitor != _fgMonitor || hiddenApp != FgHiddenApp));
		FgPid = pid;
		FgName = name;
		FgHiddenApp = hiddenApp;
		_fgMonitor = monitor;
		_fullscreen = active;
		if (changed)
		{
			FullscreenChanged?.Invoke(active);
		}
	}

	private void PollFullscreen()
	{
		IntPtr window = GameGuard.Foreground;
		if (window == IntPtr.Zero)
		{
			// Windows can briefly return NULL during Alt+Tab. A process can remain
			// alive long after its fullscreen window disappears.
			_noForegroundSince ??= Environment.TickCount64;
			if (_fullscreen && Environment.TickCount64 - _noForegroundSince.Value >= 500 && !GameGuard.Exclusive)
			{
				ResetFullscreen();
			}
			return;
		}
		_noForegroundSince = null;
		if (window == _own)
		{
			return;
		}
		Native.GetWindowThreadProcessId(window, out uint pid);
		if (pid == 0 || pid == Environment.ProcessId || window == Native.GetShellWindow() || window == Native.GetDesktopWindow() ||
			Native.ClassName(window) is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")
		{
			ResetFullscreen();
			return;
		}
		string name = FgPid == pid ? FgName : "";
		if (name.Length == 0)
		{
			try
			{
				using Process process = Process.GetProcessById((int)pid);
				name = process.ProcessName;
			}
			catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
			{
				// The foreground process may be protected or may have exited.
			}
		}
		IntPtr monitor = Native.MonitorFromWindow(window, 2u);
		bool fullscreen = !CaptureTools.Contains(name) && !WallpaperApps.Contains(name)
			&& Native.IsFullscreenWindow(window, monitor) && !IsWallpaperWindow(window, (int)pid);
		bool hidden = Settings.Current.HiddenApps.Contains(name, StringComparer.OrdinalIgnoreCase);
		SetForeground((int)pid, name, monitor, fullscreen, hidden);
	}

	private void PollDesktops()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\VirtualDesktops");
			if (!(registryKey?.GetValue("VirtualDesktopIDs") is byte[] array) || array.Length < 16)
			{
				DesktopCount = 1;
				DesktopIndex = 0;
				return;
			}
			byte[] array2 = registryKey.GetValue("CurrentVirtualDesktop") as byte[];
			if (array2 == null)
			{
				using Process process = Process.GetCurrentProcess();
				int sessionId = process.SessionId;
				using RegistryKey registryKey2 = Registry.CurrentUser.OpenSubKey($"Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\SessionInfo\\{sessionId}\\VirtualDesktops");
				array2 = registryKey2?.GetValue("CurrentVirtualDesktop") as byte[];
			}
			int num = array.Length / 16;
			int num2 = 0;
			if (array2 != null && array2.Length == 16)
			{
				for (int i = 0; i < num; i++)
				{
					if (((ReadOnlySpan<byte>)array.AsSpan(i * 16, 16)).SequenceEqual((ReadOnlySpan<byte>)array2))
					{
						num2 = i;
						break;
					}
				}
			}
			bool num3 = num2 != DesktopIndex || num != DesktopCount;
			bool flag = num2 != DesktopIndex && num == DesktopCount;
			DesktopIndex = num2;
			DesktopCount = num;
			if (num3)
			{
				this.DesktopChanged?.Invoke(flag ? (num2 + 1) : 0, num);
			}
		}
		catch
		{
		}
	}

	private void PollDownloads()
	{
		// OnFile and this timer run on the same Dispatcher. Expire duplicate
		// notifications even when the user has stopped downloading files.
		DateTime cutoff = DateTime.Now.AddSeconds(-8);
		foreach (var pair in _recent)
		{
			if (pair.Value < cutoff)
			{
				_recent.Remove(pair.Key);
			}
		}
		if (!Settings.Current.ShowDownloads)
		{
			Download = null;
			_nextDownloadScan = 0;
			return;
		}
		long now = Environment.TickCount64;
		if (_fsw != null && !Download.HasValue && now < _nextDownloadScan && Volatile.Read(ref _downloadsDirty) == 0)
		{
			return;
		}
		if (Interlocked.CompareExchange(ref _dlBusy, 1, 0) != 0)
		{
			return;
		}
		// Keep a recovery scan in case the watcher missed events.
		Interlocked.Exchange(ref _downloadsDirty, 0);
		_nextDownloadScan = now + 15000;
		Task.Run(delegate
		{
			try
			{
				ScanDownloads();
			}
			finally
			{
				Volatile.Write(ref _dlBusy, 0);
			}
		});
	}

	private void ScanDownloads()
	{
		try
		{
			string path = _fsw?.Path ?? Native.DownloadsFolder();
			if (!Directory.Exists(path))
			{
				return;
			}
			DateTime now = DateTime.Now;
			HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			(string name, long bytes, double speed)? best = null;
			var candidates = new FileSystemEnumerable<FileInfo>(path, static (ref FileSystemEntry entry) => (FileInfo)entry.ToFileSystemInfo(), new EnumerationOptions { AttributesToSkip = 0 })
			{
				ShouldIncludePredicate = static (ref FileSystemEntry entry) => !entry.IsDirectory && IsPartialDownload(entry.FileName)
			};
			foreach (FileInfo item2 in candidates)
			{
				if ((now - item2.LastWriteTime).TotalSeconds > 20.0)
				{
					continue;
				}
				seen.Add(item2.FullName);
				double item = 0.0;
				if (_dl.TryGetValue(item2.FullName, out (long, DateTime, DateTime) value))
				{
					double totalSeconds = (now - value.Item2).TotalSeconds;
					if (totalSeconds > 0.0)
					{
						item = Math.Max(0.0, (double)(item2.Length - value.Item1) / totalSeconds);
					}
				}
				_dl[item2.FullName] = (item2.Length, now, now);
				string text2 = Path.GetFileNameWithoutExtension(item2.Name);
				if (text2.StartsWith("Unconfirmed", StringComparison.OrdinalIgnoreCase) || text2.StartsWith("Не подтвержден", StringComparison.OrdinalIgnoreCase))
				{
					text2 = "файл";
				}
				if (!best.HasValue || item2.Length > best.Value.bytes)
				{
					best = (text2, item2.Length, item);
				}
			}
			foreach (string item3 in _dl.Keys.Where((string k) => !seen.Contains(k)).ToList())
			{
				_dl.Remove(item3);
			}
			Application.Current?.Dispatcher.BeginInvoke((Action)delegate
			{
				(string, long, double)? download = Download;
				Download = best;
				if (download.HasValue || best.HasValue)
				{
					this.DownloadProgress?.Invoke();
				}
			});
		}
		catch
		{
		}
	}

	private void StartDownloads()
	{
		try
		{
			string path = Native.DownloadsFolder();
			if (!Directory.Exists(path))
			{
				return;
			}
			_fsw = new FileSystemWatcher(path)
			{
				IncludeSubdirectories = false,
				NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size
			};
			_fsw.Error += (_, _) => Volatile.Write(ref _downloadsDirty, 1);
			_fsw.Changed += (_, e) => Volatile.Write(ref _downloadsDirty, 1);
			_fsw.Created += delegate(object s, FileSystemEventArgs e)
			{
				Volatile.Write(ref _downloadsDirty, 1);
				OnFile(e.FullPath);
			};
			_fsw.Renamed += delegate(object s, RenamedEventArgs e)
			{
				Volatile.Write(ref _downloadsDirty, 1);
				if (string.IsNullOrEmpty(e.OldName) || FromTemp(e.OldFullPath))
				{
					OnFile(e.FullPath);
				}
			};
			_fsw.EnableRaisingEvents = true;
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private static bool IsPartialDownload(ReadOnlySpan<char> fileName)
	{
		ReadOnlySpan<char> extension = Path.GetExtension(fileName);
		foreach (string suffix in TempExt)
		{
			if (suffix != ".tmp" && extension.Equals(suffix, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private static bool IsTemp(string path)
	{
		if (string.IsNullOrEmpty(path))
		{
			return false;
		}
		string fileName = Path.GetFileName(path);
		if (!((ReadOnlySpan<string>)TempExt).Contains(Path.GetExtension(path).ToLowerInvariant()) && !fileName.StartsWith("~"))
		{
			return fileName.StartsWith(".");
		}
		return true;
	}

	private static bool FromTemp(string old)
	{
		if (IsTemp(old))
		{
			return !Path.GetFileName(old).StartsWith("~");
		}
		return false;
	}

	private void OnFile(string path)
	{
		if (!Settings.Current.ShowDownloads || IsTemp(path))
		{
			return;
		}
		string name = Path.GetFileName(path);
		Application.Current.Dispatcher.InvokeAsync((Func<Task>)async delegate
		{
			lock (_recent)
			{
				if (_recent.TryGetValue(path, out var value) && (DateTime.Now - value).TotalSeconds < 8.0)
				{
					return;
				}
				_recent[path] = DateTime.Now;
			}
			await Task.Delay(1200);
			bool flag;
			try
			{
				FileInfo fileInfo = new FileInfo(path);
				if (!fileInfo.Exists)
				{
					return;
				}
				flag = fileInfo.Length == 0;
			}
			catch
			{
				return;
			}
			if (flag)
			{
				lock (_recent)
				{
					_recent.Remove(path);
					return;
				}
			}
			this.DownloadFinished?.Invoke(name, path);
		});
	}
}
