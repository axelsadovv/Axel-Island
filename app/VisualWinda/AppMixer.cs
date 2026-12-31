using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace VisualWinda;

public static class AppMixer
{
	public sealed class Entry
	{
		public string Key;

		public string Name;

		public string Path;

		public float Volume;

		public bool Muted;

		public List<AudioSessionControl> Sessions = new List<AudioSessionControl>();
	}

	private static readonly string[] Skip = new string[4] { "VisualWinda", "audiodg", "ShellExperienceHost", "SystemSettings" };

	public static List<Entry> List()
	{
		Dictionary<string, Entry> dictionary = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
		try
		{
			using MMDeviceEnumerator mMDeviceEnumerator = new MMDeviceEnumerator();
			SessionCollection sessions = mMDeviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia).AudioSessionManager.Sessions;
			for (int i = 0; i < sessions.Count; i++)
			{
				AudioSessionControl audioSessionControl = sessions[i];
				try
				{
					if (audioSessionControl.IsSystemSoundsSession || audioSessionControl.State == AudioSessionState.AudioSessionStateExpired)
					{
						continue;
					}
					int getProcessID = (int)audioSessionControl.GetProcessID;
					if (getProcessID == 0)
					{
						continue;
					}
					Process processById;
					try
					{
						processById = Process.GetProcessById(getProcessID);
					}
					catch
					{
						goto end_IL_0034;
					}
					string pname = processById.ProcessName;
					if (Skip.Any((string x) => pname.Equals(x, StringComparison.OrdinalIgnoreCase)))
					{
						continue;
					}
					if (!dictionary.TryGetValue(pname, out var value))
					{
						string text = null;
						string text2 = null;
						try
						{
							text = processById.MainModule?.FileName;
							text2 = ((text != null) ? FileVersionInfo.GetVersionInfo(text).FileDescription : null);
						}
						catch
						{
						}
						if (string.IsNullOrWhiteSpace(text2) || text2.Length > 28)
						{
							text2 = Friendly(pname);
						}
						value = new Entry
						{
							Key = pname,
							Name = text2,
							Path = text,
							Volume = audioSessionControl.SimpleAudioVolume.Volume,
							Muted = audioSessionControl.SimpleAudioVolume.Mute
						};
						dictionary[pname] = value;
					}
					value.Sessions.Add(audioSessionControl);
					end_IL_0034:;
				}
				catch
				{
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("mixer: " + ex.Message);
		}
		return dictionary.Values.OrderBy((Entry e) => e.Name).ToList();
	}

	private static string Friendly(string p)
	{
		switch (p.ToLowerInvariant())
		{
		case "chrome":
			return "Chrome";
		case "msedge":
			return "Edge";
		case "firefox":
			return "Firefox";
		case "browser":
			return "Яндекс Браузер";
		case "telegram":
			return "Telegram";
		case "discord":
			return "Discord";
		case "steam":
		case "steamwebhelper":
			return "Steam";
		case "spotify":
			return "Spotify";
		default:
		{
			char reference = char.ToUpper(p[0]);
			return string.Concat(new ReadOnlySpan<char>(ref reference), p.Substring(1));
		}
		}
	}

	public static void Set(Entry e, float v)
	{
		foreach (AudioSessionControl session in e.Sessions)
		{
			try
			{
				session.SimpleAudioVolume.Volume = Math.Clamp(v, 0f, 1f);
				if (v > 0f && session.SimpleAudioVolume.Mute)
				{
					session.SimpleAudioVolume.Mute = false;
				}
			}
			catch
			{
			}
		}
		e.Volume = v;
	}

	public static void ToggleMute(Entry e)
	{
		bool flag = !e.Muted;
		foreach (AudioSessionControl session in e.Sessions)
		{
			try
			{
				session.SimpleAudioVolume.Mute = flag;
			}
			catch
			{
			}
		}
		e.Muted = flag;
	}
}
