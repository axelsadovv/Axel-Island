using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace VisualWinda;

public static class IslandRadio
{
	public sealed record Station(string Id, string Name, string Genre, string Color);

	public sealed record Service(string Id, string Name, string Color, string Home, string Search, string App = null, string AppSearch = null);

	public static readonly Station[] All = new Station[10]
	{
		new Station("groovesalad", "Groove Salad", "Спокойная электроника", "#7BC67B"),
		new Station("lush", "Lush", "Мягкий вокал", "#E58FB5"),
		new Station("fluid", "Fluid", "Инструментальный хип-хоп", "#5AC8FA"),
		new Station("indiepop", "Indie Pop Rocks", "Инди-поп", "#FF9F0A"),
		new Station("u80s", "Underground 80s", "Восьмидесятые", "#BF7BFF"),
		new Station("beatblender", "Beat Blender", "Хаус для вечера", "#FF6B6B"),
		new Station("secretagent", "Secret Agent", "Музыка шпионских фильмов", "#C8A96B"),
		new Station("deepspaceone", "Deep Space One", "Космический эмбиент", "#5E7CE2"),
		new Station("dronezone", "Drone Zone", "Для сна и фокуса", "#64D2C8"),
		new Station("christmas", "Christmas Lounge", "Новогодний джаз", "#FF453A")
	};

	private static WasapiOut _out;

	private static MediaFoundationReader _rd;

	private static VolumeSampleProvider _vol;

	private static int _gen;

	private static DispatcherTimer _volSave;

	private static bool _playerWas;

	private static bool _attached;

	public static readonly Service[] Services = new Service[8]
	{
		new Service("ytmusic", "YouTube Music", "#FF0033", "https://music.youtube.com", "https://music.youtube.com/search?q={0}"),
		new Service("youtube", "YouTube", "#FF0000", "https://www.youtube.com", "https://www.youtube.com/results?search_query={0}"),
		new Service("yandex", "Яндекс Музыка", "#FFCC00", "https://music.yandex.ru", "https://music.yandex.ru/search?text={0}"),
		new Service("spotify", "Spotify", "#1ED760", "https://open.spotify.com", "https://open.spotify.com/search/{0}", "spotify:", "spotify:search:{0}"),
		new Service("vk", "VK Музыка", "#0077FF", "https://vk.com/audio", "https://vk.com/audio?q={0}&section=search"),
		new Service("soundcloud", "SoundCloud", "#FF5500", "https://soundcloud.com", "https://soundcloud.com/search?q={0}"),
		new Service("deezer", "Deezer", "#A238FF", "https://www.deezer.com", "https://www.deezer.com/search/{0}"),
		new Service("apple", "Apple Music", "#FA2D48", "https://music.apple.com", "https://music.apple.com/search?term={0}")
	};

	public static Station Current { get; private set; }

	public static bool Playing { get; private set; }

	public static bool Loading { get; private set; }

	public static string Error { get; private set; }

	public static bool Active
	{
		get
		{
			if (!Playing)
			{
				return Loading;
			}
			return true;
		}
	}

	public static double Volume
	{
		get
		{
			return Settings.Current.RadioVolume;
		}
		set
		{
			Settings.Current.RadioVolume = Math.Clamp(value, 0.0, 1.0);
			_volSave?.Stop();
			if (_volSave == null)
			{
				_volSave = new DispatcherTimer
				{
					Interval = TimeSpan.FromSeconds(1L)
				};
			}
			_volSave.Tick -= SaveVol;
			_volSave.Tick += SaveVol;
			_volSave.Start();
			try
			{
				if (_vol != null)
				{
					_vol.Volume = (float)Settings.Current.RadioVolume;
				}
			}
			catch
			{
			}
		}
	}

	public static Station Last => All.FirstOrDefault((Station x) => x.Id == Settings.Current.RadioStation) ?? All[0];

	public static event Action Changed;

	private static string Url(Station s)
	{
		return "https://ice1.somafm.com/" + s.Id + "-128-mp3";
	}

	private static void SaveVol(object s, EventArgs e)
	{
		_volSave.Stop();
		Settings.SaveQuiet();
	}

	public static void Play(Station s)
	{
		Halt();
		PausePlayer();
		Current = s;
		Loading = true;
		Error = null;
		Settings.Current.RadioStation = s.Id;
		Settings.SaveQuiet();
		Raise();
		int gen = _gen;
		Task.Run(delegate
		{
			MediaFoundationReader rd = null;
			WasapiOut o = null;
			VolumeSampleProvider vol = null;
			try
			{
				rd = new MediaFoundationReader(Url(s));
				o = new WasapiOut(AudioClientShareMode.Shared, 300);
				vol = new VolumeSampleProvider(rd.ToSampleProvider())
				{
					Volume = (float)Volume
				};
				o.Init(vol);
				o.Play();
			}
			catch (Exception ex)
			{
				Log.Write("radio: " + ex.Message);
				try
				{
					o?.Dispose();
					rd?.Dispose();
				}
				catch
				{
				}
				o = null;
				rd = null;
			}
			Application.Current?.Dispatcher.BeginInvoke((Action)delegate
			{
				if (gen != _gen)
				{
					try
					{
						o?.Stop();
						o?.Dispose();
						rd?.Dispose();
						return;
					}
					catch
					{
						return;
					}
				}
				Loading = false;
				if (o == null)
				{
					Error = Loc.T("Станция не отвечает. Проверьте интернет.");
					Playing = false;
				}
				else
				{
					_out = o;
					_rd = rd;
					_vol = vol;
					vol.Volume = (float)Volume;
					Playing = true;
					o.PlaybackStopped += delegate
					{
						Application.Current?.Dispatcher.BeginInvoke((Action)delegate
						{
							if (_out == o)
							{
								Halt();
								Error = Loc.T("Связь со станцией прервалась.");
								Raise();
							}
						});
					};
				}
				Raise();
			});
		});
	}

	public static void Stop()
	{
		Halt();
		Raise();
	}

	public static void Attach()
	{
		if (_attached)
		{
			return;
		}
		_attached = true;
		Hub.Media.Changed += delegate
		{
			int num;
			if (Hub.Media.HasMedia)
			{
				num = (Hub.Media.IsPlaying ? 1 : 0);
				if (num != 0 && !_playerWas && Active)
				{
					Stop();
				}
			}
			else
			{
				num = 0;
			}
			_playerWas = (byte)num != 0;
		};
	}

	private static void PausePlayer()
	{
		try
		{
			if (Hub.Media != null && Hub.Media.HasMedia && Hub.Media.IsPlaying)
			{
				Hub.Media.PlayPause();
			}
		}
		catch
		{
		}
	}

	public static void Toggle()
	{
		if (Active)
		{
			Stop();
		}
		else
		{
			Play(Current ?? Last);
		}
	}

	public static void Step(int d)
	{
		Station value = Current ?? Last;
		int num = Array.IndexOf(All, value);
		Play(All[(num + d + All.Length) % All.Length]);
	}

	private static void Halt()
	{
		_gen++;
		WasapiOut o = _out;
		MediaFoundationReader rd = _rd;
		_out = null;
		_rd = null;
		_vol = null;
		Playing = false;
		Loading = false;
		if (o == null && rd == null)
		{
			return;
		}
		Task.Run(delegate
		{
			try
			{
				o?.Stop();
				o?.Dispose();
				rd?.Dispose();
			}
			catch
			{
			}
		});
	}

	private static void Raise()
	{
		try
		{
			IslandRadio.Changed?.Invoke();
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private static bool SpotifyInstalled()
	{
		try
		{
			using RegistryKey registryKey = Registry.ClassesRoot.OpenSubKey("spotify");
			return registryKey != null;
		}
		catch
		{
			return false;
		}
	}

	public static void Open(Service sv, string query)
	{
		query = (query ?? "").Trim();
		string fileName = ((sv.App == null || !SpotifyInstalled()) ? ((query.Length == 0) ? sv.Home : string.Format(sv.Search, Uri.EscapeDataString(query))) : ((query.Length == 0) ? sv.App : string.Format(sv.AppSearch, Uri.EscapeDataString(query))));
		Settings.Current.MusicService = sv.Id;
		Settings.SaveQuiet();
		try
		{
			Process.Start(new ProcessStartInfo(fileName)
			{
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	public static void OpenMyMusic()
	{
		try
		{
			Process.Start(new ProcessStartInfo(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic))
			{
				UseShellExecute = true
			});
		}
		catch
		{
		}
	}
}
