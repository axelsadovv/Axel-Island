using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace VisualWinda;

public static class Loc
{
	private static readonly HashSet<string> _ukOut = new HashSet<string>(StringComparer.Ordinal);

	private static readonly HashSet<string> _done = new HashSet<string>(StringComparer.Ordinal);

	private static Dictionary<string, string> _map = new Dictionary<string, string>();

	private static readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(250L)
	};

	private static readonly Dictionary<string, string> UkForms = new Dictionary<string, string>
	{
		["файл"] = "файл",
		["файла"] = "файли",
		["файлов"] = "файлів",
		["убийство"] = "вбивство",
		["убийства"] = "вбивства",
		["убийств"] = "вбивств",
		["смерть"] = "смерть",
		["смерти"] = "смерті",
		["смертей"] = "смертей",
		["знак"] = "знак",
		["знака"] = "знаки",
		["знаков"] = "знаків",
		["слово"] = "слово",
		["слова"] = "слова",
		["слов"] = "слів",
		["строка"] = "рядок",
		["строки"] = "рядки",
		["строк"] = "рядків",
		["раз"] = "раз",
		["раза"] = "рази",
		["разов"] = "разів"
	};

	private const char RawMark = '\u200b';

	private static List<(Regex re, string to, bool lead, bool dot)> _pat;

	private static readonly Dictionary<string, (string r, bool lead)> _patSeen = new Dictionary<string, (string, bool)>();

	[ThreadStatic]
	private static bool _walking;

	public static string Lang { get; private set; } = "ru";


	public static bool En => Lang == "en";

	public static bool Uk => Lang == "uk";

	public static bool Translated => Lang != "ru";

	public static CultureInfo Culture => CultureInfo.GetCultureInfo(En ? "en-US" : (Uk ? "uk-UA" : "ru-RU"));

	public static bool SystemIsRussian
	{
		get
		{
			switch (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)
			{
			case "ru":
			case "uk":
			case "uz":
			case "be":
			case "kk":
			case "ky":
			case "tg":
			case "hy":
			case "az":
				return true;
			default:
				return false;
			}
		}
	}

	public static string SystemLang
	{
		get
		{
			if (!(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "uk"))
			{
				if (!SystemIsRussian)
				{
					return "en";
				}
				return "ru";
			}
			return "uk";
		}
	}

	public static string Pick(string ru, string en, string uk)
	{
		string systemLang = SystemLang;
		if (!(systemLang == "uk"))
		{
			if (systemLang == "ru")
			{
				return ru;
			}
			return en;
		}
		return uk ?? ru;
	}

	public static void Init()
	{
		string text = Settings.Current.Language ?? "";
		bool flag;
		switch (text)
		{
		case "ru":
		case "en":
		case "uk":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		Lang = (flag ? text : SystemLang);
		if (!Translated)
		{
			return;
		}
		try
		{
			using StreamReader streamReader = new StreamReader(Application.GetResourceStream(new Uri("pack://application:,,,/Assets/" + Lang + ".json")).Stream);
			_map = JsonSerializer.Deserialize<Dictionary<string, string>>(streamReader.ReadToEnd()) ?? new Dictionary<string, string>();
			_map = new Dictionary<string, string>(_map, StringComparer.Ordinal);
			if (Uk)
			{
				foreach (string value in _map.Values)
				{
					if (Cyr(value))
					{
						_ukOut.Add(value.Trim());
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("loc: " + ex.Message);
		}
		EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent, (RoutedEventHandler)delegate(object s, RoutedEventArgs e)
		{
			Translate((DependencyObject)s);
		});
		_t.Tick += delegate
		{
			foreach (Window window in Application.Current.Windows)
			{
				if (window.IsVisible)
				{
					Translate(window);
				}
			}
		};
		_t.Start();
	}

	public static string Count(int n, string one, string few, string many, string en)
	{
		if (En)
		{
			return n + " " + en + ((n == 1) ? "" : "s");
		}
		int num = Math.Abs(n) % 100;
		int num2 = num % 10;
		string text;
		if (num <= 10 || num >= 20)
		{
			switch (num2)
			{
			default:
				text = many;
				break;
			case 2:
			case 3:
			case 4:
				text = few;
				break;
			case 1:
				text = one;
				break;
			}
		}
		else
		{
			text = many;
		}
		string text2 = text;
		string value;
		return n + " " + ((Uk && UkForms.TryGetValue(text2, out value)) ? value : text2);
	}

	public static string Raw(string s)
	{
		if (!Translated || string.IsNullOrEmpty(s) || s[0] == '\u200b' || !Cyr(s))
		{
			return s;
		}
		return "\u200b" + s;
	}

	private static bool Cyr(string s)
	{
		foreach (char c in s)
		{
			if ((c >= 'А' && c <= 'я') || c == 'ё' || c == 'Ё')
			{
				return true;
			}
		}
		return false;
	}

	public static string T(string s)
	{
		if (!Translated || string.IsNullOrEmpty(s) || s[0] == '\u200b' || !Cyr(s))
		{
			return s;
		}
		string text = s.Trim();
		if (_map.TryGetValue(text, out var value))
		{
			return Keep(s, value);
		}
		if (text.Contains(" · "))
		{
			bool lead;
			string text2 = Pattern(text, out lead, dotOnly: true);
			if (text2 == null)
			{
				return string.Join(" · ", text.Split(" · ").Select(delegate(string p)
				{
					string text4;
					if (!_map.TryGetValue(p.Trim(), out var value4))
					{
						text4 = Pattern(p.Trim(), out var _);
						if (text4 == null)
						{
							return p;
						}
					}
					else
					{
						text4 = value4;
					}
					return text4;
				}));
			}
			return Keep(s, text2);
		}
		bool lead2;
		string text3 = Pattern(text, out lead2);
		if (text3 != null && !lead2)
		{
			return Keep(s, text3);
		}
		int num = text.IndexOf(": ", StringComparison.Ordinal);
		if (num > 0 && _map.TryGetValue(text.Substring(0, num), out var value2))
		{
			return value2 + text.Substring(num);
		}
		if (text.EndsWith("…") && _map.TryGetValue(text.TrimEnd('…'), out var value3))
		{
			return value3 + "…";
		}
		if (text3 == null)
		{
			return s;
		}
		return Keep(s, text3);
	}

	private static string Pattern(string key, out bool lead, bool dotOnly = false)
	{
		lead = false;
		if (key.Length > 400)
		{
			return null;
		}
		string key2 = (_walking ? "~" : "") + (dotOnly ? "·" : "") + key;
		lock (_patSeen)
		{
			if (_patSeen.TryGetValue(key2, out (string, bool) value))
			{
				lead = value.Item2;
				return value.Item1;
			}
			if (_pat == null)
			{
				_pat = (from x in _map
					where x.Key.Contains("{0}")
					orderby x.Key.Length descending
					select (new Regex("^" + Regex.Replace(Regex.Escape(x.Key), "\\\\\\{(\\d)}", "(?<p$1>.{1,60}?)") + "$", RegexOptions.Singleline), Value: x.Value, x.Key.StartsWith("{0}"), x.Key.Contains(" · "))).ToList();
			}
			string text = null;
			foreach (var (regex, text2, flag, flag2) in _pat)
			{
				if (dotOnly && !flag2)
				{
					continue;
				}
				Match match = regex.Match(key);
				if (!match.Success || (_walking && match.Groups["p0"].Index == 0 && key.Length < 60 && match.Groups["p0"].Value.Any(char.IsLetter)))
				{
					continue;
				}
				text = text2;
				lead = flag;
				for (int i = 0; i < 3; i++)
				{
					if (match.Groups["p" + i].Success)
					{
						string value2 = match.Groups["p" + i].Value;
						text = text.Replace("{" + i + "}", _map.TryGetValue(value2, out var value3) ? value3 : value2);
					}
				}
				break;
			}
			if (_patSeen.Count > 3000)
			{
				_patSeen.Clear();
			}
			_patSeen[key2] = (text, lead);
			return text;
		}
	}

	private static string Keep(string orig, string tr)
	{
		int count = orig.Length - orig.TrimStart().Length;
		int count2 = orig.Length - orig.TrimEnd().Length;
		return new string(' ', count) + tr + new string(' ', count2);
	}

	public static void Translate(DependencyObject root)
	{
		if (!Translated || root == null)
		{
			return;
		}
		_walking = true;
		try
		{
			Walk(root, 0);
		}
		catch
		{
		}
		finally
		{
			_walking = false;
		}
	}

	private static string TW(string s)
	{
		string text = s.Trim();
		if (text.Length <= 1)
		{
			return s;
		}
		if (!Uk)
		{
			return T(s);
		}
		if (_ukOut.Contains(text))
		{
			return s;
		}
		lock (_done)
		{
			if (_done.Contains(text))
			{
				return s;
			}
		}
		string text2 = T(s);
		if (text2 != s)
		{
			lock (_done)
			{
				if (_done.Count > 5000)
				{
					_done.Clear();
				}
				_done.Add(text2.Trim());
			}
		}
		return text2;
	}

	private static void Walk(DependencyObject d, int depth)
	{
		if (depth > 80)
		{
			return;
		}
		if (!(d is TextBlock textBlock))
		{
			if (!(d is TextBox textBox))
			{
				if (!(d is HeaderedItemsControl headeredItemsControl))
				{
					if (d is ContentControl { Content: string content } contentControl && Cyr(content) && !BindingOperations.IsDataBound(contentControl, ContentControl.ContentProperty))
					{
						contentControl.Content = TW(content);
					}
				}
				else if (headeredItemsControl.Header is string s && Cyr(s))
				{
					headeredItemsControl.Header = TW(s);
				}
			}
			else if (textBox.Tag is string s2 && Cyr(s2))
			{
				textBox.Tag = TW(s2);
			}
		}
		else if (!BindingOperations.IsDataBound(textBlock, TextBlock.TextProperty) && textBlock.Inlines.Count <= 1)
		{
			string text = textBlock.Text;
			if (text != null && text.Length > 0 && Cyr(text))
			{
				string text2 = TW(text);
				if (text2 != text)
				{
					textBlock.Text = text2;
				}
			}
		}
		if (d is FrameworkElement { ToolTip: string toolTip } frameworkElement && Cyr(toolTip))
		{
			frameworkElement.ToolTip = TW(toolTip);
		}
		if (d is Window { Title: { } title } window && Cyr(title))
		{
			window.Title = TW(title);
		}
		int num = ((d is Visual || d is Visual3D) ? VisualTreeHelper.GetChildrenCount(d) : 0);
		for (int i = 0; i < num; i++)
		{
			Walk(VisualTreeHelper.GetChild(d, i), depth + 1);
		}
		if (num != 0 || !(d is FrameworkElement))
		{
			return;
		}
		foreach (DependencyObject item in LogicalTreeHelper.GetChildren(d).OfType<DependencyObject>())
		{
			Walk(item, depth + 1);
		}
	}
}
