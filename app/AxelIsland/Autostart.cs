using System;
using Microsoft.Win32;

namespace AxelIsland;

public static class Autostart
{
	private const string Key = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	public const string Arg = "--autorun";

	private static string Line => "\"" + Environment.ProcessPath + "\" --autorun";

	public static bool DisabledByUser
	{
		get
		{
			try
			{
				using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run");
				return registryKey?.GetValue("AxelIsland") is byte[] array && array.Length != 0 && (array[0] & 1) == 1;
			}
			catch
			{
				return false;
			}
		}
	}

	public static string Describe()
	{
		string value;
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
			value = ((!(registryKey?.GetValue("AxelIsland") is string text)) ? "записи в Windows нет" : ((text == Line) ? "запись в Windows на месте" : ("запись в Windows другая: " + text)));
		}
		catch (Exception ex)
		{
			value = "запись не прочитать: " + ex.Message;
		}
		return $"в настройках {(Settings.Current.Autostart ? "включён" : "выключен")} · {value}{(DisabledByUser ? " · выключен в Диспетчере задач" : "")} · {(Elevated.TaskExists ? "есть задача с правами" : "без прав администратора")}";
	}

	public static void Apply(bool on, bool byUser = false, string executable = null)
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey(Key);
			if (registryKey == null)
			{
				return;
			}
			if (on)
			{
				registryKey.SetValue("AxelIsland", executable == null ? Line : "\"" + executable + "\" " + Arg);
			}
			else
			{
				registryKey.DeleteValue("AxelIsland", throwOnMissingValue: false);
			}
			if (!(on && byUser))
			{
				return;
			}
			using RegistryKey registryKey2 = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run", writable: true);
			if (registryKey2?.GetValue("AxelIsland") is byte[] array && array.Length != 0 && array[0] != 2)
			{
				registryKey2.SetValue("AxelIsland", new byte[12]
				{
					2, 0, 0, 0, 0, 0, 0, 0, 0, 0,
					0, 0
				}, RegistryValueKind.Binary);
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}
}
