using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using NAudio.CoreAudioApi;

namespace VisualWinda;

public static class PlayerVolume
{


	private static readonly MMDeviceEnumerator En = new MMDeviceEnumerator();

	private static string[] Keys(string sourceId)
	{
		if (string.IsNullOrEmpty(sourceId))
		{
			return Array.Empty<string>();
		}
		string text = sourceId.ToLowerInvariant();
		if (!text.Contains("spotify"))
		{
			if (!text.Contains("chrome"))
			{
				if (!text.Contains("msedge") && !text.Contains("edge"))
				{
					if (!text.Contains("firefox") && !(text == "308046b0af4a39cb"))
					{
						if (!text.Contains("opera"))
						{
							if (!text.Contains("yandex"))
							{
								if (!text.Contains("telegram"))
								{
									if (!text.Contains("ayugram") && !text.Contains("kotato") && !text.Contains("64gram"))
									{
										if (!text.Contains("zune") && !text.Contains("media"))
										{
											string text2 = sourceId.Split('!')[0].Split('\\').Last();
											if (text2.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
											{
												string text3 = text2;
												text2 = text3.Substring(0, text3.Length - 4);
											}
											return new string[1] { text2.ToLowerInvariant() };
										}
										return new string[3] { "media.player", "zune", "music" };
									}
									return new string[3] { "ayugram", "kotato", "64gram" };
								}
								return new string[1] { "telegram" };
							}
							return new string[1] { "browser" };
						}
						return new string[1] { "opera" };
					}
					return new string[1] { "firefox" };
				}
				return new string[1] { "msedge" };
			}
			return new string[1] { "chrome" };
		}
		return new string[1] { "spotify" };
	}

	private static IEnumerable<AudioSessionControl> Sessions(string sourceId)
	{
		string[] keys = Keys(sourceId);
		if (keys.Length == 0)
		{
			yield break;
		}
		MMDevice device;
		try
		{
			device = En.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
		}
		catch
		{
			yield break;
		}
		AudioSessionManager manager = device.AudioSessionManager;
		try
		{
			manager.RefreshSessions();
		}
		catch
		{
		}
		SessionCollection all = manager.Sessions;
		for (int i = 0; i < all.Count; i++)
		{
			AudioSessionControl session;
			string proc;
			try
			{
				session = all[i];
				int processId = (int)session.GetProcessID;
				if (processId == 0)
				{
					continue;
				}
				proc = Process.GetProcessById(processId).ProcessName.ToLowerInvariant();
			}
			catch
			{
				continue;
			}
			if (keys.Any((string k) => proc.Contains(k)))
			{
				yield return session;
			}
		}
	}

	public static double Get(string sourceId)
	{
		try
		{
			AudioSessionControl audioSessionControl = null;
			float num = -1f;
			foreach (AudioSessionControl item in Sessions(sourceId))
			{
				float num2 = 0f;
				try
				{
					num2 = item.AudioMeterInformation.MasterPeakValue;
				}
				catch
				{
				}
				if (num2 > num)
				{
					num = num2;
					audioSessionControl = item;
				}
			}
			return audioSessionControl?.SimpleAudioVolume.Volume ?? (-1f);
		}
		catch
		{
			return -1.0;
		}
	}

	public static void Set(string sourceId, double v)
	{
		try
		{
			foreach (AudioSessionControl item in Sessions(sourceId))
			{
				item.SimpleAudioVolume.Volume = (float)Math.Clamp(v, 0.0, 1.0);
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}
}
