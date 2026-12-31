using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace VisualWinda;

public sealed class ScreenRecorder
{
	private sealed class Direct : IProgress<double>
	{
		private readonly Action<double> _a;

		public Direct(Action<double> a)
		{
			_a = a;
		}

		public void Report(double v)
		{
			_a(v);
		}
	}

	private Process _ff;

	private WasapiLoopbackCapture _cap;

	private WasapiOut _silence;

	private WaveFileWriter _wav;

	private string _video;

	private string _audio;

	private string _final;

	private string _mic;

	private WasapiCapture _micCap;

	private WaveFileWriter _micWav;

	private DateTime _micStart;

	private DateTime _audioStart;

	private DateTime _videoStart;

	private bool _gotFirstFrame;

	private readonly DispatcherTimer _tick = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(500L)
	};

	private const string FfUrl = "https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-full_build.zip";

	private const string FfSha = "f9a83be8f97b8989a223a15e4af234accd0842bacf7c126af5a3aae759785e48";

	private static Task<string> _installing;

	private static string _whisperFf;

	private static bool _whisperChecked;

	private static Task<string> _ownInstalling;

	private static int _lastPct = -2;

	private static readonly SemaphoreSlim _dlLock = new SemaphoreSlim(1, 1);

	private const long FfSize = 264268459L;

	private const string LightName = "ffmpeg-9.1-voice.zip";

	private const long LightSize = 90388817L;

	private const string LightSha = "f0d26561552a43423bfeba6bb2cb191abb172d3074a122a1dfdb4ebbc2c2f368";

	private bool _broken;

	public bool Recording { get; private set; }

	public bool Busy { get; private set; }

	public TimeSpan Elapsed
	{
		get
		{
			if (!Recording)
			{
				return TimeSpan.Zero;
			}
			return DateTime.Now - (_gotFirstFrame ? _videoStart : _audioStart);
		}
	}

	public static string ToolsDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Visual Winda", "ffmpeg");

	public static bool Installing
	{
		get
		{
			Task<string> ownInstalling = _ownInstalling;
			if (ownInstalling == null || ownInstalling.IsCompleted)
			{
				ownInstalling = _installing;
				if (ownInstalling != null)
				{
					return !ownInstalling.IsCompleted;
				}
				return false;
			}
			return true;
		}
	}

	public static bool WhisperChecked
	{
		get
		{
			if (_whisperChecked)
			{
				if (_whisperFf != null)
				{
					return File.Exists(_whisperFf);
				}
				return true;
			}
			return false;
		}
	}

	public event Action Changed;

	public ScreenRecorder()
	{
		_tick.Tick += delegate
		{
			this.Changed?.Invoke();
		};
	}

	public static string FindFfmpeg()
	{
		try
		{
			string text = Path.Combine(AppContext.BaseDirectory, "ffmpeg.exe");
			if (File.Exists(text))
			{
				return text;
			}
			string text2 = Path.Combine(ToolsDir, "ffmpeg.exe");
			if (File.Exists(text2))
			{
				return text2;
			}
			string[] array = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';');
			foreach (string text3 in array)
			{
				try
				{
					string text4 = Path.Combine(text3.Trim(), "ffmpeg.exe");
					if (File.Exists(text4))
					{
						return text4;
					}
				}
				catch
				{
				}
			}
			array = new string[2]
			{
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WinGet"),
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WinGet")
			};
			foreach (string path in array)
			{
				string text5 = Path.Combine(path, "Links", "ffmpeg.exe");
				if (File.Exists(text5))
				{
					return text5;
				}
				string path2 = Path.Combine(path, "Packages");
				if (!Directory.Exists(path2))
				{
					continue;
				}
				string[] directories = Directory.GetDirectories(path2, "*FFmpeg*");
				for (int j = 0; j < directories.Length; j++)
				{
					string text6 = Directory.GetFiles(directories[j], "ffmpeg.exe", SearchOption.AllDirectories).FirstOrDefault();
					if (text6 != null)
					{
						return text6;
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}

	public static Task<string> InstallFfmpeg()
	{
		Task<string> installing = _installing;
		if (installing != null && installing.IsCompleted && (installing.Result == null || !File.Exists(installing.Result)))
		{
			_installing = null;
		}
		return _installing ?? (_installing = InstallFfmpegCore());
	}

	public static string WhisperFfmpeg()
	{
		if (_whisperChecked && (_whisperFf == null || File.Exists(_whisperFf)))
		{
			return _whisperFf;
		}
		List<string> list = new List<string>();
		string[] array = new string[3]
		{
			Path.Combine(ToolsDir, "ffmpeg.exe"),
			Path.Combine(AppContext.BaseDirectory, "ffmpeg.exe"),
			FindFfmpeg()
		};
		foreach (string text in array)
		{
			if (text != null && File.Exists(text) && !list.Contains(text))
			{
				list.Add(text);
			}
		}
		bool slow = false;
		_whisperFf = list.FirstOrDefault((string f) => HasWhisper(f, ref slow));
		_whisperChecked = !slow;
		if (_whisperFf == null && list.Count > 0)
		{
			Log.Write("ffmpeg без распознавания речи: " + string.Join(", ", list));
		}
		return _whisperFf;
	}

	private static bool HasWhisper(string ff)
	{
		bool slow = false;
		return HasWhisper(ff, ref slow);
	}

	private static bool HasWhisper(string ff, ref bool slow)
	{
		try
		{
			using Process process = Process.Start(new ProcessStartInfo(ff, "-hide_banner -filters")
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			});
			process.StandardError.ReadToEndAsync();
			Task<string> task = process.StandardOutput.ReadToEndAsync();
			if (!process.WaitForExit(10000))
			{
				try
				{
					process.Kill();
				}
				catch
				{
				}
				slow = true;
				return false;
			}
			return Regex.IsMatch(task.Result, "\\swhisper\\s");
		}
		catch
		{
			return false;
		}
	}

	public static Task<string> InstallWhisperFfmpeg()
	{
		Task<string> ownInstalling = _ownInstalling;
		if (ownInstalling != null && ownInstalling.IsCompleted && (ownInstalling.Result == null || !File.Exists(ownInstalling.Result)))
		{
			_ownInstalling = null;
		}
		return _ownInstalling ?? (_ownInstalling = Task.Run(async delegate
		{
			string text = null;
			try
			{
				text = DownloadFfmpeg();
			}
			catch (Exception ex)
			{
				Log.Write("ffmpeg download: " + ex.Message);
			}
			if (text != null)
			{
				_whisperFf = text;
				_whisperChecked = true;
				return text;
			}
			await InstallByWinget();
			_whisperChecked = false;
			text = WhisperFfmpeg();
			if (text == null)
			{
				_ownInstalling = null;
			}
			return text;
		}));
	}

	private static async Task<string> InstallFfmpegCore()
	{
		string ff = null;
		try
		{
			ff = await Task.Run((Func<string>)DownloadFfmpeg);
		}
		catch (Exception ex)
		{
			Log.Write("ffmpeg download: " + ex.Message);
		}
		if (ff == null)
		{
			ff = await InstallByWinget();
		}
		_whisperChecked = false;
		if (ff == null)
		{
			_installing = null;
		}
		return ff;
	}

	private static async Task<string> InstallByWinget()
	{
		Progress(-1.0);
		try
		{
			ProcessStartInfo startInfo = new ProcessStartInfo("winget", "install -e --id Gyan.FFmpeg --source winget --accept-package-agreements --accept-source-agreements --silent --disable-interactivity")
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			};
			Process p = Process.Start(startInfo);
			try
			{
				p.StandardOutput.ReadToEndAsync();
				p.StandardError.ReadToEndAsync();
				await Task.Run(delegate
				{
					if (!p.WaitForExit(2400000))
					{
						try
						{
							p.Kill();
						}
						catch
						{
						}
					}
				});
				Log.Write($"ffmpeg winget: exit {p.ExitCode}");
			}
			finally
			{
				if (p != null)
				{
					((IDisposable)p).Dispose();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ffmpeg winget: " + ex.Message);
		}
		return FindFfmpeg();
	}

	private static void Progress(double p)
	{
		int pct = ((p < 0.0) ? (-1) : ((int)(p * 100.0)));
		if (pct != _lastPct && (pct < 0 || _lastPct < 0 || pct - _lastPct >= 2 || pct >= 100))
		{
			_lastPct = pct;
			Application.Current?.Dispatcher.BeginInvoke((Action)delegate
			{
				Hub.Island.ShowActivity("\ue896", "#0A84FF", Loc.T("Скачиваю модуль для записи и голоса"), (pct < 0) ? Loc.T("Пробую другой способ, подождите…") : ($"{pct}% · " + Loc.T("это нужно только один раз")), null, 600.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			});
		}
	}

	private static string DownloadFfmpeg()
	{
		_dlLock.Wait();
		try
		{
			string text = Path.Combine(ToolsDir, "ffmpeg.exe");
			if (File.Exists(text) && HasWhisper(text))
			{
				return text;
			}
			return DownloadFfmpegCore();
		}
		finally
		{
			_dlLock.Release();
		}
	}

	private static string DownloadFfmpegCore()
	{
		Directory.CreateDirectory(ToolsDir);
		string big = Path.Combine(ToolsDir, "ffmpeg.zip");
		string light = Path.Combine(ToolsDir, "voice.zip");
		string archiveFileName = light;
		_lastPct = -2;
		Progress(0.0);
		bool flag = File.Exists(big + ".part") && 264268459 - new FileInfo(big + ".part").Length < 90388817;
		bool num;
		if (!flag)
		{
			if (Light())
			{
				goto IL_00c1;
			}
			num = Big();
		}
		else
		{
			num = Big();
		}
		if (!num)
		{
			goto IL_00c1;
		}
		archiveFileName = big;
		goto IL_00ee;
		IL_00ee:
		string text = Path.Combine(ToolsDir, "ffmpeg.exe");
		using (ZipArchive zipArchive = ZipFile.OpenRead(archiveFileName))
		{
			zipArchive.Entries.First((ZipArchiveEntry x) => x.FullName.EndsWith("/bin/ffmpeg.exe", StringComparison.OrdinalIgnoreCase)).ExtractToFile(text + ".part", overwrite: true);
		}
		File.Move(text + ".part", text, overwrite: true);
		string[] array = new string[4]
		{
			big,
			light,
			big + ".part",
			light + ".part"
		};
		foreach (string path in array)
		{
			try
			{
				File.Delete(path);
			}
			catch
			{
			}
		}
		Progress(1.0);
		return text;
		IL_00c1:
		if (!File.Exists(light) && (!flag || !Light()))
		{
			throw new Exception(VoiceService.LastDownloadError ?? "не скачалось");
		}
		goto IL_00ee;
		bool Big()
		{
			return VoiceService.Download(new string[1] { "https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-full_build.zip" }, big, 264268459L, "f9a83be8f97b8989a223a15e4af234accd0842bacf7c126af5a3aae759785e48", new Direct(Progress)).GetAwaiter().GetResult();
		}
		bool Light()
		{
			return VoiceService.Download(new string[2]
			{
				"https://github.com/ankrivtpleytop/visual-winda/releases/download/modules/ffmpeg-9.1-voice.zip",
				VoiceService.OurServer + "ffmpeg-9.1-voice.zip"
			}, light, 90388817L, "f0d26561552a43423bfeba6bb2cb191abb172d3074a122a1dfdb4ebbc2c2f368", new Direct(Progress)).GetAwaiter().GetResult();
		}
	}

	public void Toggle()
	{
		if (!Busy)
		{
			if (Recording)
			{
				Stop();
			}
			else
			{
				Start();
			}
		}
	}

	public async void Start()
	{
		if (Recording || Busy || !Pro.Require("Запись экрана"))
		{
			return;
		}
		string ff = FindFfmpeg();
		if (ff == null)
		{
			Busy = true;
			this.Changed?.Invoke();
			Hub.Island.ShowActivity("\ue714", "#FF453A", Loc.T("Готовлю запись экрана…"), Loc.T("Первый раз скачиваю нужный модуль"), null, 600.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			ff = await InstallFfmpeg();
			Busy = false;
			this.Changed?.Invoke();
			if (ff == null)
			{
				Hub.Island.ShowActivity("\ue714", "#FF453A", Loc.T("Запись недоступна"), Loc.T("Не получилось скачать модуль. Запишите через Win + Shift + R"), null, 6.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
				return;
			}
			Hub.Island.ShowActivity("\ue714", "#30D158", Loc.T("Запись экрана готова"), Loc.T("Начинаю запись"), null, 2.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
		}
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Visual Winda");
		Directory.CreateDirectory(text);
		string text2 = DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss");
		_final = Path.Combine(text, "Запись " + text2 + ".mp4");
		_video = Path.Combine(text, ".vw-video-" + text2 + ".mp4");
		_audio = Path.Combine(text, ".vw-audio-" + text2 + ".wav");
		_gotFirstFrame = false;
		string text3 = Settings.Current.RecordAudio ?? "system";
		_mic = null;
		if (text3 == "none")
		{
			_audio = null;
		}
		if (text3 != "none")
		{
			try
			{
				_cap = new WasapiLoopbackCapture();
				_wav = new WaveFileWriter(_audio, _cap.WaveFormat);
				WaveFileWriter wav = _wav;
				_cap.DataAvailable += delegate(object? s, WaveInEventArgs a)
				{
					try
					{
						wav.Write(a.Buffer, 0, a.BytesRecorded);
					}
					catch
					{
					}
				};
				_silence = new WasapiOut(AudioClientShareMode.Shared, 50);
				_silence.Init(new SilenceProvider(_cap.WaveFormat));
				_silence.Play();
				_audioStart = DateTime.Now;
				_cap.StartRecording();
			}
			catch (Exception ex)
			{
				Log.Write("audio: " + ex.Message);
				CleanupAudio();
				_audio = null;
			}
		}
		if (text3 == "both")
		{
			try
			{
				_mic = Path.Combine(text, ".vw-mic-" + text2 + ".wav");
				_micCap = new WasapiCapture();
				_micWav = new WaveFileWriter(_mic, _micCap.WaveFormat);
				WaveFileWriter mw = _micWav;
				_micCap.DataAvailable += delegate(object? s, WaveInEventArgs a)
				{
					try
					{
						mw.Write(a.Buffer, 0, a.BytesRecorded);
					}
					catch
					{
					}
				};
				_micStart = DateTime.Now;
				_micCap.StartRecording();
			}
			catch (Exception ex2)
			{
				Log.Write("mic: " + ex2.Message);
				try
				{
					_micCap?.Dispose();
					_micWav?.Dispose();
				}
				catch
				{
				}
				_micCap = null;
				_micWav = null;
				_mic = null;
			}
		}
		Recording = true;
		Busy = true;
		this.Changed?.Invoke();
		bool flag = false;
		foreach (string item in CaptureArea.FfmpegInputs(Settings.Current.RecordScreen))
		{
			bool num = await StartFfmpeg(ff, item);
			flag = num;
			if (num)
			{
				break;
			}
		}
		Busy = false;
		if (!flag)
		{
			Recording = false;
			CleanupAudio();
			TryDelete(_audio);
			TryDelete(_video);
			TryDelete(_mic);
			Hub.Island.ShowActivity("\ue714", "#FF453A", "Не удалось начать запись", "Подробности в журнале программы", null, 4.0);
			this.Changed?.Invoke();
		}
		else
		{
			_tick.Start();
			this.Changed?.Invoke();
		}
	}

	private async Task<bool> StartFfmpeg(string ff, string input)
	{
		try
		{
			TryDelete(_video);
			ProcessStartInfo startInfo = new ProcessStartInfo(ff, $"-hide_banner -loglevel error -progress pipe:1 -stats_period 0.1 {input} -y \"{_video}\"")
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardInput = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			};
			Process p = new Process
			{
				StartInfo = startInfo,
				EnableRaisingEvents = true
			};
			StringBuilder err = new StringBuilder();
			p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
			{
				if (!_gotFirstFrame && e.Data != null && e.Data.StartsWith("frame=") && e.Data != "frame=0")
				{
					_videoStart = DateTime.Now.AddMilliseconds(-100.0);
					_gotFirstFrame = true;
				}
			};
			p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
			{
				if (e.Data != null)
				{
					lock (err)
					{
						err.AppendLine(e.Data);
					}
				}
			};
			p.Start();
			p.BeginOutputReadLine();
			p.BeginErrorReadLine();
			for (int i = 0; i < 30; i++)
			{
				await Task.Delay(100);
				if (p.HasExited || _gotFirstFrame)
				{
					break;
				}
			}
			if (p.HasExited)
			{
				Log.Write("ffmpeg: " + err);
				return false;
			}
			_ff = p;
			p.Exited += delegate
			{
				Died();
			};
			if (p.HasExited)
			{
				_ff = null;
				return false;
			}
			return true;
			void Died()
			{
				Application.Current?.Dispatcher.BeginInvoke((Action)delegate
				{
					if (_ff == p && Recording && !Busy)
					{
						Log.Write("ffmpeg вышел сам: " + err);
						_broken = true;
						Stop();
					}
				});
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			return false;
		}
	}

	public void FinishNow()
	{
		if (!Recording || _ff == null)
		{
			return;
		}
		try
		{
			_tick.Stop();
			Recording = false;
			try
			{
				_ff.StandardInput.Write("q");
				_ff.StandardInput.Flush();
			}
			catch
			{
			}
			_ff.WaitForExit(3500);
			CleanupAudio();
			if (File.Exists(_video))
			{
				File.Move(_video, _final, overwrite: true);
			}
			(string, string)[] array = new(string, string)[2]
			{
				(_audio, " (звук)"),
				(_mic, " (микрофон)")
			};
			for (int i = 0; i < array.Length; i++)
			{
				var (text, text2) = array[i];
				if (text != null && File.Exists(text))
				{
					File.Move(text, Path.ChangeExtension(_final, null) + text2 + ".wav", overwrite: true);
				}
			}
			Log.Write("запись сохранена перед выключением");
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	public async void Stop()
	{
		if (!Recording || Busy)
		{
			return;
		}
		Busy = true;
		bool broken = _broken;
		_broken = false;
		_tick.Stop();
		DateTime dateTime = (_gotFirstFrame ? _videoStart : _audioStart);
		Hub.Island.ShowActivity("\ue714", "#FF453A", "Сохраняю запись…", Fmt.Time(DateTime.Now - dateTime), null, 10.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
		try
		{
			try
			{
				_ff.StandardInput.Write("q");
				_ff.StandardInput.Flush();
			}
			catch
			{
			}
			await Task.Run(delegate
			{
				if (!_ff.WaitForExit(8000))
				{
					try
					{
						_ff.Kill();
					}
					catch
					{
					}
				}
			});
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
		CleanupAudio();
		Recording = false;
		this.Changed?.Invoke();
		bool lostAudio = false;
		await Task.Run(delegate
		{
			try
			{
				bool flag = false;
				bool flag2 = _audio != null && File.Exists(_audio) && new FileInfo(_audio).Length > 10000;
				bool flag3 = _mic != null && File.Exists(_mic) && new FileInfo(_mic).Length > 10000;
				if ((flag2 || flag3) && File.Exists(_video))
				{
					CultureInfo invariantCulture = CultureInfo.InvariantCulture;
					string text = Math.Max(0.0, (_videoStart - _audioStart).TotalSeconds).ToString("0.000", invariantCulture);
					string text2 = Math.Max(0.0, (_videoStart - _micStart).TotalSeconds).ToString("0.000", invariantCulture);
					Process process = Process.Start(new ProcessStartInfo(arguments: (!(flag2 && flag3)) ? $"-hide_banner -loglevel error -i \"{_video}\" -ss {(flag2 ? text : text2)} -i \"{(flag2 ? _audio : _mic)}\" -map 0:v -map 1:a -c:v copy -c:a aac -b:a 192k -shortest -movflags +faststart -y \"{_final}\"" : $"-hide_banner -loglevel error -i \"{_video}\" -ss {text} -i \"{_audio}\" -ss {text2} -i \"{_mic}\" -filter_complex \"[1:a][2:a]amix=inputs=2:duration=first:dropout_transition=0:normalize=0[a]\" -map 0:v -map \"[a]\" -c:v copy -c:a aac -b:a 192k -shortest -movflags +faststart -y \"{_final}\"", fileName: FindFfmpeg())
					{
						UseShellExecute = false,
						CreateNoWindow = true
					});
					if (!process.WaitForExit(2400000))
					{
						try
						{
							process.Kill();
							process.WaitForExit(3000);
						}
						catch
						{
						}
					}
					flag = process.HasExited && process.ExitCode == 0 && File.Exists(_final) && new FileInfo(_final).Length > 0;
				}
				if (!flag && (flag2 || flag3))
				{
					(string, string)[] array = new(string, string)[2]
					{
						(flag2 ? _audio : null, " (звук)"),
						(flag3 ? _mic : null, " (микрофон)")
					};
					for (int i = 0; i < array.Length; i++)
					{
						var (text3, text4) = array[i];
						if (text3 != null)
						{
							File.Move(text3, Path.ChangeExtension(_final, null) + text4 + ".wav", overwrite: true);
						}
					}
					lostAudio = true;
				}
				if (!flag && File.Exists(_video))
				{
					File.Move(_video, _final, overwrite: true);
				}
			}
			catch (Exception ex2)
			{
				Log.Write(ex2);
				try
				{
					if (File.Exists(_video) && (!File.Exists(_final) || new FileInfo(_final).Length <= 0))
					{
						File.Move(_video, _final, overwrite: true);
					}
				}
				catch
				{
				}
			}
			TryDelete(_video);
			TryDelete(_audio);
			TryDelete(_mic);
		});
		Busy = false;
		string final = _final;
		if (File.Exists(final))
		{
			long length = new FileInfo(final).Length;
			Hub.Island.ShowActivity("\ue714", "#FF453A", broken ? "Запись прервалась, сохранил что успел" : "Запись сохранена · нажмите, чтобы открыть", lostAudio ? "Звук лежит рядом отдельным файлом" : (Fmt.Size(length) + " · Видео › Visual Winda"), delegate
			{
				ScreenTools.Open(final);
			}, 6.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
		}
		else
		{
			Hub.Island.ShowActivity("\ue714", "#FF453A", "Запись не сохранилась", "Подробности в журнале программы", null, 4.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
		}
		this.Changed?.Invoke();
	}

	private void CleanupAudio()
	{
		try
		{
			_cap?.StopRecording();
		}
		catch
		{
		}
		try
		{
			_silence?.Stop();
		}
		catch
		{
		}
		try
		{
			_silence?.Dispose();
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
			_wav?.Dispose();
		}
		catch
		{
		}
		_cap = null;
		_silence = null;
		_wav = null;
		try
		{
			_micCap?.StopRecording();
		}
		catch
		{
		}
		try
		{
			_micCap?.Dispose();
		}
		catch
		{
		}
		try
		{
			_micWav?.Dispose();
		}
		catch
		{
		}
		_micCap = null;
		_micWav = null;
	}

	private static void TryDelete(string path)
	{
		try
		{
			if (path != null && File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch
		{
		}
	}
}
