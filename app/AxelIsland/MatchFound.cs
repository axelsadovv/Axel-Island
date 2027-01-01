using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;

namespace AxelIsland;

public static class MatchFound
{
	private struct FLASHWINFO
	{
		public uint cbSize;

		public IntPtr hwnd;

		public uint dwFlags;

		public uint uCount;

		public uint dwTimeout;
	}

	private const int HSHELL_FLASH = 32774;

	private static readonly HashSet<int> _seenFg = new HashSet<int>();

	private static int _lastFgPid;

	private static readonly Dictionary<string, DateTime> _last = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, string> Games = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["cs2"] = "Counter-Strike 2",
		["csgo"] = "Counter-Strike",
		["dota2"] = "Dota 2",
		["VALORANT-Win64-Shipping"] = "Valorant",
		["RiotClientServices"] = "Valorant",
		["LeagueClientUx"] = "League of Legends",
		["LeagueClient"] = "League of Legends",
		["project8"] = "Deadlock",
		["deadlock"] = "Deadlock",
		["r5apex"] = "Apex Legends",
		["r5apex_dx12"] = "Apex Legends",
		["FortniteClient-Win64-Shipping"] = "Fortnite",
		["TslGame"] = "PUBG",
		["RainbowSix"] = "Rainbow Six Siege",
		["RainbowSix_Vulkan"] = "Rainbow Six Siege",
		["Overwatch"] = "Overwatch 2",
		["Marvel-Win64-Shipping"] = "Marvel Rivals",
		["cod"] = "Call of Duty",
		["tf_win64"] = "Team Fortress 2",
		["Standoff2"] = "Standoff 2",
		["Warface"] = "Warface",
		["aces"] = "War Thunder",
		["WorldOfTanks"] = "Мир танков",
		["Tanki"] = "Мир танков"
	};

	public static int TestPid;

	public static int Msg { get; private set; } = -1;


	[DllImport("user32.dll")]
	private static extern bool RegisterShellHookWindow(IntPtr h);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int RegisterWindowMessage(string s);

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);

	[DllImport("user32.dll")]
	private static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(IntPtr h);

	[DllImport("user32.dll")]
	private static extern bool ShowWindow(IntPtr h, int cmd);

	[DllImport("user32.dll")]
	private static extern bool IsIconic(IntPtr h);

	[DllImport("user32.dll")]
	private static extern bool IsWindow(IntPtr h);

	public static string NiceName(string proc)
	{
		if (proc == null || !Games.TryGetValue(proc, out var value))
		{
			return null;
		}
		return value;
	}

	public static void Init(IntPtr hwnd)
	{
		try
		{
			Msg = RegisterWindowMessage("SHELLHOOK");
			RegisterShellHookWindow(hwnd);
			DispatcherTimer dispatcherTimer = new DispatcherTimer();
			dispatcherTimer.Interval = TimeSpan.FromSeconds(2L);
			dispatcherTimer.Tick += delegate
			{
				try
				{
					GetWindowThreadProcessId(GetForegroundWindow(), out var pid);
					if (pid == 0 || pid == _lastFgPid)
					{
						return;
					}
					_lastFgPid = pid;
					using Process process = Process.GetProcessById(pid);
					if (Games.ContainsKey(process.ProcessName))
					{
						_seenFg.Add(pid);
					}
				}
				catch
				{
				}
			};
			dispatcherTimer.Start();
		}
		catch
		{
		}
	}

	public static void OnShell(IntPtr wParam, IntPtr lParam)
	{
		if ((wParam.ToInt64() & 0xFFFF) != 32774 || !Settings.Current.MatchFoundAlert)
		{
			return;
		}
		try
		{
			if (lParam == GetForegroundWindow())
			{
				return;
			}
			GetWindowThreadProcessId(lParam, out var pid);
			string value;
			if (pid == TestPid && TestPid != 0)
			{
				value = "Counter-Strike 2";
			}
			else
			{
				using Process process = Process.GetProcessById(pid);
				if (!Games.TryGetValue(process.ProcessName, out value))
				{
					return;
				}
				double num = 999.0;
				try
				{
					num = (DateTime.Now - process.StartTime).TotalSeconds;
				}
				catch
				{
				}
				if (num < 60.0 || !_seenFg.Contains(pid))
				{
					return;
				}
			}
			if (!_last.TryGetValue(value, out var value2) || !((DateTime.Now - value2).TotalSeconds < 25.0))
			{
				_last[value] = DateTime.Now;
				Show(value, lParam);
			}
		}
		catch
		{
		}
	}

	public static void DebugShow(string game)
	{
		Show(game, IntPtr.Zero);
	}

	private static void Show(string game, IntPtr win)
	{
		SystemSounds.Exclamation.Play();
		Hub.Island?.ShowActivity("\ue7fc", "#30D158", "Матч найден!", game, Open, 15.0, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[1] { ("В игру", Open, true) }, startled: false, urgent: true);
		if (App.TestMode)
		{
			try
			{
				File.AppendAllText(Path.Combine(Path.GetTempPath(), "axelisland_match.txt"), DateTime.Now.ToString("HH:mm:ss") + " match " + game + "\n");
			}
			catch
			{
			}
		}
		void Open()
		{
			if (IsWindow(win))
			{
				if (IsIconic(win))
				{
					ShowWindow(win, 9);
				}
				SetForegroundWindow(win);
			}
		}
	}

	[DllImport("user32.dll")]
	private static extern bool FlashWindowEx(ref FLASHWINFO fi);

	public static void DebugDemo()
	{
		Window window = new Window
		{
			Title = "Проверка: матч найден",
			Width = 320.0,
			Height = 120.0,
			ShowActivated = false,
			ShowInTaskbar = true,
			WindowStartupLocation = WindowStartupLocation.Manual,
			Left = 40.0,
			Top = 40.0,
			Content = new TextBlock
			{
				Text = "Окно-«игра» для проверки",
				Margin = new Thickness(16.0)
			}
		};
		window.Show();
		TestPid = Environment.ProcessId;
		IntPtr h = new WindowInteropHelper(window).Handle;
		DispatcherTimer timer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(2L)
		};
		timer.Tick += delegate
		{
			timer.Stop();
			FLASHWINFO fLASHWINFO = default(FLASHWINFO);
			fLASHWINFO.cbSize = (uint)Marshal.SizeOf<FLASHWINFO>();
			fLASHWINFO.hwnd = h;
			fLASHWINFO.dwFlags = 15u;
			fLASHWINFO.uCount = 5u;
			fLASHWINFO.dwTimeout = 0u;
			FLASHWINFO fi = fLASHWINFO;
			FlashWindowEx(ref fi);
		};
		timer.Start();
	}
}
