using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class KeysWidget : WidgetView
{
	private sealed class Key
	{
		public int Vk;

		public Border Box;

		public bool Down;
	}

	private readonly List<Key> _keys = new List<Key>();

	private readonly DispatcherTimer _t = new DispatcherTimer(DispatcherPriority.Render)
	{
		Interval = TimeSpan.FromMilliseconds(16L)
	};

	private const double U = 62.0;

	private const double Gap = 8.0;

	[DllImport("user32.dll")]
	private static extern short GetAsyncKeyState(int vk);

	public KeysWidget()
		: base(296.0, 210.0, card: false)
	{
		Build();
		base.ToolTip = Loc.T("Показывает, какие клавиши вы нажимаете. Удобно для стримов");
		_t.Tick += delegate
		{
			Poll();
		};
	}

	private void Build()
	{
		_keys.Clear();
		Canvas c = new Canvas();
		int[] j = KeysLayout.Current;
		Add(0, 1, 0, 1);
		Add(1, 2, 0, 1);
		Add(2, 3, 0, 1);
		Add(3, 0, 1, 1);
		Add(4, 1, 1, 1);
		Add(5, 2, 1, 1);
		Add(6, 3, 1, 1);
		Add(7, 0, 2, 1);
		Add(8, 1, 2, 3);
		Child = c;
		void Add(int i, int col, int row, int span)
		{
			string text = KeysLayout.Name(j[i]);
			AddKey(c, text, j[i], col, row, span, (text.Length > 2) ? 15 : 24);
		}
	}

	private void Relayout()
	{
		base.Dispatcher.BeginInvoke(new Action(Build));
	}

	public override void FillMenu(ContextMenu menu)
	{
		MenuItem menuItem = new MenuItem
		{
			Header = Loc.T("Свои клавиши…")
		};
		menuItem.Click += delegate
		{
			KeysSetupWindow.ShowOne();
		};
		menu.Items.Add(menuItem);
	}

	private void AddKey(Canvas c, string label, int vk, int col, int row, int span, double font = 24.0)
	{
		Border border = new Border
		{
			Width = (double)span * 62.0 + (double)(span - 1) * 8.0,
			Height = 62.0,
			CornerRadius = new CornerRadius(12.0),
			BorderThickness = new Thickness(1.5),
			RenderTransformOrigin = new Point(0.5, 0.5),
			RenderTransform = new TransformGroup
			{
				Children = 
				{
					(Transform)new SkewTransform(-12.0, 0.0),
					(Transform)new ScaleTransform(1.0, 1.0)
				}
			}
		};
		border.SetResourceReference(Border.BackgroundProperty, "WidgetBrush");
		border.SetResourceReference(Border.BorderBrushProperty, "IslandBorderBrush");
		TextBlock textBlock = new TextBlock
		{
			Text = label,
			FontSize = font,
			FontWeight = FontWeights.Bold,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			FontStyle = FontStyles.Italic
		};
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		border.Child = textBlock;
		Canvas.SetLeft(border, 12.0 + (double)col * 70.0);
		Canvas.SetTop(border, 4.0 + (double)row * 70.0);
		c.Children.Add(border);
		_keys.Add(new Key
		{
			Vk = vk,
			Box = border
		});
	}

	public override void Attached()
	{
		Build();
		_t.Start();
		KeysLayout.Changed -= Relayout;
		KeysLayout.Changed += Relayout;
	}

	public override void Detached()
	{
		_t.Stop();
		KeysLayout.Changed -= Relayout;
	}

	private void Poll()
	{
		foreach (Key key in _keys)
		{
			bool flag = (GetAsyncKeyState(key.Vk) & 0x8000) != 0;
			if (flag != key.Down)
			{
				key.Down = flag;
				ScaleTransform obj = (ScaleTransform)((TransformGroup)key.Box.RenderTransform).Children[1];
				double toValue = (flag ? 0.92 : 1.0);
				obj.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(toValue, TimeSpan.FromMilliseconds(70L)));
				obj.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(toValue, TimeSpan.FromMilliseconds(70L)));
				if (flag)
				{
					Color endColor = (TryFindResource("AccentBrush") as SolidColorBrush)?.Color ?? Color.FromRgb(191, 123, byte.MaxValue);
					Color color = Color.FromArgb(byte.MaxValue, (byte)Math.Min(255, endColor.R + 70), (byte)Math.Min(255, endColor.G + 70), (byte)Math.Min(255, endColor.B + 70));
					key.Box.Background = new LinearGradientBrush(color, endColor, 60.0);
					key.Box.BorderBrush = new SolidColorBrush(color);
				}
				else
				{
					key.Box.SetResourceReference(Border.BackgroundProperty, "WidgetBrush");
					key.Box.SetResourceReference(Border.BorderBrushProperty, "IslandBorderBrush");
				}
			}
		}
	}
}
