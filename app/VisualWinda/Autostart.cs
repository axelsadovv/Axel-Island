using System;
using Microsoft.Win32;

namespace VisualWinda;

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
				return registryKey?.GetValue("VisualWinda") is byte[] array && array.Length != 0 && (array[0] & 1) == 1;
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
			value = ((!(registryKey?.GetValue("VisualWinda") is string text)) ? "записи в Windows нет" : ((text == Line) ? "запись в Windows на месте" : ("запись в Windows другая: " + text)));
		}
		catch (Exception ex)
		{
			value = "запись не прочитать: " + ex.Message;
		}
		return $"в настройках {(Settings.Current.Autostart ? "включён" : "выключен")} · {value}{(DisabledByUser ? " · выключен в Диспетчере задач" : "")} · {(Elevated.TaskExists ? "есть задача с правами" : "без прав администратора")}";
	}

	public static void Apply(bool on, bool byUser = false)
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", writable: true);
			if (registryKey == null)
			{
				return;
			}
			if (on)
			{
				registryKey.SetValue("VisualWinda", Line);
			}
			else
			{
				registryKey.DeleteValue("VisualWinda", throwOnMissingValue: false);
			}
			if (!(on && byUser))
			{
				return;
			}
			using RegistryKey registryKey2 = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run", writable: true);
			if (registryKey2?.GetValue("VisualWinda") is byte[] array && array.Length != 0 && array[0] != 2)
			{
				registryKey2.SetValue("VisualWinda", new byte[12]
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
