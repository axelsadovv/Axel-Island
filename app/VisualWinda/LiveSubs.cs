using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using NAudio.Wave;

namespace VisualWinda;

public static class LiveSubs
{
	private const string VadUrl = "https://huggingface.co/ggml-org/whisper-vad/resolve/main/ggml-silero-v5.1.2.bin";

	private const string VadFile = "ggml-silero-v5.1.2.bin";

	private const long VadSize = 885098L;

	private const string VadSha = "29940d98d42b91fbd05ce489f3ecf7c72f0a42f027e4875919a28fb4c04ea2cf";

	private const string OutFile = "live_subs.json";

	private static Process _ff;

	private static WasapiLoopbackCapture _cap;

	private static Stream _pipe;

	private static readonly object _lock = new object();

	private static CancellationTokenSource _cts;

	private static long _lastData;

	private static SubtitleWindow _win;

	private static string _debugFile;

	private static bool _lcMode;

	private static bool _starting;

	private static bool _cancelStart;

	private static string _partial = "";

	private static string _lastSrc = "";

	private static string _prevShown = "";

	private static string _lastShown = "";

	private static long _lastAt;

	private static bool _lcOurs;

	private static IntPtr _lcHwnd;

	private static bool _lcAsked;

	private static Task _lcClosing;

	private static int _lcGen;

	private static bool _weHid;

	private static bool _lcGotText;

	private static bool _lcShownForHelp;

	private static bool _forceWhisper;

	private static long _loudMs;

	private static AudioPulse _pulse;

	private static string _wCur = "";

	private static int _wInFlight;

	private static string _wShownTr = "";

	private static bool _trOff;

	public static bool Running { get; private set; }

	public static Window Win => _win;

	private static string LcExe => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "LiveCaptions.exe");

	public static bool WindowsCaptionsAvailable => File.Exists(LcExe);

	public static event Action<bool> StateChanged;

	public static void Toggle()
	{
		if (Running)
		{
			Stop();
		}
		else if (_starting)
		{
			_cancelStart = true;
			Hub.Island?.ShowActivity("\ue711", "#8E8E93", "Субтитры отменены", null, null, 2.5, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
		}
		else if (Pro.Require("Живые субтитры"))
		{
			Start();
		}
	}

	public static Task DebugFile(string wav)
	{
		if (!App.TestMode)
		{
			return Task.CompletedTask;
		}
		_debugFile = wav;
		return Start();
	}

	public static async Task Start()
	{
		if (Running || _starting)
		{
			_cancelStart = false;
		}
		else if (_debugFile != null || Pro.Has)
		{
			_starting = true;
			_cancelStart = false;
			try
			{
				await StartNow();
			}
			finally
			{
				_starting = false;
			}
		}
	}

	private static async Task StartNow()
	{
		IslandWindow isl = Hub.Island;
		if (_debugFile == null && WindowsCaptionsAvailable && !Settings.Current.SubsWhisper && !_forceWhisper)
		{
			try
			{
				_lcMode = true;
				StartWindowsCaptions();
			}
			catch (Exception ex)
			{
				Log.Write("subs lc start: " + ex.Message);
				_lcMode = false;
			}
			if (_lcMode)
			{
				Running = true;
				if (_win == null)
				{
					_win = new SubtitleWindow();
				}
				_win.ShowWaiting();
				LiveSubs.StateChanged?.Invoke(obj: true);
				isl.ShowActivity("", "#0A84FF", "Субтитры включены", (Settings.Current.ToLang == "ru") ? "Чужая речь сразу переводится на русский" : "Чужая речь сразу переводится", null, 4.0, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[1] { ("Выключить", Stop, false) }, startled: false, urgent: true);
				return;
			}
		}
		if (ScreenRecorder.WhisperFfmpeg() == null)
		{
			isl.ShowActivity("", "#FF9F0A", "Готовлю субтитры…", "Первый раз скачиваю нужный модуль", null, 600.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			if (await ScreenRecorder.InstallWhisperFfmpeg() == null)
			{
				isl.ShowActivity("", "#FF453A", "Субтитры недоступны", "Не получилось скачать модуль, проверьте интернет", null, 4.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
				return;
			}
		}
		if (_cancelStart)
		{
			return;
		}
		if (!VoiceService.ModelReady)
		{
			int lastPct = -1;
			if (!(await VoiceService.DownloadModel(new Progress<double>(delegate(double p)
			{
				if (!_cancelStart && (int)(p * 100.0) != lastPct)
				{
					lastPct = (int)(p * 100.0);
					isl.ShowActivity("", "#0A84FF", "Скачиваю распознавание речи", (int)(p * 100.0) + "% · это нужно только один раз", null, 600.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
				}
			}))))
			{
				isl.ShowActivity("", "#FF453A", "Субтитры недоступны", "Не получилось скачать распознавание, проверьте интернет", null, 4.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
				return;
			}
		}
		string vad = Path.Combine(VoiceService.ModelsDir, "ggml-silero-v5.1.2.bin");
		if (!File.Exists(vad) || new FileInfo(vad).Length != 885098)
		{
			try
			{
				await DownloadVad(vad);
			}
			catch (Exception ex2)
			{
				Log.Write("subs vad: " + ex2.Message);
			}
		}
		bool vad2 = File.Exists(vad) && new FileInfo(vad).Length == 885098;
		if (!_cancelStart)
		{
			try
			{
				Launch(vad2);
			}
			catch (Exception ex3)
			{
				Log.Write("subs start: " + ex3);
				Stop();
				isl.ShowActivity("", "#FF453A", "Субтитры не запустились", ex3.Message, null, 4.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
				return;
			}
			Running = true;
			if (_win == null)
			{
				_win = new SubtitleWindow();
			}
			_win.ShowWaiting();
			LiveSubs.StateChanged?.Invoke(obj: true);
			isl.ShowActivity("", "#0A84FF", "Субтитры включены", (Settings.Current.ToLang == "ru") ? "Чужая речь сразу переводится на русский" : "Чужая речь сразу переводится", null, 4.0, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[1] { ("Выключить", Stop, false) }, startled: false, urgent: true);
		}
	}

	private static void Launch(bool vad)
	{
		string modelsDir = VoiceService.ModelsDir;
		string outPath = Path.Combine(modelsDir, "live_subs.json");
		try
		{
			File.Delete(outPath);
		}
		catch
		{
		}
		_cts = new CancellationTokenSource();
		CancellationToken ct = _cts.Token;
		WaveFormat waveFormat = null;
		string value;
		if (_debugFile != null)
		{
			value = "-re -i \"" + _debugFile + "\"";
		}
		else
		{
			_cap = new WasapiLoopbackCapture();
			waveFormat = _cap.WaveFormat;
			string value2 = ((waveFormat.Encoding == WaveFormatEncoding.IeeeFloat || (waveFormat.Encoding == WaveFormatEncoding.Extensible && waveFormat.BitsPerSample == 32)) ? "f32le" : ((waveFormat.BitsPerSample == 24) ? "s24le" : "s16le"));
			value = $"-f {value2} -ar {waveFormat.SampleRate} -ac {waveFormat.Channels} -i pipe:0";
		}
		string value3 = "whisper=model=ggml-small-q5_1.bin:language=auto:queue=3:destination=live_subs.json:format=json" + (vad ? ":vad_model=ggml-silero-v5.1.2.bin:vad_min_silence_duration=0.3" : "");
		_ff = Process.Start(new ProcessStartInfo(ScreenRecorder.WhisperFfmpeg() ?? ScreenRecorder.FindFfmpeg(), $"-hide_banner -loglevel error {value} -af \"{value3}\" -f null -")
		{
			WorkingDirectory = modelsDir,
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardInput = (_debugFile == null),
			RedirectStandardError = true
		});
		try
		{
			_ff.PriorityClass = ProcessPriorityClass.BelowNormal;
		}
		catch
		{
		}
		_ff.StandardError.ReadToEndAsync().ContinueWith(delegate(Task<string> t)
		{
			if (!string.IsNullOrWhiteSpace(t.Result))
			{
				Log.Write("subs ffmpeg: " + t.Result.Trim());
			}
		});
		_ff.EnableRaisingEvents = true;
		Process mine = _ff;
		_ff.Exited += delegate
		{
			Application.Current?.Dispatcher.BeginInvoke((Action)delegate
			{
				if (Running && _ff == mine && _debugFile == null)
				{
					Log.Write("subs: ffmpeg вышел");
					Stop();
				}
			});
		};
		if (_cap != null)
		{
			_pipe = _ff.StandardInput.BaseStream;
			_cap.DataAvailable += delegate(object? s, WaveInEventArgs e)
			{
				if (e.BytesRecorded <= 0)
				{
					return;
				}
				Interlocked.Exchange(ref _lastData, Environment.TickCount64);
				lock (_lock)
				{
					try
					{
						_pipe?.Write(e.Buffer, 0, e.BytesRecorded);
					}
					catch
					{
					}
				}
			};
			_cap.StartRecording();
			int num = waveFormat.AverageBytesPerSecond / 10 / waveFormat.BlockAlign * waveFormat.BlockAlign;
			byte[] zeros = new byte[num];
			Task.Run(async delegate
			{
				while (!ct.IsCancellationRequested)
				{
					await Task.Delay(100);
					if (Environment.TickCount64 - Interlocked.Read(ref _lastData) > 150)
					{
						lock (_lock)
						{
							try
							{
								_pipe?.Write(zeros, 0, zeros.Length);
							}
							catch
							{
							}
						}
					}
				}
			});
		}
		Task.Run(() => Tail(outPath, ct));
	}

	private static async Task Tail(string path, CancellationToken ct)
	{
		long pos = 0L;
		StringBuilder pending = new StringBuilder();
		while (!ct.IsCancellationRequested)
		{
			await Task.Delay(150);
			try
			{
				if (!File.Exists(path))
				{
					continue;
				}
				using FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
				if (fs.Length <= pos)
				{
					continue;
				}
				fs.Seek(pos, SeekOrigin.Begin);
				byte[] buf = new byte[fs.Length - pos];
				int num = await fs.ReadAsync(buf);
				pos += num;
				pending.Append(Encoding.UTF8.GetString(buf, 0, num));
				string s = pending.ToString();
				int num2;
				while ((num2 = s.IndexOf('\n')) >= 0)
				{
					string text = s.Substring(0, num2).Trim();
					s = s.Substring(num2 + 1);
					if (text.Length > 0)
					{
						try
						{
							JsonNode jsonNode = JsonNode.Parse(text);
							await OnSegment((string?)jsonNode?["text"], (string?)jsonNode?["language"]);
						}
						catch (Exception ex)
						{
							Log.Write("subs: " + ex.Message);
						}
					}
				}
				pending.Clear().Append(s);
			}
			catch (IOException)
			{
			}
		}
	}

	private static async Task OnSegment(string text, string lang)
	{
		text = Clean(text);
		if (text == null)
		{
			return;
		}
		bool cont = _partial.Length == 0 && _lastSrc.Length > 0 && char.IsLower(text.First(char.IsLetterOrDigit)) && Environment.TickCount64 - _lastAt < 6000;
		string src = ((!cont) ? (_partial + " " + text).Trim() : (_lastSrc.TrimEnd('.', '…') + " " + text));
		bool done = ".?!…".Contains(src[src.Length - 1]) || src.Length > 220;
		string toLang = Settings.Current.ToLang;
		bool foreign = Settings.Current.SubsTranslate && ((lang != null) ? (!lang.StartsWith(toLang.Split('-')[0])) : (toLang != "ru" || Foreign(src)));
		string shown = src;
		if (foreign)
		{
			try
			{
				shown = (await TextTools.Translate(src, toLang))?.Trim();
				if (string.IsNullOrEmpty(shown))
				{
					shown = src;
				}
			}
			catch (Exception ex)
			{
				Log.Write("subs translate: " + ex.Message);
				foreign = false;
			}
		}
		if (!cont)
		{
			if (_partial.Length <= 0)
			{
				_ = _lastShown;
			}
			else
			{
				_ = _lastShown;
			}
		}
		else
		{
			_ = _prevShown;
		}
		if (done)
		{
			if (!cont)
			{
				_prevShown = _lastShown;
			}
			_lastSrc = src;
			_lastShown = shown;
			_partial = "";
		}
		else
		{
			if (cont)
			{
				_lastSrc = "";
				_lastShown = _prevShown;
			}
			_partial = src;
		}
		_lastAt = Environment.TickCount64;
		string orig = (foreign ? src : null);
		Application.Current?.Dispatcher.BeginInvoke((Action)delegate
		{
			if (Running && _win != null)
			{
				_win.Push(shown, orig);
			}
		});
	}

	private static string Clean(string t)
	{
		if (string.IsNullOrWhiteSpace(t))
		{
			return null;
		}
		t = Regex.Replace(t, "\\[[^\\]]*\\]|\\([^)]*\\)|♪+|\\*[^*]*\\*", "").Trim();
		if (t.Length < 2 || !t.Any(char.IsLetter))
		{
			return null;
		}
		string @object = t.ToLowerInvariant();
		if (new string[11]
		{
			"субтитры", "dimatorzok", "продолжение следует", "спасибо за просмотр", "подписывайтесь на канал", "редактор субтитров", "корректор", "thank you for watching", "thanks for watching", "please subscribe",
			"amara.org"
		}.Any(@object.Contains))
		{
			return null;
		}
		return t;
	}

	private static bool Foreign(string s)
	{
		int num = s.Count((char c) => (c >= 'А' && c <= 'я') || c == 'ё' || c == 'Ё');
		int num2 = s.Count(char.IsLetter);
		if (num2 > 0)
		{
			return num * 2 < num2;
		}
		return false;
	}

	public static void Stop()
	{
		bool running = Running;
		Running = false;
		_debugFile = null;
		try
		{
			_cts?.Cancel();
		}
		catch
		{
		}
		try
		{
			_cap?.StopRecording();
			_cap?.Dispose();
		}
		catch
		{
		}
		_cap = null;
		lock (_lock)
		{
			try
			{
				_pipe?.Dispose();
			}
			catch
			{
			}
			_pipe = null;
		}
		Process ff = _ff;
		_ff = null;
		if (ff != null)
		{
			Task.Run(delegate
			{
				try
				{
					if (!ff.WaitForExit(1500))
					{
						ff.Kill();
					}
				}
				catch
				{
				}
				try
				{
					ff.Dispose();
				}
				catch
				{
				}
			});
		}
		if (_lcMode)
		{
			_lcMode = false;
			StopWindowsCaptions();
		}
		_wCur = (_wShownTr = "");
		_partial = (_lastSrc = (_lastShown = (_prevShown = "")));
		_win?.Hide();
		if (running)
		{
			LiveSubs.StateChanged?.Invoke(obj: false);
		}
	}

	private static async Task DownloadVad(string path)
	{
		using HttpClient http = new HttpClient
		{
			Timeout = TimeSpan.FromMinutes(2L)
		};
		byte[] array = await http.GetByteArrayAsync("https://huggingface.co/ggml-org/whisper-vad/resolve/main/ggml-silero-v5.1.2.bin");
		if ((long)array.Length != 885098 || Convert.ToHexString(SHA256.HashData(array)).ToLowerInvariant() != "29940d98d42b91fbd05ce489f3ecf7c72f0a42f027e4875919a28fb4c04ea2cf")
		{
			throw new Exception("vad: файл не совпал");
		}
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		await File.WriteAllBytesAsync(path, array);
	}

	[DllImport("user32.dll")]
	private static extern bool ShowWindow(IntPtr h, int cmd);

	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(IntPtr h);

	private static void StartWindowsCaptions()
	{
		int gen = ++_lcGen;
		Task lcClosing = _lcClosing;
		if (lcClosing != null && !lcClosing.IsCompleted)
		{
			lcClosing.ContinueWith(delegate
			{
				Ui(delegate
				{
					if (Running && gen == _lcGen)
					{
						BeginWindowsCaptions();
					}
				});
			});
		}
		else
		{
			BeginWindowsCaptions();
		}
	}

	private static void BeginWindowsCaptions()
	{
		Process? process = Process.GetProcessesByName("LiveCaptions").FirstOrDefault();
		_lcOurs = process == null;
		if (process == null)
		{
			Process.Start(new ProcessStartInfo(LcExe)
			{
				UseShellExecute = true
			});
		}
		_cts = new CancellationTokenSource();
		CancellationToken ct = _cts.Token;
		Log.Write("subs: движок — субтитры Windows" + (_lcOurs ? " (запустил)" : " (уже были открыты)"));
		if (_pulse == null)
		{
			_pulse = new AudioPulse();
		}
		_pulse.Start();
		Task.Run(() => PollWindowsCaptions(ct));
	}

	private static async Task PollWindowsCaptions(CancellationToken ct)
	{
		AutomationElement text = null;
		string last = null;
		long start = Environment.TickCount64;
		bool hidden = false;
		while (!ct.IsCancellationRequested)
		{
			await Task.Delay((text == null) ? 400 : 120);
			try
			{
				if (_lcHwnd != IntPtr.Zero && !(text == null))
				{
					goto IL_01c5;
				}
				Process process = Process.GetProcessesByName("LiveCaptions").FirstOrDefault();
				if (process == null)
				{
					if (Environment.TickCount64 - start > 15000)
					{
						Log.Write("subs lc: окно не появилось, перехожу на Whisper");
						Ui(delegate
						{
							Stop();
							_forceWhisper = true;
							Start();
						});
						break;
					}
					continue;
				}
				_lcHwnd = process.MainWindowHandle;
				if (_lcHwnd == IntPtr.Zero)
				{
					continue;
				}
				AutomationElement automationElement = AutomationElement.FromHandle(_lcHwnd);
				text = automationElement.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, "CaptionsTextBlock"));
				if (!(text == null))
				{
					goto IL_01c5;
				}
				if (_lcAsked || Environment.TickCount64 - start <= 2500)
				{
					continue;
				}
				_lcAsked = true;
				Ui(delegate
				{
					if (Hub.Island != null && !Hub.Island.IsHiddenMode)
					{
						Hub.Island.HideNow();
						_weHid = true;
					}
					_win?.ShowHint("Подтвердите субтитры Windows в окне сверху. Остров пока спрятан, потом вернётся");
				});
				goto end_IL_00a9;
				IL_01c5:
				if (!hidden)
				{
					HideLc();
					hidden = true;
					if (_lcAsked)
					{
						Ui(delegate
						{
							RestoreIsland();
							_win?.ShowWaiting();
						});
					}
				}
				string text2 = text.Current.Name ?? "";
				if (!_lcGotText)
				{
					if (text2.Trim().Length > 0)
					{
						_lcGotText = true;
						Log.Write("subs lc: пошёл текст");
					}
					else if (_pulse != null && _pulse.Rms > 0.02)
					{
						_loudMs += 120L;
					}
					if (!_lcGotText && _loudMs > 20000 && !_lcShownForHelp)
					{
						_lcShownForHelp = true;
						Log.Write("subs lc: звук есть, текста нет — показываю окно Windows");
						IntPtr h = _lcHwnd;
						Ui(delegate
						{
							ShowWindow(h, 9);
							if (Hub.Island != null && !Hub.Island.IsHiddenMode)
							{
								Hub.Island.HideNow();
								_weHid = true;
							}
							_win?.ShowHint("Субтитры Windows молчат. Посмотрите их окно сверху: может, нужно скачать язык или что-то подтвердить");
						});
					}
					if (_lcShownForHelp && _lcGotText)
					{
						HideLc();
						Ui(RestoreIsland);
					}
				}
				if (!(text2 == last))
				{
					last = text2;
					OnWindowsText(text2);
				}
				end_IL_00a9:;
			}
			catch (ElementNotAvailableException)
			{
				text = null;
				_lcHwnd = IntPtr.Zero;
			}
			catch (COMException)
			{
				text = null;
				_lcHwnd = IntPtr.Zero;
			}
			catch (Exception ex3)
			{
				Log.Write("subs lc: " + ex3.Message);
				await Task.Delay(1000);
			}
		}
	}

	private static void HideLc()
	{
		if (_lcHwnd != IntPtr.Zero)
		{
			long num = (long)Native.GetWindowLongPtr(_lcHwnd, -20);
			Native.SetWindowLongPtr(_lcHwnd, -20, new IntPtr((num | 0x80) & -262145));
			ShowWindow(_lcHwnd, 6);
		}
	}

	private static void RestoreIsland()
	{
		if (_weHid && Hub.Island != null && Hub.Island.IsHiddenMode)
		{
			Hub.Island.ToggleHidden();
		}
		_weHid = false;
	}

	private static void StopWindowsCaptions()
	{
		_lcGen++;
		_trOff = false;
		_lcAsked = false;
		_lcGotText = false;
		_lcShownForHelp = false;
		_loudMs = 0L;
		try
		{
			_pulse?.Stop();
		}
		catch
		{
		}
		RestoreIsland();
		IntPtr lcHwnd = _lcHwnd;
		_lcHwnd = IntPtr.Zero;
		bool lcOurs = _lcOurs;
		_lcOurs = false;
		if (!lcOurs)
		{
			if (lcHwnd != IntPtr.Zero)
			{
				ShowWindow(lcHwnd, 9);
			}
			return;
		}
		Task lcClosing = _lcClosing;
		if (lcClosing != null && !lcClosing.IsCompleted)
		{
			return;
		}
		_lcClosing = Task.Run(delegate
		{
			Process[] processesByName = Process.GetProcessesByName("LiveCaptions");
			foreach (Process process in processesByName)
			{
				try
				{
					process.CloseMainWindow();
					if (!process.WaitForExit(1500))
					{
						process.Kill();
					}
				}
				catch
				{
				}
			}
		});
	}

	private static void OnWindowsText(string all)
	{
		all = all.Replace('\r', ' ').Replace('\n', ' ').Trim();
		while (all.Contains("  "))
		{
			all = all.Replace("  ", " ");
		}
		if (all.Length == 0)
		{
			return;
		}
		int num = -1;
		for (int num2 = all.Length - 2; num2 >= 0; num2--)
		{
			if (".?!".Contains(all[num2]) && all[num2 + 1] == ' ')
			{
				num = num2;
				break;
			}
		}
		string cur = ((num >= 0) ? all.Substring(num + 2) : all);
		if (cur.Length < 3 && num >= 0)
		{
			int num3 = -1;
			for (int num4 = num - 1; num4 >= 0; num4--)
			{
				if (".?!".Contains(all[num4]) && num4 + 1 < all.Length && all[num4 + 1] == ' ')
				{
					num3 = num4;
					break;
				}
			}
			string text = all;
			int num5 = num3 + 2;
			cur = text.Substring(num5, num + 1 - num5);
		}
		if (cur.Length > 260)
		{
			string text2 = cur;
			cur = "…" + text2.Substring(text2.Length - 260);
		}
		_wCur = cur;
		string toLang = Settings.Current.ToLang;
		if (Settings.Current.SubsTranslate)
		{
			bool num6;
			if (!(toLang == "ru"))
			{
				if (toLang != "en")
				{
					goto IL_01d4;
				}
				num6 = cur.Any((char x) => x > '\u007f' && char.IsLetter(x));
			}
			else
			{
				num6 = Foreign(cur);
			}
			if (num6)
			{
				goto IL_01d4;
			}
		}
		Ui(delegate
		{
			_win?.Push(cur, null);
		});
		return;
		IL_01d4:
		string tr = _wShownTr;
		if (_trOff)
		{
			Ui(delegate
			{
				_win?.Push(cur, null);
			});
		}
		else
		{
			Ui(delegate
			{
				_win?.Push(string.IsNullOrEmpty(tr) ? "…" : tr, cur);
			});
		}
		if (Interlocked.CompareExchange(ref _wInFlight, 1, 0) == 0)
		{
			TranslateLoop(toLang);
		}
	}

	private static async Task TranslateLoop(string to)
	{
		_ = 1;
		try
		{
			string done = null;
			while (Running && _wCur != done)
			{
				string src = _wCur;
				string tr;
				try
				{
					tr = (await TextTools.Translate(src, to))?.Trim();
				}
				catch (Exception ex)
				{
					Log.Write("subs translate: " + ex.Message);
					if (!_trOff)
					{
						_trOff = true;
						_wShownTr = "";
						Ui(delegate
						{
							if (Running)
							{
								_win?.Push(src, null);
								Hub.Island?.ShowActivity("\ue783", "#FF9F0A", "Нет связи с переводчиком", "Субтитры идут без перевода", null, 4.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
							}
						});
					}
					await Task.Delay(3000);
					continue;
				}
				_trOff = false;
				done = src;
				if (string.IsNullOrEmpty(tr))
				{
					continue;
				}
				_wShownTr = tr;
				string orig = _wCur;
				Ui(delegate
				{
					if (Running)
					{
						_win?.Push(tr, orig);
					}
				});
			}
		}
		finally
		{
			Interlocked.Exchange(ref _wInFlight, 0);
		}
	}

	private static void Ui(Action a)
	{
		Application.Current?.Dispatcher.BeginInvoke(a);
	}
}
