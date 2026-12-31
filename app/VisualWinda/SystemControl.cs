using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Win32;
using NAudio.CoreAudioApi;
using Windows.Devices.Radios;
using Windows.Networking.Connectivity;

namespace VisualWinda;

public static class SystemControl
{
	private static readonly string[] VpnWords = new string[18]
	{
		"tap", "tun", "wintun", "wireguard", "vpn", "sing-box", "singbox", "happ", "outline", "openvpn",
		"amnezia", "xray", "v2ray", "hiddify", "nekoray", "clash", "proton", "nord"
	};

	private static async Task<Radio> GetRadio(RadioKind kind)
	{
		try
		{
			if (await Radio.RequestAccessAsync() != RadioAccessStatus.Allowed)
			{
				return null;
			}
			return (await Radio.GetRadiosAsync()).FirstOrDefault((Radio r) => r.Kind == kind);
		}
		catch
		{
			return null;
		}
	}

	public static async Task<bool?> GetRadioOn(RadioKind kind)
	{
		Radio radio = await GetRadio(kind);
		return (radio == null) ? null : new bool?(radio.State == RadioState.On);
	}

	public static async Task<bool?> ToggleRadio(RadioKind kind)
	{
		Radio radio = await GetRadio(kind);
		if (radio == null)
		{
			ScreenTools.Open((kind == RadioKind.WiFi) ? "ms-settings:network-wifi" : "ms-settings:bluetooth");
			return null;
		}
		RadioState target = ((radio.State != RadioState.On) ? RadioState.On : RadioState.Off);
		if (await radio.SetStateAsync(target) != RadioAccessStatus.Allowed)
		{
			ScreenTools.Open((kind == RadioKind.WiFi) ? "ms-settings:network-wifi" : "ms-settings:bluetooth");
			return null;
		}
		return target == RadioState.On;
	}

	public static string WifiName()
	{
		try
		{
			ConnectionProfile internetConnectionProfile = NetworkInformation.GetInternetConnectionProfile();
			if (internetConnectionProfile == null)
			{
				return null;
			}
			if (internetConnectionProfile.IsWlanConnectionProfile)
			{
				string text = internetConnectionProfile.WlanConnectionProfileDetails?.GetConnectedSsid();
				return string.IsNullOrEmpty(text) ? internetConnectionProfile.ProfileName : text;
			}
			if (internetConnectionProfile.IsWwanConnectionProfile)
			{
				return "Мобильная сеть";
			}
			return "Кабель";
		}
		catch
		{
			return null;
		}
	}

	public static bool VpnActive(out string kind)
	{
		kind = null;
		try
		{
			NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
			foreach (NetworkInterface networkInterface in allNetworkInterfaces)
			{
				if (networkInterface.OperationalStatus == OperationalStatus.Up)
				{
					string d = (networkInterface.Description + " " + networkInterface.Name).ToLowerInvariant();
					if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Ppp || VpnWords.Any((string w) => d.Contains(w)))
					{
						kind = networkInterface.Name;
						return true;
					}
				}
			}
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings");
			if (registryKey?.GetValue("ProxyEnable") is int num && num == 1)
			{
				kind = "прокси";
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	public static AppEntry VpnApp()
	{
		string vpnApp = Settings.Current.VpnApp;
		if (!string.IsNullOrWhiteSpace(vpnApp))
		{
			if (File.Exists(vpnApp))
			{
				return new AppEntry
				{
					Name = Path.GetFileNameWithoutExtension(vpnApp),
					Path = vpnApp
				};
			}
			AppEntry appEntry = Hub.Apps.Search(vpnApp).FirstOrDefault();
			if (appEntry != null)
			{
				return appEntry;
			}
		}
		string[] obj = new string[48]
		{
			"Happ", "Hiddify", "Amnezia", "AmneziaVPN", "AmneziaWG", "v2rayN", "v2RayTun", "Nekoray", "Nekobox", "Throne",
			"Karing", "Clash Verge", "Clash for Windows", "FlClash", "Mihomo", "Hysteria", "sing-box", "Outline", "WireGuard", "OpenVPN",
			"Proton VPN", "NordVPN", "ExpressVPN", "Surfshark", "Windscribe", "AdGuard VPN", "Kaspersky VPN", "Planet VPN", "Psiphon", "Lantern",
			"Cloudflare WARP", "1.1.1.1", "Hotspot Shield", "TunnelBear", "CyberGhost", "Mullvad", "Private Internet Access", "PIA", "Hide.me", "Urban VPN",
			"VPN Unlimited", "X-VPN", "iTop VPN", "Betternet", "Invisible Man", "Red Shield", "VPN Satoshi", "Turbo VPN"
		};
		List<AppEntry> all = Hub.Apps.All;
		string[] array = obj;
		foreach (string i in array)
		{
			AppEntry appEntry2 = all.FirstOrDefault((AppEntry x) => x.Name != null && Word(x.Name, i) && !Junk(x.Name));
			if (appEntry2 != null)
			{
				return appEntry2;
			}
		}
		return all.FirstOrDefault((AppEntry x) => x.Name != null && (Word(x.Name, "VPN") || x.Name.EndsWith("VPN", StringComparison.OrdinalIgnoreCase) || Word(x.Name, "ВПН")) && !Junk(x.Name));
		static bool Junk(string name)
		{
			return Regex.IsMatch(name, "uninstall|удал|readme|help|справк|website|сайт", RegexOptions.IgnoreCase);
		}
		static bool Word(string name, string w)
		{
			return Regex.IsMatch(name, "(^|[^\\p{L}\\p{N}])" + Regex.Escape(w) + "($|[^\\p{L}\\p{N}])", RegexOptions.IgnoreCase);
		}
	}

	public static void OpenVpn()
	{
		AppEntry appEntry = VpnApp();
		if (appEntry != null)
		{
			Hub.Island.Collapse();
			AppIndex.Launch(appEntry.Path);
		}
		else
		{
			Hub.Island.OpenSettings("vpn");
		}
	}

	public static (string name, bool muted)? Mic()
	{
		try
		{
			using MMDeviceEnumerator mMDeviceEnumerator = new MMDeviceEnumerator();
			MMDevice defaultAudioEndpoint = mMDeviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Console);
			return (defaultAudioEndpoint.FriendlyName, defaultAudioEndpoint.AudioEndpointVolume.Mute);
		}
		catch
		{
			return null;
		}
	}

	public static bool? ToggleMic()
	{
		try
		{
			using MMDeviceEnumerator mMDeviceEnumerator = new MMDeviceEnumerator();
			MMDevice defaultAudioEndpoint = mMDeviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Console);
			defaultAudioEndpoint.AudioEndpointVolume.Mute = !defaultAudioEndpoint.AudioEndpointVolume.Mute;
			return defaultAudioEndpoint.AudioEndpointVolume.Mute;
		}
		catch
		{
			return null;
		}
	}

	public static string OutputName()
	{
		try
		{
			using MMDeviceEnumerator mMDeviceEnumerator = new MMDeviceEnumerator();
			return mMDeviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia).FriendlyName;
		}
		catch
		{
			return "Звук";
		}
	}

	[DllImport("user32.dll")]
	private static extern bool LockWorkStation();

	[DllImport("powrprof.dll")]
	private static extern bool SetSuspendState(bool hibernate, bool force, bool wakeupEventsDisabled);

	public static void Lock()
	{
		LockWorkStation();
	}

	public static void Sleep()
	{
		SetSuspendState(hibernate: false, force: false, wakeupEventsDisabled: false);
	}

	public static void Restart()
	{
		Process.Start(new ProcessStartInfo("shutdown", "/r /t 0")
		{
			CreateNoWindow = true,
			UseShellExecute = false
		});
	}

	public static void Shutdown()
	{
		Process.Start(new ProcessStartInfo("shutdown", "/s /t 0")
		{
			CreateNoWindow = true,
			UseShellExecute = false
		});
	}

	public static void ShowDesktop()
	{
		Native.SendKeys(91, 68);
	}

	[DllImport("user32.dll")]
	private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

	public static void MonitorOff(IntPtr own = 0)
	{
		PostMessage((own != IntPtr.Zero) ? own : ((IntPtr)65535), 274u, (IntPtr)61808, (IntPtr)2);
	}
}
