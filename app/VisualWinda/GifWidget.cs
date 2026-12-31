using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace VisualWinda;

public sealed class GifWidget : WidgetView
{
	private readonly Image _img = new Image
	{
		Stretch = Stretch.Fill
	};

	private readonly Canvas _area = new Canvas();

	private readonly TextBlock _empty;

	private FrameworkElement _bar;

	private readonly DispatcherTimer _t = new DispatcherTimer();

	private readonly List<BitmapSource> _frames = new List<BitmapSource>();

	private readonly List<int> _delays = new List<int>();

	private int _i;

	private double _loadedFor;

	private string _path;

	private const string Tip = "Двойной клик — выбрать другую гифку, правый клик — настроить кадр";

	private const double MaxZoom = 5.0;

	private Point _from;

	private bool IsPreview
	{
		get
		{
			WidgetConfig config = base.Config;
			if (config == null)
			{
				return false;
			}
			return (config.Id?.StartsWith("preview-")).GetValueOrDefault();
		}
	}

	public GifWidget()
		: base(300.0, 220.0)
	{
		base.Padding = new Thickness(0.0);
		base.CornerRadius = new CornerRadius(24.0);
		Grid g = new Grid
		{
			ClipToBounds = true
		};
		g.SizeChanged += delegate(object s, SizeChangedEventArgs e)
		{
			g.Clip = new RectangleGeometry(new Rect(e.NewSize), 23.0, 23.0);
			Place();
		};
		_area.Children.Add(_img);
		g.Children.Add(_area);
		_empty = Txt("Нажмите дважды, чтобы выбрать GIF", 13.0, "FgDimBrush");
		_empty.TextWrapping = TextWrapping.Wrap;
		_empty.TextTrimming = TextTrimming.None;
		_empty.TextAlignment = TextAlignment.Center;
		_empty.Margin = new Thickness(24.0);
		g.Children.Add(_empty);
		Child = g;
		base.Cursor = Cursors.Hand;
		base.ToolTip = Loc.T("Двойной клик — выбрать другую гифку, правый клик — настроить кадр");
		base.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
		{
			if (_bar != null)
			{
				_from = e.GetPosition(this);
				CaptureMouse();
				e.Handled = true;
			}
			else if (e.ClickCount == 2)
			{
				Pick();
				e.Handled = true;
			}
		};
		base.MouseMove += delegate(object s, MouseEventArgs e)
		{
			if (_bar != null && base.IsMouseCaptured)
			{
				Point position = e.GetPosition(this);
				Shift(position.X - _from.X, position.Y - _from.Y);
				_from = position;
			}
		};
		base.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
		{
			if (_bar != null && base.IsMouseCaptured)
			{
				ReleaseMouseCapture();
				e.Handled = true;
			}
		};
		base.MouseWheel += delegate(object s, MouseWheelEventArgs e)
		{
			if (_bar != null)
			{
				Zoom((e.Delta > 0) ? 1.1 : 0.9090909090909091);
				e.Handled = true;
			}
		};
		_t.Tick += delegate
		{
			NextFrame();
		};
	}

	private bool Fill(out double w, out double h, out double whole)
	{
		w = (h = (whole = 1.0));
		double actualWidth = _area.ActualWidth;
		double actualHeight = _area.ActualHeight;
		if (actualWidth < 1.0 || actualHeight < 1.0 || !(_img.Source is BitmapSource { PixelWidth: >=1, PixelHeight: >=1 } bitmapSource))
		{
			return false;
		}
		double num = Math.Max(actualWidth / (double)bitmapSource.PixelWidth, actualHeight / (double)bitmapSource.PixelHeight);
		w = (double)bitmapSource.PixelWidth * num;
		h = (double)bitmapSource.PixelHeight * num;
		whole = Math.Min(actualWidth / w, actualHeight / h);
		return true;
	}

	private void Place()
	{
		if (base.Config != null && Fill(out var w, out var h, out var whole))
		{
			double num = Math.Clamp(base.Config.CropZoom, whole, 5.0);
			w = (_img.Width = w * num);
			h = (_img.Height = h * num);
			double num4 = _area.ActualWidth - w;
			double num5 = _area.ActualHeight - h;
			Canvas.SetLeft(_img, num4 * ((num4 > 0.0) ? 0.5 : Math.Clamp(base.Config.CropX, 0.0, 1.0)));
			Canvas.SetTop(_img, num5 * ((num5 > 0.0) ? 0.5 : Math.Clamp(base.Config.CropY, 0.0, 1.0)));
		}
	}

	private void Shift(double x, double y)
	{
		double num = _area.ActualWidth - _img.Width;
		double num2 = _area.ActualHeight - _img.Height;
		if (num < -0.5)
		{
			base.Config.CropX = Math.Clamp(base.Config.CropX + x / num, 0.0, 1.0);
		}
		if (num2 < -0.5)
		{
			base.Config.CropY = Math.Clamp(base.Config.CropY + y / num2, 0.0, 1.0);
		}
		Place();
	}

	private void Zoom(double k)
	{
		if (Fill(out var _, out var h, out var whole))
		{
			double num = Math.Clamp(base.Config.CropZoom, whole, 5.0);
			double num2 = Math.Clamp(num * k, whole, 5.0);
			if ((num < 1.0 && num2 > 1.0) || (num > 1.0 && num2 < 1.0))
			{
				num2 = 1.0;
			}
			double mid = Mid(_area.ActualWidth, _img.Width, base.Config.CropX);
			double mid2 = Mid(_area.ActualHeight, _img.Height, base.Config.CropY);
			base.Config.CropZoom = num2;
			Fill(out var w2, out var h2, out h);
			base.Config.CropX = Back(_area.ActualWidth, w2 * num2, mid);
			base.Config.CropY = Back(_area.ActualHeight, h2 * num2, mid2);
			Place();
		}
	}

	private static double Mid(double area, double size, double at)
	{
		if (!(size <= area))
		{
			return (area / 2.0 - (area - size) * at) / size;
		}
		return 0.5;
	}

	private static double Back(double area, double size, double mid)
	{
		if (!(size <= area + 0.5))
		{
			return Math.Clamp((mid * size - area / 2.0) / (size - area), 0.0, 1.0);
		}
		return 0.5;
	}

	private void StartCrop()
	{
		if (_bar == null && _frames.Count != 0)
		{
			StackPanel stackPanel = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Bottom,
				Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
			};
			stackPanel.Children.Add(B("−", "Мельче", delegate
			{
				Zoom(0.8695652173913044);
			}));
			stackPanel.Children.Add(B("+", "Крупнее", delegate
			{
				Zoom(1.15);
			}));
			stackPanel.Children.Add(B("Целиком", "Показать гифку целиком", delegate
			{
				Fill(out var _, out var h, out var whole);
				base.Config.CropZoom = whole;
				WidgetConfig config = base.Config;
				h = (base.Config.CropY = 0.5);
				config.CropX = h;
				Place();
			}));
			stackPanel.Children.Add(B("Готово", null, EndCrop));
			Border element = new Border
			{
				CornerRadius = new CornerRadius(10.0),
				Background = new SolidColorBrush(Color.FromArgb(200, 28, 28, 32)),
				Padding = new Thickness(9.0, 4.0, 9.0, 4.0),
				Margin = new Thickness(10.0, 10.0, 10.0, 0.0),
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Top,
				IsHitTestVisible = false,
				Child = new TextBlock
				{
					Text = Loc.T("Тяните картинку, размер колёсиком"),
					FontSize = 11.0,
					Foreground = Brushes.White,
					TextWrapping = TextWrapping.Wrap,
					TextAlignment = TextAlignment.Center
				}
			};
			Grid grid = new Grid();
			grid.Children.Add(element);
			grid.Children.Add(stackPanel);
			_bar = grid;
			((Grid)Child).Children.Add(grid);
			base.Cursor = Cursors.SizeAll;
			base.ToolTip = null;
			base.Tag = "nodrag";
		}
		static Button B(string text, string tip, Action click)
		{
			Button button = new Button();
			button.Style = (Style)Application.Current.FindResource("Chip");
			button.Content = Loc.T(text);
			button.FontSize = 11.0;
			button.Padding = new Thickness(8.0, 3.0, 8.0, 3.0);
			button.Margin = new Thickness(2.0, 0.0, 2.0, 0.0);
			button.ToolTip = ((tip == null) ? null : Loc.T(tip));
			button.Background = new SolidColorBrush(Color.FromArgb(215, 28, 28, 32));
			button.Foreground = Brushes.White;
			button.Click += delegate
			{
				click();
			};
			return button;
		}
	}

	private void EndCrop()
	{
		if (_bar != null)
		{
			if (base.IsMouseCaptured)
			{
				ReleaseMouseCapture();
			}
			((Grid)Child).Children.Remove(_bar);
			_bar = null;
			base.Tag = null;
			base.Cursor = Cursors.Hand;
			base.ToolTip = Loc.T("Двойной клик — выбрать другую гифку, правый клик — настроить кадр");
			Hub.Widgets?.Moved();
			if (_path != null && Need() > _loadedFor * 1.3)
			{
				Load(_path);
			}
		}
	}

	public override void FillMenu(ContextMenu menu)
	{
		MenuItem menuItem = new MenuItem
		{
			Header = Loc.T("Выбрать гифку…")
		};
		menuItem.Click += delegate
		{
			EndCrop();
			Pick();
		};
		MenuItem crop = new MenuItem
		{
			Header = Loc.T("Настроить кадр…")
		};
		crop.Click += delegate
		{
			StartCrop();
		};
		menu.Items.Add(menuItem);
		menu.Items.Add(crop);
		menu.Opened += delegate
		{
			crop.IsEnabled = _frames.Count > 0 && _bar == null;
		};
	}

	public override void Attached()
	{
		string path = LoadData("");
		if (IsPreview)
		{
			Still(path);
		}
		else
		{
			Load(path);
		}
	}

	public override void Detached()
	{
		_t.Stop();
		EndCropQuiet();
		if (IsPreview)
		{
			_frames.Clear();
			_delays.Clear();
			_img.Source = null;
		}
	}

	private void EndCropQuiet()
	{
		if (_bar != null)
		{
			((Grid)Child).Children.Remove(_bar);
			_bar = null;
			base.Tag = null;
		}
	}

	public override void Rescaled()
	{
		if (!IsPreview && _path != null && _frames.Count > 0 && Need() > _loadedFor * 1.3)
		{
			Load(_path);
		}
	}

	private double Need()
	{
		double? num = base.Config?.Scale;
		double value;
		if (num.HasValue)
		{
			double valueOrDefault = num.GetValueOrDefault();
			if (valueOrDefault > 0.0)
			{
				value = valueOrDefault;
				goto IL_004a;
			}
		}
		value = 1.0;
		goto IL_004a;
		IL_004a:
		double num2 = Math.Clamp(value, 0.6, 2.2);
		double num3 = 1.0;
		try
		{
			num3 = VisualTreeHelper.GetDpi(this).DpiScaleX;
		}
		catch
		{
		}
		return Math.Max(base.Width, base.Height) * num2 * num3 * Math.Clamp(base.Config?.CropZoom ?? 1.0, 1.0, 5.0);
	}

	private void Still(string path)
	{
		_t.Stop();
		_frames.Clear();
		_delays.Clear();
		_i = 0;
		_img.Source = null;
		_empty.Visibility = Visibility.Visible;
		if (string.IsNullOrEmpty(path) || !File.Exists(path))
		{
			return;
		}
		try
		{
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
			bitmapImage.DecodePixelWidth = 300;
			bitmapImage.UriSource = new Uri(path);
			bitmapImage.EndInit();
			bitmapImage.Freeze();
			_img.Source = bitmapImage;
			Place();
			_empty.Visibility = Visibility.Collapsed;
		}
		catch (Exception ex)
		{
			Log.Write("gif preview: " + ex.Message);
		}
	}

	public override void PreviewMode()
	{
		if (_frames.Count == 0)
		{
			_empty.Text = Loc.T("Здесь будет крутиться ваша гифка");
		}
	}

	private void Pick()
	{
		OpenFileDialog openFileDialog = new OpenFileDialog
		{
			Filter = Loc.T("GIF и картинки") + "|*.gif;*.png;*.jpg;*.jpeg;*.webp;*.bmp",
			Title = Loc.T("Выберите гифку")
		};
		if (openFileDialog.ShowDialog().GetValueOrDefault())
		{
			WidgetConfig config = base.Config;
			double cropX = (base.Config.CropY = 0.5);
			config.CropX = cropX;
			base.Config.CropZoom = 1.0;
			SaveData(openFileDialog.FileName);
			Load(openFileDialog.FileName);
		}
	}

	private void Load(string path)
	{
		_t.Stop();
		_frames.Clear();
		_delays.Clear();
		_i = 0;
		_img.Source = null;
		_empty.Visibility = Visibility.Visible;
		_path = path;
		_loadedFor = Need();
		if (string.IsNullOrEmpty(path) || !File.Exists(path))
		{
			return;
		}
		try
		{
			if (path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase))
			{
				LoadGif(path);
			}
			else
			{
				BitmapImage bitmapImage = new BitmapImage();
				bitmapImage.BeginInit();
				bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
				bitmapImage.DecodePixelWidth = (int)Math.Clamp(_loadedFor * 1.4, 200.0, 2400.0);
				bitmapImage.UriSource = new Uri(path);
				bitmapImage.EndInit();
				bitmapImage.Freeze();
				_frames.Add(bitmapImage);
				_delays.Add(1000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("gif: " + ex.Message);
		}
		if (_frames.Count != 0)
		{
			_empty.Visibility = Visibility.Collapsed;
			_img.Source = _frames[0];
			Place();
			if (_frames.Count > 1)
			{
				_t.Interval = TimeSpan.FromMilliseconds(_delays[0]);
				_t.Start();
			}
		}
	}

	private void LoadGif(string path)
	{
		using (FileStream bitmapStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
		{
			GifBitmapDecoder gifBitmapDecoder = new GifBitmapDecoder(bitmapStream, BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.IgnoreImageCache, BitmapCacheOption.None);
			if (gifBitmapDecoder.Frames.Count == 0)
			{
				return;
			}
			double num = (int)Q<ushort>(gifBitmapDecoder.Metadata, "/logscrdesc/Width", 0);
			double num2 = (int)Q<ushort>(gifBitmapDecoder.Metadata, "/logscrdesc/Height", 0);
			if (num <= 0.0 || num2 <= 0.0)
			{
				num = gifBitmapDecoder.Frames[0].PixelWidth;
				num2 = gifBitmapDecoder.Frames[0].PixelHeight;
			}
			double num3 = Math.Max(base.Width, base.Height);
			double num4 = _loadedFor * base.Width / num3;
			double num5 = _loadedFor * base.Height / num3;
			double num6 = Math.Min(1.0, Math.Max(num4 / num, num5 / num2));
			int num7 = Math.Min(gifBitmapDecoder.Frames.Count, 600);
			double num8 = Math.Sqrt(40000000.0 / (double)num7 / 4.0 / (num * num2));
			if (num8 < num6)
			{
				num6 = Math.Max(num8, Math.Min(num6, 220.0 / Math.Max(num, num2)));
			}
			int num9 = Math.Max(1, (int)Math.Ceiling((double)num7 * num * num6 * num2 * num6 * 4.0 / 40000000.0));
			int num10 = 0;
			int num11 = 0;
			int num12 = Math.Max(1, (int)(num * num6));
			int num13 = Math.Max(1, (int)(num2 * num6));
			BitmapSource bitmapSource = null;
			Rect rect = Rect.Empty;
			byte b = 0;
			foreach (BitmapFrame item in gifBitmapDecoder.Frames.Take(num7))
			{
				BitmapMetadata m2 = item.Metadata as BitmapMetadata;
				double num14 = (int)Q<ushort>(m2, "/imgdesc/Left", 0);
				double num15 = (int)Q<ushort>(m2, "/imgdesc/Top", 0);
				int num16 = Q<ushort>(m2, "/grctlext/Delay", 10) * 10;
				byte b2 = Q<byte>(m2, "/grctlext/Disposal", 0);
				Rect rect2 = new Rect(num14 * num6, num15 * num6, (double)item.PixelWidth * num6, (double)item.PixelHeight * num6);
				DrawingVisual drawingVisual = new DrawingVisual();
				using (DrawingContext drawingContext = drawingVisual.RenderOpen())
				{
					if (bitmapSource != null)
					{
						if (b == 2)
						{
							drawingContext.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(0.0, 0.0, num12, num13)), new RectangleGeometry(rect)));
						}
						drawingContext.DrawImage(bitmapSource, new Rect(0.0, 0.0, num12, num13));
						if (b == 2)
						{
							drawingContext.Pop();
						}
					}
					drawingContext.DrawImage(item, rect2);
				}
				RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(num12, num13, 96.0, 96.0, PixelFormats.Pbgra32);
				renderTargetBitmap.Render(drawingVisual);
				renderTargetBitmap.Freeze();
				num11 += ((num16 < 20) ? 100 : num16);
				if (num10++ % num9 == 0)
				{
					_frames.Add(renderTargetBitmap);
					_delays.Add(num11);
					num11 = 0;
				}
				else
				{
					List<int> delays = _delays;
					delays[delays.Count - 1] += num11;
					num11 = 0;
				}
				bitmapSource = renderTargetBitmap;
				rect = rect2;
				b = b2;
				if (num10 % 40 == 0)
				{
					GC.Collect();
					GC.WaitForPendingFinalizers();
				}
			}
		}
		static T Q<T>(BitmapMetadata m, string q, T def)
		{
			try
			{
				return (m?.GetQuery(q) is T val) ? val : def;
			}
			catch
			{
				return def;
			}
		}
	}

	private void NextFrame()
	{
		if (_frames.Count >= 2)
		{
			_i = (_i + 1) % _frames.Count;
			_img.Source = _frames[_i];
			_t.Interval = TimeSpan.FromMilliseconds(_delays[_i]);
		}
	}
}
