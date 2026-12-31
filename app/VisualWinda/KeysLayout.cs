using System;
using System.Collections.Generic;
using System.Linq;

namespace VisualWinda;

public static class KeysLayout
{
	public static readonly int[] Default = new int[9] { 81, 87, 69, 16, 65, 83, 68, 17, 32 };

	public static int[] Current
	{
		get
		{
			List<int> keysLayout = Settings.Current.KeysLayout;
			if (keysLayout == null || keysLayout.Count != Default.Length)
			{
				return (int[])Default.Clone();
			}
			return keysLayout.ToArray();
		}
	}

	public static event Action Changed;

	public static void Notify()
	{
		KeysLayout.Changed?.Invoke();
	}

	public static void Set(int[] keys)
	{
		Settings.Current.KeysLayout = (((ReadOnlySpan<int>)keys).SequenceEqual((ReadOnlySpan<int>)Default) ? null : keys.ToList());
		Settings.Save();
		KeysLayout.Changed?.Invoke();
	}

	public static string Name(int vk)
	{
		if ((vk >= 65 && vk <= 90) || (vk >= 48 && vk <= 57))
		{
			return ((char)vk).ToString();
		}
		if (vk >= 96 && vk <= 105)
		{
			return "NUM" + (vk - 96);
		}
		if (vk >= 112 && vk <= 135)
		{
			return "F" + (vk - 111);
		}
		switch (vk)
		{
		case 16:
		case 160:
		case 161:
			return "SHIFT";
		case 17:
		case 162:
		case 163:
			return "CTRL";
		case 18:
		case 164:
		case 165:
			return "ALT";
		case 32:
			return "";
		case 9:
			return "TAB";
		case 20:
			return "CAPS";
		case 27:
			return "ESC";
		case 13:
			return "ENTER";
		case 8:
			return "⌫";
		case 37:
			return "←";
		case 38:
			return "↑";
		case 39:
			return "→";
		case 40:
			return "↓";
		case 192:
			return "~";
		case 189:
			return "-";
		case 187:
			return "=";
		case 219:
			return "[";
		case 221:
			return "]";
		case 186:
			return ";";
		case 222:
			return "'";
		case 188:
			return ",";
		case 190:
			return ".";
		case 191:
			return "/";
		case 220:
			return "\\";
		case 4:
			return Loc.T("КОЛЕСО");
		case 5:
			return "MB4";
		case 6:
			return "MB5";
		case 91:
		case 92:
			return "WIN";
		case 46:
			return "DEL";
		case 45:
			return "INS";
		case 36:
			return "HOME";
		case 35:
			return "END";
		case 33:
			return "PGUP";
		case 34:
			return "PGDN";
		case 44:
			return "PRTSC";
		case 144:
			return "NUM";
		case 145:
			return "SCRL";
		case 19:
			return "PAUSE";
		case 93:
			return "MENU";
		case 106:
			return "*";
		case 107:
			return "+";
		case 109:
			return "-";
		case 110:
			return ".";
		case 111:
			return "/";
		case 12:
			return "NUM5";
		case 226:
			return "\\";
		default:
			return "#" + vk;
		}
	}

	public static int Norm(int vk)
	{
		switch (vk)
		{
		case 160:
		case 161:
			return 16;
		case 162:
		case 163:
			return 17;
		case 164:
		case 165:
			return 18;
		default:
			return vk;
		}
	}
}
