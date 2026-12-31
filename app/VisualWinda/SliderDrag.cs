using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace VisualWinda;

public static class SliderDrag
{
	private static Slider _drag;

	public static void Install()
	{
		EventManager.RegisterClassHandler(typeof(Slider), UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(Down), handledEventsToo: true);
		EventManager.RegisterClassHandler(typeof(Slider), UIElement.PreviewMouseMoveEvent, new MouseEventHandler(Move), handledEventsToo: true);
		EventManager.RegisterClassHandler(typeof(Slider), UIElement.PreviewMouseLeftButtonUpEvent, new MouseButtonEventHandler(Up), handledEventsToo: true);
		EventManager.RegisterClassHandler(typeof(Slider), UIElement.LostMouseCaptureEvent, (MouseEventHandler)delegate(object s, MouseEventArgs e)
		{
			if (s == _drag)
			{
				_drag = null;
			}
		}, handledEventsToo: true);
	}

	public static void Wheel(UIElement area, Slider s)
	{
		if (area is Panel { Background: null } panel)
		{
			panel.Background = Brushes.Transparent;
		}
		area.PreviewMouseWheel += delegate(object o, MouseWheelEventArgs e)
		{
			if (s.IsEnabled && s.IsVisible)
			{
				s.Value = Math.Clamp(s.Value + (double)e.Delta / 120.0 * (s.Maximum - s.Minimum) * 0.04, s.Minimum, s.Maximum);
				e.Handled = true;
			}
		};
	}

	private static Track TrackOf(Slider s)
	{
		return s.Template?.FindName("PART_Track", s) as Track;
	}

	private static void Down(object sender, MouseButtonEventArgs e)
	{
		if (!(sender is Slider { IsMoveToPointEnabled: not false, IsEnabled: not false } slider))
		{
			return;
		}
		Track track = TrackOf(slider);
		if (track == null)
		{
			return;
		}
		DependencyObject dependencyObject = e.OriginalSource as DependencyObject;
		while (dependencyObject != null && dependencyObject != slider)
		{
			if (dependencyObject is Thumb)
			{
				return;
			}
			dependencyObject = VisualTreeHelper.GetParent(dependencyObject);
		}
		slider.Value = track.ValueFromPoint(e.GetPosition(track));
		if (slider.CaptureMouse())
		{
			_drag = slider;
		}
		e.Handled = true;
	}

	private static void Move(object sender, MouseEventArgs e)
	{
		if (sender == _drag && e.LeftButton == MouseButtonState.Pressed)
		{
			Track track = TrackOf(_drag);
			if (track != null)
			{
				_drag.Value = track.ValueFromPoint(e.GetPosition(track));
			}
		}
	}

	private static void Up(object sender, MouseButtonEventArgs e)
	{
		if (sender == _drag)
		{
			Slider drag = _drag;
			_drag = null;
			drag.ReleaseMouseCapture();
			e.Handled = true;
		}
	}
}
