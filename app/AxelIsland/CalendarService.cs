using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace AxelIsland;

public sealed class CalendarService
{



	private static readonly HttpClient Http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(20L)
	};

	private static readonly CultureInfo Ru = Loc.Culture;

	private readonly List<CalEvent> _local = new List<CalEvent>();

	private List<CalEvent> _ics = new List<CalEvent>();

	private readonly DispatcherTimer _remind = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(15L)
	};

	private readonly DispatcherTimer _sync = new DispatcherTimer
	{
		Interval = TimeSpan.FromMinutes(30L)
	};

	private List<CalEvent> _reps = new List<CalEvent>();

	private DateTime _repDay;

	private static readonly string[] Months = new string[12]
	{
		"январ", "феврал", "март", "апрел", "ма[йя]", "июн", "июл", "август", "сентябр", "октябр",
		"ноябр", "декабр"
	};

	private static readonly string[] MonthsEn = new string[12]
	{
		"jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct",
		"nov", "dec"
	};

	private static readonly string[] Days = new string[7] { "воскресен", "понедельник", "вторник", "сред", "четверг", "пятниц", "суббот" };

	private static readonly string[] DaysShort = new string[7] { "вс", "пн", "вт", "ср", "чт", "пт", "сб" };

	private static readonly string[] DaysEn = new string[7] { "sun", "mon", "tue", "wed", "thu", "fri", "sat" };

	private static readonly string[] DayCodes = new string[7] { "SU", "MO", "TU", "WE", "TH", "FR", "SA" };

	private static readonly string[] Ordinals = new string[20]
	{
		"перв", "втор", "трет", "четверт", "пят", "шест", "седьм", "восьм", "девят", "десят",
		"одиннадцат", "двенадцат", "тринадцат", "четырнадцат", "пятнадцат", "шестнадцат", "семнадцат", "восемнадцат", "девятнадцат", "двадцат"
	};

	private static readonly string[] Hours = new string[13]
	{
		"", "один", "два", "три", "четыре", "пять", "шесть", "семь", "восемь", "девять",
		"десять", "одиннадцать", "двенадцать"
	};

	private const string EnMonth = "(jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec)(?:uary|ruary|ch|il|e|y|ust|t|tember|ober|ember)?";

	private const string Num = "\\d+[.,]\\d+|\\d{1,4}|один|одну|два|две|три|четыре|пять|шесть|семь|восемь|девять|десять|полтора|полторы|an?|one|two|three|four|five|six|seven|eight|nine|ten";

	private const string Ord = "(?:перв|втор|трет|четв[её]рт|пят|шест|седьм|восьм|девят|десят|(?:один|две|три|четыр|пят|шест|сем|восем|девят)надцат|двадцат)(?:ого|ому|ое|ьего|ьему|ье)";

	private const string WeekDay = "(?:(?:понедельник|вторник|четверг)(?:а|у|и|ом|ам|ов|е)?|сред(?:а|ы|у|е|ой|ам)|пятниц(?:а|ы|у|е|ей|ам)|суббот(?:а|ы|у|е|ой|ам)|воскресен[ьи][а-я]*|пн|вт|ср|чт|пт|сб|вс|(?:sun|mon|tue|wed|thu|fri|sat)(?:day|sday|nesday|rsday|urday)?s?)(?![\\p{L}\\d])";

	private const string Workdays = "FREQ=WEEKLY;BYDAY=MO,TU,WE,TH,FR";

	private const string Weekend = "FREQ=WEEKLY;BYDAY=SA,SU";

	private static string FilePath => Path.Combine(Settings.Dir, "calendar.json");

	public string IcsStatus { get; private set; } = "";


	public IEnumerable<CalEvent> All
	{
		get
		{
			if (_repDay != DateTime.Today)
			{
				BuildRepeats();
			}
			return _local.Where((CalEvent x) => x.Repeat == null).Concat(_reps).Concat(_ics);
		}
	}

	public event Action Changed;

	public CalendarService()
	{
		try
		{
			_local.AddRange(SafeFile.Load<List<CalEvent>>(FilePath) ?? new List<CalEvent>());
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
		_remind.Tick += delegate
		{
			CheckReminders();
		};
		_remind.Start();
		_sync.Tick += delegate
		{
			SyncIcs();
		};
		_sync.Start();
		SyncIcs();
	}

	public IEnumerable<CalEvent> OnDay(DateTime d)
	{
		return from e in All
			where e.Start.Date == d.Date
			orderby (!e.AllDay) ? 1 : 0, e.Start
			select e;
	}

	public bool HasEvents(DateTime d)
	{
		return All.Any((CalEvent e) => e.Start.Date == d.Date);
	}

	public IEnumerable<CalEvent> Upcoming(int n)
	{
		return (from e in All
			where (!e.AllDay) ? (e.Start >= DateTime.Now.AddMinutes(-30.0)) : (e.Start.Date >= DateTime.Today)
			orderby e.Start
			select e).DistinctBy((CalEvent e) => e.Parent ?? e).Take(n);
	}

	public void Add(CalEvent e)
	{
		e.Added = DateTime.Now;
		_local.Add(e);
		Save();
		BuildRepeats();
		this.Changed?.Invoke();
	}

	public void Remove(CalEvent e)
	{
		if (_local.Remove(e.Parent ?? e))
		{
			Save();
			BuildRepeats();
			this.Changed?.Invoke();
		}
	}

	private void BuildRepeats()
	{
		_repDay = DateTime.Today;
		List<CalEvent> list = Expand(_local, DateTime.Today.AddDays(-40.0), DateTime.Today.AddDays(370.0));
		foreach (CalEvent was in _reps.Where((CalEvent x) => x.Notified10 || x.NotifiedNow))
		{
			CalEvent calEvent = list.FirstOrDefault((CalEvent x) => x.Parent == was.Parent && x.Start == was.Start);
			if (calEvent != null)
			{
				calEvent.Notified10 = was.Notified10;
				calEvent.NotifiedNow = was.NotifiedNow;
			}
		}
		_reps = list;
	}

	public static List<CalEvent> Expand(IEnumerable<CalEvent> list, DateTime from, DateTime to)
	{
		List<CalEvent> list2 = new List<CalEvent>();
		foreach (CalEvent p in list.Where((CalEvent x) => x.Repeat != null))
		{
			try
			{
				list2.AddRange(from d in Repeat(p.Start, p.Repeat, @from, to)
					select new CalEvent
					{
						Id = p.Id,
						Title = p.Title,
						Start = d,
						AllDay = p.AllDay,
						Added = p.Added,
						Parent = p
					});
			}
			catch (Exception ex)
			{
				Log.Write("repeat: " + ex.Message);
			}
		}
		return list2;
	}

	private void Save()
	{
		if (App.TestMode)
		{
			return;
		}
		try
		{
			Directory.CreateDirectory(Settings.Dir);
			_local.RemoveAll((CalEvent x) => x.Repeat == null && x.Start < DateTime.Today.AddDays(-7.0) && x.Added < DateTime.Today.AddDays(-7.0));
			SafeFile.Write(FilePath, JsonSerializer.Serialize(_local, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private void CheckReminders()
	{
		if (Hub.Island == null || Hub.Island.UrgentBusy)
		{
			return;
		}
		DateTime now = DateTime.Now;
		List<CalEvent> list = new List<CalEvent>();
		List<CalEvent> list2 = new List<CalEvent>();
		foreach (CalEvent item in All.Where((CalEvent x) => !x.AllDay).ToList())
		{
			TimeSpan timeSpan = item.Start - now;
			if (!item.Notified10 && timeSpan > TimeSpan.FromMinutes(1L) && timeSpan <= TimeSpan.FromMinutes(10L))
			{
				item.Notified10 = true;
				list.Add(item);
			}
			if (!item.NotifiedNow && timeSpan <= TimeSpan.Zero && timeSpan > TimeSpan.FromMinutes(-5L))
			{
				bool notifiedNow = (item.Notified10 = true);
				item.NotifiedNow = notifiedNow;
				list2.Add(item);
			}
		}
		if (list.Count + list2.Count == 0)
		{
			RemindDays(now);
			return;
		}
		List<CalEvent> list3 = (from x in list2.Concat(list)
			orderby x.Start
			select x).ToList();
		CalEvent calEvent = list3[0];
		bool flag2 = list2.Count > 0;
		string text = (flag2 ? Loc.T("Сейчас") : (Loc.En ? ("In " + Math.Ceiling((calEvent.Start - now).TotalMinutes) + " min") : (Loc.Uk ? ("За " + Math.Ceiling((calEvent.Start - now).TotalMinutes) + " хв") : ("Через " + Math.Ceiling((calEvent.Start - now).TotalMinutes) + " мин"))));
		string title;
		string sub;
		if (list3.Count == 1)
		{
			title = (flag2 ? calEvent.Title : (text + ": " + calEvent.Title));
			sub = (flag2 ? (text + " · ") : "") + calEvent.Start.ToString("HH:mm");
		}
		else
		{
			title = string.Join(", ", list3.Select((CalEvent x) => x.Title));
			sub = text + " · " + string.Join(", ", list3.Select((CalEvent x) => x.Start.ToString("HH:mm")).Distinct());
		}
		if (flag2)
		{
			SystemSounds.Asterisk.Play();
		}
		Hub.Island.ShowActivity("\ue787", "#FF453A", title, sub, delegate
		{
			Hub.Island.Expand(Hub.Island.CalendarP);
		}, flag2 ? 9 : 6, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
	}

	public static bool DayDue(CalEvent e, DateTime now)
	{
		if (!e.AllDay || e.FromIcs || (e.Parent ?? e).Told.Date >= e.Start.Date)
		{
			return false;
		}
		DateTime remindAt = e.RemindAt;
		DateTime dateTime = e.Start.Date.AddDays(1.0);
		if (now >= remindAt)
		{
			return now < ((remindAt.AddHours(1.0) > dateTime) ? remindAt.AddHours(1.0) : dateTime);
		}
		return false;
	}

	private void RemindDays(DateTime now)
	{
		if (Hub.Island.HiddenInGame)
		{
			return;
		}
		List<CalEvent> list = All.Where((CalEvent x) => DayDue(x, now)).ToList();
		if (list.Count == 0)
		{
			return;
		}
		foreach (CalEvent item in list)
		{
			(item.Parent ?? item).Told = item.Start.Date;
		}
		Save();
		SystemSounds.Asterisk.Play();
		Hub.Island.ShowActivity("\ue787", "#FF453A", string.Join(", ", list.Select((CalEvent x) => x.Title)), Loc.T("Сегодня"), delegate
		{
			Hub.Island.Expand(Hub.Island.CalendarP);
		}, 9.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
	}

	private static double NumOf(string s)
	{
		if (double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}
		switch (s.ToLowerInvariant())
		{
		case "полтора":
		case "полторы":
			return 1.5;
		case "два":
		case "две":
		case "two":
			return 2.0;
		case "три":
		case "three":
			return 3.0;
		case "четыре":
		case "four":
			return 4.0;
		case "five":
		case "пять":
			return 5.0;
		case "six":
		case "шесть":
			return 6.0;
		case "seven":
		case "семь":
			return 7.0;
		case "eight":
		case "восемь":
			return 8.0;
		case "девять":
		case "nine":
			return 9.0;
		case "ten":
		case "десять":
			return 10.0;
		default:
			return 1.0;
		}
	}

	private static int OrdinalOf(string w)
	{
		w = w.ToLowerInvariant().Replace('ё', 'е');
		return (from i in Enumerable.Range(0, Ordinals.Length)
			where w.StartsWith(Ordinals[i], StringComparison.Ordinal)
			orderby Ordinals[i].Length descending
			select i).First() + 1;
	}

	private static int DayOf(string w)
	{
		w = w.ToLowerInvariant();
		int num = Array.IndexOf(DaysShort, w);
		if (num < 0)
		{
			num = Array.FindIndex(Days, (string x) => w.StartsWith(x, StringComparison.Ordinal));
		}
		if (num >= 0)
		{
			return num;
		}
		return Array.FindIndex(DaysEn, (string x) => w.StartsWith(x, StringComparison.Ordinal));
	}

	public static CalEvent Parse(string text, DateTime defaultDay, DateTime? clock = null)
	{
		DateTime dateTime = clock ?? DateTime.Now;
		DateTime today = dateTime.Date;
		string t = " " + text.Trim() + " ";
		DateTime? day = null;
		TimeSpan? time = null;
		TimeSpan? soft = null;
		string text2 = null;
		string text3 = null;
		string part2 = "";
		bool flag = false;
		bool flag2 = false;
		bool midnight = false;
		Match i = Regex.Match(t, "\\s(?:кажд(?:ые|ый|ую|ое)|раз\\s+в|every)\\s+(?=(?:полчаса|half\\s+an\\s+hour|(?:(?:\\d+[.,]\\d+|\\d{1,4}|один|одну|два|две|три|четыре|пять|шесть|семь|восемь|девять|десять|полтора|полторы|an?|one|two|three|four|five|six|seven|eight|nine|ten)\\s*)?(?:минут[уы]?|мин|час(?:а|ов)?|ч|minutes?|mins?|hours?|hrs?))(?![\\p{L}\\d]))", RegexOptions.IgnoreCase);
		if (i.Success)
		{
			t = t.Remove(i.Index, i.Length).Insert(i.Index, " через ");
			text3 = Loc.T("Повторять по часам пока не умею, напомню один раз");
		}
		else if (Hit("(?:каждый\\s+день\\s+)?(?:по\\s+(?:будням|рабочим\\s+дням)|в\\s+будни|с\\s+понедельника\\s+по\\s+пятницу|кроме\\s+выходных|(?:on\\s+)?weekdays)|каждый\\s+(?:будний|рабочий)\\s+день|every\\s+weekday"))
		{
			text2 = "FREQ=WEEKLY;BYDAY=MO,TU,WE,TH,FR";
		}
		else if (Hit("по\\s+выходным(?:\\s+дням)?|каждые\\s+выходные|(?:every|on)\\s+weekends?"))
		{
			text2 = "FREQ=WEEKLY;BYDAY=SA,SU";
		}
		else if (Hit("(?:кажд[а-я]+|every|по(?=\\s+(?:[а-я]+[ая]м|пн|вт|ср|чт|пт|сб|вс)(?![а-я])))\\s+(?<d>(?:(?:понедельник|вторник|четверг)(?:а|у|и|ом|ам|ов|е)?|сред(?:а|ы|у|е|ой|ам)|пятниц(?:а|ы|у|е|ей|ам)|суббот(?:а|ы|у|е|ой|ам)|воскресен[ьи][а-я]*|пн|вт|ср|чт|пт|сб|вс|(?:sun|mon|tue|wed|thu|fri|sat)(?:day|sday|nesday|rsday|urday)?s?)(?![\\p{L}\\d]))(?:(?:\\s*,\\s*|\\s+(?:и|and)\\s+)(?:(?:по|кажд[а-я]+)\\s+)?(?<d>(?:(?:понедельник|вторник|четверг)(?:а|у|и|ом|ам|ов|е)?|сред(?:а|ы|у|е|ой|ам)|пятниц(?:а|ы|у|е|ей|ам)|суббот(?:а|ы|у|е|ой|ам)|воскресен[ьи][а-я]*|пн|вт|ср|чт|пт|сб|вс|(?:sun|mon|tue|wed|thu|fri|sat)(?:day|sday|nesday|rsday|urday)?s?)(?![\\p{L}\\d])))*"))
		{
			text2 = "FREQ=WEEKLY;BYDAY=" + string.Join(",", from x in i.Groups["d"].Captures.Select((Capture x) => DayOf(x.Value)).Distinct()
				orderby (x + 6) % 7
				select DayCodes[x]);
		}
		else if (Hit("кажд(?:ое|ый|ую)\\s+(утро|вечер|ночь)|по\\s+(утрам|вечерам|ночам)|every\\s+(morning|evening|night)"))
		{
			string text4 = (i.Groups[1].Value + i.Groups[2].Value + i.Groups[3].Value).ToLowerInvariant();
			text2 = "FREQ=DAILY";
			SetPart((text4.StartsWith("у") || text4 == "morning") ? "утра" : ((text4.StartsWith("н") || text4 == "night") ? "ночи" : "вечера"));
		}
		else if (Hit("кажд(?:ый|ого)\\s+день|ежедневно|(?:(?:один|1)\\s+)?раз\\s+в\\s+день|every\\s+day"))
		{
			text2 = "FREQ=DAILY";
		}
		else if (Hit("(?:каждые|каждый|раз\\s+в|every)\\s+(\\d+[.,]\\d+|\\d{1,4}|один|одну|два|две|три|четыре|пять|шесть|семь|восемь|девять|десять|полтора|полторы|an?|one|two|three|four|five|six|seven|eight|nine|ten)\\s*(день|дня|дней|недел[юиь]|месяц(?:а|ев)?|год(?:а)?|лет|days?|weeks?|months?|years?)"))
		{
			string text5 = i.Groups[2].Value.ToLowerInvariant();
			text2 = "FREQ=" + ((text5.StartsWith("д") || text5.StartsWith("d")) ? "DAILY" : ((text5.StartsWith("н") || text5.StartsWith("w")) ? "WEEKLY" : ((text5.StartsWith("м") || text5.StartsWith("mo")) ? "MONTHLY" : "YEARLY"))) + ";INTERVAL=" + Math.Max(1, (int)Math.Round(NumOf(i.Groups[1].Value)));
		}
		else if (Hit("кажд(?:ый|ого)\\s+месяца?|ежемесячно|(?:(?:один|1)\\s+)?раз\\s+в\\s+месяц|every\\s+month|кажд(?:ое|ого)(?=\\s+(?:\\d{1,2}(?:\\s*-?\\s*[а-я]{1,3})?|(?:двадцать\\s+|тридцать\\s+)?(?:перв|втор|трет|четв[её]рт|пят|шест|седьм|восьм|девят|десят|(?:один|две|три|четыр|пят|шест|сем|восем|девят)надцат|двадцат)(?:ого|ому|ое|ьего|ьему|ье))\\s+числ)"))
		{
			text2 = "FREQ=MONTHLY";
		}
		else if (Hit("кажд(?:ый|ого)\\s+года?|ежегодно|(?:(?:один|1)\\s+)?раз\\s+в\\s+год|every\\s+year"))
		{
			text2 = "FREQ=YEARLY";
		}
		if (text3 == null && Hit("кажд(?:ую|ой)\\s+неделю?|еженедельно|(?:(?:один|1)\\s+)?раз\\s+в\\s+неделю|every\\s+week") && text2 == null)
		{
			text2 = "FREQ=WEEKLY";
		}
		i = Regex.Match(t, "\\s(?:через|спустя|in)\\s+(?:(полчаса|half an hour)|(?:(\\d+[.,]\\d+|\\d{1,4}|один|одну|два|две|три|четыре|пять|шесть|семь|восемь|девять|десять|полтора|полторы|an?|one|two|three|four|five|six|seven|eight|nine|ten)\\s*)?(минут[уы]?|мин|час(?:а|ов)?|ч|minutes?|mins?|hours?|hrs?))(?![\\p{L}\\d])", RegexOptions.IgnoreCase);
		if (i.Success)
		{
			double num = (i.Groups[2].Success ? NumOf(i.Groups[2].Value) : 1.0);
			string text6 = i.Groups[3].Value.ToLowerInvariant();
			bool flag3 = text6.StartsWith("ч") || text6.StartsWith("h");
			double num2 = (i.Groups[1].Success ? 30.0 : (flag3 ? (num * 60.0) : num));
			Cut(i);
			if (flag3)
			{
				Match match = Regex.Match(t.Substring(i.Index), "^\\s+(?:(?:и|and)\\s+)?(\\d{1,2})(\\s*(?:минут[уы]?|мин|м|minutes?|mins?))?(?![\\p{L}\\d:.,])", RegexOptions.IgnoreCase);
				if (match.Success)
				{
					int num3 = int.Parse(match.Groups[1].Value);
					if (num3 < 60 && (match.Groups[2].Success || (num3 >= 10 && num3 % 5 == 0)))
					{
						num2 += (double)num3;
						t = t.Remove(i.Index, match.Length).Insert(i.Index, " ");
					}
				}
			}
			DateTime dateTime2 = dateTime.AddMinutes(num2);
			return new CalEvent
			{
				Title = Clean(t),
				Start = new DateTime(dateTime2.Year, dateTime2.Month, dateTime2.Day, dateTime2.Hour, dateTime2.Minute, 0),
				Note = text3
			};
		}
		i = Regex.Match(t, "\\s(?:через|спустя|in)\\s+(?:(\\d+[.,]\\d+|\\d{1,4}|один|одну|два|две|три|четыре|пять|шесть|семь|восемь|девять|десять|полтора|полторы|an?|one|two|three|four|five|six|seven|eight|nine|ten)\\s*)?(день|дня|дней|недел[юиь]|месяц(?:а|ев)?|days?|weeks?|months?)(?![\\p{L}\\d])", RegexOptions.IgnoreCase);
		if (i.Success)
		{
			int num4 = (int)Math.Round(i.Groups[1].Success ? NumOf(i.Groups[1].Value) : 1.0);
			string text7 = i.Groups[2].Value.ToLowerInvariant();
			day = (text7.StartsWith("д") ? today.AddDays(num4) : (text7.StartsWith("day") ? today.AddDays(num4) : ((text7.StartsWith("н") || text7.StartsWith("w")) ? today.AddDays(7 * num4) : today.AddMonths(num4))));
			Cut(i);
		}
		i = Regex.Match(t, "\\s(?:(?:на|к|ко|до|by)\\s+)?(послезавтра|завтра|сегодня|day after tomorrow|tomorrow|today|tonight)(?:\\s+(morning|afternoon|evening|night))?\\b", RegexOptions.IgnoreCase);
		if (!day.HasValue && i.Success)
		{
			string text8 = i.Groups[1].Value.ToLowerInvariant();
			bool flag4;
			switch (text8)
			{
			case "сегодня":
			case "today":
			case "tonight":
				flag4 = true;
				break;
			default:
				flag4 = false;
				break;
			}
			flag = flag4;
			int num5;
			if (flag)
			{
				num5 = 0;
			}
			else
			{
				flag4 = ((text8 == "завтра" || text8 == "tomorrow") ? true : false);
				num5 = (flag4 ? 1 : 2);
			}
			day = today.AddDays(num5);
			if (text8 == "tonight")
			{
				SetPart("вечера");
			}
			if (i.Groups[2].Success)
			{
				SetPart(i.Groups[2].Value.ToLowerInvariant() switch
				{
					"morning" => "утра", 
					"afternoon" => "дня", 
					"evening" => "вечера", 
					_ => "ночи", 
				});
			}
			Cut(i);
		}
		i = Regex.Match(t, "(?<!\\s[вВ])(?:\\s(?:к|до|на|с))?\\s(\\d{1,2})\\.(\\d{1,2})(\\.(\\d{2,4}))?\\b", RegexOptions.IgnoreCase);
		if (!day.HasValue && i.Success)
		{
			int day2 = int.Parse(i.Groups[1].Value);
			int month = int.Parse(i.Groups[2].Value);
			int num6 = (i.Groups[4].Success ? int.Parse(i.Groups[4].Value) : today.Year);
			if (num6 < 100)
			{
				num6 += 2000;
			}
			try
			{
				DateTime dateTime3 = new DateTime(num6, month, day2);
				if (!i.Groups[4].Success && dateTime3 < today)
				{
					dateTime3 = dateTime3.AddYears(1);
				}
				day = dateTime3;
				Cut(i);
			}
			catch
			{
			}
		}
		t = Regex.Replace(t, "(?<=\\s)(?:(двадцать|тридцать|20|30)\\s+)?((?:перв|втор|трет|четв[её]рт|пят|шест|седьм|восьм|девят|десят|(?:один|две|три|четыр|пят|шест|сем|восем|девят)надцат|двадцат)(?:ого|ому|ое|ьего|ьему|ье)|тридцатого|тридцатому|тридцатое)(?=\\s+(?:числ|" + string.Join("|", Months) + "))", delegate(Match x)
		{
			int num12;
			switch (x.Groups[1].Value.ToLowerInvariant())
			{
			case "двадцать":
			case "20":
				num12 = 20;
				break;
			case "тридцать":
			case "30":
				num12 = 30;
				break;
			default:
				num12 = 0;
				break;
			}
			return (num12 + (x.Groups[2].Value.StartsWith("тридцат", StringComparison.OrdinalIgnoreCase) ? 30 : OrdinalOf(x.Groups[2].Value))).ToString();
		}, RegexOptions.IgnoreCase);
		i = Regex.Match(t, "\\s(?:(?:к|до|на|с)\\s+)?(\\d{1,2})(?:\\s*-?\\s*(?:го|му|е))?\\s+(" + string.Join("|", Months) + ")[а-я]*(?:\\s+(\\d{4}))?\\b", RegexOptions.IgnoreCase);
		if (!day.HasValue && i.Success)
		{
			int mi2 = Array.FindIndex(Months, (string x) => Regex.IsMatch(i.Groups[2].Value, "^" + x, RegexOptions.IgnoreCase));
			SetDay(int.Parse(i.Groups[1].Value), mi2, i.Groups[3].Value, i);
		}
		if (!day.HasValue)
		{
			i = Regex.Match(t, "\\s(?:on\\s+)?(?:(\\d{1,2})(?:st|nd|rd|th)?\\s+(jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec)(?:uary|ruary|ch|il|e|y|ust|t|tember|ober|ember)?|(jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec)(?:uary|ruary|ch|il|e|y|ust|t|tember|ober|ember)?\\s+(\\d{1,2})(?:st|nd|rd|th)?)\\b", RegexOptions.IgnoreCase);
			if (i.Success)
			{
				bool success = i.Groups[1].Success;
				int mi3 = Array.IndexOf(MonthsEn, (success ? i.Groups[2] : i.Groups[3]).Value.ToLowerInvariant());
				SetDay(int.Parse((success ? i.Groups[1] : i.Groups[4]).Value), mi3, "", i);
			}
		}
		i = Regex.Match(t, "\\s(?:(?:к|до|на|с)\\s+)?(?:(\\d{1,2})(?:\\s*-?\\s*(?:го|ого|му|ому|е|ое))?\\s+числ(?:а|о|у|ом)(?:\\s+(следующего|будущего|этого|текущего)\\s+месяца)?|(\\d{1,2})-(?:го|ого))(?![\\p{L}\\d])", RegexOptions.IgnoreCase);
		if (!day.HasValue && i.Success)
		{
			int num7 = int.Parse(i.Groups[1].Value + i.Groups[3].Value);
			if (num7 >= 1 && num7 <= 31)
			{
				DateTime dateTime4 = new DateTime(today.Year, today.Month, 1);
				string text9 = i.Groups[2].Value.ToLowerInvariant();
				if ((text9 == "следующего" || text9 == "будущего") ? true : false)
				{
					dateTime4 = dateTime4.AddMonths(1);
				}
				while (num7 > DateTime.DaysInMonth(dateTime4.Year, dateTime4.Month) || dateTime4.AddDays(num7 - 1) < today)
				{
					dateTime4 = dateTime4.AddMonths(1);
				}
				day = dateTime4.AddDays(num7 - 1);
				flag2 = true;
				Cut(i);
			}
		}
		if (!day.HasValue)
		{
			DateTime value = today.AddDays(7 - (int)(today.DayOfWeek + 6) % 7);
			bool flag5 = Hit("на\\s+(?:следующей|будущей)\\s+неделе|next\\s+week");
			i = Regex.Match(t, "(?:\\s(?:(?:(?:в|во|к|ко|до|на|с|со|on|by)\\s+)?(?:(следующ[а-я]*|будущ[а-я]*|next)|(эт(?:от|у|о|ой|ому)|this)|ближайш[а-я]*)|в|во|к|ко|до|на|с|со|on|by)|^)\\s+((?:(?:понедельник|вторник|четверг)(?:а|у|и|ом|ам|ов|е)?|сред(?:а|ы|у|е|ой|ам)|пятниц(?:а|ы|у|е|ей|ам)|суббот(?:а|ы|у|е|ой|ам)|воскресен[ьи][а-я]*|пн|вт|ср|чт|пт|сб|вс|(?:sun|mon|tue|wed|thu|fri|sat)(?:day|sday|nesday|rsday|urday)?s?)(?![\\p{L}\\d]))|\\s((?:(?:понедельник|вторник|четверг)(?:а|у|и|ом|ам|ов|е)?|сред(?:а|ы|у|е|ой|ам)|пятниц(?:а|ы|у|е|ей|ам)|суббот(?:а|ы|у|е|ой|ам)|воскресен[ьи][а-я]*|пн|вт|ср|чт|пт|сб|вс|(?:sun|mon|tue|wed|thu|fri|sat)(?:day|sday|nesday|rsday|urday)?s?)(?![\\p{L}\\d]))(?=\\s+(?:в\\s+|at\\s+)?\\d{1,2}[:.]\\d{2}\\s)", RegexOptions.IgnoreCase);
			if (i.Success)
			{
				int num8 = DayOf(i.Groups[3].Value + i.Groups[4].Value);
				DateTime dateTime5 = (i.Groups[2].Success ? today : today.AddDays(1.0));
				while (dateTime5.DayOfWeek != (DayOfWeek)num8)
				{
					dateTime5 = dateTime5.AddDays(1.0);
				}
				day = ((flag5 || i.Groups[1].Success) ? value.AddDays((num8 + 6) % 7) : dateTime5);
				Cut(i);
			}
			else if (Hit("(?:на|в)\\s+(?:(?:эт(?:их|и)|ближайшие|ближайших|(следующ[а-я]*))\\s+)?(?:выходных|выходные)|(?:on\\s+)?(?:the|this)\\s+weekend"))
			{
				day = ((flag5 || i.Groups[1].Success) ? value.AddDays(5.0) : ((today.DayOfWeek == DayOfWeek.Sunday) ? today : today.AddDays((double)(6 - today.DayOfWeek))));
			}
			else if (flag5)
			{
				day = value;
			}
			else if (Hit("в\\s+(?:следующем|будущем)\\s+месяце|next\\s+month"))
			{
				day = new DateTime(today.Year, today.Month, 1).AddMonths(1);
			}
		}
		if (Hit("(?:(?:в|к|at)\\s+)?(?:полдень|полудню|noon)"))
		{
			time = TimeSpan.FromHours(12);
		}
		else if (Hit("(?:(?:в|к|at)\\s+)?(?:полночь|полуночи|midnight)"))
		{
			time = TimeSpan.Zero;
			midnight = true;
		}
		if (Hit("(рано\\s+)?(?:с\\s+утра|утром)|(?:in\\s+the|this)\\s+morning"))
		{
			SetPart("утра");
			if (i.Groups[1].Success)
			{
				soft = TimeSpan.FromHours(7);
			}
		}
		else if (Hit("(поздно\\s+)?вечером|(?:in\\s+the|this)\\s+evening"))
		{
			SetPart("вечера");
			if (i.Groups[1].Success)
			{
				soft = TimeSpan.FromHours(22);
			}
		}
		else if (Hit("ночью|at\\s+night"))
		{
			SetPart("ночи");
		}
		else if (Hit("(?<!\\sс\\s)дн[её]м|в\\s+обед|(после\\s+обеда)|(?:in\\s+the|this)\\s+afternoon"))
		{
			SetPart("дня");
			if (i.Groups[1].Success)
			{
				soft = TimeSpan.FromHours(15);
			}
		}
		t = Regex.Replace(t, "(?<=\\s(?:в|к|до)\\s+)(" + string.Join("|", Hours.Skip(1)) + ")(?=\\s+(?:час(?:а|ов|ам)?|утра|дня|вечера|ночи)\\s|\\s*$)", (Match x) => Array.IndexOf(Hours, x.Value.ToLowerInvariant()).ToString(), RegexOptions.IgnoreCase);
		t = Regex.Replace(t, "(?<=\\s(?:в|к|до)\\s+)(" + string.Join("|", Hours.Skip(4)) + ")(?=\\s)(?!\\s+(?:раз|дн|лет|недел|месяц|человек|мест|рук|класс))", (Match x) => Array.IndexOf(Hours, x.Value.ToLowerInvariant()).ToString(), RegexOptions.IgnoreCase);
		if (!Clock("(?:(?:в|к|ко|до|на|с|около|at|by)\\s+)?(?<h>\\d{1,2})[:\\.](?<m>\\d{2})(?:\\s*(?<p>am|pm|утра|дня|вечера|ночи))?") && !Clock("(?:(?:в|к|до|на|at)\\s+)?(?<h>\\d{1,2})-(?<m>00)(?:\\s*(?<p>am|pm|утра|дня|вечера|ночи))?|(?:в|к|до|at)\\s+(?<h>\\d{1,2})-(?<m>15|30|45)(?:\\s*(?<p>am|pm|утра|дня|вечера|ночи))?") && !Clock("(?:в|к|до|at)\\s+(?<h>\\d{1,2})\\s*(?:часов|часа|час|ч)\\s*(?:(?<m>[0-5]\\d)(?:\\s*(?:минут[уы]?|мин|м))?|(?<m>\\d)\\s*(?:минут[уы]?|мин|м))(?:\\s*(?<p>am|pm|утра|дня|вечера|ночи))?") && !Clock("(?:в|к|до|на|at)\\s+(?<h>\\d{1,2})\\s+(?<m>[0-5]\\d)(?:\\s*(?<p>am|pm|утра|дня|вечера|ночи))?(?![:.,%\\d-])(?!\\s*(?:минут|мин|час|ч\\s|руб|₽|%|лет|год|человек|раз|штук|шт|кг|км|м\\s|числ))") && !Clock("(?:в|к|до|at)\\s+(?!(?:19|20)\\d[1-46-9])(?<h>[01]\\d|2[0-3])(?<m>[0-5]\\d)(?!\\d|\\s*(?:г\\s|г\\.|год|руб|₽|р\\s|км|м\\s|шт))") && !Clock("(?:at\\s+)?(?<h>\\d{1,2})\\s*(?<p>am|pm)|(?:в|at)\\s+(?<h>\\d{1,2})(?!\\s+раз)(?:\\s*(?:час(?:а|ов)?|ч))?(?:\\s+(?<p>утра|дня|вечера|ночи))?"))
		{
			Clock("(?:к|до|с)\\s+(?<h>\\d{1,2})(?:\\s*(?:час(?:а|ам|ов)?|ч))?\\s+(?<p>утра|дня|вечера|ночи)|(?:к|до)\\s+(?<h>\\d{1,2})(?:\\s*(?:час(?:ам|ов)|ч)|(?=\\s*$))|(?:на\\s+)?(?<h>\\d{1,2})(?:\\s*час(?:а|ов)?)?\\s+(?<p>утра|вечера)");
		}
		if (!time.HasValue && Hit("(?<!(?:км|\\d|раз)\\s)(?:в|к)\\s+(?:(?:один|1)\\s+)?час[у]?(?!\\s+пик)(?:\\s+(дня|ночи))?"))
		{
			time = TimeSpan.FromHours((i.Groups[1].Value.ToLowerInvariant() == "ночи" || (i.Groups[1].Value.Length == 0 && part2 == "ночи")) ? 1 : 13);
		}
		i = Regex.Match(t, "\\s(?:(?:в|к)\\s+(?:половин[ае]|пол[\\s-]?)\\s*|пол-?)((?:перв|втор|трет|четв[её]рт|пят|шест|седьм|восьм|девят|десят|(?:один|две|три|четыр|пят|шест|сем|восем|девят)надцат|двадцат)(?:ого|ому|ое|ьего|ьему|ье))(?:\\s+(утра|дня|вечера|ночи))?(?![\\p{L}\\d])", RegexOptions.IgnoreCase);
		if (!time.HasValue && i.Success)
		{
			int num9 = OrdinalOf(i.Groups[1].Value);
			if (num9 <= 12)
			{
				if (i.Groups[2].Success)
				{
					part2 = i.Groups[2].Value.ToLowerInvariant();
				}
				time = new TimeSpan(Half((num9 == 1) ? 12 : (num9 - 1), part2), 30, 0);
				Cut(i);
			}
		}
		TimeSpan? timeSpan = time;
		if (!timeSpan.HasValue)
		{
			time = soft;
		}
		DateTime dateTime6 = day ?? defaultDay.Date;
		if (text2 != null)
		{
			if (text2 == "FREQ=MONTHLY" && flag2 && dateTime6.Day == 31)
			{
				text2 += ";BYMONTHDAY=-1";
			}
			if (!day.HasValue && dateTime6 < today)
			{
				dateTime6 = today;
			}
			if (midnight)
			{
				dateTime6 = dateTime6.AddDays(1.0);
			}
			DateTime dateTime7 = dateTime6 + (time ?? TimeSpan.Zero);
			DateTime dateTime8 = (time.HasValue ? dateTime : ((dateTime.Hour < 9) ? today : today.AddDays(1.0)));
			DateTime dateTime9 = Repeat(dateTime7, text2, dateTime8, ((dateTime7 > dateTime8) ? dateTime7 : dateTime8).AddYears(9)).FirstOrDefault();
			return new CalEvent
			{
				Title = Clean(t),
				Start = ((dateTime9 == default(DateTime)) ? dateTime7 : dateTime9),
				AllDay = !time.HasValue,
				Repeat = text2
			};
		}
		if (midnight)
		{
			dateTime6 = dateTime6.AddDays(1.0);
		}
		if (time.HasValue && dateTime6 + time.Value <= dateTime)
		{
			if (!day.HasValue)
			{
				if (dateTime6 == today)
				{
					dateTime6 = dateTime6.AddDays(1.0);
				}
			}
			else if (flag2 && dateTime6 == today)
			{
				do
				{
					dateTime6 = new DateTime(dateTime6.Year, dateTime6.Month, 1).AddMonths(1).AddDays(today.Day - 1);
				}
				while (dateTime6.Day != today.Day);
			}
			else if (flag)
			{
				if (part2 == "ночи" && time.Value.Hours < 6)
				{
					dateTime6 = dateTime6.AddDays(1.0);
				}
				else if (soft.HasValue && time == soft)
				{
					DateTime dateTime10 = dateTime.AddHours(1.0);
					dateTime6 = dateTime10.Date;
					time = new TimeSpan(dateTime10.Hour, dateTime10.Minute, 0);
				}
				else if (part2.Length == 0)
				{
					int num5 = time.Value.Hours;
					if (num5 > 0 && num5 < 12 && dateTime6 + time.Value + TimeSpan.FromHours(12) > dateTime)
					{
						time += TimeSpan.FromHours(12);
					}
				}
			}
		}
		return new CalEvent
		{
			Title = Clean(t),
			Start = dateTime6 + (time ?? TimeSpan.Zero),
			AllDay = !time.HasValue
		};
		bool Clock(string re)
		{
			if (time.HasValue)
			{
				return false;
			}
			i = Regex.Match(t, "\\s(?:" + re + ")(?![\\p{L}\\d])", RegexOptions.IgnoreCase);
			if (!i.Success)
			{
				return false;
			}
			int num10 = int.Parse(i.Groups["h"].Value);
			int num11 = (i.Groups["m"].Success ? int.Parse(i.Groups["m"].Value) : 0);
			string text10 = (i.Groups["p"].Success ? i.Groups["p"].Value.ToLowerInvariant() : part2);
			if (num10 == 12 && text10 == "вечера")
			{
				num10 = 0;
				midnight = true;
			}
			num10 = Half(num10, text10);
			if (num10 >= 24 || num11 >= 60)
			{
				midnight = false;
				return true;
			}
			part2 = text10;
			time = new TimeSpan(num10, num11, 0);
			Cut(i);
			return true;
		}
		string Cut(Match m)
		{
			t = t.Remove(m.Index, m.Length).Insert(m.Index, " ");
			return m.Value;
		}
		static int Half(int h, string part)
		{
			bool flag6 = ((part == "вечера" || part == "pm") ? true : false);
			if (flag6 || (part == "дня" && h < 10))
			{
				if (h >= 12)
				{
					return h;
				}
				return h + 12;
			}
			if (part == "ночи" && h >= 9 && h < 12)
			{
				return h + 12;
			}
			flag6 = ((part == "ночи" || part == "am") ? true : false);
			if (flag6 && h == 12)
			{
				return 0;
			}
			return h;
		}
		bool Hit(string re)
		{
			i = Regex.Match(t, "(?<!\\sна)\\s(?:" + re + ")(?![\\p{L}\\d])", RegexOptions.IgnoreCase);
			if (i.Success)
			{
				Cut(i);
			}
			return i.Success;
		}
		void SetDay(int dd, int mi, string year, Match mm)
		{
			try
			{
				int j = ((year.Length == 4) ? int.Parse(year) : today.Year);
				if (year.Length == 0)
				{
					for (; (dd > DateTime.DaysInMonth(j, mi + 1) && j < today.Year + 8) || (dd <= DateTime.DaysInMonth(j, mi + 1) && new DateTime(j, mi + 1, dd) < today); j++)
					{
					}
				}
				DateTime value2 = new DateTime(j, mi + 1, dd);
				day = value2;
				Cut(mm);
			}
			catch
			{
			}
		}
		void SetPart(string p)
		{
			part2 = p;
			soft = TimeSpan.FromHours(p switch
			{
				"утра" => 9, 
				"дня" => 13, 
				"вечера" => 19, 
				_ => 23, 
			});
		}
	}

	private static string Clean(string t)
	{
		t = Regex.Replace(t, "\\s+", " ").Trim().Trim(',', '-', '—', ' ');
		t = Regex.Replace(t, "\\s+,", ",");
		t = Regex.Replace(t, "^(напомни(ть|те)?|напоминание|remind me to|reminder)\\s+", "", RegexOptions.IgnoreCase);
		t = Regex.Replace(t, "^мне\\s+", "", RegexOptions.IgnoreCase);
		t = Regex.Replace(t, "\\s+(в|во|к|ко|до)$", "", RegexOptions.IgnoreCase);
		if (t.Length == 0)
		{
			return Loc.T("Напоминание");
		}
		char reference = char.ToUpper(t[0]);
		return string.Concat(new ReadOnlySpan<char>(ref reference), t.Substring(1));
	}

	public async Task SyncIcs()
	{
		string url = (Settings.Current.CalendarIcs ?? "").Trim();
		string text = url;
		if (text.Length == 0)
		{
			_ics = new List<CalEvent>();
			IcsStatus = "";
			this.Changed?.Invoke();
			return;
		}
		try
		{
			if (text.StartsWith("webcal://"))
			{
				text = "https://" + text.Substring(9);
			}
			List<CalEvent> list = ParseIcs(await Http.GetStringAsync(text));
			if (url != (Settings.Current.CalendarIcs ?? "").Trim()) return;
			foreach (CalEvent e in list)
			{
				CalEvent calEvent = _ics.FirstOrDefault((CalEvent x) => x.Start == e.Start && x.Title == e.Title);
				if (calEvent != null)
				{
					e.Notified10 = calEvent.Notified10;
					e.NotifiedNow = calEvent.NotifiedNow;
				}
			}
			_ics = list;
			IcsStatus = $"Синхронизировано в {DateTime.Now:HH:mm} · событий: {_ics.Count}";
		}
		catch (Exception ex)
		{
			if (url != (Settings.Current.CalendarIcs ?? "").Trim()) return;
			IcsStatus = "Не удалось загрузить календарь";
			Log.Write("ics: " + ex.Message);
		}
		this.Changed?.Invoke();
	}

	private static List<CalEvent> ParseIcs(string text)
	{
		List<string> list = new List<string>();
		string[] array = text.Replace("\r\n", "\n").Split('\n');
		foreach (string text2 in array)
		{
			if ((text2.StartsWith(" ") || text2.StartsWith("\t")) && list.Count > 0)
			{
				List<string> list2 = list;
				list2[list2.Count - 1] += text2.Substring(1);
			}
			else
			{
				list.Add(text2);
			}
		}
		List<CalEvent> list3 = new List<CalEvent>();
		CalEvent calEvent = null;
		string text3 = null;
		string item = null;
		DateTime d = default(DateTime);
		TimeZoneInfo zone = null;
		HashSet<DateTime> hashSet = new HashSet<DateTime>();
		DateTime d2 = default(DateTime);
		bool flag = false;
		HashSet<(string, DateTime)> hashSet2 = new HashSet<(string, DateTime)>();
		List<(string, string, DateTime, TimeZoneInfo, bool, string, HashSet<DateTime>)> list4 = new List<(string, string, DateTime, TimeZoneInfo, bool, string, HashSet<DateTime>)>();
		foreach (string item2 in list)
		{
			if (item2 == "BEGIN:VEVENT")
			{
				calEvent = new CalEvent
				{
					FromIcs = true
				};
				text3 = (item = null);
				d2 = default(DateTime);
				d = d2;
				zone = null;
				hashSet = new HashSet<DateTime>();
				flag = false;
			}
			else if (item2 == "END:VEVENT")
			{
				if (calEvent != null && d2 != default(DateTime))
				{
					hashSet2.Add((item, d2));
				}
				if (calEvent != null && calEvent.Title != null && d != default(DateTime) && !flag)
				{
					list4.Add((item, calEvent.Title, d, zone, calEvent.AllDay, (d2 != default(DateTime)) ? null : text3, hashSet));
				}
				calEvent = null;
			}
			else
			{
				if (calEvent == null)
				{
					continue;
				}
				int num = item2.IndexOf(':');
				if (num < 0)
				{
					continue;
				}
				string text4 = item2.Substring(0, num);
				string text5 = item2.Substring(num + 1);
				TimeZoneInfo zone2;
				bool allDay;
				switch (text4.Split(';')[0])
				{
				case "SUMMARY":
					calEvent.Title = text5.Replace("\\,", ",").Replace("\\n", " ").Replace("\\;", ";");
					break;
				case "UID":
					item = text5;
					break;
				case "STATUS":
					flag = text5 == "CANCELLED";
					break;
				case "RRULE":
					text3 = text5;
					break;
				case "DTSTART":
				{
					if (When(text4, text5, out d, out zone, out var allDay2))
					{
						calEvent.AllDay = allDay2;
					}
					break;
				}
				case "EXDATE":
					array = text5.Split(',');
					foreach (string val in array)
					{
						if (When(text4, val, out var d3, out zone2, out allDay))
						{
							hashSet.Add(d3);
						}
					}
					break;
				case "RECURRENCE-ID":
					When(text4, text5, out d2, out zone2, out allDay);
					break;
				}
			}
		}
		DateTime from = DateTime.Today.AddDays(-40.0);
		DateTime to = DateTime.Today.AddDays(120.0);
		foreach (var item3 in list4)
		{
			IEnumerable<DateTime> enumerable;
			if (item3.Item6 != null)
			{
				enumerable = Repeat(item3.Item3, item3.Item6, from.AddDays(-1.0), to);
			}
			else
			{
				IEnumerable<DateTime> enumerable2 = new DateTime[1] { item3.Item3 };
				enumerable = enumerable2;
			}
			foreach (DateTime item4 in enumerable)
			{
				if (item3.Item6 == null || (!item3.Item7.Contains(item4) && !hashSet2.Contains((item3.Item1, item4))))
				{
					list3.Add(new CalEvent
					{
						FromIcs = true,
						Title = item3.Item2,
						Start = Local(item4, item3.Item4, item3.Item5),
						AllDay = item3.Item5
					});
				}
			}
		}
		return list3.Where((CalEvent e) => e.Start >= from && e.Start <= to).ToList();
	}

	private static bool When(string key, string val, out DateTime d, out TimeZoneInfo zone, out bool allDay)
	{
		zone = null;
		allDay = false;
		val = val.Trim();
		if (val.Length == 8)
		{
			allDay = true;
			return DateTime.TryParseExact(val, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);
		}
		if (!DateTime.TryParseExact(val.TrimEnd('Z'), "yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
		{
			return false;
		}
		if (val.EndsWith("Z"))
		{
			zone = TimeZoneInfo.Utc;
		}
		else
		{
			Match match = Regex.Match(key, "TZID=\"?([^;\"]+)");
			if (match != null && match.Success)
			{
				try
				{
					zone = TimeZoneInfo.FindSystemTimeZoneById(match.Groups[1].Value);
				}
				catch
				{
				}
			}
		}
		return true;
	}

	private static DateTime Local(DateTime d, TimeZoneInfo zone, bool allDay)
	{
		if (allDay || zone == null)
		{
			return d;
		}
		try
		{
			return DateTime.SpecifyKind(TimeZoneInfo.ConvertTime(DateTime.SpecifyKind(d, DateTimeKind.Unspecified), zone, TimeZoneInfo.Local), DateTimeKind.Unspecified);
		}
		catch
		{
			return d;
		}
	}

	public static IEnumerable<DateTime> Repeat(DateTime start, string rule, DateTime from, DateTime to)
	{
		Dictionary<string, string> p = (from x in rule.Split(';')
			select x.Split('=') into x
			where x.Length == 2
			group x by x[0]).ToDictionary((IGrouping<string, string[]> x) => x.Key, (IGrouping<string, string[]> x) => x.First()[1]);
		string freq = p.GetValueOrDefault("FREQ", "");
		int step = ((!int.TryParse(p.GetValueOrDefault("INTERVAL"), out var interval) || interval <= 0) ? 1 : interval);
		int count = (int.TryParse(p.GetValueOrDefault("COUNT"), out var parsedCount) ? parsedCount : int.MaxValue);
		DateTime until = ((!p.TryGetValue("UNTIL", out var value) || !When("", value, out var d, out var zone, out var allDay)) ? DateTime.MaxValue : (allDay ? d.AddDays(1.0).AddSeconds(-1.0) : d.AddHours((zone != null) ? 14 : 0)));
		string[] codes = new string[7] { "SU", "MO", "TU", "WE", "TH", "FR", "SA" };
		List<(int n, int day)> by = (from x in p.GetValueOrDefault("BYDAY", "").Split(',')
			where x.Length >= 2
			select (n: int.TryParse(x.Substring(0, x.Length - 2), out var n) ? n : 0, day: Array.IndexOf(codes, x.Substring(x.Length - 2))) into x
			where x.day >= 0
			select x).ToList();
		int made = 0;
		DateTime last = ((to < until) ? to : until);
		for (int i = 0; i < 20000 && made < count; i++)
		{
			List<DateTime> list = new List<DateTime>();
			DateTime floor;
			if (freq == "DAILY")
			{
				floor = start.AddDays((long)i * (long)step);
				if (by.Count == 0 || by.Any(((int n, int day) x) => x.day == (int)floor.DayOfWeek))
				{
					list.Add(floor);
				}
			}
			else if (freq == "WEEKLY")
			{
				floor = start.AddDays(-((int)(start.DayOfWeek + 6) % 7) + 7L * (long)i * step);
				if (by.Count == 0)
				{
					list.Add(start.AddDays(7L * (long)i * step));
				}
				else
				{
					foreach (var item in by)
					{
						list.Add(floor.AddDays((item.day + 6) % 7));
					}
				}
			}
			else if (freq == "MONTHLY" || freq == "YEARLY")
			{
				int months = i * step * ((!(freq == "YEARLY")) ? 1 : 12);
				floor = new DateTime(start.Year, start.Month, 1).AddMonths(months) + start.TimeOfDay;
				int days = DateTime.DaysInMonth(floor.Year, floor.Month);
				if (by.Count > 0 && by.All(((int n, int day) x) => x.n != 0))
				{
					foreach (var item in by)
					{
						int first = 1 + (int)(item.day - floor.DayOfWeek + 7) % 7;
						int day = ((item.n > 0) ? (first + 7 * (item.n - 1)) : (first + 7 * ((days - first) / 7 + item.n + 1)));
						if (day >= 1 && day <= days)
						{
							list.Add(floor.AddDays(day - 1));
						}
					}
				}
				else if (int.TryParse(p.GetValueOrDefault("BYMONTHDAY"), out var monthDay))
				{
					int day = ((monthDay > 0) ? monthDay : (days + 1 + monthDay));
					if (day >= 1 && day <= days)
					{
						list.Add(floor.AddDays(day - 1));
					}
				}
				else if (start.Day <= days)
				{
					list.Add(floor.AddDays(start.Day - 1));
				}
			}
			else
			{
				yield return start;
				yield break;
			}
			if (floor > last && floor > start)
			{
				yield break;
			}
			foreach (DateTime date in list.OrderBy((DateTime x) => x))
			{
				if (date < start)
				{
					continue;
				}
				if (date > last || made >= count)
				{
					yield break;
				}
				made++;
				if (date >= from)
				{
					yield return date;
				}
			}
		}
	}
}
