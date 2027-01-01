using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace AxelIsland;

public static class WifiList
{
	public static string Why { get; private set; }

	static WifiList()
	{
		try
		{
			Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
		}
		catch
		{
		}
	}

	private static async Task<string> Netsh(string args)
	{
		_ = 1;
		try
		{
			Encoding standardOutputEncoding;
			try
			{
				standardOutputEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
			}
			catch
			{
				standardOutputEncoding = Encoding.UTF8;
			}
			ProcessStartInfo startInfo = new ProcessStartInfo("netsh", args)
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				StandardOutputEncoding = standardOutputEncoding
			};
			Process p = Process.Start(startInfo);
			try
			{
				string outp = await p.StandardOutput.ReadToEndAsync();
				await Task.Run(() => p.WaitForExit(8000));
				return outp;
			}
			finally
			{
				if (p != null)
				{
					((IDisposable)p).Dispose();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			return "";
		}
	}

	private static string After(string line)
	{
		int num = line.IndexOf(':');
		if (num >= 0)
		{
			return line.Substring(num + 1).Trim();
		}
		return "";
	}

	public static async Task<List<WifiNet>> Scan()
	{
		string text = await Netsh("wlan show networks mode=bssid");
		if (string.IsNullOrWhiteSpace(text) || !text.Contains("SSID"))
		{
			return null;
		}
		HashSet<string> saved = await SavedProfiles();
		string text2 = await Current();
		List<WifiNet> list = new List<WifiNet>();
		WifiNet wifiNet = null;
		string[] array = text.Split('\n');
		for (int i = 0; i < array.Length; i++)
		{
			string text3 = array[i].Trim();
			if (text3.StartsWith("SSID", StringComparison.OrdinalIgnoreCase))
			{
				string text4 = After(text3);
				wifiNet = new WifiNet
				{
					Ssid = text4,
					Saved = saved.Contains(text4),
					Connected = (text4 == text2)
				};
				if (!string.IsNullOrEmpty(text4))
				{
					list.Add(wifiNet);
				}
			}
			else
			{
				if (wifiNet == null)
				{
					continue;
				}
				string text5 = After(text3);
				if (text5.EndsWith("%") && int.TryParse(text5.TrimEnd('%').Trim(), out var result))
				{
					wifiNet.Signal = Math.Max(wifiNet.Signal, result);
				}
				else if (text5.Contains("WPA") || text5.Contains("WEP"))
				{
					wifiNet.Secured = true;
					if (text5.Contains("WPA3"))
					{
						wifiNet.Wpa3 = true;
					}
				}
			}
		}
		return (from n in list
			group n by n.Ssid into g
			select g.OrderByDescending((WifiNet n) => n.Signal).First() into n
			orderby n.Connected descending, n.Signal descending
			select n).ToList();
	}

	private static async Task<string> Current()
	{
		return CurrentFrom(await Netsh("wlan show interfaces")) ?? SystemControl.WifiName();
	}

	public static string CurrentFrom(string text)
	{
		string[] array = (text ?? "").Split('\n');
		for (int i = 0; i < array.Length; i++)
		{
			string text2 = array[i].Trim();
			if (text2.StartsWith("SSID", StringComparison.OrdinalIgnoreCase) && text2.Contains(':'))
			{
				string text3 = After(text2);
				if (text3 != null && text3.Length > 0)
				{
					return text3;
				}
			}
		}
		return null;
	}

	private static async Task<HashSet<string>> SavedProfiles()
	{
		HashSet<string> set = new HashSet<string>();
		string[] array = (await Netsh("wlan show profiles")).Split('\n');
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Contains(':') && (text.StartsWith("Все", StringComparison.OrdinalIgnoreCase) || text.StartsWith("All User", StringComparison.OrdinalIgnoreCase)))
			{
				string text2 = After(text);
				if (text2.Length > 0)
				{
					set.Add(text2);
				}
			}
		}
		return set;
	}

	private static uint FailCode(string ssid)
	{
		try
		{
			using EventLogReader eventLogReader = new EventLogReader(new EventLogQuery("Microsoft-Windows-WLAN-AutoConfig/Operational", PathType.LogName, "*[System[(EventID=8002 or EventID=11006) and TimeCreated[timediff(@SystemTime) <= 60000]]]")
			{
				ReverseDirection = true
			});
			for (int i = 0; i < 10; i++)
			{
				using EventRecord eventRecord = eventLogReader.ReadEvent();
				if (eventRecord == null)
				{
					break;
				}
				string text = eventRecord.ToXml();
				if (text.Contains(SecurityElement.Escape(ssid)))
				{
					Match match = Regex.Match(text, "Name=['\"]ReasonCode['\"]>(\\d+)<");
					if (match.Success && uint.TryParse(match.Groups[1].Value, out var result) && result != 0)
					{
						return result;
					}
				}
				continue;
			}
		}
		catch (Exception ex)
		{
			Log.Write("wifi reason: " + ex.Message);
		}
		return 0u;
	}

	public static string WhyText(uint code, bool typedPassword)
	{
		if (code == 294917 || code == 294927 || code == 294932)
		{
			return "Пароль не подошёл, проверьте его";
		}
		if (!typedPassword)
		{
			if (code == 0)
			{
				return "Не подключилось. Попробуйте ещё раз или подойдите ближе к роутеру";
			}
			return "Роутер не ответил. Подойдите ближе или перезагрузите его";
		}
		return "Не подключилось. Проверьте пароль или подойдите ближе к роутеру";
	}

	public static async Task<bool> Connect(WifiNet net, string password)
	{
		string tmp = null;
		Why = null;
		if (!net.Saved && net.Secured && (password ?? "").Length < 8)
		{
			Why = "Пароль от Wi-Fi не короче 8 символов";
			return false;
		}
		try
		{
			if (!net.Saved)
			{
				string value = string.Concat(from b in Encoding.UTF8.GetBytes(net.Ssid)
					select b.ToString("X2"));
				string value2 = SecurityElement.Escape(net.Ssid);
				string value3 = (net.Secured ? $"<authEncryption><authentication>{(net.Wpa3 ? "WPA3SAE" : "WPA2PSK")}</authentication><encryption>AES</encryption><useOneX>false</useOneX></authEncryption><sharedKey><keyType>passPhrase</keyType><protected>false</protected><keyMaterial>{SecurityElement.Escape(password ?? "")}</keyMaterial></sharedKey>" : "<authEncryption><authentication>open</authentication><encryption>none</encryption><useOneX>false</useOneX></authEncryption>");
				string contents = $"<?xml version=\"1.0\"?><WLANProfile xmlns=\"http://www.microsoft.com/networking/WLAN/profile/v1\"><name>{value2}</name><SSIDConfig><SSID><hex>{value}</hex><name>{value2}</name></SSID></SSIDConfig><connectionType>ESS</connectionType><connectionMode>auto</connectionMode><MSM><security>{value3}</security></MSM></WLANProfile>";
				tmp = Path.Combine(Path.GetTempPath(), "axelisland-wifi-" + Guid.NewGuid().ToString("N") + ".xml");
				File.WriteAllText(tmp, contents, Encoding.UTF8);
				await Netsh("wlan add profile filename=\"" + tmp + "\" user=current");
			}
			await Netsh($"wlan connect name=\"{net.Ssid}\" ssid=\"{net.Ssid}\"");
			for (int i = 0; i < 15; i++)
			{
				await Task.Delay(1000);
				if (await Current() == net.Ssid)
				{
					return true;
				}
			}
			Why = WhyText(await Task.Run(() => FailCode(net.Ssid)), !net.Saved && net.Secured);
			if (!net.Saved)
			{
				await Netsh("wlan delete profile name=\"" + net.Ssid + "\"");
			}
			return false;
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			Why = WhyText(0u, typedPassword: false);
			return false;
		}
		finally
		{
			try
			{
				if (tmp != null)
				{
					File.Delete(tmp);
				}
			}
			catch
			{
			}
		}
	}
}
