using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Media;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace VisualWinda;

public sealed class VoiceService
{
	private sealed class Load
	{
		public readonly List<IProgress<double>> To = new List<IProgress<double>>();

		public Task<bool> Work = Task.FromResult(result: false);

		public void Report(double v)
		{
			IProgress<double>[] array;
			lock (To)
			{
				array = To.ToArray();
			}
			IProgress<double>[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				array2[i].Report(v);
			}
		}
	}

	public const string ModelFile = "ggml-small-q5_1.bin";

	public const string ModelUrl = "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-small-q5_1.bin";

	public const string TurboFile = "ggml-large-v3-turbo-q5_0.bin";

	private const string TurboUrl = "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-large-v3-turbo-q5_0.bin";

	private const long TurboSize = 574041195L;

	private const string TurboSha = "394221709cd5ad1f40c46e6031ca61bce88931e6e088c188294c6d5a55ffa7e2";

	private WasapiCapture _cap;

	private WaveFileWriter _writer;

	private DateTime _start;

	private bool _holdMode;

	private bool _usedHold;

	private VoiceGate _gate = new VoiceGate();

	private readonly DispatcherTimer _watch = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(60L)
	};

	private readonly object _lk = new object();

	private double _sumSq;

	private int _cnt;

	private volatile float _rawPeak;

	private float _level;

	private bool _dictate;

	private IntPtr _target;

	private static byte[] _cue;

	private bool _debug;

	public static string LastDownloadError;

	private const long ModelSize = 190085487L;

	private const string ModelSha = "ae85e4a935d7a567bd102fe55afc16bb595bdb618e11b2fc7591bc08120411bb";

	internal const string OwnFiles = "https://github.com/ankrivtpleytop/visual-winda/releases/download/modules/";

	internal static readonly string OurServer = "https://visual-winda-bot.visualwinda.workers.dev/m/";

	private static readonly Dictionary<string, Load> _loads = new Dictionary<string, Load>();

	public static string ModelsDir => Path.Combine(Settings.Dir, "models");

	public static string ModelPath => Path.Combine(ModelsDir, "ggml-small-q5_1.bin");

	public static bool ModelReady
	{
		get
		{
			if (File.Exists(ModelPath))
			{
				return new FileInfo(ModelPath).Length > 100000000;
			}
			return false;
		}
	}

	public static string TurboPath => Path.Combine(ModelsDir, "ggml-large-v3-turbo-q5_0.bin");

	public static bool TurboReady
	{
		get
		{
			if (File.Exists(TurboPath))
			{
				return new FileInfo(TurboPath).Length == 574041195;
			}
			return false;
		}
	}

	public bool Listening { get; private set; }

	public bool Busy { get; private set; }

	public double Level => _level;

	public static Task<bool> DownloadTurbo(IProgress<double> progress)
	{
		return Download(new string[1] { "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-large-v3-turbo-q5_0.bin" }, TurboPath, 574041195L, "394221709cd5ad1f40c46e6031ca61bce88931e6e088c188294c6d5a55ffa7e2", progress);
	}

	public void Dictate()
	{
		if (Listening || Busy)
		{
			if (Listening)
			{
				Finish();
			}
			return;
		}
		_dictate = true;
		_target = Native.GetForegroundWindow();
		Begin(holdKey: true);
		if (!Listening)
		{
			_dictate = false;
		}
	}

	public VoiceService()
	{
		_watch.Tick += delegate
		{
			Watch();
		};
	}

	public static List<(string Id, string Name)> Mics()
	{
		List<(string, string)> list = new List<(string, string)>();
		try
		{
			foreach (MMDevice item in new MMDeviceEnumerator().EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
			{
				try
				{
					list.Add((item.ID, item.FriendlyName));
				}
				catch
				{
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("mics: " + ex.Message);
		}
		return list;
	}

	private static MMDevice PickMic()
	{
		MMDeviceEnumerator mMDeviceEnumerator = new MMDeviceEnumerator();
		string micId = Settings.Current.MicId;
		if (!string.IsNullOrEmpty(micId))
		{
			try
			{
				MMDevice device = mMDeviceEnumerator.GetDevice(micId);
				if (device.State == DeviceState.Active)
				{
					return device;
				}
			}
			catch
			{
			}
		}
		return mMDeviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Console);
	}

	public void Begin(bool holdKey)
	{
		if (Listening || Busy)
		{
			if (Listening)
			{
				Finish();
			}
			return;
		}
		if (!Pro.Require(_dictate ? "Диктовка" : "Голосовые команды"))
		{
			_dictate = false;
			return;
		}
		if (!ModelReady)
		{
			Hub.Island.ShowActivity("\ue720", "#FF9F0A", "Голосовые команды не установлены", "Настройки › Голос › Скачать распознавание", delegate
			{
				Hub.Island.OpenSettings("voice");
			}, 4.5, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			return;
		}
		if (!ScreenRecorder.WhisperChecked)
		{
			bool dict = _dictate;
			IntPtr to = _target;
			Task.Run((Func<string>)ScreenRecorder.WhisperFfmpeg).ContinueWith((Task<string> _) => Application.Current?.Dispatcher.BeginInvoke((Action)delegate
			{
				_dictate = dict;
				_target = to;
				Begin(holdKey);
				if (!Listening)
				{
					_dictate = false;
				}
			}));
			return;
		}
		if (ScreenRecorder.WhisperFfmpeg() == null)
		{
			Hub.Island.ShowActivity("\ue896", "#FF9F0A", Loc.T("Готовлю голосовые команды…"), Loc.T("Первый раз скачиваю нужный модуль"), null, 600.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			PrepareModule();
			return;
		}
		try
		{
			Directory.CreateDirectory(ModelsDir);
			_cap = new WasapiCapture(PickMic());
			string filename = Path.Combine(ModelsDir, "cmd.wav");
			_writer = new WaveFileWriter(filename, _cap.WaveFormat);
			WaveFormat wf = _cap.WaveFormat;
			_sumSq = 0.0;
			_cnt = 0;
			_rawPeak = 0f;
			_cap.DataAvailable += delegate(object? s, WaveInEventArgs e)
			{
				try
				{
					_writer?.Write(e.Buffer, 0, e.BytesRecorded);
					bool flag = wf.Encoding == WaveFormatEncoding.IeeeFloat || (wf.Encoding == WaveFormatEncoding.Extensible && wf.BitsPerSample == 32);
					int num = wf.BitsPerSample / 8;
					int num2 = num * wf.Channels;
					double num3 = 0.0;
					int num4 = 0;
					float num5 = 0f;
					for (int i = 0; i + num2 <= e.BytesRecorded; i += num2)
					{
						double num6 = 0.0;
						for (int j = 0; j < wf.Channels; j++)
						{
							int startIndex = i + j * num;
							double value = (flag ? ((double)BitConverter.ToSingle(e.Buffer, startIndex)) : ((num == 2) ? ((double)BitConverter.ToInt16(e.Buffer, startIndex) / 32768.0) : ((double)BitConverter.ToInt32(e.Buffer, startIndex) / 2147483648.0)));
							if (Math.Abs(value) > num6)
							{
								num6 = Math.Abs(value);
							}
						}
						num3 += num6 * num6;
						num4++;
						if (num6 > (double)num5)
						{
							num5 = (float)num6;
						}
					}
					lock (_lk)
					{
						_sumSq += num3;
						_cnt += num4;
					}
					if (num5 > _rawPeak)
					{
						_rawPeak = num5;
					}
				}
				catch
				{
				}
			};
			_cap.StartRecording();
			Listening = true;
			_holdMode = holdKey;
			_usedHold = false;
			_gate = new VoiceGate();
			_start = DateTime.Now;
			_watch.Start();
			PlayCue();
			Hub.Island.VoiceListening(on: true);
		}
		catch (Exception ex)
		{
			Log.Write("voice rec: " + ex.Message);
			Cleanup();
			Hub.Island.ShowActivity("\ue720", "#FF453A", "Микрофон недоступен", ex.Message, null, 4.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
		}
	}

	internal static void PlayCue()
	{
		try
		{
			if (_cue == null)
			{
				int num = 6615;
				MemoryStream memoryStream = new MemoryStream();
				BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
				binaryWriter.Write("RIFF"u8.ToArray());
				binaryWriter.Write(36 + num * 2);
				binaryWriter.Write("WAVE"u8.ToArray());
				binaryWriter.Write("fmt "u8.ToArray());
				binaryWriter.Write(16);
				binaryWriter.Write((short)1);
				binaryWriter.Write((short)1);
				binaryWriter.Write(44100);
				binaryWriter.Write(88200);
				binaryWriter.Write((short)2);
				binaryWriter.Write((short)16);
				binaryWriter.Write("data"u8.ToArray());
				binaryWriter.Write(num * 2);
				for (int i = 0; i < num; i++)
				{
					double num2 = (double)i / 44100.0;
					double num3 = ((i < num / 2) ? 880.0 : 1318.5);
					double num4 = Math.Min(1.0, (double)i / 220.5) * Math.Exp((0.0 - num2) * 18.0);
					binaryWriter.Write((short)(Math.Sin(Math.PI * 2.0 * num3 * num2) * num4 * 9000.0));
				}
				_cue = memoryStream.ToArray();
			}
			new SoundPlayer(new MemoryStream(_cue)).Play();
		}
		catch
		{
		}
	}

	private void Watch()
	{
		if (!Listening)
		{
			return;
		}
		double totalMilliseconds = (DateTime.Now - _start).TotalMilliseconds;
		double num;
		lock (_lk)
		{
			num = ((_cnt > 0) ? Math.Sqrt(_sumSq / (double)_cnt) : 0.0);
			_sumSq = 0.0;
			_cnt = 0;
		}
		_level = (float)num;
		_gate.Feed(num, totalMilliseconds);
		Hub.Island.VoiceLevel(Math.Clamp(num / Math.Max(_gate.Threshold * 6.0, 0.012), 0.0, 1.0));
		int num2 = Hotkeys.MainVk(_dictate ? "dictate" : "voice");
		bool flag = ((uint)Native.GetAsyncKeyState((num2 == 0) ? 32 : num2) & 0x8000u) != 0 || (_dictate && DictateHold.Held());
		if (_holdMode)
		{
			if (!flag && totalMilliseconds < 400.0)
			{
				_holdMode = false;
			}
			else if (!flag)
			{
				_usedHold = true;
				Finish();
				return;
			}
		}
		else if (_gate.Heard && totalMilliseconds - _gate.LastVoiceMs > (double)(_dictate ? 2200 : 1400))
		{
			Finish();
			return;
		}
		if (totalMilliseconds > (double)(_dictate ? 60000 : 15000) || (!_holdMode && !_gate.Heard && totalMilliseconds > 7000.0))
		{
			Finish();
		}
	}

	private void Cleanup()
	{
		_watch.Stop();
		try
		{
			_cap?.StopRecording();
		}
		catch
		{
		}
		try
		{
			_cap?.Dispose();
		}
		catch
		{
		}
		try
		{
			_writer?.Dispose();
		}
		catch
		{
		}
		_cap = null;
		_writer = null;
		Listening = false;
	}

	private async void Finish()
	{
		VoiceGate gate = _gate;
		bool usedHold = _usedHold;
		bool dictate = _dictate;
		IntPtr target = _target;
		_dictate = false;
		float rawPeak = _rawPeak;
		Cleanup();
		Hub.Island.VoiceListening(on: false);
		if ((double)rawPeak < 2E-05 && !_debug)
		{
			Hub.Island.ShowActivity("\ue720", "#FF453A", Loc.T("Микрофон молчит"), Loc.T("Нажмите: проверим доступ к микрофону в Windows"), delegate
			{
				ScreenTools.Open("ms-settings:privacy-microphone");
			}, 6.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			return;
		}
		if (!gate.Heard && !usedHold && gate.MaxLevel < 0.0015 && !_debug)
		{
			Hub.Island.ShowActivity("\ue720", "#636366", "Ничего не услышал", Loc.T("Скажите команду сразу после звука"), null, 2.8, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			return;
		}
		_debug = false;
		Busy = true;
		Hub.Island.ShowActivity("\ue720", "#BF7BFF", "Распознаю…", null, null, 20.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
		string text = "";
		try
		{
			text = await Transcribe((dictate && TurboReady) ? "ggml-large-v3-turbo-q5_0.bin" : "ggml-small-q5_1.bin", (!dictate) ? "ru" : (Loc.Uk ? "uk" : (Loc.En ? "en" : "ru")));
		}
		catch (Exception ex)
		{
			Log.Write("voice: " + ex.Message);
		}
		Busy = false;
		if (dictate)
		{
			text = CleanDictation(text);
			if (string.IsNullOrWhiteSpace(text))
			{
				Hub.Island.ShowActivity("\ue720", "#636366", "Не разобрал слова", null, null, 2.5, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			}
			else
			{
				TypeText(target, text);
			}
			return;
		}
		text = Clean(text);
		if (string.IsNullOrWhiteSpace(text))
		{
			Hub.Island.ShowActivity("\ue720", "#636366", "Не разобрал слова", Loc.T("Если так часто — выберите другой микрофон в настройках"), delegate
			{
				Hub.Island.OpenSettings("mic");
			}, 3.5, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
		}
		else
		{
			VoiceCommands.Execute(text);
		}
	}

	public static async Task PrepareModule()
	{
		bool flag = await ScreenRecorder.InstallWhisperFfmpeg() != null;
		Hub.Island.ShowActivity("\ue720", flag ? "#30D158" : "#FF453A", Loc.T(flag ? "Голосовые команды готовы" : "Голосовые команды недоступны"), Loc.T(flag ? "Нажмите ещё раз и говорите" : "Модуль не скачался. Нажмите: докачаю с того же места"), flag ? null : ((Action)delegate
		{
			PrepareModule();
		}), flag ? 4 : 10, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
	}

	public async void Recognize(short[] pcm, int rate, Action<string> done)
	{
		if (Listening || Busy)
		{
			done(null);
			return;
		}
		Busy = true;
		string text = null;
		try
		{
			if (await Task.Run((Func<string>)ScreenRecorder.WhisperFfmpeg) != null)
			{
				await Task.Run(delegate
				{
					Directory.CreateDirectory(ModelsDir);
					using WaveFileWriter waveFileWriter = new WaveFileWriter(Path.Combine(ModelsDir, "cmd.wav"), new WaveFormat(rate, 16, 1));
					waveFileWriter.WriteSamples(pcm, 0, pcm.Length);
				});
				text = Clean(await Transcribe());
			}
		}
		catch (Exception ex)
		{
			Log.Write("voice: " + ex.Message);
		}
		Busy = false;
		try
		{
			done(text);
		}
		catch (Exception ex2)
		{
			Log.Write(ex2);
		}
	}

	private static async Task<string> Transcribe(string model = "ggml-small-q5_1.bin", string lang = "ru")
	{
		string modelsDir = ModelsDir;
		string outFile = Path.Combine(modelsDir, "cmd.txt");
		if (File.Exists(outFile))
		{
			File.Delete(outFile);
		}
		ProcessStartInfo startInfo = new ProcessStartInfo(ScreenRecorder.WhisperFfmpeg() ?? ScreenRecorder.FindFfmpeg(), $"-nostdin -hide_banner -loglevel error -i cmd.wav -af \"highpass=f=70,dynaudnorm=f=150:g=15:p=0.9:m=40,whisper=model={model}:language={lang}:queue=30:destination=cmd.txt:format=text\" -f null -")
		{
			WorkingDirectory = modelsDir,
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardError = true
		};
		Process p = Process.Start(startInfo);
		try
		{
			Task<string> errs = p.StandardError.ReadToEndAsync();
			if (!(await Task.Run(() => p.WaitForExit(300000))))
			{
				try
				{
					p.Kill();
				}
				catch
				{
				}
				throw new TimeoutException("whisper не ответил за 5 минут");
			}
			string text = await errs;
			if (!File.Exists(outFile))
			{
				Log.Write("whisper: " + text);
				return "";
			}
			return await File.ReadAllTextAsync(outFile);
		}
		finally
		{
			if (p != null)
			{
				((IDisposable)p).Dispose();
			}
		}
	}

	private static string Clean(string t)
	{
		t = Regex.Replace(t ?? "", "\\s+", " ").Trim();
		string[] array = new string[12]
		{
			"Субтитры сделал", "Субтитры созда", "Субтитры подготов", "Субтитры добав", "Субтитры делал", "Субтитры от", "Субтитры и ", "Субтитры предостав", "Продолжение следует", "Спасибо за просмотр",
			"DimaTorzok", "Редактор субтитров"
		};
		foreach (string value in array)
		{
			if (t.Contains(value, StringComparison.OrdinalIgnoreCase))
			{
				return "";
			}
		}
		t = t.Trim(' ', '.', ',', '!', '?');
		if (!Regex.IsMatch(t, "^субтитры\\W*$", RegexOptions.IgnoreCase))
		{
			return t;
		}
		return "";
	}

	private static string CleanDictation(string t)
	{
		t = Regex.Replace(t ?? "", "\\s+", " ").Trim();
		string[] array = new string[14]
		{
			"Субтитры сделал", "Субтитры созда", "Субтитры подготов", "Субтитры добав", "Субтитры делал", "Продолжение следует", "Спасибо за просмотр", "DimaTorzok", "Редактор субтитров", "Дякую за перегляд",
			"Дякуємо за перегляд", "Продовження буде", "Thanks for watching", "Thank you for watching"
		};
		foreach (string value in array)
		{
			if (t.Contains(value))
			{
				return "";
			}
		}
		return t;
	}

	private static void TypeText(IntPtr target, string text)
	{
		if (target != IntPtr.Zero && Native.GetForegroundWindow() != target)
		{
			Native.SetForegroundWindow(target);
		}
		List<Native.INPUT> list = new List<Native.INPUT>();
		string text2 = text + " ";
		foreach (char wScan in text2)
		{
			bool[] array = new bool[2] { false, true };
			foreach (bool flag in array)
			{
				list.Add(new Native.INPUT
				{
					type = 1u,
					U = new Native.InputUnion
					{
						ki = new Native.KEYBDINPUT
						{
							wScan = wScan,
							dwFlags = (4u | (flag ? 2u : 0u))
						}
					}
				});
			}
		}
		Native.SendInput((uint)list.Count, list.ToArray(), Marshal.SizeOf<Native.INPUT>());
		Hub.Island.ShowActivity("\ue720", "#30D158", Loc.T("Напечатал"), (text.Length > 60) ? (text.Substring(0, 60) + "…") : text, null, 2.5, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
	}

	public void Abort()
	{
		if (Listening)
		{
			_dictate = false;
			Cleanup();
			Hub.Island.VoiceListening(on: false);
			Hub.Island.ShowActivity("\ue720", "#636366", Loc.T("Диктовка отменена"), null, null, 1.2, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
		}
	}

	public void DebugDictate()
	{
		_dictate = true;
		_target = Native.GetForegroundWindow();
		DebugRecognize();
	}

	public void DebugRecognize()
	{
		_debug = true;
		_rawPeak = 1f;
		Finish();
	}

	public static Task<bool> DownloadModel(IProgress<double> progress)
	{
		return Download(new string[3]
		{
			"https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-small-q5_1.bin",
			"https://github.com/ankrivtpleytop/visual-winda/releases/download/modules/ggml-small-q5_1.bin",
			OurServer + "ggml-small-q5_1.bin"
		}, ModelPath, 190085487L, "ae85e4a935d7a567bd102fe55afc16bb595bdb618e11b2fc7591bc08120411bb", progress);
	}

	internal static Task<bool> Download(string[] urls, string path, long size, string sha, IProgress<double> progress)
	{
		lock (_loads)
		{
			if (_loads.TryGetValue(path, out var value) && !value.Work.IsCompleted)
			{
				if (progress != null)
				{
					lock (value.To)
					{
						value.To.Add(progress);
					}
				}
				return value.Work;
			}
			value = new Load();
			if (progress != null)
			{
				value.To.Add(progress);
			}
			_loads[path] = value;
			return value.Work = DownloadCore(urls, path, size, sha, value);
		}
	}

	private static Task<string> Sha(string file)
	{
		return Task.Run(delegate
		{
			using FileStream source = File.OpenRead(file);
			return Convert.ToHexString(SHA256.HashData(source)).ToLowerInvariant();
		});
	}

	private static async Task<bool> DownloadCore(string[] urls, string path, long size, string sha, Load progress)
	{
		LastDownloadError = null;
		Directory.CreateDirectory(ModelsDir);
		string part = path + ".part";
		try
		{
			bool flag = File.Exists(path) && new FileInfo(path).Length == size;
			if (flag)
			{
				flag = await Sha(path) == sha;
			}
			if (flag)
			{
				progress.Report(1.0);
				return true;
			}
		}
		catch
		{
		}
		using (HttpClient http = new HttpClient
		{
			Timeout = Timeout.InfiniteTimeSpan
		})
		{
			http.DefaultRequestHeaders.UserAgent.ParseAdd("VisualWinda/1.1");
			long best = Have();
			int bad = 0;
			bool any = false;
			List<string> from = urls.ToList();
			int attempt = 0;
			int turn = 0;
			while (true)
			{
				string url = from[turn % from.Count];
				try
				{
					long have = Have();
					if (have > size)
					{
						File.Delete(part);
						have = 0L;
					}
					if (have < size)
					{
						using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
						if (have > 0)
						{
							req.Headers.Range = new RangeHeaderValue(have, null);
						}
						using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds((urls.Length > 1) ? 15 : 30));
						using HttpResponseMessage resp = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token);
						long? num = ((resp.StatusCode != HttpStatusCode.PartialContent) ? resp.Content.Headers.ContentLength : resp.Content.Headers.ContentRange?.Length);
						int num2;
						if (resp.IsSuccessStatusCode)
						{
							if (num.HasValue)
							{
								long valueOrDefault = num.GetValueOrDefault();
								if (valueOrDefault != size)
								{
									num2 = 1;
									goto IL_03d4;
								}
							}
							MediaTypeHeaderValue? contentType = resp.Content.Headers.ContentType;
							num2 = ((contentType != null && (contentType.MediaType?.StartsWith("text/")).GetValueOrDefault()) ? 1 : 0);
						}
						else
						{
							num2 = 0;
						}
						goto IL_03d4;
						IL_03d4:
						bool flag2 = (byte)num2 != 0;
						bool flag = flag2;
						if (!flag)
						{
							HttpStatusCode statusCode = resp.StatusCode;
							bool flag3 = ((statusCode == HttpStatusCode.NotFound || statusCode == HttpStatusCode.Gone) ? true : false);
							flag = flag3;
						}
						if (flag)
						{
							Log.Write("model: " + new Uri(url).Host + " " + (flag2 ? "прислал не тот файл" : "файла нет"));
							LastDownloadError = "сервер прислал не тот файл";
							if (from.Count > 1)
							{
								from.Remove(url);
								turn = 0;
								continue;
							}
							if (!flag2)
							{
								return false;
							}
							throw new IOException("сервер прислал не тот файл");
						}
						resp.EnsureSuccessStatusCode();
						if (have > 0 && resp.StatusCode != HttpStatusCode.PartialContent)
						{
							have = 0L;
						}
						using Stream src = await resp.Content.ReadAsStreamAsync();
						using FileStream dst = new FileStream(part, (have > 0) ? FileMode.Append : FileMode.Create, FileAccess.Write);
						byte[] buf = new byte[65536];
						long got = have;
						while (true)
						{
							using CancellationTokenSource rc = new CancellationTokenSource(TimeSpan.FromSeconds((urls.Length > 1) ? 20 : 40));
							int i = await src.ReadAsync(buf, rc.Token);
							if (i <= 0)
							{
								break;
							}
							await dst.WriteAsync(buf.AsMemory(0, i));
							got += i;
							any = true;
							progress.Report(Math.Min(0.99, (double)got / (double)size));
							continue;
						}
					}
					if (new FileInfo(part).Length < size)
					{
						throw new IOException("скачалось не до конца");
					}
					if (await Sha(part) != sha)
					{
						File.Delete(part);
						best = 0L;
						bad++;
						throw new IOException("файл повреждён");
					}
					File.Move(part, path, overwrite: true);
					progress.Report(1.0);
					return true;
				}
				catch (Exception ex)
				{
					LastDownloadError = ((ex is OperationCanceledException) ? "сервер долго не отвечает" : ((ex is HttpRequestException { StatusCode: null }) ? "нет связи с сервером" : ex.Message));
					Log.Write($"model try {attempt + 1} ({new Uri(url).Host}): " + ex.Message);
					long num3 = Have();
					attempt++;
					if (num3 - best > 4000000)
					{
						attempt = 1;
						best = num3;
					}
					else
					{
						turn++;
					}
					if (bad >= 3 || attempt >= (any ? 6 : Math.Max(3, urls.Length * 2)))
					{
						return false;
					}
					await Task.Delay(TimeSpan.FromSeconds((turn < urls.Length && turn > 0) ? 0.5 : ((double)(attempt * 3))));
				}
			}
		}
		long Have()
		{
			if (!File.Exists(part))
			{
				return 0L;
			}
			return new FileInfo(part).Length;
		}
	}
}
