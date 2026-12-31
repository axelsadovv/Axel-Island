using System.Linq;

namespace VisualWinda;

public static class WidgetCatalog
{
	public static readonly WidgetInfo[] All = new WidgetInfo[29]
	{
		new WidgetInfo
		{
			Type = "clock",
			Name = "Часы",
			Desc = "Крупное время и дата",
			Glyph = "\ue823",
			Color = "#0A84FF",
			Create = () => new ClockWidget()
		},
		new WidgetInfo
		{
			Type = "analog",
			Name = "Стрелочные часы",
			Desc = "Классический циферблат",
			Glyph = "\ue916",
			Color = "#5E5CE6",
			Create = () => new AnalogWidget()
		},
		new WidgetInfo
		{
			Type = "weekday",
			Name = "День недели",
			Desc = "Крупно в разрядку прямо на обоях",
			Glyph = "\ue787",
			Color = "#FF6FB5",
			Create = () => new WeekdayWidget()
		},
		new WidgetInfo
		{
			Type = "world",
			Name = "Мировое время",
			Desc = "Любые города мира: добавьте свои",
			Glyph = "\ue774",
			Color = "#64D2FF",
			Create = () => new WorldClockWidget()
		},
		new WidgetInfo
		{
			Type = "weather",
			Name = "Погода",
			Desc = "Сейчас и по часам, там где вы",
			Glyph = "\ue706",
			Color = "#FFB020",
			Create = () => new WeatherWidget()
		},
		new WidgetInfo
		{
			Type = "forecast",
			Name = "Прогноз",
			Desc = "Погода на 5 дней, там где вы",
			Glyph = "\ue753",
			Color = "#FF9F0A",
			Create = () => new ForecastWidget()
		},
		new WidgetInfo
		{
			Type = "calendar",
			Name = "Календарь",
			Desc = "Месяц с отметками событий",
			Glyph = "\ue787",
			Color = "#FF453A",
			Create = () => new CalendarWidget()
		},
		new WidgetInfo
		{
			Type = "agenda",
			Name = "Ближайшие дела",
			Desc = "События и напоминания",
			Glyph = "\ue8f4",
			Color = "#FF6B6B",
			Create = () => new AgendaWidget()
		},
		new WidgetInfo
		{
			Type = "todo",
			Name = "Список дел",
			Desc = "Галочки, которые приятно ставить",
			Glyph = "\ue73a",
			Color = "#30D158",
			Create = () => new TodoWidget()
		},
		new WidgetInfo
		{
			Type = "note",
			Name = "Стикер",
			Desc = "Записка прямо на рабочем столе",
			Glyph = "\ue70b",
			Color = "#FFD60A",
			Create = () => new NoteWidget()
		},
		new WidgetInfo
		{
			Type = "countdown",
			Name = "Обратный отсчёт",
			Desc = "Сколько дней до важной даты",
			Glyph = "\ue81c",
			Color = "#BF5AF2",
			Create = () => new CountdownWidget()
		},
		new WidgetInfo
		{
			Type = "timer",
			Name = "Таймер",
			Desc = "Тот же таймер, что в острове",
			Glyph = "\ue916",
			Color = "#FF9F0A",
			Create = () => new TimerWidget()
		},
		new WidgetInfo
		{
			Type = "focus",
			Name = "Фокус",
			Desc = "Помодоро: 25 минут работы, 5 отдыха",
			Glyph = "\ue7c1",
			Color = "#FF375F",
			Create = () => new FocusWidget()
		},
		new WidgetInfo
		{
			Type = "music",
			Name = "Музыка",
			Desc = "Что играет и кнопки управления",
			Glyph = "\ue8d6",
			Color = "#FF2D55",
			Create = () => new MusicWidget()
		},
		new WidgetInfo
		{
			Type = "system",
			Name = "Нагрузка",
			Desc = "Процессор, видеокарта, память",
			Glyph = "\ue9d9",
			Color = "#0A84FF",
			Create = () => new SystemWidget()
		},
		new WidgetInfo
		{
			Type = "network",
			Name = "Интернет",
			Desc = "Скорость загрузки и отдачи",
			Glyph = "\ue701",
			Color = "#32D74B",
			Create = () => new NetworkWidget()
		},
		new WidgetInfo
		{
			Type = "disks",
			Name = "Диски",
			Desc = "Сколько места свободно",
			Glyph = "\ueda2",
			Color = "#AC8E68",
			Create = () => new DisksWidget()
		},
		new WidgetInfo
		{
			Type = "keys",
			Name = "Клавиши",
			Desc = "Какие клавиши нажаты: WASD, Shift, пробел — для стримов",
			Glyph = "\ue765",
			Color = "#BF5AF2",
			Create = () => new KeysWidget()
		},
		new WidgetInfo
		{
			Type = "folder",
			Name = "Папка",
			Desc = "Как на айфоне: перетащите ярлыки со стола",
			Glyph = "\ue8b7",
			Color = "#0A84FF",
			Create = () => new FolderWidget()
		},
		new WidgetInfo
		{
			Type = "apps",
			Name = "Быстрый запуск",
			Desc = "Любимые приложения в один клик",
			Glyph = "\ue71d",
			Color = "#5E5CE6",
			Create = () => new AppsWidget()
		},
		new WidgetInfo
		{
			Type = "photo",
			Name = "Фото",
			Desc = "Красивая картинка или своё фото (двойной клик)",
			Glyph = "\ue91b",
			Color = "#FF9F0A",
			Create = () => new PhotoWidget()
		},
		new WidgetInfo
		{
			Type = "gif",
			Name = "Гифка",
			Desc = "Любая GIF на рабочем столе",
			Glyph = "\ue8b9",
			Color = "#FF375F",
			Create = () => new GifWidget()
		},
		new WidgetInfo
		{
			Type = "quote",
			Name = "Мысль дня",
			Desc = "Короткая фраза, каждый день новая",
			Glyph = "\ue8bd",
			Color = "#64D2FF",
			Create = () => new QuoteWidget()
		},
		new WidgetInfo
		{
			Type = "pet",
			Name = "Питомец",
			Desc = "Пиксельный друг живёт на столе",
			Glyph = "\ue76e",
			Color = "#30D158",
			Create = () => new PetWidget()
		},
		new WidgetInfo
		{
			Type = "dice",
			Name = "Кубик",
			Desc = "Кубик или монетка: клик — бросок",
			Glyph = "\ue8a1",
			Color = "#FF453A",
			Create = () => new DiceWidget()
		},
		new WidgetInfo
		{
			Type = "currency",
			Name = "Курсы валют",
			Desc = "Любые валюты и крипта, к вчера",
			Glyph = "\ue8c7",
			Color = "#30D158",
			Create = () => new CurrencyWidget()
		},
		new WidgetInfo
		{
			Type = "moon",
			Name = "Луна",
			Desc = "Фаза луны и сколько до полнолуния",
			Glyph = "\ue708",
			Color = "#5E5CE6",
			Create = () => new MoonWidget()
		},
		new WidgetInfo
		{
			Type = "ping",
			Name = "Пинг",
			Desc = "Задержка до Google, Cloudflare, Steam и график",
			Glyph = "\ue701",
			Color = "#0A84FF",
			Create = () => new PingWidget()
		},
		new WidgetInfo
		{
			Type = "faceit",
			Name = "FACEIT",
			Desc = "Ваше Эло и уровень на рабочем столе",
			Glyph = "\ue7fc",
			Color = "#FF5500",
			Create = () => new FaceitWidget()
		}
	};

	public static WidgetInfo Find(string type)
	{
		return All.FirstOrDefault((WidgetInfo i) => i.Type == type);
	}
}
