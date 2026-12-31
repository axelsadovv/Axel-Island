using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace VisualWinda;

public sealed class WakeEngine : IDisposable
{
	private enum State
	{
		Sleep,
		Command
	}

	private static class Api
	{
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate IntPtr PS(byte[] p);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate IntPtr PPF(IntPtr m, float r, byte[] g);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate void VP(IntPtr p);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate void VPI(IntPtr p, int v);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate void VI(int v);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate int IPS(IntPtr p, short[] d, int n);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate IntPtr PP(IntPtr p);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate IntPtr PPR(IntPtr m, float r);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate int IPB(IntPtr m, byte[] w);

		private static IPB _find;

		private static PPR _recNewFree;

		private static PS _modelNew;

		private static PPF _recNew;

		private static VP _modelFree;

		private static VP _recFree;

		private static VP _reset;

		private static VPI _words;

		private static IPS _accept;

		private static PP _result;

		private static PP _partial;

		private static PP _final;

		private static bool _ok;

		private static readonly object Lk = new object();

		public static void Load(string dir)
		{
			lock (Lk)
			{
				if (_ok)
				{
					return;
				}
				IntPtr lib = IntPtr.Zero;
				(string, string)[] libFiles = LibFiles;
				for (int i = 0; i < libFiles.Length; i++)
				{
					(string, string) tuple = libFiles[i];
					string item = tuple.Item1;
					string item2 = tuple.Item2;
					string text = Path.Combine(dir, item);
					using FileStream source = new FileStream(text, FileMode.Open, FileAccess.Read, FileShare.Read);
					if (Convert.ToHexString(SHA256.HashData(source)).ToLowerInvariant() != item2)
					{
						throw new IOException("файл не тот: " + item);
					}
					lib = NativeLibrary.Load(text);
				}
				_modelNew = F<PS>("vosk_model_new");
				_modelFree = F<VP>("vosk_model_free");
				_recNew = F<PPF>("vosk_recognizer_new_grm");
				_recNewFree = F<PPR>("vosk_recognizer_new");
				_recFree = F<VP>("vosk_recognizer_free");
				_reset = F<VP>("vosk_recognizer_reset");
				_words = F<VPI>("vosk_recognizer_set_words");
				_accept = F<IPS>("vosk_recognizer_accept_waveform_s");
				_result = F<PP>("vosk_recognizer_result");
				_partial = F<PP>("vosk_recognizer_partial_result");
				_final = F<PP>("vosk_recognizer_final_result");
				_find = F<IPB>("vosk_model_find_word");
				F<VI>("vosk_set_log_level")(-1);
				_ok = true;
				T F<T>(string n) where T : Delegate
				{
					return Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(lib, n));
				}
			}
		}

		public static IntPtr ModelNew(byte[] p)
		{
			return _modelNew(p);
		}

		public static bool Knows(IntPtr m, string w)
		{
			return _find(m, Encoding.UTF8.GetBytes(w + "\0")) >= 0;
		}

		public static void ModelFree(IntPtr p)
		{
			_modelFree(p);
		}

		public static IntPtr RecNew(IntPtr m, float r, byte[] g)
		{
			return _recNew(m, r, g);
		}

		public static IntPtr RecNewFree(IntPtr m, float r)
		{
			return _recNewFree(m, r);
		}

		public static void RecFree(IntPtr p)
		{
			_recFree(p);
		}

		public static void Reset(IntPtr p)
		{
			_reset(p);
		}

		public static void SetWords(IntPtr p, int v)
		{
			_words(p, v);
		}

		public static int Accept(IntPtr p, short[] d, int n)
		{
			return _accept(p, d, n);
		}

		public static IntPtr Result(IntPtr p)
		{
			return _result(p);
		}

		public static IntPtr Partial(IntPtr p)
		{
			return _partial(p);
		}

		public static IntPtr Final(IntPtr p)
		{
			return _final(p);
		}

		public static string Text(IntPtr p)
		{
			return Marshal.PtrToStringUTF8(p) ?? "{}";
		}
	}


	public const int Rate = 16000;

	public static readonly (string Id, string Title, string Main, bool Ey)[] Names = new(string, string, string, bool)[2]
	{
		("vinda", "Винда", "винда", false),
		("ey-vinda", "Эй, Винда", "винда", true)
	};

	private static readonly string[] Decoys = "виндовс винду винды виндой видно вика линда остров острова идите джинсы жарить есть да и вы ты он это на в не что как так там у меня".Split(' ');

	private static readonly Dictionary<string, string> Phrases = MakePhrases();

	private static readonly string[] Numbers = MakeNumbers();

	private static readonly string[] TimerWords = "поставь таймер|сделай таймер|запусти таймер|заведи таймер|включи таймер|таймер|засеки".Split('|');

	private static readonly string[] Tens = "десять двадцать тридцать сорок пятьдесят шестьдесят семьдесят восемьдесят девяносто сто".Split(' ');

	private static readonly Regex TimerRe = new Regex("^(" + string.Join("|", TimerWords) + ")( на)? ((" + string.Join("|", Numbers.OrderByDescending((string n) => n.Length)) + ") (минуту|минуты|минут|секунд|часа|часов)|минуту|полчаса|час|полтора часа|два часа)$");

	private static readonly Regex BrightRe = new Regex("^яркость (" + string.Join("|", Tens) + ")$");

	private static readonly Regex VolumeRe = new Regex("^(поставь )?громкость (на )?(" + string.Join("|", Tens) + ")( процентов)?$");

	private readonly HashSet<string> _mine = new HashSet<string>();

	private State _state;

	private readonly string _main;

	private readonly bool _ey;

	private IntPtr _model;

	private IntPtr _wake;

	private IntPtr _wakeRaw;

	private IntPtr _cmd;

	private IntPtr _free;

	private readonly string[] _wakeWords;

	public static int RenewSec = 1800;

	private long _pos;

	private long _wakeFed;

	private long _seenAt = -1L;

	private long _cmdStart;

	private long _lastLoud;

	private bool _spoke;

	private readonly short[] _ring = new short[128000];

	private readonly List<short> _said = new List<short>();

	private double _noise = 60.0;

	private const double HoldSec = 0.45;

	private const double MainConf = 0.5;

	private const double EyConf = 0.5;

	private const double FirstPause = 0.35;

	private static double SureName = 0.9;

	private const double RealWord = 0.7;

	private long _seenRaw = -1L;

	private double _lastRaw = -10.0;

	private double _lastWordEnd = -10.0;

	private const double SilentSec = 5.0;

	private const double AfterSec = 1.4;

	private const double MaxSec = 10.0;

	private bool _part;

	private const double GoodPeak = 6000.0;

	private const double MaxGain = 30.0;

	private const double PeakHalf = 3.0;

	private double _peak = 6000.0;

	private static readonly HashSet<string> NotName = new HashSet<string>("надо видишь видно вижу видел смотри слушай идите иди ты вы она они один".Split(' '));

	private long _freeFed;

	private long _nameEnd;

	private long _cmdFrom;

	private int _loud;

	private static readonly Regex OpenRe = new Regex("^((открой|запусти|включи) |выключи комп)");

	private static readonly Regex Verb = new Regex("^(откр|запус|включ|выключ)");

	private static readonly HashSet<string> Filler = new HashSet<string>("пожалуйста мне нам мой мою моё мои быстро быстренько ещё там папку программу приложение сайт".Split(' '));

	private static readonly Regex AskRe = new Regex("^(?:эй )?винд\\w* (?:(?:а|ну|пожалуйста|давай|мне) )*(?:откр[оы]|запус|включ|выключ|отключ|постав|сделай|покаж|найд|поищ|загугл|напомн|запиш|запомн|закрой|сверни|зайди|перейди|добав|убери|отмени|останови|перезагруз|разбуд|завед|создай|сколько|как\\w+ погод|что такое)");

	private static readonly Dictionary<string, string> _canon = (from x in Phrases
		group x by x.Key.Replace('ё', 'е')).ToDictionary((IGrouping<string, KeyValuePair<string, string>> g) => g.Key, (IGrouping<string, KeyValuePair<string, string>> g) => g.First().Value);

	public static readonly (string Name, string Sha)[] LibFiles = new(string, string)[4]
	{
		("libwinpthread-1.dll", "92caeb8a4ea281c674003462a233f3b445b685b0a6f93eb11254feda2dda9cde"),
		("libgcc_s_seh-1.dll", "201bf8a54ebb490f93ea4beb20740a483bf67036b90b5720f32d0c746a72d1e9"),
		("libstdc++-6.dll", "a1d96a848a567d7657e152cfe92e2fd62da412968cc11ec8bdb04bf20ebc5747"),
		("libvosk.dll", "9331c2f6a32cf77141af27c9750e79532718f51bbc2e3cea3c60f14ca4251e4e")
	};

	public bool Playing { get; set; }

	public bool Commanding => _state == State.Command;

	public double Gain { get; private set; } = 1.0;


	public event Action Woke;

	public event Action<string> Skipped;

	public event Action Speaking;

	public event Action<string, short[]> Done;

	private static Dictionary<string, string> MakePhrases()
	{
		Dictionary<string, string> d = new Dictionary<string, string>();
		A("включи музыку", "включи музыку|включай музыку|поставь музыку|запусти музыку|включи песню|играй");
		A("продолжи", "продолжи|продолжи музыку|продолжай");
		A("выключи музыку", "выключи музыку|останови музыку|отключи музыку|выруби музыку|убери музыку");
		A("пауза", "пауза|поставь на паузу|поставь паузу|поставь музыку на паузу|на паузу");
		A("стоп", "стоп|останови");
		A("следующая песня", "следующая песня|следующий трек|следующую песню|следующая|включи следующую|включи следующую песню|включи следующий трек|переключи|переключи песню|переключи трек|переключи музыку|другую песню|включи другую песню|дальше");
		A("предыдущая песня", "предыдущая песня|предыдущий трек|предыдущую песню|включи предыдущую|включи предыдущую песню|верни песню");
		A("тише", "тише|потише|сделай тише|сделай потише|сделай музыку тише|сделай музыку потише|сделай потише музыку|сделай звук тише|сделай звук потише|музыку тише|музыку потише|звук тише|убавь звук|убавь громкость|убавь музыку");
		A("громче", "громче|погромче|сделай громче|сделай погромче|сделай музыку громче|сделай музыку погромче|сделай погромче музыку|сделай звук громче|сделай звук погромче|музыку громче|музыку погромче|звук громче|прибавь звук|прибавь громкость|прибавь музыку");
		A("выключи звук", "выключи звук|отключи звук|без звука");
		A("сделай скриншот", "сделай скриншот|скриншот|сделай скрин|сделай снимок экрана|снимок экрана");
		A("начни запись", "начни запись|начни запись экрана|запиши экран");
		A("останови запись", "останови запись|закончи запись");
		A("который час", "который час|сколько времени|сколько время|какое время|скажи время");
		A("погода", "погода|какая погода|покажи погоду|какая сегодня погода|какая погода сегодня|что с погодой");
		A("выключи таймер", "выключи таймер|останови таймер|отмени таймер|убери таймер|отключи таймер|сбрось таймер");
		A("сколько осталось", "сколько осталось|сколько осталось времени|сколько ещё осталось");
		A("включи звук", "включи звук|верни звук");
		A("громкость на максимум", "громкость на максимум|звук на максимум");
		A("что играет", "что играет|что за песня|какая это песня|что сейчас играет");
		A("включи радио", "включи радио|радио");
		A("выключи радио", "выключи радио|останови радио");
		A("следующая станция", "следующая станция|другая станция");
		A("сначала", "сначала|включи сначала|песню сначала");
		A("перемотай вперед", "перемотай вперёд|перемотай");
		A("перемотай назад", "перемотай назад");
		A("ярче", "ярче|сделай ярче|сделай экран ярче|прибавь яркость|добавь яркость");
		A("темнее", "темнее|сделай темнее|сделай экран темнее|убавь яркость|уменьши яркость");
		A("яркость на максимум", "яркость на максимум");
		A("выключи экран", "выключи экран|погаси экран|выключи монитор");
		A("сверни все окна", "сверни все окна|сверни всё|сверни окна|покажи рабочий стол");
		A("смени обои", "смени обои|поменяй обои|следующие обои");
		A("спрячь ярлыки", "спрячь ярлыки|убери ярлыки|убери значки");
		A("покажи ярлыки", "покажи ярлыки|верни ярлыки|верни значки");
		A("заблокируй компьютер", "заблокируй компьютер|заблокируй экран");
		A("выключи компьютер", "выключи компьютер|выключи комп");
		A("отмени выключение", "отмени выключение|не выключай компьютер|не выключай");
		string[] array = "десять минут|пятнадцать минут|двадцать минут|тридцать минут|сорок минут|полчаса|час|полтора часа|два часа|три часа".Split('|');
		foreach (string text in array)
		{
			d["выключи компьютер через " + text] = "выключи компьютер через " + text;
		}
		A("включи темную тему", "включи тёмную тему|тёмная тема");
		A("включи светлую тему", "включи светлую тему|светлая тема");
		array = "зелёный|красный|синий|голубой|фиолетовый|розовый|оранжевый|жёлтый|белый|чёрный|серый|бордовый|бирюзовый|коричневый".Split('|');
		foreach (string text2 in array)
		{
			string[] array2 = "измени цвет острова на |поменяй цвет острова на |смени цвет острова на |измени цвет на |поменяй цвет на |сделай остров |цвет острова ".Split('|');
			foreach (string text3 in array2)
			{
				if (text3 != "сделай остров " || text2 != "бордовый")
				{
					d[text3 + ((text3 == "сделай остров ") ? Instr(text2) : text2)] = "измени цвет острова на " + text2;
				}
			}
		}
		A("верни обычный цвет", "верни обычный цвет|верни цвет острова|верни цвет");
		A("включи снег", "включи снег|верни снег");
		A("выключи снег", "выключи снег|убери снег");
		A("включи гирлянду", "включи гирлянду");
		A("выключи гирлянду", "выключи гирлянду|убери гирлянду");
		A("запусти салют", "запусти салют|салют|включи салют");
		A("спрячь остров", "спрячь остров|убери остров|спрячься");
		A("покажи остров", "покажи остров|верни остров|покажись|вернись");
		A("закройся", "закрой остров|сверни остров");
		A("не беспокоить", "не беспокоить|включи не беспокоить|не беспокой меня");
		A("выключи не беспокоить", "выключи не беспокоить|включи уведомления");
		A("не засыпай", "не засыпай");
		A("скриншот области", "скриншот области|сделай скриншот области");
		A("скопируй текст с экрана", "скопируй текст с экрана|текст с экрана");
		A("включи субтитры", "включи субтитры");
		A("выключи субтитры", "выключи субтитры|убери субтитры");
		A("какое сегодня число", "какое сегодня число|какое число|какой сегодня день|какой сегодня день недели");
		A("сколько дней до нового года", "сколько дней до нового года|сколько до нового года");
		A("сколько заряда", "сколько заряда|сколько зарядки|заряд батареи");
		A("какие планы на сегодня", "какие планы на сегодня|какие дела на сегодня|какие у меня планы на сегодня");
		A("какие планы на завтра", "какие планы на завтра|какие дела на завтра");
		A("подбрось монетку", "подбрось монетку|кинь монетку|орёл или решка");
		A("кинь кубик", "кинь кубик|брось кубик");
		A("запусти секундомер", "запусти секундомер|включи секундомер|секундомер");
		A("останови секундомер", "останови секундомер|выключи секундомер");
		A("включи вайфай", "включи вай фай");
		A("включи блютуз", "включи блютуз");
		A("выключи блютуз", "выключи блютуз");
		A("что ты умеешь", "что ты умеешь|что ты можешь|покажи команды|помощь");
		A("привет", "привет");
		A("спасибо", "спасибо");
		A("ты меня слышишь", "ты меня слышишь|ты здесь|ты тут|слышишь меня");
		A("ничего", "ничего|не надо|отбой|забудь");
		array = "заметки|буфер обмена|календарь|виджеты|нейросеть|управление|плеер".Split('|');
		foreach (string text4 in array)
		{
			d["открой " + text4] = "открой " + text4;
		}
		array = "телеграм|стим|браузер|хром|проводник|настройки|калькулятор|ютуб|блокнот|загрузки|почту|карты|корзину|диспетчер задач".Split('|');
		foreach (string text5 in array)
		{
			d["открой " + text5] = "открой " + text5;
			d["запусти " + text5] = "открой " + text5;
		}
		V("тише", "убавь|уменьши|снизь", "громкость|звук|музыку", "тише|потише|поменьше|ниже");
		V("громче", "прибавь|добавь|увеличь|подними", "громкость|звук|музыку", "громче|погромче|побольше|выше");
		V("темнее", "убавь|уменьши|снизь", "яркость|экран", "темнее|потемнее");
		V("ярче", "прибавь|добавь|увеличь", "яркость|экран", "ярче|поярче");
		return d;
		void A(string cmd, string said)
		{
			string[] array6 = said.Split('|');
			foreach (string text11 in array6)
			{
				d[text11.Trim()] = cmd;
			}
		}
		void V(string cmd, string verbs, string nouns, string how)
		{
			string[] array3 = how.Split('|');
			foreach (string text6 in array3)
			{
				string[] array4 = new string[4] { "", "чуть ", "немного ", "ещё " };
				foreach (string text7 in array4)
				{
					d.TryAdd(text7 + text6, cmd);
					d.TryAdd("сделай " + text7 + text6, cmd);
				}
				array4 = nouns.Split('|');
				foreach (string text8 in array4)
				{
					string[] array5 = new string[6]
					{
						text8 + " " + text6,
						text6 + " " + text8,
						"сделай " + text8 + " " + text6,
						"сделай " + text6 + " " + text8,
						text8 + " чуть " + text6,
						text8 + " немного " + text6
					};
					foreach (string key in array5)
					{
						d.TryAdd(key, cmd);
					}
				}
			}
			array3 = verbs.Split('|');
			foreach (string text9 in array3)
			{
				string[] array4 = nouns.Split('|');
				foreach (string text10 in array4)
				{
					d.TryAdd(text9 + " " + text10, cmd);
					d.TryAdd(text9 + " немного " + text10, cmd);
				}
			}
		}
	}

	private static string Instr(string c)
	{
		if (c == "синий")
		{
			return "синим";
		}
		string result;
		if (!c.EndsWith("ый"))
		{
			if (!c.EndsWith("ой"))
			{
				result = c;
			}
			else
			{
				string text = c;
				result = text.Substring(0, text.Length - 2) + "ым";
			}
		}
		else
		{
			string text = c;
			result = text.Substring(0, text.Length - 2) + "ым";
		}
		return result;
	}

	private static string[] MakeNumbers()
	{
		string[] array = "одну две три четыре пять шесть семь восемь девять".Split(' ');
		List<string> list = new List<string>(array);
		list.AddRange("десять одиннадцать двенадцать тринадцать четырнадцать пятнадцать шестнадцать семнадцать восемнадцать девятнадцать двадцать".Split(' '));
		string[] array2 = array;
		foreach (string text in array2)
		{
			list.Add("двадцать " + text);
		}
		list.AddRange("тридцать|тридцать пять|сорок|сорок пять|пятьдесят|шестьдесят|девяносто".Split('|'));
		return list.ToArray();
	}

	private static string Minutes(string n)
	{
		bool flag;
		switch (n.Split(' ')[^1])
		{
		case "одну":
			return "минуту";
		case "две":
		case "три":
		case "четыре":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		return flag ? "минуты" : "минут";
	}

	public static bool Knows(string t)
	{
		return Phrases.ContainsKey(t);
	}

	private static IEnumerable<string> CommandGrammar()
	{
		foreach (string phrase in Phrases.Keys)
		{
			yield return phrase;
		}
		string[] durations = Numbers.Select((string n) => n + " " + Minutes(n)).Concat("минуту|полчаса|час|полтора часа|два часа|три часа|десять секунд|двадцать секунд|тридцать секунд|сорок секунд|пять секунд".Split('|')).ToArray();
		foreach (string w in TimerWords)
		{
			foreach (string x in durations)
			{
				yield return w + " на " + x;
				if (w == "засеки" || w == "таймер")
				{
					yield return w + " " + x;
				}
			}
		}
		foreach (string w in Tens)
		{
			yield return "громкость " + w;
			yield return "яркость " + w;
			yield return "поставь громкость на " + w + " процентов";
		}
		yield return "[unk]";
	}

	private string Match(string t)
	{
		if (_mine.Contains(t))
		{
			return t;
		}
		if (Phrases.TryGetValue(t, out var value))
		{
			return value;
		}
		Match match = TimerRe.Match(t);
		if (match.Success)
		{
			return "поставь таймер на " + match.Groups[3].Value;
		}
		if (!VolumeRe.IsMatch(t) && !BrightRe.IsMatch(t))
		{
			return null;
		}
		return t.Replace(" сто", " 100");
	}

	public WakeEngine(string libDir, string modelDir, string name, IEnumerable<string> mine = null)
	{
		Api.Load(libDir);
		(string, string, string, bool) tuple = Names.FirstOrDefault(((string Id, string Title, string Main, bool Ey) n) => n.Id == name);
		if (tuple.Item3 == null)
		{
			tuple = Names[0];
		}
		_main = tuple.Item3;
		_ey = tuple.Item4;
		byte[] p = AnsiPath(modelDir) ?? throw new IOException("путь к модели: " + modelDir);
		_model = Api.ModelNew(p);
		if (_model == IntPtr.Zero)
		{
			throw new IOException("модель имени не открылась");
		}
		_wake = NewRec(_wakeWords = ((!_ey) ? new string[5]
		{
			_main,
			_main,
			_main,
			_main,
			"эй " + _main
		} : new string[1] { "эй " + _main }).Concat(Decoys).Append("[unk]").ToArray());
		foreach (string item in mine ?? Array.Empty<string>())
		{
			string text = Known(item);
			if (text != null)
			{
				_mine.Add(text);
			}
		}
		_wakeRaw = NewRec(_wakeWords);
		_cmd = NewRec(_mine.Concat(CommandGrammar()).Distinct().Prepend("эй " + _main)
			.Prepend(_main));
		_free = Api.RecNewFree(_model, 16000f);
		if (_free != IntPtr.Zero)
		{
			Api.SetWords(_free, 1);
		}
		if (_wake == IntPtr.Zero || _cmd == IntPtr.Zero)
		{
			Dispose();
			throw new IOException("распознаватель имени не создался");
		}
	}

	private string Known(string phrase)
	{
		string[] array = phrase.Split(' ');
		for (int i = 0; i < array.Length; i++)
		{
			if (Api.Knows(_model, array[i]))
			{
				continue;
			}
			string text = null;
			int num = array[i].IndexOf('е');
			while (num >= 0 && text == null)
			{
				string text2 = array[i].Substring(0, num) + "ё" + array[i].Substring(num + 1);
				if (Api.Knows(_model, text2))
				{
					text = text2;
				}
				num = array[i].IndexOf('е', num + 1);
			}
			if (text == null && array[i].Contains('ё') && Api.Knows(_model, array[i].Replace('ё', 'е')))
			{
				text = array[i].Replace('ё', 'е');
			}
			if (text == null)
			{
				return null;
			}
			array[i] = text;
		}
		return string.Join(" ", array);
	}

	private IntPtr NewRec(IEnumerable<string> phrases)
	{
		string text = JsonSerializer.Serialize(phrases, new JsonSerializerOptions
		{
			Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
		});
		IntPtr intPtr = Api.RecNew(_model, 16000f, Encoding.UTF8.GetBytes(text + "\0"));
		if (intPtr != IntPtr.Zero)
		{
			Api.SetWords(intPtr, 1);
		}
		return intPtr;
	}

	public void Feed(short[] s, int n)
	{
		if (_model != IntPtr.Zero && n > 0)
		{
			short[] raw = s;
			s = Louder(s, n);
			for (int i = 0; i < n; i++)
			{
				_ring[(int)((_pos + i) % _ring.Length)] = s[i];
			}
			_pos += n;
			if (_state == State.Sleep)
			{
				FeedSleep(s, raw, n);
			}
			else
			{
				FeedCommand(s, n);
			}
		}
	}

	private short[] Louder(short[] s, int n)
	{
		int num = 0;
		for (int i = 0; i < n; i++)
		{
			num = Math.Max(num, Math.Abs((int)s[i]));
		}
		_peak = Math.Max(num, _peak * Math.Pow(0.5, (double)n / 16000.0 / 3.0));
		Gain = Math.Clamp(6000.0 / Math.Max(1.0, _peak), 1.0, 30.0);
		if (Gain <= 1.05)
		{
			return s;
		}
		short[] array = new short[n];
		for (int j = 0; j < n; j++)
		{
			array[j] = (short)Math.Clamp((double)s[j] * Gain, -32768.0, 32767.0);
		}
		return array;
	}

	private void FeedSleep(short[] s, short[] raw, int n)
	{
		_wakeFed += n;
		Listen(_wake, s, n, ref _seenAt, ref _lastWordEnd);
		if (_state == State.Sleep && _wakeRaw != IntPtr.Zero)
		{
			Listen(_wakeRaw, raw, n, ref _seenRaw, ref _lastRaw);
		}
	}

	private void Listen(IntPtr rec, short[] s, int n, ref long seen, ref double last)
	{
		if (Api.Accept(rec, s, n) == 1)
		{
			CheckName(Api.Text(Api.Final(rec)), ref seen, ref last);
			if (_state == State.Sleep && _wakeFed > (long)RenewSec * 16000L && rec == _wake)
			{
				Renew();
			}
		}
		else if (seen < 0)
		{
			if (Api.Text(Api.Partial(rec)).Contains(_ey ? ("эй " + _main) : _main))
			{
				seen = _pos;
			}
		}
		else if ((double)(_pos - seen) >= 7200.0)
		{
			CheckName(Api.Text(Api.Final(rec)), ref seen, ref last);
		}
	}

	private void CheckName(string json, ref long seen, ref double last)
	{
		seen = -1L;
		List<(string, double, double, double)> list = Words(json);
		long num = -1L;
		double start = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i].Item1 != _main)
			{
				continue;
			}
			if (list[i].Item2 < 0.5)
			{
				this.Skipped?.Invoke($"low {list[i].Item2:0.00}");
				continue;
			}
			int num4;
			int num5;
			if (i > 0 && list[i - 1].Item1 == "эй" && list[i - 1].Item2 >= 0.5)
			{
				num4 = ((list[i].Item3 - list[i - 1].Item4 < 0.7) ? 1 : 0);
				if (num4 != 0)
				{
					num5 = i - 1;
					goto IL_0128;
				}
			}
			else
			{
				num4 = 0;
			}
			num5 = i;
			goto IL_0128;
			IL_0128:
			int index = num5;
			if (num4 == 0)
			{
				if (_ey)
				{
					continue;
				}
				int num6 = i - 1;
				while (num6 >= 0 && list[num6].Item2 < 0.7)
				{
					num6--;
				}
				if (list[i].Item3 - ((num6 >= 0) ? list[num6].Item4 : last) < 0.35)
				{
					this.Skipped?.Invoke("middle");
					continue;
				}
			}
			num = _pos - _wakeFed + (long)((list[index].Item3 - 0.1) * 16000.0);
			start = list[i].Item3;
			num2 = list[i].Item4;
			num3 = list[i].Item2;
		}
		int num7 = list.FindLastIndex(((string Word, double Conf, double Start, double End) x) => x.Conf >= 0.7);
		if (num7 >= 0)
		{
			last = list[num7].Item4;
		}
		if (num >= 0)
		{
			if (OtherWord(start, num2, Playing && num3 < SureName))
			{
				this.Skipped?.Invoke($"other word {num3:0.00}");
			}
			else
			{
				_nameEnd = _pos - _wakeFed + (long)((num2 + 0.2) * 16000.0);
				_loud = 0;
				StartCommand(Math.Clamp(num, Math.Max(0L, _pos - 64000), _pos));
			}
		}
	}

	private bool OtherWord(double start, double end, bool strict = false)
	{
		if (_free == IntPtr.Zero)
		{
			return false;
		}
		long num = _pos - _wakeFed;
		long num2 = Math.Max(Math.Max(0L, _pos - _ring.Length), num + (long)((start - 0.25) * 16000.0));
		long num3 = Math.Min(_pos, num + (long)((end + 0.45) * 16000.0));
		if (num3 - num2 < 3200)
		{
			return false;
		}
		short[] array = new short[4800 + (int)(num3 - num2) + 3200];
		for (long num4 = num2; num4 < num3; num4++)
		{
			array[4800 + (int)(num4 - num2)] = _ring[(int)(num4 % _ring.Length)];
		}
		Api.Final(_free);
		double num5 = (double)_freeFed / 16000.0;
		_freeFed += array.Length;
		Api.Accept(_free, array, array.Length);
		List<(string, double, double, double)> list = Words(Api.Text(Api.Final(_free)));
		double ns = num5 + 0.3 + ((double)num / 16000.0 + start - (double)num2 / 16000.0);
		double ne = ns + end - start;
		foreach (var item in list)
		{
			if (item.Item2 >= 0.9 && Math.Min(ne, item.Item4) - Math.Max(ns, item.Item3) >= 0.12 && (NotName.Contains(item.Item1) || (Distance(item.Item1, _main) >= 3 && !Close(item.Item1))))
			{
				return true;
			}
		}
		if (strict)
		{
			return !list.Any<(string, double, double, double)>(((string Word, double Conf, double Start, double End) x) => Math.Min(ne, x.End) - Math.Max(ns, x.Start) >= 0.1 && !NotName.Contains(x.Word) && (Close(x.Word) || Distance(x.Word, _main) <= 2));
		}
		return false;
	}

	private bool Close(string w)
	{
		if (!w.StartsWith(_main.Substring(0, 3), StringComparison.Ordinal))
		{
			string main = _main;
			return w.EndsWith(main.Substring(main.Length - 2), StringComparison.Ordinal);
		}
		return true;
	}

	private static int Distance(string a, string b)
	{
		int[] array = Enumerable.Range(0, b.Length + 1).ToArray();
		for (int i = 1; i <= a.Length; i++)
		{
			int[] array2 = new int[b.Length + 1];
			array2[0] = i;
			for (int j = 1; j <= b.Length; j++)
			{
				array2[j] = Math.Min(Math.Min(array[j], array2[j - 1]) + 1, array[j - 1] + ((a[i - 1] != b[j - 1]) ? 1 : 0));
			}
			array = array2;
		}
		return array[b.Length];
	}

	private void Renew()
	{
		IntPtr intPtr = NewRec(_wakeWords);
		if (intPtr != IntPtr.Zero)
		{
			double val = (double)_wakeFed / 16000.0 - _lastWordEnd;
			Api.RecFree(_wake);
			_wake = intPtr;
			if (_wakeRaw != IntPtr.Zero)
			{
				Api.RecFree(_wakeRaw);
				_wakeRaw = NewRec(_wakeWords);
				_seenRaw = -1L;
				_lastRaw = 0.0 - Math.Max(0.0, (double)_wakeFed / 16000.0 - _lastRaw);
			}
			_wakeFed = 0L;
			_seenAt = -1L;
			_lastWordEnd = 0.0 - Math.Max(0.0, val);
		}
	}

	private void ResetWake()
	{
		Api.Final(_wake);
		_seenAt = -1L;
		if (_wakeRaw != IntPtr.Zero)
		{
			Api.Final(_wakeRaw);
		}
		_seenRaw = -1L;
	}

	private void StartCommand(long from)
	{
		_state = State.Command;
		Api.Final(_cmd);
		_said.Clear();
		_spoke = false;
		_part = false;
		_cmdStart = _pos;
		_lastLoud = _pos;
		_cmdFrom = from;
		this.Woke?.Invoke();
		int num = (int)(_pos - from);
		if (num > 0)
		{
			short[] array = new short[num];
			for (int i = 0; i < num; i++)
			{
				array[i] = _ring[(int)((from + i) % _ring.Length)];
			}
			FeedCommand(array, num);
		}
	}

	public void Cancel()
	{
		if (_model != IntPtr.Zero)
		{
			_state = State.Sleep;
			_said.Clear();
			ResetWake();
		}
	}

	private void FeedCommand(short[] s, int n)
	{
		long num = _cmdFrom + _said.Count;
		for (int i = 0; i < n; i++)
		{
			_said.Add(s[i]);
		}
		for (int j = 0; j < n; j += 1600)
		{
			int num2 = Math.Min(1600, n - j);
			double num3 = 0.0;
			for (int k = 0; k < num2; k++)
			{
				num3 += (double)s[j + k] * (double)s[j + k];
			}
			num3 = Math.Sqrt(num3 / (double)num2);
			_noise = ((num3 < _noise) ? (_noise * 0.7 + num3 * 0.3) : (_noise * 0.995 + num3 * 0.005));
			if (num3 > Math.Max(90.0, _noise * 3.0))
			{
				_lastLoud = _pos - n + j + num2;
				if (num + j >= _nameEnd)
				{
					_loud++;
				}
			}
		}
		bool flag = Api.Accept(_cmd, s, n) == 1;
		string json = Api.Text(flag ? Api.Final(_cmd) : Api.Partial(_cmd));
		if (!_spoke && HasSpeech(json, flag ? "text" : "partial"))
		{
			_spoke = true;
			this.Speaking?.Invoke();
		}
		if (flag && _spoke && !_part)
		{
			List<(string, double, double, double)> list = Words(json);
			if (!Unfinished(list))
			{
				Decide(list);
				return;
			}
			_part = true;
		}
		double num4 = (double)(_pos - _cmdStart) / 16000.0;
		double num5 = (double)(_pos - _lastLoud) / 16000.0;
		if (_part && (num5 >= 1.4 || num4 >= 10.0))
		{
			Finish(null, _said.ToArray());
		}
		else if ((_spoke && num5 >= 1.4) || num4 >= 10.0)
		{
			Decide(Words(Api.Text(Api.Final(_cmd))));
		}
		else if (!_spoke && _loud >= 3 && num5 >= 1.8)
		{
			Finish(null, _said.ToArray());
		}
		else if (!_spoke && num4 >= 5.0)
		{
			Finish(null, null);
		}
	}

	private bool HasSpeech(string json, string key)
	{
		using JsonDocument jsonDocument = JsonDocument.Parse(json);
		JsonElement value;
		return (jsonDocument.RootElement.TryGetProperty(key, out value) ? (value.GetString() ?? "") : "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Any((string x) => x != "эй" && x != _main);
	}

	private bool Unfinished(List<(string Word, double Conf, double Start, double End)> words)
	{
		int num = words.FindLastIndex(((string Word, double Conf, double Start, double End) x) => x.Word == _main);
		List<(string, double, double, double)> list = words.Skip(num + 1).ToList();
		while (list.Count > 0 && list[0].Item1 == "[unk]" && list[0].Item4 - list[0].Item3 < 0.35)
		{
			list.RemoveAt(0);
		}
		while (list.Count > 0)
		{
			if (!(list[list.Count - 1].Item1 == "[unk]"))
			{
				break;
			}
			if (!(list[list.Count - 1].Item4 - list[list.Count - 1].Item3 < 0.35))
			{
				break;
			}
			list.RemoveAt(list.Count - 1);
		}
		if (list.Count > 0)
		{
			if (!list.Any<(string, double, double, double)>(((string Word, double Conf, double Start, double End) x) => x.Word == "[unk]"))
			{
				return Match(string.Join(" ", list.Select<(string, double, double, double), string>(((string Word, double Conf, double Start, double End) x) => x.Word))) == null;
			}
			return true;
		}
		return false;
	}

	private void Decide(List<(string Word, double Conf, double Start, double End)> w)
	{
		int num = w.FindLastIndex(((string Word, double Conf, double Start, double End) x) => x.Word == _main);
		if (num >= 0)
		{
			w.RemoveRange(0, num + 1);
		}
		while (w.Count > 0 && w[0].Word == "[unk]" && w[0].End - w[0].Start < 0.35)
		{
			w.RemoveAt(0);
		}
		while (w.Count > 0)
		{
			if (!(w[w.Count - 1].Word == "[unk]"))
			{
				break;
			}
			if (!(w[w.Count - 1].End - w[w.Count - 1].Start < 0.35))
			{
				break;
			}
			w.RemoveAt(w.Count - 1);
		}
		if (w.Count == 0)
		{
			if ((double)(_pos - _cmdStart) / 16000.0 < 5.0)
			{
				_spoke = false;
				_lastLoud = _pos;
			}
			else
			{
				Finish(null, (_loud >= 3) ? _said.ToArray() : null);
			}
			return;
		}
		string text = string.Join(" ", w.Select(((string Word, double Conf, double Start, double End) x) => x.Word));
		string text2 = ((w.All(((string Word, double Conf, double Start, double End) x) => x.Word != "[unk]") && w.Average(((string Word, double Conf, double Start, double End) x) => x.Conf) >= 0.75 && w.Min(((string Word, double Conf, double Start, double End) x) => x.Conf) >= 0.5) ? Match(text) : null);
		if (text2 != null && _mine.Contains(text2) && !Phrases.ContainsKey(text2))
		{
			if (!Sounds(text2))
			{
				this.Skipped?.Invoke("own command: other words");
				text2 = null;
			}
		}
		else if (text2 != null && OpenRe.IsMatch(text) && !Sounds(text))
		{
			this.Skipped?.Invoke("open: other name");
			text2 = null;
		}
		Finish(text2, (text2 == null) ? _said.ToArray() : null);
	}

	public bool IsAsk(short[] pcm)
	{
		if (_free == IntPtr.Zero || pcm == null)
		{
			return pcm != null;
		}
		Api.Final(_free);
		_freeFed += pcm.Length;
		Api.Accept(_free, pcm, pcm.Length);
		return AskRe.IsMatch(string.Join(" ", from x in Words(Api.Text(Api.Final(_free)))
			where x.Conf >= 0.4
			select x.Word));
	}

	public static string Canon(string t)
	{
		if (!_canon.TryGetValue(t ?? "", out var value))
		{
			return null;
		}
		return value;
	}

	private bool Sounds(string cmd)
	{
		if (_free == IntPtr.Zero)
		{
			return true;
		}
		Api.Final(_free);
		short[] array = _said.ToArray();
		_freeFed += array.Length;
		Api.Accept(_free, array, array.Length);
		List<(string Word, double Conf, double Start, double End)> list = Words(Api.Text(Api.Final(_free)));
		string[] array2 = (from x in list
			where x.Conf >= 0.4
			select x.Word).ToArray();
		if (array2.Length == 0)
		{
			return true;
		}
		if (!MyCommands.Off(cmd) && array2.Any(MyCommands.Off))
		{
			return false;
		}
		bool num = Verb.IsMatch(cmd);
		cmd = Regex.Replace(cmd, "^(включи|запусти|открой|выключи) ", "");
		string text = cmd.Replace(" ", "");
		int num2 = Math.Max(1, cmd.Length / 3);
		int num3 = Math.Max(1, text.Length / 3);
		int num4 = (num ? list.FindLastIndex(((string Word, double Conf, double Start, double End) x) => Verb.IsMatch(x.Word)) : (-1));
		if (num4 >= 0)
		{
			array2 = (from x in list.Skip(num4 + 1)
				select x.Word into x
				where !Filler.Contains(x) && (!(x == "гугл") || !(cmd == "хром"))
				select x).ToArray();
		}
		if (cmd == "вай фай" && ((ReadOnlySpan<string>)array2).Contains("фай"))
		{
			return true;
		}
		for (int i = 0; i < array2.Length && (num4 < 0 || i == 0 || array2[i - 1].Length <= 2); i++)
		{
			if (Distance(string.Join(" ", array2[i..]), cmd) <= num2 || Distance(string.Concat(array2[i..]), text) <= num3)
			{
				return true;
			}
		}
		return false;
	}

	private void Finish(string cmd, short[] pcm)
	{
		_state = State.Sleep;
		_said.Clear();
		ResetWake();
		this.Done?.Invoke(cmd, pcm);
	}

	private static List<(string Word, double Conf, double Start, double End)> Words(string json)
	{
		List<(string, double, double, double)> list = new List<(string, double, double, double)>();
		using JsonDocument jsonDocument = JsonDocument.Parse(json);
		if (jsonDocument.RootElement.TryGetProperty("result", out var value))
		{
			foreach (JsonElement item in value.EnumerateArray())
			{
				list.Add((item.GetProperty("word").GetString(), item.GetProperty("conf").GetDouble(), item.GetProperty("start").GetDouble(), item.GetProperty("end").GetDouble()));
			}
		}
		return list;
	}

	public void Dispose()
	{
		if (_wake != IntPtr.Zero)
		{
			Api.RecFree(_wake);
		}
		if (_wakeRaw != IntPtr.Zero)
		{
			Api.RecFree(_wakeRaw);
		}
		if (_cmd != IntPtr.Zero)
		{
			Api.RecFree(_cmd);
		}
		if (_free != IntPtr.Zero)
		{
			Api.RecFree(_free);
		}
		if (_model != IntPtr.Zero)
		{
			Api.ModelFree(_model);
		}
		_wake = (_wakeRaw = (_cmd = (_free = (_model = IntPtr.Zero))));
	}

	private static byte[] AnsiPath(string path)
	{
		byte[] array = Enc(path);
		if (array != null)
		{
			return array;
		}
		StringBuilder stringBuilder = new StringBuilder(600);
		if (GetShortPathNameW(path, stringBuilder, stringBuilder.Capacity) <= 0)
		{
			return null;
		}
		return Enc(stringBuilder.ToString());
		static byte[] Enc(string s)
		{
			IntPtr intPtr = Marshal.StringToHGlobalAnsi(s);
			try
			{
				if (Marshal.PtrToStringAnsi(intPtr) != s)
				{
					return null;
				}
				int i;
				for (i = 0; Marshal.ReadByte(intPtr, i) != 0; i++)
				{
				}
				byte[] array2 = new byte[i + 1];
				Marshal.Copy(intPtr, array2, 0, i);
				return array2;
			}
			finally
			{
				Marshal.FreeHGlobal(intPtr);
			}
		}
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetShortPathNameW(string l, StringBuilder s, int n);
}
