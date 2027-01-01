using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace AxelIsland;

public static class ConfigShare
{
	private sealed record Rule(string Key, string Group, bool Look, Func<JsonElement, object> Read);

	public sealed class Config
	{
		public bool Mine;

		public bool Own;

		public string Name = "";

		public string Text = "";

		public readonly List<(string name, string text)> Shelf = new List<(string, string)>();

		public readonly Dictionary<string, object> Values = new Dictionary<string, object>();

		public readonly List<WidgetPlace> Widgets = new List<WidgetPlace>();


		public bool Empty
		{
			get
			{
				if (Values.Count == 0 && Widgets.Count == 0)
				{
					return Shelf.Count == 0;
				}
				return false;
			}
		}
	}

	public sealed class Undo
	{
		public DateTime At { get; set; }

		public Dictionary<string, JsonElement> Old { get; set; } = new Dictionary<string, JsonElement>();


		public List<WidgetConfig> Removed { get; set; } = new List<WidgetConfig>();


		public List<string> Added { get; set; } = new List<string>();


		public List<string> Order { get; set; } = new List<string>();

	}

	public sealed class Saved
	{
		public string Id { get; set; } = Guid.NewGuid().ToString("N");


		public string Name { get; set; } = "";


		public bool Own { get; set; }

		public bool Auto { get; set; }

		public DateTime At { get; set; }

		public string Text { get; set; } = "";


		public string State { get; set; } = "";

	}

	private sealed class Shelf
	{
		public List<Saved> Items { get; set; } = new List<Saved>();


		public string Active { get; set; }
	}

	public const string Ext = ".axelisland";

	private const int Format = 1;

	private const int MaxBytes = 4194304;

	private const int MaxWidgets = 40;

	private static readonly Dictionary<string, Rule> Rules;

	private static readonly Regex Hex;

	private static readonly HashSet<string> Shared;

	private static readonly HashSet<string> Private;

	private static readonly JsonSerializerOptions Pretty;

	private static readonly (string group, string name)[] Groups;

	private static readonly string[] Linked;

	public static Config Pending;

	public static string PendingError;

	private const string Key = "Software\\Classes\\";

	private const int MaxSaved = 40;

	private const int MaxAuto = 5;

	private const int MaxText = 262144;

	private static Shelf _shelf;

	private static (Saved item, int at) _gone;

	private static string UndoPath => Path.Combine(Settings.Dir, "config-undo.json");

	public static bool CanUndo
	{
		get
		{
			try
			{
				return File.Exists(UndoPath) && (DateTime.Now - File.GetLastWriteTime(UndoPath)).TotalDays < 7.0;
			}
			catch
			{
				return false;
			}
		}
	}

	private static string Inbox => Path.Combine(Settings.Dir, "config-inbox.axelisland");

	private static string ShelfPath => Path.Combine(Settings.Dir, "configs.json");

	private static Shelf Lib
	{
		get
		{
			if (_shelf != null)
			{
				return _shelf;
			}
			Shelf shelf = SafeFile.Load<Shelf>(ShelfPath);
			if (shelf == null && File.Exists(ShelfPath))
			{
				try
				{
					File.Copy(ShelfPath, ShelfPath + ".broken", overwrite: true);
				}
				catch (Exception ex)
				{
					Log.Write("configs: " + ex.Message);
				}
			}
			if (shelf == null)
			{
				shelf = new Shelf();
			}
			shelf.Items = (shelf.Items ?? new List<Saved>()).Where((Saved x) => x != null && x.Id != null && x.Text != null).ToList();
			foreach (Saved item in shelf.Items)
			{
				item.Name = CleanName(item.Name);
				Saved saved = item;
				if (saved.State == null)
				{
					string text2 = (saved.State = "");
				}
			}
			return _shelf = shelf;
		}
	}

	public static IReadOnlyList<Saved> List => Lib.Items;

	public static Saved Active => Lib.Items.FirstOrDefault((Saved x) => x.Id == Lib.Active);

	public static bool Touched
	{
		get
		{
			Saved active = Active;
			if (active != null)
			{
				return active.State != State();
			}
			return false;
		}
	}

	public static Saved Gone => _gone.item;

	private static object Bool(JsonElement e)
	{
		if (e.ValueKind != JsonValueKind.True)
		{
			if (e.ValueKind != JsonValueKind.False)
			{
				return null;
			}
			return false;
		}
		return true;
	}

	private static Func<JsonElement, object> Int(int a, int b)
	{
		int value;
		return (JsonElement e) => (e.ValueKind != JsonValueKind.Number || !e.TryGetInt32(out value)) ? null : ((object)Math.Clamp(value, a, b));
	}

	private static Func<JsonElement, object> Num(double a, double b)
	{
		double value;
		return (JsonElement e) => (e.ValueKind != JsonValueKind.Number || !e.TryGetDouble(out value) || !double.IsFinite(value)) ? null : ((object)Math.Clamp(value, a, b));
	}

	private static Func<JsonElement, object> Word(params string[] ok)
	{
		return (JsonElement e) => (e.ValueKind != JsonValueKind.String || !((ReadOnlySpan<string>)ok).Contains(e.GetString())) ? null : e.GetString();
	}

	private static object Color(JsonElement e)
	{
		if (e.ValueKind == JsonValueKind.String)
		{
			string @string = e.GetString();
			if (@string == "" || Hex.IsMatch(@string))
			{
				return @string.ToUpperInvariant();
			}
		}
		return null;
	}

	private static void Add(string group, bool look, Func<JsonElement, object> read, params string[] keys)
	{
		foreach (string key in keys)
		{
			Rules[key] = new Rule(key, group, look, read);
		}
	}

	static ConfigShare()
	{
		Rules = new Dictionary<string, Rule>();
		Hex = new Regex("^#[0-9A-Fa-f]{6}$", RegexOptions.CultureInvariant);
		Shared = new HashSet<string>
		{
			"clock", "analog", "weekday", "weather", "forecast", "calendar", "agenda", "timer", "focus", "music",
			"system", "network", "disks", "keys", "apps", "quote", "pet", "dice", "currency", "moon",
			"ping", "world"
		};
		Private = new HashSet<string> { "note", "todo", "countdown" };
		Pretty = new JsonSerializerOptions
		{
			WriteIndented = true,
			Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
		};
		Groups = new(string, string)[12]
		{
			("theme", "Тема"),
			("color", "Свои цвета"),
			("glass", "Жидкое стекло"),
			("island", "Вид острова"),
			("char", "Персонаж"),
			("pet", "Питомец"),
			("widgets", "Виджеты"),
			("wall", "Встроенные обои"),
			("standby", "Режим ожидания"),
			("holiday", "Снег и украшения"),
			("game", "Плашка в играх"),
			("mine", "Остальные настройки")
		};
		Linked = new string[7] { "LastDarkTheme", "LastDarkColor", "LastLightColor", "IslandColor", "WallMode", "WallStyle", "WallPalette" };
		string[] array = ThemeManager.Themes.Select((ThemeDef t) => t.Id).ToArray();
		Add("theme", true, Word(array), "Theme");
		Add("color", true, Color, "IslandColor", "TextColor");
		Add("glass", true, Bool, "LiquidGlass");
		Add("island", true, Word(ThemeManager.Glows.Select((GlowDef g) => g.Id).ToArray()), "Glow");
		Add("island", true, Bool, "EdgeStyle", "LiquidEdge", "Shadows", "NotchMode", "MiniIsland", "MusicReactive", "BeatCircles", "CoverMirror", "LyricsInPill", "WeatherInPill", "MusicInPill", "PillSeconds", "PillDate", "PillLayout");
		Add("island", true, Num(0.8, 1.3), "Scale");
		Add("island", true, Num(-1.0, 1.0), "IslandPosX");
		Add("island", true, Int(20, 100), "IslandOpacity");
		Add("island", true, Word("normal", "title", "mini", "lyrics"), "MusicPillMode");
		Add("island", true, Blocks, "HomeBlocks");
		Add("char", true, Word(Characters.All.Select((CharacterDef c) => c.Id).ToArray()), "Character");
		Add("pet", true, Word("none", "coal", "ginger", "snow", "dog", "monkey"), "PerchPet");
		Add("pet", true, Word("inside", "under", "side"), "PerchPlace");
		Add("pet", true, Int(60, 160), "PerchSize");
		Add("pet", true, Bool, "PetWalk", "PetFlee");
		Add("widgets", true, Int(0, 100), "WidgetBgOpacity");
		Add("widgets", true, Color, "WidgetBgColor");
		Add("wall", true, Word("theme"), "WallMode");
		Add("wall", true, Word(WallArt.Styles.Select(((string id, string name) x) => x.id).ToArray()), "WallStyle");
		Add("wall", true, Word(array.Append("").ToArray()), "WallPalette");
		Add("standby", true, Word("aurora", "black"), "StandByBg");
		Add("standby", true, Bool, "StandByWeather", "StandByMusic", "StandByEvent");
		Add("holiday", true, Word("dates", "always", "off"), "HolidayMode");
		Add("holiday", true, Bool, "SnowUnderIsland", "SnowCap", "ScreenSnow", "SnowPiles", "SnowTractors", "SnowDrift", "SantaHat", "NewYearFireworks");
		Add("holiday", true, Word("off", "blink", "wave", "music"), "Garland");
		Add("holiday", true, Word("sag", "edge"), "GarlandStyle");
		Add("holiday", true, Word("warm", "multi"), "GarlandColors");
		Add("holiday", true, Int(20, 200), "SnowAmount");
		Add("game", true, Word("", "tl", "tr", "l", "r", "bl", "br"), "HudCorner");
		Add("game", true, Num(0.7, 3.0), "HudScale");
		Add("mine", false, Bool, "ExpandOnHover", "PullToMouse", "HideInFullscreen", "ShowCapsLock", "ShowLayout", "ShowDownloads", "NoStickyKeys", "AutoTheme", "AppNotifications", "CallIsland", "PauseOnCall", "VolumeOsd", "BrightnessOsd", "DeviceNotify", "IslandLocked", "ShowDesktopNumber", "UnderWindows", "RevealInFullscreen", "HideOnFullscreenVideo", "ShowInFullscreen", "HideWhenMaximized", "SnowBehindBar", "BrowserHideNear", "HideInBrowser", "CopiedToast", "CopyActions", "WheelVolume", "WheelSwitch", "BatteryNotify", "DeviceBatteryNotify", "WallVideoBattery");
		Add("mine", false, Bool, "LauncherHotkey", "KeysInGame", "DictateCtrlWin", "PingInGame", "PingAlerts", "MatchFoundAlert", "SteamDownloads", "AutoLayout", "SubsTranslate", "SubsOriginal", "QuickTranslate", "ScreenshotEditor");
		Add("mine", false, Word("hide", "corner", "fps"), "GameMode");
		Add("mine", false, Word("home", "last", "music", "player"), "OpenOnExpand");
		Add("mine", false, Word("auto", "off", "balance", "on"), "EcoMode");
		Add("mine", false, Word("none", "system", "both"), "RecordAudio");
		Add("mine", false, Int(0, 2000), "HoverDelayMs");
		Add("mine", false, Int(0, 60), "HideCursorSec");
		Add("mine", false, Int(1, 600), "StandByMinutes");
		Add("mine", false, Num(0.8, 10.0), "ToastSeconds");
	}

	private static object Blocks(JsonElement e)
	{
		if (e.ValueKind != JsonValueKind.Array || e.GetArrayLength() > 30)
		{
			return null;
		}
		HashSet<string> hashSet = HomePage.AllBlocks.Select(((string id, string name) b) => b.id).ToHashSet();
		List<string> list = (from x in e.EnumerateArray()
			where x.ValueKind == JsonValueKind.String
			select x.GetString()).Where(hashSet.Contains).Distinct().ToList();
		if (list.Count != 0)
		{
			return list;
		}
		return null;
	}

	private static PropertyInfo Prop(string key)
	{
		return typeof(Settings).GetProperty(key, BindingFlags.Instance | BindingFlags.Public);
	}

	public static string Export(bool mine, bool own = false)
	{
		Settings current = Settings.Current;
		JsonObject jsonObject = new JsonObject();
		foreach (Rule value in Rules.Values)
		{
			if (!value.Look && !mine)
			{
				continue;
			}
			object obj = Prop(value.Key)?.GetValue(current);
			JsonNode node = JsonSerializer.SerializeToNode(obj);
			if (node != null && (value.Read(Element(node)) != null || (own && OwnValue(value.Key, Element(node)) != null)))
			{
				jsonObject[value.Key] = node;
			}
		}
		if (current.WallMode != "theme")
		{
			jsonObject.Remove("WallStyle");
			jsonObject.Remove("WallPalette");
		}
		JsonArray jsonArray = new JsonArray();
		foreach (WidgetPlace item in Hub.Widgets?.Places() ?? new List<WidgetPlace>())
		{
			bool flag = Private.Contains(item.Type);
			if ((Shared.Contains(item.Type) || (mine && flag)) && jsonArray.Count < 40)
			{
				if (!own)
				{
					item.Data = (mine ? (CleanData(item.Type, item.Data) ?? "") : "");
				}
				jsonArray.Add(Node(item, item.Data != ""));
			}
		}
		JsonObject jsonObject2 = new JsonObject
		{
			["axelisland"] = 1,
			["kind"] = (mine ? "mine" : "look"),
			["app"] = ProductVersion.Current,
			["settings"] = jsonObject,
			["widgets"] = jsonArray
		};
		if (mine)
		{
			JsonArray jsonArray2 = new JsonArray();
			int num = 0;
			foreach (Saved item2 in Lib.Items)
			{
				string text = Rebuild(item2.Text, own: true);
				if (text != null && (num += text.Length) < 1048576)
				{
					jsonArray2.Add(new JsonObject
					{
						["name"] = item2.Name,
						["config"] = JsonNode.Parse(text)
					});
				}
			}
			if (jsonArray2.Count > 0)
			{
				jsonObject2["configs"] = jsonArray2;
			}
		}
		return jsonObject2.ToJsonString(Pretty);
	}

	private static JsonObject Node(WidgetPlace p, bool data)
	{
		JsonObject jsonObject = new JsonObject
		{
			["type"] = p.Type,
			["x"] = Math.Round(p.X, 4),
			["y"] = Math.Round(p.Y, 4),
			["screen"] = p.Screen,
			["w"] = Math.Round(p.AreaW),
			["h"] = Math.Round(p.AreaH),
			["scale"] = Math.Round(p.Scale, 2),
			["locked"] = p.Locked,
			["opacity"] = p.BgOpacity
		};
		if (p.BgColor != null)
		{
			jsonObject["color"] = p.BgColor;
		}
		if (data)
		{
			jsonObject["data"] = p.Data;
		}
		return jsonObject;
	}

	private static JsonElement Element(JsonNode n)
	{
		using JsonDocument jsonDocument = JsonDocument.Parse(n.ToJsonString());
		return jsonDocument.RootElement.Clone();
	}

	public static string SaveFile(bool mine)
	{
		return WriteFile(Loc.T(mine ? "Мой остров целиком" : "Мой вид острова") + " " + DateTime.Now.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture), Export(mine));
	}

	private static string WriteFile(string name, string text)
	{
		string text2 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "Axel Island");
		Directory.CreateDirectory(text2);
		string text3 = Path.Combine(text2, name + ".axelisland");
		int num = 2;
		while (File.Exists(text3))
		{
			text3 = Path.Combine(text2, $"{name} ({num}){".axelisland"}");
			num++;
		}
		File.WriteAllText(text3, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		return text3;
	}

	public static Config Read(string path, out string error)
	{
		error = null;
		try
		{
			FileInfo fileInfo = new FileInfo(path);
			if (!fileInfo.Exists)
			{
				error = "Файл не нашёлся";
				return null;
			}
			if (fileInfo.Length > 4194304)
			{
				error = "Это не конфиг Axel Island";
				return null;
			}
			Config config = Parse(File.ReadAllText(path), out error);
			if (config != null)
			{
				config.Name = CleanName(Path.GetFileNameWithoutExtension(path));
			}
			return config;
		}
		catch (Exception ex)
		{
			Log.Write("config read: " + ex.Message);
			error = "Не получилось открыть файл";
			return null;
		}
	}

	public static Config Parse(string text, out string error, bool own = false)
	{
		error = "Это не конфиг Axel Island";
		JsonDocument jsonDocument;
		try
		{
			jsonDocument = JsonDocument.Parse((text ?? "").TrimStart('\ufeff'), new JsonDocumentOptions
			{
				MaxDepth = 8
			});
		}
		catch (JsonException)
		{
			return null;
		}
		using (jsonDocument)
		{
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.ValueKind != JsonValueKind.Object || !rootElement.TryGetProperty("axelisland", out var value) || value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var value2) || value2 < 1)
			{
				return null;
			}
			if (value2 > 1)
			{
				error = "Конфиг из более новой версии. Обновите остров";
				return null;
			}
			JsonElement value3;
			Config config = new Config
			{
				Mine = (rootElement.TryGetProperty("kind", out value3) && value3.ValueKind == JsonValueKind.String && value3.GetString() == "mine"),
				Own = own,
				Text = text
			};
			if (rootElement.TryGetProperty("settings", out var value4) && value4.ValueKind == JsonValueKind.Object)
			{
				foreach (JsonProperty item in value4.EnumerateObject())
				{
					if (!Rules.TryGetValue(item.Name, out var value5) || (!value5.Look && !config.Mine))
					{
						continue;
					}
					object obj = value5.Read(item.Value) ?? (own ? OwnValue(item.Name, item.Value) : null);
					if (obj == null)
					{
						continue;
					}
					config.Values[value5.Key] = obj;
				}
			}
			if (!config.Values.TryGetValue("WallMode", out var value6) || !(value6 is string text2) || !(text2 == "theme"))
			{
				config.Values.Remove("WallStyle");
				config.Values.Remove("WallPalette");
			}
			if (rootElement.TryGetProperty("widgets", out var value7) && value7.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement item2 in value7.EnumerateArray())
				{
					if (config.Widgets.Count >= 40)
					{
						break;
					}
					WidgetPlace widgetPlace = Place(item2, config.Mine);
					if (widgetPlace == null)
					{
						continue;
					}
					if (own && item2.TryGetProperty("data", out var value8) && value8.ValueKind == JsonValueKind.String)
					{
						string @string = value8.GetString();
						if (@string != null && @string.Length < 20000)
						{
							widgetPlace.Data = @string;
						}
					}
					config.Widgets.Add(widgetPlace);
				}
			}
			if (config.Mine && rootElement.TryGetProperty("configs", out var value9) && value9.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement item3 in value9.EnumerateArray().Take(40))
				{
					if (item3.ValueKind == JsonValueKind.Object && item3.TryGetProperty("config", out var value10) && value10.ValueKind == JsonValueKind.Object)
					{
						string text3 = Rebuild(value10.GetRawText(), own: true);
						if (text3 != null && text3.Length <= 262144)
						{
							config.Shelf.Add(((item3.TryGetProperty("name", out var value11) && value11.ValueKind == JsonValueKind.String) ? CleanName(value11.GetString()) : "", text3));
						}
					}
				}
			}
			if (config.Empty)
			{
				return null;
			}
			error = null;
			return config;
		}
	}

	private static WidgetPlace Place(JsonElement w, bool mine)
	{
		if (w.ValueKind != JsonValueKind.Object)
		{
			return null;
		}
		JsonElement value;
		string text = ((w.TryGetProperty("type", out value) && value.ValueKind == JsonValueKind.String) ? value.GetString() : null);
		if (text == null || WidgetCatalog.Find(text) == null || (!Shared.Contains(text) && (!mine || !Private.Contains(text))))
		{
			return null;
		}
		JsonElement value2;
		string text2 = ((mine && w.TryGetProperty("data", out value2) && value2.ValueKind == JsonValueKind.String) ? CleanData(text, value2.GetString()) : null);
		if (Private.Contains(text) && text2 == null)
		{
			return null;
		}
		WidgetPlace obj = new WidgetPlace
		{
			Type = text,
			X = (double)(Get("x", Num(0.0, 1.0)) ?? ((object)0.9)),
			Y = (double)(Get("y", Num(0.0, 1.0)) ?? ((object)0.1)),
			Screen = (int)(Get("screen", Int(0, 8)) ?? ((object)0)),
			AreaW = (double)(Get("w", Num(0.0, 20000.0)) ?? ((object)0.0)),
			AreaH = (double)(Get("h", Num(0.0, 20000.0)) ?? ((object)0.0)),
			Scale = (double)(Get("scale", Num(0.6, 2.2)) ?? ((object)1.0))
		};
		object obj2 = Get("locked", Bool);
		obj.Locked = obj2 is bool && (bool)obj2;
		obj.BgOpacity = (int)(Get("opacity", Int(-1, 100)) ?? ((object)(-1)));
		obj.BgColor = Get("color", Color) as string;
		obj.Data = text2 ?? "";
		return obj;
		object Get(string k, Func<JsonElement, object> read)
		{
			if (!w.TryGetProperty(k, out var value3))
			{
				return null;
			}
			return read(value3);
		}
	}

	private static string CleanData(string type, string data)
	{
		if (string.IsNullOrEmpty(data) || data.Length > 100000)
		{
			return null;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(data, new JsonDocumentOptions
			{
				MaxDepth = 6
			});
			JsonElement rootElement = jsonDocument.RootElement;
			switch (type)
			{
			case "note":
				return (rootElement.ValueKind == JsonValueKind.String) ? JsonSerializer.Serialize(Cut(rootElement.GetString(), 20000)) : null;
			case "todo":
			{
				if (rootElement.ValueKind != JsonValueKind.Array)
				{
					return null;
				}
				JsonElement value2;
				return JsonSerializer.Serialize((from x in rootElement.EnumerateArray()
					select new
					{
						Text = Str(x, "Text", 500),
						Done = (x.ValueKind == JsonValueKind.Object && x.TryGetProperty("Done", out value2) && value2.ValueKind == JsonValueKind.True)
					} into x
					where x.Text != ""
					select x).Take(200).ToList());
			}
			case "countdown":
			{
				DateTime result;
				bool flag = !DateTime.TryParse(Str(rootElement, "Date", 40), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out result);
				if (!flag)
				{
					int year = result.Year;
					bool flag2 = ((year < 1900 || year > 2200) ? true : false);
					flag = flag2;
				}
				if (flag)
				{
					return null;
				}
				return JsonSerializer.Serialize(new
				{
					Title = Str(rootElement, "Title", 100),
					Date = result
				});
			}
			case "world":
			{
				if (rootElement.ValueKind != JsonValueKind.Array)
				{
					return null;
				}
				var list = (from x in rootElement.EnumerateArray()
					select new
					{
						Name = Str(x, "Name", 80),
						En = Str(x, "En", 80),
						Tz = Str(x, "Tz", 80)
					} into x
					where x.Name != "" && Zone(x.Tz)
					select x).Take(20).ToList();
				return (list.Count == 0) ? null : JsonSerializer.Serialize(list);
			}
			}
		}
		catch (Exception ex) when (((ex is JsonException || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
		}
		return null;
		static string Str(JsonElement o, string k, int max)
		{
			if (o.ValueKind != JsonValueKind.Object || !o.TryGetProperty(k, out var value) || value.ValueKind != JsonValueKind.String)
			{
				return "";
			}
			return Cut(value.GetString(), max);
		}
	}

	private static string Cut(string s, int n)
	{
		if (s.Length <= n)
		{
			return s;
		}
		return s.Substring(0, n);
	}

	private static bool Zone(string id)
	{
		try
		{
			return id != "" && TimeZoneInfo.FindSystemTimeZoneById(id) != null;
		}
		catch
		{
			return false;
		}
	}

	private static bool Same(string key, object val)
	{
		return JsonSerializer.Serialize(Prop(key).GetValue(Settings.Current)) == JsonSerializer.Serialize(val);
	}

	public static List<string> Changes(Config c)
	{
		List<string> list = new List<string>();
		(string, string)[] groups = Groups;
		for (int i = 0; i < groups.Length; i++)
		{
			(string, string) tuple = groups[i];
			string g = tuple.Item1;
			string item = tuple.Item2;
			if (g == "widgets" && c.Widgets.Count > 0)
			{
				list.Add(Loc.T(item) + ": " + c.Widgets.Count);
				continue;
			}
			List<KeyValuePair<string, object>> diff = c.Values.Where((KeyValuePair<string, object> x) => Rules[x.Key].Group == g && !Same(x.Key, x.Value)).ToList();
			if (diff.Count != 0)
			{
				list.Add((g == "wall") ? Loc.T("Обои") : ((g == "theme") ? (Loc.T(item) + ": " + Loc.T(ThemeManager.Themes.First((ThemeDef t) => t.Id == (string)diff[0].Value).Name)) : Loc.T(item)));
			}
		}
		if (c.Shelf.Count > 0)
		{
			list.Add(Loc.T("Сохранённые конфиги") + ": " + c.Shelf.Count);
		}
		return list;
	}

	public static string Apply(Config c)
	{
		if (GameGuard.Anywhere)
		{
			return "Сначала закройте игру";
		}
		Settings current2 = Settings.Current;
		Undo undo = new Undo
		{
			At = DateTime.Now
		};
		foreach (string item2 in c.Values.Keys.Concat(Linked).Distinct())
		{
			undo.Old[item2] = JsonSerializer.SerializeToElement(Prop(item2).GetValue(current2));
		}
		Undo undo2 = LoadUndo();
		bool flag = undo2 != null;
		if (flag)
		{
			double totalHours = (DateTime.Now - undo2.At).TotalHours;
			bool flag2 = ((totalHours < 0.0 || totalHours > 24.0) ? true : false);
			flag = flag2 || (Active?.Own ?? false);
		}
		if (flag)
		{
			undo2 = null;
		}
		try
		{
			string wallMode = current2.WallMode;
			flag = c.Values.TryGetValue("WallMode", out var value);
			string key;
			if (flag)
			{
				key = value as string;
				bool flag3;
				switch (key)
				{
				case "theme":
				case "own":
					flag3 = true;
					break;
				default:
					flag3 = false;
					break;
				}
				flag = flag3;
			}
			bool flag2 = flag;
			if (flag2)
			{
				bool flag3 = ((wallMode == "off" || wallMode == "video") ? true : false);
				flag2 = flag3;
			}
			if (flag2)
			{
				Wallpapers.BackupOnce();
			}
			if (c.Values.TryGetValue("Theme", out var th))
			{
				ThemeManager.PickTheme((string)th, ThemeManager.Themes.First((ThemeDef t) => t.Id == (string)th).Light);
			}
			foreach (KeyValuePair<string, object> value5 in c.Values)
			{
				value5.Deconstruct(out key, out var value2);
				string text = key;
				object obj = value2;
				if (text != "Theme")
				{
					Prop(text).SetValue(current2, (obj is List<string> source) ? source.ToList() : obj);
				}
			}
			undo.Order = Hub.Widgets?.Configs.Select((WidgetConfig w) => w.Id).ToList() ?? new List<string>();
			bool flag4 = c.Own && c.Widgets.Count == 0;
			if ((c.Widgets.Count > 0 || flag4) && Hub.Widgets != null)
			{
				(undo.Removed, undo.Added) = Hub.Widgets.Swap(c.Widgets, (WidgetConfig w) => Shared.Contains(w.Type), flag4, c.Own);
			}
			if (undo2 != null)
			{
				foreach (KeyValuePair<string, JsonElement> item3 in undo2.Old)
				{
					item3.Deconstruct(out key, out var value3);
					string key2 = key;
					JsonElement value4 = value3;
					undo.Old[key2] = value4;
				}
				HashSet<string> mid = undo2.Added.ToHashSet();
				undo.Removed = undo2.Removed.Concat(undo.Removed.Where((WidgetConfig w) => !mid.Contains(w.Id))).ToList();
				undo.Added = undo.Added.Concat(undo2.Added).ToList();
				undo.Order = undo2.Order;
			}
			Directory.CreateDirectory(Path.GetDirectoryName(UndoPath));
			SafeFile.Write(UndoPath, JsonSerializer.Serialize(undo));
			Hub.Widgets?.SaveNow();
			Refresh((c.Values.ContainsKey("WallMode") && (current2.WallMode == "theme" || current2.WallMode != wallMode)) ? current2.WallMode : null);
			return null;
		}
		catch (Exception ex)
		{
			Log.Write("config apply: " + ex);
			Refresh(null);
			return "Не получилось применить конфиг";
		}
	}

	private static Undo LoadUndo()
	{
		try
		{
			return File.Exists(UndoPath) ? JsonSerializer.Deserialize<Undo>(File.ReadAllText(UndoPath)) : null;
		}
		catch (Exception ex)
		{
			Log.Write("config undo: " + ex.Message);
			return null;
		}
	}

	public static string Back()
	{
		if (GameGuard.Anywhere)
		{
			return "Сначала закройте игру";
		}
		Undo undo = LoadUndo();
		if (undo == null)
		{
			return "Возвращать нечего";
		}
		Settings current = Settings.Current;
		string wallMode = current.WallMode;
		foreach (var (text2, element) in undo.Old)
		{
			if (Rules.ContainsKey(text2) || ((ReadOnlySpan<string>)Linked).Contains(text2))
			{
				try
				{
					Prop(text2).SetValue(current, element.Deserialize(Prop(text2).PropertyType));
				}
				catch (Exception ex)
				{
					Log.Write("config back " + text2 + ": " + ex.Message);
				}
			}
		}
		try
		{
			Hub.Widgets?.SwapBack(undo.Removed, undo.Added, undo.Order);
		}
		catch (Exception ex2)
		{
			Log.Write("config back widgets: " + ex2);
		}
		Refresh((wallMode != current.WallMode || current.WallMode == "theme") ? current.WallMode : null);
		try
		{
			File.Move(UndoPath, UndoPath + ".done", overwrite: true);
		}
		catch (Exception ex3)
		{
			Log.Write("config back: " + ex3.Message);
		}
		string st = State();
		Lib.Active = Lib.Items.FirstOrDefault((Saved x) => x.State == st)?.Id;
		SaveShelf();
		return null;
	}

	private static void Refresh(string wall)
	{
		ThemeManager.Apply();
		Settings.Save();
		Hub.Widgets?.RefreshLook();
		if (!App.TestMode)
		{
			switch (wall)
			{
			case "theme":
				Wallpapers.ApplyTheme();
				break;
			case "own":
				Wallpapers.ApplyOwn();
				break;
			case "off":
				Wallpapers.Restore();
				break;
			}
		}
	}

	public static bool TakeArg(string[] args)
	{
		if (args.Length != 1 || !args[0].EndsWith(".axelisland", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		try
		{
			if (File.Exists(args[0]) && new FileInfo(args[0]).Length <= 4194304)
			{
				Directory.CreateDirectory(Settings.Dir);
				File.WriteAllText(Inbox + ".name", Path.GetFileNameWithoutExtension(args[0]));
				File.Copy(args[0], Inbox, overwrite: true);
			}
		}
		catch (Exception ex)
		{
			Log.Write("config arg: " + ex.Message);
		}
		return true;
	}

	public static void Preview(string path)
	{
		Pending = Read(path, out PendingError);
		Hub.Island?.Collapse();
		Hub.Island?.OpenSettings("system");
	}

	public static bool CheckInbox()
	{
		try
		{
			if (!File.Exists(Inbox))
			{
				return false;
			}
			string text = Inbox + ".open";
			File.Move(Inbox, text, overwrite: true);
			Preview(text);
			if (Pending != null)
			{
				Pending.Name = (File.Exists(Inbox + ".name") ? CleanName(File.ReadAllText(Inbox + ".name")) : "");
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("config inbox: " + ex.Message);
			return false;
		}
	}

	public static void Register()
	{
		try
		{
			string text = Environment.ProcessPath ?? "";
			if (App.TestMode || !text.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || File.Exists(Path.Combine(Path.GetDirectoryName(text) ?? "", "AxelIsland.dll")))
			{
				return;
			}
			string text2 = "\"" + text + "\" \"%1\"";
			using (RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Classes\\AxelIsland.Config\\shell\\open\\command"))
			{
				if (registryKey?.GetValue("") as string == text2)
				{
					return;
				}
			}
			using (RegistryKey registryKey2 = Registry.CurrentUser.CreateSubKey("Software\\Classes\\.axelisland"))
			{
				registryKey2.SetValue("", "AxelIsland.Config");
			}
			using (RegistryKey registryKey3 = Registry.CurrentUser.CreateSubKey("Software\\Classes\\AxelIsland.Config"))
			{
				registryKey3.SetValue("", Loc.T("Конфиг Axel Island"));
			}
			using (RegistryKey registryKey4 = Registry.CurrentUser.CreateSubKey("Software\\Classes\\AxelIsland.Config\\DefaultIcon"))
			{
				registryKey4.SetValue("", "\"" + text + "\",0");
			}
			using RegistryKey registryKey5 = Registry.CurrentUser.CreateSubKey("Software\\Classes\\AxelIsland.Config\\shell\\open\\command");
			registryKey5.SetValue("", text2);
		}
		catch (Exception ex)
		{
			Log.Write("config register: " + ex.Message);
		}
	}

	public static void Unregister()
	{
		string[] array = new string[2] { ".axelisland", "AxelIsland.Config" };
		foreach (string text in array)
		{
			try
			{
				Registry.CurrentUser.DeleteSubKeyTree("Software\\Classes\\" + text, throwOnMissingSubKey: false);
			}
			catch
			{
			}
		}
	}

	private static bool SaveShelf()
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(ShelfPath));
			SafeFile.Write(ShelfPath, JsonSerializer.Serialize(Lib));
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("configs save: " + ex.Message);
			return false;
		}
	}

	private static string State()
	{
		StringBuilder stringBuilder = new StringBuilder(JsonNode.Parse(Export(mine: false, own: true)).AsObject()["settings"].ToJsonString());
		foreach (WidgetConfig item in Hub.Widgets?.Configs ?? new List<WidgetConfig>())
		{
			if (Shared.Contains(item.Type))
			{
				stringBuilder.Append('|').Append(item.Type).Append(' ')
					.Append(Math.Round(item.X))
					.Append(' ')
					.Append(Math.Round(item.Y))
					.Append(' ')
					.Append(Math.Round(item.Scale, 2))
					.Append(' ')
					.Append(item.Locked)
					.Append(' ')
					.Append(item.BgOpacity)
					.Append(' ')
					.Append(item.BgColor)
					.Append(' ')
					.Append((item.Type == "world") ? item.Data : "");
			}
		}
		return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(stringBuilder.ToString())));
	}

	public static string CleanName(string s)
	{
		s = new string((s ?? "").Where((char c) => !char.IsControl(c) && !char.IsSurrogate(c)).ToArray()).Trim();
		if (s.Length <= 40)
		{
			return s;
		}
		return s.Substring(0, 40).Trim();
	}

	private static string Unique(string name, Saved self = null)
	{
		name = CleanName(name);
		if (name == "")
		{
			name = Loc.T("Конфиг");
		}
		string i = name;
		int num = 2;
		while (Lib.Items.Any((Saved x) => x != self && string.Equals(x.Name, i, StringComparison.OrdinalIgnoreCase)))
		{
			i = $"{name} ({num})";
			num++;
		}
		return i;
	}

	public static Saved Keep(string name = null, bool auto = false)
	{
		if (!auto && Lib.Items.Count((Saved x) => !x.Auto) >= 40)
		{
			return null;
		}
		Saved saved = new Saved
		{
			Name = Unique(name ?? (Lib.Items.Any((Saved i) => i.Own && !i.Auto) ? Loc.T("Конфиг") : Loc.T("Мой вид"))),
			Own = true,
			Auto = auto,
			At = DateTime.Now,
			Text = Export(mine: false, own: true),
			State = State()
		};
		string active = Lib.Active;
		Lib.Items.Add(saved);
		if (!auto)
		{
			Lib.Active = saved.Id;
		}
		List<Saved> list = (from i in Lib.Items
			where i.Auto
			orderby i.At descending
			select i).Skip(5).ToList();
		Lib.Items.RemoveAll(list.Contains);
		if (SaveShelf())
		{
			return saved;
		}
		Lib.Items.Remove(saved);
		Lib.Items.AddRange(list);
		Lib.Active = active;
		return null;
	}

	private static bool KeepCurrent()
	{
		string now = State();
		if (!Lib.Items.Any((Saved x) => x.Own && x.State == now))
		{
			Saved active = Active;
			if (active == null || !(active.State == now))
			{
				return (Lib.Items.Any((Saved x) => x.Own && !x.Auto) ? Keep(Loc.T("Автосохранение") + " " + DateTime.Now.ToString("dd.MM HH:mm"), auto: true) : Keep(Loc.T("Мой вид"))) != null;
			}
		}
		return true;
	}

	public static bool Update(Saved x)
	{
		string text = x.Text;
		string state = x.State;
		DateTime at = x.At;
		bool auto = x.Auto;
		bool own = x.Own;
		bool flag = auto;
		DateTime dateTime = at;
		string text2 = state;
		string text3 = text;
		x.Text = Export(mine: false, own: true);
		x.State = State();
		x.At = DateTime.Now;
		x.Auto = false;
		x.Own = true;
		if (SaveShelf())
		{
			return true;
		}
		string text4 = text3;
		string state2 = text2;
		DateTime at2 = dateTime;
		bool auto2 = flag;
		bool own2 = own;
		x.Text = text4;
		x.State = state2;
		x.At = at2;
		x.Auto = auto2;
		x.Own = own2;
		return false;
	}

	public static bool Rename(Saved x, string name)
	{
		if (CleanName(name) == "")
		{
			return false;
		}
		x.Name = Unique(name, x);
		x.Auto = false;
		return SaveShelf();
	}

	public static void Remove(Saved x)
	{
		int num = Lib.Items.IndexOf(x);
		if (num >= 0)
		{
			_gone = (item: x, at: num);
			Lib.Items.RemoveAt(num);
			SaveShelf();
		}
	}

	public static void Restore()
	{
		if (_gone.item != null)
		{
			_gone.item.Name = Unique(_gone.item.Name);
			Lib.Items.Insert(Math.Min(_gone.at, Lib.Items.Count), _gone.item);
			_gone = default((Saved, int));
			SaveShelf();
		}
	}

	public static Saved AddFile(Config c)
	{
		if (c != null && !c.Mine)
		{
			string text = Rebuild(c.Text, own: false);
			if (text != null && text.Length <= 262144)
			{
				Saved saved = Lib.Items.FirstOrDefault((Saved x) => !x.Own && x.Text == text);
				if (saved != null)
				{
					return saved;
				}
				if (Lib.Items.Count((Saved i) => !i.Auto) >= 40)
				{
					return null;
				}
				Saved saved2 = new Saved
				{
					Name = Unique(c.Name),
					At = DateTime.Now,
					Text = text
				};
				Lib.Items.Add(saved2);
				if (SaveShelf())
				{
					return saved2;
				}
				Lib.Items.Remove(saved2);
				return null;
			}
		}
		return null;
	}

	public static Config Open(Saved x)
	{
		string error;
		Config config = Parse(x.Text, out error, x.Own);
		if (config != null)
		{
			config.Name = x.Name;
		}
		return config;
	}

	public static string Use(Saved x)
	{
		if (GameGuard.Anywhere)
		{
			return "Сначала закройте игру";
		}
		Config config = Open(x);
		if (config == null)
		{
			return "Не получилось применить конфиг";
		}
		if (!KeepCurrent())
		{
			return "Не получилось сохранить файл";
		}
		string text = Apply(config);
		if (text != null)
		{
			return text;
		}
		x.State = State();
		Lib.Active = x.Id;
		SaveShelf();
		return null;
	}

	public static string UseMine(Config c)
	{
		if (GameGuard.Anywhere)
		{
			return "Сначала закройте игру";
		}
		if (!KeepCurrent())
		{
			return "Не получилось сохранить файл";
		}
		string text2 = Apply(c);
		if (text2 != null)
		{
			return text2;
		}
		foreach (var item in c.Shelf)
		{
			var (name, text) = item;
			if (!Lib.Items.Any((Saved x) => x.Text == text) && Lib.Items.Count((Saved i) => !i.Auto) < 40)
			{
				Lib.Items.Add(new Saved
				{
					Name = Unique(name),
					Own = true,
					At = DateTime.Now,
					Text = text
				});
			}
		}
		Lib.Active = null;
		SaveShelf();
		return null;
	}

	public static string SaveFile(Saved x)
	{
		char[] bad = Path.GetInvalidFileNameChars();
		string text = new string(x.Name.Select((char c) => (!((ReadOnlySpan<char>)bad).Contains(c)) ? c : ' ').ToArray()).Trim(' ', '.');
		return WriteFile((text == "") ? Loc.T("Конфиг") : text, Rebuild(x.Text, own: false) ?? throw new InvalidDataException("пустой конфиг"));
	}

	private static string Rebuild(string text, bool own)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(text, new JsonDocumentOptions
			{
				MaxDepth = 8
			});
			JsonElement rootElement = jsonDocument.RootElement;
			JsonObject jsonObject = new JsonObject();
			JsonArray jsonArray = new JsonArray();
			if (rootElement.TryGetProperty("settings", out var value) && value.ValueKind == JsonValueKind.Object)
			{
				foreach (JsonProperty item in value.EnumerateObject())
				{
					if (Rules.TryGetValue(item.Name, out var value2) && value2.Look)
					{
						object obj = value2.Read(item.Value) ?? (own ? OwnValue(item.Name, item.Value) : null);
						if (obj != null)
						{
							jsonObject[item.Name] = JsonSerializer.SerializeToNode(obj);
						}
					}
				}
			}
			if (jsonObject["WallMode"]?.GetValue<string>() != "theme")
			{
				jsonObject.Remove("WallStyle");
				jsonObject.Remove("WallPalette");
			}
			if (rootElement.TryGetProperty("widgets", out var value3) && value3.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement item2 in value3.EnumerateArray())
				{
					if (jsonArray.Count >= 40)
					{
						continue;
					}
					WidgetPlace widgetPlace = Place(item2, mine: false);
					if (widgetPlace != null)
					{
						if (own && item2.TryGetProperty("data", out var value4) && value4.ValueKind == JsonValueKind.String)
						{
							widgetPlace.Data = CleanData(widgetPlace.Type, value4.GetString()) ?? "";
						}
						jsonArray.Add(Node(widgetPlace, own && widgetPlace.Data != ""));
					}
				}
			}
			return (jsonObject.Count == 0 && jsonArray.Count == 0) ? null : new JsonObject
			{
				["axelisland"] = 1,
				["kind"] = "look",
				["app"] = ProductVersion.Current,
				["settings"] = jsonObject,
				["widgets"] = jsonArray
			}.ToJsonString(Pretty);
		}
		catch (Exception ex) when (((ex is JsonException || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	private static object OwnValue(string key, JsonElement e)
	{
		if (!(key == "WallMode"))
		{
			if (key == "StandByBg")
			{
				return Word("photo")(e);
			}
			return null;
		}
		return Word("off", "own", "video")(e);
	}
}
