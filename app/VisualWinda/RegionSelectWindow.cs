using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace VisualWinda;

public sealed class RegionSelectWindow : Window
{
	private readonly Bitmap _shot;

	private readonly System.Drawing.Rectangle _vs;

	private readonly Action<Bitmap> _done;

	private readonly Grid _root = new Grid();

	private readonly Path _dim;

	private readonly System.Windows.Shapes.Rectangle _frame;

	private readonly Border _size;

	private System.Windows.Point? _start;

	private Rect _sel;

	[DllImport("gdi32.dll")]
	private static extern bool DeleteObject(IntPtr h);

	public RegionSelectWindow(string hint, Action<Bitmap> done)
	{
		_done = done;
		_vs = SystemInformation.VirtualScreen;
		_shot = new Bitmap(_vs.Width, _vs.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
		using (Graphics graphics = Graphics.FromImage(_shot))
		{
			graphics.CopyFromScreen(_vs.Left, _vs.Top, 0, 0, _vs.Size);
		}
		base.WindowStyle = WindowStyle.None;
		base.ResizeMode = ResizeMode.NoResize;
		base.Topmost = true;
		base.ShowInTaskbar = false;
		base.Background = System.Windows.Media.Brushes.Black;
		base.Cursor = System.Windows.Input.Cursors.Cross;
		base.Width = 100.0;
		base.Height = 100.0;
		IntPtr hbitmap = _shot.GetHbitmap();
		BitmapSource source = Imaging.CreateBitmapSourceFromHBitmap(hbitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
		DeleteObject(hbitmap);
		_root.Children.Add(new System.Windows.Controls.Image
		{
			Source = source,
			Stretch = Stretch.Fill
		});
		_dim = new Path
		{
			Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(120, 0, 0, 0)),
			IsHitTestVisible = false
		};
		_root.Children.Add(_dim);
		Canvas canvas = new Canvas
		{
			IsHitTestVisible = false
		};
		_frame = new System.Windows.Shapes.Rectangle
		{
			Stroke = System.Windows.Media.Brushes.White,
			StrokeThickness = 1.5,
			RadiusX = 4.0,
			RadiusY = 4.0,
			Visibility = Visibility.Collapsed
		};
		_size = new Border
		{
			Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(220, 20, 20, 22)),
			CornerRadius = new CornerRadius(6.0),
			Padding = new Thickness(7.0, 3.0, 7.0, 3.0),
			Visibility = Visibility.Collapsed
		};
		_size.Child = new TextBlock
		{
			Foreground = System.Windows.Media.Brushes.White,
			FontSize = 11.0
		};
		canvas.Children.Add(_frame);
		canvas.Children.Add(_size);
		_root.Children.Add(canvas);
		Border element = new Border
		{
			Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(235, 12, 12, 14)),
			CornerRadius = new CornerRadius(18.0),
			Padding = new Thickness(18.0, 9.0, 18.0, 9.0),
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Top,
			Margin = new Thickness(0.0, 60.0, 0.0, 0.0),
			IsHitTestVisible = false,
			Child = new TextBlock
			{
				Text = Loc.T(hint) + "  ·  " + Loc.T("Esc — отмена"),
				Foreground = System.Windows.Media.Brushes.White,
				FontSize = 13.0,
				FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI")
			}
		};
		_root.Children.Add(element);
		base.Content = _root;
		UpdateDim();
		base.SourceInitialized += delegate
		{
			Cover();
			HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(delegate(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
			{
				if (msg == 736)
				{
					handled = true;
					base.Dispatcher.BeginInvoke(new Action(Cover));
				}
				return IntPtr.Zero;
			});
		};
		base.Loaded += delegate
		{
			Cover();
			Activate();
			Focus();
			UpdateDim();
		};
		base.SizeChanged += delegate
		{
			UpdateDim();
		};
		base.KeyDown += delegate(object s, System.Windows.Input.KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				_shot.Dispose();
				Close();
			}
		};
		base.MouseRightButtonUp += delegate
		{
			_shot.Dispose();
			Close();
		};
		base.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
		{
			_start = e.GetPosition(_root);
			CaptureMouse();
		};
		base.MouseMove += delegate(object s, System.Windows.Input.MouseEventArgs e)
		{
			if (_start.HasValue)
			{
				System.Windows.Point position = e.GetPosition(_root);
				_sel = new Rect(_start.Value, position);
				UpdateDim();
			}
		};
		base.MouseLeftButtonUp += delegate
		{
			if (_start.HasValue)
			{
				ReleaseMouseCapture();
				_start = null;
				if (!(_sel.Width < 6.0) && !(_sel.Height < 6.0))
				{
					double num = (double)_shot.Width / _root.ActualWidth;
					double num2 = (double)_shot.Height / _root.ActualHeight;
					System.Drawing.Rectangle rect = new System.Drawing.Rectangle((int)(_sel.X * num), (int)(_sel.Y * num2), Math.Max(1, (int)(_sel.Width * num)), Math.Max(1, (int)(_sel.Height * num2)));
					rect.Intersect(new System.Drawing.Rectangle(0, 0, _shot.Width, _shot.Height));
					Bitmap obj = _shot.Clone(rect, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
					_shot.Dispose();
					Close();
					_done(obj);
				}
			}
		};
	}

	private void Cover()
	{
		Native.SetWindowPos(new WindowInteropHelper(this).Handle, Native.HWND_TOPMOST, _vs.Left, _vs.Top, _vs.Width, _vs.Height, 0u);
	}

	private void UpdateDim()
	{
		RectangleGeometry rectangleGeometry = new RectangleGeometry(new Rect(0.0, 0.0, Math.Max(1.0, _root.ActualWidth), Math.Max(1.0, _root.ActualHeight)));
		if (_sel.Width > 0.0 && _sel.Height > 0.0)
		{
			_dim.Data = new CombinedGeometry(GeometryCombineMode.Exclude, rectangleGeometry, new RectangleGeometry(_sel, 4.0, 4.0));
			System.Windows.Shapes.Rectangle frame = _frame;
			Visibility visibility2 = (_size.Visibility = Visibility.Visible);
			frame.Visibility = visibility2;
			Canvas.SetLeft(_frame, _sel.X);
			Canvas.SetTop(_frame, _sel.Y);
			_frame.Width = _sel.Width;
			_frame.Height = _sel.Height;
			double num = (double)_shot.Width / Math.Max(1.0, _root.ActualWidth);
			((TextBlock)_size.Child).Text = $"{(int)(_sel.Width * num)} × {(int)(_sel.Height * num)}";
			Canvas.SetLeft(_size, _sel.X);
			Canvas.SetTop(_size, Math.Max(0.0, _sel.Y - 26.0));
		}
		else
		{
			_dim.Data = rectangleGeometry;
			System.Windows.Shapes.Rectangle frame2 = _frame;
			Visibility visibility2 = (_size.Visibility = Visibility.Collapsed);
			frame2.Visibility = visibility2;
		}
	}
}
