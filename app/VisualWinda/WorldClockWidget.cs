using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace VisualWinda;

public sealed class WorldClockWidget : WidgetView
{
	public sealed class City
	{
		public string Name { get; set; }

		public string En { get; set; }

		public string Tz { get; set; }
	}

	private static readonly string[] Known = new string[182]
	{
		"Москва|Moscow|Россия|Europe/Moscow", "Санкт-Петербург|Saint Petersburg|Россия|Europe/Moscow", "Калининград|Kaliningrad|Россия|Europe/Kaliningrad", "Казань|Kazan|Россия|Europe/Moscow", "Нижний Новгород|Nizhny Novgorod|Россия|Europe/Moscow", "Ростов-на-Дону|Rostov-on-Don|Россия|Europe/Moscow", "Краснодар|Krasnodar|Россия|Europe/Moscow", "Сочи|Sochi|Россия|Europe/Moscow", "Воронеж|Voronezh|Россия|Europe/Moscow", "Мурманск|Murmansk|Россия|Europe/Moscow",
		"Волгоград|Volgograd|Россия|Europe/Volgograd", "Самара|Samara|Россия|Europe/Samara", "Саратов|Saratov|Россия|Europe/Saratov", "Ульяновск|Ulyanovsk|Россия|Europe/Ulyanovsk", "Астрахань|Astrakhan|Россия|Europe/Astrakhan", "Уфа|Ufa|Россия|Asia/Yekaterinburg", "Пермь|Perm|Россия|Asia/Yekaterinburg", "Екатеринбург|Yekaterinburg|Россия|Asia/Yekaterinburg", "Челябинск|Chelyabinsk|Россия|Asia/Yekaterinburg", "Тюмень|Tyumen|Россия|Asia/Yekaterinburg",
		"Оренбург|Orenburg|Россия|Asia/Yekaterinburg", "Омск|Omsk|Россия|Asia/Omsk", "Новосибирск|Novosibirsk|Россия|Asia/Novosibirsk", "Томск|Tomsk|Россия|Asia/Tomsk", "Барнаул|Barnaul|Россия|Asia/Barnaul", "Кемерово|Kemerovo|Россия|Asia/Novokuznetsk", "Новокузнецк|Novokuznetsk|Россия|Asia/Novokuznetsk", "Красноярск|Krasnoyarsk|Россия|Asia/Krasnoyarsk", "Иркутск|Irkutsk|Россия|Asia/Irkutsk", "Улан-Удэ|Ulan-Ude|Россия|Asia/Irkutsk",
		"Чита|Chita|Россия|Asia/Chita", "Якутск|Yakutsk|Россия|Asia/Yakutsk", "Благовещенск|Blagoveshchensk|Россия|Asia/Yakutsk", "Хабаровск|Khabarovsk|Россия|Asia/Vladivostok", "Владивосток|Vladivostok|Россия|Asia/Vladivostok", "Магадан|Magadan|Россия|Asia/Magadan", "Южно-Сахалинск|Yuzhno-Sakhalinsk|Россия|Asia/Sakhalin", "Петропавловск-Камчатский|Petropavlovsk-Kamchatsky|Россия|Asia/Kamchatka", "Анадырь|Anadyr|Россия|Asia/Anadyr", "Минск|Minsk|Беларусь|Europe/Minsk",
		"Киев|Kyiv|Украина|Europe/Kiev", "Харьков|Kharkiv|Украина|Europe/Kiev", "Одесса|Odesa|Украина|Europe/Kiev", "Львов|Lviv|Украина|Europe/Kiev", "Кишинёв|Chisinau|Молдова|Europe/Chisinau", "Рига|Riga|Латвия|Europe/Riga", "Вильнюс|Vilnius|Литва|Europe/Vilnius", "Таллин|Tallinn|Эстония|Europe/Tallinn", "Тбилиси|Tbilisi|Грузия|Asia/Tbilisi", "Батуми|Batumi|Грузия|Asia/Tbilisi",
		"Ереван|Yerevan|Армения|Asia/Yerevan", "Баку|Baku|Азербайджан|Asia/Baku", "Астана|Astana|Казахстан|Asia/Aqtobe", "Алматы|Almaty|Казахстан|Asia/Aqtobe", "Шымкент|Shymkent|Казахстан|Asia/Aqtobe", "Караганда|Karaganda|Казахстан|Asia/Aqtobe", "Актобе|Aktobe|Казахстан|Asia/Aqtobe", "Актау|Aktau|Казахстан|Asia/Aqtobe", "Ташкент|Tashkent|Узбекистан|Asia/Tashkent", "Самарканд|Samarkand|Узбекистан|Asia/Samarkand",
		"Бишкек|Bishkek|Киргизия|Asia/Bishkek", "Душанбе|Dushanbe|Таджикистан|Asia/Dushanbe", "Ашхабад|Ashgabat|Туркменистан|Asia/Ashgabat", "Лондон|London|Великобритания|Europe/London", "Дублин|Dublin|Ирландия|Europe/Dublin", "Лиссабон|Lisbon|Португалия|Europe/Lisbon", "Мадрид|Madrid|Испания|Europe/Madrid", "Барселона|Barcelona|Испания|Europe/Madrid", "Париж|Paris|Франция|Europe/Paris", "Брюссель|Brussels|Бельгия|Europe/Brussels",
		"Амстердам|Amsterdam|Нидерланды|Europe/Amsterdam", "Берлин|Berlin|Германия|Europe/Berlin", "Мюнхен|Munich|Германия|Europe/Berlin", "Франкфурт|Frankfurt|Германия|Europe/Berlin", "Цюрих|Zurich|Швейцария|Europe/Zurich", "Женева|Geneva|Швейцария|Europe/Zurich", "Вена|Vienna|Австрия|Europe/Vienna", "Прага|Prague|Чехия|Europe/Prague", "Варшава|Warsaw|Польша|Europe/Warsaw", "Будапешт|Budapest|Венгрия|Europe/Budapest",
		"Рим|Rome|Италия|Europe/Rome", "Милан|Milan|Италия|Europe/Rome", "Копенгаген|Copenhagen|Дания|Europe/Copenhagen", "Стокгольм|Stockholm|Швеция|Europe/Stockholm", "Осло|Oslo|Норвегия|Europe/Oslo", "Хельсинки|Helsinki|Финляндия|Europe/Helsinki", "Белград|Belgrade|Сербия|Europe/Belgrade", "Подгорица|Podgorica|Черногория|Europe/Podgorica", "Загреб|Zagreb|Хорватия|Europe/Zagreb", "Бухарест|Bucharest|Румыния|Europe/Bucharest",
		"София|Sofia|Болгария|Europe/Sofia", "Афины|Athens|Греция|Europe/Athens", "Стамбул|Istanbul|Турция|Europe/Istanbul", "Анкара|Ankara|Турция|Europe/Istanbul", "Анталья|Antalya|Турция|Europe/Istanbul", "Никосия|Nicosia|Кипр|Asia/Nicosia", "Лимасол|Limassol|Кипр|Asia/Nicosia", "Рейкьявик|Reykjavik|Исландия|Atlantic/Reykjavik", "Дубай|Dubai|ОАЭ|Asia/Dubai", "Абу-Даби|Abu Dhabi|ОАЭ|Asia/Dubai",
		"Доха|Doha|Катар|Asia/Qatar", "Эр-Рияд|Riyadh|Саудовская Аравия|Asia/Riyadh", "Тель-Авив|Tel Aviv|Израиль|Asia/Jerusalem", "Иерусалим|Jerusalem|Израиль|Asia/Jerusalem", "Тегеран|Tehran|Иран|Asia/Tehran", "Каир|Cairo|Египет|Africa/Cairo", "Шарм-эль-Шейх|Sharm El Sheikh|Египет|Africa/Cairo", "Хургада|Hurghada|Египет|Africa/Cairo", "Касабланка|Casablanca|Марокко|Africa/Casablanca", "Тунис|Tunis|Тунис|Africa/Tunis",
		"Лагос|Lagos|Нигерия|Africa/Lagos", "Найроби|Nairobi|Кения|Africa/Nairobi", "Аддис-Абеба|Addis Ababa|Эфиопия|Africa/Addis_Ababa", "Йоханнесбург|Johannesburg|ЮАР|Africa/Johannesburg", "Кейптаун|Cape Town|ЮАР|Africa/Johannesburg", "Карачи|Karachi|Пакистан|Asia/Karachi", "Дели|Delhi|Индия|Asia/Kolkata", "Мумбаи|Mumbai|Индия|Asia/Kolkata", "Гоа|Goa|Индия|Asia/Kolkata", "Катманду|Kathmandu|Непал|Asia/Kathmandu",
		"Дакка|Dhaka|Бангладеш|Asia/Dhaka", "Коломбо|Colombo|Шри-Ланка|Asia/Colombo", "Мале|Male|Мальдивы|Indian/Maldives", "Бангкок|Bangkok|Таиланд|Asia/Bangkok", "Пхукет|Phuket|Таиланд|Asia/Bangkok", "Паттайя|Pattaya|Таиланд|Asia/Bangkok", "Ханой|Hanoi|Вьетнам|Asia/Ho_Chi_Minh", "Хошимин|Ho Chi Minh City|Вьетнам|Asia/Ho_Chi_Minh", "Нячанг|Nha Trang|Вьетнам|Asia/Ho_Chi_Minh", "Джакарта|Jakarta|Индонезия|Asia/Jakarta",
		"Бали|Bali|Индонезия|Asia/Makassar", "Куала-Лумпур|Kuala Lumpur|Малайзия|Asia/Kuala_Lumpur", "Сингапур|Singapore|Сингапур|Asia/Singapore", "Манила|Manila|Филиппины|Asia/Manila", "Пекин|Beijing|Китай|Asia/Shanghai", "Шанхай|Shanghai|Китай|Asia/Shanghai", "Гуанчжоу|Guangzhou|Китай|Asia/Shanghai", "Шэньчжэнь|Shenzhen|Китай|Asia/Shanghai", "Харбин|Harbin|Китай|Asia/Shanghai", "Гонконг|Hong Kong|Китай|Asia/Hong_Kong",
		"Тайбэй|Taipei|Тайвань|Asia/Taipei", "Улан-Батор|Ulaanbaatar|Монголия|Asia/Ulaanbaatar", "Сеул|Seoul|Южная Корея|Asia/Seoul", "Пусан|Busan|Южная Корея|Asia/Seoul", "Токио|Tokyo|Япония|Asia/Tokyo", "Осака|Osaka|Япония|Asia/Tokyo", "Перт|Perth|Австралия|Australia/Perth", "Аделаида|Adelaide|Австралия|Australia/Adelaide", "Брисбен|Brisbane|Австралия|Australia/Brisbane", "Сидней|Sydney|Австралия|Australia/Sydney",
		"Мельбурн|Melbourne|Австралия|Australia/Melbourne", "Окленд|Auckland|Новая Зеландия|Pacific/Auckland", "Гонолулу|Honolulu|США|Pacific/Honolulu", "Анкоридж|Anchorage|США|America/Anchorage", "Лос-Анджелес|Los Angeles|США|America/Los_Angeles", "Сан-Франциско|San Francisco|США|America/Los_Angeles", "Лас-Вегас|Las Vegas|США|America/Los_Angeles", "Сиэтл|Seattle|США|America/Los_Angeles", "Ванкувер|Vancouver|Канада|America/Vancouver", "Денвер|Denver|США|America/Denver",
		"Финикс|Phoenix|США|America/Phoenix", "Чикаго|Chicago|США|America/Chicago", "Хьюстон|Houston|США|America/Chicago", "Даллас|Dallas|США|America/Chicago", "Мехико|Mexico City|Мексика|America/Mexico_City", "Канкун|Cancun|Мексика|America/Cancun", "Нью-Йорк|New York|США|America/New_York", "Вашингтон|Washington|США|America/New_York", "Майами|Miami|США|America/New_York", "Бостон|Boston|США|America/New_York",
		"Торонто|Toronto|Канада|America/Toronto", "Монреаль|Montreal|Канада|America/Toronto", "Гавана|Havana|Куба|America/Havana", "Богота|Bogota|Колумбия|America/Bogota", "Лима|Lima|Перу|America/Lima", "Каракас|Caracas|Венесуэла|America/Caracas", "Сантьяго|Santiago|Чили|America/Santiago", "Буэнос-Айрес|Buenos Aires|Аргентина|America/Argentina/Buenos_Aires", "Сан-Паулу|Sao Paulo|Бразилия|America/Sao_Paulo", "Рио-де-Жанейро|Rio de Janeiro|Бразилия|America/Sao_Paulo",
		"Монтевидео|Montevideo|Уругвай|America/Montevideo", "UTC|UTC|Всемирное время|UTC"
	};

	private const int MaxCities = 10;

	private static readonly Dictionary<string, TimeZoneInfo> _zones = new Dictionary<string, TimeZoneInfo>();

	private static bool _tzHooked;

	private static readonly Dictionary<string, string> CityUk = new Dictionary<string, string>
	{
		["Калининград"] = "Калінінград",
		["Нижний Новгород"] = "Нижній Новгород",
		["Сочи"] = "Сочі",
		["Мурманск"] = "Мурманськ",
		["Ульяновск"] = "Ульяновськ",
		["Пермь"] = "Перм",
		["Екатеринбург"] = "Єкатеринбург",
		["Челябинск"] = "Челябінськ",
		["Омск"] = "Омськ",
		["Новосибирск"] = "Новосибірськ",
		["Томск"] = "Томськ",
		["Новокузнецк"] = "Новокузнецьк",
		["Красноярск"] = "Красноярськ",
		["Иркутск"] = "Іркутськ",
		["Улан-Удэ"] = "Улан-Уде",
		["Якутск"] = "Якутськ",
		["Благовещенск"] = "Благовєщенськ",
		["Хабаровск"] = "Хабаровськ",
		["Южно-Сахалинск"] = "Южно-Сахалінськ",
		["Петропавловск-Камчатский"] = "Петропавловськ-Камчатський",
		["Анадырь"] = "Анадир",
		["Минск"] = "Мінськ",
		["Киев"] = "Київ",
		["Харьков"] = "Харків",
		["Одесса"] = "Одеса",
		["Львов"] = "Львів",
		["Кишинёв"] = "Кишинів",
		["Вильнюс"] = "Вільнюс",
		["Таллин"] = "Таллінн",
		["Тбилиси"] = "Тбілісі",
		["Батуми"] = "Батумі",
		["Ереван"] = "Єреван",
		["Алматы"] = "Алмати",
		["Шымкент"] = "Шимкент",
		["Бишкек"] = "Бішкек",
		["Ашхабад"] = "Ашгабат",
		["Дублин"] = "Дублін",
		["Лиссабон"] = "Лісабон",
		["Берлин"] = "Берлін",
		["Вена"] = "Відень",
		["Милан"] = "Мілан",
		["Хельсинки"] = "Гельсінкі",
		["Подгорица"] = "Подгориця",
		["София"] = "Софія",
		["Афины"] = "Афіни",
		["Анталья"] = "Анталія",
		["Никосия"] = "Нікосія",
		["Лимасол"] = "Лімасол",
		["Рейкьявик"] = "Рейк’явік",
		["Абу-Даби"] = "Абу-Дабі",
		["Эр-Рияд"] = "Ер-Ріяд",
		["Тель-Авив"] = "Тель-Авів",
		["Иерусалим"] = "Єрусалим",
		["Каир"] = "Каїр",
		["Шарм-эль-Шейх"] = "Шарм-ель-Шейх",
		["Тунис"] = "Туніс",
		["Найроби"] = "Найробі",
		["Йоханнесбург"] = "Йоганнесбург",
		["Карачи"] = "Карачі",
		["Дели"] = "Делі",
		["Мумбаи"] = "Мумбаї",
		["Хошимин"] = "Хошимін",
		["Бали"] = "Балі",
		["Сингапур"] = "Сінгапур",
		["Манила"] = "Маніла",
		["Пекин"] = "Пекін",
		["Шэньчжэнь"] = "Шеньчжень",
		["Харбин"] = "Харбін",
		["Тайбэй"] = "Тайбей",
		["Токио"] = "Токіо",
		["Аделаида"] = "Аделаїда",
		["Сидней"] = "Сідней",
		["Сиэтл"] = "Сіетл",
		["Финикс"] = "Фінікс",
		["Хьюстон"] = "Х’юстон",
		["Мехико"] = "Мехіко",
		["Майами"] = "Маямі",
		["Лима"] = "Ліма",
		["Буэнос-Айрес"] = "Буенос-Айрес",
		["Рио-де-Жанейро"] = "Ріо-де-Жанейро",
		["Монтевидео"] = "Монтевідео"
	};

	private List<City> _cities = Defaults();

	private bool _preview;

	private readonly List<(TextBlock time, TextBlock diff, TextBlock icon, TimeZoneInfo tz)> _rows = new List<(TextBlock, TextBlock, TextBlock, TimeZoneInfo)>();

	private readonly StackPanel _list = new StackPanel();

	private readonly StackPanel _view;

	private readonly StackPanel _edit;

	private readonly StackPanel _editList = new StackPanel();

	private readonly StackPanel _found = new StackPanel();

	private readonly TextBox _search;

	private static readonly Dictionary<string, string> CountryAlt = new Dictionary<string, string>
	{
		["Австралия"] = "australia австралія",
		["Австрия"] = "austria австрія",
		["Азербайджан"] = "azerbaijan",
		["Аргентина"] = "argentina",
		["Армения"] = "armenia вірменія",
		["Бангладеш"] = "bangladesh",
		["Беларусь"] = "belarus білорусь",
		["Бельгия"] = "belgium бельгія",
		["Болгария"] = "bulgaria болгарія",
		["Бразилия"] = "brazil бразилія",
		["Великобритания"] = "uk united kingdom britain england англия велика британія",
		["Венгрия"] = "hungary угорщина",
		["Венесуэла"] = "venezuela",
		["Всемирное время"] = "utc gmt",
		["Вьетнам"] = "vietnam вʼєтнам вьетнам",
		["Германия"] = "germany німеччина",
		["Греция"] = "greece греція",
		["Грузия"] = "georgia грузія",
		["Дания"] = "denmark данія",
		["Египет"] = "egypt єгипет",
		["Израиль"] = "israel ізраїль",
		["Индия"] = "india індія",
		["Индонезия"] = "indonesia індонезія bali бали",
		["Иран"] = "iran іран",
		["Ирландия"] = "ireland ірландія",
		["Исландия"] = "iceland ісландія",
		["Испания"] = "spain іспанія",
		["Италия"] = "italy італія",
		["Казахстан"] = "kazakhstan",
		["Канада"] = "canada",
		["Катар"] = "qatar",
		["Кения"] = "kenya кенія",
		["Кипр"] = "cyprus кіпр",
		["Киргизия"] = "kyrgyzstan кыргызстан киргизстан",
		["Китай"] = "china",
		["Колумбия"] = "colombia колумбія",
		["Куба"] = "cuba",
		["Латвия"] = "latvia латвія",
		["Литва"] = "lithuania",
		["Малайзия"] = "malaysia малайзія",
		["Мальдивы"] = "maldives мальдіви",
		["Марокко"] = "morocco",
		["Мексика"] = "mexico",
		["Молдова"] = "moldova",
		["Монголия"] = "mongolia монголія",
		["Непал"] = "nepal",
		["Нигерия"] = "nigeria нігерія",
		["Нидерланды"] = "netherlands holland нідерланди голландия",
		["Новая Зеландия"] = "new zealand нова зеландія",
		["Норвегия"] = "norway норвегія",
		["ОАЭ"] = "uae emirates эмираты оае",
		["Пакистан"] = "pakistan",
		["Перу"] = "peru",
		["Польша"] = "poland польща",
		["Португалия"] = "portugal португалія",
		["Россия"] = "russia росія",
		["Румыния"] = "romania румунія",
		["США"] = "usa us america united states америка сша",
		["Саудовская Аравия"] = "saudi arabia саудівська аравія",
		["Сербия"] = "serbia сербія",
		["Сингапур"] = "singapore",
		["Таджикистан"] = "tajikistan",
		["Таиланд"] = "thailand таїланд тайланд",
		["Тайвань"] = "taiwan",
		["Тунис"] = "tunisia туніс",
		["Туркменистан"] = "turkmenistan туркменістан",
		["Турция"] = "turkey turkiye туреччина",
		["Узбекистан"] = "uzbekistan узбекістан",
		["Украина"] = "ukraine україна",
		["Уругвай"] = "uruguay",
		["Филиппины"] = "philippines філіппіни",
		["Финляндия"] = "finland фінляндія",
		["Франция"] = "france франція",
		["Хорватия"] = "croatia хорватія",
		["Черногория"] = "montenegro чорногорія",
		["Чехия"] = "czech czechia чехія",
		["Чили"] = "chile чилі",
		["Швейцария"] = "switzerland швейцарія",
		["Швеция"] = "sweden швеція",
		["Шри-Ланка"] = "sri lanka шрі ланка",
		["Эстония"] = "estonia естонія",
		["Эфиопия"] = "ethiopia ефіопія",
		["ЮАР"] = "south africa пар",
		["Южная Корея"] = "south korea korea корея",
		["Япония"] = "japan японія"
	};

	private static readonly Dictionary<string, string> CityAlt = new Dictionary<string, string>
	{
		["Киев"] = "kiev київ",
		["Харьков"] = "харків",
		["Одесса"] = "odessa одеса",
		["Львов"] = "львів",
		["Днепр"] = "dnipro дніпро днепропетровск",
		["Запорожье"] = "запоріжжя",
		["Санкт-Петербург"] = "питер спб петербург",
		["Алматы"] = "алма ата almaty",
		["Бишкек"] = "bishkek"
	};

	private static List<City> Defaults()
	{
		return new List<City>
		{
			new City
			{
				Name = "Москва",
				En = "Moscow",
				Tz = "Russian Standard Time"
			},
			new City
			{
				Name = "Лондон",
				En = "London",
				Tz = "GMT Standard Time"
			},
			new City
			{
				Name = "Нью-Йорк",
				En = "New York",
				Tz = "Eastern Standard Time"
			},
			new City
			{
				Name = "Токио",
				En = "Tokyo",
				Tz = "Tokyo Standard Time"
			}
		};
	}

	private static void HookTimeChange()
	{
		if (_tzHooked)
		{
			return;
		}
		_tzHooked = true;
		SystemEvents.TimeChanged += delegate
		{
			TimeZoneInfo.ClearCachedData();
			Application.Current?.Dispatcher.BeginInvoke((Action)delegate
			{
				_zones.Clear();
			});
		};
	}

	private static TimeZoneInfo Zone(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return TimeZoneInfo.Local;
		}
		if (_zones.TryGetValue(id, out var value))
		{
			return value;
		}
		try
		{
			value = TimeZoneInfo.FindSystemTimeZoneById(id);
		}
		catch
		{
		}
		if (value == null)
		{
			try
			{
				if (TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out string windowsId))
				{
					value = TimeZoneInfo.FindSystemTimeZoneById(windowsId);
				}
			}
			catch
			{
			}
		}
		HookTimeChange();
		if (value == null)
		{
			Log.Write("мировое время: нет пояса " + id + ", показываю местное");
		}
		return _zones[id] = value ?? TimeZoneInfo.Local;
	}

	private static string Shown(City c)
	{
		return Loc.Raw((Loc.En && !string.IsNullOrEmpty(c.En)) ? c.En : (Loc.Uk ? CityUk.GetValueOrDefault(c.Name, c.Name) : c.Name));
	}

	private static string CountryShown(string ru)
	{
		if (Loc.En)
		{
			return "";
		}
		if (!Loc.Uk)
		{
			return ru;
		}
		string text = CountryAlt.GetValueOrDefault(ru, "").Split(' ').FirstOrDefault((string w) => w.Any((char ch) => (ch >= 'а' && ch <= 'я') || "іїєґ".Contains(ch)));
		if (text != null)
		{
			char reference = char.ToUpper(text[0]);
			return string.Concat(new ReadOnlySpan<char>(ref reference), text.Substring(1));
		}
		return ru;
	}

	public WorldClockWidget()
		: base(280.0, 236.0)
	{
		Grid grid = new Grid();
		_view = new StackPanel();
		Grid grid2 = new Grid
		{
			Children = { (UIElement)Txt("МИРОВОЕ ВРЕМЯ", 11.0, "FgFaintBrush", FontWeights.SemiBold) }
		};
		Button button = IconButton("\ue70f", Edit, 22.0, 10.0);
		button.HorizontalAlignment = HorizontalAlignment.Right;
		button.Margin = new Thickness(0.0, -6.0, -6.0, -6.0);
		button.Opacity = 0.7;
		button.ToolTip = Loc.T("Изменить города");
		grid2.Children.Add(button);
		_view.Children.Add(grid2);
		_view.Children.Add(_list);
		grid.Children.Add(_view);
		_edit = new StackPanel
		{
			Visibility = Visibility.Collapsed
		};
		Grid grid3 = new Grid
		{
			Children = { (UIElement)Txt("ГОРОДА", 11.0, "FgFaintBrush", FontWeights.SemiBold) }
		};
		Button button2 = Chip("Готово", Done);
		button2.FontSize = 11.0;
		button2.Padding = new Thickness(10.0, 2.0, 10.0, 2.0);
		button2.Margin = new Thickness(0.0, -4.0, 0.0, 0.0);
		button2.HorizontalAlignment = HorizontalAlignment.Right;
		grid3.Children.Add(button2);
		_edit.Children.Add(grid3);
		_edit.Children.Add(new ScrollViewer
		{
			Content = _editList,
			MaxHeight = 210.0,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			Margin = new Thickness(0.0, 6.0, 0.0, 6.0)
		});
		_search = new TextBox
		{
			Tag = Loc.T("Найти город или страну")
		};
		_search.TextChanged += delegate
		{
			Search();
		};
		_search.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				Done();
			}
			else if (e.Key == Key.Return)
			{
				_found.Children.OfType<Button>().FirstOrDefault()?.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
			}
		};
		_edit.Children.Add(_search);
		_found.Margin = new Thickness(0.0, 4.0, 0.0, 0.0);
		_edit.Children.Add(_found);
		grid.Children.Add(_edit);
		Child = grid;
		Build();
	}

	public override void Attached()
	{
		_cities = LoadData<List<City>>(null) ?? Defaults();
		_cities.RemoveAll((City c) => c == null || string.IsNullOrEmpty(c.Tz));
		Build();
	}

	public override void PreviewMode()
	{
		_preview = true;
	}

	public override void FillMenu(ContextMenu menu)
	{
		MenuItem menuItem = new MenuItem
		{
			Header = Loc.T("Изменить города…")
		};
		menuItem.Click += delegate
		{
			Edit();
		};
		menu.Items.Add(menuItem);
	}

	private void Build()
	{
		_list.Children.Clear();
		_rows.Clear();
		foreach (City city in _cities)
		{
			Grid grid = new Grid
			{
				Margin = new Thickness(0.0, 9.0, 0.0, 0.0)
			};
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(22.0)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			TextBlock textBlock = Icon("\ue706", 12.0, "#FFCC00");
			textBlock.HorizontalAlignment = HorizontalAlignment.Left;
			grid.Children.Add(textBlock);
			StackPanel stackPanel = new StackPanel();
			stackPanel.Children.Add(Txt(Shown(city), 13.5, "FgBrush", FontWeights.Medium));
			TextBlock textBlock2 = Txt("", 11.0, "FgFaintBrush");
			stackPanel.Children.Add(textBlock2);
			Grid.SetColumn(stackPanel, 1);
			grid.Children.Add(stackPanel);
			TextBlock textBlock3 = Big("", 22.0);
			Grid.SetColumn(textBlock3, 2);
			grid.Children.Add(textBlock3);
			_list.Children.Add(grid);
			_rows.Add((textBlock3, textBlock2, textBlock, Zone(city.Tz)));
		}
		if (_cities.Count == 0)
		{
			TextBlock textBlock4 = Txt(Loc.T("Нажмите карандаш и добавьте города"), 12.0, "FgDimBrush");
			textBlock4.Margin = new Thickness(0.0, 10.0, 0.0, 0.0);
			textBlock4.TextWrapping = TextWrapping.Wrap;
			textBlock4.TextTrimming = TextTrimming.None;
			_list.Children.Add(textBlock4);
		}
		if (_edit.Visibility != 0)
		{
			base.Height = Math.Max(130, 56 + _cities.Count * 45);
		}
		Tick();
	}

	public override void Tick()
	{
		DateTime utcNow = DateTime.UtcNow;
		DateTime dateTime = TimeZoneInfo.ConvertTimeFromUtc(utcNow, TimeZoneInfo.Local);
		foreach (var row in _rows)
		{
			DateTime dateTime2 = TimeZoneInfo.ConvertTimeFromUtc(utcNow, row.tz);
			row.time.Text = dateTime2.ToString("HH:mm");
			double num = Math.Round((dateTime2 - dateTime).TotalHours, 2);
			string s = ((dateTime2.Date == dateTime.Date) ? "сегодня" : ((dateTime2.Date > dateTime.Date) ? "завтра" : "вчера"));
			row.diff.Text = ((num == 0.0) ? Loc.T("как у вас") : (Loc.T(s).ToLower(Loc.Culture) + ", " + ((num > 0.0) ? "+" : "−") + Math.Abs(num).ToString("0.##", WidgetView.Ru) + Loc.T(" ч")));
			bool flag = dateTime2.Hour < 7 || dateTime2.Hour >= 20;
			row.icon.Text = (flag ? "\ue708" : "\ue706");
			row.icon.Foreground = new SolidColorBrush(ThemeManager.C(flag ? "#C9B8FF" : "#FFCC00"));
		}
	}

	private void Edit()
	{
		if (!_preview && base.Config != null)
		{
			_view.Visibility = Visibility.Collapsed;
			_edit.Visibility = Visibility.Visible;
			base.Height = double.NaN;
			_search.Text = "";
			BuildEdit();
			Search();
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				_search.Focus();
			}, DispatcherPriority.Input);
		}
	}

	private void Done()
	{
		_edit.Visibility = Visibility.Collapsed;
		_view.Visibility = Visibility.Visible;
		SaveData(_cities);
		Build();
	}

	private void Changed()
	{
		SaveData(_cities);
		BuildEdit();
		Search();
	}

	private void BuildEdit()
	{
		_editList.Children.Clear();
		for (int i = 0; i < _cities.Count; i++)
		{
			City c = _cities[i];
			int at = i;
			Grid grid = new Grid
			{
				Margin = new Thickness(0.0, 1.0, 0.0, 1.0)
			};
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			for (int j = 0; j < 3; j++)
			{
				grid.ColumnDefinitions.Add(new ColumnDefinition
				{
					Width = GridLength.Auto
				});
			}
			TextBlock element = Txt(Shown(c), 13.0, "FgBrush", FontWeights.Medium);
			grid.Children.Add(element);
			Button button = IconButton("\ue70e", delegate
			{
				List<City> cities3 = _cities;
				int index3 = at - 1;
				List<City> cities4 = _cities;
				int index4 = at;
				City value3 = _cities[at];
				City value4 = _cities[at - 1];
				cities3[index3] = value3;
				cities4[index4] = value4;
				Changed();
			}, 24.0, 9.0);
			button.IsEnabled = at > 0;
			button.ToolTip = Loc.T("Выше");
			Button button2 = IconButton("\ue70d", delegate
			{
				List<City> cities = _cities;
				int index = at + 1;
				List<City> cities2 = _cities;
				int index2 = at;
				City value = _cities[at];
				City value2 = _cities[at + 1];
				cities[index] = value;
				cities2[index2] = value2;
				Changed();
			}, 24.0, 9.0);
			button2.IsEnabled = at < _cities.Count - 1;
			button2.ToolTip = Loc.T("Ниже");
			Button button3 = IconButton("\ue711", delegate
			{
				_cities.RemoveAt(at);
				Changed();
			}, 24.0, 9.0);
			button3.ToolTip = Loc.T("Убрать");
			Grid.SetColumn(button, 1);
			Grid.SetColumn(button2, 2);
			Grid.SetColumn(button3, 3);
			grid.Children.Add(button);
			grid.Children.Add(button2);
			grid.Children.Add(button3);
			_editList.Children.Add(grid);
		}
		if (_cities.Count == 0)
		{
			_editList.Children.Add(Txt(Loc.T("Пока пусто. Найдите город ниже"), 12.0, "FgDimBrush"));
		}
	}

	private static string Norm(string s)
	{
		return (s ?? "").ToLowerInvariant().Replace('ё', 'е').Replace('і', 'и')
			.Replace('ї', 'и')
			.Replace('є', 'е')
			.Replace('ґ', 'г')
			.Replace('\'', ' ')
			.Replace('’', ' ')
			.Replace('-', ' ')
			.Trim();
	}

	private void Search()
	{
		_found.Children.Clear();
		string q = Norm(_search.Text);
		if (_cities.Count >= 10)
		{
			_found.Children.Add(Txt(Loc.T("Больше 10 городов не влезет"), 11.5, "FgFaintBrush"));
			return;
		}
		if (q.Length == 0)
		{
			_found.Children.Add(Txt(Loc.T("Например: Дубай, Казахстан, Бали"), 11.5, "FgFaintBrush"));
			return;
		}
		HashSet<string> hashSet = new HashSet<string>(_cities.Select((City c) => c.Name));
		List<(City, string, int)> list = new List<(City, string, int)>();
		string[] known = Known;
		for (int i = 0; i < known.Length; i++)
		{
			string[] array = known[i].Split('|');
			string text = Norm(array[0]);
			string text2 = Norm(array[1]);
			string text3 = Norm(array[2]);
			string s2 = Norm(CountryAlt.GetValueOrDefault(array[2], ""));
			string s3 = Norm(CityAlt.GetValueOrDefault(array[0], "") + " " + CityUk.GetValueOrDefault(array[0], ""));
			int num = ((!text.StartsWith(q) && !text2.StartsWith(q) && !word(s3)) ? ((text3.StartsWith(q) || word(s2)) ? 1 : ((text.Contains(q) || text2.Contains(q) || text3.Contains(q)) ? 2 : (-1))) : 0);
			if (num >= 0 && !hashSet.Contains(array[0]))
			{
				list.Add((new City
				{
					Name = array[0],
					En = array[1],
					Tz = array[3]
				}, CountryShown(array[2]), num));
			}
		}
		if (list.Count < 6)
		{
			foreach (TimeZoneInfo systemTimeZone in TimeZoneInfo.GetSystemTimeZones())
			{
				string text4 = systemTimeZone.DisplayName ?? systemTimeZone.Id;
				if (Norm(text4).Contains(q) || Norm(systemTimeZone.Id).Contains(q))
				{
					string text5 = (text4.Contains(") ") ? text4.Substring(text4.IndexOf(") ", StringComparison.Ordinal) + 2) : text4);
					if (!hashSet.Contains(text5))
					{
						list.Add((new City
						{
							Name = text5,
							En = text5,
							Tz = systemTimeZone.Id
						}, "", 3));
					}
				}
			}
		}
		foreach (var item3 in list.OrderBy<(City, string, int), int>(((City city, string sub, int rank) h) => h.rank).Take(6))
		{
			City item = item3.Item1;
			string item2 = item3.Item2;
			City c2 = item;
			TimeSpan utcOffset = Zone(c2.Tz).GetUtcOffset(DateTime.UtcNow);
			Grid grid = new Grid
			{
				Width = 244.0
			};
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			StackPanel stackPanel = new StackPanel
			{
				Orientation = Orientation.Horizontal
			};
			stackPanel.Children.Add(Txt(Shown(c2), 12.5, "FgBrush", FontWeights.Medium));
			if (item2 != "")
			{
				TextBlock element = Txt(Loc.Raw(" · " + item2), 11.5, "FgFaintBrush");
				stackPanel.Children.Add(element);
			}
			grid.Children.Add(stackPanel);
			TextBlock textBlock = Txt("UTC" + ((utcOffset < TimeSpan.Zero) ? "−" : "+") + utcOffset.ToString((utcOffset.Minutes != 0) ? "h\\:mm" : "%h"), 11.0, "FgFaintBrush");
			textBlock.Margin = new Thickness(8.0, 0.0, 0.0, 0.0);
			Grid.SetColumn(textBlock, 1);
			grid.Children.Add(textBlock);
			Button button = new Button
			{
				Style = (Style)FindResource("Ghost"),
				Content = grid,
				HorizontalContentAlignment = HorizontalAlignment.Stretch,
				Padding = new Thickness(8.0, 5.0, 8.0, 5.0),
				Margin = new Thickness(-8.0, 0.0, -8.0, 0.0)
			};
			button.Click += delegate
			{
				_cities.Add(c2);
				_search.Text = "";
				Changed();
				_search.Focus();
			};
			_found.Children.Add(button);
		}
		if (list.Count == 0)
		{
			_found.Children.Add(Txt(Loc.T("Ничего не нашлось"), 11.5, "FgFaintBrush"));
		}
		bool word(string s)
		{
			if (s.Length > 0)
			{
				return (" " + s).Contains(" " + q);
			}
			return false;
		}
	}
}
