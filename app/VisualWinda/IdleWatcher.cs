using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class IdleWatcher
{
	private struct LASTINPUTINFO
	{
		public uint cbSize;

		public uint dwTime;
	}

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(5L)
	};

	private StandByWindow _win;

	public Func<bool> Blocked;

	private bool _checking;

	private static DateTime _reqAt = DateTime.MinValue;

	private static bool _reqLast;

	private readonly List<StandByWindow> _all = new List<StandByWindow>();

	public event Action<bool> Shown;

	[DllImport("user32.dll")]
	private static extern bool GetLastInputInfo(ref LASTINPUTINFO i);

	public IdleWatcher()
	{
		_t.Tick += delegate
		{
			Check();
		};
		_t.Start();
	}

	public static double IdleSeconds()
	{
		LASTINPUTINFO lASTINPUTINFO = default(LASTINPUTINFO);
		lASTINPUTINFO.cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>();
		LASTINPUTINFO i = lASTINPUTINFO;
		if (!GetLastInputInfo(ref i))
		{
			return 0.0;
		}
		return (double)(Environment.TickCount - (int)i.dwTime) / 1000.0;
	}

	private async void Check()
	{
		int min = Settings.Current.StandByMinutes;
		if (min > 0 && _win == null && !_checking && !(Blocked?.Invoke() ?? false) && !(IdleSeconds() < (double)(min * 60)))
		{
			_checking = true;
			bool num = await Task.Run((Func<bool>)DisplayRequested);
			_checking = false;
			if (!num && _win == null && !(Blocked?.Invoke() ?? false) && !(IdleSeconds() < (double)(min * 60)))
			{
				Show();
			}
		}
	}

	[DllImport("powrprof.dll")]
	private static extern uint CallNtPowerInformation(int level, IntPtr inBuf, int inLen, out uint outBuf, int outLen);

	private static bool DisplayRequested()
	{
		try
		{
			if (CallNtPowerInformation(16, IntPtr.Zero, 0, out var outBuf, 4) == 0 && (outBuf & 2u) != 0)
			{
				return true;
			}
		}
		catch
		{
		}
		if (!GameMonitor.IsAdmin)
		{
			return false;
		}
		if ((DateTime.Now - _reqAt).TotalSeconds < 50.0)
		{
			return _reqLast;
		}
		_reqAt = DateTime.Now;
		_reqLast = false;
		try
		{
			using Process process = Process.Start(new ProcessStartInfo("powercfg.exe", "/requests")
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true
			});
			string text = process.StandardOutput.ReadToEnd();
			process.WaitForExit(4000);
			string text2 = null;
			string[] array = text.Split(new char[2] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < array.Length; i++)
			{
				string text3 = array[i].Trim();
				if (Regex.IsMatch(text3, "^[A-Z]+:$"))
				{
					text2 = text3;
				}
				else if ((text2 == "DISPLAY:" || text2 == "AWAYMODE:") && text3.StartsWith("[") && !text3.Contains("VisualWinda", StringComparison.OrdinalIgnoreCase))
				{
					_reqLast = true;
					break;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("powercfg: " + ex.Message);
		}
		return _reqLast;
	}

	public void Show()
	{
		if (_win != null)
		{
			return;
		}
		foreach (Screen item in Screen.AllScreens.OrderByDescending((Screen x) => x.Primary))
		{
			StandByWindow w = new StandByWindow(item);
			_all.Add(w);
			w.Closed += delegate
			{
				_all.Remove(w);
				foreach (StandByWindow item2 in _all.ToList())
				{
					item2.Exit();
				}
				if (_all.Count == 0 && _win != null)
				{
					_win = null;
					this.Shown?.Invoke(obj: false);
				}
			};
			w.Show();
		}
		_win = _all.FirstOrDefault();
		this.Shown?.Invoke(obj: true);
	}
}
