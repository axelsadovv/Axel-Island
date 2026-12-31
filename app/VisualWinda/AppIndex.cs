using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;

namespace VisualWinda;

public sealed class AppIndex
{
	public List<AppEntry> All { get; private set; } = new List<AppEntry>();


	public bool Ready { get; private set; }

	public async Task BuildAsync()
	{
		All = await Task.Run(delegate
		{
			List<AppEntry> res = new List<AppEntry>();
			string[] obj = new string[2]
			{
				Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
				Environment.GetFolderPath(Environment.SpecialFolder.StartMenu)
			};
			HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			string[] array = obj;
			foreach (string path in array)
			{
				if (Directory.Exists(path))
				{
					IEnumerable<string> enumerable;
					try
					{
						enumerable = Directory.EnumerateFiles(path, "*.*", SearchOption.AllDirectories).ToList();
					}
					catch
					{
						continue;
					}
					foreach (string item in enumerable)
					{
						string text = Path.GetExtension(item).ToLowerInvariant();
						if (!(text != ".lnk") || !(text != ".url"))
						{
							string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(item);
							string text2 = fileNameWithoutExtension.ToLowerInvariant();
							if (!text2.Contains("uninstall") && !text2.Contains("удален") && !text2.Contains("удалить") && !text2.Contains("readme") && !text2.Contains("help") && !text2.Contains("справка") && seen.Add(fileNameWithoutExtension))
							{
								res.Add(new AppEntry
								{
									Name = fileNameWithoutExtension,
									Path = item
								});
							}
						}
					}
				}
			}
			array = new string[2]
			{
				Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
				Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
			};
			foreach (string path2 in array)
			{
				try
				{
					if (Directory.Exists(path2))
					{
						foreach (string item2 in Directory.EnumerateFiles(path2, "*.lnk"))
						{
							string fileNameWithoutExtension2 = Path.GetFileNameWithoutExtension(item2);
							if (seen.Add(fileNameWithoutExtension2))
							{
								res.Add(new AppEntry
								{
									Name = fileNameWithoutExtension2,
									Path = item2
								});
							}
						}
					}
				}
				catch
				{
				}
			}
			foreach (AppEntry item3 in ShellIcons.AppsFolder())
			{
				string text3 = item3.Name.ToLowerInvariant();
				if (!text3.Contains("uninstall") && !text3.Contains("удален") && !text3.Contains("удалить") && !text3.Contains("readme") && seen.Add(item3.Name))
				{
					res.Add(item3);
				}
			}
			try
			{
				foreach (AppEntry item4 in GameLibraries())
				{
					if (seen.Add(item4.Name))
					{
						res.Add(item4);
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("games: " + ex.Message);
			}
			Sys("Параметры", "ms-settings:");
			Sys("Калькулятор", "calc.exe");
			Sys("Проводник", "explorer.exe");
			Sys("Диспетчер задач", "taskmgr.exe");
			Sys("Блокнот", "notepad.exe");
			Sys("Панель управления", "control.exe");
			return res.OrderBy((AppEntry a) => a.Name).ToList();
			void Sys(string n, string p)
			{
				if (seen.Add(n))
				{
					res.Add(new AppEntry
					{
						Name = n,
						Path = p
					});
				}
			}
		});
		Ready = true;
	}

	private static List<AppEntry> GameLibraries()
	{
		List<AppEntry> list = new List<AppEntry>();
		string text = Registry.GetValue("HKEY_CURRENT_USER\\Software\\Valve\\Steam", "SteamPath", null) as string;
		if (!string.IsNullOrEmpty(text))
		{
			List<string> list2 = new List<string> { Path.Combine(text.Replace('/', '\\'), "steamapps") };
			string path = Path.Combine(list2[0], "libraryfolders.vdf");
			if (File.Exists(path))
			{
				foreach (Match item in Regex.Matches(File.ReadAllText(path), "\"path\"\\s+\"([^\"]+)\""))
				{
					list2.Add(Path.Combine(item.Groups[1].Value.Replace("\\\\", "\\"), "steamapps"));
				}
			}
			foreach (string item2 in list2.Distinct<string>(StringComparer.OrdinalIgnoreCase))
			{
				if (!Directory.Exists(item2))
				{
					continue;
				}
				foreach (string item3 in Directory.EnumerateFiles(item2, "appmanifest_*.acf"))
				{
					try
					{
						string input = File.ReadAllText(item3);
						string value = Regex.Match(input, "\"appid\"\\s+\"(\\d+)\"").Groups[1].Value;
						string value2 = Regex.Match(input, "\"name\"\\s+\"([^\"]+)\"").Groups[1].Value;
						if (!(value == "") && !(value2 == "") && !(value == "228980") && !value2.Contains("Redistributable") && !value2.StartsWith("Proton") && !value2.StartsWith("Steam Linux"))
						{
							list.Add(new AppEntry
							{
								Name = value2,
								Path = "steam://rungameid/" + value
							});
						}
					}
					catch
					{
					}
				}
			}
		}
		InlineArray5<string> buffer = default(InlineArray5<string>);
		buffer[0] = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
		buffer[1] = "Epic";
		buffer[2] = "EpicGamesLauncher";
		buffer[3] = "Data";
		buffer[4] = "Manifests";
		string path2 = Path.Combine(buffer);
		if (Directory.Exists(path2))
		{
			foreach (string item4 in Directory.EnumerateFiles(path2, "*.item"))
			{
				try
				{
					using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(item4));
					JsonElement r = jsonDocument.RootElement;
					string text2 = Get("DisplayName");
					string text3 = Get("AppName");
					string value3 = Get("CatalogNamespace");
					string value4 = Get("CatalogItemId");
					if (!(text2 == "") && !(text3 == ""))
					{
						list.Add(new AppEntry
						{
							Name = text2,
							Path = $"com.epicgames.launcher://apps/{value3}%3A{value4}%3A{text3}?action=launch&silent=true"
						});
					}
					string Get(string k)
					{
						if (!r.TryGetProperty(k, out var value5))
						{
							return "";
						}
						return value5.GetString() ?? "";
					}
				}
				catch
				{
				}
			}
		}
		return list;
	}

	public IEnumerable<AppEntry> Search(string q)
	{
		q = (q ?? "").Trim().ToLowerInvariant();
		if (q.Length == 0)
		{
			return Enumerable.Empty<AppEntry>();
		}
		return from a in All
			select new
			{
				a = a,
				n = a.Name.ToLowerInvariant()
			} into x
			where x.n.Contains(q) || Initials(x.n).StartsWith(q)
			orderby (!x.n.StartsWith(q)) ? (x.n.Split(' ').Any((string w) => w.StartsWith(q)) ? 1 : 2) : 0, x.n.Length
			select x.a;
	}

	private static string Initials(string s)
	{
		return new string((from w in s.Split(new char[3] { ' ', '-', '_' }, StringSplitOptions.RemoveEmptyEntries)
			select w[0]).ToArray());
	}

	public AppEntry Find(string path)
	{
		return All.FirstOrDefault((AppEntry a) => string.Equals(a.Path, path, StringComparison.OrdinalIgnoreCase));
	}

	public List<AppEntry> Favorites()
	{
		return Settings.Current.FavoriteApps.Select(delegate(string p)
		{
			AppEntry appEntry = Find(p);
			if (appEntry != null)
			{
				return appEntry;
			}
			string name = Path.GetFileNameWithoutExtension(p);
			if (!File.Exists(p) && p.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
			{
				AppEntry appEntry2 = All.FirstOrDefault((AppEntry a) => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));
				if (appEntry2 != null)
				{
					return new AppEntry
					{
						Name = appEntry2.Name,
						Path = appEntry2.Path,
						Args = appEntry2.Args,
						Fav = p
					};
				}
			}
			return new AppEntry
			{
				Name = name,
				Path = p
			};
		}).ToList();
	}

	public static void Launch(string path)
	{
		try
		{
			Process.Start(new ProcessStartInfo(path)
			{
				UseShellExecute = true
			});
			return;
		}
		catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
		{
			return;
		}
		catch (Exception ex2)
		{
			Log.Write("launch: " + ex2.Message);
		}
		if (File.Exists(path) || path.StartsWith("shell:", StringComparison.OrdinalIgnoreCase))
		{
			try
			{
				Process.Start(new ProcessStartInfo("explorer.exe", "\"" + path + "\"")
				{
					UseShellExecute = true
				});
				return;
			}
			catch (Exception ex3)
			{
				Log.Write("launch explorer: " + ex3.Message);
			}
		}
		Application.Current?.Dispatcher.InvokeAsync(delegate
		{
			Hub.Island?.ShowActivity("\ue783", "#FF9F0A", "Программа не открылась", "Уберите её из быстрого запуска и добавьте снова", null, 4.0);
		});
	}
}
