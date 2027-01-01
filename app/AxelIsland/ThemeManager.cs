using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace AxelIsland;

public static class ThemeManager
{
	public static void PickTheme(string id, bool light)
	{
		Settings settings = Settings.Current;
		settings.Theme = id;
		if (light)
		{
			settings.LastLightColor = "";
		}
		else
		{
			settings.LastDarkTheme = id;
			settings.LastDarkColor = "";
		}
		settings.IslandColor = "";
	}

	public static void SwapColor(bool toLight)
	{
		Settings settings = Settings.Current;
		string previous = settings.IslandColor ?? "";
		if (toLight)
		{
			settings.IslandColor = settings.LastLightColor ?? "";
			settings.LastDarkColor = previous;
			settings.LastLightColor = "";
		}
		else
		{
			settings.IslandColor = settings.LastDarkColor ?? "";
			settings.LastLightColor = previous;
			settings.LastDarkColor = "";
		}
	}

	public static readonly ThemeDef[] Themes = new ThemeDef[14]
	{
		new ThemeDef("midnight", "Полночь", "#000000", "#0C0C0E", "#30D158"),
		new ThemeDef("graphite", "Графит", "#1C1C1F", "#28282C", "#0A84FF"),
		new ThemeDef("glass", "Стекло", "#C8121214", "#A82A2A30", "#64D2FF", Light: false, Glass: true),
		new ThemeDef("spring", "Весна", "#122419", "#1F3B28", "#FF8FB8", Light: false, Glass: false, "spring"),
		new ThemeDef("summer", "Лето", "#072747", "#0F4A7A", "#FFD60A", Light: false, Glass: false, "summer"),
		new ThemeDef("autumn", "Осень", "#211108", "#3A1D0D", "#FF9F0A", Light: false, Glass: false, "autumn"),
		new ThemeDef("winter", "Зима", "#0C162B", "#1A2A48", "#9CC8FF", Light: false, Glass: false, "winter"),
		new ThemeDef("newyear", "Новый год", "#2A0A0E", "#0E2A1A", "#FFD166", Light: false, Glass: false, "winter"),
		new ThemeDef("ocean", "Океан", "#05162B", "#0B2747", "#40A9FF"),
		new ThemeDef("forest", "Лес", "#07170F", "#0F281C", "#34C759"),
		new ThemeDef("sunset", "Закат", "#200D06", "#36190C", "#FF9F0A"),
		new ThemeDef("rose", "Роза", "#21080F", "#36101C", "#FF4F7B"),
		new ThemeDef("lavender", "Лаванда", "#140D24", "#22173D", "#BF7BFF"),
		new ThemeDef("light", "Светлая", "#F2F2F5", "#FFFFFF", "#007AFF", Light: true)
	};

	public static readonly GlowDef[] Glows = new GlowDef[5]
	{
		new GlowDef("none", "Нет", new string[0]),
		new GlowDef("aurora", "Аврора", new string[4] { "#7F5AF0", "#2CB67D", "#4CC9F0", "#7F5AF0" }),
		new GlowDef("sunset", "Закат", new string[4] { "#FF6B6B", "#FFA94D", "#FF4F7B", "#FF6B6B" }),
		new GlowDef("ocean", "Океан", new string[4] { "#00B4D8", "#0077B6", "#90E0EF", "#00B4D8" }),
		new GlowDef("neon", "Неон", new string[4] { "#FF00E5", "#00F0FF", "#7CFF00", "#FF00E5" })
	};

	public static string PreviewId;

	public static string PreviewColor;

	public static readonly string[] IslandColors = new string[16]
	{
		"#000000", "#1C1C1E", "#2C2C2E", "#3A3A3C", "#0A2A66", "#0B3D2E", "#3B0A45", "#5A0E24", "#7A2E00", "#004E64",
		"#1E3A8A", "#6D28D9", "#BE185D", "#B45309", "#E5E5EA", "#FFF4E0"
	};

	public static readonly ResourceDictionary Saved = new ResourceDictionary();

	public static ThemeDef Current => Themes.FirstOrDefault((ThemeDef t) => t.Id == (PreviewId ?? Settings.Current.Theme)) ?? Themes[0];

	public static bool IsLight { get; private set; }

	public static bool SavedLight { get; private set; }

	public static event Action Applied;

	public static Color C(string s)
	{
		return (Color)ColorConverter.ConvertFromString(s);
	}

	private static Color A(byte a, Color c)
	{
		return Color.FromArgb(a, c.R, c.G, c.B);
	}

	private static SolidColorBrush S(Color c)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush(c);
		solidColorBrush.Freeze();
		return solidColorBrush;
	}

	private static double Lum(Color c)
	{
		return (0.2126 * (double)(int)c.R + 0.7152 * (double)(int)c.G + 0.0722 * (double)(int)c.B) / 255.0;
	}

	private static double WcagLum(Color c)
	{
		return 0.2126 * L(c.R) + 0.7152 * L(c.G) + 0.0722 * L(c.B);
		static double L(byte v)
		{
			double num = (double)(int)v / 255.0;
			if (!(num <= 0.03928))
			{
				return Math.Pow((num + 0.055) / 1.055, 2.4);
			}
			return num / 12.92;
		}
	}

	private static double Contrast(Color a, Color b)
	{
		double val = WcagLum(a);
		double val2 = WcagLum(b);
		return (Math.Max(val, val2) + 0.05) / (Math.Min(val, val2) + 0.05);
	}

	private static Color Shift(Color c, int d)
	{
		return Color.FromRgb((byte)Math.Clamp(c.R + d, 0, 255), (byte)Math.Clamp(c.G + d, 0, 255), (byte)Math.Clamp(c.B + d, 0, 255));
	}

	public static void Apply()
	{
		string custom = PreviewColor ?? ((PreviewId != null) ? "" : (Settings.Current.IslandColor ?? ""));
		IsLight = Fill(Application.Current.Resources, Current, custom);
		if ((PreviewColor == null && PreviewId == null) || Saved.Count == 0)
		{
			SavedLight = Fill(Saved, Themes.FirstOrDefault((ThemeDef x) => x.Id == Settings.Current.Theme) ?? Themes[0], (Settings.Current.IslandColor ?? ""));
		}
		ThemeManager.Applied?.Invoke();
	}

	private static bool Fill(ResourceDictionary r, ThemeDef t, string custom)
	{
		bool flag = t.Light;
		Color color = C(t.Bg);
		Color color2 = C(t.Bg2);
		bool flag2 = t.Glass;
		if (!string.IsNullOrEmpty(custom))
		{
			try
			{
				Color color3 = C(custom);
				flag = Lum(color3) > 0.62;
				color = color3;
				color2 = Shift(color3, flag ? 12 : 20);
				flag2 = false;
			}
			catch
			{
			}
		}
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush(color, color2, 90.0);
		linearGradientBrush.Freeze();
		r["IslandBrush"] = linearGradientBrush;
		LinearGradientBrush linearGradientBrush2 = new LinearGradientBrush(A((byte)(flag2 ? 226 : 236), color), A((byte)(flag2 ? 214 : 230), color2), 90.0);
		linearGradientBrush2.Freeze();
		r["WidgetBrush"] = linearGradientBrush2;
		Brush value;
		if (flag2)
		{
			LinearGradientBrush linearGradientBrush3 = new LinearGradientBrush(Color.FromArgb(120, byte.MaxValue, byte.MaxValue, byte.MaxValue), Color.FromArgb(20, byte.MaxValue, byte.MaxValue, byte.MaxValue), 90.0);
			linearGradientBrush3.Freeze();
			value = linearGradientBrush3;
		}
		else
		{
			value = S(flag ? Color.FromArgb(30, 0, 0, 0) : Color.FromArgb(20, byte.MaxValue, byte.MaxValue, byte.MaxValue));
		}
		r["IslandBorderBrush"] = value;
		Color c = (flag ? Color.FromRgb(28, 28, 30) : Colors.White);
		try
		{
			string textColor = (Settings.Current.TextColor ?? "");
			if (textColor != null && textColor.Length > 0 && Contrast(C(textColor), color) >= 2.2 && Contrast(C(textColor), color2) >= 2.2)
			{
				c = C(textColor);
			}
		}
		catch
		{
		}
		r["FgBrush"] = S(c);
		r["FgDimBrush"] = S(A(165, c));
		r["FgFaintBrush"] = S(A(95, c));
		r["CardBrush"] = S(flag ? Color.FromArgb(13, 0, 0, 0) : Color.FromArgb(17, byte.MaxValue, byte.MaxValue, byte.MaxValue));
		r["CardHoverBrush"] = S(flag ? Color.FromArgb(26, 0, 0, 0) : Color.FromArgb(32, byte.MaxValue, byte.MaxValue, byte.MaxValue));
		r["CardStrongBrush"] = S(flag ? Color.FromArgb(40, 0, 0, 0) : Color.FromArgb(48, byte.MaxValue, byte.MaxValue, byte.MaxValue));
		r["DividerBrush"] = S(flag ? Color.FromArgb(22, 0, 0, 0) : Color.FromArgb(22, byte.MaxValue, byte.MaxValue, byte.MaxValue));
		r["AccentBrush"] = S(C(t.Accent));
		r["AccentSoftBrush"] = S(A(60, C(t.Accent)));
		r["OnAccentBrush"] = S((WcagLum(C(t.Accent)) > 0.3) ? Color.FromRgb(28, 28, 30) : Colors.White);
		r["EyeBrush"] = S(flag ? Color.FromRgb(28, 28, 30) : Colors.White);
		r["PupilBrush"] = S(flag ? Colors.White : Colors.Black);
		r["InvBgBrush"] = S(flag ? Color.FromRgb(28, 28, 30) : Colors.White);
		r["InvFgBrush"] = S(flag ? Colors.White : Colors.Black);
		r["TrackBrush"] = S(flag ? Color.FromArgb(35, 0, 0, 0) : Color.FromArgb(45, byte.MaxValue, byte.MaxValue, byte.MaxValue));
		return flag;
	}
}
