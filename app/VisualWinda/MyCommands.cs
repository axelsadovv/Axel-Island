using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace VisualWinda;

public static class MyCommands
{
	public const int MaxSteps = 10;

	public const int MaxCommands = 50;

	private static readonly Regex Lead = new Regex("^(включи|включай|запусти|запускай|открой|давай|активируй|команда)\\s+(?=\\S)");

	private static bool _inside;

	private static readonly Regex Name = new Regex("^((эй|ей|хей) )?(винда|winda)[ ,]+(?=\\S)", RegexOptions.IgnoreCase);

	private static readonly Regex Offs = new Regex("^(выключ|отключ|выруб|убери|закр|останов|стоп|не )");

	private static readonly (string en, string ru)[] Names = new(string, string)[9]
	{
		("chatgpt", "чатджипити"),
		("chat", "чат"),
		("gpt", "джипити"),
		("twitch", "твич"),
		("youtube", "ютуб"),
		("minecraft", "майнкрафт"),
		("spotify", "спотифай"),
		("tiktok", "тикток"),
		("counter strike", "контр страйк")
	};

	private static bool _running;

	private static readonly Regex Answers = new Regex("^\\W*(как|сколько|что|когда|котор|кто|скажи|посчитай|переведи)|погод|план|врем|заряд", RegexOptions.IgnoreCase);

	public static string Key(string s)
	{
		return Name.Replace(Plain(s), "");
	}

	private static string Plain(string s)
	{
		return Regex.Replace(Regex.Replace(VoiceCommands.Normalize(VoiceParse.Strip(s ?? "")), "\\.(?=\\s|$)", " "), "\\s+", " ").Trim();
	}

	private static string Core(string k)
	{
		return Lead.Replace(k, "");
	}

	public static MyCommand Find(string said, bool near = false)
	{
		if (_inside || !Pro.Has)
		{
			return null;
		}
		string t = Key(said);
		if (t.Length == 0)
		{
			return null;
		}
		List<(MyCommand, string)> source = (from c in Settings.Current.MyCommands
			where c.Steps.Count > 0
			select (c: c, k: Key(c.Phrase)) into x
			where x.k.Length > 0
			select x).ToList();
		if (!near)
		{
			return source.FirstOrDefault<(MyCommand, string)>(((MyCommand c, string k) x) => x.k == t).Item1 ?? source.FirstOrDefault<(MyCommand, string)>(((MyCommand c, string k) x) => x.k == Core(t)).Item1 ?? source.FirstOrDefault<(MyCommand, string)>(((MyCommand c, string k) x) => Core(x.k) == t).Item1 ?? source.FirstOrDefault<(MyCommand, string)>(((MyCommand c, string k) x) => Off(x.k) == Off(t) && Same(Core(x.k), Core(t))).Item1;
		}
		string core = Core(t);
		return source.FirstOrDefault<(MyCommand, string)>(((MyCommand c, string k) x) => x.k.Length >= 5 && Close(x.k, core)).Item1 ?? source.FirstOrDefault<(MyCommand, string)>(((MyCommand c, string k) x) => Off(x.k) == Off(t) && SameSound(Core(x.k), core)).Item1;
	}

	public static bool Off(string k)
	{
		return Offs.IsMatch(k);
	}

	private static bool SameSound(string a, string b)
	{
		bool num = Regex.IsMatch(a, "[a-z]");
		bool flag = Regex.IsMatch(b, "[a-z]");
		if (num == flag || Digit(a) != Digit(b))
		{
			return false;
		}
		(string, string)[] names = Names;
		for (int i = 0; i < names.Length; i++)
		{
			(string, string) tuple = names[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			a = a.Replace(item, item2);
			b = b.Replace(item, item2);
		}
		string text = Join(a);
		string text2 = Join(b);
		if (text.Length > 0)
		{
			if (!(text == text2))
			{
				if (Math.Min(text.Length, text2.Length) >= 5)
				{
					return AppMatcher.Sim(text, text2) >= 0.85;
				}
				return false;
			}
			return true;
		}
		return false;
		static string Join(string s)
		{
			return string.Concat(Regex.Replace(s, "\\d+", " ").Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(AppMatcher.Sound));
		}
	}

	private static string Digit(string s)
	{
		return Regex.Replace(s, "\\D+", " ").Trim();
	}

	private static bool Same(string a, string b)
	{
		string[] array = a.Split(' ');
		string[] array2 = b.Split(' ');
		if (array.Length != array2.Length)
		{
			return false;
		}
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] != array2[i])
			{
				string text = Stem(array[i]);
				if (text == null || text.Length < 3 || text != Stem(array2[i]))
				{
					return false;
				}
			}
		}
		return true;
	}

	private static string Stem(string w)
	{
		return Regex.Replace(w, "[аяуюыиеоь]$", "");
	}

	private static bool Close(string a, string b)
	{
		if (Math.Abs(a.Length - b.Length) > 1 || Off(a) != Off(b))
		{
			return false;
		}
		if (Digit(a) != Digit(b))
		{
			return false;
		}
		if (a[0] != b[0])
		{
			return false;
		}
		int i;
		for (i = 0; i < a.Length && i < b.Length && a[i] == b[i]; i++)
		{
		}
		int j;
		for (j = 0; j < a.Length - i && j < b.Length - i; j++)
		{
			int num = j + 1;
			char num2 = a[a.Length - num];
			num = j + 1;
			if (num2 != b[b.Length - num])
			{
				break;
			}
		}
		return Math.Max(a.Length, b.Length) - i - j <= 1;
	}

	public static string[] Spoken()
	{
		if (!Pro.Has)
		{
			return Array.Empty<string>();
		}
		List<string> list = new List<string>();
		foreach (MyCommand item in Settings.Current.MyCommands.Where((MyCommand c) => c.Steps.Count > 0))
		{
			string input = Regex.Replace(Regex.Replace((item.Phrase ?? "").ToLowerInvariant(), "[^\\w\\s]", " "), "\\s+", " ").Trim();
			input = Name.Replace(input, "");
			if (input.Length != 0 && Regex.IsMatch(input, "^[а-яё ]+$"))
			{
				list.Add(input);
				if (!Lead.IsMatch(input))
				{
					list.Add("включи " + input);
					list.Add("запусти " + input);
					list.Add("открой " + input);
				}
			}
		}
		return list.Distinct().ToArray();
	}

	public static string Glyph(string kind)
	{
		return kind switch
		{
			"folder" => "\ue8b7", 
			"file" => "\ue8a5", 
			"app" => "\ue71d", 
			"site" => "\ue774", 
			_ => "\ue720", 
		};
	}

	public static string SiteUrl(string s)
	{
		s = (s ?? "").Trim();
		if (s.Length == 0)
		{
			return null;
		}
		if (!s.Contains("://"))
		{
			s = "https://" + s;
		}
		Uri result;
		bool flag = Uri.TryCreate(s, UriKind.Absolute, out result);
		if (flag)
		{
			string scheme = result.Scheme;
			bool flag2 = ((scheme == "http" || scheme == "https") ? true : false);
			flag = flag2;
		}
		if (!flag || (!result.Host.Contains('.') && !(result.Host == "localhost")))
		{
			return null;
		}
		return result.AbsoluteUri;
	}

	private static bool Missing(MyStep s)
	{
		return s.Kind switch
		{
			"folder" => !Directory.Exists(s.Target), 
			"file" => !File.Exists(s.Target), 
			"app" => Path.IsPathRooted(s.Target) && !File.Exists(s.Target), 
			"site" => SiteUrl(s.Target) == null, 
			_ => string.IsNullOrWhiteSpace(s.Target), 
		};
	}

	public static async void Run(MyCommand c)
	{
		if (c == null)
		{
			return;
		}
		if (_running)
		{
			Hub.Island.ShowActivity("\ue823", "#636366", "Ещё выполняю прошлую команду", "Повторите через пару секунд", null, 3.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			return;
		}
		_running = true;
		List<string> lost = new List<string>();
		try
		{
			List<MyStep> steps = c.Steps.Take(10).ToList();
			Hub.Island.ShowActivity("\ue768", "#5E5CE6", "«" + c.Phrase.Trim() + "»", string.Join(" → ", steps.Select((MyStep s) => s.Name)), null, 3.5, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			for (int i = 0; i < steps.Count; i++)
			{
				MyStep s2 = steps[i];
				if (i > 0)
				{
					await Task.Delay((steps[i - 1].Kind != "say") ? 1100 : ((s2.Kind == "say" && Answers.IsMatch(steps[i - 1].Target)) ? 3500 : 500));
				}
				if (await Task.Run(delegate
				{
					try
					{
						return Missing(s2);
					}
					catch
					{
						return true;
					}
				}))
				{
					lost.Add(s2.Name);
					continue;
				}
				try
				{
					if (s2.Kind == "say")
					{
						_inside = true;
						try
						{
							VoiceCommands.Execute(s2.Target);
						}
						finally
						{
							_inside = false;
						}
					}
					else if (s2.Kind == "site")
					{
						ScreenTools.Open(SiteUrl(s2.Target));
					}
					else
					{
						AppIndex.Launch(s2.Target);
					}
				}
				catch (Exception ex)
				{
					Log.Write("my command: " + ex.Message);
					lost.Add(s2.Name);
				}
			}
			if (lost.Count > 0)
			{
				Hub.Island.ShowActivity("\ue783", "#FF9F0A", string.Format(Loc.T("Не нашёл: {0}"), string.Join(", ", lost)), "Нажмите, чтобы поправить команду", delegate
				{
					Hub.Island.OpenSettings("mycommands");
				}, 6.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			}
		}
		catch (Exception ex2)
		{
			Log.Write("my command: " + ex2);
		}
		finally
		{
			_running = false;
		}
	}
}
