using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Win32;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace VisualWinda;

public sealed class CallWatcher
{
	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(2L)
	};

	public static MediaUse Fake;

	private string _key = "";

	private bool _busy;

	private readonly Dictionary<string, DateTime> _seen = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

	private static readonly string[] CallApps = new string[8] { "Discord", "Telegram", "Zoom", "Teams", "Skype", "WhatsApp", "Viber", "Slack" };

	private static readonly string[] Ignore = new string[15]
	{
		"VisualWinda", "AquaWindowsBridge", "nvcontainer", "audiodg", "SoundRecorder", "Voicemod", "NVIDIA Broadcast", "NvBroadcast", "svchost", "SteelSeries",
		"Sonar", "Krisp", "RTKAudio", "obs64", "obs32"
	};

	public MediaUse Current { get; private set; }

	public List<MediaUse> All { get; private set; } = new List<MediaUse>();


	public event Action Changed;

	public CallWatcher()
	{
		_t.Tick += delegate
		{
			Poll();
		};
		_t.Start();
		Poll();
	}

	private async void Poll()
	{
		if (_busy)
		{
			return;
		}
		_busy = true;
		try
		{
			List<MediaUse> source = new List<MediaUse>();
			if (Settings.Current.CallIsland)
			{
				List<MediaUse> found = await Task.Run(delegate
				{
					List<MediaUse> list2 = new List<MediaUse>();
					try
					{
						Scan("microphone", list2, mic: true);
						Scan("webcam", list2, mic: false);
					}
					catch
					{
					}
					try
					{
						list2.AddRange(AudioCapture());
					}
					catch (Exception ex2)
					{
						Log.Write("calls audio: " + ex2.Message);
					}
					return list2;
				});
				DateTime now = DateTime.Now;
				foreach (MediaUse item in found)
				{
					if (item.Since == default(DateTime))
					{
						item.Since = (_seen.TryGetValue(item.App, out var value) ? value : now);
					}
					_seen[item.App] = ((_seen.TryGetValue(item.App, out var value2) && value2 < item.Since) ? value2 : item.Since);
				}
				foreach (string item2 in _seen.Keys.Where((string k) => !found.Any((MediaUse u) => u.App.Equals(k, StringComparison.OrdinalIgnoreCase))).ToList())
				{
					_seen.Remove(item2);
				}
				source = found;
			}
			List<MediaUse> source2 = (All = (from g in source.GroupBy<MediaUse, string>((MediaUse u) => u.App, StringComparer.OrdinalIgnoreCase)
				select new MediaUse
				{
					App = g.Key,
					Path = g.FirstOrDefault((MediaUse x) => x.Path != null)?.Path,
					Mic = g.Any((MediaUse x) => x.Mic),
					Camera = g.Any((MediaUse x) => x.Camera),
					Since = g.Min((MediaUse x) => x.Since)
				} into u
				orderby (!CallApps.Any((string c) => u.App.Contains(c, StringComparison.OrdinalIgnoreCase))) ? 1 : 0, u.Since
				select u).ToList());
			MediaUse mediaUse = source2.FirstOrDefault() ?? Fake;
			string text = ((mediaUse == null) ? "" : (mediaUse.App + mediaUse.Mic + mediaUse.Camera));
			Current = mediaUse;
			if (text != _key)
			{
				_key = text;
				this.Changed?.Invoke();
			}
		}
		catch (Exception ex)
		{
			Log.Write("calls: " + ex.Message);
		}
		finally
		{
			_busy = false;
		}
	}

	private static List<MediaUse> AudioCapture()
	{
		List<MediaUse> list = new List<MediaUse>();
		using MMDeviceEnumerator mMDeviceEnumerator = new MMDeviceEnumerator();
		foreach (MMDevice item in mMDeviceEnumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
		{
			try
			{
				AudioSessionManager audioSessionManager = item.AudioSessionManager;
				try
				{
					audioSessionManager.RefreshSessions();
				}
				catch
				{
				}
				SessionCollection sessions = audioSessionManager.Sessions;
				for (int i = 0; i < sessions.Count; i++)
				{
					AudioSessionControl audioSessionControl = sessions[i];
					try
					{
						if (audioSessionControl.State != AudioSessionState.AudioSessionStateActive || audioSessionControl.IsSystemSoundsSession)
						{
							continue;
						}
						int getProcessID = (int)audioSessionControl.GetProcessID;
						if (getProcessID <= 0 || getProcessID == Environment.ProcessId)
						{
							continue;
						}
						string path = null;
						string name;
						try
						{
							using Process process = Process.GetProcessById(getProcessID);
							name = process.ProcessName;
							try
							{
								path = process.MainModule?.FileName;
							}
							catch
							{
							}
						}
						catch
						{
							goto end_IL_0056;
						}
						if (!Ignore.Any((string x) => name.Contains(x, StringComparison.OrdinalIgnoreCase)) && !AliceMic(name, path))
						{
							list.Add(new MediaUse
							{
								App = Nice(name),
								Path = path,
								Mic = true
							});
						}
						end_IL_0056:;
					}
					catch
					{
					}
				}
			}
			catch
			{
			}
			finally
			{
				item.Dispose();
			}
		}
		return list;
	}

	private static string Nice(string name)
	{
		switch (name.ToLowerInvariant())
		{
		case "vesktop":
		case "vencord":
		case "discord":
		case "discordptb":
		case "discordcanary":
			return "Discord";
		case "ayugram":
		case "kotatogram":
		case "telegram":
		case "64gram":
		case "materialgram":
			return "Telegram";
		case "zoom":
			return "Zoom";
		case "chrome":
			return "Chrome";
		case "msedge":
			return "Edge";
		case "firefox":
			return "Firefox";
		case "ms-teams":
		case "teams":
			return "Teams";
		case "whatsapp.root":
		case "whatsapp":
			return "WhatsApp";
		default:
			return name;
		}
	}

	private static bool AliceMic(string name, string path)
	{
		if (!string.Equals(name, "browser", StringComparison.OrdinalIgnoreCase))
		{
			return path?.Contains("\\YandexBrowser\\", StringComparison.OrdinalIgnoreCase) ?? false;
		}
		return true;
	}

	private static bool Running(string path)
	{
		try
		{
			Process[] processesByName = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(path));
			Process[] array = processesByName;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].Dispose();
			}
			return processesByName.Length != 0;
		}
		catch
		{
			return true;
		}
	}

	private static void Scan(string cap, List<MediaUse> list, bool mic)
	{
		string name2 = "Software\\Microsoft\\Windows\\CurrentVersion\\CapabilityAccessManager\\ConsentStore\\" + cap;
		using (RegistryKey registryKey = Registry.CurrentUser.OpenSubKey(name2))
		{
			if (registryKey == null)
			{
				return;
			}
			string[] subKeyNames;
			using (RegistryKey registryKey2 = registryKey.OpenSubKey("NonPackaged"))
			{
				if (registryKey2 != null)
				{
					subKeyNames = registryKey2.GetSubKeyNames();
					foreach (string text in subKeyNames)
					{
						string path2 = text.Replace('#', '\\');
						string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path2);
						fileNameWithoutExtension = Nice(fileNameWithoutExtension);
						using RegistryKey k2 = registryKey2.OpenSubKey(text);
						Check(k2, fileNameWithoutExtension, path2);
					}
				}
			}
			subKeyNames = registryKey.GetSubKeyNames();
			foreach (string text2 in subKeyNames)
			{
				if (text2 == "NonPackaged")
				{
					continue;
				}
				using RegistryKey k3 = registryKey.OpenSubKey(text2);
				string text3 = text2.Split('_')[0];
				if (text3.Contains('.'))
				{
					text3 = text3.Split('.').Last();
				}
				if (text3.Equals("WindowsCamera", StringComparison.OrdinalIgnoreCase))
				{
					text3 = "Камера";
				}
				Check(k3, text3, null);
			}
		}
		void Check(RegistryKey k, string name, string path)
		{
			if (k != null)
			{
				object value = k.GetValue("LastUsedTimeStop");
				object value2 = k.GetValue("LastUsedTimeStart");
				if (value is long num && num == 0L && value2 is long num2 && num2 > 0 && !Ignore.Any((string i) => name.Contains(i, StringComparison.OrdinalIgnoreCase)) && (!mic || !AliceMic(name, path)))
				{
					DateTime dateTime;
					try
					{
						dateTime = DateTime.FromFileTime(num2);
					}
					catch
					{
						dateTime = DateTime.Now;
					}
					if (!((DateTime.Now - dateTime).TotalHours > 12.0) && !(dateTime > DateTime.Now.AddMinutes(5.0)) && !(dateTime < DateTime.Now.AddMilliseconds(-Environment.TickCount64)) && (path == null || Running(path)))
					{
						list.Add(new MediaUse
						{
							App = name,
							Path = path,
							Mic = mic,
							Camera = !mic,
							Since = dateTime
						});
					}
				}
			}
		}
	}
}
