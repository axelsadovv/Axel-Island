using System;
using System.CodeDom.Compiler;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using NAudio.Wave;

namespace VisualWinda;

public partial class App : System.Windows.Application
{

	private Mutex _mutex;

	public static bool TestMode;

	private TrayIcon _tray;

	private bool _gpuMarked;

	private static readonly string RestartTest = Environment.GetEnvironmentVariable("VW_RESTARTTEST");

	public const string TelegramChannel = "https://t.me/visualwinda";

	private bool _up;

	private bool _quitting;

	private static async void SmoothTest()
	{
		StringBuilder sb = new StringBuilder();
		try
		{
			await Task.Delay(3000);
			sb.AppendLine("в покое: " + Perf.DebugThrottle());
			Task<string> move = Hub.Island.DebugFrameShift();
			await Task.Delay(1300);
			sb.AppendLine("в движении: " + Perf.DebugThrottle());
			await move;
			await Task.Delay(5000);
			sb.AppendLine("после: " + Perf.DebugThrottle());
			StringBuilder stringBuilder = sb;
			stringBuilder.Append(await Hub.Clipboard.DebugRead());
			Save();
			int i;
			for (i = 0; i < 10; i++)
			{
				if (Perf.AutoLite)
				{
					break;
				}
				await Hub.Island.DebugFrameShift();
			}
			StringBuilder stringBuilder2 = sb;
			StringBuilder stringBuilder3 = stringBuilder2;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(40, 3, stringBuilder2);
			handler.AppendLiteral("облегчённая графика: ");
			handler.AppendFormatted(Perf.AutoLite);
			handler.AppendLiteral(", уровень ");
			handler.AppendFormatted(Perf.Level);
			handler.AppendLiteral(", кругов ");
			handler.AppendFormatted(i);
			stringBuilder3.AppendLine(ref handler);
			Save();
			if (Perf.AutoLite)
			{
				await Task.Delay(1500);
				Hub.Island.TellLite();
				await Task.Delay(3000);
				Hub.Island.DebugPicture(Path.Combine(Path.GetTempPath(), "vw_lite.png"));
				sb.AppendLine("тень: " + Hub.Island.DebugShadow);
				Save();
				Perf.RestoreEffects();
				await Task.Delay(500);
				stringBuilder2 = sb;
				StringBuilder stringBuilder4 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(32, 3, stringBuilder2);
				handler.AppendLiteral("вернули: уровень ");
				handler.AppendFormatted(Perf.Level);
				handler.AppendLiteral(", тень ");
				handler.AppendFormatted(Hub.Island.DebugShadow);
				handler.AppendLiteral(", режим ");
				handler.AppendFormatted(Settings.Current.EcoMode);
				stringBuilder4.AppendLine(ref handler);
			}
		}
		catch (Exception ex)
		{
			sb.AppendLine(ex.ToString());
		}
		sb.AppendLine("готово");
		Save();
		void Save()
		{
			File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_smooth.txt"), sb.ToString());
		}
	}

	private static async void BugTest()
	{
		string dir = Path.GetTempPath();
		StringBuilder log = new StringBuilder();
		try
		{
			StringBuilder stringBuilder = log;
			stringBuilder.Append(await Hub.Island.DebugAlerts());
			string path = Path.Combine(dir, "vw_safe.json");
			SafeFile.Write(path, "[\"один\"]");
			SafeFile.Write(path, "[\"один\",\"два\"]");
			List<string> list = SafeFile.Load<List<string>>(path);
			Is("файл читается", list != null && list.Count == 2);
			File.WriteAllText(path, "[\"один\",\"д");
			List<string> list2 = SafeFile.Load<List<string>>(path);
			Is("испорченный файл заменён прежним", list2 != null && list2.Count == 1);
			WidgetConfig cfg = new WidgetConfig
			{
				Type = "clock",
				Id = "bugtest",
				X = -9000.0,
				Y = 200.0
			};
			DesktopWidgetWindow w = new DesktopWidgetWindow(cfg, new ClockWidget
			{
				Config = cfg
			}, Hub.Widgets);
			w.Show();
			await Task.Delay(500);
			Is("виджет без монитора встал на главный", w.Away && w.Left > -100.0, $"{w.Left:0},{w.Top:0}");
			cfg.X = 500.0;
			cfg.Y = 300.0;
			w.BackToPlace();
			Is("монитор вернулся, виджет на месте", !w.Away && Math.Abs(w.Left - 500.0) < 2.0, $"{w.Left:0},{w.Top:0}");
			w.CloseForGood();
			double hx = Settings.Current.HudX;
			double hy = Settings.Current.HudY;
			Settings.Current.HudX = 0.5;
			Settings.Current.HudY = 0.25;
			GameHud.Source = () => new List<string> { "144 FPS", "38 мс" };
			GameHud.Set(on: true);
			await Task.Delay(1600);
			Native.GetWindowRect(new WindowInteropHelper(System.Windows.Application.Current.Windows.OfType<GameHud>().First()).Handle, out var r);
			Rectangle bounds = Screen.PrimaryScreen.Bounds;
			Is("плашка в игре на своём месте", Math.Abs((double)(r.Left - bounds.Left) - (double)bounds.Width * 0.5) < 3.0 && Math.Abs((double)(r.Top - bounds.Top) - (double)bounds.Height * 0.25) < 3.0, $"{r.Left},{r.Top}");
			GameHud.Set(on: false);
			Settings.Current.HudX = hx;
			Settings.Current.HudY = hy;
			Is("матч CS2", ok: true, await MatchStats.DebugCs2());
			log.AppendLine("готово");
		}
		catch (Exception ex)
		{
			log.AppendLine(ex.ToString());
		}
		File.WriteAllText(Path.Combine(dir, "vw_bugtest.txt"), log.ToString(), Encoding.UTF8);
		void Is(string what, bool ok, object got = null)
		{
			log.AppendLine((ok ? "OK      " : "ОШИБКА  ") + what + ((got != null) ? (" · " + got) : ""));
		}
	}

	private static async void FixTest()
	{
		string dir = Path.GetTempPath();
		try
		{
			string log2 = await Hub.Island.DebugFrameShift() + await Hub.Island.DebugOpacity();
			log2 = log2 + "кубик от одного клика: " + DiceWidget.DebugClick() + "\r\n";
			List<string> list = (from f in Directory.GetFiles(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory))
				where f.EndsWith(".url") || f.EndsWith(".lnk")
				select f).Take(24).ToList();
			list.Add("steam://rungameid/1054830");
			list.Add("C:\\нет такого\\Discord.lnk");
			DrawingVisual drawingVisual = new DrawingVisual();
			using (DrawingContext drawingContext = drawingVisual.RenderOpen())
			{
				drawingContext.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromRgb(30, 30, 32)), null, new Rect(0.0, 0.0, 900.0, 420.0));
				for (int i = 0; i < list.Count; i++)
				{
					drawingContext.DrawImage(new AppEntry
					{
						Name = Path.GetFileNameWithoutExtension(list[i]),
						Path = list[i]
					}.IconOrLetter, new Rect(10 + i % 9 * 98, 10 + i / 9 * 98, 84.0, 84.0));
				}
			}
			RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(900, 420, 96.0, 96.0, PixelFormats.Pbgra32);
			renderTargetBitmap.Render(drawingVisual);
			PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
			pngBitmapEncoder.Frames.Add(BitmapFrame.Create(renderTargetBitmap));
			using (FileStream stream = File.Create(Path.Combine(dir, "vw_icons.png")))
			{
				pngBitmapEncoder.Save(stream);
			}
			Hub.Island.OpenSettings("look");
			await Task.Delay(2500);
			Shot("vw_fix0.png");
			ThemeManager.PreviewColor = "#FFFFFF";
			ThemeManager.Apply();
			await Task.Delay(500);
			log2 = log2 + "примерка белого: остров светлый=" + ThemeManager.IsLight + ", настройки светлые=" + ThemeManager.SavedLight + "\r\n";
			Shot("vw_fix1.png");
			ThemeManager.PreviewColor = null;
			ThemeManager.Apply();
			Hub.Island.OpenSettings("about");
			await Task.Delay(1500);
			Shot("vw_fix2.png");
			File.WriteAllText(contents: log2 + "версия: " + Updater.Full + "\r\n", path: Path.Combine(dir, "vw_fix.txt"), encoding: Encoding.UTF8);
		}
		catch (Exception ex)
		{
			File.WriteAllText(Path.Combine(dir, "vw_fix.txt"), ex.ToString());
		}
		void Shot(string name)
		{
			FrameworkElement frameworkElement = (FrameworkElement)SettingsWindow.Instance.Content;
			RenderTargetBitmap renderTargetBitmap2 = new RenderTargetBitmap((int)frameworkElement.ActualWidth, (int)frameworkElement.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
			DrawingVisual drawingVisual2 = new DrawingVisual();
			using (DrawingContext drawingContext2 = drawingVisual2.RenderOpen())
			{
				drawingContext2.DrawRectangle(SettingsWindow.Instance.Background, null, new Rect(frameworkElement.RenderSize));
				drawingContext2.DrawRectangle(new VisualBrush(frameworkElement), null, new Rect(frameworkElement.RenderSize));
			}
			renderTargetBitmap2.Render(drawingVisual2);
			PngBitmapEncoder pngBitmapEncoder2 = new PngBitmapEncoder
			{
				Frames = { BitmapFrame.Create(renderTargetBitmap2) }
			};
			using FileStream stream2 = File.Create(Path.Combine(dir, name));
			pngBitmapEncoder2.Save(stream2);
		}
	}

	private static void FixTimeSeparator()
	{
		try
		{
			CultureInfo cultureInfo = (CultureInfo)CultureInfo.CurrentCulture.Clone();
			if (!(cultureInfo.DateTimeFormat.TimeSeparator == ":"))
			{
				cultureInfo.DateTimeFormat.TimeSeparator = ":";
				CultureInfo.CurrentCulture = cultureInfo;
				CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
			}
		}
		catch
		{
		}
	}

	protected override void OnExit(ExitEventArgs e)
	{
		LiveWall.Stop();
		try
		{
			MonitorBrightness.Reset();
		}
		catch
		{
		}
		if (_gpuMarked)
		{
			try
			{
				File.Delete(Path.Combine(Settings.Dir, "gpu_starting"));
			}
			catch
			{
			}
		}
		base.OnExit(e);
	}

	private static void ShotVisible(DependencyObject page)
	{
		for (DependencyObject dependencyObject = page; dependencyObject != null; dependencyObject = VisualTreeHelper.GetParent(dependencyObject))
		{
			if (dependencyObject is UIElement uIElement)
			{
				uIElement.BeginAnimation(UIElement.OpacityProperty, null);
				uIElement.Opacity = 1.0;
				uIElement.Visibility = Visibility.Visible;
			}
		}
	}

	[DllImport("user32.dll")]
	private static extern void mouse_event(uint f, uint x, uint y, uint d, IntPtr extra);

	private bool WaitOld()
	{
		try
		{
			return _mutex.WaitOne(12000);
		}
		catch (AbandonedMutexException)
		{
			return true;
		}
	}

	private static void WaitAfter(string[] args)
	{
		int num = Array.IndexOf(args, "--after");
		if (num < 0 || num + 1 >= args.Length || !int.TryParse(args[num + 1], out var result))
		{
			return;
		}
		try
		{
			using Process process = Process.GetProcessById(result);
			if (process.ProcessName.Replace(" ", "").StartsWith("VisualWinda", StringComparison.OrdinalIgnoreCase) && !process.WaitForExit(20000))
			{
				Log.Write("restart: старый остров не закрылся за 20 секунд, закрываю");
				process.Kill();
				process.WaitForExit(3000);
			}
		}
		catch
		{
		}
	}

	private bool TakeOver()
	{
		Process currentProcess = Process.GetCurrentProcess();
		string myPath = Environment.ProcessPath ?? "";
		List<Process> list = new List<Process>();
		Process[] processes = Process.GetProcesses();
		foreach (Process process in processes)
		{
			try
			{
				if (process.Id != currentProcess.Id && process.ProcessName.Replace(" ", "").StartsWith("VisualWinda", StringComparison.OrdinalIgnoreCase) && (RestartTest == null || string.Equals(process.MainModule?.FileName, myPath, StringComparison.OrdinalIgnoreCase)))
				{
					list.Add(process);
				}
			}
			catch
			{
			}
		}
		if (list.Count == 0)
		{
			return WaitOld();
		}
		if (list.All(delegate(Process p)
		{
			try
			{
				return string.Equals(p.MainModule?.FileName, myPath, StringComparison.OrdinalIgnoreCase);
			}
			catch
			{
				return false;
			}
		}))
		{
			return WaitOld();
		}
		foreach (Process item in list)
		{
			try
			{
				item.Kill();
			}
			catch
			{
			}
		}
		bool flag = false;
		try
		{
			flag = _mutex.WaitOne(6000);
		}
		catch (AbandonedMutexException)
		{
			flag = true;
		}
		if (flag)
		{
			Log.Write("startup: закрыл старую копию острова и запустился вместо неё");
			return true;
		}
		System.Windows.MessageBox.Show(Loc.Pick("Сейчас работает старая версия Visual Winda, и закрыть её сама новая не может (она запущена от имени администратора).\n\nЗакрой её: правый клик по значку острова у часов → «Выход». Потом запусти этот файл ещё раз.", "An older version of Visual Winda is running, and the new one can't close it (it was started as administrator).\n\nClose it: right-click the island icon by the clock → “Exit”. Then run this file again.", "Зараз працює стара версія Visual Winda, і нова не може її закрити (вона запущена від імені адміністратора).\n\nЗакрийте її: правий клік по значку острова біля годинника → «Вихід». Потім запустіть цей файл ще раз."), "Visual Winda", MessageBoxButton.OK, MessageBoxImage.Asterisk);
		return false;
	}

	protected override void OnStartup(StartupEventArgs e)
	{
		(long, DateTime) tuple = ExeStamp();
		FixTimeSeparator();
		if (FaceitWidget.DebugShot(this, e.Args))
		{
			return;
		}
		if (Array.IndexOf(e.Args, "--claude-hook") >= 0)
		{
			Shutdown(ClaudeBridge.RunHook());
			return;
		}
		int num = Array.IndexOf(e.Args, "--filetest");
		if (num >= 0 && num + 1 < e.Args.Length)
		{
			Settings.Load();
			string contents;
			try
			{
				string fp = e.Args[num + 1];
				contents = Task.Run(() => FriendFiles.DebugRoundtrip(fp)).GetAwaiter().GetResult();
			}
			catch (Exception ex)
			{
				contents = ex.ToString();
			}
			File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_filetest.txt"), contents);
			Shutdown();
			return;
		}
		if (Array.IndexOf(e.Args, "--page") >= 0)
		{
			int num2 = Array.IndexOf(e.Args, "--subs");
			if (num2 >= 0 && num2 + 1 < e.Args.Length)
			{
				string wav = e.Args[num2 + 1];
				Task.Delay(2500).ContinueWith((Task __) => base.Dispatcher.Invoke(() => LiveSubs.DebugFile(wav)));
				int num3 = Array.IndexOf(e.Args, "--subshot");
				if (num3 >= 0 && num3 + 2 < e.Args.Length)
				{
					int num4 = int.Parse(e.Args[num3 + 1]);
					string path2 = e.Args[num3 + 2];
					Task.Delay(num4 * 1000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							if (!(LiveSubs.Win?.Content is FrameworkElement frameworkElement8))
							{
								return;
							}
							RenderTargetBitmap renderTargetBitmap9 = new RenderTargetBitmap((int)frameworkElement8.ActualWidth, (int)frameworkElement8.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
							DrawingVisual drawingVisual5 = new DrawingVisual();
							using (DrawingContext drawingContext5 = drawingVisual5.RenderOpen())
							{
								drawingContext5.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromRgb(70, 90, 120)), null, new Rect(0.0, 0.0, frameworkElement8.ActualWidth, frameworkElement8.ActualHeight));
								drawingContext5.DrawRectangle(new VisualBrush(frameworkElement8), null, new Rect(0.0, 0.0, frameworkElement8.ActualWidth, frameworkElement8.ActualHeight));
							}
							renderTargetBitmap9.Render(drawingVisual5);
							PngBitmapEncoder pngBitmapEncoder9 = new PngBitmapEncoder
							{
								Frames = { BitmapFrame.Create(renderTargetBitmap9) }
							};
							using FileStream stream9 = File.Create(path2);
							pngBitmapEncoder9.Save(stream9);
						});
					});
				}
			}
		}
		if (Array.IndexOf(e.Args, "--matchtest") >= 0)
		{
			Task.Delay(3000).ContinueWith((Task __) => base.Dispatcher.Invoke((Func<Task>)async delegate
			{
				Hub.Island.Expand(Hub.Island.FriendsP, activate: false);
				Hub.Island.Collapse();
				await Task.Delay(600);
				string contents3 = await MatchStats.DebugCs2();
				File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_matchtest.txt"), contents3);
			}));
		}
		int num5 = Array.IndexOf(e.Args, "--hudtest");
		if (num5 >= 0 && num5 + 1 < e.Args.Length)
		{
			string path = e.Args[num5 + 1];
			Task.Delay(2500).ContinueWith((Task __) => base.Dispatcher.Invoke((Func<Task>)async delegate
			{
				GameHud.Source = () => new List<string> { "8:5 · 14/6", "144 FPS", "38 мс" };
				GameHud.Set(on: true);
				await Task.Delay(1500);
				FrameworkElement frameworkElement7 = (FrameworkElement)base.Windows.OfType<GameHud>().First().Content;
				RenderTargetBitmap renderTargetBitmap8 = new RenderTargetBitmap((int)(frameworkElement7.ActualWidth * 3.0), (int)(frameworkElement7.ActualHeight * 3.0), 288.0, 288.0, PixelFormats.Pbgra32);
				DrawingVisual drawingVisual4 = new DrawingVisual();
				using (DrawingContext drawingContext4 = drawingVisual4.RenderOpen())
				{
					drawingContext4.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromRgb(120, 110, 90)), null, new Rect(0.0, 0.0, frameworkElement7.ActualWidth, frameworkElement7.ActualHeight));
					drawingContext4.DrawRectangle(new VisualBrush(frameworkElement7), null, new Rect(0.0, 0.0, frameworkElement7.ActualWidth, frameworkElement7.ActualHeight));
				}
				renderTargetBitmap8.Render(drawingVisual4);
				PngBitmapEncoder pngBitmapEncoder8 = new PngBitmapEncoder
				{
					Frames = { BitmapFrame.Create(renderTargetBitmap8) }
				};
				using FileStream stream8 = File.Create(path);
				pngBitmapEncoder8.Save(stream8);
			}));
		}
		if (Array.IndexOf(e.Args, "--gpustat") >= 0)
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine("kmt available: " + GpuKmt.Available());
			List<PerformanceCounter> list = (from n in new PerformanceCounterCategory("GPU Engine").GetInstanceNames()
				where n.EndsWith("engtype_3D", StringComparison.OrdinalIgnoreCase)
				select new PerformanceCounter("GPU Engine", "Utilization Percentage", n, readOnly: true)).ToList();
			foreach (PerformanceCounter item7 in list)
			{
				item7.NextValue();
			}
			GpuKmt.Read();
			for (int i = 0; i < 8; i++)
			{
				Thread.Sleep(1000);
				double num6 = 0.0;
				foreach (PerformanceCounter item8 in list)
				{
					try
					{
						num6 += (double)item8.NextValue();
					}
					catch
					{
					}
				}
				StringBuilder stringBuilder2 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(18, 2, stringBuilder2);
				handler.AppendLiteral("counters ");
				handler.AppendFormatted(num6, "0.0");
				handler.AppendLiteral("%   kmt ");
				handler.AppendFormatted(GpuKmt.Read(), "0.0");
				handler.AppendLiteral("%");
				stringBuilder2.AppendLine(ref handler);
			}
			File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_gpustat.txt"), stringBuilder.ToString());
			Shutdown();
			return;
		}
		if (Array.IndexOf(e.Args, "--webtest") >= 0)
		{
			StringBuilder stringBuilder3 = new StringBuilder();
			string[] array = new string[5] { "Кукла колдуна — Король и Шут — Яндекс Музыка — Яндекс Браузер", "Звезда по имени Солнце – Кино | VK Музыка - Google Chrome", "Яндекс Музыка — Яндекс Браузер", "(2) Blinding Lights - The Weeknd - YouTube и ещё 2 страницы - Профиль 1 — Microsoft\u200b Edge", "Новая вкладка - Яндекс Браузер" };
			foreach (string text in array)
			{
				WebMusic.Found found = WebMusic.Parse(text, "Браузер");
				stringBuilder3.AppendLine(text + "  =>  " + ((found == null) ? "null" : (found.Title + " | " + found.Artist + " | " + found.Source)));
			}
			WebMusic.Found found2 = WebMusic.Scan();
			stringBuilder3.AppendLine("SCAN: " + ((found2 == null) ? "null" : (found2.Title + " | " + found2.Artist + " | " + found2.Source + " | " + found2.Process)));
			File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_webtest.txt"), stringBuilder3.ToString());
			Shutdown();
			return;
		}
		WaitAfter(e.Args);
		if (Array.IndexOf(e.Args, "--uninstall") < 0 && Beta.BlockAtStartup())
		{
			Shutdown();
			return;
		}
		if (Installer.TryRun(e.Args))
		{
			Shutdown();
			return;
		}
		bool flag = ConfigShare.TakeArg(e.Args);
		bool flag2 = e.Args.Length == 1 && e.Args[0] == "--autorun";
		bool flag3 = e.Args.Length == 0 || flag2;
		if (Array.IndexOf(e.Args, "--page") < 0 && RestartTest == null)
		{
			Log.Write($"start: {Updater.Current}, {(flag2 ? "вместе с Windows" : ((flag3 || flag) ? "открыли сами" : string.Join(" ", e.Args)))}{(GameMonitor.IsAdmin ? ", с правами" : "")}");
		}
		if ((flag3 || flag) && RestartTest == null && StartGuard.ShowRunning())
		{
			Shutdown();
			return;
		}
		if ((flag3 || flag || Array.IndexOf(e.Args, "--after") >= 0) && RestartTest == null && !GameMonitor.IsAdmin && Elevated.TaskPointsHere() && Elevated.RunTask())
		{
			if (Elevated.WaitForIsland(7000))
			{
				Shutdown();
				return;
			}
			Log.Write("elevated task did not start the island — starting without admin");
		}
		base.SessionEnding += delegate
		{
			StartGuard.Alive();
			Hub.Recorder?.FinishNow();
			try
			{
				DesktopSnowWindow.SaveNow();
			}
			catch
			{
			}
		};
		_mutex = new Mutex(initiallyOwned: false, (RestartTest == null) ? "VisualWinda.SingleInstance" : "VisualWinda.RestartTest");
		bool flag4;
		try
		{
			flag4 = _mutex.WaitOne((Array.IndexOf(e.Args, "--elevated") >= 0) ? 20000 : 0);
		}
		catch (AbandonedMutexException)
		{
			flag4 = true;
		}
		if (!flag4 && Array.IndexOf(e.Args, "--page") < 0 && !TakeOver())
		{
			Shutdown();
			return;
		}
		if (RestartTest != null)
		{
			File.AppendAllText(RestartTest, $"{DateTime.Now:HH:mm:ss.f} запустился {Environment.ProcessId} [{string.Join(" ", e.Args)}]\r\n");
			if (((ReadOnlySpan<string>)e.Args).Contains("--go"))
			{
				Restart();
			}
			if (((ReadOnlySpan<string>)e.Args).Contains("--slow") || ((ReadOnlySpan<string>)e.Args).Contains("--go"))
			{
				Thread.Sleep(6000);
			}
			File.AppendAllText(RestartTest, $"{DateTime.Now:HH:mm:ss.f} закрылся {Environment.ProcessId}\r\n");
			Shutdown();
			return;
		}
		base.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs a)
		{
			Log.Write(a.Exception);
			a.Handled = true;
			if (!_up)
			{
				StartFailed(e.Args, a.Exception);
			}
		};
		AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs a)
		{
			Log.Write(a.ExceptionObject as Exception);
		};
		TaskScheduler.UnobservedTaskException += delegate(object? s, UnobservedTaskExceptionEventArgs a)
		{
			Log.Write(a.Exception);
			a.SetObserved();
		};
		if (Array.IndexOf(e.Args, "--page") < 0)
		{
			(long, DateTime) tuple2 = ExeStamp();
			(long, DateTime) tuple3 = tuple;
			if (tuple2.Item1 != tuple3.Item1 || tuple2.Item2 != tuple3.Item2)
			{
				try
				{
					Log.Write("start: файл острова обновился, открываю новый");
					Process.Start(new ProcessStartInfo(Environment.ProcessPath, "--after " + Environment.ProcessId)
					{
						UseShellExecute = false
					});
				}
				catch (Exception ex3)
				{
					try
					{
						Log.Write("start: " + ex3.Message);
					}
					catch
					{
					}
				}
				Environment.Exit(0);
			}
		}
		base.OnStartup(e);
		Settings.Load();
		TestMode = Array.IndexOf(e.Args, "--page") >= 0;
		int num7 = Array.IndexOf(e.Args, "--lang");
		if (num7 >= 0 && num7 + 1 < e.Args.Length)
		{
			Settings.Current.Language = e.Args[num7 + 1];
		}
		Loc.Init();
		SliderDrag.Install();
		if (!TestMode)
		{
			StartGuard.Begin(e.Args);
		}
		if (!TestMode && Updater.ApplyAtStartup())
		{
			return;
		}
		if (TestMode)
		{
			string environmentVariable = Environment.GetEnvironmentVariable("VW_WALLMODE");
			if (environmentVariable != null)
			{
				Settings.Current.WallMode = environmentVariable;
				Settings.Current.TbColor = "theme";
			}
		}
		if (TestMode && Array.IndexOf(e.Args, "--eco") >= 0)
		{
			Settings.Current.EcoMode = "on";
		}
		Perf.Init();
		LagWatch.Detail = Array.IndexOf(e.Args, "--lagdetail") >= 0;
		LagWatch.Start();
		Beta.Watch();
		WidgetManager.NoWidgets = Array.IndexOf(e.Args, "--nowidgets") >= 0;
		if (TestMode && !StartGuard.SafeMode && Array.IndexOf(e.Args, "--failstart") >= 0 && Array.IndexOf(e.Args, "--safe") < 0)
		{
			throw new InvalidOperationException("проверка: ошибка при запуске");
		}
		if (Array.IndexOf(e.Args, "--installed") >= 0)
		{
			Settings.Current.Autostart = true;
			Autostart.Apply(on: true, byUser: true);
			Settings.Save();
		}
		if (!TestMode && Settings.Current.Autostart && Autostart.DisabledByUser)
		{
			Settings.Current.Autostart = false;
			Settings.Save();
		}
		Autostart.Apply(Settings.Current.Autostart);
		ConfigShare.Register();
		if (Settings.Current.TaskbarCleanupVersion < 1)
		{
			bool num8 = Settings.Current.PendingGlass || (!string.IsNullOrEmpty(Settings.Current.TaskbarGlass) && Settings.Current.TaskbarGlass != "off");
			Settings.Current.TaskbarCleanupVersion = 1;
			Settings.Current.PendingGlass = false;
			Settings.Current.TaskbarGlass = "off";
			Settings.Save();
			if (num8)
			{
				Task.Run((Action)TaskbarGlass.Uninstall);
			}
		}
		if (!TestMode && Settings.Current.TaskbarCleanupVersion < 2)
		{
			bool num9 = Settings.Current.TtbOurs || (!string.IsNullOrEmpty(Settings.Current.TaskbarGlass) && Settings.Current.TaskbarGlass != "off");
			Settings.Current.TaskbarCleanupVersion = 2;
			Settings.Current.TaskbarGlass = "off";
			Settings.Current.TtbOurs = false;
			Settings.Save();
			if (num9)
			{
				Task.Run((Action)TaskbarGlass.Uninstall);
			}
		}
		ThemeManager.Apply();
		if (Settings.Current.Autostart)
		{
			Autostart.Apply(on: true);
		}
		Hub.Media = new MediaService();
		Hub.Weather = new WeatherService();
		Hub.Clipboard = new ClipboardService();
		Hub.Timer = new TimerService();
		Hub.Apps = new AppIndex();
		Hub.Notes = new NotesStore();
		Hub.Recorder = new ScreenRecorder();
		Hub.Stats = new SystemStats();
		Hub.Calendar = new CalendarService();
		Hub.Claude = new ClaudeBridge();
		try
		{
			if (ClaudeBridge.IsInstalled())
			{
				ClaudeBridge.Uninstall();
			}
			Settings.Current.ClaudeConnected = false;
		}
		catch (Exception ex4)
		{
			Log.Write(ex4);
		}
		IslandWindow.Gpu = (Settings.Current.GpuRender && Array.IndexOf(e.Args, "--layered") < 0) || Array.IndexOf(e.Args, "--gpu") >= 0;
		string gpuMark = Path.Combine(Settings.Dir, "gpu_starting");
		if (IslandWindow.Gpu && !TestMode)
		{
			if (File.Exists(gpuMark))
			{
				Log.Write("previous gpu-render start crashed → switching to classic render");
				IslandWindow.Gpu = false;
				Settings.Current.GpuRender = false;
				Settings.Save();
				try
				{
					File.Delete(gpuMark);
				}
				catch
				{
				}
			}
			else
			{
				try
				{
					File.WriteAllText(gpuMark, DateTime.Now.ToString("o"));
					_gpuMarked = true;
				}
				catch
				{
				}
				DispatcherTimer gt = new DispatcherTimer
				{
					Interval = TimeSpan.FromSeconds(20L)
				};
				gt.Tick += delegate
				{
					gt.Stop();
					_gpuMarked = false;
					try
					{
						File.Delete(gpuMark);
					}
					catch
					{
					}
				};
				gt.Start();
			}
		}
		if (StartGuard.SafeMode)
		{
			IslandWindow.Gpu = false;
		}
		int num10 = Array.IndexOf(e.Args, "--off");
		if (num10 >= 0 && num10 + 1 < e.Args.Length)
		{
			IslandWindow.DebugOff = e.Args[num10 + 1];
		}
		(Hub.Island = new IslandWindow()).Show();
		_tray = new TrayIcon();
		_up = true;
		Go(delegate
		{
			Hub.Media.InitAsync();
		});
		Go(UsageStats.Start);
		Go(DeviceBattery.Start);
		Go(ScreenTime.Start);
		Go(Typing.Start);
		Go(DayNight.Start);
		Go(DictateHold.Start);
		if (!TestMode && !StartGuard.SafeMode)
		{
			Go(WakeWord.Start);
		}
		Go(Wallpapers.Start);
		if (!StartGuard.SafeMode)
		{
			Go(LiveWall.Start);
		}
		Go(TaskbarLook.Start);
		Go(SteamWatch.Start);
		Go(Friends.Start);
		if (!TestMode && Pro.Has)
		{
			Go(PhoneRemote.Start);
		}
		if (!TestMode)
		{
			Go(Pro.Start);
		}
		Go(MatchStats.Start);
		Go(MonitorBrightness.Restore);
		Go(AutoLayout.Start);
		Go(KeyHook.Start);
		Go(MirrorIsland.Start);
		if (VoiceService.ModelReady)
		{
			Task.Delay(40000).ContinueWith((Task _) => ScreenRecorder.WhisperFfmpeg());
		}
		if (Array.IndexOf(e.Args, "--clicktest") >= 0)
		{
			Window tw = new Window
			{
				Title = "VW click test",
				Width = 200.0,
				Height = 120.0,
				Left = 300.0,
				Top = 300.0,
				WindowStartupLocation = WindowStartupLocation.Manual,
				Topmost = true
			};
			tw.Show();
			Task.Delay(1500).ContinueWith((Task __) => base.Dispatcher.Invoke((Func<Task>)async delegate
			{
				long before = KeyHook.Clicks;
				System.Windows.Point point = tw.PointToScreen(new System.Windows.Point(100.0, 60.0));
				Cursor.Position = new System.Drawing.Point((int)point.X, (int)point.Y);
				await Task.Delay(200);
				mouse_event(2u, 0u, 0u, 0u, IntPtr.Zero);
				mouse_event(4u, 0u, 0u, 0u, IntPtr.Zero);
				await Task.Delay(800);
				File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_clicktest.txt"), "clicks +" + (KeyHook.Clicks - before));
				tw.Close();
			}));
		}
		if (TestMode && Array.IndexOf(e.Args, "--steamfake") >= 0)
		{
			Task.Delay(2500).ContinueWith(delegate
			{
				base.Dispatcher.Invoke(delegate
				{
					SteamWatch.DebugFake(done: false);
				});
			});
		}
		if (TestMode && Array.IndexOf(e.Args, "--steamdone") >= 0)
		{
			Task.Delay(2500).ContinueWith(delegate
			{
				base.Dispatcher.Invoke(delegate
				{
					SteamWatch.DebugFake(done: true);
				});
			});
		}
		Go(Updater.Start);
		Go(LawLinks.AskOnce);
		Go(delegate
		{
			Hub.Weather.RefreshAsync();
		});
		Go(delegate
		{
			Hub.Apps.BuildAsync();
		});
		Go(CursorHider.Start);
		int pi = Array.IndexOf(e.Args, "--page");
		if (pi < 0 || pi + 1 >= e.Args.Length)
		{
			return;
		}
		string arg = e.Args[pi + 1];
		Settings.Current.HideInFullscreen = false;
		int num11 = Array.IndexOf(e.Args, "--char");
		if (num11 >= 0 && num11 + 1 < e.Args.Length)
		{
			Settings.Current.Character = e.Args[num11 + 1];
		}
		int num12 = Array.IndexOf(e.Args, "--theme");
		if (num12 >= 0 && num12 + 1 < e.Args.Length)
		{
			Settings.Current.Theme = e.Args[num12 + 1];
			ThemeManager.Apply();
		}
		int num13 = Array.IndexOf(e.Args, "--nav");
		if (num13 >= 0 && num13 + 1 < e.Args.Length)
		{
			Hub.DebugNav = e.Args[num13 + 1];
		}
		int num14 = Array.IndexOf(e.Args, "--posx");
		if (num14 >= 0 && num14 + 1 < e.Args.Length && double.TryParse(e.Args[num14 + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			Settings.Current.IslandPosX = result;
		}
		Settings.RaiseChanged();
		if (Array.IndexOf(e.Args, "--friendsdemo") >= 0)
		{
			Friends.DebugDemo();
		}
		if (Array.IndexOf(e.Args, "--matchdemo") >= 0)
		{
			MatchFound.DebugDemo();
		}
		int num15 = Array.IndexOf(e.Args, "--phoneshare");
		if (num15 >= 0 && num15 + 1 < e.Args.Length)
		{
			string fileArg = e.Args[num15 + 1];
			Task.Delay(1500).ContinueWith(delegate
			{
				base.Dispatcher.Invoke(delegate
				{
					if (fileArg == "recv")
					{
						Hub.Island.ReceiveFromPhone();
					}
					else
					{
						Hub.Island.SharePhone(new string[1] { fileArg });
					}
				});
			});
			Task.Delay(6000).ContinueWith(delegate
			{
				base.Dispatcher.Invoke(delegate
				{
					File.AppendAllText(Path.Combine(Path.GetTempPath(), "vw_phone.txt"), "url " + Hub.Island.PhoneP.Url + "\n");
				});
			});
		}
		int bs = Array.IndexOf(e.Args, "--brightset");
		if (bs >= 0 && bs + 1 < e.Args.Length)
		{
			Task.Run(async delegate
			{
				StringBuilder log3 = new StringBuilder();
				int? was = await MonitorBrightness.GetAsync();
				int? num46 = was;
				log3.AppendLine("было " + num46);
				MonitorBrightness.Set(int.Parse(e.Args[bs + 1]));
				await Task.Delay(1500);
				log3.AppendLine("команда: " + MonitorBrightness.LastSet + " способ " + MonitorBrightness.Mode + " затемнение " + MonitorBrightness.GammaFactor());
				await Task.Delay(2500);
				StringBuilder stringBuilder13 = log3;
				num46 = await MonitorBrightness.GetAsync();
				StringBuilder stringBuilder14 = stringBuilder13;
				int? num47 = num46;
				stringBuilder14.AppendLine("стало " + num47);
				if (was.HasValue)
				{
					MonitorBrightness.Set(was.Value);
					await Task.Delay(1500);
					stringBuilder13 = log3;
					num46 = await MonitorBrightness.GetAsync();
					StringBuilder stringBuilder15 = stringBuilder13;
					num47 = num46;
					stringBuilder15.AppendLine("вернул " + num47 + " затемнение " + MonitorBrightness.GammaFactor());
				}
				File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_bright.txt"), log3.ToString(), Encoding.UTF8);
			});
		}
		if (Array.IndexOf(e.Args, "--brightdebug") >= 0)
		{
			Task.Run(async delegate
			{
				try
				{
					string path8 = Path.Combine(Path.GetTempPath(), "vw_bright.txt");
					int? num45 = await MonitorBrightness.GetAsync();
					File.WriteAllText(path8, num45 + " " + MonitorBrightness.Mode);
				}
				catch (Exception ex6)
				{
					File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_bright.txt"), ex6.ToString());
				}
			});
		}
		if (Array.IndexOf(e.Args, "--friendschat") >= 0)
		{
			Friends.OpenChat = "Dimon";
		}
		if (Array.IndexOf(e.Args, "--friendsreal") >= 0)
		{
			Friends.DebugReal();
		}
		if (Array.IndexOf(e.Args, "--ghtest") >= 0)
		{
			Updater.FromGitHubAsync().ContinueWith(delegate(Task<Updater.Manifest> t)
			{
				File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_gh.txt"), t.IsFaulted ? ("ERR " + t.Exception?.GetBaseException().Message) : JsonSerializer.Serialize(t.Result, new JsonSerializerOptions
				{
					Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
				}));
			});
		}
		if (Array.IndexOf(e.Args, "--pingtest") >= 0)
		{
			UsageStats.TestAsync().ContinueWith(delegate(Task<string> t)
			{
				File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_ping.txt"), t.Result);
			});
		}
		int num16 = Array.IndexOf(e.Args, "--updatetest");
		if (num16 >= 0 && num16 + 1 < e.Args.Length)
		{
			Updater.TestAsync(e.Args[num16 + 1]).ContinueWith(delegate(Task<string> t)
			{
				File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_update.txt"), t.Result);
			});
		}
		if (Array.IndexOf(e.Args, "--whatsnew") >= 0)
		{
			Updater.DebugWhatsNew();
		}
		if (Array.IndexOf(e.Args, "--snowfast") >= 0)
		{
			DesktopSnowWindow.DebugSpeed = 25.0;
		}
		if (Array.IndexOf(e.Args, "--powertest") >= 0)
		{
			PowerTimer.DryRun = true;
			PowerTimer.Start(1);
		}
		if (Array.IndexOf(e.Args, "--fakecall") >= 0)
		{
			CallWatcher.Fake = new MediaUse
			{
				App = "Discord",
				Mic = true,
				Since = DateTime.Now.AddSeconds(-75.0)
			};
		}
		if (Array.IndexOf(e.Args, "--holiday") >= 0)
		{
			Settings.Current.HolidayMode = "always";
			int num17 = Array.IndexOf(e.Args, "--holiday");
			if (num17 + 1 < e.Args.Length && !e.Args[num17 + 1].StartsWith("--"))
			{
				Settings.Current.Garland = e.Args[num17 + 1];
			}
			Settings.RaiseChanged();
		}
		for (int k = 0; k < e.Args.Length - 1; k++)
		{
			if (!(e.Args[k] != "--set"))
			{
				string[] array2 = e.Args[k + 1].Split('=', 2);
				PropertyInfo property = typeof(Settings).GetProperty(array2[0]);
				if (!(property == null) && array2.Length >= 2)
				{
					object value = ((property.PropertyType == typeof(bool)) ? ((object)bool.Parse(array2[1])) : ((property.PropertyType == typeof(int)) ? ((object)int.Parse(array2[1])) : ((property.PropertyType == typeof(double)) ? ((object)double.Parse(array2[1], CultureInfo.InvariantCulture)) : array2[1])));
					property.SetValue(Settings.Current, value);
					Settings.RaiseChanged();
				}
			}
		}
		Task.Delay(2500).ContinueWith(delegate(Task _)
		{
			Task _2 = _;
			base.Dispatcher.Invoke(delegate
			{
				if (Array.IndexOf(e.Args, "--backdrop") >= 0)
				{
					ShowBackdrop();
				}
				int num18 = Array.IndexOf(e.Args, "--fakemedia");
				if (num18 >= 0)
				{
					BitmapImage bitmapImage = null;
					if (num18 + 1 < e.Args.Length && File.Exists(e.Args[num18 + 1]))
					{
						bitmapImage = new BitmapImage(new Uri(e.Args[num18 + 1]));
						bitmapImage.Freeze();
					}
					int num19 = Array.IndexOf(e.Args, "--faketrack");
					string[] array3 = ((num19 >= 0 && num19 + 1 < e.Args.Length) ? e.Args[num19 + 1].Split('|') : null);
					Hub.Media.DebugFake(((array3 != null) ? array3[0] : null) ?? "Ночной город", (array3 != null && array3.Length > 1) ? array3[1] : "Visual Band", bitmapImage);
				}
				if (Array.IndexOf(e.Args, "--listen") >= 0)
				{
					MusicPage.ForceListen = true;
				}
				int rai = Array.IndexOf(e.Args, "--radio");
				if (rai >= 0 && rai + 1 < e.Args.Length)
				{
					IslandRadio.Station station = IslandRadio.All.FirstOrDefault((IslandRadio.Station x) => x.Id == e.Args[rai + 1]);
					if (station != null)
					{
						IslandRadio.Play(station);
					}
				}
				if (Array.IndexOf(e.Args, "--rings") >= 0)
				{
					for (int l = 0; l < 3; l++)
					{
						int kk = l;
						Task.Delay(4000 + kk * 160).ContinueWith(delegate
						{
							base.Dispatcher.Invoke(delegate
							{
								Hub.Island.Music.Ring(0.5 + (double)kk * 0.2);
							});
						});
					}
				}
				int result2;
				if (arg == "launcher")
				{
					Hub.Island.Expand(Hub.Island.Launcher, activate: false);
				}
				else if (arg == "drop" && pi + 2 < e.Args.Length)
				{
					Task.Delay(1500).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							Hub.Island.DropP.SetFiles(new string[1] { e.Args[pi + 2] });
							Hub.Island.Expand(Hub.Island.DropP, activate: false);
						});
					});
					int num20 = Array.IndexOf(e.Args, "--shot");
					if (num20 >= 0 && num20 + 1 < e.Args.Length)
					{
						string shotPath6 = e.Args[num20 + 1];
						Task.Delay(5000).ContinueWith(delegate
						{
							base.Dispatcher.Invoke(delegate
							{
								FrameworkElement frameworkElement6 = (FrameworkElement)Hub.Island.Content;
								ShotVisible(Hub.Island.CurrentPageElement);
								RenderTargetBitmap renderTargetBitmap7 = new RenderTargetBitmap((int)frameworkElement6.ActualWidth, (int)frameworkElement6.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
								renderTargetBitmap7.Render(frameworkElement6);
								PngBitmapEncoder pngBitmapEncoder7 = new PngBitmapEncoder
								{
									Frames = { BitmapFrame.Create(renderTargetBitmap7) }
								};
								using FileStream stream7 = File.Create(shotPath6);
								pngBitmapEncoder7.Save(stream7);
							});
						});
					}
				}
				else if (int.TryParse(arg, out result2))
				{
					Hub.Island.Expand(result2, activate: false);
					int num21 = Array.IndexOf(e.Args, "--shot");
					if (num21 >= 0 && num21 + 1 < e.Args.Length)
					{
						string shotPath5 = e.Args[num21 + 1];
						int num22 = Array.IndexOf(e.Args, "--scrollto");
						double scrollTo2 = ((num22 >= 0 && num22 + 1 < e.Args.Length) ? double.Parse(e.Args[num22 + 1]) : 0.0);
						Task.Delay(3500).ContinueWith(delegate
						{
							base.Dispatcher.Invoke(delegate
							{
								if (scrollTo2 > 0.0)
								{
									foreach (ScrollViewer item9 in FindAll<ScrollViewer>(Hub.Island))
									{
										item9.ScrollToVerticalOffset(scrollTo2);
									}
								}
							});
						});
						Task.Delay(4500).ContinueWith(delegate
						{
							base.Dispatcher.Invoke(delegate
							{
								FrameworkElement frameworkElement5 = (FrameworkElement)Hub.Island.Content;
								ShotVisible(Hub.Island.CurrentPageElement);
								RenderTargetBitmap renderTargetBitmap6 = new RenderTargetBitmap((int)frameworkElement5.ActualWidth, (int)frameworkElement5.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
								renderTargetBitmap6.Render(frameworkElement5);
								PngBitmapEncoder pngBitmapEncoder6 = new PngBitmapEncoder
								{
									Frames = { BitmapFrame.Create(renderTargetBitmap6) }
								};
								using FileStream stream6 = File.Create(shotPath5);
								pngBitmapEncoder6.Save(stream6);
							});
						});
					}
					if (Array.IndexOf(e.Args, "--sizes") >= 0)
					{
						StringBuilder log2 = new StringBuilder();
						Task.Delay(100).ContinueWith((Task __) => base.Dispatcher.Invoke(() => log2.AppendLine("0.1s " + Hub.Island.DebugSizes())));
						Task.Delay(3500).ContinueWith(delegate
						{
							base.Dispatcher.Invoke(delegate
							{
								log2.AppendLine("3.5s " + Hub.Island.DebugSizes());
								File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_sizes.txt"), log2.ToString());
							});
						});
					}
				}
				else if (arg == "battery" && pi + 2 < e.Args.Length)
				{
					PowerWatch.Show(e.Args[pi + 2], (e.Args[pi + 2] == "low") ? 9 : 64);
				}
				else if (arg == "brightness")
				{
					PowerWatch.ShowBrightness(64);
				}
				else if (arg == "collapsed")
				{
					int num23 = Array.IndexOf(e.Args, "--offerdemo");
					if (num23 >= 0 && num23 + 2 < e.Args.Length)
					{
						string ver = e.Args[num23 + 1];
						string note = e.Args[num23 + 2];
						Task.Delay(900).ContinueWith(delegate
						{
							base.Dispatcher.Invoke(delegate
							{
								Hub.Island.ShowActivity("\ue896", "#30D158", "Вышла версия " + ver, note, null, 30.0, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[1] { ("Обновить", delegate
								{
								}, false) });
							});
						});
					}
					int num24 = Array.IndexOf(e.Args, "--shotx");
					if (num24 >= 0 && num24 + 1 < e.Args.Length)
					{
						string shotPath4 = e.Args[num24 + 1];
						Task.Delay((Array.IndexOf(e.Args, "--matchtest") >= 0) ? 5200 : 4000).ContinueWith(delegate
						{
							base.Dispatcher.Invoke(delegate
							{
								FrameworkElement frameworkElement4 = (FrameworkElement)Hub.Island.Content;
								Hub.Island.Island.BeginAnimation(UIElement.OpacityProperty, null);
								Hub.Island.Island.Opacity = 1.0;
								frameworkElement4.UpdateLayout();
								RenderTargetBitmap renderTargetBitmap5 = new RenderTargetBitmap((int)(frameworkElement4.ActualWidth * 3.0), (int)(frameworkElement4.ActualHeight * 3.0), 288.0, 288.0, PixelFormats.Pbgra32);
								renderTargetBitmap5.Render(frameworkElement4);
								PngBitmapEncoder pngBitmapEncoder5 = new PngBitmapEncoder
								{
									Frames = { BitmapFrame.Create(renderTargetBitmap5) }
								};
								using FileStream stream5 = File.Create(shotPath4);
								pngBitmapEncoder5.Save(stream5);
							});
						});
					}
					Task.Delay(900).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							int num40 = Array.IndexOf(e.Args, "--battery");
							if (num40 >= 0 && num40 + 1 < e.Args.Length)
							{
								PowerWatch.Show(e.Args[num40 + 1], (e.Args[num40 + 1] == "low") ? 9 : 64);
							}
							int num41 = Array.IndexOf(e.Args, "--copied");
							if (num41 >= 0 && num41 + 1 < e.Args.Length)
							{
								Hub.Clipboard.DebugCopied(new ClipItem
								{
									Text = e.Args[num41 + 1]
								});
							}
							int num42 = Array.IndexOf(e.Args, "--matchshow");
							if (num42 >= 0 && num42 + 1 < e.Args.Length)
							{
								MatchFound.DebugShow(e.Args[num42 + 1]);
							}
							int num43 = Array.IndexOf(e.Args, "--brightshow");
							if (num43 >= 0 && num43 + 1 < e.Args.Length)
							{
								int bv = int.Parse(e.Args[num43 + 1]);
								Task.Delay(2600).ContinueWith(delegate
								{
									base.Dispatcher.Invoke(delegate
									{
										PowerWatch.ShowBrightness(bv, force: true);
									});
								});
							}
							int num44 = Array.IndexOf(e.Args, "--wheel");
							if (num44 >= 0 && num44 + 1 < e.Args.Length)
							{
								Hub.Island.DebugWheel(int.Parse(e.Args[num44 + 1]));
							}
						});
					});
					int num25 = Array.IndexOf(e.Args, "--shot");
					if (num25 >= 0 && num25 + 1 < e.Args.Length)
					{
						string shotPath3 = e.Args[num25 + 1];
						Task.Delay(4000).ContinueWith(delegate
						{
							base.Dispatcher.Invoke(delegate
							{
								FrameworkElement frameworkElement3 = (FrameworkElement)Hub.Island.Content;
								ShotVisible(Hub.Island.CurrentPageElement);
								RenderTargetBitmap renderTargetBitmap4 = new RenderTargetBitmap((int)frameworkElement3.ActualWidth, (int)frameworkElement3.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
								DrawingVisual drawingVisual3 = new DrawingVisual();
								using (DrawingContext drawingContext3 = drawingVisual3.RenderOpen())
								{
									drawingContext3.DrawRectangle(new LinearGradientBrush(System.Windows.Media.Color.FromRgb(40, 50, 90), System.Windows.Media.Color.FromRgb(90, 60, 110), 0.0), null, new Rect(0.0, 0.0, frameworkElement3.ActualWidth, frameworkElement3.ActualHeight));
									drawingContext3.DrawRectangle(new VisualBrush(frameworkElement3), null, new Rect(0.0, 0.0, frameworkElement3.ActualWidth, frameworkElement3.ActualHeight));
								}
								renderTargetBitmap4.Render(drawingVisual3);
								PngBitmapEncoder pngBitmapEncoder4 = new PngBitmapEncoder
								{
									Frames = { BitmapFrame.Create(renderTargetBitmap4) }
								};
								using FileStream stream4 = File.Create(shotPath3);
								pngBitmapEncoder4.Save(stream4);
							});
						});
					}
				}
				else if (arg == "settings" || arg == "welcome")
				{
					string text2 = ((pi + 2 < e.Args.Length && !e.Args[pi + 2].StartsWith("--")) ? e.Args[pi + 2] : null);
					Window w;
					if (arg == "welcome")
					{
						WelcomeWindow welcomeWindow = new WelcomeWindow();
						if (int.TryParse(text2, out var result3))
						{
							welcomeWindow.Step = result3;
						}
						welcomeWindow.Show();
						w = welcomeWindow;
					}
					else
					{
						Hub.Island.OpenSettings(text2);
						w = SettingsWindow.Instance;
					}
					int num26 = Array.IndexOf(e.Args, "--shot");
					if (num26 >= 0 && num26 + 1 < e.Args.Length)
					{
						string shotPath2 = e.Args[num26 + 1];
						int num27 = Array.IndexOf(e.Args, "--scrollto");
						double scrollTo = ((num27 >= 0 && num27 + 1 < e.Args.Length) ? double.Parse(e.Args[num27 + 1]) : 0.0);
						Task.Delay(1500).ContinueWith(delegate
						{
							base.Dispatcher.Invoke(delegate
							{
								if (scrollTo > 0.0)
								{
									foreach (ScrollViewer item10 in FindAll<ScrollViewer>(w))
									{
										item10.ScrollToVerticalOffset(scrollTo);
									}
								}
							});
						});
						int num28 = Array.IndexOf(e.Args, "--shotdelay");
						Task.Delay((num28 >= 0 && num28 + 1 < e.Args.Length) ? int.Parse(e.Args[num28 + 1]) : 3000).ContinueWith(delegate
						{
							base.Dispatcher.Invoke(delegate
							{
								FrameworkElement frameworkElement2 = (FrameworkElement)w.Content;
								RenderTargetBitmap renderTargetBitmap3 = new RenderTargetBitmap((int)frameworkElement2.ActualWidth, (int)frameworkElement2.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
								DrawingVisual drawingVisual2 = new DrawingVisual();
								using (DrawingContext drawingContext2 = drawingVisual2.RenderOpen())
								{
									drawingContext2.DrawRectangle(w.Background, null, new Rect(0.0, 0.0, frameworkElement2.ActualWidth, frameworkElement2.ActualHeight));
									drawingContext2.DrawRectangle(new VisualBrush(frameworkElement2), null, new Rect(0.0, 0.0, frameworkElement2.ActualWidth, frameworkElement2.ActualHeight));
								}
								renderTargetBitmap3.Render(drawingVisual2);
								PngBitmapEncoder pngBitmapEncoder3 = new PngBitmapEncoder
								{
									Frames = { BitmapFrame.Create(renderTargetBitmap3) }
								};
								using FileStream stream3 = File.Create(shotPath2);
								pngBitmapEncoder3.Save(stream3);
							});
						});
					}
				}
				else if (arg == "qr")
				{
					Hub.Island.QrP.SetText("https://github.com");
					Hub.Island.Expand(Hub.Island.QrP, activate: false);
				}
				else if (arg == "widgets")
				{
					Task.Delay(4000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							DebugRenderWidgets(Path.Combine(Path.GetTempPath(), "vw_widgets.png"), (pi + 2 < e.Args.Length && !e.Args[pi + 2].StartsWith("--")) ? e.Args[pi + 2].Split(',') : null);
						});
					});
				}
				else if (arg == "standby")
				{
					Hub.Idle.Show();
				}
				else if (arg == "translate" && pi + 2 < e.Args.Length)
				{
					QuickTranslate.Debug(e.Args[pi + 2]);
				}
				else if (arg == "alarm")
				{
					Hub.Timer.Start(TimeSpan.FromSeconds(2L));
				}
				else if (arg == "shot")
				{
					ShotEditorWindow.Start();
				}
				else if (arg == "bugreport")
				{
					BugReport.Send();
				}
				else if (arg == "mediadump")
				{
					StringBuilder sbm = new StringBuilder();
					DispatcherTimer tm = new DispatcherTimer
					{
						Interval = TimeSpan.FromSeconds(1L)
					};
					int nn = 0;
					tm.Tick += delegate
					{
						MediaService media = Hub.Media;
						StringBuilder stringBuilder12 = sbm;
						StringBuilder.AppendInterpolatedStringHandler handler3 = new StringBuilder.AppendInterpolatedStringHandler(59, 10, stringBuilder12);
						handler3.AppendFormatted(nn);
						handler3.AppendLiteral("s | ");
						handler3.AppendFormatted(media.Title);
						handler3.AppendLiteral(" | ");
						handler3.AppendFormatted(media.Artist);
						handler3.AppendLiteral(" | ");
						handler3.AppendFormatted(media.Source);
						handler3.AppendLiteral(" | pos ");
						handler3.AppendFormatted((int)media.Position.TotalSeconds);
						handler3.AppendLiteral("s dur ");
						handler3.AppendFormatted((int)media.Duration.TotalSeconds);
						handler3.AppendLiteral("s | noTL ");
						handler3.AppendFormatted(media.NoTimeline);
						handler3.AppendLiteral(" | lyrics ");
						handler3.AppendFormatted(media.Lyrics?.Count ?? (-1));
						handler3.AppendLiteral(" synced ");
						handler3.AppendFormatted(media.LyricsSynced);
						handler3.AppendLiteral(" loading ");
						handler3.AppendFormatted(media.LyricsLoading);
						stringBuilder12.AppendLine(ref handler3);
						if (nn == 12 || nn == 26)
						{
							Hub.Media.Next();
						}
						if (++nn >= 40)
						{
							tm.Stop();
							File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_media.txt"), sbm.ToString());
						}
					};
					tm.Start();
				}
				else if (arg == "trimbench")
				{
					Task.Delay(3000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							Hub.Island.DebugTrimBench();
						});
					});
				}
				else if (arg == "clickbench")
				{
					Task.Delay(3000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							Hub.Island.DebugClickBench();
						});
					});
				}
				else if (arg == "resizetest")
				{
					WidgetConfig widgetConfig = new WidgetConfig
					{
						Type = "clock",
						X = 300.0,
						Y = 300.0,
						Scale = 1.5
					};
					DesktopWidgetWindow ww = new DesktopWidgetWindow(widgetConfig, new ClockWidget
					{
						Config = widgetConfig
					}, Hub.Widgets);
					ww.Show();
					Task.Delay(800).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							IntPtr handle = new WindowInteropHelper(ww).Handle;
							Native.SetWindowLongPtr(handle, -8, IntPtr.Zero);
							Native.SetWindowPos(handle, Native.HWND_TOPMOST, 0, 0, 0, 0, 19u);
							File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_rs.txt"), ww.ActualWidth + "x" + ww.ActualHeight);
						});
					});
				}
				else if (arg == "keystest")
				{
					KeysWidget keysWidget = new KeysWidget
					{
						Config = new WidgetConfig
						{
							Type = "keys",
							Id = "debugkeys"
						}
					};
					Window window = new Window();
					window.Content = keysWidget;
					window.SizeToContent = SizeToContent.WidthAndHeight;
					window.WindowStyle = WindowStyle.None;
					window.AllowsTransparency = true;
					window.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(30, 30, 36));
					window.Left = 300.0;
					window.Top = 300.0;
					window.Topmost = true;
					window.ShowInTaskbar = false;
					window.ShowActivated = false;
					window.Show();
					keysWidget.Attached();
				}
				else if (arg == "foldertest" && pi + 2 < e.Args.Length)
				{
					FolderWidget fw = new FolderWidget
					{
						Config = new WidgetConfig
						{
							Type = "folder",
							Id = "debugtest"
						}
					};
					Window window2 = new Window();
					window2.Content = fw;
					window2.SizeToContent = SizeToContent.WidthAndHeight;
					window2.WindowStyle = WindowStyle.None;
					window2.AllowsTransparency = true;
					window2.Background = System.Windows.Media.Brushes.Transparent;
					window2.Left = 300.0;
					window2.Top = 300.0;
					window2.Topmost = true;
					window2.ShowInTaskbar = false;
					window2.Show();
					fw.Attached();
					fw.DebugAdd(Directory.GetFiles(e.Args[pi + 2], "*.lnk"));
					Task.Delay(6000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							fw.DebugEjectFirst();
						});
					});
				}
				else if (arg == "fireworks")
				{
					NewYearMidnight.Celebrate(2027);
				}
				else if (arg == "pilltest")
				{
					Task.Delay(2500).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_pill.txt"), Hub.Island.DebugPillHit());
						});
					});
				}
				else if (arg == "timerfile" && pi + 2 < e.Args.Length)
				{
					StringBuilder stringBuilder4 = new StringBuilder();
					string[] array4 = File.ReadAllLines(e.Args[pi + 2]);
					foreach (string text3 in array4)
					{
						if (text3.Trim().Length > 0)
						{
							stringBuilder4.AppendLine(text3 + " => " + VoiceCommands.DebugTimer(text3));
						}
					}
					File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_timer.txt"), stringBuilder4.ToString());
				}
				else if (arg == "findfile" && pi + 2 < e.Args.Length)
				{
					string qf = e.Args[pi + 2];
					Task.Delay(9000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							StringBuilder stringBuilder11 = new StringBuilder();
							string[] array10 = File.ReadAllLines(qf);
							foreach (string text20 in array10)
							{
								if (text20.Trim().Length > 0)
								{
									stringBuilder11.AppendLine(text20 + " => " + VoiceCommands.DebugFind(text20));
								}
							}
							stringBuilder11.AppendLine("---- all apps: " + Hub.Apps.All.Count);
							foreach (AppEntry item11 in Hub.Apps.All)
							{
								stringBuilder11.AppendLine(item11.Name + " | " + item11.Path);
							}
							File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_find.txt"), stringBuilder11.ToString());
						});
					});
				}
				else if (arg == "findtest")
				{
					Task.Delay(6000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							StringBuilder stringBuilder10 = new StringBuilder();
							string[] array9 = new string[14]
							{
								"телеграм", "телеграмм", "дискорд", "стим", "хром", "эпик", "эксель", "яндекс музыку", "проводник", "калькулятор",
								"блокнот", "клод", "фотошоп", "диспетчер задач"
							};
							foreach (string text19 in array9)
							{
								stringBuilder10.AppendLine(text19 + " => " + VoiceCommands.DebugFind(text19));
							}
							File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_find.txt"), stringBuilder10.ToString());
						});
					});
				}
				else if (arg == "timerpage")
				{
					Hub.Timer.Start(TimeSpan.FromMinutes(5L));
					Hub.Island.Expand(Hub.Island.TimerP, activate: false);
				}
				else if (arg == "icontest")
				{
					Task.Delay(5000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							StringBuilder stringBuilder9 = new StringBuilder();
							foreach (AppEntry item12 in Hub.Apps.All.Where((AppEntry x) => x.Path.StartsWith("shell:", StringComparison.OrdinalIgnoreCase) || x.Name.Contains("Проводник") || x.Name.Contains("Explorer") || x.Name.Contains("Spotify") || x.Name.Contains("Яндекс")).Take(60))
							{
								BitmapSource bitmapSource = IconCache.ForFile(item12.Path) as BitmapSource;
								string text18 = "null";
								if (bitmapSource != null)
								{
									byte[] array7 = new byte[bitmapSource.PixelWidth * bitmapSource.PixelHeight * 4];
									try
									{
										new FormatConvertedBitmap(bitmapSource, PixelFormats.Bgra32, null, 0.0).CopyPixels(array7, bitmapSource.PixelWidth * 4, 0);
									}
									catch
									{
									}
									int num34 = 0;
									for (int num35 = 3; num35 < array7.Length; num35 += 4)
									{
										if (array7[num35] > 20)
										{
											num34++;
										}
									}
									text18 = bitmapSource.PixelWidth + "x" + bitmapSource.PixelHeight + " " + bitmapSource.Format.ToString() + " visible=" + num34;
								}
								stringBuilder9.AppendLine(item12.Name + " | " + item12.Path + " | " + text18);
							}
							File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_icons.txt"), stringBuilder9.ToString());
							DrawingVisual drawingVisual = new DrawingVisual();
							using (DrawingContext drawingContext = drawingVisual.RenderOpen())
							{
								drawingContext.DrawRectangle(System.Windows.Media.Brushes.DimGray, null, new Rect(0.0, 0.0, 576.0, 72.0));
								int num36 = 0;
								string[] array8 = new string[8] { "Проводник", "Яндекс", "Калькулятор", "Медиаплеер", "Настройки", "Терминал", "Блокнот", "Фотографии" };
								foreach (string nm in array8)
								{
									AppEntry appEntry = Hub.Apps.All.FirstOrDefault((AppEntry x) => x.Name.StartsWith(nm));
									ImageSource imageSource = ((appEntry == null) ? null : IconCache.ForFile(appEntry.Path));
									if (imageSource != null)
									{
										drawingContext.DrawImage(imageSource, new Rect(num36 * 72 + 8, 8.0, 56.0, 56.0));
									}
									num36++;
								}
							}
							RenderTargetBitmap renderTargetBitmap2 = new RenderTargetBitmap(576, 72, 96.0, 96.0, PixelFormats.Pbgra32);
							renderTargetBitmap2.Render(drawingVisual);
							PngBitmapEncoder pngBitmapEncoder2 = new PngBitmapEncoder
							{
								Frames = { BitmapFrame.Create(renderTargetBitmap2) }
							};
							using FileStream stream2 = File.Create(Path.Combine(Path.GetTempPath(), "vw_icons.png"));
							pngBitmapEncoder2.Save(stream2);
						});
					});
				}
				else if (arg == "lyrtest")
				{
					_2 = Task.Run(async delegate
					{
						(string, string, int)[] array5 = new(string, string, int)[21]
						{
							("Miyagi & Andy Panda", "Kosandra", 0),
							("Скриптонит", "Космос", 0),
							("MACAN", "ASPHALT 8", 0),
							("Баста", "Сансара", 0),
							("Zivert", "Life", 0),
							("HammAli & Navai", "Пустите меня на танцпол", 0),
							("INSTASAMKA", "За деньги да", 0),
							("JONY", "Комета", 0),
							("Ramil'", "Вся такая", 0),
							("ANNA ASTI", "Царица", 0),
							("Кино", "Группа крови", 0),
							("Max Korzh", "Малый повзрослел", 0),
							("Big Baby Tape", "Gimme The Loot", 0),
							("The Weeknd", "Blinding Lights", 0),
							("", "Король и Шут — Лесник", 0),
							("Король и Шут", "Лесник (Remastered 2023)", 0),
							("Scriptonite", "Космос", 0),
							("Мияги", "Kosandra", 0),
							("Кино", "Звезда по имени Солнце - Remastered 2019", 0),
							("Баста", "Сансара", 81),
							("Miyagi & Andy Panda", "Kosandra", 300)
						};
						StringBuilder sb = new StringBuilder();
						(string, string, int)[] array6 = array5;
						for (int num33 = 0; num33 < array6.Length; num33++)
						{
							(string, string, int) tuple6 = array6[num33];
							string item4 = tuple6.Item1;
							string item5 = tuple6.Item2;
							int item6 = tuple6.Item3;
							StringBuilder stringBuilder8 = sb;
							string text14 = item4;
							string text15 = item5;
							string text16 = item6.ToString();
							string text17 = await Hub.Media.DebugLyrics(item4, item5, item6);
							stringBuilder8.AppendLine(text14 + " | " + text15 + " | " + text16 + " => " + text17);
						}
						File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_lyr.txt"), sb.ToString());
					});
				}
				else if (arg == "voltest")
				{
					double num29 = AudioVolume.Get01();
					AudioVolume.Set01(0.37);
					double value2 = AudioVolume.Get01();
					(double, bool, string) tuple4 = AudioDevices.Snapshot();
					AudioVolume.Set01(num29);
					File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_vol.txt"), $"before {num29:0.00} after {value2:0.00} naudio {tuple4.Item1:0.00} restored {AudioVolume.Get01():0.00} dev {tuple4.Item3}");
				}
				else if (arg == "modeldl")
				{
					_2 = Task.Run(async delegate
					{
						bool flag5 = await VoiceService.DownloadModel(null);
						File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_model.txt"), flag5 + " " + VoiceService.LastDownloadError);
					});
				}
				else if (arg == "vpnfind")
				{
					Task.Delay(4000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_vpn.txt"), (SystemControl.VpnApp()?.Name ?? "null") + " | " + Hub.Apps.All.Count);
						});
					});
				}
				else if (arg == "vpnsettings")
				{
					Hub.Island.OpenSettings("vpn");
				}
				else if (arg == "bench")
				{
					Hub.Island.DebugSwitchBench();
				}
				else if (arg == "livewall")
				{
					_2 = LiveWall.SelfTest(Environment.GetEnvironmentVariable("VW_LIVEWALL"));
				}
				else if (arg == "smoothtest")
				{
					_2 = Task.Delay(4000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(SmoothTest);
					});
				}
				else if (arg == "tractortest" && pi + 3 < e.Args.Length)
				{
					string td = e.Args[pi + 2];
					double tl = double.Parse(e.Args[pi + 3]);
					_2 = Task.Delay(5000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							DesktopSnowWindow.DebugTractors(td, tl);
						});
					});
				}
				else if (arg == "bugtest")
				{
					_2 = Task.Delay(4000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(BugTest);
					});
				}
				else if (arg == "fixtest")
				{
					_2 = Task.Delay(4000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(FixTest);
					});
				}
				else if (arg == "netcheck")
				{
					_2 = Friends.NetCheck().ContinueWith(delegate(Task<string> t)
					{
						File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_net.txt"), t.Result);
					});
				}
				else if (arg == "mygames")
				{
					StringBuilder stringBuilder5 = new StringBuilder();
					foreach (GameRef item13 in Friends.MyGames())
					{
						stringBuilder5.AppendLine(item13.Name + " | " + item13.App + " | " + ((item13.Last > 0) ? DateTimeOffset.FromUnixTimeSeconds(item13.Last).LocalDateTime.ToString("dd.MM HH:mm") : "-"));
					}
					stringBuilder5.AppendLine("== выбор для Dimon:");
					foreach (GameRef item14 in Friends.InviteChoices("Dimon"))
					{
						stringBuilder5.AppendLine(item14.Name + (Friends.FriendHas("Dimon", item14) ? " (у обоих)" : ""));
					}
					File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_games.txt"), stringBuilder5.ToString());
				}
				else if (arg == "benchlate")
				{
					Task.Delay(9000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							Hub.Island.DebugSwitchBench();
						});
					});
				}
				else if (arg == "perchtest")
				{
					Hub.Island.DebugPerchTest();
				}
				else if (arg == "weekcard")
				{
					Typing.DebugFill();
					WeekCard.SaveTo(Path.Combine(Path.GetTempPath(), "vw_week.png"));
				}
				else if (arg == "weekfake")
				{
					ScreenTime.DebugFill();
					Typing.DebugFill();
					Settings.Current.PerchPet = "ginger";
					WeekCard.SaveTo(Path.Combine(Path.GetTempPath(), "vw_week.png"));
				}
				else if (arg == "steamreal")
				{
					string text4 = SteamWatch.DebugScan();
					string text5 = SteamWatch.DebugScan();
					File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_steamreal.txt"), text4 + " | " + text5);
					Shutdown();
				}
				else if (arg == "steamtest")
				{
					string path4 = (SteamWatch.TestDir = Path.Combine(Path.GetTempPath(), "vw_steamtest"));
					string path5 = Path.Combine(path4, "logs", "content_log.txt");
					StringBuilder stringBuilder6 = new StringBuilder();
					string[] array4 = new string[8] { "0", "1", "2", "3", "4", "5", "6", "7" };
					foreach (string text6 in array4)
					{
						string path6 = Path.Combine(path4, "step" + text6 + ".txt");
						if (File.Exists(path6))
						{
							File.AppendAllText(path5, File.ReadAllText(path6));
						}
						string text7 = Path.Combine(path4, "acf" + text6 + ".txt");
						if (File.Exists(text7))
						{
							string text8 = Path.Combine(path4, "steamapps", "appmanifest_1151340.acf");
							File.Copy(text7, text8, overwrite: true);
							File.SetLastWriteTime(text8, DateTime.Now.AddSeconds(int.Parse(text6)));
						}
						stringBuilder6.AppendLine(text6 + ": " + SteamWatch.DebugScan());
					}
					File.WriteAllText(Path.Combine(path4, "result.txt"), stringBuilder6.ToString());
					Shutdown();
				}
				else if (arg == "weekwin")
				{
					Typing.DebugFill();
					WeekCardWindow.ShowCard();
				}
				else if (arg == "crosstest")
				{
					string text9 = StickyKeys.Flags();
					StickyKeys.Suppress(on: true);
					string text10 = StickyKeys.Flags();
					StickyKeys.Suppress(on: false);
					string text11 = StickyKeys.Flags();
					File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_sticky.txt"), text9 + " | " + text10 + " | " + text11);
				}
				else if (arg == "iconstest")
				{
					Dictionary<string, (int, int)> dictionary = DesktopIcons.Save();
					File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_icons.txt"), dictionary.Count + " | " + string.Join(" | ", dictionary.Take(8)) + " | wallapp=" + Wallpapers.OtherApp());
				}
				else if (arg == "savetest")
				{
					string contents2;
					try
					{
						Settings.Current.WallMode = "theme";
						Settings.Current.WallChanged = DateTime.Now;
						contents2 = JsonSerializer.Serialize(Settings.Current).Length + " ok";
					}
					catch (Exception ex5)
					{
						contents2 = ex5.ToString();
					}
					File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_save.txt"), contents2);
				}
				else if (arg == "walltest")
				{
					string path7 = Path.Combine(Path.GetTempPath(), "vw_walls");
					ThemeDef[] themes = ThemeManager.Themes;
					foreach (ThemeDef themeDef in themes)
					{
						(string, string)[] styles = WallArt.Styles;
						for (int num30 = 0; num30 < styles.Length; num30++)
						{
							string item = styles[num30].Item1;
							Wallpapers.Save(WallArt.Render(themeDef, item, 960, 540), Path.Combine(path7, themeDef.Id + "-" + item + ".png"));
						}
					}
					(int w, int h) tuple5 = Wallpapers.ScreenPx();
					int item2 = tuple5.w;
					int item3 = tuple5.h;
					DateTime now = DateTime.Now;
					Wallpapers.Save(WallArt.Render(ThemeManager.Themes[0], "hills", item2, item3), Path.Combine(path7, "full.png"));
					File.WriteAllText(Path.Combine(path7, "info.txt"), $"{item2}x{item3} {(DateTime.Now - now).TotalMilliseconds:0} ms | wall={Wallpapers.Current()} | left={TaskbarLook.IconsLeft} autohide={TaskbarLook.AutoHide}");
				}
				else if (arg == "pingtest")
				{
					_2 = NetPing.Check().ContinueWith(delegate(Task<string> t)
					{
						File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_ping.txt"), t.Result);
					});
					NetPing.DebugLag();
				}
				else if (arg == "awaketest")
				{
					KeepAwake.Toggle();
				}
				else if (arg == "gammatest")
				{
					DayNight.Gamma(0.67);
					Task.Delay(4000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							DayNight.Gamma(0.0);
						});
					});
				}
				else if (arg == "pawtest")
				{
					CatArt.DebugPaws(Path.Combine(Path.GetTempPath(), "vw_paws.png"));
				}
				else if (arg == "opentest")
				{
					Hub.Island.DebugOpenTest();
				}
				else if (arg == "screentime")
				{
					ScreenTime.DebugFill();
					if (Array.IndexOf(e.Args, "--devfake") >= 0)
					{
						DeviceBattery.DebugFake();
					}
					Hub.Island.Expand(Hub.Island.ControlP, activate: false);
					if (Array.IndexOf(e.Args, "--list") >= 0)
					{
						Hub.Island.ControlP.ShowScreenTime();
					}
					int num31 = Array.IndexOf(e.Args, "--shotx");
					if (num31 >= 0 && num31 + 1 < e.Args.Length)
					{
						string shotPath = e.Args[num31 + 1];
						Task.Delay(4500).ContinueWith(delegate
						{
							base.Dispatcher.Invoke(delegate
							{
								if (Array.IndexOf(e.Args, "--devfake") >= 0)
								{
									DeviceBattery.DebugFake();
								}
								Hub.Island.RefreshSizeIfNeeded();
							});
						});
						Task.Delay(6500).ContinueWith(delegate
						{
							base.Dispatcher.Invoke(delegate
							{
								FrameworkElement frameworkElement = (FrameworkElement)Hub.Island.Content;
								RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap((int)(frameworkElement.ActualWidth * 3.0), (int)(frameworkElement.ActualHeight * 3.0), 288.0, 288.0, PixelFormats.Pbgra32);
								renderTargetBitmap.Render(frameworkElement);
								PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder
								{
									Frames = { BitmapFrame.Create(renderTargetBitmap) }
								};
								using FileStream stream = File.Create(shotPath);
								pngBitmapEncoder.Save(stream);
							});
						});
					}
				}
				else if (arg == "stcheck")
				{
					TimeSpan t2 = ScreenTime.Total(DateTime.Today);
					StringBuilder log = new StringBuilder();
					for (int num32 = 1; num32 <= 6; num32++)
					{
						int qq = num32;
						Task.Delay(qq * 10000).ContinueWith((Task __) => base.Dispatcher.Invoke(delegate
						{
							StringBuilder stringBuilder7 = log;
							StringBuilder.AppendInterpolatedStringHandler handler2 = new StringBuilder.AppendInterpolatedStringHandler(28, 3, stringBuilder7);
							handler2.AppendFormatted(qq * 10);
							handler2.AppendLiteral(" с: насчитано ");
							handler2.AppendFormatted((ScreenTime.Total(DateTime.Today) - t2).TotalSeconds, "0");
							handler2.AppendLiteral(" с, простой ");
							handler2.AppendFormatted(IdleWatcher.IdleSeconds(), "0");
							handler2.AppendLiteral(" с");
							return stringBuilder7.AppendLine(ref handler2);
						}));
					}
					Task.Delay(61000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_st.txt"), log.ToString());
						});
					});
				}
				else if (arg == "batterytest")
				{
					Task.Delay(14000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_battery.txt"), DeviceBattery.Dump());
						});
					});
				}
				else if (arg == "calltest")
				{
					Task.Delay(7000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_calls.txt"), "сейчас: " + (Hub.Island.CallNow?.App ?? "нет") + " · все: " + string.Join(", ", (Hub.Island.CallsAll ?? new List<MediaUse>()).Select((MediaUse c) => c.App + " с " + c.Since.ToString("HH:mm:ss"))));
						});
					});
				}
				else if (arg == "ffinstall")
				{
					_2 = Task.Run(async delegate
					{
						string text13 = await base.Dispatcher.Invoke(() => ScreenRecorder.InstallFfmpeg());
						File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_ff.txt"), text13 ?? "null");
					});
				}
				else if (arg == "gamesummary" && pi + 2 < e.Args.Length)
				{
					Hub.Island.DebugSessionSummary(e.Args[pi + 2]);
				}
				else if (arg == "gifwidget" && pi + 2 < e.Args.Length)
				{
					GifWidget gifWidget = new GifWidget
					{
						Config = new WidgetConfig
						{
							Type = "gif",
							Data = JsonSerializer.Serialize(e.Args[pi + 2])
						}
					};
					Window window3 = new Window();
					window3.Content = gifWidget;
					window3.SizeToContent = SizeToContent.WidthAndHeight;
					window3.WindowStyle = WindowStyle.None;
					window3.Left = 100.0;
					window3.Top = 100.0;
					window3.Topmost = true;
					window3.ShowInTaskbar = false;
					window3.Show();
					gifWidget.Attached();
				}
				else if (arg == "shelf")
				{
					Hub.Island.Expand(Hub.Island.ClipP, activate: false);
					Hub.Island.ClipP.ShowShelf();
				}
				else if (arg == "receive")
				{
					Hub.Island.ReceiveFromPhone();
					File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_share_url.txt"), Hub.Island.PhoneP.Url ?? "none");
				}
				else if (arg == "shotedit" && pi + 2 < e.Args.Length)
				{
					ShotEditorWindow.EditImage(new BitmapImage(new Uri(e.Args[pi + 2])));
				}
				else if (arg == "shotresult" && pi + 2 < e.Args.Length)
				{
					ShotEditorWindow.ShotResult(new BitmapImage(new Uri(e.Args[pi + 2])), e.Args[pi + 2]);
				}
				else if (arg == "translate")
				{
					Hub.Island.OcrP.SetText("Hello! This is a quick test of the free translator.\nIt should become Russian text.");
					Hub.Island.Expand(Hub.Island.OcrP, activate: false);
					Hub.Island.OcrP.ShowTranslation();
				}
				else if (arg == "game")
				{
					Hub.Island.Expand(Hub.Island.GameP, activate: false);
				}
				else if (arg == "share" && pi + 2 < e.Args.Length)
				{
					Hub.Island.SharePhone(new string[1] { e.Args[pi + 2] });
					File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_share_url.txt"), Hub.Island.PhoneP.Url ?? "none");
				}
				else if (arg == "vadtest" && pi + 2 < e.Args.Length)
				{
					File.WriteAllText(Path.Combine(Path.GetTempPath(), "vw_vad.txt"), DebugVad(e.Args[pi + 2]));
				}
				else if (arg == "voicetest" && pi + 2 < e.Args.Length)
				{
					File.Copy(e.Args[pi + 2], Path.Combine(VoiceService.ModelsDir, "cmd.wav"), overwrite: true);
					Hub.Voice.DebugRecognize();
				}
				else if (arg == "dictatetest" && pi + 2 < e.Args.Length)
				{
					File.Copy(e.Args[pi + 2], Path.Combine(VoiceService.ModelsDir, "cmd.wav"), overwrite: true);
					Task.Delay(2500).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							Hub.Voice.DebugDictate();
						});
					});
				}
				else if (arg == "rec")
				{
					Hub.Recorder.Start();
					Task.Delay(5000).ContinueWith(delegate
					{
						base.Dispatcher.Invoke(delegate
						{
							Hub.Recorder.Stop();
						});
					});
				}
				else if (arg == "ocr" && pi + 2 < e.Args.Length)
				{
					string path3 = e.Args[pi + 2];
					base.Dispatcher.InvokeAsync((Func<Task>)async delegate
					{
						using Bitmap bmp = new Bitmap(path3);
						string text12 = await ScreenTools.Ocr(bmp);
						Hub.Island.OcrP.SetText(text12);
						Hub.Island.Expand(Hub.Island.OcrP, activate: false);
					});
				}
			});
		});
	}

	private static void ShowBackdrop()
	{
		Window w = new Window
		{
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.NoResize,
			Topmost = true,
			ShowInTaskbar = false,
			ShowActivated = false,
			Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(13, 11, 26))
		};
		w.SourceInitialized += delegate
		{
			IntPtr handle = new WindowInteropHelper(w).Handle;
			Rectangle bounds = Screen.PrimaryScreen.Bounds;
			Native.SetWindowPos(handle, Native.HWND_TOPMOST, bounds.Left, bounds.Top, bounds.Width, bounds.Height, 16u);
			Native.SetWindowPos(new WindowInteropHelper(Hub.Island).Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, 19u);
		};
		w.Show();
	}

	private static void DebugRenderWidgets(string path, string[] only = null)
	{
		WrapPanel wrap = new WrapPanel
		{
			Width = 1500.0
		};
		WidgetInfo[] all = WidgetCatalog.All;
		foreach (WidgetInfo widgetInfo in all)
		{
			if (only == null || Array.IndexOf(only, widgetInfo.Type) >= 0)
			{
				WidgetView widgetView = widgetInfo.Create();
				widgetView.Config = new WidgetConfig
				{
					Type = widgetInfo.Type
				};
				widgetView.Margin = new Thickness(14.0);
				wrap.Children.Add(widgetView);
				widgetView.Attached();
				widgetView.Tick();
			}
		}
		Border host = new Border
		{
			Child = wrap,
			Padding = new Thickness(20.0),
			Background = new LinearGradientBrush(System.Windows.Media.Color.FromRgb(40, 60, 110), System.Windows.Media.Color.FromRgb(120, 70, 140), 45.0)
		};
		Window win = new Window
		{
			Content = host,
			SizeToContent = SizeToContent.WidthAndHeight,
			Left = -5000.0,
			Top = -5000.0,
			ShowInTaskbar = false,
			WindowStyle = WindowStyle.None,
			ShowActivated = false
		};
		win.Show();
		win.Dispatcher.BeginInvoke((Action)delegate
		{
			foreach (WidgetView child in wrap.Children)
			{
				child.Tick();
			}
			RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap((int)host.ActualWidth, (int)host.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
			renderTargetBitmap.Render(host);
			PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder
			{
				Frames = { BitmapFrame.Create(renderTargetBitmap) }
			};
			using (FileStream stream = File.Create(path))
			{
				pngBitmapEncoder.Save(stream);
			}
			win.Close();
		}, DispatcherPriority.ApplicationIdle);
	}

	private static string DebugVad(string file)
	{
		StringBuilder stringBuilder = new StringBuilder();
		using WaveFileReader waveFileReader = new WaveFileReader(file);
		int channels = waveFileReader.WaveFormat.Channels;
		byte[] array = new byte[waveFileReader.WaveFormat.SampleRate * 60 / 1000 * channels * 4];
		VoiceGate voiceGate = new VoiceGate();
		double num = 0.0;
		double num2 = -1.0;
		double num3 = -1.0;
		int num4;
		while ((num4 = waveFileReader.Read(array, 0, array.Length)) > 0)
		{
			double num5 = 0.0;
			int num6 = 0;
			for (int i = 0; i + channels * 4 <= num4; i += channels * 4)
			{
				double num7 = 0.0;
				for (int j = 0; j < channels; j++)
				{
					num7 = Math.Max(num7, Math.Abs(BitConverter.ToSingle(array, i + j * 4)));
				}
				num5 += num7 * num7;
				num6++;
			}
			voiceGate.Feed((num6 > 0) ? Math.Sqrt(num5 / (double)num6) : 0.0, num);
			if (voiceGate.Heard && num3 < 0.0)
			{
				num3 = num;
			}
			if (voiceGate.Heard && num2 < 0.0 && num - voiceGate.LastVoiceMs > 1400.0)
			{
				num2 = num;
			}
			num += 60.0;
		}
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(42, 7, stringBuilder2);
		handler.AppendLiteral("heard=");
		handler.AppendFormatted(voiceGate.Heard);
		handler.AppendLiteral(" at=");
		handler.AppendFormatted(num3);
		handler.AppendLiteral(" stop=");
		handler.AppendFormatted(num2);
		handler.AppendLiteral(" lastVoice=");
		handler.AppendFormatted(voiceGate.LastVoiceMs);
		handler.AppendLiteral(" max=");
		handler.AppendFormatted(voiceGate.MaxLevel, "0.0000");
		handler.AppendLiteral(" thr=");
		handler.AppendFormatted(voiceGate.Threshold, "0.0000");
		handler.AppendLiteral(" len=");
		handler.AppendFormatted(num);
		stringBuilder2.AppendLine(ref handler);
		return stringBuilder.ToString();
	}

	private static IEnumerable<T> FindAll<T>(DependencyObject d) where T : DependencyObject
	{
		if (d == null)
		{
			yield break;
		}
		if (d is T match)
		{
			yield return match;
		}
		for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++)
		{
			foreach (T item in FindAll<T>(VisualTreeHelper.GetChild(d, i)))
			{
				yield return item;
			}
		}
	}

	public static void OpenTelegram()
	{
		try
		{
			Process.Start(new ProcessStartInfo("https://t.me/visualwinda")
			{
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private static void Go(Action a)
	{
		try
		{
			a();
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	public static void IslandFailed(Exception ex)
	{
		StartFailed(Environment.GetCommandLineArgs().Skip(1).ToArray(), ex);
	}

	private static void StartFailed(string[] args, Exception ex)
	{
		if (Array.IndexOf(args, "--safe") < 0 || StartGuard.SafeIgnored)
		{
			try
			{
				string value = (TestMode ? (string.Join(" ", args) + " ") : "");
				Process.Start(new ProcessStartInfo(Environment.ProcessPath, $"{value}--safe --after {Environment.ProcessId}")
				{
					UseShellExecute = false
				});
				Log.Write("startup: остров не запустился, пробую безопасный запуск");
				Environment.Exit(1);
			}
			catch (Exception ex2)
			{
				Log.Write(ex2);
			}
		}
		if (!TestMode)
		{
			System.Windows.MessageBox.Show(Loc.Pick("Visual Winda не смогла запуститься.\n\n" + ex.Message + "\n\nСкачайте свежую версию в канале t.me/visualwinda и запустите поверх, настройки останутся. Если не помогло, напишите в чат канала.", "Visual Winda couldn't start.\n\n" + ex.Message + "\n\nDownload the latest version from t.me/visualwinda and install it over this one, your settings will stay. If that doesn't help, write in the channel chat.", "Visual Winda не вдалося запуститися.\n\n" + ex.Message + "\n\nЗавантажте свіжу версію в каналі t.me/visualwinda і встановіть поверх, налаштування залишаться. Якщо не допомогло, напишіть у чат каналу."), "Visual Winda", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
		Environment.Exit(1);
	}

	private static (long, DateTime) ExeStamp()
	{
		try
		{
			FileInfo fileInfo = new FileInfo(Environment.ProcessPath);
			return (fileInfo.Length, fileInfo.LastWriteTimeUtc);
		}
		catch
		{
			return default((long, DateTime));
		}
	}

	public static void Restart()
	{
		bool flag = false;
		for (int i = 0; i < 20; i++)
		{
			if (flag)
			{
				break;
			}
			try
			{
				using Process process = Process.Start(new ProcessStartInfo(Environment.ProcessPath, "--after " + Environment.ProcessId)
				{
					UseShellExecute = false,
					WorkingDirectory = Path.GetDirectoryName(Environment.ProcessPath)
				});
				flag = process != null;
			}
			catch (Exception ex)
			{
				if (i == 0 || i == 19)
				{
					Log.Write("restart: " + ex.Message);
				}
				Thread.Sleep(500);
			}
		}
		if (!flag)
		{
			try
			{
				Process.Start(new ProcessStartInfo("cmd.exe", "/c timeout /t 2 /nobreak >nul & start \"\" \"" + Environment.ProcessPath + "\"")
				{
					CreateNoWindow = true,
					UseShellExecute = false
				});
			}
			catch
			{
			}
		}
		((App)System.Windows.Application.Current).Quit();
	}

	public void Quit()
	{
		ScreenRecorder rec = Hub.Recorder;
		if (!_quitting && rec != null && (rec.Recording || rec.Busy))
		{
			_quitting = true;
			rec.Changed += Next;
			Next();
			return;
		}
		StartGuard.Alive();
		DesktopSnowWindow.SaveNow();
		try
		{
			_tray?.Dispose();
		}
		catch
		{
		}
		try
		{
			Hub.Widgets?.Quit();
		}
		catch
		{
		}
		try
		{
			Hub.Pet?.Stop();
		}
		catch
		{
		}
		try
		{
			Hub.Island?.Shutdown();
		}
		catch
		{
		}
		try
		{
			ScreenTime.Save();
		}
		catch
		{
		}
		try
		{
			Typing.Save();
		}
		catch
		{
		}
		try
		{
			StickyKeys.Suppress(on: false);
		}
		catch
		{
		}
		try
		{
			KeepAwake.Set(on: false);
		}
		catch
		{
		}
		try
		{
			DayNight.Reset();
		}
		catch
		{
		}
		Shutdown();
		void Next()
		{
			if (!rec.Busy)
			{
				if (rec.Recording)
				{
					rec.Stop();
				}
				else
				{
					base.Dispatcher.BeginInvoke(new Action(Quit));
				}
			}
		}
	}
}
