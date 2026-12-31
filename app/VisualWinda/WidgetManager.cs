using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Threading;
using Microsoft.Win32;

namespace VisualWinda;

public sealed class WidgetManager
{
	private readonly List<WidgetConfig> _configs = new List<WidgetConfig>();

	private readonly Dictionary<string, DesktopWidgetWindow> _windows = new Dictionary<string, DesktopWidgetWindow>();

	private readonly DispatcherTimer _tick = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(1L)
	};

	private readonly DispatcherTimer _save = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(700L)
	};

	private bool _quitting;

	private Rectangle? _game;

	public static bool NoWidgets;

	private const double Pad = 36.0;

	private readonly List<WidgetConfig> _gone = new List<WidgetConfig>();

	private readonly List<WidgetConfig> _undo = new List<WidgetConfig>();

	private readonly Dictionary<WidgetConfig, int> _undoPos = new Dictionary<WidgetConfig, int>();

	private DateTime _undoAt;

	private static string FilePath => Path.Combine(Settings.Dir, "widgets.json");

	public IReadOnlyList<WidgetConfig> Configs => _configs;

	public int Hidden => _configs.Count((WidgetConfig c) => !Allowed(c));

	private static string GonePath => Path.Combine(Settings.Dir, "widgets-removed.json");

	public bool CanUndo
	{
		get
		{
			if (_undo.Count > 0)
			{
				return (DateTime.Now - _undoAt).TotalMinutes < 10.0;
			}
			return false;
		}
	}

	public bool AnyOwnLook => _configs.Any((WidgetConfig c) => c.BgOpacity >= 0 || c.BgColor != null);

	public event Action Changed;

	public WidgetManager()
	{
		_tick.Tick += delegate
		{
			UnderGame();
			foreach (DesktopWidgetWindow item in _windows.Values.ToList())
			{
				try
				{
					item.ApplyLook();
					item.View.Tick();
				}
				catch (Exception ex)
				{
					Log.Write("widget tick: " + ex.Message);
				}
			}
		};
		_save.Tick += delegate
		{
			_save.Stop();
			SaveNow();
		};
		SystemEvents.DisplaySettingsChanging += delegate
		{
			_save.Dispatcher.BeginInvoke((Action)delegate
			{
				_save.Stop();
			});
		};
		ScreenGuard.Settled += delegate
		{
			_save.Stop();
			foreach (DesktopWidgetWindow item2 in _windows.Values.ToList())
			{
				item2.BackToPlace();
			}
			_save.Stop();
		};
	}

	public void Game(Rectangle? area)
	{
		_game = area;
		UnderGame();
	}

	private void UnderGame()
	{
		if (_quitting)
		{
			return;
		}
		foreach (DesktopWidgetWindow item in _windows.Values.ToList())
		{
			Rectangle? game = _game;
			int num;
			if (game.HasValue)
			{
				Rectangle valueOrDefault = game.GetValueOrDefault();
				num = (item.On(valueOrDefault) ? 1 : 0);
			}
			else
			{
				num = 0;
			}
			bool flag = (byte)num != 0;
			if (flag != (item.Visibility != Visibility.Visible))
			{
				if (GameGuard.Anywhere)
				{
					break;
				}
				item.Visibility = (flag ? Visibility.Hidden : Visibility.Visible);
			}
		}
	}

	public int Count(string type)
	{
		return _configs.Count((WidgetConfig c) => c.Type == type);
	}

	public void Start()
	{
		try
		{
			_configs.AddRange(SafeFile.Load<List<WidgetConfig>>(FilePath) ?? new List<WidgetConfig>());
			_gone.AddRange(SafeFile.Load<List<WidgetConfig>>(GonePath) ?? new List<WidgetConfig>());
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
		_configs.RemoveAll((WidgetConfig c) => WidgetCatalog.Find(c.Type) == null);
		if (NoWidgets)
		{
			_configs.Clear();
		}
		if (!StartGuard.SafeMode)
		{
			foreach (WidgetConfig config in _configs)
			{
				if (Allowed(config))
				{
					Open(config);
				}
			}
		}
		_tick.Start();
	}

	public static bool ProOnly(string type)
	{
		switch (type)
		{
		case "keys":
		case "note":
		case "todo":
		case "agenda":
		case "faceit":
		case "pet":
		case "calendar":
		case "weekday":
			return true;
		default:
			return false;
		}
	}

	private static bool AlwaysFree(string type)
	{
		return type == "folder";
	}

	private static bool Counts(string type)
	{
		if (!ProOnly(type))
		{
			return !AlwaysFree(type);
		}
		return false;
	}

	private bool Allowed(WidgetConfig c)
	{
		if (!Pro.Has && !AlwaysFree(c.Type))
		{
			return c == _configs.FirstOrDefault((WidgetConfig x) => Counts(x.Type));
		}
		return true;
	}

	public void ApplyPro()
	{
		if (!_quitting && !StartGuard.SafeMode)
		{
			Sync();
			SaveNow();
			this.Changed?.Invoke();
		}
	}

	private void Sync()
	{
		foreach (WidgetConfig item in _configs.ToList())
		{
			bool flag = _windows.ContainsKey(item.Id);
			DesktopWidgetWindow value;
			if (Allowed(item) && !flag)
			{
				Open(item);
			}
			else if (!Allowed(item) && flag && _windows.TryGetValue(item.Id, out value))
			{
				if (!value.Away)
				{
					item.X = value.Left;
					item.Y = value.Top;
				}
				_windows.Remove(item.Id);
				value.CloseForGood();
			}
		}
	}

	public bool Waits(string type)
	{
		if (!Pro.Has && _configs.Any((WidgetConfig c) => c.Type == type))
		{
			return !_configs.Any((WidgetConfig c) => c.Type == type && Allowed(c));
		}
		return false;
	}

	public void Add(string type)
	{
		WidgetInfo widgetInfo = WidgetCatalog.Find(type);
		if (widgetInfo == null || (!Pro.Has && ProOnly(type) && !Pro.Require(Loc.T(widgetInfo.Name))) || (!Pro.Has && Counts(type) && _configs.Any((WidgetConfig c) => Counts(c.Type)) && !Pro.Require(Loc.T("Больше одного виджета"))))
		{
			return;
		}
		WidgetConfig widgetConfig = new WidgetConfig
		{
			Type = type
		};
		if (Count(type) == 0)
		{
			WidgetConfig widgetConfig2 = _gone.LastOrDefault((WidgetConfig c) => c.Type == type);
			if (widgetConfig2 != null)
			{
				widgetConfig.Data = widgetConfig2.Data;
				widgetConfig.Scale = widgetConfig2.Scale;
				widgetConfig.CropX = widgetConfig2.CropX;
				widgetConfig.CropY = widgetConfig2.CropY;
				widgetConfig.CropZoom = widgetConfig2.CropZoom;
				_gone.Remove(widgetConfig2);
			}
		}
		WidgetView widgetView = widgetInfo.Create();
		System.Windows.Point point = FindSpot(widgetView.Width + 36.0, widgetView.Height + 36.0);
		widgetConfig.X = point.X;
		widgetConfig.Y = point.Y;
		_configs.Add(widgetConfig);
		Open(widgetConfig, widgetView);
		SaveNow();
		this.Changed?.Invoke();
	}

	private static List<Rect> Areas()
	{
		double i = SystemParameters.PrimaryScreenWidth / (double)Math.Max(1, Screen.PrimaryScreen.Bounds.Width);
		return (from s in Screen.AllScreens
			orderby s.Primary descending, s.Bounds.X
			select s.WorkingArea into a
			select new Rect((double)a.X * i, (double)a.Y * i, (double)a.Width * i, (double)a.Height * i)).ToList();
	}

	public bool Shown(WidgetConfig c)
	{
		return Allowed(c);
	}

	private System.Windows.Size SizeOf(WidgetConfig c)
	{
		if (_windows.TryGetValue(c.Id, out var value) && value.ActualWidth > 0.0)
		{
			return new System.Windows.Size(value.ActualWidth, value.ActualHeight);
		}
		return SizeOf(WidgetCatalog.Find(c.Type).Create(), c.Scale);
	}

	private static System.Windows.Size SizeOf(WidgetView v, double scale)
	{
		double num = Math.Clamp((scale <= 0.0) ? 1.0 : scale, 0.6, 2.2);
		return new System.Windows.Size(v.Width * num + 36.0, v.Height * num + 36.0);
	}

	public List<WidgetPlace> Places(bool visible)
	{
		List<Rect> list = Areas();
		List<WidgetPlace> list2 = new List<WidgetPlace>();
		foreach (WidgetConfig config in _configs)
		{
			if ((!visible || Allowed(config)) && !(config.Type == "folder"))
			{
				System.Windows.Size size = SizeOf(config);
				System.Windows.Point mid = new System.Windows.Point(config.X + size.Width / 2.0, config.Y + size.Height / 2.0);
				int num = Math.Max(0, list.FindIndex((Rect a) => a.Contains(mid)));
				Rect rect = list[num];
				list2.Add(new WidgetPlace
				{
					Type = config.Type,
					Data = (config.Data ?? ""),
					Scale = ((config.Scale <= 0.0) ? 1.0 : config.Scale),
					Locked = config.Locked,
					BgOpacity = config.BgOpacity,
					BgColor = config.BgColor,
					Screen = num,
					AreaW = rect.Width,
					AreaH = rect.Height,
					X = Math.Clamp((config.X - rect.X) / Math.Max(1.0, rect.Width - size.Width), 0.0, 1.0),
					Y = Math.Clamp((config.Y - rect.Y) / Math.Max(1.0, rect.Height - size.Height), 0.0, 1.0)
				});
			}
		}
		return list2;
	}

	public (List<WidgetConfig> removed, List<string> added) Swap(List<WidgetPlace> places, Func<WidgetConfig, bool> own, bool bare = false, bool exact = false)
	{
		List<WidgetConfig> old = _configs.Where((WidgetConfig c) => own(c) && (Pro.Has || (Counts(c.Type) && Allowed(c)))).ToList();
		List<(WidgetConfig, WidgetView)> list = new List<(WidgetConfig, WidgetView)>();
		List<Rect> list2 = Areas();
		List<WidgetPlace> list3 = places.Where((WidgetPlace p) => !_configs.Any((WidgetConfig c) => !own(c) && c.Type == p.Type && c.Data == p.Data)).ToList();
		if (!bare && !list3.Any((WidgetPlace p) => own(new WidgetConfig
		{
			Type = p.Type
		})))
		{
			old.Clear();
		}
		int num = ((old.Count > 0) ? _configs.IndexOf(old[0]) : 0);
		List<Rect> list4 = (from c in _configs
			where !old.Contains(c) && _windows.ContainsKey(c.Id)
			select new Rect(new System.Windows.Point(c.X, c.Y), SizeOf(c))).ToList();
		foreach (WidgetPlace p2 in list3)
		{
			WidgetInfo widgetInfo = WidgetCatalog.Find(p2.Type);
			if (widgetInfo != null && (Pro.Has || !ProOnly(p2.Type)))
			{
				Rect ar = list2[(p2.Screen < list2.Count) ? p2.Screen : 0];
				double num2 = ((p2.AreaW > 0.0 && p2.AreaH > 0.0) ? Math.Min(1.0, Math.Min(ar.Width / p2.AreaW, ar.Height / p2.AreaH)) : 1.0);
				WidgetConfig widgetConfig = new WidgetConfig
				{
					Type = p2.Type,
					Scale = Math.Clamp(p2.Scale * num2, 0.6, 2.2),
					Locked = p2.Locked,
					BgOpacity = p2.BgOpacity,
					BgColor = p2.BgColor
				};
				widgetConfig.Data = ((!string.IsNullOrEmpty(p2.Data)) ? p2.Data : (old.FirstOrDefault((WidgetConfig c) => c.Type == p2.Type)?.Data ?? ""));
				WidgetView widgetView = widgetInfo.Create();
				System.Windows.Size size = SizeOf(widgetView, widgetConfig.Scale);
				Rect r = new Rect(new System.Windows.Point(ar.X + p2.X * Math.Max(0.0, ar.Width - size.Width), ar.Y + p2.Y * Math.Max(0.0, ar.Height - size.Height)), size);
				if ((!exact || !(Math.Abs(p2.AreaW - ar.Width) < 2.0) || !(Math.Abs(p2.AreaH - ar.Height) < 2.0)) && list4.Any((Rect t) => Covers(t, r)))
				{
					r = Free(ar, list4, r);
				}
				list4.Add(r);
				widgetConfig.X = r.X;
				widgetConfig.Y = r.Y;
				list.Add((widgetConfig, widgetView));
			}
		}
		foreach (WidgetConfig item in old)
		{
			Drop(item);
		}
		for (int i = 0; i < list.Count; i++)
		{
			_configs.Insert(Math.Min(num + i, _configs.Count), list[i].Item1);
		}
		if (!StartGuard.SafeMode)
		{
			foreach (var (widgetConfig2, view) in list)
			{
				if (Allowed(widgetConfig2))
				{
					Open(widgetConfig2, view);
				}
			}
		}
		this.Changed?.Invoke();
		return (removed: old, added: list.Select<(WidgetConfig, WidgetView), string>(((WidgetConfig cfg, WidgetView view) a) => a.cfg.Id).ToList());
	}

	public void SwapBack(List<WidgetConfig> removed, List<string> added, List<string> order)
	{
		foreach (WidgetConfig item in _configs.Where((WidgetConfig c) => added.Contains(c.Id)).ToList())
		{
			Drop(item);
			if (!string.IsNullOrEmpty(item.Data))
			{
				_gone.Add(item);
				while (_gone.Count > 30)
				{
					_gone.RemoveAt(0);
				}
			}
		}
		foreach (WidgetConfig c2 in removed)
		{
			if (WidgetCatalog.Find(c2.Type) != null && c2.Type != "folder" && !_configs.Any((WidgetConfig x) => x.Id == c2.Id))
			{
				_configs.Add(c2);
			}
		}
		List<WidgetConfig> collection = _configs.OrderBy(Pos).ToList();
		_configs.Clear();
		_configs.AddRange(collection);
		if (!StartGuard.SafeMode && !_quitting)
		{
			Sync();
		}
		SaveNow();
		this.Changed?.Invoke();
		int Pos(WidgetConfig c)
		{
			int num = order.IndexOf(c.Id);
			if (num >= 0)
			{
				return num;
			}
			return int.MaxValue;
		}
	}

	private void Drop(WidgetConfig c)
	{
		_configs.Remove(c);
		if (_windows.TryGetValue(c.Id, out var value))
		{
			_windows.Remove(c.Id);
			value.CloseForGood();
		}
	}

	private static bool Covers(Rect a, Rect b)
	{
		a.Inflate(-18.0, -18.0);
		b.Inflate(-18.0, -18.0);
		Rect rect = Rect.Intersect(a, b);
		if (!rect.IsEmpty)
		{
			return rect.Width * rect.Height > 0.12 * Math.Min(a.Width * a.Height, b.Width * b.Height);
		}
		return false;
	}

	private static Rect Free(Rect ar, List<Rect> taken, Rect r)
	{
		for (double num = ar.Right - r.Width - 24.0; num > ar.Left; num -= 20.0)
		{
			for (double num2 = ar.Top + 24.0; num2 + r.Height < ar.Bottom; num2 += 20.0)
			{
				Rect t = new Rect(num, num2, r.Width, r.Height);
				if (!taken.Any((Rect o) => Covers(o, t)))
				{
					return t;
				}
			}
		}
		return r;
	}

	private void Remember(WidgetConfig c, int pos)
	{
		if ((DateTime.Now - _undoAt).TotalSeconds > 2.0)
		{
			_undo.Clear();
			_undoPos.Clear();
		}
		_undoAt = DateTime.Now;
		_undo.Add(c);
		_undoPos[c] = pos;
		if (!string.IsNullOrEmpty(c.Data) && !(c.Type == "folder"))
		{
			_gone.Add(c);
			while (_gone.Count > 30)
			{
				_gone.RemoveAt(0);
			}
		}
	}

	public void Undo()
	{
		List<WidgetConfig> list = new List<WidgetConfig>();
		for (int num = _undo.Count - 1; num >= 0; num--)
		{
			WidgetConfig widgetConfig = _undo[num];
			_gone.Remove(widgetConfig);
			if (widgetConfig.Type == "folder")
			{
				widgetConfig.Data = "";
			}
			if (!_configs.Contains(widgetConfig))
			{
				int value;
				int index = (_undoPos.TryGetValue(widgetConfig, out value) ? Math.Clamp(value, 0, _configs.Count) : _configs.Count);
				_configs.Insert(index, widgetConfig);
				list.Add(widgetConfig);
			}
		}
		if (StartGuard.SafeMode)
		{
			foreach (WidgetConfig item in list)
			{
				if (Allowed(item) && !_windows.ContainsKey(item.Id))
				{
					Open(item);
				}
			}
		}
		else if (!_quitting)
		{
			Sync();
		}
		_undo.Clear();
		_undoPos.Clear();
		SaveNow();
		this.Changed?.Invoke();
	}

	public void Remove(string id)
	{
		WidgetConfig widgetConfig = _configs.FirstOrDefault((WidgetConfig c) => c.Id == id);
		if (widgetConfig == null)
		{
			return;
		}
		bool num;
		if (!_windows.TryGetValue(id, out var value) || !(value.View is FolderWidget folderWidget))
		{
			if (widgetConfig.Type != "folder")
			{
				goto IL_00a9;
			}
			num = FolderWidget.ReturnAllOf(widgetConfig);
		}
		else
		{
			num = folderWidget.ReturnAll();
		}
		if (!num)
		{
			Hub.Island?.ShowActivity("\ue8b7", "#FF9F0A", "Папка не убрана", "Windows не дала вернуть часть ярлыков, они остались в папке", null, 5.0, force: true);
			return;
		}
		goto IL_00a9;
		IL_00a9:
		int pos = _configs.IndexOf(widgetConfig);
		_configs.Remove(widgetConfig);
		if (_windows.TryGetValue(id, out var value2))
		{
			_windows.Remove(id);
			value2.CloseForGood();
		}
		Remember(widgetConfig, pos);
		if (!Pro.Has)
		{
			foreach (WidgetConfig config in _configs)
			{
				if (Allowed(config) && !_windows.ContainsKey(config.Id))
				{
					Open(config);
				}
			}
		}
		SaveNow();
		this.Changed?.Invoke();
	}

	public void RemoveAll()
	{
		foreach (string item in (from c in _configs
			where Pro.Has || !ProOnly(c.Type)
			select c.Id).ToList())
		{
			Remove(item);
		}
	}

	public void RemoveType(string type)
	{
		WidgetConfig widgetConfig = _configs.LastOrDefault((WidgetConfig c) => c.Type == type && Allowed(c)) ?? (Pro.Has ? _configs.LastOrDefault((WidgetConfig c) => c.Type == type) : null);
		if (widgetConfig != null)
		{
			Remove(widgetConfig.Id);
		}
	}

	private void Open(WidgetConfig cfg, WidgetView view = null)
	{
		WidgetInfo widgetInfo = WidgetCatalog.Find(cfg.Type);
		if (widgetInfo == null)
		{
			return;
		}
		if (view == null)
		{
			view = widgetInfo.Create();
		}
		view.Config = cfg;
		DesktopWidgetWindow w = new DesktopWidgetWindow(cfg, view, this);
		_windows[cfg.Id] = w;
		w.Closed += delegate
		{
			if (!_quitting && _windows.ContainsKey(cfg.Id) && _windows[cfg.Id] == w)
			{
				_windows.Remove(cfg.Id);
				DispatcherTimer t = new DispatcherTimer
				{
					Interval = TimeSpan.FromSeconds(2L)
				};
				t.Tick += delegate
				{
					t.Stop();
					if (_configs.Contains(cfg) && !_quitting)
					{
						Open(cfg);
					}
				};
				t.Start();
			}
		};
		w.Show();
	}

	private System.Windows.Point FindSpot(double w, double h)
	{
		Rectangle workingArea = IslandWindow.IslandScreen.WorkingArea;
		double num = SystemParameters.PrimaryScreenWidth / (double)Math.Max(1, Screen.PrimaryScreen.Bounds.Width);
		Rect rect = new Rect((double)workingArea.X * num, (double)workingArea.Y * num, (double)workingArea.Width * num, (double)workingArea.Height * num);
		DesktopWidgetWindow value;
		List<Rect> source = (from c in _configs
			select (!_windows.TryGetValue(c.Id, out value)) ? Rect.Empty : new Rect(c.X, c.Y, value.ActualWidth, value.ActualHeight) into r
			where !r.IsEmpty
			select r).ToList();
		for (double num2 = rect.Right - w - 24.0; num2 > rect.Left + 160.0; num2 -= 20.0)
		{
			for (double num3 = rect.Top + 70.0; num3 + h < rect.Bottom; num3 += 20.0)
			{
				Rect r2 = new Rect(num2, num3, w, h);
				if (!source.Any((Rect t) => t.IntersectsWith(r2)))
				{
					return new System.Windows.Point(num2, num3);
				}
			}
		}
		return new System.Windows.Point(rect.Right - w - 60.0, rect.Top + 90.0);
	}

	public void Moved()
	{
		_save.Stop();
		_save.Start();
	}

	public void RefreshLook()
	{
		foreach (DesktopWidgetWindow item in _windows.Values.ToList())
		{
			item.ApplyLook();
		}
	}

	public void ResetLooks()
	{
		foreach (WidgetConfig config in _configs)
		{
			config.BgOpacity = -1;
			config.BgColor = null;
		}
		RefreshLook();
		SaveNow();
	}

	public void SaveNow()
	{
		if (App.TestMode)
		{
			return;
		}
		try
		{
			Directory.CreateDirectory(Settings.Dir);
			if (_gone.Count > 0 || File.Exists(GonePath))
			{
				SafeFile.Write(GonePath, JsonSerializer.Serialize(_gone));
			}
			SafeFile.Write(FilePath, JsonSerializer.Serialize(_configs, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	public void Quit()
	{
		SaveNow();
		_quitting = true;
		foreach (DesktopWidgetWindow item in _windows.Values.ToList())
		{
			item.CloseForGood();
		}
		_windows.Clear();
	}
}
