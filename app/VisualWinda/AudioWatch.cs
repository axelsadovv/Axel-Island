using System;
using System.Windows;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace VisualWinda;

public sealed class AudioWatch : IMMNotificationClient
{
	private readonly MMDeviceEnumerator _en = new MMDeviceEnumerator();

	private MMDevice _dev;

	private string _lastDeviceId;

	private float _lastVol = -1f;

	private bool _lastMute;

	private DateTime _quietUntil = DateTime.Now.AddSeconds(3.0);

	public event Action<double, bool> VolumeChanged;

	public event Action<string, bool> OutputChanged;

	public AudioWatch()
	{
		try
		{
			_en.RegisterEndpointNotificationCallback(this);
			Attach();
		}
		catch (Exception ex)
		{
			Log.Write("audiowatch: " + ex.Message);
		}
	}

	public void Quiet(double seconds = 1.2)
	{
		_quietUntil = DateTime.Now.AddSeconds(seconds);
	}

	private void Attach()
	{
		try
		{
			if (_dev != null)
			{
				try
				{
					_dev.AudioEndpointVolume.OnVolumeNotification -= OnVolume;
				}
				catch
				{
				}
			}
			_dev = _en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
			_lastDeviceId = _dev.ID;
			_lastVol = _dev.AudioEndpointVolume.MasterVolumeLevelScalar;
			_lastMute = _dev.AudioEndpointVolume.Mute;
			_dev.AudioEndpointVolume.OnVolumeNotification += OnVolume;
		}
		catch (Exception ex)
		{
			Log.Write("audiowatch attach: " + ex.Message);
		}
	}

	private void OnVolume(AudioVolumeNotificationData d)
	{
		if ((double)Math.Abs(d.MasterVolume - _lastVol) < 0.004 && d.Muted == _lastMute)
		{
			return;
		}
		_lastVol = d.MasterVolume;
		_lastMute = d.Muted;
		if (!(DateTime.Now < _quietUntil))
		{
			float v = d.MasterVolume;
			bool i = d.Muted;
			Application.Current?.Dispatcher.InvokeAsync(delegate
			{
				this.VolumeChanged?.Invoke(v, i);
			});
		}
	}

	public static bool LooksLikeHeadphones(string name)
	{
		string text = (name ?? "").ToLowerInvariant();
		string[] array = new string[15]
		{
			"headphone", "headset", "наушник", "гарнитур", "airpods", "buds", "wh-", "wf-", "earphone", "jbl tune",
			"hands-free", "g435", "hyperx", "arctis", "kraken"
		};
		foreach (string value in array)
		{
			if (text.Contains(value))
			{
				return true;
			}
		}
		return false;
	}

	public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId)
	{
		if (flow != 0 || role != Role.Multimedia || defaultDeviceId == _lastDeviceId)
		{
			return;
		}
		Application.Current?.Dispatcher.InvokeAsync(delegate
		{
			Attach();
			try
			{
				string text = _dev?.FriendlyName ?? "";
				this.OutputChanged?.Invoke(text, LooksLikeHeadphones(text));
			}
			catch
			{
			}
		});
	}

	public void OnDeviceStateChanged(string deviceId, DeviceState newState)
	{
	}

	public void OnDeviceAdded(string pwstrDeviceId)
	{
	}

	public void OnDeviceRemoved(string deviceId)
	{
	}

	public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key)
	{
	}
}
