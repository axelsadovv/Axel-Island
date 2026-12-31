using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class Equalizer : StackPanel
{
	private readonly Rectangle[] _bars = new Rectangle[4];

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(130L)
	};

	private static readonly Random Rnd = new Random();

	private bool _playing;

	public bool Playing
	{
		get
		{
			return _playing;
		}
		set
		{
			_playing = value;
			Update();
		}
	}

	public Equalizer()
	{
		base.Orientation = Orientation.Horizontal;
		base.Height = 14.0;
		for (int i = 0; i < 4; i++)
		{
			_bars[i] = new Rectangle
			{
				Width = 2.6,
				RadiusX = 1.3,
				RadiusY = 1.3,
				Height = 4.0,
				Margin = new Thickness(1.1, 0.0, 1.1, 0.0),
				VerticalAlignment = VerticalAlignment.Center
			};
			_bars[i].SetResourceReference(Shape.FillProperty, "AccentBrush");
			base.Children.Add(_bars[i]);
		}
		_t.Tick += delegate
		{
			Animate();
		};
		base.IsVisibleChanged += delegate
		{
			Update();
		};
	}

	public void SetBarBrush(Brush b)
	{
		Rectangle[] bars = _bars;
		for (int i = 0; i < bars.Length; i++)
		{
			bars[i].Fill = b;
		}
	}

	private void Update()
	{
		if (_playing && base.IsVisible)
		{
			_t.Start();
			return;
		}
		_t.Stop();
		Rectangle[] bars = _bars;
		for (int i = 0; i < bars.Length; i++)
		{
			bars[i].BeginAnimation(FrameworkElement.HeightProperty, new DoubleAnimation(3.0, TimeSpan.FromMilliseconds(200L)));
		}
	}

	private void Animate()
	{
		Rectangle[] bars = _bars;
		for (int i = 0; i < bars.Length; i++)
		{
			bars[i].BeginAnimation(FrameworkElement.HeightProperty, new DoubleAnimation(Rnd.Next(3, 14), TimeSpan.FromMilliseconds(120L)));
		}
	}
}
