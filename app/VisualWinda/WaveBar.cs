using System;
using System.Windows;
using System.Windows.Media;

namespace VisualWinda;

public sealed class WaveBar : FrameworkElement
{
	private double[] _h = Array.Empty<double>();

	private double[] _target = Array.Empty<double>();

	private static readonly Random Rnd = new Random();

	private double _level;

	public double Progress;

	public Color Tint = Color.FromRgb(48, 209, 88);

	public bool Active;

	public void Step(double rms)
	{
		int num = Math.Max(8, (int)(base.ActualWidth / 4.0));
		if (_h.Length != num)
		{
			_h = new double[num];
			_target = new double[num];
		}
		double num2 = (Active ? Math.Clamp(rms * 5.5, 0.0, 1.0) : 0.0);
		_level = ((num2 > _level) ? num2 : (_level * 0.86 + num2 * 0.14));
		for (int i = 0; i < num; i++)
		{
			if (Rnd.NextDouble() < 0.35)
			{
				_target[i] = 0.25 + Rnd.NextDouble() * 0.75;
			}
			double num3 = (Active ? (0.12 + _level * _target[i] * 0.88) : 0.08);
			_h[i] += (num3 - _h[i]) * 0.35;
		}
		InvalidateVisual();
	}

	protected override void OnRender(DrawingContext dc)
	{
		int num = _h.Length;
		if (num != 0 && !(base.ActualWidth < 10.0))
		{
			double num2 = base.ActualWidth / (double)num;
			double num3 = Math.Max(1.4, num2 * 0.5);
			double num4 = base.ActualHeight / 2.0;
			SolidColorBrush solidColorBrush = new SolidColorBrush(Color.FromArgb(150, Tint.R, Tint.G, Tint.B));
			solidColorBrush.Freeze();
			SolidColorBrush solidColorBrush2 = new SolidColorBrush(Color.FromArgb(55, Tint.R, Tint.G, Tint.B));
			solidColorBrush2.Freeze();
			for (int i = 0; i < num; i++)
			{
				double x = (double)i * num2 + (num2 - num3) / 2.0;
				double num5 = Math.Max(1.5, _h[i] * base.ActualHeight);
				dc.DrawRoundedRectangle(((double)i / (double)num <= Progress) ? solidColorBrush : solidColorBrush2, null, new Rect(x, num4 - num5 / 2.0, num3, num5), num3 / 2.0, num3 / 2.0);
			}
		}
	}
}
