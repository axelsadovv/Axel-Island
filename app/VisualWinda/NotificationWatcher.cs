using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Xml.Linq;
using Microsoft.Data.Sqlite;

namespace VisualWinda;

public sealed class NotificationWatcher
{
	private readonly string _db;

	private readonly string _wal;

	private readonly string _tmpDir;

	private long _lastId = -1L;

	private long _lastSize;

	private DateTime _lastWrite;

	private bool _busy;

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(1500L)
	};

	public HashSet<string> SeenApps { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);


	public event Action<AppNotification> Received;

	public NotificationWatcher()
	{
		string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "Notifications");
		_db = Path.Combine(path, "wpndatabase.db");
		_wal = _db + "-wal";
		_tmpDir = Path.Combine(Path.GetTempPath(), "VisualWinda", "wpn");
		_t.Tick += async delegate
		{
			await Poll();
		};
		if (File.Exists(_db))
		{
			_t.Start();
		}
	}

	private async Task Poll()
	{
		if (_busy || (!Settings.Current.AppNotifications && _lastId >= 0))
		{
			return;
		}
		try
		{
			FileInfo fileInfo = new FileInfo(File.Exists(_wal) ? _wal : _db);
			if (_lastId >= 0 && fileInfo.Length == _lastSize && fileInfo.LastWriteTimeUtc == _lastWrite)
			{
				return;
			}
			_lastSize = fileInfo.Length;
			_lastWrite = fileInfo.LastWriteTimeUtc;
			_busy = true;
			foreach (AppNotification item in await Task.Run((Func<List<AppNotification>>)Read))
			{
				SeenApps.Add(item.App);
				if (Settings.Current.AppNotifications && !Settings.Current.MutedApps.Contains<string>(item.App, StringComparer.OrdinalIgnoreCase))
				{
					this.Received?.Invoke(item);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("notifications: " + ex.Message);
		}
		finally
		{
			_busy = false;
		}
	}

	private List<(long id, string app, string payload)> ReadRaw()
	{
		Directory.CreateDirectory(_tmpDir);
		string text = Path.Combine(_tmpDir, "n.db");
		CopyShared(_db, text);
		if (File.Exists(_wal))
		{
			CopyShared(_wal, text + "-wal");
		}
		else if (File.Exists(text + "-wal"))
		{
			File.Delete(text + "-wal");
		}
		if (File.Exists(text + "-shm"))
		{
			File.Delete(text + "-shm");
		}
		List<(long, string, string)> list = new List<(long, string, string)>();
		using SqliteConnection sqliteConnection = new SqliteConnection("Data Source=" + text + ";Pooling=False");
		sqliteConnection.Open();
		using SqliteCommand sqliteCommand = sqliteConnection.CreateCommand();
		sqliteCommand.CommandText = ((_lastId < 0) ? "select max(Id) from Notification" : "select n.Id, h.PrimaryId, cast(n.Payload as text) from Notification n join NotificationHandler h on h.RecordId = n.HandlerId where n.Id > $id and n.Type = 'toast' order by n.Id");
		if (_lastId < 0)
		{
			_lastId = ((sqliteCommand.ExecuteScalar() is long num) ? num : 0);
			return list;
		}
		sqliteCommand.Parameters.AddWithValue("$id", _lastId);
		using SqliteDataReader sqliteDataReader = sqliteCommand.ExecuteReader();
		while (sqliteDataReader.Read())
		{
			long @int = sqliteDataReader.GetInt64(0);
			_lastId = Math.Max(_lastId, @int);
			list.Add((@int, sqliteDataReader.IsDBNull(1) ? "" : sqliteDataReader.GetString(1), sqliteDataReader.IsDBNull(2) ? "" : sqliteDataReader.GetString(2)));
		}
		return list;
	}

	private static void CopyShared(string from, string to)
	{
		using FileStream fileStream = new FileStream(from, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
		using FileStream destination = new FileStream(to, FileMode.Create, FileAccess.Write);
		fileStream.CopyTo(destination);
	}

	private List<AppNotification> Read()
	{
		List<AppNotification> list = new List<AppNotification>();
		foreach (var item5 in ReadRaw())
		{
			string item = item5.app;
			string item2 = item5.payload;
			try
			{
				if (item.Contains("VisualWinda", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				XDocument xDocument = XDocument.Parse(item2);
				List<string> list2 = (from t in xDocument.Descendants("text")
					select (t.Value ?? "").Trim() into t
					where t.Length > 0
					select t).ToList();
				if (list2.Count == 0)
				{
					continue;
				}
				(string name, string color) tuple = Friendly(item);
				string item3 = tuple.name;
				string item4 = tuple.color;
				AppNotification appNotification = new AppNotification
				{
					AppId = item,
					App = item3,
					Color = item4,
					Title = list2[0],
					Text = string.Join(" · ", list2.Skip(1))
				};
				if (string.IsNullOrEmpty(appNotification.Text))
				{
					appNotification.Text = appNotification.Title;
					appNotification.Title = item3;
				}
				string text = (string?)(xDocument.Descendants("image").FirstOrDefault((XElement i) => (string?)i.Attribute("placement") == "appLogoOverride") ?? xDocument.Descendants("image").FirstOrDefault())?.Attribute("src");
				if (!string.IsNullOrEmpty(text))
				{
					if (text.StartsWith("file:///"))
					{
						text = new Uri(text).LocalPath;
					}
					if (File.Exists(text))
					{
						BitmapImage bitmapImage = new BitmapImage();
						bitmapImage.BeginInit();
						bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
						bitmapImage.DecodePixelWidth = 96;
						bitmapImage.UriSource = new Uri(text);
						bitmapImage.EndInit();
						bitmapImage.Freeze();
						appNotification.Avatar = bitmapImage;
					}
				}
				list.Add(appNotification);
			}
			catch
			{
			}
		}
		return list;
	}

	public static (string name, string color) Friendly(string id)
	{
		string text = (id ?? "").ToLowerInvariant();
		if (text.Contains("telegram"))
		{
			return (name: "Telegram", color: "#2AABEE");
		}
		if (text.Contains("discord"))
		{
			return (name: "Discord", color: "#5865F2");
		}
		if (text.Contains("whatsapp"))
		{
			return (name: "WhatsApp", color: "#25D366");
		}
		if (text.Contains("viber"))
		{
			return (name: "Viber", color: "#7360F2");
		}
		if (text.Contains("slack"))
		{
			return (name: "Slack", color: "#E01E5A");
		}
		if (text.Contains("teams"))
		{
			return (name: "Teams", color: "#5B5FC7");
		}
		if (text.Contains("outlook") || text.Contains("mail"))
		{
			return (name: "Почта", color: "#0A84FF");
		}
		if (text.Contains("chrome"))
		{
			return (name: "Chrome", color: "#34A853");
		}
		if (text.Contains("edge"))
		{
			return (name: "Edge", color: "#0A84FF");
		}
		if (text.Contains("firefox"))
		{
			return (name: "Firefox", color: "#FF7139");
		}
		if (text.Contains("claude"))
		{
			return (name: "Claude", color: "#D97757");
		}
		if (text.Contains("steam"))
		{
			return (name: "Steam", color: "#1B2838");
		}
		if (text.Contains("spotify"))
		{
			return (name: "Spotify", color: "#1DB954");
		}
		if (text.Contains("nvidia"))
		{
			return (name: "NVIDIA", color: "#76B900");
		}
		if (text.Contains("defender") || text.Contains("securitycenter"))
		{
			return (name: "Безопасность Windows", color: "#0A84FF");
		}
		if (text.Contains("windows"))
		{
			return (name: "Windows", color: "#0A84FF");
		}
		string text2 = id.Split('!').Last();
		if (text2.Contains('.'))
		{
			text2 = text2.Split('.').Last();
		}
		if (text2.Contains('_'))
		{
			text2 = text2.Split('_')[0];
		}
		if (text2.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
		{
			string text3 = text2;
			text2 = text3.Substring(0, text3.Length - 4);
		}
		if (text2.Length > 0)
		{
			char reference = char.ToUpper(text2[0]);
			text2 = string.Concat(new ReadOnlySpan<char>(ref reference), text2.Substring(1));
		}
		return (name: (text2.Length > 0) ? text2 : "Уведомление", color: "#636366");
	}
}
