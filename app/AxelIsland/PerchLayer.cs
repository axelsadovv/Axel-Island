using System;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Media;
using System.Windows.Threading;

namespace AxelIsland;

public sealed class PerchLayer : FrameworkElement
{
	public static PerchLayer Instance;

	private readonly FrameworkElement _host;

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(33L)
	};

	private readonly DispatcherTimer _slow = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(3L)
	};

	private readonly DateTime _start = DateTime.Now;

	private double _fw;

	private double _fh;

	private CatState _trigger;

	private DateTime _triggerUntil;

	private DateTime _leafStart = DateTime.MinValue;

	private DateTime _nextLeaf = DateTime.Now.AddSeconds(40.0);

	private bool _offline;

	private bool _tired;

	private bool _wasHover;

	private DateTime _hoverSince;

	private bool _hidden;

	public Func<bool> Collapsed;

	public Func<bool> Downloading;

	public Func<bool> Hover;

	public Func<Point?> PillAnchor;

	public Func<double> MusicLevel;

	private bool _checking;

	public bool Paused { get; set; }

	public bool Hidden
	{
		get
		{
			return _hidden;
		}
		set
		{
			if (_hidden != value)
			{
				_hidden = value;
				Refresh();
			}
		}
	}

	public CatState Current { get; private set; }

	public Rect Drawn { get; private set; } = Rect.Empty;


	public static double Below
	{
		get
		{
			if ((Settings.Current.PerchPet ?? "none") == "none" || (Settings.Current.PerchPlace ?? "under") == "inside")
			{
				return 0.0;
			}
			return Math.Max(0.0, PlaceRect(new Rect(0.0, 0.0, 0.0, 0.0), (double)Math.Clamp(Settings.Current.PerchSize, 60, 160) / 100.0 * 0.8, Settings.Current.PerchPlace ?? "under").Bottom);
		}
	}

	public event Action DrawnChanged;

	private void SetDrawn(Rect r)
	{
		if (!(r == Drawn) && (r.IsEmpty || Drawn.IsEmpty || !(Math.Abs(r.X - Drawn.X) < 1.0) || !(Math.Abs(r.Y - Drawn.Y) < 1.0) || !(Math.Abs(r.Width - Drawn.Width) < 1.0) || !(Math.Abs(r.Height - Drawn.Height) < 1.0)))
		{
			Drawn = r;
			this.DrawnChanged?.Invoke();
		}
	}

	public PerchLayer(FrameworkElement host)
	{
		_host = host;
		Instance = this;
		base.IsHitTestVisible = false;
		_t.Tick += delegate
		{
			Step();
		};
		_slow.Tick += delegate
		{
			SlowCheck();
		};
	}

	public void Refresh()
	{
		bool flag = !_hidden && (Settings.Current.PerchPet ?? "none") != "none";
		base.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		if (flag)
		{
			_t.Interval = TimeSpan.FromMilliseconds(Perf.Eco ? 66 : 33);
			_t.Start();
			_slow.Start();
			SlowCheck();
		}
		else
		{
			_t.Stop();
			_slow.Stop();
			SetDrawn(Rect.Empty);
		}
		InvalidateVisual();
	}

	public void Follow(double w, double h)
	{
		bool num = Math.Abs(w - _fw) > 0.05 || Math.Abs(h - _fh) > 0.05;
		_fw = w;
		_fh = h;
		if (num && !Paused && base.Visibility == Visibility.Visible)
		{
			InvalidateVisual();
		}
	}

	public Rect AreaFor(double w, double h)
	{
		string perchPet = (Settings.Current.PerchPet ?? "none");
		string text = Settings.Current.PerchPlace ?? "under";
		if (perchPet == "none" || text == "inside" || w < 10.0)
		{
			return Rect.Empty;
		}
		Rect r;
		try
		{
			Point point = _host.TranslatePoint(new Point(_host.ActualWidth / 2.0, 0.0), this);
			r = new Rect(point.X - w / 2.0, point.Y, w, h);
		}
		catch
		{
			return Rect.Empty;
		}
		return PlaceRect(r, (double)Math.Clamp(Settings.Current.PerchSize, 60, 160) / 100.0 * 0.8, text);
	}

	private static Rect PlaceRect(Rect r, double k, string place)
	{
		if (place == "side")
		{
			return new Rect(r.Right + 4.0, r.Bottom - 63.0 * k, 66.0 * k, 70.0 * k);
		}
		return new Rect(r.Right - Math.Min(110.0, r.Width * 0.22) - 30.0 * k - 4.0 * k, r.Bottom - 3.0 * k, 68.0 * k, 80.0 * k);
	}

	public void Trigger(CatState st, double seconds = 4.0)
	{
		_trigger = st;
		_triggerUntil = DateTime.Now.AddSeconds(seconds);
		if (st == CatState.Leaf)
		{
			_leafStart = DateTime.Now;
		}
	}

	private async void SlowCheck()
	{
		if (_checking)
		{
			return;
		}
		_checking = true;
		try
		{
			(_offline, _tired) = await Task.Run(delegate
			{
				bool item;
				try
				{
					item = !NetworkInterface.GetIsNetworkAvailable();
				}
				catch
				{
					item = false;
				}
				bool item2;
				try
				{
					PowerStatus powerStatus = SystemInformation.PowerStatus;
					item2 = PowerWatch.HasBattery && powerStatus.PowerLineStatus != System.Windows.Forms.PowerLineStatus.Online && powerStatus.BatteryLifePercent <= 0.2f;
				}
				catch
				{
					item2 = false;
				}
				return (off: item, tired: item2);
			});
		}
		finally
		{
			_checking = false;
		}
	}

	private CatState Pick()
	{
		DateTime now = DateTime.Now;
		if (now < _triggerUntil)
		{
			return _trigger;
		}
		Func<bool> hover = Hover;
		if (hover != null && hover())
		{
			if (!_wasHover)
			{
				_wasHover = true;
				_hoverSince = now;
			}
			if ((now - _hoverSince).TotalSeconds > 0.6)
			{
				return CatState.Purr;
			}
		}
		else
		{
			_wasHover = false;
		}
		if (Hub.Island?.CallNow != null)
		{
			return CatState.Call;
		}
		if (Typing.Active)
		{
			return CatState.Type;
		}
		if (_offline)
		{
			return CatState.Offline;
		}
		if ((Hub.Media != null && Hub.Media.HasMedia && Hub.Media.IsPlaying) || IslandRadio.Playing)
		{
			return CatState.Music;
		}
		Func<bool> downloading = Downloading;
		if (downloading != null && downloading())
		{
			return CatState.Loading;
		}
		if (Hub.Claude != null && Hub.Claude.Working)
		{
			return CatState.Think;
		}
		if (IdleWatcher.IdleSeconds() > 180.0 || (now.Hour >= 2 && now.Hour < 6))
		{
			return CatState.Sleep;
		}
		if (_tired)
		{
			return CatState.Tired;
		}
		if (now >= _nextLeaf)
		{
			_nextLeaf = now.AddSeconds(45 + new Random().Next(60));
			Trigger(CatState.Leaf, 4.5);
			return CatState.Leaf;
		}
		return CatState.Idle;
	}

	private void Step()
	{
		if (!Paused && base.IsVisible)
		{
			Current = Pick();
			int num = (Perf.Eco ? 66 : ((Current == CatState.Music || Current == CatState.Purr || Current == CatState.Leaf || Current == CatState.Type) ? 33 : 50));
			if ((int)_t.Interval.TotalMilliseconds != num)
			{
				_t.Interval = TimeSpan.FromMilliseconds(num);
			}
			InvalidateVisual();
		}
	}

	private Rect IslandRect()
	{
		try
		{
			Point point = _host.TranslatePoint(new Point(_host.ActualWidth / 2.0, 0.0), this);
			double num = ((_fw > 0.0) ? _fw : _host.ActualWidth);
			double height = ((_fh > 0.0) ? _fh : _host.ActualHeight);
			return new Rect(point.X - num / 2.0, point.Y, num, height);
		}
		catch
		{
			return Rect.Empty;
		}
	}

	protected override void OnRender(DrawingContext dc)
	{
		if (Paused)
		{
			return;
		}
		Settings current = Settings.Current;
		string perchPet = (Settings.Current.PerchPet ?? "none");
		if (perchPet == "none")
		{
			SetDrawn(Rect.Empty);
			return;
		}
		Rect rect = IslandRect();
		if (rect.IsEmpty || rect.Width < 10.0)
		{
			return;
		}
		double totalSeconds = (DateTime.Now - _start).TotalSeconds;
		double leaf = ((Current == CatState.Leaf) ? Math.Clamp((DateTime.Now - _leafStart).TotalSeconds / 4.5, 0.0, 1.0) : 0.0);
		double num = (double)Math.Clamp(current.PerchSize, 60, 160) / 100.0 * 0.8;
		double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
		CatArt.Look l = CatArt.For(perchPet);
		string text = current.PerchPlace ?? "under";
		if (text == "inside")
		{
			SetDrawn(Rect.Empty);
			Func<bool> collapsed = Collapsed;
			if (collapsed != null && collapsed())
			{
				Point? point = PillAnchor?.Invoke();
				if (point.HasValue)
				{
					double num2 = 0.62;
					dc.PushTransform(new TranslateTransform(point.Value.X - 30.0 * num2, point.Value.Y - 25.0 * num2));
					dc.PushTransform(new ScaleTransform(num2, num2));
					CatArt.Draw(dc, l, Current, totalSeconds, "head", MusicLevel?.Invoke() ?? 0.0, pixelsPerDip, leaf);
					dc.Pop();
					dc.Pop();
				}
			}
		}
		else if (text == "side")
		{
			SetDrawn(new Rect(rect.Right + 4.0, rect.Bottom - 63.0 * num, 66.0 * num, 70.0 * num));
			dc.PushTransform(new TranslateTransform(rect.Right + 4.0, rect.Bottom - 63.0 * num));
			dc.PushTransform(new ScaleTransform(num, num));
			CatArt.Draw(dc, l, Current, totalSeconds, "sit", MusicLevel?.Invoke() ?? 0.0, pixelsPerDip, leaf);
			dc.Pop();
			dc.Pop();
		}
		else
		{
			double bottom = rect.Bottom;
			double num3 = rect.Right - Math.Min(110.0, rect.Width * 0.22) - 30.0 * num;
			SetDrawn(new Rect(num3 - 4.0 * num, bottom - 3.0 * num, 68.0 * num, 80.0 * num));
			dc.PushTransform(new TranslateTransform(num3, bottom - 3.0 * num));
			dc.PushTransform(new ScaleTransform(num, num));
			CatArt.Draw(dc, l, Current, totalSeconds, "hang", MusicLevel?.Invoke() ?? 0.0, pixelsPerDip, leaf);
			dc.Pop();
			dc.Pop();
		}
	}
}
