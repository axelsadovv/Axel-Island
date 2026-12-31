using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace VisualWinda;

public static class BtList
{
	public static async Task<List<BtDevice>> Paired()
	{
		List<BtDevice> list = new List<BtDevice>();
		try
		{
			string[] props = new string[1] { "System.Devices.Aep.IsConnected" };
			string[] array = new string[2]
			{
				BluetoothDevice.GetDeviceSelectorFromPairingState(pairingState: true),
				BluetoothLEDevice.GetDeviceSelectorFromPairingState(pairingState: true)
			};
			bool flag = default(bool);
			for (int i = 0; i < array.Length; i++)
			{
				foreach (DeviceInformation d2 in await DeviceInformation.FindAllAsync(array[i], props, DeviceInformationKind.AssociationEndpoint))
				{
					if (string.IsNullOrWhiteSpace(d2.Name) || list.Any((BtDevice x) => x.Name == d2.Name))
					{
						continue;
					}
					int num;
					if (d2.Properties.TryGetValue("System.Devices.Aep.IsConnected", out var value))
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
					bool connected = (byte)((uint)num & (flag ? 1u : 0u)) != 0;
					list.Add(new BtDevice
					{
						Name = d2.Name,
						Id = d2.Id,
						Connected = connected
					});
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
		return (from d in list
			orderby d.Connected descending, d.Name
			select d).ToList();
	}
}
