using System;
using System.Drawing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace VisualWinda;

public sealed class ColorPickerWindow : Window
{
	private readonly Canvas _canvas = new Canvas();

	private readonly Border _tip;

	private readonly Border _swatch;

	private readonly TextBlock _hex;

	private string _current = "#000000";

	public ColorPickerWindow()
	{
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(1, 0, 0, 0));
		base.Topmost = true;
		base.ShowInTaskbar = false;
		base.ResizeMode = ResizeMode.NoResize;
		base.Cursor = System.Windows.Input.Cursors.Cross;
		base.Width = 100.0;
		base.Height = 100.0;
		_swatch = new Border
		{
			Width = 24.0,
			Height = 24.0,
			CornerRadius = new CornerRadius(7.0),
			BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(90, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
			BorderThickness = new Thickness(1.0)
		};
		_hex = new TextBlock
		{
			Foreground = System.Windows.Media.Brushes.White,
			FontSize = 13.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(9.0, 0.0, 2.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center,
			FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI")
		};
		StackPanel stackPanel = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal
		};
		stackPanel.Children.Add(_swatch);
		stackPanel.Children.Add(_hex);
		TextBlock element = new TextBlock
		{
			Text = "Клик — скопировать · Esc — выйти",
			Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(150, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
			FontSize = 11.0,
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0),
			FontFamily = _hex.FontFamily
		};
		StackPanel child = new StackPanel
		{
			Children = 
			{
				(UIElement)stackPanel,
				(UIElement)element
			}
		};
		_tip = new Border
		{
			Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(235, 18, 18, 20)),
			CornerRadius = new CornerRadius(14.0),
			Padding = new Thickness(10.0, 8.0, 12.0, 8.0),
			Child = child,
			IsHitTestVisible = false
		};
		_canvas.Children.Add(_tip);
		base.Content = _canvas;
		base.SourceInitialized += delegate
		{
			IntPtr handle = new WindowInteropHelper(this).Handle;
			Rectangle virtualScreen = SystemInformation.VirtualScreen;
			Native.SetWindowPos(handle, Native.HWND_TOPMOST, virtualScreen.Left, virtualScreen.Top, virtualScreen.Width, virtualScreen.Height, 0u);
		};
		base.Loaded += delegate
		{
			Activate();
			Focus();
			Sample();
		};
		base.MouseMove += delegate
		{
			Sample();
		};
		base.MouseLeftButtonUp += delegate
		{
			Pick();
		};
		base.MouseRightButtonUp += delegate
		{
			Close();
		};
		base.KeyDown += delegate(object s, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				Close();
			}
		};
	}

	private void Sample()
	{
		if (Native.GetCursorPos(out var p))
		{
			IntPtr dC = Native.GetDC(IntPtr.Zero);
			uint pixel = Native.GetPixel(dC, p.X, p.Y);
			Native.ReleaseDC(IntPtr.Zero, dC);
			byte b = (byte)(pixel & 0xFFu);
			byte b2 = (byte)((pixel >> 8) & 0xFFu);
			byte b3 = (byte)((pixel >> 16) & 0xFFu);
			_current = $"#{b:X2}{b2:X2}{b3:X2}";
			_swatch.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(b, b2, b3));
			_hex.Text = _current;
			System.Windows.Point position = Mouse.GetPosition(_canvas);
			Canvas.SetLeft(_tip, position.X + 18.0);
			Canvas.SetTop(_tip, position.Y + 18.0);
		}
	}

	private void Pick()
	{
		Sample();
		Close();
		Hub.Clipboard.SetText(_current);
		Hub.Island.ShowActivity("\ue790", _current, string.Format(Loc.T("Цвет {0}"), _current), Loc.T("Скопирован в буфер обмена"));
	}
}
