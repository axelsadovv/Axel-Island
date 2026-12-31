using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.Devices.Radios;

namespace VisualWinda;

public static class VoiceCommands
{
	private static readonly Dictionary<string, int> Nums = new Dictionary<string, int>
	{
		["один"] = 1,
		["одну"] = 1,
		["одна"] = 1,
		["два"] = 2,
		["две"] = 2,
		["три"] = 3,
		["четыре"] = 4,
		["пять"] = 5,
		["шесть"] = 6,
		["семь"] = 7,
		["восемь"] = 8,
		["девять"] = 9,
		["десять"] = 10,
		["одиннадцать"] = 11,
		["двенадцать"] = 12,
		["тринадцать"] = 13,
		["четырнадцать"] = 14,
		["пятнадцать"] = 15,
		["шестнадцать"] = 16,
		["семнадцать"] = 17,
		["восемнадцать"] = 18,
		["девятнадцать"] = 19,
		["двадцать"] = 20,
		["тридцать"] = 30,
		["сорок"] = 40,
		["пятьдесят"] = 50,
		["шестьдесят"] = 60,
		["семьдесят"] = 70,
		["восемьдесят"] = 80,
		["девяносто"] = 90,
		["сто"] = 100
	};

	private static readonly (string say, string app)[] Aliases = new(string, string)[73]
	{
		("телеграм", "Telegram"),
		("телега", "Telegram"),
		("дискорд", "Discord"),
		("стим", "Steam"),
		("хром", "Chrome"),
		("гугл хром", "Chrome"),
		("гугл", "Chrome"),
		("браузер", "Chrome"),
		("яндекс браузер", "Yandex"),
		("яндекс", "Yandex"),
		("опер", "Opera"),
		("эдж", "Edge"),
		("файрфокс", "Firefox"),
		("брейв", "Brave"),
		("брэйв", "Brave"),
		("брав", "Brave"),
		("спотифай", "Spotify"),
		("яндекс музык", "Яндекс Музыка"),
		("вк музык", "VK"),
		("вконтакте", "VK"),
		("ватсап", "WhatsApp"),
		("вотсап", "WhatsApp"),
		("зум", "Zoom"),
		("скайп", "Skype"),
		("обс", "OBS"),
		("эпик", "Epic Games"),
		("роблокс", "Roblox"),
		("майнкрафт", "Minecraft"),
		("варфейс", "Warface"),
		("кс", "Counter-Strike"),
		("контр", "Counter-Strike"),
		("дот", "Dota"),
		("валорант", "VALORANT"),
		("фортнайт", "Fortnite"),
		("батл нет", "Battle.net"),
		("ворд", "Word"),
		("эксель", "Excel"),
		("повер поинт", "PowerPoint"),
		("фотошоп", "Photoshop"),
		("премьер", "Premiere"),
		("вс код", "Visual Studio Code"),
		("код", "Visual Studio Code"),
		("нотепад", "Notepad"),
		("блокнот", "Блокнот"),
		("калькулятор", "Калькулятор"),
		("паинт", "Paint"),
		("пэйнт", "Paint"),
		("ножниц", "Ножницы"),
		("happ", "Happ"),
		("хапп", "Happ"),
		("амнези", "Amnezia"),
		("капкат", "CapCut"),
		("кап кат", "CapCut"),
		("вайбер", "Viber"),
		("клод", "Claude"),
		("ютуб", "YouTube"),
		("твич", "Twitch"),
		("пауэршел", "PowerShell"),
		("повершел", "PowerShell"),
		("ван драйв", "OneDrive"),
		("уан драйв", "OneDrive"),
		("вандрайв", "OneDrive"),
		("гта", "Grand Theft Auto"),
		("пубг", "PUBG"),
		("пабг", "PUBG"),
		("апекс", "Apex Legends"),
		("рокет лиг", "Rocket League"),
		("ватсап", "WhatsApp"),
		("инстаграм", "Instagram"),
		("ворд", "Word"),
		("тимс", "Teams"),
		("джипити", "ChatGPT"),
		("чат гпт", "ChatGPT")
	};

	public static double LastScore;

	private static readonly Regex Asks = new Regex("^(а |ну |пожалуйста |давай )*(открой|откройте|открыть|запусти|запустить|включи|выключи|отключи|поставь|сделай|покажи|найди|поищи|загугли|напомни|напоминание|запланируй|запиши|запомни|заметка|таймер|будильник|разбуди|засеки|останови|начни|закончи|переключи|следующ|предыдущ|громкость|сколько|какая погода|который час|что такое|кто такой|убери|отмени|добавь|продолжи|пауза|стоп|скип|заблокируй|зайди|перейди|верни|тише|громче|потише|погромче|еще|хватит|сними|заведи|создай|новая заметк|позови|продли|прибавь|убавь|увеличь|уменьши|сбрось|смени|поменяй|измени|играй\\b|назад\\b|дальше\\b|чуть |немного |погода|какая .{0,20}погода|скрин|найти|погугли|зайти|закрой\\b|закрыть\\b|закрывай\\b|вруби|выруби|скажи|напиши|позвони|блокируй|спящий режим)");

	public static bool HasSpotify
	{
		get
		{
			double lastScore = LastScore;
			AppEntry appEntry = FindApp("Spotify");
			LastScore = lastScore;
			return appEntry != null;
		}
	}

	private static string Digits(string s)
	{
		List<string> list = s.Split(' ').ToList();
		List<string> list2 = new List<string>();
		for (int i = 0; i < list.Count; i++)
		{
			if (Nums.TryGetValue(list[i], out var value))
			{
				if (value >= 20 && value % 10 == 0 && i + 1 < list.Count && Nums.TryGetValue(list[i + 1], out var value2) && value2 < 10)
				{
					value += value2;
					i++;
				}
				list2.Add(value.ToString());
			}
			else
			{
				list2.Add(list[i]);
			}
		}
		return string.Join(" ", list2).Replace("полчаса", "30 минут").Replace("полминуты", "30 секунд");
	}

	private static async Task SetRadio(RadioKind kind, bool on)
	{
		_ = 1;
		try
		{
			if (await SystemControl.GetRadioOn(kind) != on)
			{
				await SystemControl.ToggleRadio(kind);
			}
		}
		catch (Exception ex)
		{
			Log.Write("voice radio: " + ex.Message);
		}
	}

	public static string DebugFind(string what)
	{
		AppEntry appEntry = FindApp(what);
		object obj;
		if (appEntry == null)
		{
			obj = SystemApp(what)?.name;
			if (obj == null)
			{
				return $"не найдено ({LastScore:0.00})";
			}
		}
		else
		{
			obj = $"{appEntry.Name} ({LastScore:0.00})";
		}
		return (string)obj;
	}

	private static AppEntry FindApp(string what)
	{
		LastScore = 0.0;
		string w = Regex.Replace((what ?? "").ToLowerInvariant().Replace("ё", "е"), "[^\\w\\s]", " ").Trim();
		w = Regex.Replace(w, "\\s+", " ");
		if (w.Length == 0 || Hub.Apps == null)
		{
			return null;
		}
		List<AppEntry> all = Hub.Apps.All;
		AppEntry appEntry = all.FirstOrDefault((AppEntry a) => string.Equals(a.Name, w, StringComparison.OrdinalIgnoreCase));
		if (appEntry != null)
		{
			LastScore = 1.0;
			return appEntry;
		}
		List<(string, AppEntry)> list = new List<(string, AppEntry)>();
		(string, string)[] aliases = Aliases;
		for (int i = 0; i < aliases.Length; i++)
		{
			(string, string) tuple = aliases[i];
			string item = tuple.Item1;
			string name = tuple.Item2;
			AppEntry appEntry2 = (from a in all
				where Regex.IsMatch(a.Name, "(^|\\W)" + Regex.Escape(name) + "(\\W|$)", RegexOptions.IgnoreCase)
				orderby a.Name.Length
				select a).FirstOrDefault() ?? (from a in all
				where a.Name.StartsWith(name, StringComparison.OrdinalIgnoreCase)
				orderby a.Name.Length
				select a).FirstOrDefault();
			if (appEntry2 != null)
			{
				list.Add((item, appEntry2));
			}
		}
		var (appEntry3, num) = AppMatcher.Find(w, all, list);
		if (appEntry3 != null && num < 0.95 && Regex.IsMatch(w, "(^| )режим\\w*( |$)"))
		{
			LastScore = 0.0;
			return null;
		}
		LastScore = num;
		if (!(num >= 0.78))
		{
			return null;
		}
		return appEntry3;
	}

	private static (string name, string target)? SystemApp(string what)
	{
		string text = (what ?? "").ToLowerInvariant();
		if (text.Contains("загрузк"))
		{
			return ("Загрузки", "shell:Downloads");
		}
		if (Regex.IsMatch(text, "документ"))
		{
			return ("Документы", "shell:Personal");
		}
		if (Regex.IsMatch(text, "изображени|картинк|фотограф|скриншот"))
		{
			return ("Изображения", "shell:My Pictures");
		}
		if (Regex.IsMatch(text, "папк\\w* (с )?видео"))
		{
			return ("Видео", "shell:My Video");
		}
		if (Regex.IsMatch(text, "(этот|мой) компьютер"))
		{
			return ("Этот компьютер", "shell:MyComputerFolder");
		}
		if (Regex.IsMatch(text, "панель управления"))
		{
			return ("Панель управления", "control.exe");
		}
		if (Regex.IsMatch(text, "режим\\w* (в )?(пол[её]т|самол[её]т)|авиарежим"))
		{
			return ("Параметры", "ms-settings:network-airplanemode");
		}
		if (Regex.IsMatch(text, "игров\\w+ режим"))
		{
			return ("Параметры", "ms-settings:gaming-gamemode");
		}
		if (Regex.IsMatch(text, "ночн\\w+ свет"))
		{
			return ("Параметры", "ms-settings:nightlight");
		}
		if (Regex.IsMatch(text, "(настройк|параметр)\\w* звук"))
		{
			return ("Параметры", "ms-settings:sound");
		}
		if (Regex.IsMatch(text, "(настройк|параметр)\\w* (экран|монитор|диспле)"))
		{
			return ("Параметры", "ms-settings:display");
		}
		if (Regex.IsMatch(text, "(настройк|параметр)\\w* (wi|вай|интернет|сет)"))
		{
			return ("Параметры", "ms-settings:network-wifi");
		}
		if (Regex.IsMatch(text, "(настройк|параметр)\\w* (bl|блют)"))
		{
			return ("Параметры", "ms-settings:bluetooth");
		}
		if (Regex.IsMatch(text, "обновлени\\w+ (виндовс|windows)"))
		{
			return ("Параметры", "ms-settings:windowsupdate");
		}
		if (text.Contains("диспетчер"))
		{
			return ("Диспетчер задач", "taskmgr.exe");
		}
		if (text.Contains("проводник") || text.Contains("папк"))
		{
			return ("Проводник", "explorer.exe");
		}
		if (text.Contains("настройк") || text.Contains("параметр"))
		{
			return ("Параметры", "ms-settings:");
		}
		if (text.Contains("калькулятор"))
		{
			return ("Калькулятор", "calc.exe");
		}
		if (text.Contains("блокнот"))
		{
			return ("Блокнот", "notepad.exe");
		}
		if (text.Contains("корзин"))
		{
			return ("Корзина", "shell:RecycleBinFolder");
		}
		return null;
	}

	private static string Translit(string s)
	{
		Dictionary<char, string> dictionary = new Dictionary<char, string>
		{
			['а'] = "a",
			['б'] = "b",
			['в'] = "v",
			['г'] = "g",
			['д'] = "d",
			['е'] = "e",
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
			['х'] = "h",
			['ц'] = "ts",
			['ч'] = "ch",
			['ш'] = "sh",
			['щ'] = "sch",
			['ъ'] = "",
			['ы'] = "y",
			['ь'] = "",
			['э'] = "e",
			['ю'] = "yu",
			['я'] = "ya"
		};
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < s.Length; i++)
		{
			char key = s[i];
			stringBuilder.Append(dictionary.TryGetValue(key, out var value) ? value : key.ToString());
		}
		return stringBuilder.ToString();
	}

	public static TimeSpan? ParseDuration(string t)
	{
		t = " " + Regex.Replace(t, "(\\d+) с половиной (час|минут)", (Match m0) => m0.Groups[1].Value + ".5 " + m0.Groups[2].Value) + " ";
		t = t.Replace("час с половиной", "90 минут").Replace("минуту с половиной", "90 секунд");
		t = Regex.Replace(t, "(?<=\\s(?:на|через|и)\\s)(час|минуту)(?=\\s+(?:и\\s+)?\\d)", "1 $1");
		t = Regex.Replace(t, "(\\d+\\s*час\\w*\\s+(?:и\\s+)?\\d+)\\s*$", "$1 минут ");
		t = " " + t.Trim().Replace("полтора часа", "90 минут").Replace("полторы минуты", "90 секунд")
			.Replace("полтора", "1.5")
			.Replace("пару минут", "2 минуты")
			.Replace("пара минут", "2 минуты")
			.Replace("пару секунд", "5 секунд")
			.Replace("четверть часа", "15 минут") + " ";
		TimeSpan zero = TimeSpan.Zero;
		bool flag = false;
		foreach (Match item in Regex.Matches(t, "(\\d+(?:[.,]\\d+)?)\\s*(часов|часа|час|ч\\b|минут\\w*|мин\\b|м\\b|секунд\\w*|сек\\b|с\\b)"))
		{
			double value = double.Parse(item.Groups[1].Value.Replace(',', '.'), CultureInfo.InvariantCulture);
			string value2 = item.Groups[2].Value;
			zero += (value2.StartsWith("ч") ? TimeSpan.FromHours(value) : (value2.StartsWith("с") ? TimeSpan.FromSeconds(value) : TimeSpan.FromMinutes(value)));
			flag = true;
		}
		if (flag)
		{
			return zero;
		}
		if (Regex.IsMatch(t, "\\s(на|через) (одну )?минуту\\s"))
		{
			return TimeSpan.FromMinutes(1L);
		}
		if (Regex.IsMatch(t, "\\s(на|через) (один )?час\\s"))
		{
			return TimeSpan.FromHours(1);
		}
		if (Regex.IsMatch(t, "\\sна (одну )?секунду\\s"))
		{
			return TimeSpan.FromSeconds(10L);
		}
		Match match = Regex.Match(t, "тайм\\w*\\s+(?:на\\s+)?(\\d+)\\s|(?:на\\s+)?(\\d+)\\s+тайм");
		if (match.Success)
		{
			return TimeSpan.FromMinutes(int.Parse((match.Groups[1].Success && match.Groups[1].Value != "") ? match.Groups[1].Value : match.Groups[2].Value));
		}
		return null;
	}

	private static TimeSpan? AlarmAt(string t)
	{
		bool flag = Regex.IsMatch(t, "будильник|разбуди");
		if (!flag && !Regex.IsMatch(t, "тайм"))
		{
			return null;
		}
		Match match = Regex.Match(t, "\\s(?:на|в|к)\\s+(\\d{1,2})(?:\\s*(час\\w*))?(?:[:.\\s]\\s*(\\d{2})(?:\\s*минут\\w*)?)?(?:\\s+(утра|дня|вечера|ночи))?(?=\\s|$)(?!\\s*(?:минут|секунд|сек|мин)\\w*)");
		if (!match.Success)
		{
			return null;
		}
		bool success = match.Groups[4].Success;
		if (!flag && !success)
		{
			return null;
		}
		if (!success && match.Groups[2].Success && !match.Groups[3].Success && int.Parse(match.Groups[1].Value) <= 4)
		{
			return null;
		}
		int num = int.Parse(match.Groups[1].Value);
		int num2 = (match.Groups[3].Success ? int.Parse(match.Groups[3].Value) : 0);
		string value = match.Groups[4].Value;
		bool flag2 = ((value == "дня" || value == "вечера") ? true : false);
		if (flag2 && num < 12)
		{
			num += 12;
		}
		if (match.Groups[4].Value == "ночи" && num == 12)
		{
			num = 0;
		}
		if (num > 23 || num2 > 59)
		{
			return null;
		}
		DateTime dateTime = DateTime.Today.AddHours(num).AddMinutes(num2);
		if (dateTime <= DateTime.Now)
		{
			dateTime = dateTime.AddDays(1.0);
		}
		return dateTime - DateTime.Now;
	}

	public static (string Intent, TimeSpan? Dur) ParseTimer(string t, bool alarmRinging, bool timerActive)
	{
		t = t.Trim(' ', '.', '!', '?', ',');
		bool flag = Regex.IsMatch(t, "тайм|засек|отсчет|секундомер|будильник");
		if (alarmRinging && Regex.IsMatch(t, "^(еще раз|ещё раз|повтори|повтор|снова|заново|опять|еще|ещё)$"))
		{
			return (Intent: "again", Dur: null);
		}
		if (alarmRinging && Regex.IsMatch(t, "^(ну\\s)?(выключ|отключ|отмен|убер|убир|сброс|удал|стоп|останов|прекрат|законч|хватит|вырубай|выруби|достаточно|ок|окей|понял|поняла|тихо|замолчи|заткнись|всё|все|спасибо|хорошо|ладно|да)"))
		{
			return (Intent: "alarm-off", Dur: null);
		}
		if (alarmRinging && flag && Regex.IsMatch(t, "выключ|отключ|отмен|убер|убир|сброс|удал|стоп|останов|прекрат|законч|хватит|вырубай|выруби|достаточно"))
		{
			return (Intent: "alarm-off", Dur: null);
		}
		if (!Regex.IsMatch(t, "выключ|отключ|отмен|убер|убир|сброс|удал|стоп|останов|прекрат|законч|хватит|вырубай|выруби|достаточно"))
		{
			TimeSpan? timeSpan = AlarmAt(t);
			if (timeSpan.HasValue)
			{
				TimeSpan valueOrDefault = timeSpan.GetValueOrDefault();
				return (Intent: "alarm", Dur: valueOrDefault);
			}
		}
		TimeSpan? item = ParseDuration(t);
		if (flag || timerActive)
		{
			if (item.HasValue && Regex.IsMatch(t, "(добав|прибав|продли|накин|плюс)"))
			{
				return (Intent: "add", Dur: item);
			}
			if (item.HasValue && timerActive && Regex.IsMatch(t, "^(еще|ещё)\\s"))
			{
				return (Intent: "add", Dur: item);
			}
		}
		if (flag)
		{
			if (Regex.IsMatch(t, "(пауз|приостанов|подожди|замри)"))
			{
				return (Intent: "pause", Dur: null);
			}
			if (Regex.IsMatch(t, "(продолж|возобнов|сними с паузы|сними паузу|дальше|сними)"))
			{
				return (Intent: "resume", Dur: null);
			}
		}
		if ((flag || timerActive) && Regex.IsMatch(t, "сколько.*(остал|времени|минут)|остал\\w*.*сколько"))
		{
			return (Intent: "left", Dur: null);
		}
		if (flag)
		{
			if (Regex.IsMatch(t, "выключ|отключ|отмен|убер|убир|сброс|удал|стоп|останов|прекрат|законч|хватит|вырубай|выруби|достаточно"))
			{
				return (Intent: "off", Dur: null);
			}
			if (!item.HasValue && Regex.IsMatch(t, "(еще раз|ещё раз|повтор|снова|заново|опять)"))
			{
				return (Intent: "again", Dur: null);
			}
			if (item.HasValue && item.Value > TimeSpan.Zero)
			{
				return (Intent: "start", Dur: Clamp(item.Value));
			}
			if (Regex.IsMatch(t, "(постав|завед|запуст|включ|сделай|засек|начни|давай)"))
			{
				return (Intent: "ask", Dur: null);
			}
		}
		if (timerActive && Regex.IsMatch(t, "^(выключ|отключ|отмен|убер|убир|сброс|удал|останов|прекрат|законч|выруби)\\w*$"))
		{
			return (Intent: "off", Dur: null);
		}
		if (timerActive && Regex.IsMatch(t, "сколько\\s+(еще\\s+)?остал"))
		{
			return (Intent: "left", Dur: null);
		}
		if (item.HasValue && Regex.IsMatch(t, "^((поставь|заведи|засеки|разбуди меня|разбуди|позови меня|позови)\\s+)?(на|через)?\\s*\\d"))
		{
			return (Intent: "start", Dur: Clamp(item.Value));
		}
		return (Intent: null, Dur: null);
	}

	private static TimeSpan Clamp(TimeSpan d)
	{
		if (!(d < TimeSpan.FromSeconds(5L)))
		{
			if (!(d > TimeSpan.FromHours(24)))
			{
				return d;
			}
			return TimeSpan.FromHours(24);
		}
		return TimeSpan.FromSeconds(5L);
	}

	public static string Normalize(string original)
	{
		return Regex.Replace(Regex.Replace(Regex.Replace(Regex.Replace(Digits(Regex.Replace(Regex.Replace(original.ToLowerInvariant().Replace("ё", "е").Replace("%", " процентов "), "(\\d),(\\d)", "$1.$2"), "[^\\w\\s:\\.]", " ").Trim()), "\\bминут(?:ок|очек)\\b", "минут"), "\\bминут(?:ку|очку)\\b", "минуту"), "(?<!\\d )\\b(минут|часов|часа|секунд) (?:на )?(\\d+)(?=$| (?!минут|час|секунд))", "$2 $1"), "\\s+", " ");
	}

	private static string RemindFirst(string s)
	{
		return Regex.Replace(s, "^\\s*((?:через|завтра|послезавтра|сегодня|вечером|утром|днем|днём|в|к)\\b.{0,40}?)\\s+напомни(?:те)?(?:\\s+мне)?\\s+(?=\\S)", "напомни $1 ", RegexOptions.IgnoreCase);
	}

	public static string DebugTimer(string line)
	{
		bool alarmRinging = line.StartsWith("[ring]");
		bool timerActive = line.Contains("[active]");
		var (text, timeSpan) = ParseTimer(Normalize(Regex.Replace(line, "\\[\\w+\\]\\s*", "")), alarmRinging, timerActive);
		if (text != null)
		{
			return text + (timeSpan.HasValue ? (" " + Fmt.Time(timeSpan.Value)) : "");
		}
		return "—";
	}

	private static string Forms(string s)
	{
		(string, string)[] array = new(string, string)[4]
		{
			("открывай|открыть|откройте", "открой"),
			("запускай|запустить", "запусти"),
			("включай|включить|врубай", "включи"),
			("выключай|выключить|вырубай", "выключи")
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string) tuple = array[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			s = Regex.Replace(s, "^\\s*(?:" + item + ")\\b", item2, RegexOptions.IgnoreCase);
		}
		return s;
	}

	public static void Missed(string title, string sub)
	{
		IslandWindow island = Hub.Island;
		if (island != null && !island.IsOpen && !island.InGame && !island.FullscreenNow)
		{
			island.ShowActivity("\ue720", "#636366", Loc.T(title), Loc.T(sub), null, 2.6, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
		}
	}

	private static bool Loose(string t, bool quiet)
	{
		double lastScore = LastScore;
		string text = VoiceLoose.Find(t, (string x) => (FindApp(x) == null) ? ((double)((VoiceParse.Site(x).HasValue || SystemApp(x).HasValue) ? 1 : 0)) : LastScore, ParseDuration);
		LastScore = lastScore;
		if (text == null || text == t)
		{
			return false;
		}
		Log.Write("voice: own words");
		Execute(text, quiet, loose: false);
		return true;
	}

	public static void Execute(string original, bool quiet = false, bool loose = true)
	{
		original = VoiceParse.Strip(original);
		IslandWindow island = Hub.Island;
		string t = Normalize(original);
		if (PowerTimer.Active && VoiceParse.StopPower(t, PowerTimer.From != null))
		{
			Log.Write("voice: power-cancel");
			VoiceDo.Run(new VoiceParse.Ask("power-cancel"), original);
			return;
		}
		bool flag = island.AlarmRinging && ParseTimer(t, alarmRinging: true, Hub.Timer.Active).Intent != null;
		if (!flag)
		{
			MyCommand myCommand = MyCommands.Find(original);
			if (myCommand != null)
			{
				Log.Write("voice: my command");
				MyCommands.Run(myCommand);
				return;
			}
		}
		original = RemindFirst(Forms(original));
		t = Normalize(original);
		VoiceParse.Ask ask = ((island.AlarmRinging && ParseTimer(t, alarmRinging: true, Hub.Timer.Active).Intent != null) ? null : VoiceParse.Parse(t, ParseDuration(t), DateTime.Now));
		if (ask != null)
		{
			Log.Write("voice: " + ask.Id);
			try
			{
				VoiceDo.Run(ask, original);
				return;
			}
			catch (Exception ex)
			{
				Log.Write("voice " + ask.Id + ": " + ex);
				return;
			}
		}
		if (!flag && !WakeEngine.Knows(MyCommands.Key(original)) && ParseTimer(t, alarmRinging: false, Hub.Timer.Active).Intent == null)
		{
			MyCommand myCommand2 = MyCommands.Find(original, near: true);
			if (myCommand2 != null)
			{
				Log.Write("voice: my command, close");
				MyCommands.Run(myCommand2);
				return;
			}
		}
		Match match = Regex.Match(t, "^(?:закрой|закрывай|сверни|выйди из) (.+)$");
		if (quiet)
		{
			string text = WakeEngine.Canon(t);
			if (text != null && text != t && !Asks.IsMatch(t))
			{
				Execute(text);
				return;
			}
		}
		bool flag2 = quiet && (WakeEngine.Canon(t) != null || ParseTimer(t, alarmRinging: false, Hub.Timer.Active).Intent != null || (t.Split(' ').Length <= 3 && FindApp(original) != null && LastScore >= 0.95));
		if (quiet && !flag2 && !Asks.IsMatch(t) && (!match.Success || FindApp(match.Groups[1].Value) == null))
		{
			if (loose && Loose(t, quiet))
			{
				return;
			}
			if (VoiceParse.Question(t))
			{
				island.ShowActivity("\ue99a", "#5E5CE6", "Спросить у нейросети?", "«" + original + "»", delegate
				{
					island.AiP.AskText(original);
				}, 6.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			}
			else if (loose && t.Split(' ').Length <= 8)
			{
				Missed("Не понял", "«" + original + "»");
			}
			return;
		}
		var (text2, timeSpan) = ParseTimer(t, island.AlarmRinging, Hub.Timer.Active);
		switch (text2)
		{
		case "alarm-off":
			island.DismissAlarm();
			return;
		case "off":
			if (Hub.Timer.Active)
			{
				Hub.Timer.Reset();
				Ok("\ue916", "#FF9F0A", "Таймер выключен");
			}
			else
			{
				Ok("\ue916", "#636366", "Таймер и так не запущен");
			}
			return;
		case "pause":
			if (Hub.Timer.Running)
			{
				Hub.Timer.Pause();
				Ok("\ue769", "#FF9F0A", string.Format(Loc.T("Таймер на паузе · осталось {0}"), Fmt.Time(Hub.Timer.Remaining)));
			}
			else
			{
				Ok("\ue916", "#636366", "Таймер не запущен");
			}
			return;
		case "resume":
			if (Hub.Timer.Active && !Hub.Timer.Running)
			{
				Hub.Timer.Resume();
				Ok("\ue768", "#FF9F0A", string.Format(Loc.T("Таймер идёт · осталось {0}"), Fmt.Time(Hub.Timer.Remaining)));
			}
			else if (Hub.Timer.Running)
			{
				Ok("\ue916", "#FF9F0A", string.Format(Loc.T("Таймер уже идёт · осталось {0}"), Fmt.Time(Hub.Timer.Remaining)));
			}
			else
			{
				Ok("\ue916", "#636366", "Таймер не запущен");
			}
			return;
		case "left":
			if (Hub.Timer.Active)
			{
				Ok("\ue916", "#FF9F0A", string.Format(Loc.T(Hub.Timer.Running ? "Осталось {0}" : "Осталось {0} · на паузе"), Fmt.Time(Hub.Timer.Remaining)));
			}
			else
			{
				Ok("\ue916", "#636366", "Таймер не запущен");
			}
			return;
		case "add":
			if (Hub.Timer.Active)
			{
				Hub.Timer.Add(timeSpan.Value);
				Ok("\ue916", "#FF9F0A", string.Format(Loc.T("Добавил {0} · осталось {1}"), Fmt.Time(timeSpan.Value), Fmt.Time(Hub.Timer.Remaining)));
			}
			else
			{
				Hub.Timer.Start(timeSpan.Value);
				Ok("\ue916", "#FF9F0A", string.Format(Loc.T("Таймер на {0}"), Fmt.Time(timeSpan.Value)));
			}
			return;
		case "again":
		{
			if (island.AlarmRinging)
			{
				island.DismissAlarm();
			}
			TimeSpan timeSpan2 = ((Hub.Timer.LastTotal > TimeSpan.Zero) ? Hub.Timer.LastTotal : TimeSpan.FromMinutes(5L));
			Hub.Timer.Start(timeSpan2);
			Ok("\ue916", "#FF9F0A", string.Format(Loc.T("Таймер на {0}"), Fmt.Time(timeSpan2)));
			return;
		}
		case "start":
			if (island.AlarmRinging)
			{
				island.DismissAlarm();
			}
			Hub.Timer.Start(timeSpan.Value);
			Ok("\ue916", "#FF9F0A", string.Format(Loc.T("Таймер на {0}"), Fmt.Time(timeSpan.Value)));
			return;
		case "alarm":
			if (island.AlarmRinging)
			{
				island.DismissAlarm();
			}
			Hub.Timer.Start(timeSpan.Value);
			Ok("\ue916", "#FF9F0A", string.Format(Loc.T("Будильник на {0}"), DateTime.Now.Add(timeSpan.Value).ToString("HH:mm")));
			return;
		case "ask":
			Ok("\ue916", "#636366", "На сколько поставить? Скажите «таймер на 5 минут»");
			return;
		}
		if (Regex.IsMatch(t, "^не (делай|включай|выключай|открывай|закрывай|запускай|ставь|трогай|убавляй|прибавляй|переключай|меняй|убирай|надо|нужно) "))
		{
			if (!quiet)
			{
				Ok("\ue720", "#636366", "Хорошо, не трогаю");
			}
			return;
		}
		if (Regex.IsMatch(t, "^(напомни|напоминание|запланируй)"))
		{
			CalEvent calEvent = CalendarService.Parse(Digits(Regex.Replace(original, "^\\s*(напомни(те)?|напоминание|запланируй)\\s*(мне)?\\s*", "", RegexOptions.IgnoreCase)), DateTime.Today);
			Hub.Calendar.Add(calEvent);
			Ok("\ue787", "#FF453A", string.Format(Loc.T("Напоминание: {0}"), calEvent.Title + " · " + calEvent.WhenText));
			if (calEvent.Note != null)
			{
				island.ShowActivity("\ue787", "#FF453A", string.Format(Loc.T("Напоминание: {0}"), calEvent.Title), Loc.T(calEvent.Note), null, 5.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			}
			return;
		}
		if (Regex.IsMatch(t, "^(заметка|запиши|запомни|(создай|сделай|добавь|новая) заметк[уа])"))
		{
			string text3 = Regex.Replace(original, "^\\s*((создай|сделай|добавь|новая)\\s+заметк[уа]|заметка|запиши|запомни)\\s*", "", RegexOptions.IgnoreCase);
			Hub.Notes.Add(text3);
			Ok("\ue70b", "#FFD60A", "Заметка сохранена");
			return;
		}
		if (Regex.IsMatch(t, "^((включи|поставь|давай|переключи|переключи на) )?(следующ\\w*|дальше|друг\\w+ (песн|трек|музык)\\w*|скип|переключи)( (песн|трек|музык|композиц)\\w*)?( дальше)?$|^(переключи|смени) (песню|трек|музыку)$"))
		{
			Hub.Media.Next();
			Ok("\ue893", "#FF2D55", "Следующая песня");
			return;
		}
		if (Regex.IsMatch(t, "^((включи|поставь|давай|верни|переключи на) )?(предыдущ\\w*|прошл\\w*)( (песн|трек|музык|композиц)\\w*)?$|^верни (песню|трек)$|^(песню |трек )?назад$"))
		{
			Hub.Media.Previous();
			Ok("\ue892", "#FF2D55", "Предыдущая песня");
			return;
		}
		bool flag3 = Regex.IsMatch(t, "^(сделай |нажми |поставь )?(музыку |песню |видео )?(на )?пауз\\w*$|^(останови|выключи|отключи|выруби|убери|поставь на паузу|стоп) (музык|песн|трек|видео)\\w*$");
		if (!flag3)
		{
			bool flag4 = ((t == "стоп" || t == "останови") ? true : false);
			flag3 = flag4;
		}
		if (flag3)
		{
			if (IslandRadio.Active)
			{
				IslandRadio.Stop();
			}
			else if (Hub.Media.IsPlaying)
			{
				Hub.Media.PlayPause();
			}
			Ok("\ue769", "#FF2D55", "Пауза");
			return;
		}
		if (Regex.IsMatch(t, "^(включи|вруби|запусти|продолжи|верни|давай) (музыку|песню|видео|играть)$|^(продолжи|продолжай|играй|воспроизведи|сними с паузы)( музыку| песню| видео)?$"))
		{
			if (!Hub.Media.IsPlaying)
			{
				Hub.Media.PlayPause();
			}
			Ok("\ue768", "#FF2D55", "Играет");
			return;
		}
		Match match2 = Regex.Match(t, "громкость.*?(\\d+)");
		if (match2.Success)
		{
			AudioVolume.Set01((double)Math.Clamp(int.Parse(match2.Groups[1].Value), 0, 100) / 100.0);
			return;
		}
		if (t.Contains("громче"))
		{
			AudioVolume.Set01(AudioVolume.Get01() + 0.12);
			return;
		}
		if (t.Contains("тише"))
		{
			AudioVolume.Set01(AudioVolume.Get01() - 0.12);
			return;
		}
		if (Regex.IsMatch(t, "останови запись|стоп запись|закончи запись"))
		{
			if (Hub.Recorder.Recording)
			{
				Hub.Recorder.Stop();
			}
			return;
		}
		if (Regex.IsMatch(t, "запис\\w* экран|начни запись"))
		{
			Hub.Recorder.Start();
			return;
		}
		if (Regex.IsMatch(t, "скрин|снимок экрана"))
		{
			Hub.Screen.FullScreen();
			return;
		}
		if (Regex.IsMatch(t, "^сколько (еще )?(осталось|времени осталось)( времени)?$"))
		{
			Ok("\ue916", "#636366", "Таймер не запущен");
			return;
		}
		bool flag5 = Regex.IsMatch(t, "^(найди|поищи|загугли|что такое|кто такой)");
		if (!flag5 && t.Contains("погод"))
		{
			island.Expand(island.WeatherP);
			return;
		}
		if (Regex.IsMatch(t, "^(который (сейчас )?час|сколько (сейчас )?(времени|время)|(скажи |какое (сейчас )?)?время)( сейчас)?$"))
		{
			Ok("\ue823", "#0A84FF", string.Format(Loc.T("Сейчас {0}"), DateTime.Now.ToString("HH:mm")));
			return;
		}
		if (!flag5 && t.Contains("календар"))
		{
			island.Expand(island.CalendarP);
			return;
		}
		if (!flag5 && t.Contains("виджет"))
		{
			island.Expand(island.WidgetsP);
			return;
		}
		if (Regex.IsMatch(t, "^((включи|покажи|запусти|открой) )?(режим ожидания|заставк\\w)$"))
		{
			Hub.Idle.Show();
			return;
		}
		if (Regex.IsMatch(t, "^((давай |хочу )?(поиграем|поиграть|играть)|((открой|запусти|включи) )?(игру|игра|звездопад)( острова| звездопад)?)$"))
		{
			island.OpenGame();
			return;
		}
		if (Regex.IsMatch(t, "^((за)?блокируй|блокировка|(открой |покажи )?экран блокировки|(включи|сделай|поставь) блокировку|поставь на блокировку)( (мне|мой))?( (компьютер|комп|пк|ноутбук|ноут|систем|винд|windows|экран)\\w*)?$"))
		{
			SystemControl.Lock();
			return;
		}
		if (Regex.IsMatch(t, "^(включи )?спящий режим$"))
		{
			island.Expand(island.ControlP);
			return;
		}
		bool flag6 = !Regex.IsMatch(t, "^(выключи|отключи)");
		if (Regex.IsMatch(t, "^(включи|выключи|отключи)\\s+(вай ?фай|wi ?fi|wifi|интернет)"))
		{
			SetRadio(RadioKind.WiFi, flag6);
			Ok("\ue701", "#0A84FF", Loc.T(flag6 ? "Wi-Fi включён" : "Wi-Fi выключен"));
			return;
		}
		if (Regex.IsMatch(t, "^(включи|выключи|отключи)\\s+(блютуз|bluetooth)"))
		{
			SetRadio(RadioKind.Bluetooth, flag6);
			Ok("\ue702", "#0A84FF", Loc.T(flag6 ? "Bluetooth включён" : "Bluetooth выключен"));
			return;
		}
		if (Regex.IsMatch(t, "^(включи|открой|запусти)\\s+(впн|vpn)"))
		{
			SystemControl.OpenVpn();
			return;
		}
		match2 = Regex.Match(t, "^(?:закрой|закрыть|закрывай|сверни|свернуть|удали|удалить|выйди из|выйти из|выключи|выключить|выруби|вырубай|отключи|убери|останови|заверши|спрячь)(?: (?:мне|это|программу|приложение|игру|сайт|окно))* (.+)$");
		if (match2.Success && ((FindApp(match2.Groups[1].Value) != null && LastScore >= 0.88) || VoiceParse.Site(match2.Groups[1].Value).HasValue))
		{
			Ok("\ue720", "#636366", "Закрывать программы я не умею");
			return;
		}
		match2 = Regex.Match(original, "(?:^|\\s)(открой|открыть|откройте|запусти|запустить|включи|поставь|зайди\\s+в|зайди\\s+на|перейди\\s+в)\\s+(.+)$", RegexOptions.IgnoreCase);
		if (match2.Success)
		{
			string what = match2.Groups[2].Value.Trim(' ', '.', '!', ',');
			AppEntry appEntry = FindApp(what);
			(string, string)? tuple2 = SystemApp(what);
			if (tuple2.HasValue)
			{
				(string, string) valueOrDefault = tuple2.GetValueOrDefault();
				var (text4, _) = valueOrDefault;
				if (text4 != null)
				{
					string item = valueOrDefault.Item2;
					if (item != null && ((item.StartsWith("ms-settings:") && item.Length > 12) || item == "shell:MyComputerFolder"))
					{
						ScreenTools.Open(item);
						Ok("\ue713", "#5E5CE6", string.Format(Loc.T("Открываю {0}"), Loc.T(text4)));
						return;
					}
				}
			}
			if (appEntry != null && LastScore < 0.95 && !what.Contains(' ') && SystemApp(what).HasValue)
			{
				appEntry = null;
			}
			if (appEntry == null || LastScore < 0.95)
			{
				(string, string)? tuple4 = VoiceParse.Site(what);
				if (tuple4.HasValue)
				{
					(string, string) valueOrDefault2 = tuple4.GetValueOrDefault();
					var (text5, _) = valueOrDefault2;
					if (text5 != null)
					{
						string item2 = valueOrDefault2.Item2;
						if (item2 != null)
						{
							ScreenTools.Open(item2);
							Ok("\ue774", "#0A84FF", string.Format(Loc.T("Открываю {0}"), text5));
							return;
						}
					}
				}
			}
			if (appEntry != null)
			{
				AppIndex.Launch(appEntry.Path);
				Ok("\ue71d", "#5E5CE6", string.Format(Loc.T("Открываю {0}"), appEntry.Name));
				return;
			}
			(string, string)? tuple6 = SystemApp(what);
			if (tuple6.HasValue)
			{
				ScreenTools.Open(tuple6.Value.Item2);
				Ok("\ue71d", "#5E5CE6", string.Format(Loc.T("Открываю {0}"), Loc.T(tuple6.Value.Item1)));
				return;
			}
			if (Regex.IsMatch(what, "^[\\w\\-]+(\\.[\\w\\-]+)+$"))
			{
				ScreenTools.Open("https://" + what);
				Ok("\ue774", "#0A84FF", string.Format(Loc.T("Открываю {0}"), what));
				return;
			}
			if (Regex.IsMatch(match2.Groups[1].Value, "включи|поставь", RegexOptions.IgnoreCase))
			{
				if (HasSpotify || !string.IsNullOrEmpty(Settings.Current.MusicService))
				{
					VoiceDo.Song(what, original);
					return;
				}
				if (Hub.Media.HasMedia && !Hub.Media.IsPlaying)
				{
					Hub.Media.PlayPause();
					Ok("\ue768", "#FF2D55", "Играет");
					return;
				}
			}
			island.ShowActivity("\ue721", "#636366", string.Format(Loc.T("Не нашёл «{0}» на компьютере"), what), "Нажмите, чтобы поискать в интернете", delegate
			{
				ScreenTools.Open("https://www.google.com/search?q=" + Uri.EscapeDataString(what));
			}, 5.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			return;
		}
		if (t.Split(' ').Length <= 4)
		{
			AppEntry appEntry2 = FindApp(original);
			if (appEntry2 != null && LastScore >= 0.88)
			{
				AppIndex.Launch(appEntry2.Path);
				Ok("\ue71d", "#5E5CE6", string.Format(Loc.T("Открываю {0}"), appEntry2.Name));
				return;
			}
		}
		match2 = Regex.Match(original, "^\\s*(найди|поищи|загугли|что такое|кто такой)\\s+(.+)$", RegexOptions.IgnoreCase);
		string text6 = (match2.Success ? match2.Groups[2].Value : original);
		if (match2.Success)
		{
			ScreenTools.Open("https://www.google.com/search?q=" + Uri.EscapeDataString(text6));
			Ok("\ue721", "#0A84FF", string.Format(Loc.T("Ищу «{0}»"), text6));
		}
		else if (!loose || !Loose(t, quiet))
		{
			island.ShowActivity("\ue720", "#636366", "Не понял команду · нажмите, чтобы поискать", "«" + original + "»", delegate
			{
				ScreenTools.Open("https://www.google.com/search?q=" + Uri.EscapeDataString(original));
			}, 4.5, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
		}
		void Ok(string glyph, string color, string title)
		{
			island.ShowActivity(glyph, color, title, "«" + original + "»", null, 3.2, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
		}
	}
}
