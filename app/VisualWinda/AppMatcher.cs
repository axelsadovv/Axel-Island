using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

namespace VisualWinda;

public static class AppMatcher
{
	private sealed class Form
	{
		public AppEntry App;

		public string Text;

		public string Sound;

		public string Skel;

		public bool Whole;

		public double Penalty = 1.0;
	}


	private static readonly HashSet<string> Filler = new HashSet<string>
	{
		"приложение", "приложения", "приложуху", "программу", "программа", "программку", "прогу", "игру", "игра", "игрушку",
		"мне", "пожалуйста", "пж", "плиз", "please", "давай", "ка", "быстро", "сейчас", "мой",
		"мою", "моё", "мое", "ярлык", "the", "app"
	};

	private static readonly string[] Junk = new string[13]
	{
		"manual", "documentation", "docs", "website", "web site", "faq", "release notes", "support", "help", "troubleshooter",
		"uninstall", "readme", "справка"
	};

	private static readonly Dictionary<char, string> Cyr = new Dictionary<char, string>
	{
		['а'] = "a",
		['б'] = "b",
		['в'] = "v",
		['г'] = "g",
		['д'] = "d",
		['е'] = "e",
		['ё'] = "e",
		['ж'] = "zh",
		['з'] = "z",
		['и'] = "i",
		['й'] = "y",
		['к'] = "k",
		['л'] = "l",
		['м'] = "m",
		['н'] = "n",
		['о'] = "o",
		['п'] = "p",
		['р'] = "r",
		['с'] = "s",
		['т'] = "t",
		['у'] = "u",
		['ф'] = "f",
		['х'] = "k",
		['ц'] = "ts",
		['ч'] = "ch",
		['ш'] = "sh",
		['щ'] = "sh",
		['ъ'] = "",
		['ы'] = "y",
		['ь'] = "",
		['э'] = "e",
		['ю'] = "yu",
		['я'] = "ya"
	};

	private static List<Form> _forms;

	private static List<AppEntry> _formsFor;

	private static readonly string[] Endings = new string[17]
	{
		"ами", "ями", "ом", "ем", "ой", "ей", "ах", "ях", "ам", "ям",
		"у", "ю", "е", "а", "я", "ы", "и"
	};

	private static bool IsCyr(string s)
	{
		return s.Any((char c) => (c >= 'а' && c <= 'я') || c == 'ё');
	}

	public static string Sound(string word)
	{
		string text = (word ?? "").ToLowerInvariant();
		bool flag = !IsCyr(text);
		StringBuilder stringBuilder = new StringBuilder();
		string text2 = text;
		for (int i = 0; i < text2.Length; i++)
		{
			char c = text2[i];
			stringBuilder.Append(Cyr.TryGetValue(c, out var value) ? value : (char.IsLetterOrDigit(c) ? c.ToString() : ""));
		}
		string text3 = stringBuilder.ToString();
		if (flag)
		{
			if (text3.Length > 3 && text3.EndsWith("e"))
			{
				string text4 = text3;
				if (!"aeiouy".Contains(text4[text4.Length - 2]))
				{
					text2 = text3;
					text3 = text2.Substring(0, text2.Length - 1);
				}
			}
			text3 = Regex.Replace(text3, "g(?=e)", "dzh");
			text3 = text3.Replace("aw", "o").Replace("ow", "au");
			text3 = Regex.Replace(text3, "^h|(?<=[aeiouy])h(?=[aeiouy])", "k");
			text3 = text3.Replace("oo", "u").Replace("ee", "i").Replace("ea", "i")
				.Replace("ph", "f")
				.Replace("ck", "k")
				.Replace("qu", "kv")
				.Replace("q", "k")
				.Replace("x", "ks")
				.Replace("w", "v");
			text3 = Regex.Replace(text3, "ch(?=[rl])", "k");
			text3 = Regex.Replace(text3, "c(?=[eiy])", "s");
			text3 = text3.Replace("c", "k").Replace("j", "dzh");
		}
		text3 = text3.Replace("sh", "1").Replace("ch", "2").Replace("zh", "3")
			.Replace("th", "t")
			.Replace("kh", "k");
		text3 = ((!flag) ? text3.Replace("h", "k") : text3.Replace("h", ""));
		text3 = text3.Replace("d3", "g");
		text3 = text3.Replace('ø', 'i');
		text3 = Regex.Replace(text3, "[eiy]", "i");
		text3 = Regex.Replace(text3, "[ou]", "u");
		return Regex.Replace(text3, "(.)\\1+", "$1");
	}

	private static string English(string w)
	{
		if (w.Length < 4 || IsCyr(w))
		{
			return w;
		}
		w = Regex.Replace(w, "[st]ion", "shøn");
		w = Regex.Replace(w, "^u(?=ni)", "yu");
		w = Regex.Replace(w, "a([bcdgklmnpstvz])e(s?)$", "ø$1$2");
		w = Regex.Replace(w, "i([bcdgklmnpstvz])e(s?)$", "ay$1$2");
		w = Regex.Replace(w, "a[iy]", "ø");
		w = Regex.Replace(w, "[ui]r(?=[bcdfgklmnpstvz]|$)", "ør");
		return w;
	}

	private static string Deaf(string snd)
	{
		int num;
		if (snd.Length >= 4)
		{
			num = "vbdgz".IndexOf(snd[snd.Length - 1]);
		}
		else
		{
			num = -1;
		}
		int num2 = num;
		if (num2 >= 0)
		{
			ReadOnlySpan<char> readOnlySpan = snd.Substring(0, snd.Length - 1);
			char reference = "fptks"[num2];
			return string.Concat(readOnlySpan, new ReadOnlySpan<char>(ref reference));
		}
		return snd;
	}

	private static string Skeleton(string sound)
	{
		return Regex.Replace(sound, "[aiu]", "");
	}

	public static double Sim(string a, string b)
	{
		if (a.Length == 0 || b.Length == 0)
		{
			return 0.0;
		}
		if (a == b)
		{
			return 1.0;
		}
		int[] array = new int[b.Length + 1];
		for (int i = 0; i <= b.Length; i++)
		{
			array[i] = i;
		}
		for (int j = 1; j <= a.Length; j++)
		{
			int num = array[0];
			array[0] = j;
			for (int k = 1; k <= b.Length; k++)
			{
				int num2 = array[k];
				array[k] = Math.Min(Math.Min(array[k] + 1, array[k - 1] + 1), num + ((a[j - 1] != b[k - 1]) ? 1 : 0));
				num = num2;
			}
		}
		return 1.0 - (double)array[b.Length] / (double)Math.Max(a.Length, b.Length);
	}

	private static List<string> Words(string s)
	{
		return (from w in Regex.Split((s ?? "").ToLowerInvariant().Replace("ё", "е"), "[^\\p{L}\\p{N}]+")
			where w.Length > 0
			select w).ToList();
	}

	private static List<Form> Forms(List<AppEntry> apps)
	{
		if (_forms != null && _formsFor == apps)
		{
			return _forms;
		}
		List<Form> list = new List<Form>();
		foreach (AppEntry app in apps)
		{
			string text = Regex.Replace(app.Name ?? "", "\\([^)]*\\)", " ");
			string low = text.ToLowerInvariant();
			double num = (Junk.Any((string j) => low.Contains(j)) ? 0.8 : 1.0);
			List<string> list2 = (from w in Words(text)
				where !Regex.IsMatch(w, "^\\d+$") && w != "x64" && w != "x86"
				select w).ToList();
			if (list2.Count == 0)
			{
				continue;
			}
			for (int i = 0; i < list2.Count; i++)
			{
				for (int k = 1; k <= Math.Min(4, list2.Count - i); k++)
				{
					List<string> list3 = list2.Skip(i).Take(k).ToList();
					string text2 = Sound(string.Concat(list3));
					if (text2.Length >= 2)
					{
						bool flag = k == list2.Count;
						list.Add(new Form
						{
							App = app,
							Text = string.Join(" ", list3),
							Sound = text2,
							Skel = Skeleton(text2),
							Whole = flag,
							Penalty = num * (flag ? 1.0 : 0.96)
						});
						string text3 = Sound(string.Concat(list3.Select(English)));
						if (text3 != text2 && text3.Length >= 4)
						{
							list.Add(new Form
							{
								App = app,
								Text = string.Join(" ", list3),
								Sound = text3,
								Skel = Skeleton(text3),
								Whole = flag,
								Penalty = num * (flag ? 0.99 : 0.95)
							});
						}
					}
				}
			}
		}
		_formsFor = apps;
		_forms = list;
		return list;
	}

	private static IEnumerable<string> Variants(List<string> words)
	{
		yield return string.Concat(words);
		string last = words[words.Count - 1];
		if (!IsCyr(last) || last.Length < 4)
		{
			yield break;
		}
		foreach (string ending in Endings)
		{
			if (last.EndsWith(ending) && last.Length - ending.Length >= 3)
			{
				yield return string.Concat(words.Take(words.Count - 1)) + last.Substring(0, last.Length - ending.Length);
			}
		}
	}

	public static (AppEntry App, double Score) Find(string phrase, List<AppEntry> apps, IEnumerable<(string Say, AppEntry App)> aliases = null)
	{
		List<string> list = (from w in Words(phrase)
			where !Filler.Contains(w)
			select w).ToList();
		if (list.Count == 0 || apps == null || apps.Count == 0)
		{
			return (App: null, Score: 0.0);
		}
		List<Form> list2 = Forms(apps).ToList();
		if (aliases != null)
		{
			foreach (var alias in aliases)
			{
				string item = alias.Say;
				AppEntry item2 = alias.App;
				string text = Sound(string.Concat(Words(item)));
				if (text.Length >= 2)
				{
					list2.Add(new Form
					{
						App = item2,
						Text = item,
						Sound = text,
						Skel = Skeleton(text),
						Whole = true
					});
				}
			}
		}
		AppEntry appEntry = null;
		double num = 0.0;
		Form b = null;
		List<List<string>> list3 = new List<List<string>>();
		for (int i = 0; i < list.Count; i++)
		{
			for (int num2 = list.Count - i; num2 >= 1; num2--)
			{
				list3.Add(list.Skip(i).Take(num2).ToList());
			}
		}
		foreach (List<string> item3 in list3)
		{
			double num3 = ((item3.Count == list.Count) ? 1.0 : 0.9);
			foreach (string item4 in Variants(item3).Distinct())
			{
				string text2 = Sound(item4);
				if (text2.Length < 2)
				{
					continue;
				}
				string a = Skeleton(text2);
				foreach (Form item5 in list2)
				{
					double num4;
					if (text2 == item5.Sound)
					{
						num4 = 1.0;
					}
					else if (item5.Whole && text2.Length == item5.Sound.Length && Deaf(text2) == Deaf(item5.Sound))
					{
						num4 = 0.97;
					}
					else
					{
						if (Math.Abs(text2.Length - item5.Sound.Length) > Math.Max(2, item5.Sound.Length / 2))
						{
							continue;
						}
						num4 = 0.55 * Sim(a, item5.Skel) + 0.45 * Sim(text2, item5.Sound);
						if (item5.Sound.Length <= 3 || text2.Length <= 3)
						{
							num4 -= 0.12;
						}
					}
					num4 *= item5.Penalty * num3;
					if (num4 > num + 0.0001 || (Math.Abs(num4 - num) < 0.0001 && appEntry != null && Better(item5, b)))
					{
						num = num4;
						appEntry = item5.App;
						b = item5;
					}
				}
			}
		}
		return (App: appEntry, Score: num);
	}

	private static bool Better(Form a, Form b)
	{
		if (a.Whole != b.Whole)
		{
			return a.Whole;
		}
		string path = a.App.Path;
		bool flag = path != null && path.Contains("://") && !a.App.Path.Contains("steam://");
		string path2 = b.App.Path;
		bool flag2 = path2 != null && path2.Contains("://") && !b.App.Path.Contains("steam://");
		if (flag != flag2)
		{
			return !flag;
		}
		return (a.App.Name?.Length ?? 99) < (b.App.Name?.Length ?? 99);
	}
}
