using System;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace VisualWinda;

public static class DictateHold
{
	private const int HoldMs = 300;

	private const int Ctrl = 17;

	private const int LCtrl = 162;

	private const int RCtrl = 163;

	private const int LWin = 91;

	private const int RWin = 92;

	private static readonly IntPtr Mark = (IntPtr)1448561755;

	private static volatile bool _other;

	private static volatile bool _armed;

	private static DateTime _startedAt;

	public static void Start()
	{
		KeyHook.Typed += OnKey;
		KeyHook.MouseDown += delegate
		{
			_other = true;
			CancelEarly();
		};
	}

	private static bool IsCtrl(int vk)
	{
		if (vk == 17 || (uint)(vk - 162) <= 1u)
		{
			return true;
		}
		return false;
	}

	private static bool IsWin(int vk)
	{
		if ((uint)(vk - 91) <= 1u)
		{
			return true;
		}
		return false;
	}

	private static bool Down(int vk)
	{
		return (Native.GetAsyncKeyState(vk) & 0x8000) != 0;
	}

	public static bool Held()
	{
		if (Down(17))
		{
			if (!Down(91))
			{
				return Down(92);
			}
			return true;
		}
		return false;
	}

	private static void OnKey(int vk)
	{
		if (!IsCtrl(vk) && !IsWin(vk))
		{
			_other = true;
			CancelEarly();
			return;
		}
		bool num = IsCtrl(vk) || Down(17);
		bool flag = IsWin(vk) || Down(91) || Down(92);
		if (!(num && flag))
		{
			_other = false;
		}
		else
		{
			if (_armed)
			{
				return;
			}
			_armed = true;
			Hub.Island?.Dispatcher.BeginInvoke((Action)delegate
			{
				DispatcherTimer t = new DispatcherTimer
				{
					Interval = TimeSpan.FromMilliseconds(300L)
				};
				t.Tick += delegate
				{
					t.Stop();
					_armed = false;
					Settings current = Settings.Current;
					if (current.DictateCtrlWin && current.VoiceEnabled && !_other && Held())
					{
						IslandWindow island = Hub.Island;
						if ((island == null || !island.InGame) && Hub.Voice != null && !Hub.Voice.Listening && !Hub.Voice.Busy)
						{
							if (!Pro.Has)
							{
								MaskStart();
								Pro.Require("Диктовка");
							}
							else
							{
								_startedAt = DateTime.Now;
								Hub.Voice.Dictate();
							}
						}
					}
				};
				t.Start();
			});
		}
	}

	private static void MaskStart()
	{
		Native.INPUT[] array = new Native.INPUT[2]
		{
			new Native.INPUT
			{
				type = 1u,
				U = new Native.InputUnion
				{
					ki = new Native.KEYBDINPUT
					{
						wVk = 232,
						dwExtraInfo = Mark
					}
				}
			},
			new Native.INPUT
			{
				type = 1u,
				U = new Native.InputUnion
				{
					ki = new Native.KEYBDINPUT
					{
						wVk = 232,
						dwFlags = 2u,
						dwExtraInfo = Mark
					}
				}
			}
		};
		Native.SendInput((uint)array.Length, array, Marshal.SizeOf<Native.INPUT>());
	}

	private static void CancelEarly()
	{
		if ((DateTime.Now - _startedAt).TotalSeconds > 1.2)
		{
			return;
		}
		Hub.Island?.Dispatcher.BeginInvoke((Action)delegate
		{
			VoiceService voice = Hub.Voice;
			if (voice != null && voice.Listening && Held())
			{
				Hub.Voice.Abort();
			}
		});
	}
}
