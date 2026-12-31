using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace VisualWinda;

public static class FileIndex
{
	public sealed class Entry
	{
		public string Name;

		public string Low;

		public string Path;

		public string Folder;
	}

	private static List<Entry> _files = new List<Entry>();

	private static DateTime _built = DateTime.MinValue;

	private static volatile bool _building;

	private static readonly string[] Skip = new string[11]
	{
		"node_modules", ".git", "bin", "obj", ".vs", "__pycache__", ".venv", "venv", "packages", "$recycle.bin",
		"appdata"
	};

	public static event Action Ready;

	private static IEnumerable<string> Roots()
	{
		return new List<string>
		{
			Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
			Environment.GetFolderPath(Environment.SpecialFolder.Personal),
			Native.DownloadsFolder(),
			Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
			Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
			Environment.GetFolderPath(Environment.SpecialFolder.MyMusic)
		}.Where((string d) => !string.IsNullOrEmpty(d) && Directory.Exists(d)).Distinct<string>(StringComparer.OrdinalIgnoreCase);
	}

	public static void Warm()
	{
		if (_building || (DateTime.Now - _built).TotalMinutes < 3.0)
		{
			return;
		}
		_building = true;
		Task.Run(delegate
		{
			List<Entry> list = new List<Entry>();
			try
			{
				foreach (string item in Roots())
				{
					Walk(item, 0, list);
				}
			}
			catch (Exception ex)
			{
				Log.Write(ex);
			}
			_files = list;
			_built = DateTime.Now;
			_building = false;
			Application.Current?.Dispatcher.InvokeAsync(delegate
			{
				FileIndex.Ready?.Invoke();
			});
		});
	}

	private static void Walk(string dir, int depth, List<Entry> list)
	{
		if (depth > 6 || list.Count > 60000)
		{
			return;
		}
		try
		{
			foreach (string item in Directory.EnumerateFiles(dir))
			{
				string fileName = Path.GetFileName(item);
				if (!fileName.StartsWith("~$") && !fileName.StartsWith(".") && !fileName.EndsWith(".ini", StringComparison.OrdinalIgnoreCase) && (!fileName.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) || depth <= 0))
				{
					list.Add(new Entry
					{
						Name = fileName,
						Low = fileName.ToLowerInvariant(),
						Path = item,
						Folder = Path.GetFileName(dir)
					});
				}
			}
			foreach (string item2 in Directory.EnumerateDirectories(dir))
			{
				string fileName2 = Path.GetFileName(item2);
				if (fileName2.StartsWith(".") || ((ReadOnlySpan<string>)Skip).Contains(fileName2.ToLowerInvariant()))
				{
					continue;
				}
				try
				{
					if ((File.GetAttributes(item2) & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint)) != 0)
					{
						continue;
					}
				}
				catch
				{
					continue;
				}
				list.Add(new Entry
				{
					Name = fileName2,
					Low = fileName2.ToLowerInvariant(),
					Path = item2,
					Folder = Path.GetFileName(dir)
				});
				Walk(item2, depth + 1, list);
			}
		}
		catch
		{
		}
	}

	public static List<Entry> Search(string q, int max = 5)
	{
		Warm();
		string text = (q ?? "").Trim().ToLowerInvariant();
		if (text.Length < 2)
		{
			return new List<Entry>();
		}
		string[] words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		return (from f in _files
			where words.All((string w) => f.Low.Contains(w))
			orderby f.Low.StartsWith(words[0]) descending, f.Low.Length
			select f).Take(max).ToList();
	}
}
