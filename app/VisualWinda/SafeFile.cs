using System;
using System.IO;
using System.Text;
using System.Text.Json;

namespace VisualWinda;

public static class SafeFile
{
	private static readonly object Gate = new object();

	public static readonly JsonSerializerOptions Json = new JsonSerializerOptions
	{
		AllowTrailingCommas = true,
		ReadCommentHandling = JsonCommentHandling.Skip
	};

	public static void Write(string path, string text)
	{
		lock (Gate)
		{
			string text2 = path + ".tmp";
			using (FileStream fileStream = new FileStream(text2, FileMode.Create, FileAccess.Write))
			{
				byte[] bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text);
				fileStream.Write(bytes, 0, bytes.Length);
				fileStream.Flush(flushToDisk: true);
			}
			try
			{
				if (File.Exists(path))
				{
					File.Replace(text2, path, path + ".bak", ignoreMetadataErrors: true);
				}
				else
				{
					File.Move(text2, path);
				}
			}
			catch (Exception ex)
			{
				Log.Write("safe write: " + ex.Message);
				File.Copy(text2, path, overwrite: true);
			}
		}
	}

	public static T Load<T>(string path) where T : class
	{
		string[] array = new string[2]
		{
			path,
			path + ".bak"
		};
		foreach (string text in array)
		{
			try
			{
				if (!File.Exists(text))
				{
					continue;
				}
				T val = JsonSerializer.Deserialize<T>(File.ReadAllText(text), Json);
				if (val == null)
				{
					continue;
				}
				if (text != path)
				{
					Log.Write("взята прежняя версия: " + Path.GetFileName(path));
				}
				return val;
			}
			catch (Exception ex)
			{
				Log.Write("load " + Path.GetFileName(text) + ": " + ex.Message);
			}
		}
		return null;
	}
}
