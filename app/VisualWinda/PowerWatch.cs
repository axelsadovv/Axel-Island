using System;
using System.Management;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class PowerWatch
{
	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(4L)
	};

	private bool? _online;

	private int _lastLowShown = 101;

	private ManagementEventWatcher _bright;

	public static bool HasBattery
	{
		get
		{
			PowerStatus powerStatus = SystemInformation.PowerStatus;
			if ((powerStatus.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0)
			{
				return powerStatus.BatteryLifePercent <= 1f;
			}
			return false;
		}
	}

	public void Start()
	{
		_t.Tick += delegate
		{
			Check();
		};
		if (HasBattery)
		{
			Check();
			_t.Start();
		}
		try
		{
			_bright = new ManagementEventWatcher(new ManagementScope("root\\WMI"), new EventQuery("SELECT * FROM WmiMonitorBrightnessEvent"));
			_bright.EventArrived += delegate(object s, EventArrivedEventArgs e)
			{
				try
				{
					int v = Convert.ToInt32(e.NewEvent["Brightness"]);
					System.Windows.Application.Current.Dispatcher.BeginInvoke((Action)delegate
					{
						ShowBrightness(v);
					});
				}
				catch
				{
				}
			};
			_bright.Start();
		}
		catch
		{
			_bright = null;
		}
	}

	public void Stop()
	{
		_t.Stop();
		try
		{
			_bright?.Stop();
			_bright?.Dispose();
		}
		catch
		{
		}
	}

	public static void ShowBrightness(int v, bool force = false)
	{
		if (force || Settings.Current.BrightnessOsd)
		{
			Hub.Island.ShowLevel((v < 34) ? "\uec8a" : "\ue706", "Яркость", (double)v / 100.0, v + "%");
		}
	}

	private void Check()
	{
		PowerStatus powerStatus = SystemInformation.PowerStatus;
		bool flag = powerStatus.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online;
		int num = (int)Math.Round(powerStatus.BatteryLifePercent * 100f);
		if (_online.HasValue && _online.Value != flag)
		{
			Show(flag ? "plug" : "unplug", num);
		}
		_online = flag;
		if (flag)
		{
			_lastLowShown = 101;
			return;
		}
		int[] array = new int[3] { 5, 10, 20 };
		foreach (int num2 in array)
		{
			if (num <= num2 && _lastLowShown > num2)
			{
				_lastLowShown = num2;
				Show("low", num);
				break;
			}
		}
	}

	public static void Show(string kind, int pct)
	{
		if (!Settings.Current.BatteryNotify)
		{
			return;
		}
		string glyph = Glyph(pct, kind == "plug");
		if (!(kind == "plug"))
		{
			if (kind == "unplug")
			{
				Hub.Island.ShowActivity(glyph, "#636366", "Работает от батареи", pct + "%");
			}
			else
			{
				Hub.Island.ShowActivity(glyph, (pct <= 10) ? "#FF453A" : "#FF9F0A", "Мало заряда", pct + "% · подключите зарядку", null, 5.0, force: true);
			}
		}
		else
		{
			PerchLayer.Instance?.Trigger(CatState.Joy);
			Hub.Island.ShowActivity(glyph, "#30D158", "Зарядка подключена", pct + "%" + ((pct >= 100) ? " · полностью заряжен" : ""));
		}
	}

	private static string Glyph(int pct, bool charging)
	{
		int num = Math.Clamp((int)Math.Round((double)pct / 10.0), 0, 10);
		if (!charging)
		{
			return ((char)(60320 + num)).ToString();
		}
		return ((char)(60331 + num)).ToString();
	}
}
