using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Serialization;

namespace VisualWinda;

public sealed class CalEvent
{
	private static readonly CultureInfo Ru = Loc.Culture;

	public string Id { get; set; } = Guid.NewGuid().ToString("N");


	public string Title { get; set; }

	public DateTime Start { get; set; }

	public bool AllDay { get; set; }

	public bool FromIcs { get; set; }

	public bool Notified10 { get; set; }

	public bool NotifiedNow { get; set; }

	public DateTime Added { get; set; }

	public string Repeat { get; set; }

	public DateTime Told { get; set; }

	[JsonIgnore]
	public CalEvent Parent { get; set; }

	[JsonIgnore]
	public string Note { get; set; }

	[JsonIgnore]
	public DateTime RemindAt => MorningFor((Parent ?? this).Added);

	[JsonIgnore]
	public string RepeatText
	{
		get
		{
			string rule = (Parent ?? this).Repeat;
			if (string.IsNullOrEmpty(rule))
			{
				return "";
			}
			string text = Get("FREQ");
			string text2 = Get("BYDAY");
			string text3 = Get("INTERVAL");
			if (text2 == "MO,TU,WE,TH,FR")
			{
				return Loc.T("По будням").ToLower(Ru);
			}
			if (text2 == "SA,SU")
			{
				return Loc.T("По выходным").ToLower(Ru);
			}
			if (text3.Length > 0 && text3 != "1")
			{
				return string.Format(Loc.T(text switch
				{
					"MONTHLY" => "раз в {0} мес.", 
					"WEEKLY" => "раз в {0} нед.", 
					"DAILY" => "раз в {0} дн.", 
					_ => "раз в {0} г.", 
				}), text3);
			}
			string text4 = Loc.T(text switch
			{
				"MONTHLY" => "Каждый месяц", 
				"WEEKLY" => "Каждую неделю", 
				"DAILY" => "Каждый день", 
				_ => "Каждый год", 
			}).ToLower(Ru);
			if (text2.Length == 0)
			{
				return text4;
			}
			List<int> list = (from x in text2.Split(',')
				select Array.IndexOf(new string[7] { "SU", "MO", "TU", "WE", "TH", "FR", "SA" }, x) into x
				where x >= 0
				select x).ToList();
			return text4 + ": " + ((list.Count == 1) ? Ru.DateTimeFormat.GetDayName((DayOfWeek)list[0]) : string.Join(", ", list.Select((int x) => Ru.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)x))));
			string Get(string k)
			{
				return rule.Split(';').FirstOrDefault((string x) => x.StartsWith(k + "="))?.Substring(k.Length + 1) ?? "";
			}
		}
	}

	[JsonIgnore]
	public string WhenText
	{
		get
		{
			DateTime date = Start.Date;
			string text = ((date == DateTime.Today) ? Loc.T("сегодня").ToLower(Ru) : ((date == DateTime.Today.AddDays(1.0)) ? Loc.T("завтра") : Start.ToString((date.Year == DateTime.Today.Year) ? "d MMMM" : "d MMMM yyyy", Ru)));
			DateTime dateTime = MorningFor((Added == default(DateTime)) ? DateTime.Now : Added);
			string text2 = string.Format(Loc.T(AllDay ? "напомню в {0}" : "в {0}"), (AllDay ? dateTime : Start).ToString("HH:mm"));
			if (RepeatText.Length > 0)
			{
				return RepeatText + (AllDay ? " · " : " ") + text2 + " · " + string.Format(Loc.T("первый раз {0}"), text);
			}
			return text + (AllDay ? " · " : " ") + text2;
		}
	}

	public string TimeText
	{
		get
		{
			if (!AllDay)
			{
				return Start.ToString("HH:mm");
			}
			return "весь день";
		}
	}

	public string DayText
	{
		get
		{
			DateTime date = Start.Date;
			if (date == DateTime.Today)
			{
				return "Сегодня";
			}
			if (date == DateTime.Today.AddDays(1.0))
			{
				return "Завтра";
			}
			return date.ToString("d MMMM, ddd", Ru);
		}
	}

	private DateTime MorningFor(DateTime added)
	{
		if (added.Date != Start.Date || added.Hour < 8)
		{
			return Start.Date.AddHours(9.0);
		}
		DateTime dateTime = added.AddHours(1.0);
		return new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, dateTime.Hour, dateTime.Minute, 0);
	}
}
