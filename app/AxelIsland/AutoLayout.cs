using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AxelIsland;

public static class AutoLayout
{
	[ComImport]
	[Guid("8E018A9D-2415-4677-BF08-794EA61F94BB")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface ISpellCheckerFactory
	{
		IEnumString get_SupportedLanguages();

		int IsSupported([MarshalAs(UnmanagedType.LPWStr)] string lang);

		ISpellChecker CreateSpellChecker([MarshalAs(UnmanagedType.LPWStr)] string lang);
	}

	[ComImport]
	[Guid("B6FD0B71-E2BC-4653-8D05-F197E412770B")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface ISpellChecker
	{
		[return: MarshalAs(UnmanagedType.LPWStr)]
		string get_LanguageTag();

		IEnumSpellingError Check([MarshalAs(UnmanagedType.LPWStr)] string text);
	}

	[ComImport]
	[Guid("803E3BD4-2828-4410-8290-418D1D73C762")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IEnumSpellingError
	{
		[PreserveSig]
		int Next([MarshalAs(UnmanagedType.IUnknown)] out object err);
	}

	private sealed class Key
	{
		public int Vk;

		public bool Shift;

		public bool Caps;
	}

	private static ISpellChecker _ru;

	private static ISpellChecker _en;

	private const int Ru = 25;

	private const int En = 9;

	private static readonly Dictionary<int, (string en, string ru)> Map = new Dictionary<int, (string, string)>
	{
		[186] = (";:", "жЖ"),
		[188] = (",<", "бБ"),
		[190] = (".>", "юЮ"),
		[192] = ("`~", "ёЁ"),
		[219] = ("[{", "хХ"),
		[221] = ("]}", "ъЪ"),
		[222] = ("'\"", "эЭ")
	};

	private const string EnLetters = "abcdefghijklmnopqrstuvwxyz";

	private const string RuLetters = "фисвуапршолдьтщзйкыегмцчня";

	private static readonly object _lock = new object();

	private static readonly List<Key> _word = new List<Key>();

	private static List<Key> _last;

	private static IntPtr _wordFg;

	private static (List<Key> keys, string orig, int fixedLen, IntPtr origHkl, IntPtr fg)? _undo;

	private static readonly IntPtr Marker = (IntPtr)1448561753;

	private static readonly IntPtr Replay = (IntPtr)1448561754;

	private static HashSet<string> _skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static bool _busy;

	private static readonly Queue<(int vk, bool shift)> _held = new Queue<(int, bool)>();

	private static readonly HashSet<string> Slang = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"щас", "ща", "щя", "вк", "тг", "дс", "лс", "кк", "рп", "шт",
		"ок", "спс", "пж", "пжл", "плз", "мб", "хз", "кста", "нзч", "имхо",
		"крч", "оч", "чо", "чё", "чето", "чёто", "норм", "го", "гг", "лол",
		"кек", "изи", "дз", "др", "пк", "тт", "инст", "инста", "ютуб", "стим",
		"дота", "кс", "мм", "см", "кг", "гб", "мб", "тб", "руб", "тыс",
		"млн", "мин", "сек", "пон", "ладн", "збс", "бро", "сорян", "оке", "окей",
		"ку", "дарова", "ща", "тп", "ип", "рф", "мск", "спб", "вб", "зп",
		"нг", "vk", "tg", "ok", "ig", "dm", "pc", "ez", "gg", "wp",
		"lol", "btw", "idk", "pls", "plz", "thx", "np", "afk", "brb", "bro",
		"ngl", "imo", "wtf", "lmao", "gl", "hf", "rn", "fr", "nvm", "irl",
		"fps", "gb", "mb", "kb", "tb", "ui", "ai", "cs", "js", "py",
		"css", "html", "php", "sql", "npm", "git", "cd", "ls", "rp", "hp",
		"xp", "lvl", "yt", "tt", "ty", "omg"
	};

	private static readonly HashSet<string> Short = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"я", "в", "и", "с", "у", "к", "о", "а", "не", "на",
		"по", "но", "да", "за", "то", "от", "до", "из", "он", "мы",
		"вы", "ты", "их", "ну", "со", "об", "ей", "ее", "её", "им",
		"бы", "же", "ли", "во", "ко", "ни", "i", "is", "it", "in",
		"on", "to", "of", "or", "we", "he", "me", "my", "no", "so",
		"do", "go", "by", "at", "as", "be", "if", "up", "us", "am",
		"an"
	};

	public static string Problem { get; private set; }

	private static bool Active
	{
		get
		{
			if (Settings.Current.AutoLayout)
			{
				IslandWindow island = Hub.Island;
				if ((island == null || !island.InGame) && _ru != null)
				{
					return _en != null;
				}
			}
			return false;
		}
	}

	public static event Action<string, string> Fixed;

	private static bool Word(ISpellChecker sc, string w)
	{
		if (sc == null || w.Length == 0)
		{
			return false;
		}
		string[] obj = new string[3] { w, null, null };
		char reference = char.ToUpper(w[0]);
		obj[1] = string.Concat(new ReadOnlySpan<char>(ref reference), w.Substring(1).ToLower());
		obj[2] = w.ToLower();
		foreach (string item in obj.Distinct())
		{
			IEnumSpellingError enumSpellingError = sc.Check(item);
			try
			{
				object err;
				int num = enumSpellingError.Next(out err);
				if (err != null)
				{
					Marshal.ReleaseComObject(err);
				}
				if (num != 0)
				{
					return true;
				}
			}
			finally
			{
				Marshal.ReleaseComObject(enumSpellingError);
			}
		}
		return false;
	}

	private static void InitSpell()
	{
		try
		{
			ISpellCheckerFactory spellCheckerFactory = (ISpellCheckerFactory)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("7AB36653-1796-484B-BDFA-E74F1DB7C1DC")));
			if (spellCheckerFactory.IsSupported("ru-RU") != 0)
			{
				_ru = spellCheckerFactory.CreateSpellChecker("ru-RU");
			}
			string[] array = new string[2] { "en-US", "en-GB" };
			foreach (string lang in array)
			{
				if (_en == null && spellCheckerFactory.IsSupported(lang) != 0)
				{
					_en = spellCheckerFactory.CreateSpellChecker(lang);
				}
			}
			if (_ru == null)
			{
				Problem = "В Windows не установлена русская проверка правописания (Параметры → Время и язык → Язык → Русский → Параметры языка → Базовый ввод).";
			}
			else if (_en == null)
			{
				Problem = "В Windows нет английской проверки правописания.";
			}
		}
		catch (Exception ex)
		{
			Problem = "Проверка правописания Windows недоступна.";
			Log.Write("autolayout: " + ex.Message);
		}
	}

	[DllImport("user32.dll")]
	private static extern IntPtr GetKeyboardLayout(uint thread);

	[DllImport("user32.dll")]
	private static extern int GetKeyboardLayoutList(int n, [Out] IntPtr[] list);

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

	[DllImport("user32.dll")]
	private static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);

	[DllImport("user32.dll")]
	private static extern short GetKeyState(int vk);

	private static int Lang(IntPtr hkl)
	{
		return (int)((long)(nint)hkl & 0x3FFL);
	}

	private static IntPtr FindLayout(int lang)
	{
		IntPtr[] array = new IntPtr[16];
		int keyboardLayoutList = GetKeyboardLayoutList(array.Length, array);
		for (int i = 0; i < keyboardLayoutList; i++)
		{
			if (Lang(array[i]) == lang)
			{
				return array[i];
			}
		}
		return IntPtr.Zero;
	}

	private static IntPtr CurrentLayout(IntPtr fg)
	{
		uint pid;
		return GetKeyboardLayout(GetWindowThreadProcessId(fg, out pid));
	}

	private static char CharFor(int vk, bool shift, bool caps, int lang)
	{
		if (vk >= 65 && vk <= 90)
		{
			char c = ((lang == 25) ? "фисвуапршолдьтщзйкыегмцчня" : "abcdefghijklmnopqrstuvwxyz")[vk - 65];
			if (shift)
			{
				c = char.ToUpper(c);
			}
			if (!caps)
			{
				return c;
			}
			return Flip(c);
		}
		if (Map.TryGetValue(vk, out (string, string) value))
		{
			string text;
			if (lang != 25)
			{
				(text, _) = value;
			}
			else
			{
				text = value.Item2;
			}
			char c = text[shift ? 1 : 0];
			if (!caps || !char.IsLetter(c))
			{
				return c;
			}
			return Flip(c);
		}
		return '\0';
	}

	private static char Flip(char c)
	{
		if (!char.IsUpper(c))
		{
			return char.ToUpper(c);
		}
		return char.ToLower(c);
	}

	private static bool IsWordKey(int vk)
	{
		if (vk < 65 || vk > 90)
		{
			return Map.ContainsKey(vk);
		}
		return true;
	}

	public static void Start()
	{
		_skip = new HashSet<string>(Settings.Current.LayoutExceptions ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
		KeyHook.Ready += InitSpell;
		KeyHook.OnKeyDown = OnKey;
		KeyHook.MouseDown += delegate
		{
			lock (_lock)
			{
				Reset();
			}
		};
	}

	private static void Reset()
	{
		_word.Clear();
		_last = null;
		_undo = null;
	}

	[DllImport("user32.dll")]
	private static extern short GetAsyncKeyState(int vk);

	private static bool Down(int vk)
	{
		return (GetAsyncKeyState(vk) & 0x8000) != 0;
	}

	private static bool IsModifier(int vk)
	{
		switch (vk)
		{
		case 16:
		case 17:
		case 18:
		case 20:
		case 91:
		case 92:
		case 160:
		case 161:
		case 162:
		case 163:
		case 164:
		case 165:
			return true;
		default:
			return false;
		}
	}

	private static bool OnKey(int vk, bool injected, IntPtr extra)
	{
		if (extra == Marker)
		{
			return false;
		}
		lock (_lock)
		{
			bool flag = extra == Replay;
			if (_busy && !flag)
			{
				if (IsModifier(vk))
				{
					return false;
				}
				if (Down(17) || Down(18) || Down(91) || Down(92))
				{
					return false;
				}
				_held.Enqueue((vk, Down(16)));
				return true;
			}
			if (injected && !flag && !App.TestMode)
			{
				Reset();
				return false;
			}
			if (IsModifier(vk))
			{
				return false;
			}
			bool flag2 = Down(17);
			bool flag3 = Down(18);
			bool flag4 = Down(91) || Down(92);
			if (Hotkeys.Parse(Hotkeys.Get("fixlayout"), out var mods, out var vk2) && vk == vk2 && (mods == 0 || flag2 || flag3 || flag4))
			{
				return false;
			}
			if (flag2 || flag3 || flag4)
			{
				Reset();
				return false;
			}
			IntPtr foregroundWindow = Native.GetForegroundWindow();
			(List<Key>, string, int, IntPtr, IntPtr)? undo = _undo;
			if (undo.HasValue)
			{
				(List<Key>, string, int, IntPtr, IntPtr) valueOrDefault = undo.GetValueOrDefault();
				_undo = null;
				if (vk == 8 && foregroundWindow == valueOrDefault.Item5 && Active && !flag)
				{
					Rewrite(foregroundWindow, valueOrDefault.Item3, valueOrDefault.Item1, space: true, valueOrDefault.Item4);
					Remember(valueOrDefault.Item2);
					_word.Clear();
					_last = null;
					return true;
				}
			}
			switch (vk)
			{
			case 8:
				if (_word.Count > 0)
				{
					_word.RemoveAt(_word.Count - 1);
				}
				else
				{
					_last = null;
				}
				return false;
			case 32:
			{
				bool result = !flag && _word.Count >= 2 && foregroundWindow == _wordFg && Active && TryFix(foregroundWindow);
				_last = ((_word.Count > 0) ? new List<Key>(_word) : null);
				_word.Clear();
				return result;
			}
			default:
				if (IsWordKey(vk))
				{
					if (_word.Count == 0)
					{
						_wordFg = foregroundWindow;
						_last = null;
					}
					else if (foregroundWindow != _wordFg)
					{
						_word.Clear();
						_wordFg = foregroundWindow;
					}
					_word.Add(new Key
					{
						Vk = vk,
						Shift = Down(16),
						Caps = ((GetKeyState(20) & 1) != 0)
					});
					if (_word.Count > 40)
					{
						_word.Clear();
					}
					return false;
				}
				Reset();
				return false;
			}
		}
	}

	private static string Spell(List<Key> keys, int lang)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (Key key in keys)
		{
			stringBuilder.Append(CharFor(key.Vk, key.Shift, key.Caps, lang));
		}
		return stringBuilder.ToString();
	}

	private static bool TryFix(IntPtr fg)
	{
		IntPtr intPtr = CurrentLayout(fg);
		int num = Lang(intPtr);
		if (num != 25 && num != 9)
		{
			return false;
		}
		int lang = ((num == 25) ? 9 : 25);
		IntPtr intPtr2 = FindLayout(lang);
		if (intPtr2 == IntPtr.Zero)
		{
			return false;
		}
		string typed = Spell(_word, num);
		string alt = Spell(_word, lang);
		if (typed.Contains('\0') || alt.Contains('\0'))
		{
			return false;
		}
		if (_skip.Contains(typed) || _skip.Contains(alt))
		{
			return false;
		}
		if (!alt.All(char.IsLetter))
		{
			return false;
		}
		if (typed.Length >= 2 && typed.All((char c) => !char.IsLetter(c) || char.IsUpper(c)))
		{
			return false;
		}
		ISpellChecker sc = ((num == 25) ? _ru : _en);
		ISpellChecker sc2 = ((num == 25) ? _en : _ru);
		string text = typed.TrimEnd(',', '.', ';', ':', '\'', '"', ']', '[', '`', '~', '}', '{', '<', '>');
		if (text.Length > 0 && text.All((char c) => char.IsLetter(c) || c == '\'') && Word(sc, text))
		{
			return false;
		}
		if (text.Length > 0 && Slang.Contains(text))
		{
			return false;
		}
		if (alt.Length <= 2 && !Short.Contains(alt))
		{
			return false;
		}
		if (!Word(sc2, alt))
		{
			return false;
		}
		List<Key> list = new List<Key>(_word);
		Rewrite(fg, typed.Length, list, space: true, intPtr2);
		_undo = (list, typed, alt.Length + 1, intPtr, fg);
		Hub.Island?.Dispatcher.BeginInvoke((Action)delegate
		{
			AutoLayout.Fixed?.Invoke(typed, alt);
		});
		return true;
	}

	public static void FixLast()
	{
		lock (_lock)
		{
			if (_busy)
			{
				return;
			}
			IntPtr foregroundWindow = Native.GetForegroundWindow();
			(List<Key>, string, int, IntPtr, IntPtr)? undo = _undo;
			if (undo.HasValue)
			{
				(List<Key>, string, int, IntPtr, IntPtr) valueOrDefault = undo.GetValueOrDefault();
				if (valueOrDefault.Item5 == foregroundWindow)
				{
					_undo = null;
					Rewrite(foregroundWindow, valueOrDefault.Item3, valueOrDefault.Item1, space: true, valueOrDefault.Item4);
					Remember(valueOrDefault.Item2);
					return;
				}
			}
			bool flag = _word.Count == 0;
			List<Key> list = (flag ? _last : _word);
			if (list == null || list.Count == 0)
			{
				return;
			}
			int num = Lang(CurrentLayout(foregroundWindow));
			if (num == 25 || num == 9)
			{
				IntPtr intPtr = FindLayout((num == 25) ? 9 : 25);
				if (intPtr != IntPtr.Zero)
				{
					Rewrite(foregroundWindow, list.Count + (flag ? 1 : 0), new List<Key>(list), flag, intPtr);
					_word.Clear();
					_last = null;
				}
			}
		}
	}

	private static void Remember(string word)
	{
		word = word.ToLowerInvariant();
		if (!_skip.Add(word))
		{
			return;
		}
		Hub.Island?.Dispatcher.BeginInvoke((Action)delegate
		{
			Settings current = Settings.Current;
			List<string> list2 = current.LayoutExceptions ?? (current.LayoutExceptions = new List<string>());
			if (!list2.Contains(word))
			{
				list2.Add(word);
				if (list2.Count > 500)
				{
					list2.RemoveAt(0);
				}
				Settings.SaveQuiet();
			}
		});
	}

	private static void Rewrite(IntPtr fg, int erase, List<Key> keys, bool space, IntPtr hkl)
	{
		_busy = true;
		Task.Run(delegate
		{
			DoRewrite(fg, erase, keys, space, hkl);
			ReleaseHeld();
		});
	}

	private static void DoRewrite(IntPtr fg, int erase, List<Key> keys, bool space, IntPtr hkl)
	{
		try
		{
			for (int i = 0; i < 150; i++)
			{
				if (!Down(17) && !Down(18) && !Down(91) && !Down(92))
				{
					break;
				}
				Thread.Sleep(10);
			}
			List<Native.INPUT> list = new List<Native.INPUT>();
			for (int j = 0; j < erase; j++)
			{
				list.Add(VkInput(8, up: false, Marker));
				list.Add(VkInput(8, up: true, Marker));
			}
			Send(list);
			uint pid;
			uint windowThreadProcessId = GetWindowThreadProcessId(fg, out pid);
			PostMessage(fg, 80u, IntPtr.Zero, hkl);
			for (int k = 0; k < 25; k++)
			{
				if (Lang(GetKeyboardLayout(windowThreadProcessId)) == Lang(hkl))
				{
					break;
				}
				Thread.Sleep(10);
			}
			Thread.Sleep(15);
			list.Clear();
			bool flag = Down(16);
			foreach (Key key in keys)
			{
				int num;
				if (key.Shift)
				{
					num = ((!flag) ? 1 : 0);
					if (num != 0)
					{
						list.Add(VkInput(16, up: false, Marker));
					}
				}
				else
				{
					num = 0;
				}
				list.Add(VkInput((ushort)key.Vk, up: false, Marker));
				list.Add(VkInput((ushort)key.Vk, up: true, Marker));
				if (num != 0)
				{
					list.Add(VkInput(16, up: true, Marker));
				}
			}
			if (space)
			{
				list.Add(VkInput(32, up: false, Marker));
				list.Add(VkInput(32, up: true, Marker));
			}
			Send(list);
		}
		catch (Exception ex)
		{
			Log.Write("autolayout: " + ex.Message);
		}
	}

	private static void ReleaseHeld()
	{
		while (true)
		{
			(List<Key>, string, int, IntPtr, IntPtr)? tuple = null;
			List<(int, bool)> list;
			lock (_lock)
			{
				if (_held.Count == 0)
				{
					_busy = false;
					break;
				}
				(List<Key>, string, int, IntPtr, IntPtr)? undo = _undo;
				if (undo.HasValue)
				{
					(List<Key>, string, int, IntPtr, IntPtr) valueOrDefault = undo.GetValueOrDefault();
					if (_held.Peek().vk == 8 && Native.GetForegroundWindow() == valueOrDefault.Item5)
					{
						_held.Dequeue();
						_undo = null;
						tuple = valueOrDefault;
						_word.Clear();
						_last = null;
					}
				}
				list = new List<(int, bool)>(_held);
				_held.Clear();
			}
			if (tuple.HasValue)
			{
				(List<Key>, string, int, IntPtr, IntPtr) valueOrDefault2 = tuple.GetValueOrDefault();
				DoRewrite(valueOrDefault2.Item5, valueOrDefault2.Item3, valueOrDefault2.Item1, space: true, valueOrDefault2.Item4);
				Remember(valueOrDefault2.Item2);
			}
			for (int i = 0; i < 100; i++)
			{
				if (!Down(17) && !Down(18) && !Down(91) && !Down(92))
				{
					break;
				}
				Thread.Sleep(10);
			}
			List<Native.INPUT> list2 = new List<Native.INPUT>();
			bool flag = Down(16);
			foreach (var item in list)
			{
				var (num, _) = item;
				int num2;
				if (item.Item2)
				{
					num2 = ((!flag) ? 1 : 0);
					if (num2 != 0)
					{
						list2.Add(VkInput(16, up: false, Replay));
					}
				}
				else
				{
					num2 = 0;
				}
				list2.Add(VkInput((ushort)num, up: false, Replay));
				list2.Add(VkInput((ushort)num, up: true, Replay));
				if (num2 != 0)
				{
					list2.Add(VkInput(16, up: true, Replay));
				}
			}
			Send(list2);
			Thread.Sleep(5);
		}
	}

	private static void Send(List<Native.INPUT> list)
	{
		if (list.Count > 0)
		{
			Native.SendInput((uint)list.Count, list.ToArray(), Marshal.SizeOf<Native.INPUT>());
		}
	}

	private static Native.INPUT VkInput(ushort vk, bool up, IntPtr tag)
	{
		Native.INPUT result = default(Native.INPUT);
		result.type = 1u;
		result.U = new Native.InputUnion
		{
			ki = new Native.KEYBDINPUT
			{
				wVk = vk,
				dwFlags = (up ? 2u : 0u),
				dwExtraInfo = tag
			}
		};
		return result;
	}
}
