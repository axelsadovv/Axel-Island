using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ZXing;
using ZXing.QrCode;
using ZXing.Rendering;

namespace VisualWinda;

public static class TextTools
{
	private const string En = "qwertyuiop[]asdfghjkl;'zxcvbnm,./`QWERTYUIOP{}ASDFGHJKL:\"ZXCVBNM<>?~@#$^&";

	private const string Ru = "йцукенгшщзхъфывапролджэячсмитьбю.ёЙЦУКЕНГШЩЗХЪФЫВАПРОЛДЖЭЯЧСМИТЬБЮ,Ё\"№;:?";

	private static readonly Dictionary<char, string> Tr = new Dictionary<char, string>
	{
		['а'] = "a",
		['б'] = "b",
		['в'] = "v",
		['г'] = "g",
		['д'] = "d",
		['е'] = "e",
		['ё'] = "yo",
		['ж'] = "zh",
		['з'] = "z",
		['и'] = "i",
		['й'] = "y",
		['к'] = "k",
		['л'] = "l",
		['м'] = "m",
		['н'] = "n",
		['о'] = "o",
		['п'] = "p",
		['р'] = "r",
		['с'] = "s",
		['т'] = "t",
		['у'] = "u",
		['ф'] = "f",
		['х'] = "kh",
		['ц'] = "ts",
		['ч'] = "ch",
		['ш'] = "sh",
		['щ'] = "shch",
		['ъ'] = "",
		['ы'] = "y",
		['ь'] = "",
		['э'] = "e",
		['ю'] = "yu",
		['я'] = "ya"
	};

	private static readonly HttpClient Http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(15L)
	};

	private static DateTime _gtxBlockedUntil;

	public static string FixLayout(string s)
	{
		int num = s.Count((char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'));
		int num2 = s.Count((char c) => (c >= 'а' && c <= 'я') || (c >= 'А' && c <= 'Я') || c == 'ё' || c == 'Ё');
		string text = ((num >= num2) ? "qwertyuiop[]asdfghjkl;'zxcvbnm,./`QWERTYUIOP{}ASDFGHJKL:\"ZXCVBNM<>?~@#$^&" : "йцукенгшщзхъфывапролджэячсмитьбю.ёЙЦУКЕНГШЩЗХЪФЫВАПРОЛДЖЭЯЧСМИТЬБЮ,Ё\"№;:?");
		string text2 = ((num >= num2) ? "йцукенгшщзхъфывапролджэячсмитьбю.ёЙЦУКЕНГШЩЗХЪФЫВАПРОЛДЖЭЯЧСМИТЬБЮ,Ё\"№;:?" : "qwertyuiop[]asdfghjkl;'zxcvbnm,./`QWERTYUIOP{}ASDFGHJKL:\"ZXCVBNM<>?~@#$^&");
		StringBuilder stringBuilder = new StringBuilder(s.Length);
		foreach (char c2 in s)
		{
			int num3 = text.IndexOf(c2);
			stringBuilder.Append((num3 >= 0) ? text2[num3] : c2);
		}
		return stringBuilder.ToString();
	}

	public static string Translit(string s)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (char c in s)
		{
			char key = char.ToLowerInvariant(c);
			if (Tr.TryGetValue(key, out var value))
			{
				if (char.IsUpper(c) && value.Length > 0)
				{
					char reference = char.ToUpperInvariant(value[0]);
					value = string.Concat(new ReadOnlySpan<char>(ref reference), value.Substring(1));
				}
				stringBuilder.Append(value);
			}
			else
			{
				stringBuilder.Append(c);
			}
		}
		return stringBuilder.ToString();
	}

	public static string Sentence(string s)
	{
		StringBuilder stringBuilder = new StringBuilder(s.ToLower());
		bool flag = true;
		for (int i = 0; i < stringBuilder.Length; i++)
		{
			if (flag && char.IsLetter(stringBuilder[i]))
			{
				stringBuilder[i] = char.ToUpper(stringBuilder[i]);
				flag = false;
			}
			else if (stringBuilder[i] == '.' || stringBuilder[i] == '!' || stringBuilder[i] == '?' || stringBuilder[i] == '\n')
			{
				flag = true;
			}
		}
		return stringBuilder.ToString();
	}

	public static string Clean(string s)
	{
		s = s.Replace("\u200b", "").Replace("\u200c", "").Replace("\u200d", "")
			.Replace("\ufeff", "")
			.Replace('\u00a0', ' ');
		s = s.Replace("\r\n", "\n");
		IEnumerable<string> values = from l in s.Split('\n')
			select Regex.Replace(l, "[ \\t]+", " ").Trim();
		s = string.Join("\n", values);
		s = Regex.Replace(s, "\\n{3,}", "\n\n");
		return s.Trim();
	}

	public static string Json(string s)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(s);
			return JsonSerializer.Serialize(jsonDocument.RootElement, new JsonSerializerOptions
			{
				WriteIndented = true,
				Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
			});
		}
		catch
		{
			return s;
		}
	}

	public static string TitleCase(string s)
	{
		return Loc.Culture.TextInfo.ToTitleCase(s.ToLower());
	}

	public static string JoinLines(string s)
	{
		s = s.Replace("\r\n", "\n");
		string[] source = Regex.Split(s, "\\n\\s*\\n");
		return string.Join("\n\n", source.Select((string p) => Regex.Replace(p.Replace("-\n", ""), "\\s*\\n\\s*", " ").Trim()));
	}

	public static string Spaces(string s)
	{
		s = Regex.Replace(s, "[ \\t ]{2,}", " ");
		s = Regex.Replace(s, " +([,.;:!?)])", "$1");
		s = Regex.Replace(s, "([(«]) +", "$1");
		return string.Join("\n", from l in s.Replace("\r\n", "\n").Split('\n')
			select l.Trim());
	}

	public static string JsonString(string s)
	{
		return JsonSerializer.Serialize(s, new JsonSerializerOptions
		{
			Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
		});
	}

	public static string TargetFor(string text, string want)
	{
		if (!MostlyCyrillic(text))
		{
			return want;
		}
		bool flag = Regex.IsMatch(text ?? "", "[іїєґІЇЄҐ]");
		if (want == "uk" && !flag)
		{
			return "uk";
		}
		if (want == "ru" && flag)
		{
			return "ru";
		}
		return "en";
	}

	public static bool MostlyCyrillic(string s)
	{
		int num = s.Count((char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'));
		return s.Count((char c) => (c >= 'а' && c <= 'я') || (c >= 'А' && c <= 'Я') || c == 'ё' || c == 'Ё') > num;
	}

	public static async Task<string> Translate(string text, string to = null)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return text;
		}
		if (to == null)
		{
			to = TargetFor(text, Settings.Current.ToLang);
		}
		string q = ((text.Length > 4800) ? text.Substring(0, 4800) : text);
		string requestUri = "https://translate.googleapis.com/translate_a/single?client=gtx&sl=auto&tl=" + to + "&dt=t";
		HttpResponseMessage httpResponseMessage = ((!(_gtxBlockedUntil > DateTime.Now)) ? (await Http.PostAsync(requestUri, new FormUrlEncodedContent(new Dictionary<string, string> { ["q"] = q }))) : null);
		using HttpResponseMessage resp = httpResponseMessage;
		if (resp == null || !resp.IsSuccessStatusCode)
		{
			if (resp != null && resp.StatusCode == HttpStatusCode.TooManyRequests)
			{
				_gtxBlockedUntil = DateTime.Now.AddMinutes(30.0);
			}
			using HttpResponseMessage r2 = await Http.PostAsync("https://clients5.google.com/translate_a/t?client=dict-chrome-ex&sl=auto&tl=" + to, new FormUrlEncodedContent(new Dictionary<string, string> { ["q"] = q }));
			r2.EnsureSuccessStatusCode();
			using JsonDocument jsonDocument = JsonDocument.Parse(await r2.Content.ReadAsStringAsync());
			JsonElement jsonElement = jsonDocument.RootElement[0];
			return (jsonElement.ValueKind == JsonValueKind.Array) ? jsonElement[0].GetString() : jsonElement.GetString();
		}
		using JsonDocument jsonDocument2 = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
		StringBuilder stringBuilder = new StringBuilder();
		foreach (JsonElement item in jsonDocument2.RootElement[0].EnumerateArray())
		{
			if (item.ValueKind == JsonValueKind.Array && item.GetArrayLength() > 0 && item[0].ValueKind == JsonValueKind.String)
			{
				stringBuilder.Append(item[0].GetString());
			}
		}
		return stringBuilder.ToString();
	}

	public static string ToBase64(string s)
	{
		return Convert.ToBase64String(Encoding.UTF8.GetBytes(s));
	}

	public static string FromBase64(string s)
	{
		try
		{
			return Encoding.UTF8.GetString(Convert.FromBase64String(s.Trim()));
		}
		catch
		{
			return s;
		}
	}

	public static string ToUrl(string s)
	{
		return Uri.EscapeDataString(s);
	}

	public static string FromUrl(string s)
	{
		try
		{
			return Uri.UnescapeDataString(s);
		}
		catch
		{
			return s;
		}
	}

	public static BitmapSource MakeQr(string text, int size = 220)
	{
		PixelData pixelData = new BarcodeWriterPixelData
		{
			Format = BarcodeFormat.QR_CODE,
			Options = new QrCodeEncodingOptions
			{
				Width = size,
				Height = size,
				Margin = 1,
				CharacterSet = "UTF-8"
			}
		}.Write(text);
		BitmapSource bitmapSource = BitmapSource.Create(pixelData.Width, pixelData.Height, 96.0, 96.0, PixelFormats.Bgra32, null, pixelData.Pixels, pixelData.Width * 4);
		bitmapSource.Freeze();
		return bitmapSource;
	}
}
