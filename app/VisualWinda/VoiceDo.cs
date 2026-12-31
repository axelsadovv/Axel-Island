using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media;

namespace VisualWinda;

internal static class VoiceDo
{
	private static readonly Random Rnd = new Random();

	public static readonly (string title, string text)[] Help = new(string, string)[7]
	{
		("Время и дела", "«Таймер на 10 минут», «сколько осталось», «добавь 5 минут», «будильник на 7 утра», «запусти секундомер», «напомни завтра в 9 позвонить маме», «запиши купить молоко», «какие планы на сегодня», «какое сегодня число»"),
		("Музыка и звук", "«Следующая песня», «пауза», «включи песню Группа крови», «что играет», «перемотай на 30 секунд», «сначала», «включи радио», «громкость 40», «потише», «выключи звук», «звук на наушники», «выключи микрофон»"),
		("Вид острова", "«Измени цвет острова на зелёный», «верни обычный цвет», «тёмная тема», «поставь тему океан», «включи снег», «поменьше снега», «убери гирлянду», «запусти салют», «включи жидкое стекло», «спрячь остров»"),
		("Компьютер", "«Яркость 50», «темнее», «выключи экран», «выключи компьютер через час», «отмени выключение», «не засыпай», «заблокируй компьютер», «сверни все окна», «спрячь ярлыки», «смени обои», «включи вайфай», «не беспокоить 2 часа»"),
		("Программы и сайты", "«Открой телеграм», «открой папку загрузки», «открой ютуб», «найди рецепт блинов», «найди на ютубе обзор мыши», «найди в картах аптека», «открой заметки», «открой нейросеть»"),
		("Экран", "«Сделай скриншот», «скриншот области», «запиши экран», «останови запись», «скопируй текст с экрана», «пипетка», «включи субтитры»"),
		("Спросить", "«Сколько будет 25 умножить на 4», «переведи hello», «как будет кошка по-английски», «сколько заряда», «сколько я сегодня за компьютером», «сколько дней до Нового года», «подбрось монетку», «спроси у нейросети, как варить рис», «погода»")
	};

	public static void Run(VoiceParse.Ask a, string original)
	{
		IslandWindow island = Hub.Island;
		Settings current = Settings.Current;
		bool flag = a.Arg != "off";
		switch (a.Id)
		{
		case "help":
			island.OpenSettings("commands");
			break;
		case "hello":
			island.PillEyes.Happy();
			Ok("\ue76e", "#FFD60A", "Привет!", Loc.T("Скажите «что ты умеешь», и я покажу список команд"), delegate
			{
				island.OpenSettings("commands");
			}, 4.0);
			break;
		case "thanks":
			island.PillEyes.Emote(Emotion.Love);
			Ok("\ueb51", "#FF2D55", "Пожалуйста!");
			break;
		case "here":
			island.PillEyes.Happy();
			Ok("\ue720", "#30D158", "Я здесь, слышу вас");
			break;
		case "nothing":
			break;
		case "sw-start":
			if (!Hub.Stopwatch.Running)
			{
				Hub.Stopwatch.Toggle();
			}
			Ok("\ue916", "#FF9F0A", "Секундомер идёт", null, delegate
			{
				island.Expand(island.TimerP);
			});
			break;
		case "sw-stop":
			if (Hub.Stopwatch.Running)
			{
				Hub.Stopwatch.Toggle();
			}
			if (Hub.Stopwatch.Active)
			{
				Ok("\ue916", "#FF9F0A", F("Секундомер: {0}", new object[1] { StopwatchService.Fmt2(Hub.Stopwatch.Elapsed) }), null, null, 6.0);
			}
			else
			{
				Ok("\ue916", "#636366", "Секундомер не запущен");
			}
			break;
		case "sw-reset":
			Hub.Stopwatch.Reset();
			Ok("\ue916", "#FF9F0A", "Секундомер сброшен");
			break;
		case "power":
			if (a.N <= 0)
			{
				PowerTimer.StartSeconds((a.Arg == "sleep") ? 15 : 60, a.Arg, Loc.T("Голосовая команда"));
				break;
			}
			PowerTimer.Start(a.N, a.Arg, once: true);
			Ok("\ue7e8", "#FF9F0A", PowerTimer.Verb(a.Arg) + " " + Loc.T("в") + " " + DateTime.Now.AddMinutes(a.N).ToString("HH:mm"), Loc.T("Чтобы отменить, скажите «отмени выключение»"), null, 4.5);
			break;
		case "power-cancel":
			if (PowerTimer.Active)
			{
				PowerTimer.Cancel();
				Ok("\ue73e", "#30D158", "Отменено");
			}
			else
			{
				Ok("\ue7e8", "#636366", "Таймер выключения не запущен");
			}
			break;
		case "awake":
			KeepAwake.Set(flag);
			Ok("\uec32", flag ? "#FF9F0A" : "#636366", flag ? "Не сплю" : "Можно спать", Loc.T(flag ? "Компьютер и экран не уснут, пока не выключите" : "Компьютер снова засыпает как обычно"));
			break;
		case "screen-off":
		{
			IntPtr own = new WindowInteropHelper(island).Handle;
			ScreenFade.Run(delegate
			{
				SystemControl.MonitorOff(own);
			});
			break;
		}
		case "bright":
			MonitorBrightness.Set(a.N);
			Ok("\ue706", "#FFD60A", F("Яркость {0}%", new object[1] { a.N }));
			break;
		case "bright-step":
			StepBrightness(a.N, delegate(int v)
			{
				Ok("\ue706", "#FFD60A", F("Яркость {0}%", new object[1] { v }));
			});
			break;
		case "desktop":
			SystemControl.ShowDesktop();
			break;
		case "icons":
			DesktopIcons.SetHidden(!flag);
			Ok("\ue8fc", "#0A84FF", flag ? "Ярлыки на месте" : "Ярлыки спрятаны");
			break;
		case "wall-next":
			if (Wallpapers.OwnFiles().Count == 0)
			{
				Ok("\ue91b", "#636366", "Своих обоев пока нет", Loc.T("Нажмите, чтобы добавить"), delegate
				{
					island.OpenSettings("desktop");
				}, 5.0);
			}
			else
			{
				Wallpapers.Next();
				Ok("\ue91b", "#30D158", "Обои сменил");
			}
			break;
		case "vol":
			if (AudioDevices.IsMuted && a.N > 0)
			{
				AudioDevices.ToggleMute();
			}
			AudioVolume.Set01((double)a.N / 100.0);
			break;
		case "vol-step":
			AudioVolume.Set01(AudioVolume.Get01() + (double)a.N / 100.0);
			break;
		case "mute":
			if (AudioDevices.IsMuted != flag)
			{
				AudioDevices.ToggleMute();
			}
			if (!flag && AudioVolume.Get01() < 0.02)
			{
				AudioVolume.Set01(0.3);
			}
			Ok(flag ? "\ue74f" : "\ue767", flag ? "#636366" : "#0A84FF", flag ? "Звук выключен" : "Звук включён");
			break;
		case "out":
		{
			(string, string) tuple2 = FindOutput(a.Arg);
			if (tuple2.Item1 == null)
			{
				Ok("\ue7f5", "#636366", F("Не нашёл «{0}»", new object[1] { a.Arg }), Loc.T("Скажите, например, «звук на наушники»"));
			}
			else
			{
				AudioDevices.SetDefault(tuple2.Item1);
				Ok("\ue7f5", "#0A84FF", F("Звук: {0}", new object[1] { tuple2.Item2 }));
			}
			break;
		}
		case "mic":
		{
			(string, bool)? tuple = SystemControl.Mic();
			if (!tuple.HasValue)
			{
				Ok("\ue720", "#636366", "Микрофон не найден");
				break;
			}
			if (tuple.Value.Item2 == flag)
			{
				SystemControl.ToggleMic();
			}
			Ok("\ue720", flag ? "#30D158" : "#FF453A", flag ? "Микрофон включён" : "Микрофон выключен", flag ? null : Loc.T("Меня вы теперь тоже не дозовётесь: включите его в управлении"), null, flag ? 3.2 : 6.0);
			break;
		}
		case "radio":
			if (a.Arg == "off")
			{
				IslandRadio.Stop();
				Ok("\ue769", "#FF2D55", "Радио выключено");
				break;
			}
			if (a.Arg == "next")
			{
				IslandRadio.Step(1);
			}
			else
			{
				IslandRadio.Play(IslandRadio.Current ?? IslandRadio.Last);
			}
			Ok("\ue7f6", "#FF2D55", F("Радио: {0}", new object[1] { (IslandRadio.Current ?? IslandRadio.Last).Name }));
			break;
		case "playing":
			if (IslandRadio.Active && IslandRadio.Current != null)
			{
				Ok("\ue7f6", "#FF2D55", F("Радио: {0}", new object[1] { IslandRadio.Current.Name }));
			}
			else if (Hub.Media.HasMedia && !string.IsNullOrWhiteSpace(Hub.Media.Title))
			{
				Ok("\ue8d6", "#FF2D55", Hub.Media.Title, Hub.Media.Artist, delegate
				{
					island.Expand(island.Music);
				}, 6.0);
			}
			else
			{
				Ok("\ue8d6", "#636366", "Сейчас ничего не играет");
			}
			break;
		case "seek":
		case "seek-start":
		{
			if (!Hub.Media.HasMedia || !Hub.Media.CanSeek)
			{
				Ok("\ue8d6", "#636366", "Здесь перемотать не получится");
				break;
			}
			TimeSpan timeSpan = ((a.Id == "seek-start") ? TimeSpan.Zero : (Hub.Media.Position + TimeSpan.FromSeconds(a.N)));
			if (timeSpan < TimeSpan.Zero)
			{
				timeSpan = TimeSpan.Zero;
			}
			Hub.Media.Seek(timeSpan);
			Ok((a.N < 0 || a.Id == "seek-start") ? "\ueb9e" : "\ueb9d", "#FF2D55", (a.Id == "seek-start") ? "С начала" : F("Перемотал на {0}", new object[1] { Fmt.Time(timeSpan) }));
			break;
		}
		case "song":
			Song(a.Arg, original);
			break;
		case "color":
			if (a.Arg == "")
			{
				current.IslandColor = "";
				Look();
				Ok("\ue790", "#5E5CE6", "Цвет острова снова как в теме");
			}
			else if (Pro.Require("Свой цвет острова"))
			{
				current.IslandColor = VoiceParse.ColorHex(a.Arg);
				Look();
				Ok("\ue790", (a.Arg == "чёрный") ? "#8E8E93" : (Light(current.IslandColor) ? "#636366" : current.IslandColor), F("Цвет острова: {0}", new object[1] { Loc.T(a.Arg) }));
			}
			break;
		case "theme":
		{
			string color2 = a.Arg;
			if ((color2 == "dark" || color2 == "light") ? true : false)
			{
				if (ThemeManager.IsLight == (a.Arg == "light"))
				{
					Ok("\ue793", "#5E5CE6", (a.Arg == "light") ? "Светлая тема" : "Тёмная тема");
				}
				else
				{
					island.ToggleLightDark();
				}
				break;
			}
			ThemeDef themeDef = ThemeManager.Themes.FirstOrDefault((ThemeDef x) => x.Id == a.Arg);
			if (!(themeDef == null) && (Pro.ThemeFree(themeDef.Id) || Pro.Require("Темы")))
			{
				Pro.PickTheme(themeDef.Id, themeDef.Light);
				Look();
				Ok("\ue790", "#5E5CE6", F("Тема: {0}", new object[1] { Loc.T(themeDef.Name) }));
			}
			break;
		}
		case "wintheme":
			DayNight.WindowsTheme(a.Arg == "light");
			Ok("\ue793", "#5E5CE6", (a.Arg == "light") ? "Светлая тема Windows" : "Тёмная тема Windows");
			break;
		case "snow":
		case "garland":
		case "holiday":
		case "hat":
			if (!flag || Pro.Require("Снег и праздничные украшения"))
			{
				if (a.Id == "snow")
				{
					current.ScreenSnow = flag;
				}
				if (a.Id == "hat")
				{
					current.SantaHat = flag;
				}
				if (a.Id == "garland")
				{
					current.Garland = ((!flag) ? "off" : ((current.Garland == "off") ? "blink" : current.Garland));
				}
				if (a.Id == "holiday")
				{
					current.HolidayMode = (flag ? "dates" : "off");
				}
				if (flag && !Holiday.Active)
				{
					current.HolidayMode = "dates";
				}
				if (flag && !Holiday.Active)
				{
					current.HolidayMode = "always";
				}
				Settings.Save();
				string color2 = (flag ? "#5AC8FA" : "#636366");
				Ok("\ue9c8", color2, a.Id switch
				{
					"snow" => (!flag) ? "Снег убран" : "Снег пошёл", 
					"hat" => (!flag) ? "Шапка убрана" : "Шапка на месте", 
					"garland" => (!flag) ? "Гирлянда убрана" : "Гирлянда горит", 
					_ => (!flag) ? "Украшения выключены" : "Украшения включены", 
				}, (flag && Perf.UserEco) ? Loc.T("Сейчас включена «Экономия», из-за неё украшений может быть не видно") : null);
			}
			break;
		case "snow-amount":
			current.SnowAmount = Math.Clamp(current.SnowAmount + a.N, 20, 200);
			Settings.Save();
			Ok("\ue9c8", "#5AC8FA", F("Снега теперь {0}%", new object[1] { current.SnowAmount }));
			break;
		case "fireworks":
			if (Pro.Require("Салют"))
			{
				FireworksWindow.Launch(15.0);
			}
			break;
		case "glass":
			if (!flag || Pro.Require("Жидкое стекло"))
			{
				current.LiquidGlass = flag;
				Look();
				Ok("\ue790", "#5AC8FA", flag ? "Жидкое стекло включено" : "Жидкое стекло выключено");
			}
			break;
		case "glow":
		{
			Settings settings = current;
			string glow;
			if (!flag)
			{
				glow = "none";
			}
			else
			{
				string glow2 = current.Glow;
				bool flag2 = ((glow2 == null || (glow2 != null && glow2.Length == 0) || glow2 == "none") ? true : false);
				glow = (flag2 ? "aurora" : current.Glow);
			}
			settings.Glow = glow;
			Settings.Save();
			Ok("\ue790", "#BF7BFF", flag ? "Рамка светится" : "Рамка выключена");
			break;
		}
		case "hide":
			island.HideNow();
			break;
		case "show":
			island.ShowYourself(asked: true);
			break;
		case "collapse":
			island.Collapse();
			break;
		case "settings":
			island.OpenSettings("island");
			break;
		case "dnd":
			current.DndUntil = (flag ? DateTime.Now.AddMinutes(Math.Clamp(a.N, 1, 1440)) : DateTime.MinValue);
			Settings.Save();
			Ok("\ue708", flag ? "#5E5CE6" : "#636366", flag ? F("Не беспокою до {0}", new object[1] { current.DndUntil.ToString("HH:mm") }) : "Уведомления снова включены");
			break;
		case "rec":
			if (flag)
			{
				if (!Hub.Recorder.Recording)
				{
					Hub.Recorder.Start();
				}
			}
			else if (Hub.Recorder.Recording)
			{
				Hub.Recorder.Stop();
			}
			else
			{
				Ok("\ue7c8", "#636366", "Запись не идёт");
			}
			break;
		case "shot-area":
			Hub.Screen.SnipArea();
			break;
		case "ocr":
			Hub.Screen.TextFromScreen();
			break;
		case "picker":
			Hub.Screen.PickColor();
			break;
		case "subs":
			if (!flag)
			{
				LiveSubs.Stop();
				Ok("\ue7f0", "#636366", "Субтитры выключены");
			}
			else if (Pro.Require("Живые субтитры"))
			{
				LiveSubs.Start();
			}
			break;
		case "date":
		{
			string title2 = DateTime.Now.ToString("d MMMM, dddd", Loc.Culture);
			Ok("\ue787", "#FF453A", title2, null, delegate
			{
				island.Expand(island.CalendarP);
			}, 5.0);
			break;
		}
		case "newyear":
		{
			int days = (new DateTime(DateTime.Today.Year + 1, 1, 1) - DateTime.Today).Days;
			Ok("\ue9c8", "#5AC8FA", F("До Нового года: {0} дн.", new object[1] { days }), null, null, 5.0);
			break;
		}
		case "battery":
		{
			PowerStatus powerStatus = SystemInformation.PowerStatus;
			if ((powerStatus.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) != 0 || powerStatus.BatteryLifePercent > 1f)
			{
				Ok("\ue83f", "#636366", "Здесь нет батареи");
				break;
			}
			Ok("\ue83f", "#30D158", F("Заряд {0}%", new object[1] { (int)Math.Round(powerStatus.BatteryLifePercent * 100f) }), Loc.T((powerStatus.PowerLineStatus == PowerLineStatus.Online) ? "На зарядке" : "От батареи"), null, 5.0);
			break;
		}
		case "screentime":
			Ok("\ue7f4", "#0A84FF", F("Сегодня за компьютером: {0}", new object[1] { Loc.T(ScreenTime.Fmt(ScreenTime.Total(DateTime.Today))) }), null, null, 5.0);
			break;
		case "plans":
		{
			List<CalEvent> list = Hub.Calendar.OnDay(DateTime.Today.AddDays((a.Arg == "1") ? 1 : 0)).ToList();
			Ok("\ue787", "#FF453A", (list.Count != 0) ? (string.Join(" · ", from e in list.Take(2)
				select (e.AllDay ? "" : (e.Start.ToString("HH:mm") + " ")) + e.Title) + ((list.Count > 2) ? (" · " + F("и ещё {0}", new object[1] { list.Count - 2 })) : "")) : ((a.Arg == "1") ? "На завтра планов нет" : "На сегодня планов нет"), null, delegate
			{
				island.Expand(island.CalendarP);
			}, 7.0);
			break;
		}
		case "coin":
			Ok("\ue8ec", "#FFD60A", (Rnd.Next(2) == 0) ? "Орёл" : "Решка", null, null, 4.0);
			break;
		case "dice":
			Ok("\ue7fc", "#FFD60A", F("Выпало {0}", new object[1] { Rnd.Next(1, 7) }), null, null, 4.0);
			break;
		case "random":
		{
			long[] array2 = (from x in a.Arg.Split(' ')
				select (long)Math.Min(decimal.Parse(x), 1000000000m) into x
				orderby x
				select x).ToArray();
			Ok("\ue8ef", "#FFD60A", F("Выпало {0}", new object[1] { Rnd.NextInt64(array2[0], array2[1] + 1) }), null, null, 4.0);
			break;
		}
		case "calc":
		{
			if (a.Arg == "0?")
			{
				Ok("\ue8ef", "#FF9F0A", "На ноль делить нельзя");
				break;
			}
			string res = a.Arg.Replace(".", Loc.En ? "." : ",");
			Ok("\ue8ef", "#30D158", F("Получается {0}", new object[1] { res }), Loc.T("Нажмите, чтобы скопировать"), delegate
			{
				Hub.Clipboard.SetText(res);
			}, 6.0);
			break;
		}
		case "translate-selected":
			QuickTranslate.Run();
			break;
		case "translate":
			if (Pro.Require("Перевод текста"))
			{
				Translate(a.Arg, original);
			}
			break;
		case "search":
		{
			string[] array = a.Arg.Split('|', 3);
			ScreenTools.Open(string.Format(array[0], Uri.EscapeDataString(array[2])));
			Ok("\ue721", "#0A84FF", F("Ищу «{0}»", new object[1] { array[2] }), array[1]);
			break;
		}
		case "ai":
			if (a.Arg.Trim().Length == 0)
			{
				island.Expand(island.AiP);
			}
			else
			{
				island.AiP.AskText(Tail(original, a.Arg));
			}
			break;
		case "page":
		{
			if (a.Arg == "game")
			{
				island.OpenGame();
				break;
			}
			IslandWindow islandWindow = island;
			islandWindow.Expand(a.Arg switch
			{
				"notes" => island.NotesP, 
				"clip" => island.ClipP, 
				"timer" => island.TimerP, 
				"friends" => island.FriendsP, 
				"ai" => island.AiP, 
				"control" => island.ControlP, 
				"music" => island.Music, 
				"weather" => island.WeatherP, 
				"calendar" => island.CalendarP, 
				"widgets" => island.WidgetsP, 
				_ => island.Home, 
			});
			break;
		}
		default:
			Log.Write("voice: нет действия для " + a.Id);
			break;
		}
		static string F(string f, params object[] x)
		{
			return string.Format(Loc.T(f), x);
		}
		static void Look()
		{
			ThemeManager.Apply();
			Settings.Save();
		}
		void Ok(string glyph, string color, string title, string sub = null, Action click = null, double sec = 3.2)
		{
			island.ShowActivity(glyph, color, title, sub ?? ("«" + original + "»"), click, sec, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
		}
	}

	private static string Tail(string original, string said)
	{
		int num = said.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
		string[] array = original.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		if (num <= 0 || num > array.Length)
		{
			return said;
		}
		return string.Join(" ", array[^num..]).TrimStart(',', ' ');
	}

	private static async void StepBrightness(int d, Action<int> done)
	{
		try
		{
			int num = ((MonitorBrightness.Current < 0) ? ((await MonitorBrightness.GetAsync()) ?? Settings.Current.SoftBrightness) : MonitorBrightness.Current);
			int num2 = Math.Clamp(num + d, 0, 100);
			MonitorBrightness.Set(num2);
			done(num2);
		}
		catch (Exception ex)
		{
			Log.Write("voice brightness: " + ex.Message);
		}
	}

	private static (string id, string name) FindOutput(string what)
	{
		List<(string id, string name)> source = AudioDevices.List();
		string input = VoiceCommands.Normalize(what);
		Func<string, bool> hit = (Regex.IsMatch(input, "наушник|гарнитур|уши") ? new Func<string, bool>(AudioDevices.IsHeadphones) : (Regex.IsMatch(input, "колонк|динамик") ? ((Func<string, bool>)((string n) => !AudioDevices.IsHeadphones(n) && Regex.IsMatch(n, "динамик|колонк|speaker", RegexOptions.IgnoreCase))) : (Regex.IsMatch(input, "монитор|телевизор|экран|телик") ? ((Func<string, bool>)((string n) => Regex.IsMatch(n, "nvidia|hdmi|display|монитор|\\btv\\b|amd", RegexOptions.IgnoreCase))) : ((Func<string, bool>)((string n) => n.Contains(what.Trim(), StringComparison.OrdinalIgnoreCase))))));
		string now = AudioDevices.Default().id;
		List<(string, string)> source2 = source.Where(((string id, string name) x) => hit(x.name)).ToList();
		if (!source2.Any<(string, string)>(((string id, string name) x) => x.id != now))
		{
			return source2.FirstOrDefault();
		}
		return source2.First<(string, string)>(((string id, string name) x) => x.id != now);
	}

	private static bool Light(string hex)
	{
		Color color = (Color)ColorConverter.ConvertFromString(hex);
		return (double)(int)color.R * 0.3 + (double)(int)color.G * 0.59 + (double)(int)color.B * 0.11 > 150.0;
	}

	public static void Song(string what, string original)
	{
		IslandRadio.Service service = IslandRadio.Services.FirstOrDefault((IslandRadio.Service x) => x.Id == Settings.Current.MusicService) ?? IslandRadio.Services.First((IslandRadio.Service x) => x.Id == (VoiceCommands.HasSpotify ? "spotify" : "ytmusic"));
		IslandRadio.Open(service, what);
		Hub.Island.ShowActivity("\ue8d6", "#1DB954", string.Format(Loc.T("Ищу «{0}»"), what), service.Name, null, 3.2, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
	}

	private static async void Translate(string arg, string original)
	{
		int num = arg.IndexOf('|');
		string text2 = arg.Substring(0, num);
		string text = arg.Substring(num + 1);
		IslandWindow island = Hub.Island;
		island.ShowActivity("\ue8c1", "#0A84FF", "Перевожу…", "«" + text + "»", null, 10.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
		string res = null;
		try
		{
			res = await TextTools.Translate(text, (!(text2 == "")) ? text2 : (Regex.IsMatch(text, "[а-я]") ? "en" : null));
		}
		catch (Exception ex)
		{
			Log.Write("voice translate: " + ex.Message);
		}
		if (string.IsNullOrWhiteSpace(res))
		{
			island.ShowActivity("\ue8c1", "#FF453A", "Не получилось перевести", "Проверьте интернет", null, 4.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			return;
		}
		island.ShowActivity("\ue8c1", "#0A84FF", res, "«" + text + "» · " + Loc.T("нажмите, чтобы скопировать"), delegate
		{
			Hub.Clipboard.SetText(res);
		}, 8.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
	}
}
