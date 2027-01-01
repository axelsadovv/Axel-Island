using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;

namespace AxelIsland;

public static class MatchStats
{
	public sealed class Live
	{
		public string Game;

		public string Map;

		public int Ours;

		public int Theirs;

		public int K;

		public int D;

		public int A;

		public int Mvp;

		public int LastHits;

		public int Gpm;

		public int Level;

		public bool Over;

		public bool Won;

		public string Team;

		public string Hero;

		public DateTime At;
	}

	private const string CfgName = "gamestate_integration_axelisland.cfg";

	private static TcpListener _listener;

	private static string _token;

	private static string _ownId;

	private static int _lastRoundKills;

	private static int Port
	{
		get
		{
			if (!App.TestMode)
			{
				return 29311;
			}
			return 29312;
		}
	}

	public static Live Current { get; private set; }

	public static event Action Changed;

	public static string PillText()
	{
		Live current = Current;
		if (current == null || current.Over || (DateTime.Now - current.At).TotalSeconds > 90.0)
		{
			return null;
		}
		if (current.Game == "cs2")
		{
			return $"{current.Ours}:{current.Theirs} · {current.K}/{current.D}";
		}
		return $"{current.K}/{current.D}/{current.A}";
	}

	public static void Start()
	{
		if (!Settings.Current.MatchStats || _listener != null)
		{
			return;
		}
		_token = Settings.Current.MatchStatsToken;
		if (string.IsNullOrEmpty(_token))
		{
			string token = (Settings.Current.MatchStatsToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(12)));
			_token = token;
			Settings.SaveQuiet();
		}
		if (!App.TestMode)
		{
			Task.Run((Action)InstallConfigs);
		}
		try
		{
			_listener = new TcpListener(IPAddress.Loopback, Port);
			_listener.Start();
			TcpListener listener = _listener;
			Task.Run(() => Accept(listener));
		}
		catch (Exception ex)
		{
			Log.Write("match stats: " + ex.Message);
			_listener = null;
		}
	}

	private static void InstallConfigs()
	{
		try
		{
			foreach (string item in SteamWatch.Libraries())
			{
				InlineArray6<string> buffer = default(InlineArray6<string>);
				buffer[0] = item;
				buffer[1] = "common";
				buffer[2] = "Counter-Strike Global Offensive";
				buffer[3] = "game";
				buffer[4] = "csgo";
				buffer[5] = "cfg";
				string text2 = Path.Combine(buffer);
				if (Directory.Exists(text2))
				{
					Write(Path.Combine(text2, "gamestate_integration_axelisland.cfg"), Cfg(new string[6] { "provider", "map", "round", "player_id", "player_state", "player_match_stats" }));
				}
				InlineArray6<string> buffer2 = default(InlineArray6<string>);
				buffer2[0] = item;
				buffer2[1] = "common";
				buffer2[2] = "dota 2 beta";
				buffer2[3] = "game";
				buffer2[4] = "dota";
				buffer2[5] = "cfg";
				string text3 = Path.Combine(buffer2);
				if (Directory.Exists(text3))
				{
					Write(Path.Combine(text3, "gamestate_integration", "gamestate_integration_axelisland.cfg"), Cfg(new string[4] { "provider", "map", "player", "hero" }));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("match stats cfg: " + ex.Message);
		}
		static void Write(string path, string text)
		{
			try
			{
				if (!File.Exists(path) || !(File.ReadAllText(path) == text))
				{
					Directory.CreateDirectory(Path.GetDirectoryName(path));
					File.WriteAllText(path, text);
					Log.Write("match stats: настроил " + path);
				}
			}
			catch (Exception ex2)
			{
				Log.Write("match stats cfg write: " + ex2.Message);
			}
		}
	}

	private static string Cfg(string[] data)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("\"Axel Island\"\n{\n");
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder3 = stringBuilder2;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(99, 1, stringBuilder2);
		handler.AppendLiteral(" \"uri\" \"http://127.0.0.1:");
		handler.AppendFormatted(Port);
		handler.AppendLiteral("/\"\n \"timeout\" \"1.0\"\n \"buffer\" \"0.1\"\n \"throttle\" \"0.5\"\n \"heartbeat\" \"30.0\"\n");
		stringBuilder3.Append(ref handler);
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder4 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(38, 1, stringBuilder2);
		handler.AppendLiteral(" \"auth\"\n {\n  \"token\" \"");
		handler.AppendFormatted(_token);
		handler.AppendLiteral("\"\n }\n \"data\"\n {\n");
		stringBuilder4.Append(ref handler);
		foreach (string value in data)
		{
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder5 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(9, 1, stringBuilder2);
			handler.AppendLiteral("  \"");
			handler.AppendFormatted(value);
			handler.AppendLiteral("\" \"1\"\n");
			stringBuilder5.Append(ref handler);
		}
		stringBuilder.Append(" }\n}\n");
		return stringBuilder.ToString();
	}

	public static void Stop()
	{
		TcpListener listener = _listener;
		_listener = null;
		listener?.Stop();
	}

	private static async Task Accept(TcpListener listener)
	{
		while (ReferenceEquals(_listener, listener))
		{
			TcpClient c;
			try
			{
				c = await listener.AcceptTcpClientAsync();
			}
			catch
			{
				break;
			}
			Task.Run(() => Handle(c));
		}
	}

	private static async Task Handle(TcpClient c)
	{
		using (c)
		{
			_ = 2;
			try
			{
				c.ReceiveTimeout = 3000;
				NetworkStream s = c.GetStream();
				StringBuilder head = new StringBuilder();
				byte[] one = new byte[1];
				do
				{
					bool flag = head.Length < 8192;
					if (flag)
					{
						flag = await s.ReadAsync(one) == 1;
					}
					if (!flag)
					{
						break;
					}
					head.Append((char)one[0]);
				}
				while (head.Length < 4 || !(head.ToString(head.Length - 4, 4) == "\r\n\r\n"));
				Match match = Regex.Match(head.ToString(), "Content-Length:\\s*(\\d+)", RegexOptions.IgnoreCase);
				int len = (match.Success ? Math.Min(int.Parse(match.Groups[1].Value), 1048576) : 0);
				byte[] body = new byte[len];
				int got;
				int num;
				for (got = 0; got < len; got += num)
				{
					num = await s.ReadAsync(body.AsMemory(got));
					if (num <= 0)
					{
						break;
					}
				}
				byte[] bytes = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
				await s.WriteAsync(bytes);
				if (got > 0)
				{
					OnState(JsonNode.Parse(Encoding.UTF8.GetString(body, 0, got)) as JsonObject);
				}
			}
			catch (Exception ex)
			{
				Log.Write("match stats in: " + ex.Message);
			}
		}
	}

	private static void OnState(JsonObject o)
	{
		if (o != null && !((string?)o["auth"]?["token"] != _token) && Settings.Current.MatchStats)
		{
			switch (((int?)o["provider"]?["appid"]).GetValueOrDefault())
			{
			case 730:
				Cs2(o);
				break;
			case 570:
				Dota(o);
				break;
			}
		}
	}

	private static void Cs2(JsonObject o)
	{
		if (!(o["map"] is JsonObject jsonObject))
		{
			return;
		}
		_ownId = ((string?)o["provider"]?["steamid"]) ?? _ownId;
		JsonObject jsonObject2 = o["player"] as JsonObject;
		bool flag = (string?)jsonObject["phase"] == "gameover";
		Live live = ((Current?.Game == "cs2" && Current.Map == (string?)jsonObject["name"] && (!Current.Over || flag)) ? Current : new Live
		{
			Game = "cs2",
			Map = (string?)jsonObject["name"]
		});
		if (jsonObject2 != null && (string?)jsonObject2["steamid"] == _ownId)
		{
			JsonNode jsonNode = jsonObject2["match_stats"];
			live.K = ((int?)jsonNode?["kills"]) ?? live.K;
			live.D = ((int?)jsonNode?["deaths"]) ?? live.D;
			live.A = ((int?)jsonNode?["assists"]) ?? live.A;
			live.Mvp = ((int?)jsonNode?["mvps"]) ?? live.Mvp;
			string text = (string?)jsonObject2["team"];
			if ((text == "CT" || text == "T") ? true : false)
			{
				live.Team = (string?)jsonObject2["team"];
			}
			int valueOrDefault = ((int?)jsonObject2["state"]?["round_kills"]).GetValueOrDefault();
			if (valueOrDefault >= 5 && _lastRoundKills < 5)
			{
				Ui(delegate
				{
					Hub.Island?.ShowActivity("\ue945", "#FFD60A", "ЭЙС!", "5 убийств за раунд", null, 3.0, force: true);
				});
			}
			_lastRoundKills = valueOrDefault;
		}
		int valueOrDefault2 = ((int?)jsonObject["team_ct"]?["score"]).GetValueOrDefault();
		int valueOrDefault3 = ((int?)jsonObject["team_t"]?["score"]).GetValueOrDefault();
		if (live.Team == "CT")
		{
			live.Ours = valueOrDefault2;
			live.Theirs = valueOrDefault3;
		}
		else if (live.Team == "T")
		{
			live.Ours = valueOrDefault3;
			live.Theirs = valueOrDefault2;
		}
		live.At = DateTime.Now;
		if (flag && !live.Over && live.Team != null)
		{
			live.Over = true;
			live.Won = live.Ours > live.Theirs;
			Finish(live);
		}
		Current = live;
		Ui(delegate
		{
			MatchStats.Changed?.Invoke();
		});
	}

	private static void Dota(JsonObject o)
	{
		JsonObject jsonObject = o["map"] as JsonObject;
		JsonObject jsonObject2 = o["player"] as JsonObject;
		if (jsonObject != null && jsonObject2 != null && jsonObject2["kills"] != null)
		{
			string text = ((string?)o["hero"]?["name"]) ?? "";
			string text2 = ((string?)jsonObject["matchid"]) ?? "";
			bool flag = (string?)jsonObject["game_state"] == "DOTA_GAMERULES_STATE_POST_GAME";
			Live live = ((Current?.Game == "dota" && Current.Map == text2 && (!Current.Over || flag)) ? Current : new Live
			{
				Game = "dota",
				Map = text2
			});
			live.K = ((int?)jsonObject2["kills"]).GetValueOrDefault();
			live.D = ((int?)jsonObject2["deaths"]).GetValueOrDefault();
			live.A = ((int?)jsonObject2["assists"]).GetValueOrDefault();
			live.LastHits = ((int?)jsonObject2["last_hits"]).GetValueOrDefault();
			live.Gpm = ((int?)jsonObject2["gpm"]).GetValueOrDefault();
			live.Level = ((int?)o["hero"]?["level"]).GetValueOrDefault();
			string text3 = (string?)jsonObject2["team_name"];
			int valueOrDefault = ((int?)jsonObject["radiant_score"]).GetValueOrDefault();
			int valueOrDefault2 = ((int?)jsonObject["dire_score"]).GetValueOrDefault();
			if (text3 == "dire")
			{
				live.Ours = valueOrDefault2;
				live.Theirs = valueOrDefault;
			}
			else
			{
				live.Ours = valueOrDefault;
				live.Theirs = valueOrDefault2;
			}
			live.At = DateTime.Now;
			string text4 = (string?)jsonObject["win_team"];
			if (text.Length > 0)
			{
				live.Hero = HeroName(text);
			}
			if (flag && !live.Over && !string.IsNullOrEmpty(text4) && text4 != "none")
			{
				live.Over = true;
				live.Won = text4 == text3;
				Finish(live);
			}
			Current = live;
			Ui(delegate
			{
				MatchStats.Changed?.Invoke();
			});
		}
	}

	private static void Finish(Live m)
	{
		try
		{
			Settings current = Settings.Current;
			List<string> list2 = current.MatchHistory ?? (current.MatchHistory = new List<string>());
			list2.Insert(0, JsonSerializer.Serialize(new
			{
				g = m.Game,
				map = ((m.Game == "dota") ? (m.Hero ?? "") : m.Map),
				w = m.Won,
				o = m.Ours,
				t = m.Theirs,
				k = m.K,
				d = m.D,
				a = m.A,
				mvp = m.Mvp,
				at = DateTime.Now
			}));
			while (list2.Count > 50)
			{
				list2.RemoveAt(list2.Count - 1);
			}
			Settings.SaveQuiet();
		}
		catch
		{
		}
		Ui(delegate
		{
			ShowSummary(m);
		});
	}

	public static void ShowSummary(Live m)
	{
		IslandWindow island = Hub.Island;
		if (island == null)
		{
			return;
		}
		string title;
		string sub;
		if (m.Game == "cs2")
		{
			title = (m.Won ? "Победа " : ((m.Ours == m.Theirs) ? "Ничья " : "Поражение ")) + m.Ours + ":" + m.Theirs + " · " + MapName(m.Map);
			double value = ((m.D == 0) ? ((double)m.K) : ((double)m.K / (double)m.D));
			sub = Loc.Count(m.K, "убийство", "убийства", "убийств", "kill") + " · " + Loc.Count(m.D, "смерть", "смерти", "смертей", "death") + $" · K/D {value:0.00}" + ((m.Mvp > 0) ? $" · MVP ×{m.Mvp}" : "");
		}
		else
		{
			title = (m.Won ? "Победа" : "Поражение") + ((m.Hero != null) ? (" · " + m.Hero) : "");
			sub = $"{m.K}/{m.D}/{m.A} · добито {m.LastHits} · {m.Gpm} золота/мин";
		}
		if (island.HiddenInGame)
		{
			island.AfterGame = delegate
			{
				ShowSummary(m);
			};
		}
		else
		{
			island.ShowActivity(m.Won ? "\ue734" : "\ue7fc", m.Won ? "#30D158" : "#FF453A", title, sub, null, 12.0, force: true);
		}
	}

	private static string MapName(string map)
	{
		if (string.IsNullOrEmpty(map))
		{
			return "";
		}
		string text = (map.Contains('_') ? map.Substring(map.IndexOf('_') + 1) : map);
		if (text.Length <= 0)
		{
			return text;
		}
		char reference = char.ToUpper(text[0]);
		return string.Concat(new ReadOnlySpan<char>(ref reference), text.Substring(1));
	}

	private static string HeroName(string h)
	{
		if (string.IsNullOrEmpty(h))
		{
			return null;
		}
		h = h.Replace("npc_dota_hero_", "").Replace('_', ' ');
		return string.Join(' ', h.Split(' ').Select(delegate(string w)
		{
			if (w.Length <= 0)
			{
				return w;
			}
			char reference = char.ToUpper(w[0]);
			return string.Concat(new ReadOnlySpan<char>(ref reference), w.Substring(1));
		}));
	}

	private static void Ui(Action a)
	{
		Application.Current?.Dispatcher.BeginInvoke(a);
	}

	public static async Task<string> DebugCs2()
	{
		Settings.Current.MatchStats = true;
		Start();
		HttpClient http = new HttpClient();
		try
		{
			await Send("live", 8, 5, 14, 6, 0);
			string mid = PillText();
			await Send("live", 12, 9, 21, 12, 5);
			await Send("gameover", 13, 9, 22, 12, 1);
			return $"mid={mid} over={Current?.Over} won={Current?.Won}";
		}
		finally
		{
			if (http != null)
			{
				((IDisposable)http).Dispose();
			}
		}
		async Task Send(string phase, int ct, int t, int k, int d, int rk)
		{
			string content = $"{{\"provider\":{{\"appid\":730,\"steamid\":\"1\"}},\"map\":{{\"name\":\"de_mirage\",\"phase\":\"{phase}\",\"team_ct\":{{\"score\":{ct}}},\"team_t\":{{\"score\":{t}}}}},\"player\":{{\"steamid\":\"1\",\"team\":\"CT\",\"match_stats\":{{\"kills\":{k},\"deaths\":{d},\"assists\":3,\"mvps\":4}},\"state\":{{\"round_kills\":{rk}}}}},\"auth\":{{\"token\":\"{_token}\"}}}}";
			await http.PostAsync($"http://127.0.0.1:{Port}/", new StringContent(content));
			await Task.Delay(300);
		}
	}
}
