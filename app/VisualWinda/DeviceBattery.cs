using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Devices.Power;
using Windows.Gaming.Input;
using Windows.System.Power;

namespace VisualWinda;

public static class DeviceBattery
{
	public sealed record Item(string Name, int Percent, string Glyph, bool Charging = false);

	private const string BatKey = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";

	private const string ContainerKey = "System.Devices.ContainerId";

	private static readonly Dictionary<string, int> _warned = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	private static DispatcherTimer _t;

	private static bool _busy;

	private static bool _fake;

	public static List<Item> Current { get; private set; } = new List<Item>();


	public static event Action Changed;

	public static event Action<Item> Low;

	public static void Start()
	{
		if (_t == null)
		{
			_t = new DispatcherTimer
			{
				Interval = Perf.Slow(TimeSpan.FromSeconds(60L))
			};
			_t.Tick += delegate
			{
				RefreshAsync();
			};
			_t.Start();
			DispatcherTimer first = new DispatcherTimer
			{
				Interval = TimeSpan.FromSeconds(8L)
			};
			first.Tick += delegate
			{
				first.Stop();
				RefreshAsync();
			};
			first.Start();
		}
	}

	public static async Task RefreshAsync()
	{
		if (_busy || _fake)
		{
			return;
		}
		_busy = true;
		try
		{
			List<Item> list = await Task.Run((Func<Task<List<Item>>?>)ScanAsync);
			List<Item> list3 = list;
			list3.AddRange(await Task.Run((Func<Task<List<Item>>?>)SonyPads.Read));
			list.AddRange(Gamepads());
			list = (from g in list.GroupBy<Item, string>((Item i) => i.Name, StringComparer.OrdinalIgnoreCase)
				select g.OrderBy((Item i) => i.Percent).First()).OrderBy<Item, string>((Item i) => i.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
			bool num = list.Count != Current.Count || list.Where((Item x, int i) => x != Current[i]).Any();
			Current = list;
			if (num)
			{
				DeviceBattery.Changed?.Invoke();
			}
			foreach (Item item in list)
			{
				if (item.Charging)
				{
					_warned.Remove(item.Name);
					continue;
				}
				int num2 = ((item.Percent <= 10) ? 10 : ((item.Percent <= 20) ? 20 : 0));
				int value;
				if (num2 == 0)
				{
					if (item.Percent >= 30)
					{
						_warned.Remove(item.Name);
					}
				}
				else if (!_warned.TryGetValue(item.Name, out value) || value > num2)
				{
					_warned[item.Name] = num2;
					DeviceBattery.Low?.Invoke(item);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
		finally
		{
			_busy = false;
		}
	}

	private static async Task<List<Item>> ScanAsync()
	{
		List<Item> res = new List<Item>();
		Dictionary<Guid, string> connected = new Dictionary<Guid, string>();
		string[] aepProps = new string[2] { "System.Devices.Aep.IsConnected", "System.Devices.Aep.ContainerId" };
		string[] array = new string[2]
		{
			BluetoothDevice.GetDeviceSelectorFromPairingState(pairingState: true),
			BluetoothLEDevice.GetDeviceSelectorFromPairingState(pairingState: true)
		};
		bool flag = default(bool);
		foreach (string aqsFilter in array)
		{
			try
			{
				foreach (DeviceInformation item in await DeviceInformation.FindAllAsync(aqsFilter, aepProps, DeviceInformationKind.AssociationEndpoint))
				{
					int num;
					if (item.Properties.TryGetValue("System.Devices.Aep.IsConnected", out var value))
					{
						if (value is bool)
						{
							flag = (bool)value;
							num = 1;
						}
						else
						{
							num = 0;
						}
					}
					else
					{
						num = 0;
					}
					if (((uint)num & (flag ? 1u : 0u)) != 0 && !string.IsNullOrWhiteSpace(item.Name) && item.Properties.TryGetValue("System.Devices.Aep.ContainerId", out var value2) && value2 is Guid key && !connected.ContainsKey(key))
					{
						connected[key] = item.Name;
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write(ex);
			}
		}
		if (connected.Count == 0)
		{
			return res;
		}
		try
		{
			foreach (DeviceInformation item2 in await DeviceInformation.FindAllAsync("", new string[2] { "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2", "System.Devices.ContainerId" }, DeviceInformationKind.Device))
			{
				if (item2.Properties.TryGetValue("{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2", out var value3) && value3 != null && item2.Properties.TryGetValue("System.Devices.ContainerId", out var value4) && value4 is Guid key2 && connected.TryGetValue(key2, out var value5))
				{
					int num2;
					try
					{
						num2 = Convert.ToInt32(value3);
					}
					catch
					{
						continue;
					}
					if (num2 > 0 && num2 <= 100)
					{
						res.Add(new Item(value5, num2, GlyphFor(value5)));
					}
				}
			}
		}
		catch (Exception ex2)
		{
			Log.Write(ex2);
		}
		return res;
	}

	private static IEnumerable<Item> Gamepads()
	{
		List<Item> list = new List<Item>();
		try
		{
			foreach (RawGameController rawGameController in RawGameController.RawGameControllers)
			{
				if (!rawGameController.IsWireless)
				{
					continue;
				}
				BatteryReport batteryReport = rawGameController.TryGetBatteryReport();
				int? num = batteryReport?.RemainingCapacityInMilliwattHours;
				if (!num.HasValue)
				{
					continue;
				}
				int valueOrDefault = num.GetValueOrDefault();
				num = batteryReport.FullChargeCapacityInMilliwattHours;
				if (num.HasValue)
				{
					int valueOrDefault2 = num.GetValueOrDefault();
					if (valueOrDefault2 > 0)
					{
						string name = (string.IsNullOrWhiteSpace(rawGameController.DisplayName) ? "Геймпад" : rawGameController.DisplayName);
						bool charging = batteryReport.Status == BatteryStatus.Charging;
						list.Add(new Item(name, Math.Clamp((int)Math.Round((double)valueOrDefault * 100.0 / (double)valueOrDefault2), 1, 100), "\ue7fc", charging));
					}
				}
			}
		}
		catch
		{
		}
		return list;
	}

	public static string GlyphFor(string name)
	{
		string text = (name ?? "").ToLowerInvariant();
		if (text.Contains("mouse") || text.Contains("мыш") || text.Contains("mx ") || text.Contains("viper") || text.Contains("g pro") || text.Contains("deathadder"))
		{
			return "\ue962";
		}
		if (text.Contains("key") || text.Contains("клав") || text.Contains("kb"))
		{
			return "\ue765";
		}
		if (text.Contains("controller") || text.Contains("gamepad") || text.Contains("dualsense") || text.Contains("xbox") || text.Contains("геймпад"))
		{
			return "\ue7fc";
		}
		if (text.Contains("phone") || text.Contains("iphone") || text.Contains("galaxy s") || text.Contains("телефон"))
		{
			return "\ue8ea";
		}
		if (text.Contains("watch") || text.Contains("band"))
		{
			return "\ue916";
		}
		return "\ue7f6";
	}

	public static void DebugFake()
	{
		_t?.Stop();
		_fake = true;
		Current = new List<Item>
		{
			new Item("WH-1000XM5", 72, "\ue7f6"),
			new Item("Xbox Controller", 18, "\ue7fc"),
			new Item("MX Master 3S", 94, "\ue962")
		};
		DeviceBattery.Changed?.Invoke();
	}

	public static string Dump()
	{
		if (Current.Count != 0)
		{
			return string.Join("\n", Current.Select((Item i) => $"{i.Name}: {i.Percent}%{(i.Charging ? " (заряжается)" : "")}"));
		}
		return "ничего";
	}
}
