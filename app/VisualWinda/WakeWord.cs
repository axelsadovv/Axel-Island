using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace VisualWinda;

public static class WakeWord
{
	private const string LibUrl = "https://files.pythonhosted.org/packages/c0/4c/deb0861f7da9696f8a255f1731bb73e9412cca29c4b3888a3fcb2a930a59/vosk-0.3.45-py3-none-win_amd64.whl";

	private const string LibSha = "6994ddc68556c7e5730c3b6f6bad13320e3519b13ce3ed2aa25a86724e7c10ac";

	private const long LibSize = 13997596L;

	private static readonly string[] ModelUrls = new string[4]
	{
		"https://huggingface.co/rhasspy/vosk-models/resolve/main/ru/vosk-model-small-ru-0.22.zip",
		"https://github.com/ankrivtpleytop/visual-winda/releases/download/modules/vosk-model-small-ru-0.22.zip",
		VoiceService.OurServer + "vosk-model-small-ru-0.22.zip",
		"https://alphacephei.com/vosk/models/vosk-model-small-ru-0.22.zip"
	};

	private const string ModelSha = "961d5ff98a17f4aa6de69864d0aa71fa5bac682301d2b5d17a3f24c5c99a46d4";

	private const long ModelSize = 46236750L;

	private static CancellationTokenSource _cts;

	private static string _runName = "";

	private static string _runMic = "";

	private static string _runMine = "";

	private static bool _hooked;

	private static volatile bool _cancel;

	private static bool _quietReset;

	private static double _lv;

	private static DateTime _lvAt;

	private static readonly PropertyKey Enumerator = new PropertyKey(new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), 24);

	private static DateTime _toldNoModel;

	public const string NameHead = "^\\W*(?:(?:эй|ей|э|хей|хэй|ой|а|ну|и|hey)\\W+)?(?:эй)?(?:винд\\w{0,3}|венд\\w{0,3}|вин\\W?да|винт\\w?|вента|вид[аеу]|инда|[vw][ie]nd\\w{0,3})(?:\\W+|$)|^\\W*[вВ][иеИЕ]нд[а-я]?(?=(?:открой|запусти|включи|выключи)(?!\\w))";

	private static string Dir => Path.Combine(VoiceService.ModelsDir, "wake");

	private static string LibDir => Path.Combine(Dir, "lib");

	private static string ModelDir => Path.Combine(Dir, "ru");

	public static bool Ready
	{
		get
		{
			if (File.Exists(Path.Combine(ModelDir, "am", "final.mdl")))
			{
				return WakeEngine.LibFiles.All(((string Name, string Sha) f) => File.Exists(Path.Combine(LibDir, f.Name)));
			}
			return false;
		}
	}

	public static string Status { get; private set; } = "";


	public static bool Running => _cts != null;

	private static bool Wanted
	{
		get
		{
			if (Settings.Current.WakeWord && Pro.Has && Ready)
			{
				return !App.TestMode;
			}
			return false;
		}
	}

	public static event Action StatusChanged;

	public static void Start()
	{
		if (!_hooked)
		{
			_hooked = true;
			Settings.Changed += Sync;
		}
		Sync();
	}

	private static void Sync()
	{
		Settings current = Settings.Current;
		if (!Wanted)
		{
			if (_cts != null)
			{
				Stop();
				Say("");
			}
			return;
		}
		string[] mine = MyCommands.Spoken();
		string text = string.Join("|", mine);
		if (_cts == null || !(_runName == current.WakeName) || !(_runMic == (current.MicId ?? "")) || !(_runMine == text))
		{
			Stop();
			_runName = current.WakeName;
			_runMic = current.MicId ?? "";
			_runMine = text;
			CancellationTokenSource c = (_cts = new CancellationTokenSource());
			string name = current.WakeName;
			Thread thread = new Thread((ThreadStart)delegate
			{
				Run(name, mine, c.Token);
			});
			thread.IsBackground = true;
			thread.Name = "wake";
			thread.Priority = ThreadPriority.BelowNormal;
			thread.Start();
		}
	}

	private static void Stop()
	{
		try
		{
			_cts?.Cancel();
		}
		catch
		{
		}
		_cts = null;
	}

	private static void Ui(Action a)
	{
		Application.Current?.Dispatcher.BeginInvoke((Action)delegate
		{
			try
			{
				a();
			}
			catch (Exception ex)
			{
				Log.Write("wake ui: " + ex.Message);
			}
		});
	}

	private static void Say(string t)
	{
		if (!(Status == t))
		{
			Status = t;
			Ui(delegate
			{
				WakeWord.StatusChanged?.Invoke();
			});
		}
	}

	private static void Run(string name, string[] mine, CancellationToken ct)
	{
		WakeEngine e = null;
		EchoMic now = null;
		try
		{
			Say("Запускаю…");
			e = new WakeEngine(LibDir, ModelDir, name, mine);
			bool said = false;
			bool spoke = false;
			DateTime wokeAt = default(DateTime);
			bool cue = false;
			e.Woke += delegate
			{
				Log.Write($"wake: name (music -{now?.Removed ?? 0.0:0} dB)");
				said = true;
				spoke = false;
				cue = true;
				wokeAt = DateTime.UtcNow;
				Ui(OnWoke);
			};
			e.Speaking += delegate
			{
				spoke = true;
			};
			int skips = 0;
			e.Skipped += delegate(string why)
			{
				if (skips++ < 200)
				{
					Log.Write("wake: skipped, " + why);
				}
			};
			e.Done += delegate(string cmd, short[] pcm)
			{
				Log.Write("wake: " + ((cmd != null) ? "command" : ((pcm != null) ? "other" : "silence")));
				said = false;
				cue = false;
				bool ready = pcm == null || (VoiceService.ModelReady && ScreenRecorder.WhisperFfmpeg() != null);
				bool ask = ready || e.IsAsk(pcm);
				Ui(delegate
				{
					OnDone(cmd, pcm, ready, ask);
				});
			};
			while (!ct.IsCancellationRequested)
			{
				while (SleepTime.Away)
				{
					Say("");
					if (ct.WaitHandle.WaitOne(1000))
					{
						return;
					}
				}
				string why2;
				MMDevice mMDevice = PickMic(out why2);
				if (mMDevice == null)
				{
					Say(why2);
					if (ct.WaitHandle.WaitOne(5000))
					{
						break;
					}
					continue;
				}
				CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
				try
				{
					string iD = mMDevice.ID;
					MMDevice mMDevice2 = Speakers();
					string text = mMDevice2?.ID ?? "";
					EchoMic echoMic;
					try
					{
						echoMic = new EchoMic(mMDevice, mMDevice2);
					}
					catch (Exception ex2)
					{
						if (Status != "Микрофон недоступен")
						{
							Log.Write("wake mic: " + ex2.Message);
						}
						Say("Микрофон недоступен");
						if (ct.WaitHandle.WaitOne(8000))
						{
							break;
						}
						goto end_IL_0127;
					}
					using (echoMic)
					{
						echoMic.Stopped += delegate(Exception ex)
						{
							if (ex != null)
							{
								Log.Write("wake mic: " + ex.Message);
							}
							try
							{
								stop.Cancel();
							}
							catch
							{
							}
						};
						BlockingCollection<short[]> @out = echoMic.Out;
						bool hasSpeakers = echoMic.HasSpeakers;
						now = echoMic;
						Say("Слушаю имя");
						Log.Write("wake: listening");
						double num = ThreadCpu();
						long tickCount = Environment.TickCount64;
						bool flag = false;
						long num2 = tickCount;
						bool flag2 = false;
						DateTime dateTime = DateTime.UtcNow.AddSeconds(10.0);
						long tickCount2 = Environment.TickCount64;
						try
						{
							while (!stop.IsCancellationRequested)
							{
								if (@out.TryTake(out var item, 500, stop.Token))
								{
									tickCount2 = Environment.TickCount64;
									if (Hub.Voice.Listening || Hub.Voice.Busy)
									{
										if (said || !_quietReset)
										{
											e.Cancel();
											said = false;
											cue = false;
											_quietReset = true;
										}
										continue;
									}
									_quietReset = false;
									if (_cancel)
									{
										_cancel = false;
										e.Cancel();
										said = false;
										cue = false;
									}
									e.Playing = echoMic.Playing;
									e.Feed(item, item.Length);
									if (Array.Exists(item, (short x) => (x > 200 || x < -200) ? true : false))
									{
										num2 = Environment.TickCount64;
										if (flag2)
										{
											flag2 = false;
											Log.Write("wake: mic has sound");
										}
									}
									else if (!flag2 && Environment.TickCount64 - num2 > 120000)
									{
										flag2 = true;
										Log.Write("wake: mic quiet for 2 min");
									}
									if (!flag && Environment.TickCount64 - tickCount > 60000)
									{
										flag = true;
										Log.Write($"wake: load {(ThreadCpu() - num) / (double)(Environment.TickCount64 - tickCount) * 100.0:0.0}% of a core, music -{echoMic.Removed:0} dB, gain x{e.Gain:0}");
									}
									if (said)
									{
										Level(item, e.Gain);
									}
									if (cue && !spoke && (DateTime.UtcNow - wokeAt).TotalMilliseconds > 450.0)
									{
										cue = false;
										VoiceService.PlayCue();
									}
								}
								if (Environment.TickCount64 - tickCount2 > 5000)
								{
									Log.Write("wake: no sound data, restart");
									break;
								}
								if (DateTime.UtcNow > dateTime)
								{
									dateTime = DateTime.UtcNow.AddSeconds(10.0);
									if (!e.Commanding && SleepTime.Away)
									{
										Log.Write("wake: idle, mic released");
										break;
									}
									if (!e.Commanding && (PickMic(out var _)?.ID != iD || (Speakers()?.ID ?? "") != text || (hasSpeakers && !echoMic.HasSpeakers)))
									{
										break;
									}
								}
							}
						}
						catch (OperationCanceledException)
						{
						}
						if (said)
						{
							e.Cancel();
							said = false;
							Ui(HideListening);
						}
						if (ct.WaitHandle.WaitOne(700))
						{
							break;
						}
					}
					end_IL_0127:;
				}
				finally
				{
					if (stop != null)
					{
						((IDisposable)stop).Dispose();
					}
				}
			}
		}
		catch (Exception ex4)
		{
			Log.Write("wake: " + ex4.Message);
			if (!ct.IsCancellationRequested)
			{
				Say("Не запустилось");
			}
		}
		finally
		{
			try
			{
				e?.Dispose();
			}
			catch
			{
			}
		}
	}

	private static double ThreadCpu()
	{
		if (!GetThreadTimes(GetCurrentThread(), out var _, out var _, out var k, out var u))
		{
			return 0.0;
		}
		return (double)(k + u) / 10000.0;
	}

	[DllImport("kernel32.dll")]
	private static extern IntPtr GetCurrentThread();

	[DllImport("kernel32.dll")]
	private static extern bool GetThreadTimes(IntPtr t, out long c, out long e, out long k, out long u);

	private static void Level(short[] b, double gain = 1.0)
	{
		double num = 0.0;
		foreach (short num2 in b)
		{
			num += (double)num2 * (double)num2;
		}
		_lv = Math.Max(_lv * 0.6, Math.Sqrt(num / (double)b.Length) * gain / 32768.0);
		if (!((DateTime.UtcNow - _lvAt).TotalMilliseconds < 60.0))
		{
			_lvAt = DateTime.UtcNow;
			double v = Math.Clamp(_lv * 14.0, 0.0, 1.0);
			Ui(delegate
			{
				Hub.Island?.VoiceLevel(v);
			});
		}
	}

	private static MMDevice PickMic(out string why)
	{
		why = "Микрофон не найден";
		try
		{
			using MMDeviceEnumerator mMDeviceEnumerator = new MMDeviceEnumerator();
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
			if (!mMDeviceEnumerator.HasDefaultAudioEndpoint(DataFlow.Capture, Role.Console))
			{
				return null;
			}
			MMDevice defaultAudioEndpoint = mMDeviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Console);
			if (!IsBluetooth(defaultAudioEndpoint))
			{
				return defaultAudioEndpoint;
			}
			foreach (MMDevice item in mMDeviceEnumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
			{
				if (!IsBluetooth(item))
				{
					return item;
				}
			}
			why = "Нужен другой микрофон: с Bluetooth испортится звук в наушниках";
		}
		catch (Exception ex)
		{
			Log.Write("wake pick: " + ex.Message);
		}
		return null;
	}

	private static MMDevice Speakers()
	{
		try
		{
			using MMDeviceEnumerator mMDeviceEnumerator = new MMDeviceEnumerator();
			return mMDeviceEnumerator.HasDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia) ? mMDeviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia) : null;
		}
		catch (Exception ex)
		{
			Log.Write("wake speakers: " + ex.Message);
			return null;
		}
	}

	private static bool IsBluetooth(MMDevice d)
	{
		try
		{
			return d.Properties.Contains(Enumerator) && ((d.Properties[Enumerator].Value as string) ?? "").StartsWith("BTH", StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return false;
		}
	}

	private static void OnWoke()
	{
		if (Wanted)
		{
			IslandWindow island = Hub.Island;
			if (island == null || !island.IsOpen)
			{
				Hub.Island?.VoiceListening(on: true);
			}
		}
	}

	private static void HideListening()
	{
		Hub.Island?.VoiceHide();
	}

	private static void TellNoModule()
	{
		IslandWindow island = Hub.Island;
		if (island.IsOpen || island.InGame || island.FullscreenNow || (DateTime.Now - _toldNoModel).TotalMinutes < 5.0)
		{
			return;
		}
		_toldNoModel = DateTime.Now;
		Log.Write("wake: no command module");
		if (ScreenRecorder.Installing)
		{
			island.ShowActivity("\ue720", "#FF9F0A", Loc.T("Ещё скачиваю модуль"), Loc.T("Пока понимаю только простые команды"), null, 4.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			return;
		}
		bool model = VoiceService.ModelReady;
		island.ShowActivity("\ue720", "#FF9F0A", Loc.T("Понимаю только простые команды"), Loc.T(model ? "Нажмите: докачаю модуль для остальных" : "Нажмите: покажу, где скачать модуль"), delegate
		{
			if (model)
			{
				VoiceService.PrepareModule();
			}
			else
			{
				Hub.Island.OpenSettings("voice");
			}
		}, 6.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
	}

	private static void OnDone(string cmd, short[] pcm, bool ready = true, bool ask = true)
	{
		if (!Wanted)
		{
			HideListening();
			return;
		}
		if (cmd != null)
		{
			HideListening();
			VoiceCommands.Execute(cmd);
			return;
		}
		if (pcm == null)
		{
			HideListening();
			return;
		}
		if (!ready)
		{
			HideListening();
			if (ask)
			{
				TellNoModule();
			}
			return;
		}
		Hub.Voice.Recognize(pcm, 16000, delegate(string t)
		{
			HideListening();
			t = Regex.Replace(t ?? "", "^\\W*(?:(?:эй|ей|э|хей|хэй|ой|а|ну|и|hey)\\W+)?(?:эй)?(?:винд\\w{0,3}|венд\\w{0,3}|вин\\W?да|винт\\w?|вента|вид[аеу]|инда|[vw][ie]nd\\w{0,3})(?:\\W+|$)|^\\W*[вВ][иеИЕ]нд[а-я]?(?=(?:открой|запусти|включи|выключи)(?!\\w))", "", RegexOptions.IgnoreCase).Trim(' ', '.', ',', '!', '?');
			if (t.Length > 0)
			{
				VoiceCommands.Execute(t, quiet: true);
			}
			else
			{
				VoiceCommands.Missed("Не расслышал", "Скажите ещё раз, чуть громче");
			}
		});
	}

	public static void DebugFeed(string wav)
	{
		Thread thread = new Thread((ThreadStart)delegate
		{
			try
			{
				using WakeEngine wakeEngine = new WakeEngine(LibDir, ModelDir, Settings.Current.WakeName, MyCommands.Spoken());
				wakeEngine.Woke += delegate
				{
					Log.Write("wake debug: name");
					Ui(OnWoke);
				};
				wakeEngine.Done += delegate(string c, short[] p)
				{
					Log.Write("wake debug: " + (c ?? ((p == null) ? "silence" : "other")));
					Ui(delegate
					{
						OnDone(c, p);
					});
				};
				using WaveFileReader waveFileReader = new WaveFileReader(wav);
				byte[] array = new byte[3200];
				short[] array2 = new short[1600];
				int num;
				while ((num = waveFileReader.Read(array, 0, array.Length)) > 0)
				{
					Buffer.BlockCopy(array, 0, array2, 0, num);
					wakeEngine.Feed(array2, num / 2);
					Level(array2);
					Thread.Sleep(100);
				}
				Array.Clear(array2);
				for (int i = 0; i < 55; i++)
				{
					wakeEngine.Feed(array2, 1600);
					Thread.Sleep(100);
				}
			}
			catch (Exception ex)
			{
				Log.Write("wake debug: " + ex);
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	public static async Task<bool> Download(IProgress<double> progress)
	{
		if (Ready)
		{
			progress?.Report(1.0);
			return true;
		}
		Directory.CreateDirectory(Dir);
		string lib = Path.Combine(Dir, "lib.zip");
		string model = Path.Combine(Dir, "ru.zip");
		if (!(await VoiceService.Download(new string[3]
		{
			"https://files.pythonhosted.org/packages/c0/4c/deb0861f7da9696f8a255f1731bb73e9412cca29c4b3888a3fcb2a930a59/vosk-0.3.45-py3-none-win_amd64.whl",
			"https://github.com/ankrivtpleytop/visual-winda/releases/download/modules/vosk-0.3.45-py3-none-win_amd64.whl",
			VoiceService.OurServer + "vosk-0.3.45-py3-none-win_amd64.whl"
		}, lib, 13997596L, "6994ddc68556c7e5730c3b6f6bad13320e3519b13ce3ed2aa25a86724e7c10ac", new Progress<double>(delegate(double v)
		{
			progress?.Report(v * 0.23238562264791585);
		}))))
		{
			return false;
		}
		if (!(await VoiceService.Download(ModelUrls, model, 46236750L, "961d5ff98a17f4aa6de69864d0aa71fa5bac682301d2b5d17a3f24c5c99a46d4", new Progress<double>(delegate(double v)
		{
			progress?.Report(Math.Min(0.99, 0.23238562264791585 + v * 0.7676143773520842));
		}))))
		{
			return false;
		}
		try
		{
			await Task.Run(delegate
			{
				HashSet<string> names = WakeEngine.LibFiles.Select(((string Name, string Sha) f) => f.Name).ToHashSet();
				Unpack(lib, LibDir, (string n) => (!n.StartsWith("vosk/") || !names.Contains(n.Substring(5))) ? null : n.Substring(5));
				Unpack(model, ModelDir, (string n) => (!n.Contains('/') || n.EndsWith("am/final.mdl")) ? null : n.Substring(n.IndexOf('/') + 1));
				Unpack(model, ModelDir, (string n) => (!n.EndsWith("am/final.mdl")) ? null : "am/final.mdl");
				File.Delete(lib);
				File.Delete(model);
			});
			progress?.Report(1.0);
			return Ready;
		}
		catch (Exception ex)
		{
			Log.Write("wake unpack: " + ex.Message);
			VoiceService.LastDownloadError = ex.Message;
			return false;
		}
		static void Unpack(string zip, string to, Func<string, string> map)
		{
			ReadOnlySpan<char> readOnlySpan = Path.GetFullPath(to);
			char reference = Path.DirectorySeparatorChar;
			string text = string.Concat(readOnlySpan, new ReadOnlySpan<char>(ref reference));
			using ZipArchive zipArchive = ZipFile.OpenRead(zip);
			foreach (ZipArchiveEntry entry in zipArchive.Entries)
			{
				string text2 = (entry.FullName.EndsWith('/') ? null : map(entry.FullName));
				if (text2 != null)
				{
					string fullPath = Path.GetFullPath(Path.Combine(text, text2));
					if (fullPath.StartsWith(text, StringComparison.OrdinalIgnoreCase))
					{
						Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
						entry.ExtractToFile(fullPath, overwrite: true);
					}
				}
			}
		}
	}
}
