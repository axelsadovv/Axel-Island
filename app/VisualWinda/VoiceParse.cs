using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace VisualWinda;

public static class VoiceParse
{
	public sealed record Ask(string Id, string Arg = "", int N = 0);

	private const string On = "(?:включи|включить|включай|вруби|врубай|поставь|запусти|активируй|верни|сделай|покажи|хочу|давай)";

	private const string Off = "(?:выключи|выключить|выключай|отключи|вырубай|выруби|убери|сними|останови|спрячь|закрой|стоп|хватит)";

	private const string Pc = "(?:компьютер|комп|пк|ноутбук|ноут|систему|винду|виндовс|windows)";

	private const string My = "(?:мой |мои |мою |мне |все |вкладку |страницу |раздел )*";

	private static readonly (string stem, string hex, string name)[] Colors = new(string, string, string)[23]
	{
		("салатов", "#3F7D20", "салатовый"),
		("лайм", "#3F7D20", "салатовый"),
		("темно зелен", "#0B3D2E", "тёмно-зелёный"),
		("зелен", "#14753C", "зелёный"),
		("темно син", "#0A2A66", "тёмно-синий"),
		("син", "#1E3A8A", "синий"),
		("голуб", "#0B6FA4", "голубой"),
		("бирюзов", "#00706B", "бирюзовый"),
		("бордов", "#5A0E24", "бордовый"),
		("красн", "#A81E1E", "красный"),
		("малинов", "#A3154F", "малиновый"),
		("розов", "#BE185D", "розовый"),
		("фиолетов", "#6D28D9", "фиолетовый"),
		("сиренев", "#7551B5", "сиреневый"),
		("лавандов", "#7551B5", "лавандовый"),
		("оранжев", "#B45309", "оранжевый"),
		("желт", "#E3B505", "жёлтый"),
		("золот", "#A87900", "золотой"),
		("коричнев", "#5C3317", "коричневый"),
		("бежев", "#FFF4E0", "бежевый"),
		("бел", "#F2F2F5", "белый"),
		("сер", "#3A3A3C", "серый"),
		("черн", "#000000", "чёрный")
	};

	private static readonly (string stem, string id)[] Themes = new(string, string)[13]
	{
		("полноч", "midnight"),
		("графит", "graphite"),
		("стекл", "glass"),
		("весн|весен", "spring"),
		("лето|летн", "summer"),
		("осен", "autumn"),
		("новогод|новый год|нового года", "newyear"),
		("зим", "winter"),
		("океан|морск", "ocean"),
		("лес", "forest"),
		("закат", "sunset"),
		("роз", "rose"),
		("лаванд", "lavender")
	};

	private static readonly (string re, string page)[] Pages = new(string, string)[12]
	{
		("заметки|заметок|дела|список дел", "notes"),
		("буфер обмена|буфер|историю копирования", "clip"),
		("таймер|таймеры", "timer"),
		("друзей|сообщество|чат с друзьями|список друзей", "friends"),
		("нейросеть|нейронку|ии|искусственный интеллект", "ai"),
		("панель управления острова|управление|пульт управления", "control"),
		("плеер|музыкальный плеер", "music"),
		("погоду|прогноз погоды|прогноз", "weather"),
		("календарь", "calendar"),
		("виджеты", "widgets"),
		("главную|главный экран", "home"),
		("звездопад", "game")
	};

	private static readonly (string re, string name, string url, string search)[] Sites = new(string, string, string, string)[19]
	{
		("ютуб|ютьюб|youtube", "YouTube", "https://www.youtube.com", "https://www.youtube.com/results?search_query={0}"),
		("вконтакте|вк|vk", "ВКонтакте", "https://vk.com", "https://vk.com/search?q={0}"),
		("тик ?ток|tiktok", "TikTok", "https://www.tiktok.com", "https://www.tiktok.com/search?q={0}"),
		("твич|twitch", "Twitch", "https://www.twitch.tv", "https://www.twitch.tv/search?term={0}"),
		("почту|gmail|джимейл|гмейл", "Gmail", "https://mail.google.com", "https://mail.google.com/mail/u/0/#search/{0}"),
		("яндекс почту", "Яндекс Почта", "https://mail.yandex.ru", null),
		("википедию|википедии|вики", "Википедия", "https://ru.wikipedia.org", "https://ru.wikipedia.org/w/index.php?search={0}"),
		("яндекс карт(?:ы|ах|е)|карты|картах|карте", "Яндекс Карты", "https://yandex.ru/maps", "https://yandex.ru/maps/?text={0}"),
		("переводчик", "Переводчик", "https://translate.google.com", null),
		("кинопоиск|кинопоиске", "Кинопоиск", "https://www.kinopoisk.ru", "https://www.kinopoisk.ru/index.php?kp_query={0}"),
		("озон|озоне|ozon", "Ozon", "https://www.ozon.ru", "https://www.ozon.ru/search/?text={0}"),
		("вайлдберриз|вайлдберрис|валберис|wildberries", "Wildberries", "https://www.wildberries.ru", "https://www.wildberries.ru/catalog/0/search.aspx?search={0}"),
		("авито|avito", "Авито", "https://www.avito.ru", "https://www.avito.ru/rossiya?q={0}"),
		("госуслуги", "Госуслуги", "https://www.gosuslugi.ru", null),
		("инстаграм|instagram", "Instagram", "https://www.instagram.com", null),
		("пинтерест|pinterest", "Pinterest", "https://www.pinterest.com", "https://www.pinterest.com/search/pins/?q={0}"),
		("гитхаб|github", "GitHub", "https://github.com", "https://github.com/search?q={0}"),
		("гугл|google", "Google", "https://www.google.com", "https://www.google.com/search?q={0}"),
		("яндекс|yandex", "Яндекс", "https://ya.ru", "https://yandex.ru/search/?text={0}")
	};

	private static readonly Regex Polite = new Regex("^\\s*(?:(?:а|ну|так|слушай|пожалуйста|пожалуйста,|давай|можешь|будь добра?|плиз)[\\s,]+)+", RegexOptions.IgnoreCase);

	public static string ColorHex(string name)
	{
		return Colors.FirstOrDefault(((string stem, string hex, string name) c) => c.name == name).hex;
	}

	public static (string name, string url)? Site(string what)
	{
		string input = VoiceCommands.Normalize(what ?? "");
		input = Regex.Replace(input, "^(сайт|страницу|вкладку)\\s+", "");
		(string, string, string, string)[] sites = Sites;
		for (int i = 0; i < sites.Length; i++)
		{
			(string, string, string, string) tuple = sites[i];
			if (Regex.IsMatch(input, "^(?:" + tuple.Item1 + ")$"))
			{
				return (tuple.Item2, tuple.Item3);
			}
		}
		return null;
	}

	public static bool StopPower(string t, bool soon)
	{
		t = Regex.Replace(t, "^((нет|ой|ну|да|все|эй) )+(?=\\S)", "");
		if (Is(t, "(отмени|отменяй|отменить|отмена|останови|остановить|убери|сбрось)( (выключени\\w+|перезагрузк\\w+|сон|отсчет\\w*|таймер выключения))?( (?:компьютер|комп|пк|ноутбук|ноут|систему|винду|виндовс|windows)\\w*)?") && (soon || t.Contains(' ')))
		{
			return true;
		}
		if (Is(t, "не (надо |нужно |смей )?(выключай|выключать|выключайся|выключи|перезагружай|перезагружать|перезагружайся|усыпляй|усыплять)( (?:компьютер|комп|пк|ноутбук|ноут|систему|винду|виндовс|windows)\\w*)?"))
		{
			return true;
		}
		if (soon)
		{
			return Is(t, "нет|не надо|не нужно|стоп|стой|постой|подожди|погоди|хватит|остановись|прекрати|не сейчас|я передумал\\w*|передумал\\w*");
		}
		return false;
	}

	public static string Strip(string original)
	{
		string input = Polite.Replace(original ?? "", "");
		input = Regex.Replace(input, "[\\s,]+(?:пожалуйста|плиз)[\\s.!?]*$", "", RegexOptions.IgnoreCase);
		if (input.Trim().Length != 0)
		{
			return input.Trim();
		}
		return (original ?? "").Trim();
	}

	private static bool Is(string t, string re)
	{
		return Regex.IsMatch(t, "^(?:" + re + ")$");
	}

	public static Ask Parse(string t, TimeSpan? dur, DateTime now)
	{
		t = Regex.Replace(Regex.Replace(t, "\\.(?=\\s|$)", " "), "\\s+", " ").Trim();
		if (t.Length == 0)
		{
			return null;
		}
		if (Is(t, "(что ты (умеешь|можешь)|что умеешь|(какие|покажи|открой|список)( у тебя)?( есть)? команды?|список команд|что (можно|тебе) (тебе )?сказать|помощь|помоги|справка)"))
		{
			return new Ask("help");
		}
		if (Is(t, "привет\\w*|здравствуй\\w*|доброе утро|добрый (день|вечер)"))
		{
			return new Ask("hello");
		}
		if (Is(t, "спасибо( большое)?|благодарю|молодец|умница"))
		{
			return new Ask("thanks");
		}
		if (Is(t, "ты (тут|здесь|меня слышишь|слышишь меня|слышишь)|слышишь( меня)?"))
		{
			return new Ask("here");
		}
		if (Is(t, "ничего|забудь|не надо|неважно|я не тебе|отбой"))
		{
			return new Ask("nothing");
		}
		if (Regex.IsMatch(t, "секундомер"))
		{
			if (Regex.IsMatch(t, "сброс|обнул|убери|закрой"))
			{
				return new Ask("sw-reset");
			}
			if (Regex.IsMatch(t, "стоп|останов|выключ|пауз|отключ"))
			{
				return new Ask("sw-stop");
			}
			if (Is(t, "((?:включи|включить|включай|вруби|врубай|поставь|запусти|активируй|верни|сделай|покажи|хочу|давай) |открой |начни |продолжи |засеки )?секундомер"))
			{
				return new Ask("sw-start");
			}
		}
		if (Is(t, "(отмени|останови|убери|сбрось) (выключение|перезагрузку|таймер выключения|сон)( компьютера)?|не (выключай|перезагружай)( (?:компьютер|комп|пк|ноутбук|ноут|систему|винду|виндовс|windows))?|отмена выключения"))
		{
			return new Ask("power-cancel");
		}
		Match match = Regex.Match(t, "^(выключи|выруби|отключи|заверши работу|перезагрузи|перезапусти|усыпи|отправь в сон|отправь(?= (?:компьютер|комп|пк|ноутбук|ноут|систему|винду|виндовс|windows)\\w* в сон))( (?:компьютер|комп|пк|ноутбук|ноут|систему|винду|виндовс|windows)\\w*)?(?: в сон)?(?: (через|в) .+)?$");
		if (match.Success && (match.Groups[2].Success || match.Groups[1].Value == "заверши работу"))
		{
			string text;
			if (match.Groups[1].Value.StartsWith("пере"))
			{
				text = "restart";
			}
			else
			{
				bool flag;
				switch (match.Groups[1].Value)
				{
				case "усыпи":
				case "отправь в сон":
				case "отправь":
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				text = (flag ? "sleep" : "off");
			}
			string arg = text;
			if (!match.Groups[3].Success)
			{
				return new Ask("power", arg);
			}
			if (match.Groups[3].Value == "через" && dur.HasValue)
			{
				return new Ask("power", arg, Math.Max(1, (int)Math.Ceiling(dur.GetValueOrDefault().TotalMinutes)));
			}
			Match match2 = Regex.Match(t, " в (\\d{1,2})(?:[:. ](\\d{2}))?(?: час\\w*)?(?: (утра|дня|вечера|ночи))?$");
			if (match2.Success)
			{
				int num = int.Parse(match2.Groups[1].Value);
				int num2 = (match2.Groups[2].Success ? int.Parse(match2.Groups[2].Value) : 0);
				text = match2.Groups[3].Value;
				bool flag = ((text == "дня" || text == "вечера") ? true : false);
				if (flag && num < 12)
				{
					num += 12;
				}
				if (match2.Groups[3].Value == "ночи" && num == 12)
				{
					num = 0;
				}
				if (num > 23 || num2 > 59)
				{
					return null;
				}
				DateTime dateTime = now.Date.AddHours(num).AddMinutes(num2);
				if (dateTime <= now)
				{
					dateTime = dateTime.AddDays(1.0);
				}
				return new Ask("power", arg, Math.Max(1, (int)Math.Ceiling((dateTime - now).TotalMinutes)));
			}
			return null;
		}
		if (Is(t, "не (засыпай|спи|усыпляй|гаси экран|выключай экран)( (?:компьютер|комп|пк|ноутбук|ноут|систему|винду|виндовс|windows))?|не давай ((?:компьютер|комп|пк|ноутбук|ноут|систему|винду|виндовс|windows)у? )?(засыпать|спать|уснуть)"))
		{
			return new Ask("awake", "on");
		}
		if (Is(t, "((можно|можешь) )?(спать|засыпать)|разреши (спать|засыпать|сон)"))
		{
			return new Ask("awake", "off");
		}
		if (Is(t, "(выключи|погаси|отключи|потуши) (экран|экраны|монитор|мониторы|дисплей)"))
		{
			return new Ask("screen-off");
		}
		if (Regex.IsMatch(t, "яркост|^(сделай |экран |сделай экран )*(по)?(ярче|темнее|тусклее)$"))
		{
			match = Regex.Match(t, "(\\d+)");
			bool flag2 = Regex.IsMatch(t, "убав|уменьш|сниз|темнее|тусклее|меньше|ниже");
			bool flag3 = Regex.IsMatch(t, "прибав|увелич|повыс|подним|добав|ярче|больше|выше");
			if (match.Success)
			{
				int num3 = Math.Min(100, int.Parse(match.Groups[1].Value));
				if (!flag2 || Regex.IsMatch(t, "до \\d"))
				{
					if (!flag3 || Regex.IsMatch(t, "до \\d"))
					{
						return new Ask("bright", "", num3);
					}
					return new Ask("bright-step", "", num3);
				}
				return new Ask("bright-step", "", -num3);
			}
			if (Regex.IsMatch(t, "максим|на полную|полную"))
			{
				return new Ask("bright", "", 100);
			}
			if (Regex.IsMatch(t, "миним"))
			{
				return new Ask("bright", "", 10);
			}
			if (Regex.IsMatch(t, "половин"))
			{
				return new Ask("bright", "", 50);
			}
			if (flag2)
			{
				return new Ask("bright-step", "", -15);
			}
			if (flag3)
			{
				return new Ask("bright-step", "", 15);
			}
		}
		if (Is(t, "(сверни|спрячь|убери) (все|все окна|окна)|(покажи|открой) рабочий стол|на рабочий стол|рабочий стол|разверни (все |все окна|окна)"))
		{
			return new Ask("desktop");
		}
		match = Regex.Match(t, "^(спрячь|скрой|убери|покажи|верни) (?:все )?(?:ярлыки|значки|иконки)(?: (?:с |на )?рабоч\\w+ стол\\w*)?$");
		if (match.Success)
		{
			string text = match.Groups[1].Value;
			bool flag = ((text == "покажи" || text == "верни") ? true : false);
			return new Ask("icons", flag ? "on" : "off");
		}
		if (Is(t, "(смени|поменяй|переключи|поставь|включи)( мне)?( другие| новые| следующие)? обои|(следующие|другие|новые) обои"))
		{
			return new Ask("wall-next");
		}
		if (Regex.IsMatch(t, "громк|громче|звук|тише|музыку|убавь|прибавь"))
		{
			match = Regex.Match(t, "\\b(\\d+)( процент\\w*)?$");
			bool flag4 = Regex.IsMatch(t, "убав|уменьш|сниз|тише");
			bool flag5 = Regex.IsMatch(t, "прибав|увелич|повыс|добав|громче");
			if (match.Success && !Regex.IsMatch(t, "секунд|минут|песн|трек|яркост") && Regex.IsMatch(t, "громк|звук|тише|громче|убав|прибав"))
			{
				int num4 = Math.Min(100, int.Parse(match.Groups[1].Value));
				bool flag6 = Regex.IsMatch(t, " до \\d");
				if (flag4 && !flag6)
				{
					return new Ask("vol-step", "", -num4);
				}
				if (flag5 && !flag6)
				{
					return new Ask("vol-step", "", num4);
				}
				return new Ask("vol", "", num4);
			}
			if (Is(t, ".*(громкость|звук|музыку|громче)( сделай)?( на)? (максимум|максимальную|полную|всю)( громкость| катушку)?|(сделай )?(на )?(максимальн\\w+|полн\\w+) громкость"))
			{
				return new Ask("vol", "", 100);
			}
			if (Is(t, "(поставь |сделай )?(громкость|звук)( на)? (минимум|минимальную)|(поставь |сделай )?минимальн\\w+ громкость"))
			{
				return new Ask("vol", "", 5);
			}
			if (Is(t, "(поставь |сделай )?(громкость|звук)( на)? ?(на)?половин\\w+"))
			{
				return new Ask("vol", "", 50);
			}
			if (Is(t, "(выключи|выключай|отключи|убери|выруби|вырубай) (весь )?(звук|громкость)|без звука|сделай без звука|заглуши( звук)?"))
			{
				return new Ask("mute", "on");
			}
			if (Is(t, "(включи|верни|вруби|сделай со) звук(ом)?( обратно| назад)?( на (компьютере|компе|ноутбуке))?"))
			{
				return new Ask("mute", "off");
			}
			match = Regex.Match(t, "^(?:переключи|выведи|включи|пусти|переведи|сделай) (?:весь )?звук (?:на|в|через|из) (?!компьютер|комп|ноут)(.+)$");
			if (!match.Success)
			{
				match = Regex.Match(t, "^звук (?:на|в|через) ((?:наушник|гарнитур|колонк|динамик|монитор|телевизор|телик)\\w*)$");
			}
			if (match.Success)
			{
				return new Ask("out", match.Groups[1].Value);
			}
		}
		if (Is(t, "((?:включи|включить|включай|вруби|врубай|поставь|запусти|активируй|верни|сделай|покажи|хочу|давай) |открой )?(онлайн )?радио"))
		{
			return new Ask("radio", "on");
		}
		if (Is(t, "(?:выключи|выключить|выключай|отключи|вырубай|выруби|убери|сними|останови|спрячь|закрой|стоп|хватит) радио"))
		{
			return new Ask("radio", "off");
		}
		if (Is(t, "(следующ\\w+|друг\\w+|включи следующую|включи другую|переключи|смени) (радио|станци\\w+|радиостанци\\w+)"))
		{
			return new Ask("radio", "next");
		}
		if (Is(t, "(что|кто)( это| сейчас)?( за)? ?(играет|поет|песня|трек|музыка)( сейчас)?|как(ая|ой)( это| сейчас)? (песня|трек|музыка)( играет| сейчас)*|как называется (эта )?(песня|трек)|что за (песня|трек|музыка)( играет)?"))
		{
			return new Ask("playing");
		}
		if (Is(t, "(начни |включи |давай |перемотай )?(песню |трек |музыку )?(сначала|с начала|в начало|заново)( песню| трек)?"))
		{
			return new Ask("seek-start");
		}
		match = Regex.Match(t, "^(?:перемотай|мотай|отмотай|промотай|перемотка)(?: (?:песню|трек|музыку|видео))?(?: (вперед|назад))?.*?$");
		if (match.Success)
		{
			return new Ask("seek", "", (int)(dur ?? TimeSpan.FromSeconds(15L)).TotalSeconds * ((!Regex.IsMatch(t, "назад|отмотай")) ? 1 : (-1)));
		}
		match = Regex.Match(t, "^(?:включи|поставь|найди|запусти|вруби) (?:мне )?(?:песню|трек|песни|альбом|группу|музыку) (?!на паузу)(.+)$");
		if (match.Success && !Regex.IsMatch(match.Groups[1].Value, "^(громче|тише|погромче|потише|сначала|заново|дальше)"))
		{
			return new Ask("song", match.Groups[1].Value);
		}
		if (Is(t, "(верни|сделай|поставь|убери|сбрось)( мне)?( свой| обычный| старый| прежний)? цвет( острова)?( как (в теме|было|раньше))?"))
		{
			return new Ask("color");
		}
		if (Regex.IsMatch(t, "цвет|остров|покрась|перекрась") && Regex.IsMatch(t, "^(измени\\w*|поменяй|смени|сделай|поставь|покрась|перекрась|включи|цвет|(темно |светло )?[а-я]+(ый|ий|ой) цвет|остров|хочу|пусть|установи)") && !Regex.IsMatch(t, "тем[уаы]|песн|фильм|гирлянд"))
		{
			(string, string, string)[] colors = Colors;
			for (int i = 0; i < colors.Length; i++)
			{
				(string, string, string) tuple = colors[i];
				if (Regex.IsMatch(t, "(^|\\s)(" + tuple.Item1 + ")\\w*(\\s|$)"))
				{
					return new Ask("color", tuple.Item3);
				}
			}
		}
		if (Regex.IsMatch(t, "(^|\\s)(тем[уаы]|режим|оформление)(\\s|$)") && Regex.IsMatch(t, "^(включи|поставь|сделай|смени|поменяй|верни|переключи|тема|выключи|отключи|хочу|темная|светлая|установи|черн|бел)"))
		{
			bool flag7 = Regex.IsMatch(t, "виндовс|windows|винд[аеуы]|компьютер|систем");
			bool flag8 = Regex.IsMatch(t, "^(выключи|отключи)");
			if (Regex.IsMatch(t, "темн|черн|ночн"))
			{
				return new Ask(flag7 ? "wintheme" : "theme", flag8 ? "light" : "dark");
			}
			if (Regex.IsMatch(t, "светл|бел|дневн"))
			{
				return new Ask(flag7 ? "wintheme" : "theme", flag8 ? "dark" : "light");
			}
			if (Regex.IsMatch(t, "тем[уаы]"))
			{
				(string, string)[] themes = Themes;
				for (int i = 0; i < themes.Length; i++)
				{
					var (text2, arg2) = themes[i];
					if (Regex.IsMatch(t, "(^|\\s)(" + text2 + ")") && t.Split(' ').Length <= (t.StartsWith("тема") ? 3 : 6))
					{
						return new Ask("theme", arg2);
					}
				}
			}
		}
		if (Is(t, "(сделай |включи )?(побольше|больше|сильнее|усиль) снег\\w*|усиль снег\\w*"))
		{
			return new Ask("snow-amount", "", 40);
		}
		if (Is(t, "(сделай )?(поменьше|меньше|слабее) снег\\w*"))
		{
			return new Ask("snow-amount", "", -40);
		}
		match = Regex.Match(t, "^((?:включи|включить|включай|вруби|врубай|поставь|запусти|активируй|верни|сделай|покажи|хочу|давай)|(?:выключи|выключить|выключай|отключи|вырубай|выруби|убери|сними|останови|спрячь|закрой|стоп|хватит)) (?:весь |этот |падающий |новогодн\\w+ )?(снег|снега|снежок|снежинки|гирлянду|гирлянда|шапку|шапку деда мороза|украшения)(?: (?:на|с) (?:рабоч\\w+ стол\\w*|экран\\w*|остров\\w*))?$");
		if (match.Success)
		{
			string value = match.Groups[2].Value;
			return new Ask(value.StartsWith("сн") ? "snow" : (value.StartsWith("гирл") ? "garland" : (value.StartsWith("шап") ? "hat" : "holiday")), Regex.IsMatch(match.Groups[1].Value, "^(?:выключи|выключить|выключай|отключи|вырубай|выруби|убери|сними|останови|спрячь|закрой|стоп|хватит)$") ? "off" : "on");
		}
		if (Is(t, "((?:включи|включить|включай|вруби|врубай|поставь|запусти|активируй|верни|сделай|покажи|хочу|давай) |устрой )?(салют|фейерверк)"))
		{
			return new Ask("fireworks");
		}
		match = Regex.Match(t, "^((?:включи|включить|включай|вруби|врубай|поставь|запусти|активируй|верни|сделай|покажи|хочу|давай)|(?:выключи|выключить|выключай|отключи|вырубай|выруби|убери|сними|останови|спрячь|закрой|стоп|хватит)) (жидкое стекло|эффект стекла|стекло)$");
		if (match.Success)
		{
			return new Ask("glass", Regex.IsMatch(match.Groups[1].Value, "^(?:выключи|выключить|выключай|отключи|вырубай|выруби|убери|сними|останови|спрячь|закрой|стоп|хватит)$") ? "off" : "on");
		}
		match = Regex.Match(t, "^((?:включи|включить|включай|вруби|врубай|поставь|запусти|активируй|верни|сделай|покажи|хочу|давай)|(?:выключи|выключить|выключай|отключи|вырубай|выруби|убери|сними|останови|спрячь|закрой|стоп|хватит)) (?:переливающ\\w+ |цветн\\w+ )?(рамку|подсветку|сияние|свечение)(?: острова| вокруг острова| у острова)?$");
		if (match.Success)
		{
			return new Ask("glow", Regex.IsMatch(match.Groups[1].Value, "^(?:выключи|выключить|выключай|отключи|вырубай|выруби|убери|сними|останови|спрячь|закрой|стоп|хватит)$") ? "off" : "on");
		}
		if (Is(t, "(спрячь|скрой|убери) (остров|островок)|(остров )?(спрячься|исчезни|скройся)"))
		{
			return new Ask("hide");
		}
		if (Is(t, "(покажи|верни) (остров|островок)|(остров )?(появись|покажись)|вернись"))
		{
			return new Ask("show");
		}
		if (Is(t, "(закрой|сверни) (остров|островок|вкладку|страницу)|закройся|свернись"))
		{
			return new Ask("collapse");
		}
		if (Is(t, "(открой |покажи )?(твои |свои )?настройки (острова|островка|визуал винд[аы]|visual winda)|(открой )?(твои|свои) настройки"))
		{
			return new Ask("settings");
		}
		if (Is(t, "((?:включи|включить|включай|вруби|врубай|поставь|запусти|активируй|верни|сделай|покажи|хочу|давай) )?(режим )?не беспокоить.*|не беспокой( меня)?.*|(включи )?(тихий|беззвучный) режим.*|(выключи|отключи|убери) уведомления.*"))
		{
			return new Ask("dnd", "on", (int)Math.Ceiling((dur ?? Until(t, now) ?? TimeSpan.FromHours(1)).TotalMinutes));
		}
		if (Is(t, "(выключи|отключи|убери|сними) (режим )?(не беспокоить|тихий режим|беззвучный режим)|можно беспокоить|(включи|верни) уведомления"))
		{
			return new Ask("dnd", "off");
		}
		if (Is(t, "(запиши|записывай|сними|снимай|начни записывать|включи запись|начни запись|запись)( видео)?( с)? экран\\w*|(начни|включи|запусти) запись( видео)?"))
		{
			return new Ask("rec", "on");
		}
		if (Is(t, "(останови|стоп|закончи|выключи|заверши|хватит) (запись|записывать)( экрана| видео)?"))
		{
			return new Ask("rec", "off");
		}
		if (Is(t, "(сделай |сними )?(скриншот|скрин|снимок) (области|части|куска|кусочка)( экрана)?|вырежи (кусок|область|часть)( экрана)?|скрин(шот)? областью"))
		{
			return new Ask("shot-area");
		}
		if (Is(t, "(скопируй|распознай|возьми|прочитай|вытащи) текст( с| на)?( экрана| экране| картинки)?|текст с (экрана|картинки)"))
		{
			return new Ask("ocr");
		}
		if (Is(t, "(включи |открой |возьми )?пипетк[ау]|(какой это цвет|узнай цвет|возьми цвет)( на экране| с экрана)?"))
		{
			return new Ask("picker");
		}
		match = Regex.Match(t, "^((?:включи|включить|включай|вруби|врубай|поставь|запусти|активируй|верни|сделай|покажи|хочу|давай)|(?:выключи|выключить|выключай|отключи|вырубай|выруби|убери|сними|останови|спрячь|закрой|стоп|хватит)) (?:живые )?субтитры$");
		if (match.Success)
		{
			return new Ask("subs", Regex.IsMatch(match.Groups[1].Value, "^(?:выключи|выключить|выключай|отключи|вырубай|выруби|убери|сними|останови|спрячь|закрой|стоп|хватит)$") ? "off" : "on");
		}
		match = Regex.Match(t, "^(включи|выключи|отключи|вруби|выруби) микрофон$");
		if (match.Success)
		{
			string text = match.Groups[1].Value;
			bool flag = ((text == "включи" || text == "вруби") ? true : false);
			return new Ask("mic", flag ? "on" : "off");
		}
		if (Is(t, "(а )?(какое|какая|какой)( у нас)?( сегодня)?( сейчас)? (число|дата|день|день недели)( сегодня)?|что сегодня за день|какой сегодня день недели"))
		{
			return new Ask("date");
		}
		if (Regex.IsMatch(t, "^сколько( еще)?( дней| времени)?( осталось)? до (нового года|нг)$"))
		{
			return new Ask("newyear");
		}
		if (Is(t, "(сколько|какой)( осталось)?( процентов)?( у меня)? (заряда?|зарядки?|батаре\\w+)( осталось| у ноутбука| батареи)*|(заряд|уровень) (батареи|зарядки)|сколько процентов (заряда|зарядки|батареи|зарядка)"))
		{
			return new Ask("battery");
		}
		if (Is(t, "сколько (времени )?(я )?(сегодня )?(времени )?(уже )?(я )?(сижу|сидел|сидела|просидел|просидела|провел|провела|за)( сегодня)?( уже)?( времени)?( за)? ((?:компьютер|комп|пк|ноутбук|ноут|систему|винду|виндовс|windows)\\w*|компьютером|ноутбуком|компом)( сегодня)?|время за компьютером"))
		{
			return new Ask("screentime");
		}
		if ((Is(t, "(какие|что)( у меня)?( по| за)?( там)?( на)? (сегодня|завтра)?( )?(планы|планам|дела|делам|события|напоминания|напоминаниям)?( у меня)?( на)?( )?(сегодня|завтра)?( по планам)?") && Regex.IsMatch(t, "план|дел|событ|напомин")) || Is(t, "что запланировано( на)? (сегодня|завтра)"))
		{
			return new Ask("plans", t.Contains("завтра") ? "1" : "0");
		}
		if (Is(t, "(подбрось|кинь|брось|подкинь) монет\\w+|орел или решка"))
		{
			return new Ask("coin");
		}
		if (Is(t, "(кинь|брось|подбрось) (кубик|кости|кость)"))
		{
			return new Ask("dice");
		}
		match = Regex.Match(t, "^(?:назови |скажи |выбери |загадай |дай )?(?:случайное |любое )число(?: от (\\d+) до (\\d+))?$");
		if (match.Success)
		{
			return new Ask("random", match.Groups[1].Success ? (match.Groups[1].Value + " " + match.Groups[2].Value) : "1 100");
		}
		match = Regex.Match(t, "^(?:сколько будет|посчитай|вычисли|реши|чему равно)\\s+(.+)$");
		if (match.Success)
		{
			string text3 = Calc(match.Groups[1].Value);
			if (text3 != null)
			{
				return new Ask("calc", text3);
			}
		}
		match = Regex.Match(t, "^переведи (?:мне )?на (английск\\w+|русск\\w+|немецк\\w+|испанск\\w+|французск\\w+|украинск\\w+|китайск\\w+|итальянск\\w+)(?: язык)?(?: слово| фразу)? (.+)$");
		if (match.Success)
		{
			t = "переведи " + match.Groups[2].Value + " на " + match.Groups[1].Value;
		}
		match = Regex.Match(t, "^(?:переведи|как (?:будет|сказать|перевести|переводится))(?: слово| фразу)? (.+?)(?: (?:на|по) ?(английск\\w+|русск\\w+|немецк\\w+|испанск\\w+|французск\\w+|украинск\\w+|китайск\\w+|итальянск\\w+))?$");
		if (match.Success)
		{
			string text = ((!match.Groups[2].Success) ? "" : (match.Groups[2].Value.Substring(0, 4) switch
			{
				"англ" => "en", 
				"русс" => "ru", 
				"неме" => "de", 
				"испа" => "es", 
				"фран" => "fr", 
				"укра" => "uk", 
				"кита" => "zh-CN", 
				_ => "it", 
			}));
			string text4 = text;
			if (Regex.IsMatch(match.Groups[1].Value, "^(это|выделенное|выделенный текст|текст|выделенный)$"))
			{
				return new Ask("translate-selected");
			}
			if (text4 != "" || t.StartsWith("переведи ") || t.Contains("переводится"))
			{
				return new Ask("translate", text4 + "|" + match.Groups[1].Value);
			}
		}
		match = Regex.Match(t, "^(?:найди|поищи|ищи|включи|открой|покажи|посмотри) (?:мне )?(?:на|в) (\\S+(?: \\S+)?) (.+)$");
		int num5 = 0;
		while (match.Success && num5 < 2)
		{
			string[] array = (match.Groups[1].Value + " " + match.Groups[2].Value).Split(' ');
			if (num5 != 0 || array.Length >= 3)
			{
				int count = ((num5 != 0) ? 1 : 2);
				string where = string.Join(" ", array.Take(count));
				string what = string.Join(" ", array.Skip(count));
				Ask ask = SearchOn(where, what);
				if ((object)ask != null)
				{
					return ask;
				}
			}
			num5++;
		}
		match = Regex.Match(t, "^(?:найди|поищи|ищи|включи|покажи) (.+) (?:на|в) (\\S+(?: \\S+)?)$");
		if (match.Success)
		{
			Ask ask2 = SearchOn(match.Groups[2].Value, match.Groups[1].Value);
			if ((object)ask2 != null)
			{
				return ask2;
			}
		}
		match = Regex.Match(t, "^(?:спроси|узнай|напиши|задай вопрос)(?: у)? (?:ии|нейросет\\w+|нейронк\\w+|искусственн\\w+ интеллект\\w*|дип ?сик\\w*|deepseek|квен\\w*|qwen|гемини|джемини|gemini|чат ?гпт|чата гпт|чат джипити|джипити|chatgpt)[ ,:]*(.*)$");
		if (match.Success)
		{
			return new Ask("ai", match.Groups[1].Value);
		}
		match = Regex.Match(t, "^(?:открой|покажи|зайди в|зайди на|перейди в|перейди на|открой мне) (?:мой |мои |мою |мне |все |вкладку |страницу |раздел )*(.+?)(?: на острове| в острове| острова)?$");
		if (match.Success)
		{
			(string, string)[] pages = Pages;
			for (int i = 0; i < pages.Length; i++)
			{
				var (re, arg3) = pages[i];
				if (Is(match.Groups[1].Value, re))
				{
					return new Ask("page", arg3);
				}
			}
		}
		return null;
	}

	private static TimeSpan? Until(string t, DateTime now)
	{
		Match match = Regex.Match(t, " до (\\d{1,2})(?:[:. ](\\d{2}))?(?: час\\w*)?(?: (утра|дня|вечера))?$");
		double num;
		if (match.Success)
		{
			num = (double)int.Parse(match.Groups[1].Value) + (match.Groups[2].Success ? ((double)int.Parse(match.Groups[2].Value) / 60.0) : 0.0);
			string value = match.Groups[3].Value;
			bool flag = ((value == "дня" || value == "вечера") ? true : false);
			if (flag && num < 12.0)
			{
				num += 12.0;
			}
			else if (!match.Groups[3].Success && num < 12.0 && now.TimeOfDay.TotalHours >= num && now.TimeOfDay.TotalHours < num + 12.0)
			{
				num += 12.0;
			}
		}
		else
		{
			num = ((t.EndsWith("до утра") || t.EndsWith("до завтра")) ? 8 : (t.EndsWith("до обеда") ? 13 : (t.EndsWith("до вечера") ? 18 : (t.EndsWith("до ночи") ? 23 : (-1)))));
		}
		if (num < 0.0 || num >= 24.0)
		{
			return null;
		}
		DateTime dateTime = now.Date.AddHours(num);
		if (dateTime <= now)
		{
			dateTime = dateTime.AddDays(1.0);
		}
		return dateTime - now;
	}

	private static Ask SearchOn(string where, string what)
	{
		(string, string, string, string)[] sites = Sites;
		for (int i = 0; i < sites.Length; i++)
		{
			(string, string, string, string) tuple = sites[i];
			if (tuple.Item4 != null && Regex.IsMatch(where, "^(?:" + tuple.Item1 + ")(?:е|у|ом|ах|и)?$"))
			{
				return new Ask("search", tuple.Item4 + "|" + tuple.Item2 + "|" + what);
			}
		}
		return null;
	}

	public static bool Question(string t)
	{
		if (t.Split(' ').Length >= 3)
		{
			return Regex.IsMatch(t, "^(кто|что|где|когда|куда|откуда|почему|зачем|как|какой|какая|какое|какие|сколько|чем|чей|в каком|расскажи|объясни|посоветуй|придумай|сочини|подскажи|переведи|опиши|дай совет)\\s");
		}
		return false;
	}

	public static string Calc(string s)
	{
		s = " " + s.Trim() + " ";
		s = Regex.Replace(s, "(\\d+)( процент\\w*| ?%) от (\\d+(?:\\.\\d+)?)", "$1 / 100 * $3");
		s = Regex.Replace(s, "(?<=\\d) на (?=\\d)", " * ");
		s = Regex.Replace(s, "\\s(умножить на|умножь на|помножить на|помножь на|умноженное на|х|x)\\s", " * ");
		s = Regex.Replace(s, "\\s(разделить на|раздели на|поделить на|подели на|деленное на|делить на)\\s", " / ");
		s = Regex.Replace(s, "\\s(плюс|прибавить|прибавь)\\s", " + ");
		s = Regex.Replace(s, "\\s(минус|отнять|вычесть|отними)\\s", " - ");
		s = Regex.Replace(s, "(?<=\\d) (?=\\d)", "_");
		string[] array = s.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
		if (array.Length < 3 || array.Length % 2 == 0)
		{
			return null;
		}
		List<decimal> list = new List<decimal>();
		List<string> list2 = new List<string>();
		for (int i = 0; i < array.Length; i++)
		{
			if (i % 2 == 1)
			{
				bool flag;
				switch (array[i])
				{
				case "+":
				case "-":
				case "*":
				case "/":
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (!flag)
				{
					return null;
				}
				list2.Add(array[i]);
				continue;
			}
			decimal num = default(decimal);
			string[] array2 = array[i].Split('_');
			foreach (string text in array2)
			{
				if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var result) || result > 1000000000000m)
				{
					return null;
				}
				num = ((text.Length == 3 && array[i].Contains('_') && num < 1000000000m && (num % 100m != 0m || (num < 100m && num > 0m))) ? (num * 1000m + result) : (num + result));
			}
			list.Add(num);
		}
		try
		{
			int num2 = 0;
			while (num2 < list2.Count)
			{
				string text2 = list2[num2];
				if ((text2 == "*" || text2 == "/") ? true : false)
				{
					if (list2[num2] == "/" && list[num2 + 1] == 0m)
					{
						return "0?";
					}
					list[num2] = ((list2[num2] == "*") ? (list[num2] * list[num2 + 1]) : (list[num2] / list[num2 + 1]));
					list.RemoveAt(num2 + 1);
					list2.RemoveAt(num2);
				}
				else
				{
					num2++;
				}
			}
			decimal num3 = list[0];
			for (int k = 0; k < list2.Count; k++)
			{
				num3 = ((list2[k] == "+") ? (num3 + list[k + 1]) : (num3 - list[k + 1]));
			}
			return Math.Round(num3, 4).ToString("0.####", CultureInfo.InvariantCulture);
		}
		catch (OverflowException)
		{
			return null;
		}
	}
}
