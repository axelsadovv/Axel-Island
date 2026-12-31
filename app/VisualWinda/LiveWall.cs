using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Threading;
using Microsoft.Win32;
using Windows.Foundation;
using Windows.Media.Core;
using Windows.Media.MediaProperties;
using Windows.Media.Playback;
using Windows.Media.Transcoding;
using Windows.Storage;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;
using WinRT;

namespace VisualWinda;

public static class LiveWall
{
	private sealed class Deck
	{
		public MediaPlayer P;

		public MediaPlayerSurface S;

		public CompositionSurfaceBrush B;
	}

	private sealed class Pane
	{
		public IntPtr Hwnd;

		public DesktopWindowTarget Target;
	}

	private struct Mon
	{
		public IntPtr H;

		public int L;

		public int T;

		public int R;

		public int B;
	}

	private delegate int CreateTarget(IntPtr self, IntPtr hwnd, int topmost, out IntPtr target);

	private delegate IntPtr WndProc(IntPtr h, uint m, IntPtr w, IntPtr l);

	private delegate bool EnumProc(IntPtr h, IntPtr l);

	private delegate bool MonProc(IntPtr m, IntPtr dc, ref RECT r, IntPtr l);

	private struct QueueOptions
	{
		public int Size;

		public int Thread;

		public int Apartment;
	}

	private struct RECT
	{
		public int L;

		public int T;

		public int R;

		public int B;
	}

	private struct POINT
	{
		public int X;

		public int Y;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct WNDCLASS
	{
		public uint style;

		public WndProc lpfnWndProc;

		public int cbClsExtra;

		public int cbWndExtra;

		public IntPtr hInstance;

		public IntPtr hIcon;

		public IntPtr hCursor;

		public IntPtr hbrBackground;

		public string lpszMenuName;

		public string lpszClassName;
	}

	public static readonly string[] Exts = new string[7] { ".mp4", ".m4v", ".mov", ".mkv", ".avi", ".wmv", ".webm" };

	private static Dispatcher _d;

	private static readonly object Gate = new object();

	private static bool _blockLocked;

	private static string _path = "";

	private static object _queue;

	private static Compositor _comp;

	private static readonly Deck[] _decks = new Deck[2];

	private static int _cur;

	private static DispatcherTimer _timer;

	private static string _screens = "";

	private static bool _paused;

	private static int _turn;

	private static readonly List<Pane> _panes = new List<Pane>();

	private static WndProc _proc;

	private static string _cls;

	public static string Problem { get; private set; }

	public static bool Playing { get; private set; }

	public static bool Preparing { get; private set; }

	public static event Action Changed;

	public static void Start()
	{
		if (App.TestMode)
		{
			return;
		}
		Settings.Changed += Sync;
		SystemEvents.SessionSwitch += delegate(object s, SessionSwitchEventArgs e)
		{
			if (e.Reason == SessionSwitchReason.SessionLock)
			{
				_blockLocked = true;
			}
			else if (e.Reason == SessionSwitchReason.SessionUnlock)
			{
				_blockLocked = false;
			}
		};
		Sync();
	}

	public static void Sync()
	{
		Settings current = Settings.Current;
		string want = ((current.WallMode == "video" && Pro.Has) ? (current.WallVideo ?? "") : "");
		if (!(want == "") || _d != null)
		{
			Run(delegate
			{
				Apply(want, force: false);
			});
		}
	}

	public static void Retry()
	{
		string p = Settings.Current.WallVideo ?? "";
		if (p != "" && Pro.Has)
		{
			Run(delegate
			{
				Apply(p, force: true);
			});
		}
	}

	public static void Stop()
	{
		Dispatcher d = _d;
		if (d != null)
		{
			try
			{
				d.Invoke(new Action(Teardown), TimeSpan.FromSeconds(2L));
				d.BeginInvokeShutdown(DispatcherPriority.Send);
			}
			catch
			{
			}
			_d = null;
		}
	}

	private static void Run(Action a)
	{
		lock (Gate)
		{
			if (_d == null)
			{
				ManualResetEventSlim ready = new ManualResetEventSlim();
				Thread thread = new Thread((ThreadStart)delegate
				{
					_d = Dispatcher.CurrentDispatcher;
					ready.Set();
					Dispatcher.Run();
				});
				thread.IsBackground = true;
				thread.Name = "LiveWall";
				thread.SetApartmentState(ApartmentState.STA);
				thread.Start();
				ready.Wait();
			}
		}
		_d.BeginInvoke((Action)delegate
		{
			try
			{
				a();
			}
			catch (Exception ex)
			{
				Fail("Не получилось показать видео", ex.ToString());
			}
		});
	}

	private static async void Apply(string path, bool force)
	{
		if (path != "")
		{
			path = Path.GetFullPath(path);
		}
		if (path == _path && !force)
		{
			return;
		}
		int turn = ++_turn;
		Teardown();
		_path = path;
		SetProblem(null);
		if (path == "")
		{
			return;
		}
		if (!File.Exists(path))
		{
			Fail("Видео не нашлось: файл перенесли или удалили", "нет файла");
			return;
		}
		Preparing = true;
		LiveWall.Changed?.Invoke();
		string file;
		try
		{
			string text = ((!LiveWallLibrary.IsAnim(path)) ? (await Silent(path)) : (await Task.Run(() => LiveWallLibrary.Import(path))));
			file = text;
		}
		catch (Exception ex)
		{
			if (turn == _turn && _d != null)
			{
				Fail((ex is LiveWallLibrary.WallError) ? ex.Message : "Не получилось подготовить GIF", ex.Message);
			}
			return;
		}
		finally
		{
			Preparing = false;
			LiveWall.Changed?.Invoke();
		}
		if (turn != _turn || _d == null)
		{
			return;
		}
		try
		{
			Open(file);
		}
		catch (Exception ex2)
		{
			Fail("Не получилось показать видео", ex2.ToString());
		}
	}

	private static void Open(string file)
	{
		if (_queue == null)
		{
			QueueOptions o = default(QueueOptions);
			o.Size = Marshal.SizeOf<QueueOptions>();
			o.Thread = 2;
			o.Apartment = 0;
			Marshal.ThrowExceptionForHR(CreateDispatcherQueueController(o, out var q));
			_queue = q;
		}
		if ((object)_comp == null)
		{
			_comp = new Compositor();
		}
		_cur = 0;
		for (int i = 0; i < 2; i++)
		{
			_decks[i] = MakeDeck(file, i == 0);
		}
		BuildPanes();
		_timer = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(700L)
		};
		_timer.Tick += delegate
		{
			try
			{
				Tick();
			}
			catch (Exception ex)
			{
				Log.Write("live wall tick: " + ex.Message);
			}
		};
		_timer.Start();
	}

	private static async Task<string> Silent(string path)
	{
		string tmp = null;
		string fail = null;
		bool mark = false;
		try
		{
			FileInfo fileInfo = new FileInfo(path);
			if (fileInfo.Length > 2147483648u)
			{
				return path;
			}
			string text = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(path.ToLowerInvariant() + fileInfo.Length + fileInfo.LastWriteTimeUtc.Ticks))).Substring(0, 16);
			string done = Path.Combine(Wallpapers.Dir, "live-" + text + ".mp4");
			if (File.Exists(done))
			{
				return done;
			}
			fail = Path.Combine(Wallpapers.Dir, "live-" + text + ".fail");
			if (File.Exists(fail))
			{
				return path;
			}
			CleanParts();
			try
			{
				if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Wallpapers.Dir))).AvailableFreeSpace < fileInfo.Length + 524288000)
				{
					Log.Write("live wall: мало места для копии без звука");
					return path;
				}
			}
			catch
			{
			}
			StorageFile src = await StorageFile.GetFileFromPathAsync(path);
			MediaEncodingProfile prof = await MediaEncodingProfile.CreateFromFileAsync(src);
			if (prof.Audio == null || prof.Video == null)
			{
				return path;
			}
			prof.Audio = null;
			Directory.CreateDirectory(Wallpapers.Dir);
			tmp = done + ".part";
			using (File.Create(tmp))
			{
			}
			StorageFile destination = await StorageFile.GetFileFromPathAsync(tmp);
			PrepareTranscodeResult prepareTranscodeResult = await new MediaTranscoder().PrepareFileTranscodeAsync(src, destination, prof);
			mark = true;
			if (!prepareTranscodeResult.CanTranscode)
			{
				Log.Write("live wall: без звука не вышло · " + prepareTranscodeResult.FailureReason);
				MarkFail(fail);
				return path;
			}
			Stopwatch sw = Stopwatch.StartNew();
			IAsyncActionWithProgress<double> source = prepareTranscodeResult.TranscodeAsync();
			using (CancellationTokenSource stop = new CancellationTokenSource(TimeSpan.FromSeconds(40L)))
			{
				await source.AsTask(stop.Token);
			}
			File.Move(tmp, done, overwrite: true);
			Log.Write($"live wall: копия без звука за {sw.Elapsed.TotalSeconds:0.0} с");
			string[] files = Directory.GetFiles(Wallpapers.Dir, "live-*.mp4");
			foreach (string text2 in files)
			{
				if (text2 != done)
				{
					try
					{
						File.Delete(text2);
					}
					catch
					{
					}
				}
			}
			return done;
		}
		catch (Exception ex)
		{
			Log.Write("live wall: без звука не вышло · " + ex.Message);
			if (mark)
			{
				MarkFail(fail);
			}
			return path;
		}
		finally
		{
			try
			{
				if (tmp != null && File.Exists(tmp))
				{
					File.Delete(tmp);
				}
			}
			catch
			{
			}
		}
	}

	private static void MarkFail(string f)
	{
		try
		{
			if (f != null)
			{
				File.WriteAllText(f, DateTime.Now.ToString("s"));
			}
		}
		catch
		{
		}
	}

	private static void CleanParts()
	{
		try
		{
			if (!Directory.Exists(Wallpapers.Dir))
			{
				return;
			}
			DateTime dateTime = Process.GetCurrentProcess().StartTime.ToUniversalTime();
			FileInfo[] files = new DirectoryInfo(Wallpapers.Dir).GetFiles("live-*.part");
			foreach (FileInfo fileInfo in files)
			{
				if (fileInfo.CreationTimeUtc < dateTime)
				{
					try
					{
						fileInfo.Delete();
					}
					catch
					{
					}
				}
			}
		}
		catch
		{
		}
	}

	private static Deck MakeDeck(string file, bool first)
	{
		Deck d = new Deck
		{
			P = new MediaPlayer
			{
				IsMuted = true,
				AutoPlay = first
			}
		};
		d.P.CommandManager.IsEnabled = false;
		d.P.MediaFailed += delegate(MediaPlayer p, MediaPlayerFailedEventArgs e)
		{
			string why = e.Error.ToString() + " " + e.ExtendedErrorCode?.Message;
			_d?.BeginInvoke((Action)delegate
			{
				if (Mine())
				{
					Fail("Windows не умеет играть такое видео. Подойдёт MP4 (H.264)", why);
				}
			});
		};
		d.P.MediaOpened += delegate(MediaPlayer p, object e)
		{
			_d?.BeginInvoke((Action)delegate
			{
				if (Mine())
				{
					MediaPlaybackSession playbackSession = p.PlaybackSession;
					if (playbackSession.NaturalVideoWidth == 0)
					{
						Fail("В этом файле нет видео, которое Windows умеет играть. Подойдёт MP4 (H.264)", "нет картинки");
					}
					else
					{
						p.SetSurfaceSize(new Size(playbackSession.NaturalVideoWidth, playbackSession.NaturalVideoHeight));
						if (first)
						{
							Log.Write($"live wall: играет {playbackSession.NaturalVideoWidth}x{playbackSession.NaturalVideoHeight}, {playbackSession.NaturalDuration.TotalSeconds:0} с");
							Playing = true;
							LiveWall.Changed?.Invoke();
						}
					}
				}
			});
		};
		d.P.MediaEnded += delegate
		{
			_d?.BeginInvoke(DispatcherPriority.Send, (Action)delegate
			{
				if (Mine() && _decks[_cur] == d)
				{
					NextRound();
				}
			});
		};
		d.P.Source = MediaSource.CreateFromUri(new Uri(file));
		d.S = d.P.GetSurface(_comp);
		d.B = _comp.CreateSurfaceBrush(d.S.CompositionSurface);
		d.B.Stretch = CompositionStretch.UniformToFill;
		return d;
		bool Mine()
		{
			if (_decks[0] != d)
			{
				return _decks[1] == d;
			}
			return true;
		}
	}

	private static void NextRound()
	{
		Deck deck = _decks[_cur];
		_cur = 1 - _cur;
		if (!_paused)
		{
			_decks[_cur].P.Play();
		}
		foreach (Pane pane in _panes)
		{
			if (pane.Target.Root is SpriteVisual spriteVisual)
			{
				spriteVisual.Brush = _decks[_cur].B;
			}
		}
		deck.P.Pause();
		deck.P.PlaybackSession.Position = TimeSpan.Zero;
	}

	private static void BuildPanes()
	{
		ClosePanes();
		IntPtr after;
		IntPtr intPtr = Host(out after);
		if (intPtr == IntPtr.Zero)
		{
			Log.Write("live wall: нет рабочего стола");
			return;
		}
		List<Mon> list = Monitors();
		_screens = Sig(list);
		foreach (Mon item in list)
		{
			IntPtr intPtr2 = CreateWindowEx(136839296u, ClassName(), "Visual Winda обои", 2147483648u, 0, 0, 1, 1, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
			if (intPtr2 == IntPtr.Zero)
			{
				Log.Write("live wall: окно " + Marshal.GetLastWin32Error());
				continue;
			}
			SetLayeredWindowAttributes(intPtr2, 0u, byte.MaxValue, 2u);
			SetWindowLong(intPtr2, -16, 1073741824);
			if (SetParent(intPtr2, intPtr) == IntPtr.Zero)
			{
				Log.Write("live wall: стол не принял окно " + Marshal.GetLastWin32Error());
			}
			POINT pOINT = default(POINT);
			pOINT.X = item.L;
			pOINT.Y = item.T;
			POINT p = pOINT;
			ScreenToClient(intPtr, ref p);
			SetWindowPos(intPtr2, after, p.X, p.Y, item.R - item.L, item.B - item.T, 80u);
			Pane pane = new Pane
			{
				Hwnd = intPtr2,
				Target = MakeTarget(intPtr2)
			};
			SpriteVisual spriteVisual = _comp.CreateSpriteVisual();
			spriteVisual.Size = new Vector2(item.R - item.L, item.B - item.T);
			spriteVisual.Brush = _decks[_cur].B;
			pane.Target.Root = spriteVisual;
			_panes.Add(pane);
		}
	}

	private static void Tick()
	{
		if (_panes.Count == 0 || _panes.Any((Pane p) => !IsWindow(p.Hwnd)) || (Sig(Monitors()) != _screens && !GameGuard.Anywhere))
		{
			BuildPanes();
		}
		bool flag = (!App.TestMode || !(Environment.GetEnvironmentVariable("VW_LIVEPLAY") == "1")) && (_blockLocked || Hidden() || (Settings.Current.WallVideoBattery && OnBattery()));
		if (flag != _paused)
		{
			_paused = flag;
			MediaPlayer mediaPlayer = _decks[_cur]?.P;
			if (flag)
			{
				mediaPlayer?.Pause();
			}
			else
			{
				mediaPlayer?.Play();
			}
		}
	}

	private static void ClosePanes()
	{
		foreach (Pane pane in _panes)
		{
			try
			{
				pane.Target.Root = null;
				pane.Target.Dispose();
			}
			catch
			{
			}
			if (IsWindow(pane.Hwnd))
			{
				DestroyWindow(pane.Hwnd);
			}
		}
		bool num = _panes.Count > 0;
		_panes.Clear();
		if (num)
		{
			IntPtr after;
			IntPtr intPtr = Host(out after);
			if (intPtr != IntPtr.Zero)
			{
				RedrawWindow(intPtr, IntPtr.Zero, IntPtr.Zero, 133u);
			}
		}
	}

	private static void Teardown()
	{
		_timer?.Stop();
		_timer = null;
		ClosePanes();
		for (int i = 0; i < 2; i++)
		{
			Deck deck = _decks[i];
			_decks[i] = null;
			if (deck != null)
			{
				try
				{
					deck.B?.Dispose();
					deck.S?.Dispose();
					deck.P.Source = null;
					deck.P.Dispose();
				}
				catch
				{
				}
			}
		}
		_paused = false;
		if (Playing)
		{
			Playing = false;
			LiveWall.Changed?.Invoke();
		}
	}

	private static void Fail(string text, string why)
	{
		Log.Write("live wall: " + text + " · " + why);
		Teardown();
		SetProblem(text);
	}

	private static void SetProblem(string t)
	{
		if (!(Problem == t))
		{
			Problem = t;
			LiveWall.Changed?.Invoke();
		}
	}

	private static bool Hidden()
	{
		List<Mon> left = Monitors();
		EnumWindows(delegate(IntPtr h, IntPtr l)
		{
			if (!IsWindowVisible(h) || IsIconic(h))
			{
				return true;
			}
			if (((uint)GetWindowLong(h, -20) & 0x80800A0u) != 0)
			{
				return true;
			}
			if (DwmGetWindowAttribute(h, 14, out var v, 4) == 0 && v != 0)
			{
				return true;
			}
			StringBuilder stringBuilder = new StringBuilder(64);
			GetClassName(h, stringBuilder, 64);
			switch (stringBuilder.ToString())
			{
			case "Progman":
			case "WorkerW":
			case "Shell_TrayWnd":
			case "Shell_SecondaryTrayWnd":
				return true;
			default:
			{
				if (!GetWindowRect(h, out var r))
				{
					return true;
				}
				if (IsZoomed(h))
				{
					IntPtr i = MonitorFromWindow(h, 2u);
					left.RemoveAll((Mon x) => x.H == i);
				}
				else
				{
					left.RemoveAll((Mon x) => r.L <= x.L && r.T <= x.T && r.R >= x.R && r.B >= x.B);
				}
				return left.Count > 0;
			}
			}
		}, IntPtr.Zero);
		return left.Count == 0;
	}

	private static bool OnBattery()
	{
		return SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline;
	}

	private static IntPtr Host(out IntPtr after)
	{
		after = IntPtr.Zero;
		IntPtr intPtr = FindWindow("Progman", null);
		if (intPtr == IntPtr.Zero)
		{
			return IntPtr.Zero;
		}
		SendMessageTimeout(intPtr, 1324u, (IntPtr)13, (IntPtr)1, 0u, 1000u, out var _);
		IntPtr intPtr2 = FindWindowEx(intPtr, IntPtr.Zero, "WorkerW", null);
		if (intPtr2 != IntPtr.Zero)
		{
			return intPtr2;
		}
		IntPtr intPtr3 = FindWindowEx(intPtr, IntPtr.Zero, "SHELLDLL_DefView", null);
		IntPtr found = IntPtr.Zero;
		EnumWindows(delegate(IntPtr h, IntPtr l)
		{
			if (FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) == IntPtr.Zero)
			{
				return true;
			}
			IntPtr intPtr4 = FindWindowEx(IntPtr.Zero, h, "WorkerW", null);
			if (intPtr4 != IntPtr.Zero)
			{
				found = intPtr4;
			}
			return true;
		}, IntPtr.Zero);
		if (found != IntPtr.Zero)
		{
			return found;
		}
		if (intPtr3 != IntPtr.Zero)
		{
			after = intPtr3;
		}
		return intPtr;
	}

	private static List<Mon> Monitors()
	{
		List<Mon> list = new List<Mon>();
		EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr m, IntPtr dc, ref RECT r, IntPtr l)
		{
			list.Add(new Mon
			{
				H = m,
				L = r.L,
				T = r.T,
				R = r.R,
				B = r.B
			});
			return true;
		}, IntPtr.Zero);
		return list;
	}

	private static string Sig(List<Mon> m)
	{
		return string.Join(";", m.Select((Mon x) => $"{x.L},{x.T},{x.R},{x.B}"));
	}

	private static string ClassName()
	{
		if (_cls != null)
		{
			return _cls;
		}
		_proc = (IntPtr h, uint m, IntPtr w, IntPtr l) => DefWindowProc(h, m, w, l);
		WNDCLASS wNDCLASS = default(WNDCLASS);
		wNDCLASS.lpfnWndProc = _proc;
		wNDCLASS.lpszClassName = "VisualWindaLiveWall";
		WNDCLASS c = wNDCLASS;
		RegisterClass(ref c);
		return _cls = c.lpszClassName;
	}

	private static DesktopWindowTarget MakeTarget(IntPtr hwnd)
	{
		Guid iid = new Guid("29E691FA-4567-4DCA-B319-D0F207EB6807");
		Marshal.ThrowExceptionForHR(Marshal.QueryInterface(((IWinRTObject)_comp).NativeObject.ThisPtr, in iid, out var ppv));
		try
		{
			Marshal.ThrowExceptionForHR(Marshal.GetDelegateForFunctionPointer<CreateTarget>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(ppv), 3 * IntPtr.Size))(ppv, hwnd, 0, out var target));
			try
			{
				return DesktopWindowTarget.FromAbi(target);
			}
			finally
			{
				Marshal.Release(target);
			}
		}
		finally
		{
			Marshal.Release(ppv);
		}
	}

	public static string Report()
	{
		Dispatcher d = _d;
		if (d == null)
		{
			return "выключены";
		}
		return d.Invoke(delegate
		{
			StringBuilder stringBuilder = new StringBuilder();
			foreach (Pane pane in _panes)
			{
				GetWindowRect(pane.Hwnd, out var r);
				StringBuilder stringBuilder2 = new StringBuilder(64);
				GetClassName(GetParent(pane.Hwnd), stringBuilder2, 64);
				StringBuilder stringBuilder3 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(20, 6, stringBuilder3);
				handler.AppendLiteral("окно в ");
				handler.AppendFormatted(stringBuilder2);
				handler.AppendLiteral(" ");
				handler.AppendFormatted(r.L);
				handler.AppendLiteral(",");
				handler.AppendFormatted(r.T);
				handler.AppendLiteral(" ");
				handler.AppendFormatted(r.R - r.L);
				handler.AppendLiteral("x");
				handler.AppendFormatted(r.B - r.T);
				handler.AppendLiteral(" видно=");
				handler.AppendFormatted(IsWindowVisible(pane.Hwnd));
				handler.AppendLiteral("; ");
				stringBuilder3.Append(ref handler);
			}
			return stringBuilder?.ToString() + $"состояние={_decks[_cur]?.P.PlaybackSession?.PlaybackState}, место={_decks[_cur]?.P.PlaybackSession?.Position.TotalSeconds:0.0} с, пауза={_paused}, закрыт={Hidden()}, ошибка={Problem ?? "нет"}";
		});
	}

	public static async Task SelfTest(string video)
	{
		string f = Path.Combine(Path.GetTempPath(), "vw_livewall.txt");
		File.WriteAllText(f, "экран до: " + ExecState() + "\r\n");
		Run(delegate
		{
			Apply(video ?? "", force: true);
		});
		for (int i = 0; i < 6; i++)
		{
			await Task.Delay(3000);
			File.AppendAllText(f, Report() + " · экран: " + ExecState() + "\r\n");
		}
		Stop();
		File.AppendAllText(f, "готово\r\n");
	}

	private static string ExecState()
	{
		CallNtPowerInformation(16, IntPtr.Zero, 0, out var o, 4);
		return o.ToString("X");
	}

	[DllImport("powrprof.dll")]
	private static extern int CallNtPowerInformation(int level, IntPtr i, int il, out uint o, int ol);

	[DllImport("CoreMessaging.dll")]
	private static extern int CreateDispatcherQueueController(QueueOptions o, [MarshalAs(UnmanagedType.IUnknown)] out object q);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern IntPtr CreateWindowEx(uint ex, string cls, string name, uint style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr p);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern ushort RegisterClass(ref WNDCLASS c);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr DefWindowProc(IntPtr h, uint m, IntPtr w, IntPtr l);

	[DllImport("user32.dll")]
	private static extern bool RedrawWindow(IntPtr h, IntPtr r, IntPtr rgn, uint f);

	[DllImport("user32.dll")]
	private static extern bool DestroyWindow(IntPtr h);

	[DllImport("user32.dll")]
	private static extern bool IsWindow(IntPtr h);

	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(IntPtr h);

	[DllImport("user32.dll")]
	private static extern bool IsIconic(IntPtr h);

	[DllImport("user32.dll")]
	private static extern bool IsZoomed(IntPtr h);

	[DllImport("user32.dll")]
	private static extern IntPtr GetParent(IntPtr h);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern IntPtr SetParent(IntPtr h, IntPtr p);

	[DllImport("user32.dll")]
	private static extern int SetWindowLong(IntPtr h, int i, int v);

	[DllImport("user32.dll")]
	private static extern int GetWindowLong(IntPtr h, int i);

	[DllImport("user32.dll")]
	private static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte a, uint f);

	[DllImport("user32.dll")]
	private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);

	[DllImport("user32.dll")]
	private static extern bool ScreenToClient(IntPtr h, ref POINT p);

	[DllImport("user32.dll")]
	private static extern bool GetWindowRect(IntPtr h, out RECT r);

	[DllImport("user32.dll")]
	private static extern bool EnumWindows(EnumProc p, IntPtr l);

	[DllImport("user32.dll")]
	private static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonProc p, IntPtr l);

	[DllImport("user32.dll")]
	private static extern IntPtr MonitorFromWindow(IntPtr h, uint f);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetClassName(IntPtr h, StringBuilder s, int n);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr FindWindow(string c, string n);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr FindWindowEx(IntPtr p, IntPtr after, string c, string n);

	[DllImport("user32.dll")]
	private static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint ms, out IntPtr r);

	[DllImport("dwmapi.dll")]
	private static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int size);
}
