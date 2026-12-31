using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace VisualWinda;

public sealed class ShotEditorWindow : Window
{
	private readonly Bitmap _shot;

	private readonly System.Drawing.Rectangle _vs;

	private readonly Grid _root = new Grid();

	private readonly Grid _stage = new Grid();

	private readonly Canvas _marks = new Canvas();

	private readonly Canvas _ui = new Canvas();

	private readonly System.Windows.Shapes.Path _dim;

	private readonly System.Windows.Shapes.Rectangle _frame;

	private readonly Border _sizeTip;

	private readonly Border _hint;

	private readonly Border _bar;

	private readonly StackPanel _tools = new StackPanel
	{
		Orientation = System.Windows.Controls.Orientation.Horizontal
	};

	private readonly BitmapSource _src;

	private BitmapSource _pixelated;

	private readonly List<UIElement> _undo = new List<UIElement>();

	private readonly Dictionary<string, System.Windows.Controls.Button> _toolBtns = new Dictionary<string, System.Windows.Controls.Button>();

	private readonly List<Border> _colorDots = new List<Border>();

	private readonly List<Border> _sizeDots = new List<Border>();

	private Rect _sel;

	private bool _hasSel;

	private string _tool = "";

	private System.Windows.Media.Color _color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#FF3B30");

	private double _thick = 4.0;

	private int _number = 1;

	private System.Windows.Point? _down;

	private Rect _selAtDown;

	private bool _moving;

	private bool _selecting;

	private UIElement _current;

	private Polyline _poly;

	private System.Windows.Controls.TextBox _text;

	private static readonly string[] Palette = new string[8] { "#FF3B30", "#FF9F0A", "#FFD60A", "#30D158", "#0A84FF", "#BF5AF2", "#FFFFFF", "#1C1C1E" };

	private double Kx => (double)_shot.Width / Math.Max(1.0, _root.ActualWidth);

	[DllImport("gdi32.dll")]
	private static extern bool DeleteObject(IntPtr h);

	public ShotEditorWindow(Bitmap shot = null, Rect? preset = null)
	{
		ShotEditorWindow shotEditorWindow = this;
		_vs = ((shot != null) ? SystemInformation.VirtualScreen : CaptureArea.Bounds(Settings.Current.ShotScreen));
		if (shot != null)
		{
			_shot = shot;
		}
		else
		{
			_shot = new Bitmap(_vs.Width, _vs.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
			using Graphics graphics = Graphics.FromImage(_shot);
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
		base.Title = "Скриншот";
		IntPtr hbitmap = _shot.GetHbitmap();
		_src = Imaging.CreateBitmapSourceFromHBitmap(hbitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
		_src.Freeze();
		DeleteObject(hbitmap);
		System.Windows.Controls.Image image = new System.Windows.Controls.Image
		{
			Source = _src,
			Stretch = Stretch.Fill
		};
		RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
		_stage.Children.Add(image);
		_stage.Children.Add(_marks);
		_root.Children.Add(_stage);
		_dim = new System.Windows.Shapes.Path
		{
			Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(130, 0, 0, 0)),
			IsHitTestVisible = false
		};
		_root.Children.Add(_dim);
		_frame = new System.Windows.Shapes.Rectangle
		{
			Stroke = System.Windows.Media.Brushes.White,
			StrokeThickness = 1.2,
			StrokeDashArray = new DoubleCollection { 4.0, 3.0 },
			Visibility = Visibility.Collapsed,
			IsHitTestVisible = false
		};
		_sizeTip = new Border
		{
			Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(225, 20, 20, 22)),
			CornerRadius = new CornerRadius(6.0),
			Padding = new Thickness(7.0, 3.0, 7.0, 3.0),
			Visibility = Visibility.Collapsed,
			IsHitTestVisible = false,
			Child = new TextBlock
			{
				Foreground = System.Windows.Media.Brushes.White,
				FontSize = 11.0
			}
		};
		_ui.Children.Add(_frame);
		_ui.Children.Add(_sizeTip);
		_root.Children.Add(_ui);
		_hint = new Border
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
				Text = "Выделите область  ·  потом можно рисовать  ·  Enter — готово  ·  Esc — отмена",
				Foreground = System.Windows.Media.Brushes.White,
				FontSize = 13.0,
				FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI")
			}
		};
		_root.Children.Add(_hint);
		_bar = BuildBar();
		_bar.Visibility = Visibility.Collapsed;
		_ui.Children.Add(_bar);
		base.Content = _root;
		base.SourceInitialized += delegate
		{
			Place();
		};
		base.Loaded += delegate
		{
			Place();
			shotEditorWindow.UpdateLayout();
			shotEditorWindow.Activate();
			shotEditorWindow.Focus();
			if (preset.HasValue)
			{
				Rect valueOrDefault = preset.GetValueOrDefault();
				shotEditorWindow._sel = valueOrDefault;
				shotEditorWindow._hasSel = true;
				shotEditorWindow.ShowBar();
			}
			shotEditorWindow.UpdateSel();
		};
		base.PreviewKeyDown += OnKey;
		base.MouseLeftButtonDown += OnDown;
		base.MouseMove += OnMove;
		base.MouseLeftButtonUp += OnUp;
		base.MouseRightButtonUp += delegate
		{
			if (shotEditorWindow._text == null)
			{
				shotEditorWindow.Cancel();
			}
		};
		base.Closed += delegate
		{
			shotEditorWindow._shot.Dispose();
		};
		void Place()
		{
			Native.SetWindowPos(new WindowInteropHelper(shotEditorWindow).Handle, Native.HWND_TOPMOST, shotEditorWindow._vs.Left, shotEditorWindow._vs.Top, shotEditorWindow._vs.Width, shotEditorWindow._vs.Height, 0u);
		}
	}

	private Border BuildBar()
	{
		SolidColorBrush background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(242, 24, 24, 27));
		StackPanel wrap = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal
		};
		Tool("pen", "\ue70f", "Карандаш");
		Tool("marker", "\ue7e6", "Маркер");
		Tool("line", "╱", "Линия", symbol: true);
		Tool("arrow", "↗", "Стрелка", symbol: true);
		Tool("rect", "▢", "Рамка", symbol: true);
		Tool("text", "T", "Текст", symbol: true);
		Tool("num", "①", "Номер шага", symbol: true);
		Tool("blur", "▦", "Размытие", symbol: true);
		wrap.Children.Add(_tools);
		wrap.Children.Add(Sep());
		string[] palette = Palette;
		for (int i = 0; i < palette.Length; i++)
		{
			System.Windows.Media.Color color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(palette[i]);
			Border border = new Border
			{
				Width = 16.0,
				Height = 16.0,
				CornerRadius = new CornerRadius(8.0),
				Background = new SolidColorBrush(color),
				Margin = new Thickness(3.0, 0.0, 3.0, 0.0),
				Cursor = System.Windows.Input.Cursors.Hand,
				BorderThickness = new Thickness(2.0),
				Tag = color,
				ToolTip = "Цвет"
			};
			border.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
			{
				_color = (System.Windows.Media.Color)((Border)s).Tag;
				UpdateBar();
				e.Handled = true;
			};
			border.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
			{
				e.Handled = true;
			};
			_colorDots.Add(border);
			wrap.Children.Add(border);
		}
		wrap.Children.Add(Sep());
		double[] array = new double[3] { 2.0, 4.0, 7.0 };
		foreach (double num in array)
		{
			Border border2 = new Border
			{
				Width = 22.0,
				Height = 26.0,
				Background = System.Windows.Media.Brushes.Transparent,
				Cursor = System.Windows.Input.Cursors.Hand,
				Tag = num,
				ToolTip = "Толщина"
			};
			Border child = new Border
			{
				Width = 3.0 + num * 1.3,
				Height = 3.0 + num * 1.3,
				CornerRadius = new CornerRadius(10.0),
				Background = System.Windows.Media.Brushes.White,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
			border2.Child = child;
			border2.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
			{
				_thick = (double)((Border)s).Tag;
				UpdateBar();
				e.Handled = true;
			};
			border2.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
			{
				e.Handled = true;
			};
			_sizeDots.Add(border2);
			wrap.Children.Add(border2);
		}
		wrap.Children.Add(Sep());
		Act("\ue7a7", "Отменить (Ctrl+Z)", Undo);
		Act("Aa", "Распознать текст", RecognizeText, accent: false, symbol: true);
		Act("\ue8c8", "Копировать (Ctrl+C)", delegate
		{
			Finish(save: false);
		});
		Act("\ue74e", "Сохранить как… (Ctrl+S)", SaveAs);
		Act("\ue711", "Закрыть (Esc)", Cancel);
		Act("\ue73e", "Готово: в буфер и в папку (Enter)", delegate
		{
			Finish(save: true);
		}, accent: true);
		Border border3 = new Border();
		border3.Background = background;
		border3.CornerRadius = new CornerRadius(14.0);
		border3.Padding = new Thickness(6.0, 4.0, 6.0, 4.0);
		border3.Child = wrap;
		border3.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, byte.MaxValue, byte.MaxValue, byte.MaxValue));
		border3.BorderThickness = new Thickness(1.0);
		border3.Effect = new DropShadowEffect
		{
			BlurRadius = 18.0,
			ShadowDepth = 3.0,
			Opacity = 0.45,
			Direction = 270.0
		};
		border3.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
		{
			e.Handled = true;
		};
		border3.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
		{
			e.Handled = true;
		};
		border3.Cursor = System.Windows.Input.Cursors.Arrow;
		UpdateBar(wrap);
		return border3;
		void Act(string glyph, string tip, Action a, bool accent = false, bool symbol = false)
		{
			System.Windows.Controls.Button button = IconBtn(glyph, tip, symbol);
			if (accent)
			{
				button.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(10, 132, byte.MaxValue));
			}
			button.Click += delegate
			{
				a();
			};
			wrap.Children.Add(button);
		}
		void Tool(string id, string glyph, string tip, bool symbol = false)
		{
			System.Windows.Controls.Button button2 = IconBtn(glyph, tip, symbol);
			button2.Click += delegate
			{
				SetTool((_tool == id) ? "" : id);
			};
			_toolBtns[id] = button2;
			_tools.Children.Add(button2);
		}
	}

	private static UIElement Sep()
	{
		return new Border
		{
			Width = 1.0,
			Height = 20.0,
			Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(50, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
			Margin = new Thickness(6.0, 0.0, 6.0, 0.0)
		};
	}

	private static System.Windows.Controls.Button IconBtn(string glyph, string tip, bool symbol)
	{
		TextBlock content = new TextBlock
		{
			Text = glyph,
			Foreground = System.Windows.Media.Brushes.White,
			FontSize = (symbol ? 15 : 14),
			HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			FontFamily = (symbol ? new System.Windows.Media.FontFamily("Segoe UI Symbol, Segoe UI") : new System.Windows.Media.FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets")),
			FontWeight = ((symbol && glyph.Length <= 2) ? FontWeights.SemiBold : FontWeights.Normal)
		};
		System.Windows.Controls.Button b = new System.Windows.Controls.Button
		{
			Content = content,
			Width = 32.0,
			Height = 30.0,
			ToolTip = tip,
			Cursor = System.Windows.Input.Cursors.Hand,
			Margin = new Thickness(1.0, 0.0, 1.0, 0.0),
			Background = System.Windows.Media.Brushes.Transparent,
			BorderThickness = new Thickness(0.0),
			Focusable = false
		};
		ControlTemplate controlTemplate = new ControlTemplate(typeof(System.Windows.Controls.Button));
		FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(Border));
		frameworkElementFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(8.0));
		frameworkElementFactory.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background")
		{
			RelativeSource = RelativeSource.TemplatedParent
		});
		FrameworkElementFactory frameworkElementFactory2 = new FrameworkElementFactory(typeof(ContentPresenter));
		frameworkElementFactory2.SetValue(FrameworkElement.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
		frameworkElementFactory2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
		frameworkElementFactory.AppendChild(frameworkElementFactory2);
		controlTemplate.VisualTree = frameworkElementFactory;
		b.Template = controlTemplate;
		b.MouseEnter += delegate
		{
			if (b.Tag as string != "on" && b.Tag as string != "accent")
			{
				b.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			}
		};
		b.MouseLeave += delegate
		{
			if (b.Tag as string != "on" && b.Tag as string != "accent")
			{
				b.Background = System.Windows.Media.Brushes.Transparent;
			}
		};
		b.Loaded += delegate
		{
			if (b.Background is SolidColorBrush brush && brush.Color.B == byte.MaxValue && brush.Color.G == 132)
			{
				b.Tag = "accent";
			}
		};
		return b;
	}

	private void UpdateBar(System.Windows.Controls.Panel _ = null)
	{
		foreach (KeyValuePair<string, System.Windows.Controls.Button> toolBtn in _toolBtns)
		{
			toolBtn.Deconstruct(out var key, out var value);
			string text = key;
			System.Windows.Controls.Button button = value;
			bool flag = text == _tool;
			button.Tag = (flag ? "on" : null);
			button.Background = (flag ? new SolidColorBrush(System.Windows.Media.Color.FromArgb(70, byte.MaxValue, byte.MaxValue, byte.MaxValue)) : System.Windows.Media.Brushes.Transparent);
		}
		foreach (Border colorDot in _colorDots)
		{
			colorDot.BorderBrush = (((System.Windows.Media.Color)colorDot.Tag == _color) ? System.Windows.Media.Brushes.White : new SolidColorBrush(System.Windows.Media.Color.FromArgb(60, byte.MaxValue, byte.MaxValue, byte.MaxValue)));
		}
		foreach (Border sizeDot in _sizeDots)
		{
			((Border)sizeDot.Child).Background = (((double)sizeDot.Tag == _thick) ? new SolidColorBrush((_color == Colors.White || _color.R + _color.G + _color.B < 90) ? System.Windows.Media.Color.FromRgb(10, 132, byte.MaxValue) : _color) : new SolidColorBrush(System.Windows.Media.Color.FromArgb(150, byte.MaxValue, byte.MaxValue, byte.MaxValue)));
		}
	}

	private void SetTool(string id)
	{
		CommitText();
		_tool = id;
		UpdateBar();
		base.Cursor = ((id == "") ? System.Windows.Input.Cursors.Cross : ((id == "text") ? System.Windows.Input.Cursors.IBeam : System.Windows.Input.Cursors.Pen));
	}

	private void UpdateSel()
	{
		RectangleGeometry rectangleGeometry = new RectangleGeometry(new Rect(0.0, 0.0, Math.Max(1.0, _root.ActualWidth), Math.Max(1.0, _root.ActualHeight)));
		if (_sel.Width > 0.0 && _sel.Height > 0.0)
		{
			_dim.Data = new CombinedGeometry(GeometryCombineMode.Exclude, rectangleGeometry, new RectangleGeometry(_sel));
			System.Windows.Shapes.Rectangle frame = _frame;
			Visibility visibility2 = (_sizeTip.Visibility = Visibility.Visible);
			frame.Visibility = visibility2;
			Canvas.SetLeft(_frame, _sel.X - 0.5);
			Canvas.SetTop(_frame, _sel.Y - 0.5);
			_frame.Width = _sel.Width + 1.0;
			_frame.Height = _sel.Height + 1.0;
			double kx = Kx;
			((TextBlock)_sizeTip.Child).Text = $"{(int)(_sel.Width * kx)} × {(int)(_sel.Height * kx)}";
			Canvas.SetLeft(_sizeTip, _sel.X);
			Canvas.SetTop(_sizeTip, (_sel.Y > 28.0) ? (_sel.Y - 26.0) : (_sel.Y + 4.0));
			_marks.Clip = new RectangleGeometry(_sel);
			_hint.Visibility = Visibility.Collapsed;
		}
		else
		{
			_dim.Data = rectangleGeometry;
			System.Windows.Shapes.Rectangle frame2 = _frame;
			Visibility visibility2 = (_sizeTip.Visibility = Visibility.Collapsed);
			frame2.Visibility = visibility2;
		}
		if (_bar.Visibility == Visibility.Visible)
		{
			PlaceBar();
		}
	}

	private void ShowBar()
	{
		_bar.Visibility = Visibility.Visible;
		_bar.UpdateLayout();
		PlaceBar();
	}

	private void PlaceBar()
	{
		_bar.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
		System.Windows.Size desiredSize = _bar.DesiredSize;
		double actualWidth = _root.ActualWidth;
		double actualHeight = _root.ActualHeight;
		double length = Math.Clamp(_sel.Right - desiredSize.Width, 8.0, Math.Max(8.0, actualWidth - desiredSize.Width - 8.0));
		double num = _sel.Bottom + 10.0;
		if (num + desiredSize.Height > actualHeight - 8.0)
		{
			num = _sel.Top - desiredSize.Height - 10.0;
		}
		if (num < 8.0)
		{
			num = Math.Max(8.0, _sel.Bottom - desiredSize.Height - 10.0);
		}
		Canvas.SetLeft(_bar, length);
		Canvas.SetTop(_bar, num);
	}

	private void OnDown(object sender, MouseButtonEventArgs e)
	{
		System.Windows.Point position = e.GetPosition(_root);
		if (_text != null)
		{
			CommitText();
			if (_tool == "text")
			{
				e.Handled = true;
				return;
			}
		}
		_down = position;
		if (_hasSel && _tool != "" && _sel.Contains(position))
		{
			StartShape(position);
			if (!_down.HasValue)
			{
				e.Handled = true;
				return;
			}
		}
		else if (_hasSel && _tool == "" && _sel.Contains(position))
		{
			_moving = true;
			_selAtDown = _sel;
			base.Cursor = System.Windows.Input.Cursors.SizeAll;
		}
		else
		{
			if (_hasSel && _undo.Count != 0)
			{
				_down = null;
				return;
			}
			_selecting = true;
			_sel = Rect.Empty;
			_bar.Visibility = Visibility.Collapsed;
		}
		CaptureMouse();
	}

	private void OnMove(object sender, System.Windows.Input.MouseEventArgs e)
	{
		System.Windows.Point position = e.GetPosition(_root);
		if (!_down.HasValue)
		{
			if (_hasSel && _tool == "")
			{
				base.Cursor = (_sel.Contains(position) ? System.Windows.Input.Cursors.SizeAll : ((_undo.Count == 0) ? System.Windows.Input.Cursors.Cross : System.Windows.Input.Cursors.Arrow));
			}
		}
		else if (_selecting)
		{
			_sel = new Rect(_down.Value, position);
			UpdateSel();
		}
		else if (_moving)
		{
			Vector vector = position - _down.Value;
			Rect selAtDown = _selAtDown;
			selAtDown.Offset(vector.X, vector.Y);
			selAtDown.X = Math.Clamp(selAtDown.X, 0.0, _root.ActualWidth - selAtDown.Width);
			selAtDown.Y = Math.Clamp(selAtDown.Y, 0.0, _root.ActualHeight - selAtDown.Height);
			_sel = selAtDown;
			UpdateSel();
		}
		else if (_current != null)
		{
			UpdateShape(position, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
		}
	}

	private void OnUp(object sender, MouseButtonEventArgs e)
	{
		if (!_down.HasValue)
		{
			return;
		}
		ReleaseMouseCapture();
		System.Windows.Point position = e.GetPosition(_root);
		if (_selecting)
		{
			_selecting = false;
			if (_sel.Width >= 6.0 && _sel.Height >= 6.0)
			{
				_hasSel = true;
				ShowBar();
			}
			else
			{
				_sel = Rect.Empty;
				_hasSel = false;
				UpdateSel();
			}
		}
		else if (_moving)
		{
			_moving = false;
			base.Cursor = System.Windows.Input.Cursors.SizeAll;
		}
		else if (_current != null)
		{
			bool flag;
			switch (_tool)
			{
			case "line":
			case "arrow":
			case "rect":
			case "blur":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag && (position - _down.Value).Length < 3.0)
			{
				_marks.Children.Remove(_current);
				_undo.Remove(_current);
			}
			_current = null;
			_poly = null;
		}
		_down = null;
	}

	private System.Windows.Media.Brush ColorBrush(byte a = byte.MaxValue)
	{
		return new SolidColorBrush(System.Windows.Media.Color.FromArgb(a, _color.R, _color.G, _color.B));
	}

	private void Add(UIElement el)
	{
		_marks.Children.Add(el);
		_undo.Add(el);
		_current = el;
	}

	private void StartShape(System.Windows.Point p)
	{
		string tool = _tool;
		if (tool == null)
		{
			return;
		}
		bool flag;
		switch (tool.Length)
		{
		case 3:
			switch (tool[0])
			{
			default:
				return;
			case 'p':
				break;
			case 'n':
				if (tool == "num")
				{
					double num = 22.0 + _thick * 2.0;
					Grid grid = new Grid
					{
						Width = num,
						Height = num
					};
					grid.Children.Add(new Ellipse
					{
						Fill = ColorBrush(),
						Stroke = System.Windows.Media.Brushes.White,
						StrokeThickness = 2.0
					});
					grid.Children.Add(new TextBlock
					{
						Text = _number.ToString(),
						Foreground = ((_color == Colors.White || (_color.R + _color.G > 400 && _color.B < 100)) ? System.Windows.Media.Brushes.Black : System.Windows.Media.Brushes.White),
						FontWeight = FontWeights.Bold,
						FontSize = num * 0.5,
						HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
						VerticalAlignment = VerticalAlignment.Center,
						FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
					});
					Canvas.SetLeft(grid, p.X - num / 2.0);
					Canvas.SetTop(grid, p.Y - num / 2.0);
					_number++;
					Add(grid);
					_current = null;
				}
				return;
			}
			if (!(tool == "pen"))
			{
				break;
			}
			goto IL_00fd;
		case 4:
			switch (tool[0])
			{
			case 'l':
				if (tool == "line")
				{
					Add(new Line
					{
						X1 = p.X,
						Y1 = p.Y,
						X2 = p.X,
						Y2 = p.Y,
						Stroke = ColorBrush(),
						StrokeThickness = _thick,
						StrokeStartLineCap = PenLineCap.Round,
						StrokeEndLineCap = PenLineCap.Round
					});
				}
				break;
			case 'r':
				if (tool == "rect")
				{
					System.Windows.Shapes.Rectangle rectangle = new System.Windows.Shapes.Rectangle
					{
						Stroke = ColorBrush(),
						StrokeThickness = _thick,
						RadiusX = 3.0,
						RadiusY = 3.0
					};
					Canvas.SetLeft(rectangle, p.X);
					Canvas.SetTop(rectangle, p.Y);
					Add(rectangle);
				}
				break;
			case 'b':
				if (tool == "blur")
				{
					if (_pixelated == null)
					{
						_pixelated = Pixelate(_src, 14);
					}
					System.Windows.Controls.Image image = new System.Windows.Controls.Image
					{
						Source = _pixelated,
						Stretch = Stretch.Fill,
						Width = _root.ActualWidth,
						Height = _root.ActualHeight,
						Clip = new RectangleGeometry(new Rect(p, p))
					};
					RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
					Add(image);
				}
				break;
			case 't':
				if (tool == "text")
				{
					StartText(p);
					_current = null;
					_down = null;
				}
				break;
			}
			break;
		case 6:
			if (!(tool == "marker"))
			{
				break;
			}
			goto IL_00fd;
		case 5:
			{
				if (tool == "arrow")
				{
					Add(new System.Windows.Shapes.Path
					{
						Fill = ColorBrush(),
						Data = Arrow(p, p, _thick)
					});
				}
				break;
			}
			IL_00fd:
			flag = _tool == "marker";
			_poly = new Polyline
			{
				Stroke = ColorBrush((byte)(flag ? 110 : byte.MaxValue)),
				StrokeThickness = (flag ? (_thick * 4.0 + 6.0) : _thick),
				StrokeLineJoin = PenLineJoin.Round,
				StrokeStartLineCap = (flag ? PenLineCap.Square : PenLineCap.Round),
				StrokeEndLineCap = (flag ? PenLineCap.Square : PenLineCap.Round)
			};
			_poly.Points.Add(p);
			_poly.Points.Add(p);
			Add(_poly);
			break;
		}
	}

	private void UpdateShape(System.Windows.Point p, bool shift)
	{
		System.Windows.Point value = _down.Value;
		bool flag = shift;
		if (flag)
		{
			string tool = _tool;
			bool flag2 = ((tool == "line" || tool == "arrow") ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			Vector vector = p - value;
			double num = Math.Round(Math.Atan2(vector.Y, vector.X) / (Math.PI / 4.0)) * (Math.PI / 4.0);
			p = value + new Vector(Math.Cos(num), Math.Sin(num)) * vector.Length;
		}
		UIElement current = _current;
		if (!(current is Polyline polyline))
		{
			if (!(current is Line line))
			{
				if (!(current is System.Windows.Shapes.Path path))
				{
					if (!(current is System.Windows.Shapes.Rectangle rectangle))
					{
						if (current is System.Windows.Controls.Image image)
						{
							image.Clip = new RectangleGeometry(new Rect(value, p));
						}
						return;
					}
					Rect rect = new Rect(value, p);
					if (shift)
					{
						double num2 = Math.Max(rect.Width, rect.Height);
						rect = new Rect(value, new System.Windows.Point(value.X + ((p.X < value.X) ? (0.0 - num2) : num2), value.Y + ((p.Y < value.Y) ? (0.0 - num2) : num2)));
					}
					Canvas.SetLeft(rectangle, rect.X);
					Canvas.SetTop(rectangle, rect.Y);
					rectangle.Width = rect.Width;
					rectangle.Height = rect.Height;
				}
				else
				{
					path.Data = Arrow(value, p, _thick);
				}
			}
			else
			{
				line.X2 = p.X;
				line.Y2 = p.Y;
			}
		}
		else
		{
			polyline.Points.Add(p);
		}
	}

	private static Geometry Arrow(System.Windows.Point a, System.Windows.Point b, double t)
	{
		Vector vector = b - a;
		double length = vector.Length;
		StreamGeometry streamGeometry = new StreamGeometry();
		if (length < 1.0)
		{
			streamGeometry.Freeze();
			return streamGeometry;
		}
		vector /= length;
		Vector vector2 = new Vector(0.0 - vector.Y, vector.X);
		double num = Math.Min(length * 0.6, 10.0 + t * 3.2);
		double num2 = num * 0.62;
		double num3 = Math.Max(1.2, t * 0.55);
		System.Windows.Point point = b - vector * num;
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(a + vector2 * (num3 * 0.35), isFilled: true, isClosed: true);
			streamGeometryContext.LineTo(point + vector2 * num3, isStroked: true, isSmoothJoin: true);
			streamGeometryContext.LineTo(point + vector2 * num2, isStroked: true, isSmoothJoin: true);
			streamGeometryContext.LineTo(b, isStroked: true, isSmoothJoin: true);
			streamGeometryContext.LineTo(point - vector2 * num2, isStroked: true, isSmoothJoin: true);
			streamGeometryContext.LineTo(point - vector2 * num3, isStroked: true, isSmoothJoin: true);
			streamGeometryContext.LineTo(a - vector2 * (num3 * 0.35), isStroked: true, isSmoothJoin: true);
		}
		streamGeometry.Freeze();
		return streamGeometry;
	}

	private static BitmapSource Pixelate(BitmapSource src, int block)
	{
		WriteableBitmap writeableBitmap = new WriteableBitmap(new TransformedBitmap(new TransformedBitmap(src, new ScaleTransform(1.0 / (double)block, 1.0 / (double)block)), new ScaleTransform(block, block)));
		writeableBitmap.Freeze();
		return writeableBitmap;
	}

	private void StartText(System.Windows.Point p)
	{
		_text = new System.Windows.Controls.TextBox
		{
			MinWidth = 40.0,
			Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(60, 0, 0, 0)),
			Foreground = ColorBrush(),
			CaretBrush = ColorBrush(),
			BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(140, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
			BorderThickness = new Thickness(1.0),
			Padding = new Thickness(2.0, 0.0, 2.0, 0.0),
			FontSize = 14.0 + _thick * 2.2,
			FontWeight = FontWeights.SemiBold,
			FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI"),
			AcceptsReturn = true,
			Style = null
		};
		Canvas.SetLeft(_text, p.X - 3.0);
		Canvas.SetTop(_text, p.Y - _text.FontSize * 0.75);
		_marks.Children.Add(_text);
		_text.Loaded += delegate
		{
			_text.Focus();
			Keyboard.Focus(_text);
		};
	}

	private void CommitText()
	{
		if (_text != null)
		{
			System.Windows.Controls.TextBox text = _text;
			_text = null;
			_marks.Children.Remove(text);
			if (string.IsNullOrWhiteSpace(text.Text))
			{
				Focus();
				return;
			}
			TextBlock textBlock = new TextBlock
			{
				Text = text.Text,
				Foreground = text.Foreground,
				FontSize = text.FontSize,
				FontWeight = text.FontWeight,
				FontFamily = text.FontFamily,
				Effect = new DropShadowEffect
				{
					BlurRadius = 4.0,
					ShadowDepth = 1.0,
					Opacity = 0.6,
					Color = Colors.Black
				}
			};
			Canvas.SetLeft(textBlock, Canvas.GetLeft(text) + 3.0);
			Canvas.SetTop(textBlock, Canvas.GetTop(text) + 1.0);
			_marks.Children.Add(textBlock);
			_undo.Add(textBlock);
			Focus();
		}
	}

	private void OnKey(object sender, System.Windows.Input.KeyEventArgs e)
	{
		bool flag = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
		if (_text != null)
		{
			if (e.Key == Key.Escape)
			{
				_marks.Children.Remove(_text);
				_text = null;
				Focus();
				e.Handled = true;
			}
			else if (e.Key == Key.Return && !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
			{
				CommitText();
				e.Handled = true;
			}
		}
		else if (e.Key == Key.Escape)
		{
			Cancel();
			e.Handled = true;
		}
		else if (e.Key == Key.Return && _hasSel)
		{
			Finish(save: true);
			e.Handled = true;
		}
		else if (flag && e.Key == Key.Z)
		{
			Undo();
			e.Handled = true;
		}
		else if (flag && e.Key == Key.C && _hasSel)
		{
			Finish(save: false);
			e.Handled = true;
		}
		else if (flag && e.Key == Key.S && _hasSel)
		{
			SaveAs();
			e.Handled = true;
		}
		else if (flag && e.Key == Key.A)
		{
			_sel = new Rect(0.0, 0.0, _root.ActualWidth, _root.ActualHeight);
			_hasSel = true;
			UpdateSel();
			ShowBar();
			e.Handled = true;
		}
		else if (!flag && _hasSel)
		{
			string text = e.Key switch
			{
				Key.P => "pen", 
				Key.M => "marker", 
				Key.L => "line", 
				Key.A => "arrow", 
				Key.R => "rect", 
				Key.T => "text", 
				Key.N => "num", 
				Key.B => "blur", 
				_ => null, 
			};
			if (text != null)
			{
				SetTool((_tool == text) ? "" : text);
				e.Handled = true;
			}
		}
	}

	private void Undo()
	{
		CommitText();
		if (_undo.Count != 0)
		{
			List<UIElement> undo = _undo;
			UIElement uIElement = undo[undo.Count - 1];
			_undo.RemoveAt(_undo.Count - 1);
			_marks.Children.Remove(uIElement);
			if (uIElement is Grid)
			{
				_number = Math.Max(1, _number - 1);
			}
		}
	}

	private void Cancel()
	{
		Close();
	}

	private BitmapSource Render()
	{
		CommitText();
		double kx = Kx;
		Int32Rect sourceRect = new Int32Rect((int)Math.Round(_sel.X * kx), (int)Math.Round(_sel.Y * kx), (int)Math.Round(_sel.Width * kx), (int)Math.Round(_sel.Height * kx));
		sourceRect.X = Math.Clamp(sourceRect.X, 0, _shot.Width - 1);
		sourceRect.Y = Math.Clamp(sourceRect.Y, 0, _shot.Height - 1);
		sourceRect.Width = Math.Clamp(sourceRect.Width, 1, _shot.Width - sourceRect.X);
		sourceRect.Height = Math.Clamp(sourceRect.Height, 1, _shot.Height - sourceRect.Y);
		if (_undo.Count == 0)
		{
			CroppedBitmap croppedBitmap = new CroppedBitmap(_src, sourceRect);
			croppedBitmap.Freeze();
			return croppedBitmap;
		}
		_marks.Clip = null;
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(_shot.Width, _shot.Height, 96.0 * kx, 96.0 * kx, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(_stage);
		_marks.Clip = new RectangleGeometry(_sel);
		CroppedBitmap croppedBitmap2 = new CroppedBitmap(renderTargetBitmap, sourceRect);
		croppedBitmap2.Freeze();
		return croppedBitmap2;
	}

	private static Bitmap ToGdi(BitmapSource src)
	{
		PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
		pngBitmapEncoder.Frames.Add(BitmapFrame.Create(src));
		MemoryStream memoryStream = new MemoryStream();
		pngBitmapEncoder.Save(memoryStream);
		memoryStream.Position = 0L;
		return new Bitmap(memoryStream);
	}

	private static void SavePng(BitmapSource src, string path)
	{
		PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
		pngBitmapEncoder.Frames.Add(BitmapFrame.Create(src));
		using FileStream stream = File.Create(path);
		pngBitmapEncoder.Save(stream);
	}

	private void Finish(bool save)
	{
		if (!_hasSel)
		{
			return;
		}
		BitmapSource bitmapSource;
		try
		{
			bitmapSource = Render();
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			Close();
			return;
		}
		Hide();
		string path = null;
		try
		{
			using (Bitmap image = ToGdi(bitmapSource))
			{
				Hub.Clipboard.SetImage(image);
			}
			if (save)
			{
				path = System.IO.Path.Combine(ScreenTools.ScreenshotsDir, $"Visual Winda {DateTime.Now:yyyy-MM-dd HH-mm-ss}.png");
				SavePng(bitmapSource, path);
			}
		}
		catch (Exception ex2)
		{
			Log.Write(ex2);
		}
		Close();
		ShotResult(bitmapSource, path);
	}

	private void SaveAs()
	{
		if (!_hasSel)
		{
			return;
		}
		BitmapSource bitmapSource;
		try
		{
			bitmapSource = Render();
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			return;
		}
		Hide();
		Microsoft.Win32.SaveFileDialog saveFileDialog = new Microsoft.Win32.SaveFileDialog
		{
			Filter = "PNG|*.png|JPEG|*.jpg",
			FileName = Loc.T("Скриншот") + $" {DateTime.Now:yyyy-MM-dd HH-mm-ss}",
			InitialDirectory = ScreenTools.ScreenshotsDir
		};
		if (saveFileDialog.ShowDialog().GetValueOrDefault())
		{
			try
			{
				if (saveFileDialog.FileName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
				{
					JpegBitmapEncoder jpegBitmapEncoder = new JpegBitmapEncoder
					{
						QualityLevel = 92
					};
					jpegBitmapEncoder.Frames.Add(BitmapFrame.Create(bitmapSource));
					using FileStream stream = File.Create(saveFileDialog.FileName);
					jpegBitmapEncoder.Save(stream);
				}
				else
				{
					SavePng(bitmapSource, saveFileDialog.FileName);
				}
				Close();
				ShotResult(bitmapSource, saveFileDialog.FileName);
				return;
			}
			catch (Exception ex2)
			{
				Log.Write(ex2);
			}
		}
		Show();
		Activate();
	}

	private async void RecognizeText()
	{
		if (!_hasSel || !Pro.Require("Текст с экрана"))
		{
			return;
		}
		BitmapSource src;
		try
		{
			src = Render();
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			return;
		}
		Close();
		using Bitmap bmp = ToGdi(src);
		Hub.Island.ShowActivity("", "#FF9F0A", "Распознаю текст…", null, null, 6.0);
		string text = await ScreenTools.Ocr(bmp);
		if (string.IsNullOrWhiteSpace(text))
		{
			Hub.Island.ShowActivity("", "#FF9F0A", "Текст не найден", "Попробуйте выделить крупнее", null, 3.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			return;
		}
		Hub.Clipboard.SetText(text);
		Hub.Island.OcrP.SetText(text);
		Hub.Island.Expand(Hub.Island.OcrP);
	}

	public static void ShotResult(BitmapSource img, string path)
	{
		BitmapSource bitmapSource = img;
		try
		{
			double num = Math.Min(1.0, 240.0 / (double)Math.Max(1, img.PixelWidth));
			bitmapSource = new TransformedBitmap(img, new ScaleTransform(num, num));
			bitmapSource.Freeze();
		}
		catch
		{
		}
		List<(string, Action, bool)> list = new List<(string, Action, bool)>
		{
			("Перевести", delegate
			{
				TranslateImage(img);
			}, false),
			("Изменить", delegate
			{
				EditImage(img);
			}, false)
		};
		if (path != null)
		{
			list.Add(("Папка", delegate
			{
				try
				{
					Process.Start("explorer.exe", "/select,\"" + path + "\"");
				}
				catch (Exception ex)
				{
					Log.Write(ex);
				}
			}, false));
		}
		Hub.Island.ShowActivity(null, "#BF7BFF", "Скриншот скопирован", (path != null) ? "И сохранён в Картинки › Screenshots" : "Лежит в буфере обмена", (path != null) ? ((Action)delegate
		{
			ScreenTools.Open(path);
		}) : null, 6.0, force: true, null, eyes: false, bitmapSource, round: false, claude: false, list.ToArray(), startled: false, urgent: true);
	}

	private static async void TranslateImage(BitmapSource img)
	{
		if (!Pro.Require("Перевод текста с картинки"))
		{
			return;
		}
		Hub.Island.ShowActivity("", "#0A84FF", "Перевожу текст с картинки…", null, null, 8.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
		using Bitmap bmp = ToGdi(img);
		string text = await ScreenTools.Ocr(bmp);
		if (string.IsNullOrWhiteSpace(text))
		{
			Hub.Island.ShowActivity("", "#FF9F0A", "На картинке нет текста", null, null, 3.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			return;
		}
		Hub.Island.OcrP.SetText(text);
		Hub.Island.Expand(Hub.Island.OcrP);
		Hub.Island.OcrP.ShowTranslation();
	}

	public static void EditImage(BitmapSource img)
	{
		if (!Pro.Require("Свой редактор скриншотов"))
		{
			return;
		}
		try
		{
			System.Drawing.Rectangle vs = SystemInformation.VirtualScreen;
			System.Drawing.Rectangle bounds = Screen.PrimaryScreen.Bounds;
			Bitmap bitmap = new Bitmap(vs.Width, vs.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
			using Bitmap bitmap2 = ToGdi(img);
			System.Drawing.Rectangle place;
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				graphics.CopyFromScreen(vs.Left, vs.Top, 0, 0, vs.Size);
				using (SolidBrush brush = new SolidBrush(System.Drawing.Color.FromArgb(150, 10, 10, 12)))
				{
					graphics.FillRectangle(brush, 0, 0, vs.Width, vs.Height);
				}
				double num = Math.Min(1.0, Math.Min((double)bounds.Width * 0.86 / (double)bitmap2.Width, (double)bounds.Height * 0.8 / (double)bitmap2.Height));
				int num2 = (int)((double)bitmap2.Width * num);
				int num3 = (int)((double)bitmap2.Height * num);
				place = new System.Drawing.Rectangle(bounds.Left - vs.Left + (bounds.Width - num2) / 2, bounds.Top - vs.Top + (bounds.Height - num3) / 2, num2, num3);
				graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
				graphics.DrawImage(bitmap2, place);
			}
			ShotEditorWindow win = new ShotEditorWindow(bitmap);
			win.Loaded += delegate
			{
				double num4 = win._root.ActualWidth / (double)vs.Width;
				win._sel = new Rect((double)place.X * num4, (double)place.Y * num4, (double)place.Width * num4, (double)place.Height * num4);
				win._hasSel = true;
				win.UpdateSel();
				win.ShowBar();
				win.SetTool("arrow");
			};
			win.Show();
			win.Activate();
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	public static void Start()
	{
		foreach (Window window in System.Windows.Application.Current.Windows)
		{
			if (window is ShotEditorWindow && window.IsVisible)
			{
				window.Activate();
				return;
			}
		}
		ShotEditorWindow shotEditorWindow = new ShotEditorWindow();
		shotEditorWindow.Show();
		shotEditorWindow.Activate();
	}
}
