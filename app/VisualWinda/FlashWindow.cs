using System;
using System.Drawing;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace VisualWinda;

public sealed class FlashWindow : Window
{
	public FlashWindow(Rectangle area)
	{
		FlashWindow flashWindow = this;
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = System.Windows.Media.Brushes.White;
		base.Topmost = true;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.IsHitTestVisible = false;
		base.Opacity = 0.55;
		base.Width = 100.0;
		base.Height = 100.0;
		base.SourceInitialized += delegate
		{
			IntPtr handle = new WindowInteropHelper(flashWindow).Handle;
			long num = (long)Native.GetWindowLongPtr(handle, -20);
			Native.SetWindowLongPtr(handle, -20, new IntPtr(num | 0x20 | 0x80));
			Native.SetWindowPos(handle, Native.HWND_TOPMOST, area.Left, area.Top, area.Width, area.Height, 16u);
		};
		base.Loaded += delegate
		{
			DoubleAnimation doubleAnimation = new DoubleAnimation(0.55, 0.0, TimeSpan.FromMilliseconds(380L));
			doubleAnimation.Completed += delegate
			{
				flashWindow.Close();
			};
			flashWindow.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
		};
	}
}
