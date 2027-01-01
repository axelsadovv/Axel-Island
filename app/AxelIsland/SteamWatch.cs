using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Win32;

namespace AxelIsland;

public static class SteamWatch
{
	public sealed record Job(string AppId, string Name, int? Percent, double Speed, bool Installing, bool Fresh, bool Preparing = false);

	private sealed class Manifest
	{
		public DateTime Written;

		public string Id;

		public string Name;

		public string Lib;

		public long Flags;

		public long ToDl;

		public long Dl;

		public long ToStage;

		public long Staged;
	}

	private const long Installed = 4L;

	private const long UpdateRunning = 256L;

	private const long Paused = 512L;

	private const long UpdateStarted = 1024L;

	private const long Downloading = 1048576L;

	private const long Staging = 2097152L;

	private const long Committing = 4194304L;

	private static readonly Dictionary<string, Manifest> _acf = new Dictionary<string, Manifest>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, bool> _running = new Dictionary<string, bool>();

	private static List<string> _libs;

	private static DateTime _libsAt;

	private static DispatcherTimer _t;

	private static bool _busy;

	private static bool _first = true;

	private static double _speed;

	private static readonly Dictionary<string, string> _phase = new Dictionary<string, string>();

	private static readonly Dictionary<string, DateTime> _phaseAt = new Dictionary<string, DateTime>();

	private static readonly Dictionary<string, string> _state = new Dictionary<string, string>();

	private static string _logPath;

	private static long _logPos = -1L;

	private static long _netPrev = -1L;

	private static DateTime _netAt;

	private static string _acfId;

	private static long _acfDl = -1L;

	private static long _netSinceAcf;

	public static string TestDir;

	public static Job Active { get; private set; }

	public static event Action Changed;

	public static event Action<string, string, bool> Finished;

	public static void Start()
	{
		if (_t == null)
		{
			_t = new DispatcherTimer
			{
				Interval = Perf.Slow(TimeSpan.FromSeconds(3L))
			};
			_t.Tick += async delegate
			{
				await PollAsync();
			};
			_t.Start();
		}
	}

	private static async Task PollAsync()
	{
		if (_busy)
		{
			return;
		}
		if (!Settings.Current.SteamDownloads)
		{
			if (Active != null)
			{
				Active = null;
				SteamWatch.Changed?.Invoke();
			}
			return;
		}
		_busy = true;
		try
		{
			(Job, List<(string, string, bool)>) obj = await Task.Run((Func<(Job, List<(string, string, bool)>)>)Scan);
			var (job, _) = obj;
			foreach (var (arg, arg2, arg3) in obj.Item2)
			{
				SteamWatch.Finished?.Invoke(arg2, arg, arg3);
			}
			if (job != Active)
			{
				Active = job;
				SteamWatch.Changed?.Invoke();
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
		finally
		{
			_busy = false;
		}
	}

	public static List<string> Libraries()
	{
		if (TestDir != null)
		{
			return new List<string> { Path.Combine(TestDir, "steamapps") };
		}
		if (_libs != null && (DateTime.Now - _libsAt).TotalMinutes < 2.0)
		{
			return _libs;
		}
		List<string> list = new List<string>();
		string text = Registry.GetValue("HKEY_CURRENT_USER\\Software\\Valve\\Steam", "SteamPath", null) as string;
		if (!string.IsNullOrEmpty(text))
		{
			string text2 = Path.Combine(text.Replace('/', '\\'), "steamapps");
			list.Add(text2);
			string path = Path.Combine(text2, "libraryfolders.vdf");
			try
			{
				if (File.Exists(path))
				{
					foreach (Match item in Regex.Matches(File.ReadAllText(path), "\"path\"\\s+\"([^\"]+)\""))
					{
						list.Add(Path.Combine(item.Groups[1].Value.Replace("\\\\", "\\"), "steamapps"));
					}
				}
			}
			catch
			{
			}
		}
		_libs = list.Distinct<string>(StringComparer.OrdinalIgnoreCase).Where(Directory.Exists).ToList();
		_libsAt = DateTime.Now;
		return _libs;
	}

	private static long Num(string txt, string key)
	{
		Match match = Regex.Match(txt, "\"" + key + "\"\\s+\"(\\d+)\"");
		if (!match.Success || !long.TryParse(match.Groups[1].Value, out var result))
		{
			return 0L;
		}
		return result;
	}

	public static string AppName(int id)
	{
		foreach (string item in Libraries())
		{
			string path = Path.Combine(item, "appmanifest_" + id + ".acf");
			if (File.Exists(path))
			{
				string text = Read(path, item)?.Name;
				if (!string.IsNullOrWhiteSpace(text))
				{
					return text;
				}
			}
		}
		return null;
	}

	private static Manifest Read(string path, string lib)
	{
		DateTime lastWriteTimeUtc = File.GetLastWriteTimeUtc(path);
		if (_acf.TryGetValue(path, out var value) && value.Written == lastWriteTimeUtc)
		{
			return value;
		}
		string text;
		try
		{
			using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
			using StreamReader streamReader = new StreamReader(stream);
			text = streamReader.ReadToEnd();
		}
		catch
		{
			return value;
		}
		Manifest manifest = new Manifest
		{
			Written = lastWriteTimeUtc,
			Lib = lib,
			Id = Regex.Match(text, "\"appid\"\\s+\"(\\d+)\"").Groups[1].Value,
			Name = Regex.Match(text, "\"name\"\\s+\"([^\"]+)\"").Groups[1].Value,
			Flags = Num(text, "StateFlags"),
			ToDl = Num(text, "BytesToDownload"),
			Dl = Num(text, "BytesDownloaded"),
			ToStage = Num(text, "BytesToStage"),
			Staged = Num(text, "BytesStaged")
		};
		_acf[path] = manifest;
		return manifest;
	}

	private static bool Busy(Manifest m)
	{
		if ((m.Flags & 0x700500) != 0L)
		{
			return (m.Flags & 0x200) == 0;
		}
		return false;
	}

	private static long FolderSize(string dir)
	{
		long num = 0L;
		int num2 = 0;
		try
		{
			foreach (FileInfo item in new DirectoryInfo(dir).EnumerateFiles("*", SearchOption.AllDirectories))
			{
				num += item.Length;
				if (++num2 > 4000)
				{
					break;
				}
			}
		}
		catch
		{
		}
		return num;
	}

	private static void ReadLog()
	{
		try
		{
			if (_logPath == null && TestDir != null)
			{
				_logPath = Path.Combine(TestDir, "logs", "content_log.txt");
			}
			if (_logPath == null)
			{
				string text = Registry.GetValue("HKEY_CURRENT_USER\\Software\\Valve\\Steam", "SteamPath", null) as string;
				if (string.IsNullOrEmpty(text))
				{
					return;
				}
				_logPath = Path.Combine(text.Replace('/', '\\'), "logs", "content_log.txt");
			}
			if (!File.Exists(_logPath))
			{
				return;
			}
			using FileStream fileStream = new FileStream(_logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
			long length = fileStream.Length;
			if (_logPos < 0 || length < _logPos)
			{
				_logPos = Math.Max(0L, length - 1048576);
			}
			if (length == _logPos)
			{
				return;
			}
			fileStream.Seek(_logPos, SeekOrigin.Begin);
			byte[] array = new byte[length - _logPos];
			int i;
			int num;
			for (i = 0; i < array.Length; i += num)
			{
				num = fileStream.Read(array, i, array.Length - i);
				if (num <= 0)
				{
					break;
				}
			}
			string @string = Encoding.UTF8.GetString(array, 0, i);
			int num2 = @string.LastIndexOf('\n');
			if (num2 < 0)
			{
				return;
			}
			_logPos += Encoding.UTF8.GetByteCount(@string.Substring(0, num2 + 1));
			foreach (Match item in Regex.Matches(@string.Substring(0, num2), "\\[([\\d\\- :]+)\\] AppID (\\d+) App update changed : ([^\\r\\n]*)"))
			{
				_phase[item.Groups[2].Value] = item.Groups[3].Value;
				_phaseAt[item.Groups[2].Value] = (DateTime.TryParse(item.Groups[1].Value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result) ? result : DateTime.Now);
			}
			foreach (Match item2 in Regex.Matches(@string.Substring(0, num2), "AppID (\\d+) state changed : ([^\\r\\n]*)"))
			{
				_state[item2.Groups[1].Value] = item2.Groups[2].Value;
			}
		}
		catch
		{
		}
	}

	private static long NetDelta(out double seconds)
	{
		seconds = 0.0;
		long result = 0L;
		long num = 0L;
		try
		{
			NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
			foreach (NetworkInterface networkInterface in allNetworkInterfaces)
			{
				if (networkInterface.OperationalStatus == OperationalStatus.Up && networkInterface.NetworkInterfaceType != NetworkInterfaceType.Loopback)
				{
					num += networkInterface.GetIPStatistics().BytesReceived;
				}
			}
		}
		catch
		{
			return 0L;
		}
		DateTime now = DateTime.Now;
		if (_netPrev >= 0 && num >= _netPrev)
		{
			result = num - _netPrev;
			seconds = (now - _netAt).TotalSeconds;
		}
		_netPrev = num;
		_netAt = now;
		return result;
	}

	private static (Job, List<(string, string, bool)>) Scan()
	{
		List<(string, string, bool)> list = new List<(string, string, bool)>();
		List<Manifest> list2 = new List<Manifest>();
		Dictionary<string, Manifest> dictionary = new Dictionary<string, Manifest>();
		ReadLog();
		foreach (string item2 in Libraries())
		{
			IEnumerable<string> enumerable;
			try
			{
				enumerable = Directory.EnumerateFiles(item2, "appmanifest_*.acf").ToList();
			}
			catch
			{
				continue;
			}
			foreach (string item3 in enumerable)
			{
				Manifest manifest = Read(item3, item2);
				if (manifest == null || manifest.Id == "" || manifest.Id == "228980")
				{
					continue;
				}
				dictionary[manifest.Id] = manifest;
				bool num;
				if (!_phase.TryGetValue(manifest.Id, out var value))
				{
					if (!Busy(manifest))
					{
						continue;
					}
					num = (DateTime.UtcNow - manifest.Written).TotalMinutes < 20.0;
				}
				else
				{
					if (!Running(value))
					{
						continue;
					}
					if (Busy(manifest) || (DateTime.Now - _phaseAt[manifest.Id]).TotalMinutes < 15.0)
					{
						goto IL_0145;
					}
					num = TestDir != null;
				}
				if (!num)
				{
					continue;
				}
				goto IL_0145;
				IL_0145:
				list2.Add(manifest);
			}
		}
		foreach (string id in _running.Keys.ToList())
		{
			if (!list2.Any((Manifest b) => b.Id == id))
			{
				bool item = _running[id];
				_running.Remove(id);
				string value2;
				Manifest value3;
				bool flag = ((!_state.TryGetValue(id, out value2)) ? (dictionary.TryGetValue(id, out value3) && (value3.Flags & 4) != 0L && (value3.Flags & 0x200) == 0) : (value2.Contains("Fully Installed") && !value2.Contains("Suspended") && !value2.Contains("Update Required")));
				if (dictionary.TryGetValue(id, out var value4) && flag && !_first)
				{
					list.Add((id, value4.Name, item));
				}
			}
		}
		foreach (Manifest item4 in list2)
		{
			if (!_running.ContainsKey(item4.Id))
			{
				_running[item4.Id] = (item4.Flags & 4) == 0;
			}
		}
		_first = false;
		double seconds;
		long num2 = NetDelta(out seconds);
		if (list2.Count == 0)
		{
			_speed = 0.0;
			_acfId = null;
			return (null, list);
		}
		Manifest manifest2 = (from b in list2
			orderby Ph(b).Contains("Downloading") descending, b.ToDl - b.Dl descending
			select b).First();
		string text = Ph(manifest2);
		bool flag2 = text.Contains("Downloading") || (text == "" && (manifest2.Flags & 0x100000) != 0);
		bool flag3 = !flag2 && (text.Contains("Committing") || text.Contains("Staging") || (text == "" && (manifest2.Flags & 0x600000) != 0));
		bool preparing = !flag2 && !flag3;
		if (flag2 && seconds > 0.5)
		{
			double num3 = (double)num2 / seconds;
			_speed = ((_speed <= 0.0) ? num3 : (_speed * 0.6 + num3 * 0.4));
		}
		else if (!flag2)
		{
			_speed = 0.0;
		}
		if (_acfId != manifest2.Id || _acfDl != manifest2.Dl)
		{
			_acfId = manifest2.Id;
			_acfDl = manifest2.Dl;
			_netSinceAcf = 0L;
		}
		else if (flag2)
		{
			_netSinceAcf += num2;
		}
		int? percent = null;
		if (flag2 && manifest2.ToDl > 0 && manifest2.Dl > 0)
		{
			double num4 = (double)manifest2.Dl / (double)manifest2.ToDl;
			double val = Math.Min((double)(manifest2.Dl + _netSinceAcf) / (double)manifest2.ToDl, num4 + 0.1);
			double num5 = Math.Min(Math.Max(num4, val), 0.99);
			percent = (int)Math.Floor(num5 * 100.0);
		}
		return (new Job(manifest2.Id, Clean(manifest2.Name), percent, _speed, flag3, (manifest2.Flags & 4) == 0, preparing), list);
		static string Ph(Manifest m)
		{
			if (!_phase.TryGetValue(m.Id, out var value5))
			{
				return "";
			}
			return value5;
		}
	}

	private static bool Running(string phase)
	{
		if (phase.Contains("Running Update"))
		{
			return !phase.Contains("Stopping");
		}
		return false;
	}

	private static string Clean(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return "Игра";
		}
		name = name.Replace("™", "").Replace("®", "").Trim();
		if (name.Equals("Counter-Strike 2", StringComparison.OrdinalIgnoreCase))
		{
			return "CS2";
		}
		return name;
	}

	public static string DebugScan()
	{
		var (job, list) = Scan();
		object obj;
		if (!(job == null))
		{
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(2, 3);
			defaultInterpolatedStringHandler.AppendFormatted(job.Name);
			defaultInterpolatedStringHandler.AppendLiteral(" ");
			int? percent = job.Percent;
			defaultInterpolatedStringHandler.AppendFormatted((!percent.HasValue) ? "без %" : (percent.GetValueOrDefault() + "%"));
			defaultInterpolatedStringHandler.AppendLiteral(" ");
			defaultInterpolatedStringHandler.AppendFormatted(job.Installing ? "установка" : (job.Preparing ? "подготовка" : "качается"));
			obj = defaultInterpolatedStringHandler.ToStringAndClear();
		}
		else
		{
			obj = "нет загрузки";
		}
		return (string?)obj + ((list.Count > 0) ? (" | скачалась: " + string.Join(", ", list.Select(((string, string, bool) d) => d.Item2))) : "");
	}

	public static void DebugFake(bool done)
	{
		_t?.Stop();
		if (done)
		{
			SteamWatch.Finished?.Invoke("Counter-Strike 2", "730", arg3: false);
			return;
		}
		Active = new Job("730", "CS2", 45, 13002342.4, Installing: false, Fresh: false);
		SteamWatch.Changed?.Invoke();
	}

	public static string PillText()
	{
		Job active = Active;
		if (active == null)
		{
			return null;
		}
		string text = ((active.Name.Length > 18) ? (active.Name.Substring(0, 17) + "…") : active.Name);
		if (active.Installing)
		{
			return text + " · установка";
		}
		if (active.Preparing)
		{
			return text + " · подготовка";
		}
		int? percent = active.Percent;
		string text2 = text + ((!percent.HasValue) ? " · качается" : (" · " + percent.GetValueOrDefault() + "%"));
		if (active.Speed > 65536.0)
		{
			text2 = text2 + " · " + Fmt.Size((long)active.Speed) + "/с";
		}
		return text2;
	}
}
