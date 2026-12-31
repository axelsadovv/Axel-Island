using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace VisualWinda;

public sealed class MediaService
{
	private GlobalSystemMediaTransportControlsSessionManager _mgr;

	private GlobalSystemMediaTransportControlsSession _session;

	private bool _fake;

	private bool _web;

	private bool _webBusy;

	private DateTime _webSeen;

	private TimeSpan _position;

	private DateTimeOffset _positionAt = DateTimeOffset.Now;

	private string _lyricsKey = "";

	private readonly Dictionary<string, DateTimeOffset> _idle = new Dictionary<string, DateTimeOffset>();

	private readonly Dictionary<string, (string Key, TimeSpan Pos, bool Clock)> _left = new Dictionary<string, (string, TimeSpan, bool)>();

	private DateTimeOffset _scanAt = DateTimeOffset.MaxValue;

	private bool _fresh;

	private string _rawKey;

	private DateTime _lyricsRetry;

	private DateTimeOffset _seekAt = DateTimeOffset.MinValue;

	private TimeSpan _seekTo;

	private string _trackKey;

	private TimeSpan _prevTrackDur = TimeSpan.FromDays(1);

	private bool _clockFromStart;

	private DateTimeOffset _stateAt = DateTimeOffset.MinValue;

	private int _propsNo;

	private int _propsShown;

	private DateTimeOffset _jumpAt = DateTimeOffset.MinValue;

	private DateTimeOffset _durAt = DateTimeOffset.MinValue;

	private TimeSpan _oldDur;

	private readonly LyricCursor _cursor = new LyricCursor();

	private static readonly HttpClient Http = CreateHttp();

	private static readonly Dictionary<string, (List<LyricLine>, bool)> Cache = new Dictionary<string, (List<LyricLine>, bool)>();

	private double _foundDuration;

	public bool HasMedia
	{
		get
		{
			if (_session != null || _fake || _web)
			{
				return !string.IsNullOrEmpty(Title);
			}
			return false;
		}
	}

	public bool FromWebTitle => _web;

	public string Title { get; private set; } = "";


	public string Artist { get; private set; } = "";


	public string Source { get; private set; } = "";


	public BitmapImage Art { get; private set; }

	public bool IsPlaying { get; private set; }

	public TimeSpan Duration { get; private set; }

	public List<LyricLine> Lyrics { get; private set; }

	public bool LyricsSynced { get; private set; }

	public bool LyricsLoading { get; private set; }

	public TimeSpan Position => PositionAt(DateTimeOffset.Now);

	public string SourceId
	{
		get
		{
			if (!_web)
			{
				return SafeId(_session);
			}
			return null;
		}
	}

	public bool NoTimeline { get; private set; }

	public bool CanSeek { get; private set; } = true;


	public TimeSpan LyricsDuration { get; private set; }

	public event Action Changed;

	public event Action LyricsChanged;

	public void DebugFake(string title, string artist, BitmapImage art)
	{
		_fake = true;
		Title = title;
		Artist = artist;
		Source = "Spotify";
		Art = art;
		IsPlaying = true;
		Duration = TimeSpan.FromMinutes(3.5);
		_position = TimeSpan.FromSeconds(42L);
		_positionAt = DateTimeOffset.Now;
		this.Changed?.Invoke();
		LoadLyrics();
	}

	private TimeSpan PositionAt(DateTimeOffset now)
	{
		TimeSpan timeSpan = (IsPlaying ? (_position + (now - _positionAt)) : _position);
		if (Duration > TimeSpan.Zero && timeSpan > Duration)
		{
			timeSpan = Duration;
		}
		if (!(timeSpan < TimeSpan.Zero))
		{
			return timeSpan;
		}
		return TimeSpan.Zero;
	}

	public async Task InitAsync()
	{
		try
		{
			_mgr = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
			_mgr.CurrentSessionChanged += delegate
			{
				Ui(PickSession);
			};
			_mgr.SessionsChanged += delegate
			{
				Ui(PickSession);
			};
			PickSession();
			DispatcherTimer dispatcherTimer = new DispatcherTimer();
			dispatcherTimer.Interval = TimeSpan.FromSeconds(4L);
			dispatcherTimer.Tick += delegate
			{
				if (!_fake)
				{
					Rescan();
				}
				if (_lyricsKey == null && DateTime.Now > _lyricsRetry)
				{
					LoadLyrics();
				}
			};
			dispatcherTimer.Start();
			DispatcherTimer dispatcherTimer2 = new DispatcherTimer();
			dispatcherTimer2.Interval = TimeSpan.FromSeconds(2L);
			dispatcherTimer2.Tick += async delegate
			{
				await WebTick();
			};
			dispatcherTimer2.Start();
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private static void Ui(Action a)
	{
		Application.Current?.Dispatcher.InvokeAsync(a);
	}

	private void Rescan()
	{
		try
		{
			DateTimeOffset now = DateTimeOffset.Now;
			if (IsPlaying && now - _scanAt > TimeSpan.FromSeconds(30L))
			{
				_position = PositionAt(_scanAt);
				_positionAt = now;
			}
			_scanAt = now;
			List<(string, bool)> list = (from s in _mgr.GetSessions()
				select (Id: SafeId(s), On: SafePlaying(s)) into x
				where !string.IsNullOrEmpty(x.Id)
				select x).ToList();
			foreach (var x2 in list)
			{
				if (!x2.Item2 && !list.Any<(string, bool)>(((string Id, bool On) y) => y.On && y.Id == x2.Item1))
				{
					_idle[x2.Item1] = DateTimeOffset.Now;
				}
			}
			if (!IsPlaying || (!_web && string.IsNullOrEmpty(Settings.Current.PlayerSource) && PlayerPick.IsBrowser(SafeId(_session)) && list.Any<(string, bool)>(((string Id, bool On) x) => x.On && !PlayerPick.IsBrowser(x.Id))))
			{
				PickSession();
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private async Task LeaveLater(GlobalSystemMediaTransportControlsSession s)
	{
		await Task.Delay(1200);
		if (_session == s && !SafePlaying(s))
		{
			PickSession();
		}
	}

	private void PickSession()
	{
		try
		{
			IReadOnlyList<GlobalSystemMediaTransportControlsSession> sessions = _mgr.GetSessions();
			GlobalSystemMediaTransportControlsSession globalSystemMediaTransportControlsSession = sessions.FirstOrDefault(delegate(GlobalSystemMediaTransportControlsSession s)
			{
				try
				{
					GlobalSystemMediaTransportControlsSessionPlaybackInfo playbackInfo = s.GetPlaybackInfo();
					return (object)playbackInfo != null && playbackInfo.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
				}
				catch
				{
					return false;
				}
			});
			object obj = (string.IsNullOrEmpty(Settings.Current.PlayerSource) ? null : sessions.FirstOrDefault((GlobalSystemMediaTransportControlsSession s) => SafeId(s) == Settings.Current.PlayerSource));
			int num = PlayerPick.Choose(sessions.Select((GlobalSystemMediaTransportControlsSession s) => (SafeId(s), SafePlaying(s))).ToList(), SafeId(_session));
			if (num >= 0)
			{
				globalSystemMediaTransportControlsSession = sessions[num];
			}
			if (globalSystemMediaTransportControlsSession != null && _session != null && SafeId(globalSystemMediaTransportControlsSession) == SafeId(_session) && sessions.Any((GlobalSystemMediaTransportControlsSession s) => s == _session && SafePlaying(s)))
			{
				globalSystemMediaTransportControlsSession = _session;
			}
			if (obj == null)
			{
				obj = globalSystemMediaTransportControlsSession ?? _mgr.GetCurrentSession() ?? sessions.FirstOrDefault();
			}
			GlobalSystemMediaTransportControlsSession globalSystemMediaTransportControlsSession2 = (GlobalSystemMediaTransportControlsSession)obj;
			if (_web && globalSystemMediaTransportControlsSession == null)
			{
				return;
			}
			if (globalSystemMediaTransportControlsSession != null)
			{
				_web = false;
			}
			if (globalSystemMediaTransportControlsSession2 == _session)
			{
				RefreshAll(light: true);
				return;
			}
			if (_session == null || globalSystemMediaTransportControlsSession2 == null || SafeId(globalSystemMediaTransportControlsSession2) != SafeId(_session))
			{
				if (_session != null && _trackKey != null)
				{
					string text = SafeId(_session);
					if (text != null)
					{
						_left[text] = (_trackKey, Position, _clockFromStart);
					}
				}
				_fresh = true;
				_position = TimeSpan.Zero;
				_positionAt = DateTimeOffset.Now;
				string text2 = SafeId(globalSystemMediaTransportControlsSession2);
				_stateAt = ((text2 != null && _idle.ContainsKey(text2)) ? _positionAt : DateTimeOffset.MinValue);
			}
			if (_session != null)
			{
				_session.MediaPropertiesChanged -= OnProps;
				_session.PlaybackInfoChanged -= OnPlayback;
				_session.TimelinePropertiesChanged -= OnTimeline;
			}
			_session = globalSystemMediaTransportControlsSession2;
			if (_session != null)
			{
				_session.MediaPropertiesChanged += OnProps;
				_session.PlaybackInfoChanged += OnPlayback;
				_session.TimelinePropertiesChanged += OnTimeline;
			}
			RefreshAll();
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private void OnProps(GlobalSystemMediaTransportControlsSession s, MediaPropertiesChangedEventArgs e)
	{
		Ui(delegate
		{
			RefreshProps();
		});
	}

	private void OnPlayback(GlobalSystemMediaTransportControlsSession s, PlaybackInfoChangedEventArgs e)
	{
		DateTimeOffset at = DateTimeOffset.Now;
		Ui(delegate
		{
			RefreshPlayback(at);
			this.Changed?.Invoke();
		});
	}

	private void OnTimeline(GlobalSystemMediaTransportControlsSession s, TimelinePropertiesChangedEventArgs e)
	{
		Ui(delegate
		{
			RefreshTimeline();
			this.Changed?.Invoke();
		});
	}

	private async Task RefreshAll(bool light = false)
	{
		RefreshPlayback();
		RefreshTimeline();
		await RefreshProps(light);
	}

	private void RefreshPlayback(DateTimeOffset? when = null)
	{
		if (_web)
		{
			return;
		}
		try
		{
			if (_session == null)
			{
				IsPlaying = false;
				return;
			}
			bool isPlaying = IsPlaying;
			DateTimeOffset dateTimeOffset = when ?? DateTimeOffset.Now;
			TimeSpan position = PositionAt(dateTimeOffset);
			GlobalSystemMediaTransportControlsSessionPlaybackInfo playbackInfo = _session.GetPlaybackInfo();
			IsPlaying = (object)playbackInfo != null && playbackInfo.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
			CanSeek = (playbackInfo?.Controls?.IsPlaybackPositionEnabled).GetValueOrDefault(true);
			if (isPlaying != IsPlaying)
			{
				_position = position;
				_positionAt = (_stateAt = dateTimeOffset);
			}
			if (!IsPlaying && _mgr != null && (string.IsNullOrEmpty(Settings.Current.PlayerSource) || SafeId(_session) != Settings.Current.PlayerSource) && _mgr.GetSessions().FirstOrDefault((GlobalSystemMediaTransportControlsSession s) => s != _session && SafePlaying(s)) != null)
			{
				if (isPlaying)
				{
					LeaveLater(_session);
				}
				else
				{
					Ui(PickSession);
				}
			}
		}
		catch
		{
		}
	}

	private static string SafeId(GlobalSystemMediaTransportControlsSession s)
	{
		try
		{
			return s?.SourceAppUserModelId;
		}
		catch
		{
			return null;
		}
	}

	public List<(string id, string name, bool playing)> Sources()
	{
		List<(string, string, bool)> list = new List<(string, string, bool)>();
		try
		{
			if (_mgr == null)
			{
				return list;
			}
			foreach (GlobalSystemMediaTransportControlsSession session in _mgr.GetSessions())
			{
				string id = SafeId(session);
				if (!string.IsNullOrEmpty(id) && !list.Any(((string, string, bool) x) => x.Item1 == id))
				{
					list.Add((id, FriendlySource(id), SafePlaying(session)));
				}
			}
		}
		catch
		{
		}
		return list;
	}

	public void Choose(string id)
	{
		Settings.Current.PlayerSource = id ?? "";
		Settings.Save();
		PickSession();
	}

	public static string Friendly(string id)
	{
		return FriendlySource(id);
	}

	private static bool SafePlaying(GlobalSystemMediaTransportControlsSession s)
	{
		try
		{
			GlobalSystemMediaTransportControlsSessionPlaybackInfo playbackInfo = s.GetPlaybackInfo();
			return (object)playbackInfo != null && playbackInfo.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
		}
		catch
		{
			return false;
		}
	}

	private void RefreshTimeline()
	{
		if (_web)
		{
			return;
		}
		try
		{
			if (_session == null)
			{
				return;
			}
			GlobalSystemMediaTransportControlsSessionTimelineProperties timelineProperties = _session.GetTimelineProperties();
			TimeSpan timeSpan = timelineProperties.EndTime - timelineProperties.StartTime;
			NoTimeline = timeSpan <= TimeSpan.FromSeconds(1L);
			TimeSpan timeSpan2 = (NoTimeline ? LyricsDuration : timeSpan);
			if (timeSpan2 != Duration)
			{
				_oldDur = Duration;
				_durAt = DateTimeOffset.Now;
			}
			Duration = timeSpan2;
			DateTimeOffset dateTimeOffset = timelineProperties.LastUpdatedTime;
			bool flag = !(dateTimeOffset > DateTimeOffset.Now) && dateTimeOffset.Year >= 2000;
			if (!flag)
			{
				dateTimeOffset = DateTimeOffset.Now;
			}
			TimeSpan position = timelineProperties.Position;
			if (NoTimeline && (position <= TimeSpan.FromSeconds(0.5) || !flag))
			{
				return;
			}
			if (_fresh && IsPlaying && _idle.TryGetValue(SafeId(_session) ?? "", out var value) && dateTimeOffset < value)
			{
				dateTimeOffset = DateTimeOffset.Now;
			}
			if (NoTimeline)
			{
				_clockFromStart = true;
			}
			TimeSpan position2 = Position;
			if ((_fresh || !((DateTimeOffset.Now - _seekAt).TotalSeconds < 2.5) || !(Math.Abs((position - _seekTo).TotalSeconds) > 2.0)) && (_fresh || !PlayerPick.Stale(dateTimeOffset, _positionAt, _stateAt, position, position2)) && (IsPlaying || !(position < TimeSpan.FromSeconds(0.7)) || !(position2 > TimeSpan.FromSeconds(2L)) || (Duration > TimeSpan.Zero && position2 > Duration - TimeSpan.FromSeconds(3L))))
			{
				if (Math.Abs((position - position2).TotalSeconds) > 2.0)
				{
					_jumpAt = DateTimeOffset.Now;
				}
				_position = position;
				_positionAt = dateTimeOffset;
			}
		}
		catch
		{
		}
	}

	private async Task RefreshProps(bool light = false)
	{
		if (_web)
		{
			return;
		}
		try
		{
			GlobalSystemMediaTransportControlsSession session = _session;
			int no = ++_propsNo;
			DateTimeOffset began = DateTimeOffset.Now;
			if (session == null)
			{
				MediaService mediaService = this;
				MediaService mediaService2 = this;
				string text2 = (Source = "");
				string title = (mediaService2.Artist = text2);
				mediaService.Title = title;
				Art = null;
				IsPlaying = false;
				this.Changed?.Invoke();
				return;
			}
			GlobalSystemMediaTransportControlsSessionMediaProperties globalSystemMediaTransportControlsSessionMediaProperties = await session.TryGetMediaPropertiesAsync();
			string text4 = globalSystemMediaTransportControlsSessionMediaProperties?.Title ?? "";
			string text5 = globalSystemMediaTransportControlsSessionMediaProperties?.Artist ?? "";
			if (session != _session)
			{
				return;
			}
			string text6 = text4 + "|" + text5;
			if (light && text6 == _rawKey && (Art != null || globalSystemMediaTransportControlsSessionMediaProperties?.Thumbnail == null))
			{
				return;
			}
			_rawKey = text6;
			string nt = CleanTitle(text4);
			string na = CleanArtist(text5);
			string tk = (nt + "|" + na).ToLowerInvariant();
			Task<BitmapImage> load = LoadArt(globalSystemMediaTransportControlsSessionMediaProperties);
			if (!(tk != _trackKey))
			{
				await load;
			}
			else
			{
				await Task.WhenAny(load, Task.Delay(250));
			}
			if (no < _propsShown || session != _session)
			{
				return;
			}
			_propsShown = no;
			bool isCompleted = load.IsCompleted;
			Source = FriendlySource(session.SourceAppUserModelId);
			Title = nt;
			Artist = na;
			Art = (isCompleted ? load.Result : null);
			if (tk != _trackKey)
			{
				bool flag = _trackKey == null;
				bool num = !_fresh && PlayerPick.Renamed(_trackKey, tk);
				_trackKey = tk;
				if (num)
				{
					_prevTrackDur = TimeSpan.FromDays(1);
				}
				else
				{
					LyricsDuration = TimeSpan.Zero;
					_prevTrackDur = ((began - _durAt < TimeSpan.FromSeconds(3L)) ? _oldDur : Duration);
					if (!_fresh && began - _jumpAt >= TimeSpan.FromSeconds(3L))
					{
						_position = TimeSpan.Zero;
						_positionAt = began;
					}
					_clockFromStart = !flag;
					if (_fresh && NoTimeline && _left.TryGetValue(SafeId(session) ?? "", out (string, TimeSpan, bool) value) && value.Item1 == tk)
					{
						_position = value.Item2;
						_positionAt = DateTimeOffset.Now;
						_clockFromStart = value.Item3;
					}
				}
			}
			RefreshTimeline();
			_fresh = false;
			this.Changed?.Invoke();
			if (_lyricsKey != null || DateTime.Now > _lyricsRetry)
			{
				LoadLyrics();
			}
			if (!isCompleted)
			{
				BitmapImage bitmapImage = await load;
				if (bitmapImage != null && _propsShown == no && session == _session)
				{
					Art = bitmapImage;
					this.Changed?.Invoke();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private static async Task<BitmapImage> LoadArt(GlobalSystemMediaTransportControlsSessionMediaProperties props)
	{
		if (props?.Thumbnail == null)
		{
			return null;
		}
		try
		{
			using IRandomAccessStreamWithContentType ras = await props.Thumbnail.OpenReadAsync();
			using Stream s = ras.AsStreamForRead();
			MemoryStream ms = new MemoryStream();
			await s.CopyToAsync(ms);
			ms.Position = 0L;
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
			bitmapImage.StreamSource = ms;
			bitmapImage.DecodePixelWidth = 200;
			bitmapImage.EndInit();
			bitmapImage.Freeze();
			return bitmapImage;
		}
		catch
		{
			return null;
		}
	}

	private static string FriendlySource(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return "";
		}
		string text = id.ToLowerInvariant();
		if (text.Contains("spotify"))
		{
			return "Spotify";
		}
		if (text.Contains("chrome"))
		{
			return "Chrome";
		}
		if (text.Contains("msedge") || text.Contains("edge"))
		{
			return "Edge";
		}
		if (text.Contains("firefox"))
		{
			return "Firefox";
		}
		if (text.Contains("opera"))
		{
			return "Opera";
		}
		if (text.Contains("yandex"))
		{
			return "Яндекс";
		}
		if (text.Contains("zune") || text.Contains("media"))
		{
			return "Медиаплеер";
		}
		if (text.Contains("telegram") || text.Contains("ayugram") || text.Contains("kotato") || text.Contains("64gram"))
		{
			return "Telegram";
		}
		if (text.Contains("vk"))
		{
			return "VK";
		}
		string text2 = id.Split('!')[0].Split('\\').Last();
		if (text2.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
		{
			string text3 = text2;
			text2 = text3.Substring(0, text3.Length - 4);
		}
		return text2;
	}

	private static string CleanTitle(string t)
	{
		t = Regex.Replace(t ?? "", "\\s*[\\(\\[](official|lyric|audio|video|music|mv|hd|4k|клип|премьера)[^\\)\\]]*[\\)\\]]", "", RegexOptions.IgnoreCase);
		return t.Trim();
	}

	private static string CleanArtist(string a)
	{
		return Regex.Replace(a ?? "", "\\s*-\\s*Topic$", "", RegexOptions.IgnoreCase).Trim();
	}

	public async void PlayPause()
	{
		if (_web)
		{
			WebMusic.PlayPause();
			return;
		}
		bool ok = false;
		try
		{
			if (_session != null)
			{
				ok = await _session.TryTogglePlayPauseAsync();
			}
		}
		catch
		{
		}
		if (!ok && _session != null)
		{
			WebMusic.PlayPause();
		}
	}

	public async void Next()
	{
		if (_web)
		{
			WebMusic.Next();
			return;
		}
		bool ok = false;
		try
		{
			if (_session != null)
			{
				ok = await _session.TrySkipNextAsync();
			}
		}
		catch
		{
		}
		if (!ok && _session != null)
		{
			WebMusic.Next();
		}
	}

	public async void Previous()
	{
		if (_web)
		{
			WebMusic.Previous();
			return;
		}
		bool ok = false;
		try
		{
			if (_session != null)
			{
				ok = await _session.TrySkipPreviousAsync();
			}
		}
		catch
		{
		}
		if (!ok && _session != null)
		{
			WebMusic.Previous();
		}
	}

	private async Task WebTick()
	{
		if (_webBusy || _fake)
		{
			return;
		}
		if (!Settings.Current.BrowserMusic)
		{
			if (_web)
			{
				_web = false;
				PickSession();
			}
		}
		else
		{
			if (!_web && _session != null && SafePlaying(_session))
			{
				return;
			}
			_webBusy = true;
			WebMusic.Found f = null;
			try
			{
				f = await Task.Run((Func<WebMusic.Found>)WebMusic.Scan);
			}
			catch
			{
			}
			_webBusy = false;
			if (_session != null && SafePlaying(_session))
			{
				if (_web)
				{
					_web = false;
					PickSession();
				}
			}
			else if (f != null)
			{
				_webSeen = DateTime.Now;
				bool num = !_web || f.Title != Title || f.Artist != Artist;
				_web = true;
				IsPlaying = true;
				NoTimeline = true;
				CanSeek = false;
				Source = f.Source;
				Art = null;
				if (num)
				{
					Title = CleanTitle(f.Title);
					Artist = CleanArtist(f.Artist);
					string text = (Title + "|" + Artist).ToLowerInvariant();
					if (text != _trackKey)
					{
						_trackKey = text;
						LyricsDuration = TimeSpan.Zero;
						Duration = TimeSpan.Zero;
						_position = TimeSpan.Zero;
						_positionAt = DateTimeOffset.Now;
						_clockFromStart = true;
						LoadLyrics();
					}
				}
				this.Changed?.Invoke();
			}
			else if (_web)
			{
				if (IsPlaying)
				{
					IsPlaying = false;
					_position = Position;
					_positionAt = DateTimeOffset.Now;
					this.Changed?.Invoke();
				}
				if ((DateTime.Now - _webSeen).TotalMinutes > 2.0)
				{
					_web = false;
					PickSession();
				}
			}
		}
	}

	public async void Seek(TimeSpan to)
	{
		try
		{
			if (!(_session == null))
			{
				_position = to;
				_positionAt = DateTimeOffset.Now;
				_seekAt = DateTimeOffset.Now;
				_seekTo = to;
				this.Changed?.Invoke();
				if (!(await _session.TryChangePlaybackPositionAsync(to.Ticks)))
				{
					Log.Write("seek: player refused");
					CanSeek = false;
					_seekAt = DateTimeOffset.MinValue;
					RefreshTimeline();
					this.Changed?.Invoke();
					Hub.Island?.ShowActivity("\ue8d6", "#636366", Loc.T("Этот плеер не даёт перематывать"), Loc.T("Перемотайте в самом плеере"), null, 2.5);
				}
			}
		}
		catch
		{
		}
	}

	public int CurrentLyricIndex()
	{
		if (Lyrics == null || !LyricsSynced || Lyrics.Count == 0)
		{
			return -1;
		}
		return _cursor.Index(Lyrics, Position + TimeSpan.FromMilliseconds(250L));
	}

	public string PillLyric()
	{
		if (_fresh)
		{
			return null;
		}
		int num = CurrentLyricIndex();
		if (num >= 0)
		{
			return LyricCursor.ForPill(Lyrics, num);
		}
		return null;
	}

	private static HttpClient CreateHttp()
	{
		HttpClient httpClient = new HttpClient();
		httpClient.Timeout = TimeSpan.FromSeconds(10L);
		httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("VisualWinda/1.0");
		return httpClient;
	}

	private async Task LoadLyrics()
	{
		string key = (Artist + "|" + Title).ToLowerInvariant();
		if (key == _lyricsKey)
		{
			return;
		}
		_lyricsKey = key;
		Lyrics = null;
		LyricsSynced = false;
		if (string.IsNullOrWhiteSpace(Title))
		{
			LyricsLoading = false;
			this.LyricsChanged?.Invoke();
			return;
		}
		if (Cache.TryGetValue(key, out var value))
		{
			Lyrics = value.Item1;
			LyricsSynced = value.Item2 && (!NoTimeline || _clockFromStart);
			LyricsLoading = false;
			this.LyricsChanged?.Invoke();
			return;
		}
		LyricsLoading = true;
		this.LyricsChanged?.Invoke();
		List<LyricLine> lines = null;
		bool synced = false;
		bool netError = false;
		_ = Duration;
		await Task.Delay(1200);
		if (key != _lyricsKey)
		{
			return;
		}
		RefreshTimeline();
		int dur = ((!NoTimeline && !(Duration == _prevTrackDur)) ? ((int)Duration.TotalSeconds) : 0);
		try
		{
			(lines, synced) = await FindLyrics(Artist, Title, dur);
		}
		catch (Exception ex)
		{
			netError = true;
			Log.Write("lyrics: " + ex.Message);
		}
		if (key != _lyricsKey)
		{
			return;
		}
		if (netError)
		{
			_lyricsKey = null;
			_lyricsRetry = DateTime.Now.AddSeconds(30.0);
			LyricsLoading = false;
			this.LyricsChanged?.Invoke();
			return;
		}
		if (lines == null)
		{
			Log.Write($"lyrics not found: {Artist} | {Title} | {Source}");
		}
		Cache[key] = (lines, synced);
		if (NoTimeline && _foundDuration > 0.0)
		{
			LyricsDuration = TimeSpan.FromSeconds(_foundDuration);
			Duration = LyricsDuration;
		}
		if (synced && NoTimeline && !_clockFromStart)
		{
			synced = false;
		}
		Lyrics = lines;
		LyricsSynced = synced;
		LyricsLoading = false;
		this.LyricsChanged?.Invoke();
	}

	private static string Norm(string x)
	{
		x = (x ?? "").ToLowerInvariant().Replace('ё', 'е');
		x = Regex.Replace(x, "\\s*[\\(\\[][^\\)\\]]*[\\)\\]]", " ");
		x = Regex.Replace(x, "\\b(feat|ft|prod)\\.?\\b.*$", " ");
		x = Regex.Replace(x, "[^\\p{L}\\p{N}]+", " ");
		return x.Trim();
	}

	private static string FirstArtist(string a)
	{
		a = a ?? "";
		return Regex.Split(a, "\\s*(,|&|;| x | feat\\.?| ft\\.?| и )\\s*", RegexOptions.IgnoreCase)[0].Trim();
	}

	public async Task<string> DebugLyrics(string artist, string title, int dur)
	{
		try
		{
			var (list, flag) = await FindLyrics(artist, title, dur);
			return (list == null) ? "нет текста" : ((flag ? "синхр: " : "текст: ") + string.Join(" / ", from x in list.Where((LyricLine x) => x.Text.Length > 0).Take(2)
				select x.Text));
		}
		catch (Exception ex)
		{
			return "ошибка " + ex.Message;
		}
	}

	private static string Lat(string s)
	{
		Dictionary<char, string> dictionary = (from p in "а:a б:b в:v г:g д:d е:e ж:zh з:z и:i й:y к:k л:l м:m н:n о:o п:p р:r с:s т:t у:u ф:f х:h ц:c ч:ch ш:sh щ:sh ъ: ы:y ь: э:e ю:yu я:ya".Split(' ')
			select p.Split(':')).ToDictionary((string[] p) => p[0][0], (string[] p) => p[1]);
		StringBuilder stringBuilder = new StringBuilder();
		string text = (s ?? "").ToLowerInvariant();
		for (int i = 0; i < text.Length; i++)
		{
			char key = text[i];
			stringBuilder.Append(dictionary.TryGetValue(key, out var value) ? value : key.ToString());
		}
		return stringBuilder.ToString();
	}

	private static string Squash(string s)
	{
		s = (s ?? "").ToLowerInvariant().Replace("ck", "k").Replace("ph", "f")
			.Replace("x", "ks")
			.Replace('c', 'k')
			.Replace('w', 'v')
			.Replace('q', 'k');
		s = Regex.Replace(s, "[^a-z0-9]|[aeiouyjh]", "");
		s = Regex.Replace(s, "(.)\\1+", "$1");
		if (s.Length < 3)
		{
			return "§" + s;
		}
		return s;
	}

	private static bool HasCyr(string s)
	{
		return Regex.IsMatch(s ?? "", "\\p{IsCyrillic}");
	}

	private async Task<(List<LyricLine>, bool)> FindLyrics(string artist, string title, int dur)
	{
		artist = (artist ?? "").Trim();
		title = (title ?? "").Trim();
		Match match = Regex.Match(title, "^(.+?)\\s+[-–—]\\s+(.+)$");
		bool flag = artist.Length == 0 || Regex.IsMatch(artist, "^(vk|вконтакте|youtube|yandex|яндекс|spotify|chrome|browser)", RegexOptions.IgnoreCase);
		if (match.Success && (flag || Norm(match.Groups[1].Value).Contains(Norm(FirstArtist(artist)))))
		{
			artist = match.Groups[1].Value.Trim();
			title = match.Groups[2].Value.Trim();
		}
		if (flag && !match.Success)
		{
			artist = "";
		}
		title = Regex.Replace(title, "\\s*[\\(\\[][^\\)\\]]*(remaster|feat|ft\\.|prod|version|edit|mix|live|explicit|bonus|deluxe|ремастер|версия)[^\\)\\]]*[\\)\\]]", "", RegexOptions.IgnoreCase).Trim();
		title = Regex.Replace(title, "\\s+(feat\\.?|ft\\.?|prod\\.?)\\s+.*$", "", RegexOptions.IgnoreCase).Trim();
		title = Regex.Replace(title, "\\s+[-–—]\\s+(\\d{4}\\s+)?remaster(ed)?.*$", "", RegexOptions.IgnoreCase).Trim();
		string nt = Norm(title);
		string na = Norm(FirstArtist(artist));
		if (na.Length == 0 && dur <= 0)
		{
			return (null, false);
		}
		if (Regex.IsMatch(title, "instrumental|инструментал|karaoke|караоке|минусовка|ambient|lo-?fi version|8d audio", RegexOptions.IgnoreCase))
		{
			return (null, false);
		}
		List<string> list = new List<string>();
		if (artist.Length > 0)
		{
			list.Add("https://lrclib.net/api/get?artist_name=" + Uri.EscapeDataString(FirstArtist(artist)) + "&track_name=" + Uri.EscapeDataString(title) + ((dur > 0) ? $"&duration={dur}" : ""));
		}
		if (artist.Length > 0)
		{
			list.Add("https://lrclib.net/api/search?track_name=" + Uri.EscapeDataString(title) + "&artist_name=" + Uri.EscapeDataString(FirstArtist(artist)));
		}
		list.Add("https://lrclib.net/api/search?q=" + Uri.EscapeDataString((FirstArtist(artist) + " " + title).Trim()));
		list.Add("https://lrclib.net/api/search?track_name=" + Uri.EscapeDataString(title));
		List<LyricLine> bestPlain = null;
		List<LyricLine> farSynced = null;
		List<LyricLine> latinSynced = null;
		double latinDur = 0.0;
		bool cyr = HasCyr(title);
		_foundDuration = 0.0;
		foreach (string url in list)
		{
			HttpResponseMessage httpResponseMessage = await Http.GetAsync(url);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				continue;
			}
			JsonElement rootElement = JsonDocument.Parse(await httpResponseMessage.Content.ReadAsStringAsync()).RootElement;
			foreach (var (el2, _, num) in from x in ((rootElement.ValueKind == JsonValueKind.Array) ? rootElement.EnumerateArray().ToList() : new List<JsonElement> { rootElement }).Select(delegate(JsonElement el)
				{
					JsonElement value;
					string text = Norm(el.TryGetProperty("trackName", out value) ? value.GetString() : "");
					JsonElement value2;
					string text2 = Norm(el.TryGetProperty("artistName", out value2) ? value2.GetString() : "");
					JsonElement value3;
					double num2 = ((el.TryGetProperty("duration", out value3) && value3.ValueKind == JsonValueKind.Number) ? value3.GetDouble() : 0.0);
					int num3 = 0;
					if (text == nt)
					{
						num3 += 50;
					}
					else
					{
						if (text.Length <= 2 || nt.Length <= 2 || (!text.StartsWith(nt) && !nt.StartsWith(text)))
						{
							return (el: el, score: -1, d: num2);
						}
						num3 += 20;
					}
					string text3 = Lat(text2);
					string text4 = Lat(na);
					bool flag3 = na.Length > 0 && text2.Length > 0 && (text2.Contains(na) || na.Contains(text2) || text2.Split(' ').Intersect(na.Split(' ')).Any((string w) => w.Length > 2) || text3.Contains(text4) || text4.Contains(text3) || Squash(text3) == Squash(text4));
					bool flag4 = dur > 0 && num2 > 0.0 && Math.Abs(num2 - (double)dur) <= 4.0;
					bool flag5 = dur > 0 && num2 > 0.0 && Math.Abs(num2 - (double)dur) > 10.0;
					if (!flag3 && !flag4)
					{
						return (el: el, score: -1, d: num2);
					}
					if (flag5 && !flag3)
					{
						return (el: el, score: -1, d: num2);
					}
					if (flag5)
					{
						num3 -= 15;
					}
					if (flag3)
					{
						num3 += 30;
					}
					if (flag4)
					{
						num3 += 20 - (int)Math.Abs(num2 - (double)dur);
					}
					if (el.TryGetProperty("instrumental", out var value4) && value4.ValueKind == JsonValueKind.True)
					{
						return (el: el, score: -1, d: num2);
					}
					if (el.TryGetProperty("syncedLyrics", out var value5) && value5.ValueKind == JsonValueKind.String)
					{
						num3 += 10;
					}
					if (Regex.IsMatch(title, "\\p{IsCyrillic}"))
					{
						JsonElement value6;
						string text5 = ((value5.ValueKind == JsonValueKind.String) ? value5.GetString() : null) ?? ((el.TryGetProperty("plainLyrics", out value6) && value6.ValueKind == JsonValueKind.String) ? value6.GetString() : "");
						num3 += (Regex.IsMatch(text5 ?? "", "\\p{IsCyrillic}") ? 15 : (-15));
					}
					return (el: el, score: num3, d: num2);
				})
				where x.score >= 0
				orderby x.score descending
				select x)
			{
				var (list2, flag2) = ParseRecord(el2);
				if (list2 == null)
				{
					continue;
				}
				if (flag2 && dur > 0 && num > 0.0 && Math.Abs(num - (double)dur) > 20.0)
				{
					if (bestPlain == null && farSynced == null)
					{
						farSynced = list2;
					}
				}
				else if (flag2)
				{
					if (!cyr || list2.Any((LyricLine x) => HasCyr(x.Text)))
					{
						_foundDuration = num;
						return (list2, true);
					}
					if (latinSynced == null)
					{
						latinSynced = list2;
					}
					latinDur = num;
				}
				else if (bestPlain == null)
				{
					bestPlain = list2;
					_foundDuration = num;
				}
			}
			if (bestPlain != null && url.Contains("/get?"))
			{
				return (bestPlain, false);
			}
		}
		if (latinSynced != null && (bestPlain == null || !bestPlain.Any((LyricLine x) => HasCyr(x.Text))))
		{
			_foundDuration = latinDur;
			return (latinSynced, true);
		}
		return (bestPlain ?? farSynced, false);
	}

	private static (List<LyricLine>, bool) ParseRecord(JsonElement el)
	{
		if (el.ValueKind != JsonValueKind.Object)
		{
			return (null, false);
		}
		if (el.TryGetProperty("syncedLyrics", out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()))
		{
			List<LyricLine> list = new List<LyricLine>();
			string[] array = value.GetString().Split('\n');
			for (int i = 0; i < array.Length; i++)
			{
				Match match = Regex.Match(array[i], "^\\[(\\d+):(\\d+(?:\\.\\d+)?)\\](.*)$");
				if (match.Success)
				{
					TimeSpan time = TimeSpan.FromMinutes(int.Parse(match.Groups[1].Value)) + TimeSpan.FromSeconds(double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
					list.Add(new LyricLine
					{
						Time = time,
						Text = match.Groups[3].Value.Trim()
					});
				}
			}
			if (list.Count > 0)
			{
				return (list, true);
			}
		}
		if (el.TryGetProperty("plainLyrics", out var value2) && value2.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value2.GetString()))
		{
			return ((from s in value2.GetString().Split('\n')
				select new LyricLine
				{
					Text = s.Trim()
				}).ToList(), false);
		}
		return (null, false);
	}
}
