using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace AxelIsland;

public sealed class CatView : FrameworkElement
{
	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(40L)
	};

	private readonly DateTime _start = DateTime.Now;

	public string Kind = "coal";

	public CatState State;

	public string Pose = "sit";

	public CatView()
	{
		_t.Tick += delegate
		{
			InvalidateVisual();
		};
		Loaded += delegate { _t.IsEnabled = IsVisible; };
		IsVisibleChanged += delegate { _t.IsEnabled = IsVisible && IsLoaded; };
		Unloaded += delegate { _t.Stop(); };
	}

	protected override void OnRender(DrawingContext dc)
	{
		double totalSeconds = (DateTime.Now - _start).TotalSeconds;
		double num = 60.0;
		double num2 = ((Pose == "hang") ? 72 : 66);
		double num3 = Math.Min(base.ActualWidth / (num + 20.0), base.ActualHeight / (num2 + 26.0));
		if (!(num3 <= 0.0))
		{
			dc.PushTransform(new TranslateTransform((base.ActualWidth - num * num3) / 2.0, (base.ActualHeight - num2 * num3) / 2.0 + 9.0 * num3));
			dc.PushTransform(new ScaleTransform(num3, num3));
			double leaf = ((State == CatState.Leaf) ? (totalSeconds % 4.5 / 4.5) : 0.0);
			CatArt.Draw(dc, CatArt.For(Kind), State, totalSeconds, Pose, 0.5 + Math.Sin(totalSeconds * 5.0) * 0.3, VisualTreeHelper.GetDpi(this).PixelsPerDip, leaf);
			dc.Pop();
			dc.Pop();
		}
	}
}
