using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;

namespace VisualWinda;

public static class Hotkeys
{
	public sealed record Def(int Id, string Key, string Name, string Default);

	public static readonly Def[] All = new Def[14]
	{
		new Def(1, "hide", "Спрятать или вернуть остров", "Ctrl+Alt+I"),
		new Def(2, "launcher", "Командная строка", "Alt+Space"),
		new Def(3, "voice", "Голосовая команда (зажать)", "Ctrl+Alt+Space"),
		new Def(4, "theme", "Светлая или тёмная тема", "Ctrl+Alt+T"),
		new Def(5, "translate", "Перевести выделенный текст", "Ctrl+Alt+C"),
		new Def(6, "fixlayout", "Переделать последнее слово в другую раскладку", "Ctrl+Alt+L"),
		new Def(7, "dictate", "Диктовка: зажать и говорить, текст напечатается", "Ctrl+Alt+D"),
		new Def(9, "pasteplain", "Вставить текст без оформления", "Ctrl+Alt+V"),
		new Def(10, "subs", "Живые субтитры с переводом: включить или выключить", "Ctrl+Alt+K"),
		new Def(14, "ai", "Выделенный текст или скриншот в чат с ИИ", "Ctrl+Alt+A"),
		new Def(15, "shot", "Скриншот области", ""),
		new Def(11, "next", "Следующий трек", ""),
		new Def(12, "prev", "Предыдущий трек", ""),
		new Def(13, "play", "Музыка: пауза или играть", "")
	};

	public static readonly HashSet<string> Busy = new HashSet<string>();

	public static string Get(string key)
	{
		Dictionary<string, string> hotkeys = Settings.Current.Hotkeys;
		if (hotkeys != null && hotkeys.TryGetValue(key, out var value) && Parse(value, out var _, out var _))
		{
			return value;
		}
		return All.First((Def d) => d.Key == key).Default;
	}

	public static string Text(string key)
	{
		return Pretty(Get(key));
	}

	public static string Pretty(string combo)
	{
		if (string.IsNullOrEmpty(combo))
		{
			return "";
		}
		return string.Join(" + ", combo.Split('+').Select(KeyName));
	}

	private static string KeyName(string k)
	{
		switch (k)
		{
		case "Space":
			return "Пробел";
		case "Enter":
		case "Return":
			return "Enter";
		case "Back":
			return "Backspace";
		case "Escape":
			return "Esc";
		case "Win":
			return "Win";
		case "Next":
		case "PageDown":
			return "PageDown";
		case "Prior":
		case "PageUp":
			return "PageUp";
		case "Oem3":
		case "OemTilde":
			return "Ё";
		case "OemMinus":
			return "-";
		case "OemPlus":
			return "=";
		case "OemComma":
			return "Б";
		case "OemPeriod":
			return "Ю";
		case "Oem2":
		case "OemQuestion":
			return "/";
		case "Oem5":
		case "OemPipe":
			return "\\";
		case "Oem1":
		case "OemSemicolon":
			return "Ж";
		case "Oem7":
		case "OemQuotes":
			return "Э";
		case "Oem4":
		case "OemOpenBrackets":
			return "Х";
		case "Oem6":
		case "OemCloseBrackets":
			return "Ъ";
		default:
			if (k.Length == 2 && k[0] == 'D' && char.IsDigit(k[1]))
			{
				return k.Substring(1);
			}
			if (k.StartsWith("NumPad"))
			{
				return "Num " + k.Substring(6);
			}
			return k;
		}
	}

	public static bool Parse(string combo, out uint mods, out uint vk)
	{
		mods = 0u;
		vk = 0u;
		if (string.IsNullOrWhiteSpace(combo))
		{
			return false;
		}
		string[] array = combo.Split('+');
		foreach (string text in array)
		{
			switch (text)
			{
			case "Ctrl":
				mods |= 2u;
				continue;
			case "Alt":
				mods |= 1u;
				continue;
			case "Shift":
				mods |= 4u;
				continue;
			case "Win":
				mods |= 8u;
				continue;
			}
			if (vk != 0 || !Enum.TryParse<Key>(text, out var result))
			{
				return false;
			}
			vk = (uint)KeyInterop.VirtualKeyFromKey(result);
			if (vk == 0)
			{
				return false;
			}
		}
		return vk != 0;
	}

	public static string FromKeys(ModifierKeys m, Key k)
	{
		bool flag;
		switch (k)
		{
		case Key.None:
		case Key.LWin:
		case Key.RWin:
		case Key.LeftShift:
		case Key.RightShift:
		case Key.LeftCtrl:
		case Key.RightCtrl:
		case Key.LeftAlt:
		case Key.RightAlt:
		case Key.ImeProcessed:
		case Key.System:
		case Key.DeadCharProcessed:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return null;
		}
		bool flag2 = (k >= Key.F1 && k <= Key.F24) || k == Key.Pause;
		if ((m & (ModifierKeys.Alt | ModifierKeys.Control | ModifierKeys.Windows)) == 0 && !flag2)
		{
			return null;
		}
		List<string> list = new List<string>();
		if ((m & ModifierKeys.Control) != 0)
		{
			list.Add("Ctrl");
		}
		if ((m & ModifierKeys.Alt) != 0)
		{
			list.Add("Alt");
		}
		if ((m & ModifierKeys.Shift) != 0)
		{
			list.Add("Shift");
		}
		if ((m & ModifierKeys.Windows) != 0)
		{
			list.Add("Win");
		}
		list.Add(k.ToString());
		return string.Join("+", list);
	}

	public static int MainVk(string key)
	{
		if (!Parse(Get(key), out var _, out var vk))
		{
			return 0;
		}
		return (int)vk;
	}
}
