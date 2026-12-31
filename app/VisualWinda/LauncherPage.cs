using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;

namespace VisualWinda;

public partial class LauncherPage : UserControl, IIslandPage
{
	private List<LauncherItem> _items = new List<LauncherItem>();

	public string Title => "Команда";

	public Size PageSize => new Size(620.0, 64 + Math.Min(_items.Count, 7) * 46 + ((_items.Count > 0) ? 12 : 0));

	public LauncherPage()
	{
		InitializeComponent();
	}

	public void OnShown()
	{
		Input.Text = "";
		FileIndex.Warm();
		Refresh();
	}

	public void OnHidden()
	{
	}

	public void FocusInput()
	{
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			Input.Focus();
			Keyboard.Focus(Input);
		}, DispatcherPriority.Input);
	}

	private void Input_TextChanged(object sender, TextChangedEventArgs e)
	{
		Refresh();
	}

	private static async void After(Action a, int ms = 220)
	{
		Hub.Island.Collapse();
		await Task.Delay(ms);
		await Hub.Island.Folded();
		a();
	}

	private void Refresh()
	{
		string q = (Input.Text ?? "").Trim();
		List<LauncherItem> list = new List<LauncherItem>();
		string low = q.ToLowerInvariant();
		if (q.Length == 0)
		{
			list.Add(new LauncherItem
			{
				Title = "Скриншот области",
				Hint = "действие",
				Glyph = "\ue7a8",
				Run = delegate
				{
					After(Hub.Screen.SnipArea, 150);
				}
			});
			list.Add(new LauncherItem
			{
				Title = "Скриншот всего экрана",
				Hint = "действие",
				Glyph = "\ue740",
				Run = delegate
				{
					After(Hub.Screen.FullScreen, 450);
				}
			});
			list.Add(new LauncherItem
			{
				Title = "Текст с экрана",
				Hint = "действие",
				Glyph = "\ue8d2",
				Run = delegate
				{
					After(Hub.Screen.TextFromScreen, 300);
				}
			});
			list.Add(new LauncherItem
			{
				Title = "Запись экрана",
				Hint = "действие",
				Glyph = "\ue714",
				Run = delegate
				{
					After(Hub.Recorder.Toggle, 300);
				}
			});
			list.Add(new LauncherItem
			{
				Title = (LiveSubs.Running ? "Выключить субтитры" : "Живые субтитры с переводом"),
				Hint = "действие",
				Glyph = "\ued1e",
				Run = delegate
				{
					After(LiveSubs.Toggle, 100);
				}
			});
			list.Add(new LauncherItem
			{
				Title = "Таймер на 5 минут",
				Hint = "таймер 5",
				Glyph = "\ue916",
				Run = delegate
				{
					Hub.Timer.Start(TimeSpan.FromMinutes(5L));
					Hub.Island.Collapse();
				}
			});
			Set(list);
			return;
		}
		if (Regex.IsMatch(q, "^[\\d\\s\\.,\\+\\-\\*/\\(\\)%]+$") && Regex.IsMatch(q, "\\d\\s*[\\+\\-\\*/%]\\s*[\\d\\(]"))
		{
			try
			{
				decimal? num = Calc.Eval(q);
				if (num.HasValue)
				{
					decimal valueOrDefault = num.GetValueOrDefault();
					string res = Math.Round(valueOrDefault, 10).ToString("0.##########", CultureInfo.InvariantCulture);
					list.Add(new LauncherItem
					{
						Title = "= " + res,
						Hint = "Enter — скопировать",
						Glyph = "\ue8ef",
						Run = delegate
						{
							Hub.Clipboard.SetText(res);
							Hub.Island.Collapse();
							Hub.Island.ShowActivity("\ue8ef", "#FF9F0A", q + " = " + res, "Скопировано в буфер");
						}
					});
				}
			}
			catch (DivideByZeroException)
			{
				list.Add(new LauncherItem
				{
					Title = "На ноль делить нельзя",
					Hint = "калькулятор",
					Glyph = "\ue8ef",
					Run = delegate
					{
					}
				});
			}
		}
		Match match = Regex.Match(low, "^(таймер|timer|т)\\s+(\\d+([\\.,]\\d+)?)\\s*(м|мин|минут[аыу]?|min|mins|minutes?|с|сек|секунд[аыу]?|s|sec|seconds?|ч|час|часа|часов|h|hours?)?$");
		if (match.Success)
		{
			double value = Math.Min(double.Parse(match.Groups[2].Value.Replace(',', '.'), CultureInfo.InvariantCulture), 999999.0);
			string value2 = match.Groups[4].Value;
			TimeSpan timeSpan = ((value2.StartsWith("с") || value2.StartsWith("s")) ? TimeSpan.FromSeconds(value) : ((value2.StartsWith("ч") || value2.StartsWith("h")) ? TimeSpan.FromHours(value) : TimeSpan.FromMinutes(value)));
			if (timeSpan > TimeSpan.Zero)
			{
				list.Add(TimerRow(timeSpan));
			}
		}
		else if (Regex.IsMatch(low, "^(поставь\\s+|заведи\\s+|запусти\\s+)?(таймер|будильник|разбуди|засеки)"))
		{
			var (text3, timeSpan2) = VoiceCommands.ParseTimer(VoiceCommands.Normalize(Regex.Replace(low, "(таймер|будильник)\\s+(?=\\d|час|пол|мин)", "$1 на ")), alarmRinging: false, timerActive: false);
			if (text3 == "start" && timeSpan2.HasValue)
			{
				TimeSpan valueOrDefault2 = timeSpan2.GetValueOrDefault();
				list.Add(TimerRow(valueOrDefault2));
			}
			else if (text3 == "alarm" && timeSpan2.HasValue)
			{
				TimeSpan valueOrDefault3 = timeSpan2.GetValueOrDefault();
				DateTime at = DateTime.Now + valueOrDefault3;
				bool num2 = Regex.IsMatch(low, "послезавтра|кажд|по будням|выходн|числ|понедельн|вторник|сред[ауы]|четверг|пятниц|суббот|воскрес") || (low.Contains("завтра") && at.Date == DateTime.Today);
				string name = string.Format(Loc.T("Будильник на {0}"), at.ToString("HH:mm"));
				if (!num2)
				{
					list.Add(new LauncherItem
					{
						Title = name,
						Hint = Loc.T("таймер"),
						Raw = true,
						Glyph = "\ue916",
						Run = delegate
						{
							Hub.Timer.Start(at - DateTime.Now);
							Hub.Island.Collapse();
							Hub.Island.ShowActivity("\ue916", "#FF9F0A", name, null, null, 3.2, force: true);
						}
					});
				}
			}
		}
		Match match2 = Regex.Match(q, "^(напомни(ть|те)?|напоминание|событие|встреча)\\s+(.+)$", RegexOptions.IgnoreCase);
		if (match2.Success)
		{
			CalEvent ev = CalendarService.Parse(match2.Groups[3].Value, DateTime.Today);
			string when = ev.WhenText;
			list.Add(new LauncherItem
			{
				Title = string.Format(Loc.T("Напомнить: {0} — {1}"), ev.Title, when),
				Hint = Loc.T((ev.Note != null) ? "напомню один раз" : "календарь"),
				Raw = true,
				Glyph = "\ue787",
				Run = delegate
				{
					Hub.Calendar.Add(ev);
					Hub.Island.Collapse();
					Hub.Island.ShowActivity("\ue787", "#FF453A", "Напоминание добавлено", ev.Note ?? Loc.Raw(ev.Title + " · " + when), delegate
					{
						Hub.Island.Expand(Hub.Island.CalendarP);
					});
				}
			});
		}
		Match match3 = Regex.Match(q, "^(заметка|note)\\s+(.+)$", RegexOptions.IgnoreCase);
		if (match3.Success)
		{
			string text2 = match3.Groups[2].Value;
			list.Add(new LauncherItem
			{
				Title = string.Format(Loc.T("Сохранить заметку: {0}"), text2),
				Hint = Loc.T("заметка"),
				Raw = true,
				Glyph = "\ue70b",
				Run = delegate
				{
					Hub.Notes.Add(text2);
					Hub.Island.Collapse();
					Hub.Island.ShowActivity("\ue70b", "#FFD60A", "Заметка сохранена", text2);
				}
			});
		}
		if (low.Length >= 2)
		{
			Act(new string[3] { "скрин", "screenshot", "снимок" }, "Скриншот области", "\ue7a8", delegate
			{
				After(Hub.Screen.SnipArea, 150);
			});
			Act(new string[2] { "весь экран", "скрин всего" }, "Скриншот всего экрана", "\ue740", delegate
			{
				After(Hub.Screen.FullScreen, 450);
			});
			Act(new string[3] { "текст с экрана", "ocr", "распознать" }, "Текст с экрана", "\ue8d2", delegate
			{
				After(Hub.Screen.TextFromScreen, 300);
			});
			Act(new string[3] { "qr", "кьюар", "на телефон" }, "QR на телефон (из буфера)", "\ued14", delegate
			{
				Hub.Screen.QrToPhone();
			});
			Act(new string[3] { "пипетка", "цвет", "color" }, "Пипетка — цвет с экрана", "\ue790", delegate
			{
				After(Hub.Screen.PickColor, 250);
			});
			Act(new string[2] { "запись", "record" }, "Запись экрана", "\ue714", delegate
			{
				After(Hub.Recorder.Toggle, 300);
			});
			Act(new string[4] { "субтитры", "subtitles", "перевод речи", "перевод видео" }, LiveSubs.Running ? "Выключить субтитры" : "Живые субтитры с переводом", "\ued1e", delegate
			{
				After(LiveSubs.Toggle, 100);
			});
			Act(new string[2] { "погода", "weather" }, "Открыть погоду", "\ue706", delegate
			{
				Hub.Island.Expand(Hub.Island.WeatherP);
			});
			Act(new string[2] { "буфер", "clipboard" }, "Открыть буфер обмена", "\ue77f", delegate
			{
				Hub.Island.Expand(Hub.Island.ClipP);
			});
			Act(new string[12]
			{
				"ии", "ai", "нейросеть", "чат", "deepseek", "дипсик", "qwen", "квен", "gemini", "джемини",
				"chatgpt", "гпт"
			}, "Открыть нейросеть", "\ue99a", delegate
			{
				Hub.Island.Expand(Hub.Island.AiP);
			});
			Act(new string[2] { "заметки", "notes" }, "Открыть заметки", "\ue70b", delegate
			{
				Hub.Island.Expand(Hub.Island.NotesP);
			});
			Act(new string[2] { "настройки", "settings" }, "Настройки Visual Winda", "\ue713", delegate
			{
				Hub.Island.OpenSettings(null);
			});
			Act(new string[3] { "режим ожидания", "заставка", "standby" }, "Режим ожидания", "\ue708", delegate
			{
				Hub.Island.Collapse();
				Hub.Idle.Show();
			});
			Act(new string[4] { "не спать", "кофе", "не засыпать", "awake" }, KeepAwake.On ? "Выключить «Не спать»" : "Не спать: компьютер не уснёт", "\ue706", delegate
			{
				Hub.Island.Collapse();
				KeepAwake.Toggle();
			});
			Act(new string[4] { "итоги", "итоги недели", "неделя", "статистика" }, "Итоги недели картинкой", "\ue9d2", delegate
			{
				Hub.Island.Collapse();
				WeekCardWindow.ShowCard();
			});
			Act(new string[3] { "игра", "звездопад", "поиграть" }, "Мини-игра «Звездопад»", "\ue7fc", delegate
			{
				Hub.Island.OpenGame();
			});
			Act(new string[3] { "голос", "микрофон", "скажи" }, "Голосовая команда", "\ue720", delegate
			{
				Hub.Island.Collapse();
				Hub.Voice.Begin(holdKey: false);
			});
			Act(new string[3] { "на телефон", "телефон", "передать" }, "На телефон (файл или ссылка из буфера)", "\ue8ea", delegate
			{
				Hub.Screen.QrToPhone();
			});
			Act(new string[4] { "с телефона", "фото с телефона", "прислать с телефона", "получить" }, "Прислать с телефона на компьютер", "\ue8ea", delegate
			{
				Hub.Island.ReceiveFromPhone();
			});
			Act(new string[4] { "таймер", "timer", "секундомер", "stopwatch" }, "Таймер и секундомер", "\ue916", delegate
			{
				Hub.Island.Expand(Hub.Island.TimerP);
			});
			if ("секундомер".StartsWith(low) || low.StartsWith("секундомер"))
			{
				list.Insert(0, new LauncherItem
				{
					Title = "Запустить секундомер",
					Hint = "секундомер",
					Glyph = "\ue916",
					Run = delegate
					{
						if (!Hub.Stopwatch.Running)
						{
							Hub.Stopwatch.Toggle();
						}
						Hub.Island.Collapse();
					}
				});
			}
			Act(new string[2] { "календарь", "calendar" }, "Открыть календарь", "\ue787", delegate
			{
				Hub.Island.Expand(Hub.Island.CalendarP);
			});
			Act(new string[8] { "система", "пункт управления", "wifi", "вайфай", "bluetooth", "блютуз", "vpn", "впн" }, "Пункт управления", "\ue713", delegate
			{
				Hub.Island.Expand(Hub.Island.ControlP);
			});
			Act(new string[4] { "выключить", "перезагрузить", "сон", "заблокировать" }, "Выключение и сон", "\ue7e8", delegate
			{
				Hub.Island.Expand(Hub.Island.ControlP);
			});
		}
		foreach (AppEntry item in Hub.Apps.Search(q).Take(6))
		{
			AppEntry app = item;
			list.Add(new LauncherItem
			{
				Title = item.Name,
				Hint = Loc.T("приложение"),
				Raw = true,
				Image = item.Icon,
				Glyph = ((item.Icon == null) ? "\ue71d" : ""),
				Run = delegate
				{
					Hub.Island.Collapse();
					AppIndex.Launch(app.Path);
				}
			});
		}
		foreach (FileIndex.Entry item2 in FileIndex.Search(q))
		{
			FileIndex.Entry file = item2;
			list.Add(new LauncherItem
			{
				Title = item2.Name,
				Hint = Loc.T("файл") + " · " + item2.Folder,
				Raw = true,
				Image = IconCache.ForFile(item2.Path),
				Glyph = "\ue8a5",
				Run = delegate
				{
					Hub.Island.Collapse();
					ScreenTools.Open(file.Path);
				}
			});
		}
		Match match4 = Regex.Match(q, "^(перевод|перевести|переведи|translate)\\s+(.+)$", RegexOptions.IgnoreCase);
		if (match4.Success)
		{
			string text = match4.Groups[2].Value;
			list.Insert(0, new LauncherItem
			{
				Title = string.Format(Loc.T("Перевести «{0}»"), text),
				Hint = Loc.T("перевод"),
				Raw = true,
				Glyph = "\uf2b7",
				Run = delegate
				{
					Hub.Island.OcrP.SetText(text);
					Hub.Island.Expand(Hub.Island.OcrP);
					Hub.Island.OcrP.ShowTranslation();
				}
			});
		}
		if (Regex.IsMatch(q, "^(https?://)?[\\w\\-]+(\\.[\\w\\-]+)+(:\\d+)?(/\\S*)?$"))
		{
			string url = (q.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? q : ("https://" + q));
			list.Add(new LauncherItem
			{
				Title = string.Format(Loc.T("Открыть {0}"), q),
				Hint = Loc.T("сайт"),
				Raw = true,
				Glyph = "\ue774",
				Run = delegate
				{
					Hub.Island.Collapse();
					ScreenTools.Open(url);
				}
			});
		}
		list.Add(new LauncherItem
		{
			Title = string.Format(Loc.T("Искать «{0}» в интернете"), q),
			Hint = "Google",
			Raw = true,
			Glyph = "\ue721",
			Run = delegate
			{
				Hub.Island.Collapse();
				ScreenTools.Open("https://www.google.com/search?q=" + Uri.EscapeDataString(q));
			}
		});
		Set(list);
		void Act(string[] keys, string title, string glyph, Action run)
		{
			if (keys.Any((string k) => k.StartsWith(low) || low.StartsWith(k)))
			{
				list.Add(new LauncherItem
				{
					Title = title,
					Hint = "действие",
					Glyph = glyph,
					Run = run
				});
			}
		}
		static LauncherItem TimerRow(TimeSpan span)
		{
			return new LauncherItem
			{
				Title = string.Format(Loc.T("Запустить таймер на {0}"), Fmt.Time(span)),
				Hint = Loc.T("таймер"),
				Raw = true,
				Glyph = "\ue916",
				Run = delegate
				{
					Hub.Timer.Start(span);
					Hub.Island.Collapse();
				}
			};
		}
	}

	private void Set(List<LauncherItem> list)
	{
		foreach (LauncherItem item in list)
		{
			if (!item.Raw)
			{
				item.Title = Loc.T(item.Title);
				item.Hint = Loc.T(item.Hint);
			}
		}
		_items = list;
		Results.ItemsSource = list;
		if (list.Count > 0)
		{
			Results.SelectedIndex = 0;
		}
		Hub.Island?.RefreshSize();
	}

	private void Input_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		switch (e.Key)
		{
		case Key.Down:
			if (_items.Count > 0)
			{
				Results.SelectedIndex = (Results.SelectedIndex + 1) % _items.Count;
				Results.ScrollIntoView(Results.SelectedItem);
			}
			e.Handled = true;
			break;
		case Key.Up:
			if (_items.Count > 0)
			{
				Results.SelectedIndex = (Results.SelectedIndex - 1 + _items.Count) % _items.Count;
				Results.ScrollIntoView(Results.SelectedItem);
			}
			e.Handled = true;
			break;
		case Key.Return:
			(Results.SelectedItem as LauncherItem)?.Run?.Invoke();
			e.Handled = true;
			break;
		case Key.Escape:
			Hub.Island.Collapse();
			e.Handled = true;
			break;
		}
	}

	private void Item_Click(object sender, MouseButtonEventArgs e)
	{
		if ((sender as FrameworkElement)?.DataContext is LauncherItem launcherItem)
		{
			launcherItem.Run?.Invoke();
		}
	}
}
