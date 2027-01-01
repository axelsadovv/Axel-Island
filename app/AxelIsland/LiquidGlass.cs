using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace AxelIsland;

internal sealed class LiquidGlass
{
	private readonly Path _island;

	private readonly Border _mini;

	private readonly Grid _layer;

	private readonly Rectangle _top;

	private readonly Rectangle _bottom;

	private readonly Rectangle _left;

	private readonly Rectangle _right;

	private readonly Ellipse _spot;

	private readonly TranslateTransform _spotShift = new TranslateTransform();

	private readonly DropShadowEffect _shadow;

	private readonly double _shOp;

	private readonly double _shBlur;

	private readonly double _shDepth;

	private LinearGradientBrush _fill;

	private LinearGradientBrush _rim;

	private Color _c1;

	private Color _c2;

	private bool _on;

	private bool _light;

	private bool _lite;

	private bool _eco;

	private double _aMin;

	private double _aMax;

	private double _expand = -1.0;

	private double _tilt = double.NaN;

	private double _w = -1.0;

	private double _h = -1.0;

	private double _inset = -1.0;

	private double _lw = -1.0;

	private double _lh;

	private double _li;

	private double _miniShOp = -1.0;

	public LiquidGlass(Path island, Border mini, Panel contentClip)
	{
		LiquidGlass @object = this;
		_island = island;
		_mini = mini;
		_shadow = island.Effect as DropShadowEffect;
		if (_shadow != null)
		{
			_shOp = _shadow.Opacity;
			_shBlur = _shadow.BlurRadius;
			_shDepth = _shadow.ShadowDepth;
		}
		_layer = new Grid
		{
			IsHitTestVisible = false,
			Margin = new Thickness(0.0, 0.0, 0.0, 12.0),
			Visibility = Visibility.Collapsed
		};
		_top = new Rectangle
		{
			VerticalAlignment = VerticalAlignment.Top
		};
		_bottom = new Rectangle
		{
			VerticalAlignment = VerticalAlignment.Bottom,
			Margin = new Thickness(0.0, 0.0, 0.0, 4.0)
		};
		_left = new Rectangle
		{
			HorizontalAlignment = HorizontalAlignment.Left
		};
		_right = new Rectangle
		{
			HorizontalAlignment = HorizontalAlignment.Right
		};
		_spot = new Ellipse
		{
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			RenderTransform = _spotShift
		};
		Shape[] array = new Shape[5] { _left, _right, _top, _bottom, _spot };
		foreach (Shape element in array)
		{
			_layer.Children.Add(element);
		}
		contentClip.Children.Insert(0, _layer);
		Settings.Changed += Refresh;
		ThemeManager.Applied += Refresh;
		Perf.LiteChanged += delegate
		{
			island.Dispatcher.BeginInvoke(new Action(@object.Refresh));
		};
		Refresh();
	}

	public static void Publish(Brush bg, Brush border)
	{
		ResourceDictionary resources = Application.Current.Resources;
		resources["GlassBrush"] = bg ?? resources["IslandBrush"];
		resources["GlassBorderBrush"] = border ?? resources["IslandBorderBrush"];
	}

	private static Color A(double a, Color c)
	{
		return Color.FromArgb((byte)Math.Round(Math.Clamp(a, 0.0, 1.0) * 255.0), c.R, c.G, c.B);
	}

	private static Color W(double a)
	{
		return A(a, Colors.White);
	}

	private static Color K(double a)
	{
		return A(a, Colors.Black);
	}

	private static LinearGradientBrush Grad(Point a, Point b, params (Color c, double at)[] stops)
	{
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush
		{
			StartPoint = a,
			EndPoint = b
		};
		for (int i = 0; i < stops.Length; i++)
		{
			var (color, offset) = stops[i];
			linearGradientBrush.GradientStops.Add(new GradientStop(color, offset));
		}
		return linearGradientBrush;
	}

	private static LinearGradientBrush Frozen(LinearGradientBrush b)
	{
		b.Freeze();
		return b;
	}

	public void Refresh()
	{
		if (!Settings.Current.LiquidGlass)
		{
			if (_on)
			{
				Off();
			}
			Publish(null, null);
			return;
		}
		object obj = Application.Current.Resources["IslandBrush"];
		Color color2;
		Color color;
		if (!(obj is GradientBrush gradientBrush))
		{
			if (!(obj is SolidColorBrush solidColorBrush))
			{
				goto IL_009f;
			}
			color2 = (color = solidColorBrush.Color);
		}
		else
		{
			if (gradientBrush.GradientStops.Count < 2)
			{
				goto IL_009f;
			}
			color2 = gradientBrush.GradientStops[0].Color;
			color = gradientBrush.GradientStops[gradientBrush.GradientStops.Count - 1].Color;
		}
		goto IL_00a7;
		IL_00a7:
		bool isLight = ThemeManager.IsLight;
		bool lite = Perf.Lite;
		bool eco = Perf.Eco;
		if (_on && color2 == _c1 && color == _c2 && isLight == _light && lite == _lite && eco == _eco)
		{
			return;
		}
		_on = true;
		_c1 = color2;
		_c2 = color;
		_light = isLight;
		_lite = lite;
		_eco = eco;
		_aMin = (isLight ? 0.58 : 0.56);
		_aMax = (isLight ? 0.84 : 0.8);
		_fill = Grad(new Point(0.5, 0.0), new Point(0.5, 1.0), (color2, 0.0), (color, 1.0));
		_expand = -1.0;
		_rim = (isLight ? Grad(new Point(0.38, 0.0), new Point(0.62, 1.0), (W(1.0), 0.0), (W(0.6), 0.22), (K(0.03), 0.55), (K(0.12), 1.0)) : Grad(new Point(0.38, 0.0), new Point(0.62, 1.0), (W(0.62), 0.0), (W(0.22), 0.18), (W(0.05), 0.55), (W(0.1), 0.85), (W(0.32), 1.0)));
		_tilt = double.NaN;
		_island.Fill = _fill;
		_island.Stroke = _rim;
		_island.StrokeThickness = 1.2;
		_mini.Background = Frozen(Grad(new Point(0.5, 0.0), new Point(0.5, 1.0), (A(_aMin, color2), 0.0), (A(_aMin + 0.04, color), 1.0)));
		_mini.BorderBrush = _rim;
		Publish(_mini.Background, Frozen(_rim.Clone()));
		if (_mini.Effect is DropShadowEffect { IsFrozen: false } dropShadowEffect)
		{
			if (_miniShOp < 0.0)
			{
				_miniShOp = dropShadowEffect.Opacity;
			}
			dropShadowEffect.Opacity = (isLight ? 0.16 : 0.3);
		}
		if (_shadow != null && !_shadow.IsFrozen)
		{
			_shadow.Opacity = (isLight ? 0.16 : 0.3);
			_shadow.BlurRadius = 30.0;
			_shadow.ShadowDepth = 6.0;
		}
		_top.Fill = Frozen(Grad(new Point(0.0, 0.0), new Point(0.0, 1.0), (W(isLight ? 0.55 : 0.15), 0.0), (W(isLight ? 0.18 : 0.04), 0.45), (W(0.0), 1.0)));
		_bottom.Fill = Frozen(Grad(new Point(0.0, 0.0), new Point(0.0, 1.0), (W(0.0), 0.0), (W(isLight ? 0.12 : 0.03), 0.6), (W(isLight ? 0.35 : 0.1), 1.0)));
		_left.Fill = Frozen(Grad(new Point(0.0, 0.0), new Point(1.0, 0.0), (W(isLight ? 0.3 : 0.07), 0.0), (W(0.0), 1.0)));
		_right.Fill = Frozen(Grad(new Point(1.0, 0.0), new Point(0.0, 0.0), (W(isLight ? 0.3 : 0.07), 0.0), (W(0.0), 1.0)));
		RadialGradientBrush radialGradientBrush = new RadialGradientBrush
		{
			GradientOrigin = new Point(0.4, 0.35)
		};
		radialGradientBrush.GradientStops.Add(new GradientStop(W(isLight ? 0.45 : 0.12), 0.0));
		radialGradientBrush.GradientStops.Add(new GradientStop(W(isLight ? 0.15 : 0.04), 0.55));
		radialGradientBrush.GradientStops.Add(new GradientStop(W(0.0), 1.0));
		radialGradientBrush.Freeze();
		_spot.Fill = radialGradientBrush;
		_layer.Visibility = (eco ? Visibility.Collapsed : Visibility.Visible);
		Rectangle left = _left;
		Rectangle right = _right;
		Visibility visibility2 = (_spot.Visibility = (lite ? Visibility.Collapsed : Visibility.Visible));
		Visibility visibility4 = (right.Visibility = visibility2);
		left.Visibility = visibility4;
		_w = (_h = (_inset = -1.0));
		if (_lw > 0.0)
		{
			Follow(_lw, _lh, _li, 0.0, 0.0);
		}
		else
		{
			Follow(Math.Max(6.0, _island.ActualWidth), Math.Max(3.0, _island.ActualHeight - 16.0), 0.0, 0.0, 0.0);
		}
		return;
		IL_009f:
		color2 = (color = Colors.Black);
		goto IL_00a7;
	}

	private void Off()
	{
		_on = false;
		_island.SetResourceReference(Shape.FillProperty, "IslandBrush");
		_island.SetResourceReference(Shape.StrokeProperty, "IslandBorderBrush");
		_island.StrokeThickness = 1.0;
		_mini.SetResourceReference(Border.BackgroundProperty, "IslandBrush");
		_mini.SetResourceReference(Border.BorderBrushProperty, "IslandBorderBrush");
		if (_mini.Effect is DropShadowEffect { IsFrozen: false } dropShadowEffect && _miniShOp >= 0.0)
		{
			dropShadowEffect.Opacity = _miniShOp;
		}
		if (_shadow != null && !_shadow.IsFrozen)
		{
			_shadow.Opacity = _shOp;
			_shadow.BlurRadius = _shBlur;
			_shadow.ShadowDepth = _shDepth;
		}
		_layer.Visibility = Visibility.Collapsed;
		_fill = (_rim = null);
	}

	public void Follow(double w, double h, double inset, double vw, double vh)
	{
		_lw = w;
		_lh = h;
		_li = inset;
		if (!_on || _fill == null)
		{
			return;
		}
		double num = Math.Max(1.0, h - inset);
		double num2 = Math.Clamp((num - 40.0) / 140.0, 0.0, 1.0);
		if (Math.Abs(num2 - _expand) > 0.01)
		{
			_expand = num2;
			double num3 = _aMin + (_aMax - _aMin) * num2;
			_fill.GradientStops[0].Color = A(num3, _c1);
			_fill.GradientStops[1].Color = A(num3 + 0.04, _c2);
		}
		double num4 = Math.Clamp(vw * 0.0001 + vh * 4E-05, -0.3, 0.3);
		if (double.IsNaN(_tilt) || Math.Abs(num4 - _tilt) > 0.004)
		{
			_tilt = num4;
			_rim.StartPoint = new Point(0.38 - num4, 0.0);
			_rim.EndPoint = new Point(0.62 + num4, 1.0);
			_spotShift.X = num4 * w * 0.35;
		}
		if (_eco || (Math.Abs(w - _w) < 0.5 && Math.Abs(h - _h) < 0.5 && inset == _inset))
		{
			return;
		}
		_w = w;
		_h = h;
		_inset = inset;
		_layer.Visibility = ((num < 14.0) ? Visibility.Collapsed : Visibility.Visible);
		if (!(num < 14.0))
		{
			_top.Margin = new Thickness(0.0, inset, 0.0, 0.0);
			_top.Height = Math.Clamp(num * 0.34, 6.0, 22.0);
			_bottom.Height = Math.Clamp(num * 0.22, 5.0, 14.0);
			Rectangle left = _left;
			double width = (_right.Width = Math.Clamp(Math.Min(w, num) * 0.22, 4.0, 12.0));
			left.Width = width;
			if (!_lite)
			{
				_spot.Width = Math.Max(20.0, w * 0.55);
				_spot.Height = Math.Clamp(num * 0.55, 14.0, 70.0);
				_spot.Margin = new Thickness(w * 0.06, inset - _spot.Height * 0.35, 0.0, 0.0);
			}
		}
	}
}
