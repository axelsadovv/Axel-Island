using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class DesktopWidgetWindow : Window
{
	private struct WINDOWPOS
	{
		public IntPtr hwnd;

		public IntPtr hwndInsertAfter;

		public int x;

		public int y;

		public int cx;

		public int cy;

		public uint flags;
	}

	public readonly WidgetView View;

	private readonly WidgetConfig _cfg;

	private readonly WidgetManager _mgr;

	private IntPtr _hwnd;

	private bool _forGood;

	private static readonly IntPtr HWND_BOTTOM = new IntPtr(1);

	private const int GWLP_HWNDPARENT = -8;

	private const int WM_WINDOWPOSCHANGING = 70;

	private readonly ScaleTransform _scale;

	private readonly Grid _holder;

	public static readonly (string hex, string name)[] BgColors = new(string, string)[10]
	{
		("#1C1C1E", "Графит"),
		("#0A3A7A", "Синий"),
		("#4B2A8C", "Фиолетовый"),
		("#A0285E", "Розовый"),
		("#9A2A1E", "Красный"),
		("#B35A00", "Оранжевый"),
		("#F2C94C", "Жёлтый"),
		("#0E5E3A", "Зелёный"),
		("#00656F", "Бирюзовый"),
		("#F2F2F7", "Белый")
	};

	private int _lookOp = -2;

	private string _lookCol;

	private object _lookTheme;

	private Effect _baseEffect;

	private bool _effectTaken;

	public bool CardFaint
	{
		get
		{
			if (!OwnLook(_cfg.Type))
			{
				return LookOpacity < 35;
			}
			return false;
		}
	}

	private int LookOpacity
	{
		get
		{
			if (Pro.Has)
			{
				return Math.Clamp((_cfg.BgOpacity >= 0) ? _cfg.BgOpacity : Settings.Current.WidgetBgOpacity, 0, 100);
			}
			return 100;
		}
	}

	private string LookColor
	{
		get
		{
			object obj;
			if (Pro.Has)
			{
				obj = _cfg.BgColor;
				if (obj == null)
				{
					obj = Settings.Current.WidgetBgColor;
					if (obj == null)
					{
						return "";
					}
				}
			}
			else
			{
				obj = "";
			}
			return (string)obj;
		}
	}

	public bool Away { get; private set; }

	public bool ClosedForGood => _forGood;

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr FindWindow(string cls, string name);

	public DesktopWidgetWindow(WidgetConfig cfg, WidgetView view, WidgetManager mgr)
	{
		_cfg = cfg;
		View = view;
		_mgr = mgr;
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = !IslandWindow.Gpu;
		base.Background = null;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.ResizeMode = ResizeMode.NoResize;
		base.Topmost = false;
		base.SizeToContent = SizeToContent.WidthAndHeight;
		base.Title = "Visual Winda — виджет";
		base.Left = cfg.X;
		base.Top = cfg.Y;
		base.FontFamily = (System.Windows.Media.FontFamily)System.Windows.Application.Current.FindResource("UiFont");
		_scale = new ScaleTransform(Math.Clamp((cfg.Scale <= 0.0) ? 1.0 : cfg.Scale, 0.6, 2.2), Math.Clamp((cfg.Scale <= 0.0) ? 1.0 : cfg.Scale, 0.6, 2.2));
		Grid element = (_holder = new Grid
		{
			LayoutTransform = _scale,
			Children = { (UIElement)view }
		});
		FrameworkElement grip = MakeGrip();
		base.Content = new Grid
		{
			Margin = new Thickness(18.0),
			Children = 
			{
				(UIElement)element,
				(UIElement)grip
			}
		};
		ApplyLook();
		base.MouseEnter += delegate
		{
			if (!_cfg.Locked)
			{
				grip.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.9, TimeSpan.FromMilliseconds(150L)));
			}
		};
		base.MouseLeave += delegate
		{
			if (!grip.IsMouseCaptured)
			{
				grip.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(250L)));
			}
		};
		base.UseLayoutRounding = true;
		base.SourceInitialized += delegate
		{
			_hwnd = new WindowInteropHelper(this).Handle;
			if (IslandWindow.Gpu)
			{
				Perf.GpuTransparent(_hwnd);
			}
			long num = (long)Native.GetWindowLongPtr(_hwnd, -20);
			Native.SetWindowLongPtr(_hwnd, -20, new IntPtr((num | 0x80) & -262145));
			IntPtr intPtr = FindWindow("Progman", null);
			if (intPtr != IntPtr.Zero)
			{
				Native.SetWindowLongPtr(_hwnd, -8, intPtr);
			}
			HwndSource.FromHwnd(_hwnd)?.AddHook(Hook);
			Native.SetWindowPos(_hwnd, HWND_BOTTOM, 0, 0, 0, 0, 19u);
		};
		base.Loaded += delegate
		{
			Keep();
			View.Attached();
		};
		base.Closed += delegate
		{
			View.Detached();
		};
		base.PreviewMouseLeftButtonDown += OnDown;
		BuildMenu();
	}

	public static bool OwnLook(string type)
	{
		switch (type)
		{
		case "note":
		case "pet":
		case "photo":
		case "gif":
			return true;
		default:
			return false;
		}
	}

	public void ApplyLook()
	{
		if (OwnLook(_cfg.Type))
		{
			return;
		}
		int lookOpacity = LookOpacity;
		string lookColor = LookColor;
		object obj = System.Windows.Application.Current.Resources["WidgetBrush"];
		if (lookOpacity == _lookOp && lookColor == _lookCol && obj == _lookTheme)
		{
			return;
		}
		_lookOp = lookOpacity;
		_lookCol = lookColor;
		_lookTheme = obj;
		if (!_effectTaken)
		{
			_baseEffect = View.Effect;
			_effectTaken = true;
		}
		ResourceDictionary resources = _holder.Resources;
		resources.Clear();
		if (lookOpacity >= 100 && lookColor == "")
		{
			View.Effect = _baseEffect;
			return;
		}
		bool flag;
		System.Windows.Media.Color color;
		System.Windows.Media.Color color2;
		if (lookColor == "")
		{
			flag = ThemeManager.IsLight;
			if (!(obj is GradientBrush gradientBrush) || gradientBrush.GradientStops.Count < 2)
			{
				color2 = ((!(obj is SolidColorBrush solidColorBrush)) ? (color = System.Windows.Media.Color.FromArgb(236, 28, 28, 30)) : (color = solidColorBrush.Color));
			}
			else
			{
				color2 = gradientBrush.GradientStops[0].Color;
				color = gradientBrush.GradientStops[gradientBrush.GradientStops.Count - 1].Color;
			}
		}
		else
		{
			try
			{
				color2 = ThemeManager.C(lookColor);
			}
			catch
			{
				color2 = System.Windows.Media.Color.FromRgb(28, 28, 30);
			}
			flag = (0.2126 * (double)(int)color2.R + 0.7152 * (double)(int)color2.G + 0.0722 * (double)(int)color2.B) / 255.0 > 0.62;
			int num = (flag ? (-12) : 18);
			color = System.Windows.Media.Color.FromArgb(230, (byte)Math.Clamp(color2.R + num, 0, 255), (byte)Math.Clamp(color2.G + num, 0, 255), (byte)Math.Clamp(color2.B + num, 0, 255));
			color2 = System.Windows.Media.Color.FromArgb(236, color2.R, color2.G, color2.B);
		}
		double i = (double)lookOpacity / 100.0;
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush(System.Windows.Media.Color.FromArgb(Al(color2.A), color2.R, color2.G, color2.B), System.Windows.Media.Color.FromArgb(Al(color.A), color.R, color.G, color.B), 90.0);
		linearGradientBrush.Freeze();
		resources["WidgetBrush"] = linearGradientBrush;
		if (lookOpacity < 35)
		{
			resources["IslandBorderBrush"] = System.Windows.Media.Brushes.Transparent;
		}
		else if (lookColor != "")
		{
			resources["IslandBorderBrush"] = Frozen(flag ? System.Windows.Media.Color.FromArgb(30, 0, 0, 0) : System.Windows.Media.Color.FromArgb(24, byte.MaxValue, byte.MaxValue, byte.MaxValue));
		}
		System.Windows.Media.Color c = (flag ? System.Windows.Media.Color.FromRgb(28, 28, 30) : Colors.White);
		bool flag2 = lookOpacity < 60;
		resources["FgBrush"] = Frozen(c);
		resources["InvBgBrush"] = Frozen(c);
		resources["InvFgBrush"] = Frozen(flag ? Colors.White : Colors.Black);
		resources["FgDimBrush"] = Frozen(System.Windows.Media.Color.FromArgb((byte)(flag2 ? 215 : 165), c.R, c.G, c.B));
		resources["FgFaintBrush"] = Frozen(System.Windows.Media.Color.FromArgb((byte)(flag2 ? 170 : 95), c.R, c.G, c.B));
		System.Windows.Media.Color color3 = (flag ? Colors.Black : Colors.White);
		resources["CardBrush"] = Frozen(System.Windows.Media.Color.FromArgb((byte)(flag ? 13 : 17), color3.R, color3.G, color3.B));
		resources["CardHoverBrush"] = Frozen(System.Windows.Media.Color.FromArgb((byte)(flag ? 26 : 32), color3.R, color3.G, color3.B));
		resources["CardStrongBrush"] = Frozen(System.Windows.Media.Color.FromArgb((byte)(flag ? 40 : 48), color3.R, color3.G, color3.B));
		resources["DividerBrush"] = Frozen(System.Windows.Media.Color.FromArgb(22, color3.R, color3.G, color3.B));
		resources["TrackBrush"] = Frozen(System.Windows.Media.Color.FromArgb((byte)(flag ? 35 : 45), color3.R, color3.G, color3.B));
		View.Effect = ((lookOpacity < 60) ? new DropShadowEffect
		{
			BlurRadius = 6.0,
			ShadowDepth = 1.0,
			Direction = 270.0,
			Opacity = (flag ? 0.6 : 0.75),
			Color = (flag ? Colors.White : Colors.Black),
			RenderingBias = RenderingBias.Performance
		} : _baseEffect);
		byte Al(byte a)
		{
			return (byte)Math.Max(1.0, Math.Round((double)(int)a * i));
		}
	}

	private static SolidColorBrush Frozen(System.Windows.Media.Color c)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush(c);
		solidColorBrush.Freeze();
		return solidColorBrush;
	}

	private void ShowLookPanel()
	{
		Popup pop = new Popup
		{
			PlacementTarget = View,
			Placement = PlacementMode.Bottom,
			VerticalOffset = 8.0,
			StaysOpen = false,
			AllowsTransparency = true,
			PopupAnimation = PopupAnimation.Fade
		};
		StackPanel stackPanel = new StackPanel
		{
			Width = 268.0
		};
		Border border = new Border
		{
			CornerRadius = new CornerRadius(16.0),
			Padding = new Thickness(16.0, 14.0, 16.0, 12.0),
			BorderThickness = new Thickness(1.0),
			Child = stackPanel,
			Margin = new Thickness(6.0)
		};
		border.SetResourceReference(Border.BackgroundProperty, "IslandBrush");
		border.SetResourceReference(Border.BorderBrushProperty, "CardStrongBrush");
		border.Effect = new DropShadowEffect
		{
			BlurRadius = 16.0,
			ShadowDepth = 3.0,
			Direction = 270.0,
			Opacity = 0.4,
			RenderingBias = RenderingBias.Performance
		};
		stackPanel.Children.Add(T("Фон виджета", 14.0, "FgBrush", FontWeights.SemiBold));
		Grid grid = new Grid
		{
			Margin = new Thickness(0.0, 12.0, 0.0, 2.0)
		};
		grid.Children.Add(T("Прозрачность", 12.0, "FgDimBrush"));
		TextBlock val = T("", 12.0, "FgDimBrush");
		val.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
		grid.Children.Add(val);
		stackPanel.Children.Add(grid);
		Slider sl = new Slider
		{
			Minimum = 0.0,
			Maximum = 100.0,
			TickFrequency = 5.0,
			IsSnapToTickEnabled = true,
			IsMoveToPointEnabled = true,
			Value = 100 - LookOpacity
		};
		val.Text = Fmt(sl.Value);
		sl.ValueChanged += delegate
		{
			_cfg.BgOpacity = 100 - (int)sl.Value;
			val.Text = Fmt(sl.Value);
			ApplyLook();
		};
		sl.PreviewMouseUp += delegate
		{
			_mgr.Moved();
		};
		stackPanel.Children.Add(sl);
		stackPanel.Children.Add(T("Цвет", 12.0, "FgDimBrush"));
		WrapPanel dots = new WrapPanel
		{
			Margin = new Thickness(0.0, 6.0, 0.0, 4.0)
		};
		stackPanel.Children.Add(dots);
		Dots();
		TextBlock textBlock = T("На светлом цвете текст становится тёмным. Цвет влияет на текст, даже когда фон прозрачный.", 11.0, "FgFaintBrush");
		textBlock.Margin = new Thickness(0.0, 0.0, 0.0, 8.0);
		stackPanel.Children.Add(textBlock);
		WrapPanel row = new WrapPanel();
		Chip("Готово", delegate
		{
			pop.IsOpen = false;
		});
		Chip("Сделать так у всех", delegate
		{
			Settings.Current.WidgetBgOpacity = LookOpacity;
			Settings.Current.WidgetBgColor = LookColor;
			Settings.Save();
			_mgr.ResetLooks();
			pop.IsOpen = false;
		});
		if (_cfg.BgOpacity >= 0 || _cfg.BgColor != null)
		{
			Chip("Как у остальных", delegate
			{
				_cfg.BgOpacity = -1;
				_cfg.BgColor = null;
				ApplyLook();
				_mgr.Moved();
				pop.IsOpen = false;
			});
		}
		stackPanel.Children.Add(row);
		border.SetValue(TextElement.FontFamilyProperty, System.Windows.Application.Current.FindResource("UiFont"));
		pop.Child = border;
		pop.Closed += delegate
		{
			_mgr.SaveNow();
		};
		pop.IsOpen = true;
		System.Windows.Controls.Button Chip(string text, Action click)
		{
			System.Windows.Controls.Button button = new System.Windows.Controls.Button
			{
				Style = (Style)System.Windows.Application.Current.FindResource("Chip"),
				Content = Loc.T(text),
				FontSize = 11.5,
				Padding = new Thickness(10.0, 4.0, 10.0, 4.0)
			};
			button.Click += delegate
			{
				click();
			};
			row.Children.Add(button);
			return button;
		}
		void Dot(string hex, string tip, System.Windows.Media.Brush fill)
		{
			Border border2 = new Border
			{
				Width = 26.0,
				Height = 26.0,
				CornerRadius = new CornerRadius(13.0),
				Margin = new Thickness(0.0, 0.0, 7.0, 7.0),
				BorderThickness = new Thickness(2.0),
				Background = fill,
				Cursor = System.Windows.Input.Cursors.Hand,
				ToolTip = Loc.T(tip)
			};
			if (string.Equals(LookColor, hex, StringComparison.OrdinalIgnoreCase))
			{
				border2.SetResourceReference(Border.BorderBrushProperty, "FgBrush");
			}
			else
			{
				border2.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(50, 128, 128, 128));
			}
			border2.MouseLeftButtonUp += delegate
			{
				_cfg.BgColor = hex;
				ApplyLook();
				_mgr.Moved();
				Dots();
			};
			dots.Children.Add(border2);
		}
		void Dots()
		{
			dots.Children.Clear();
			string cur = LookColor;
			Dot("", "Как у темы", System.Windows.Application.Current.Resources["IslandBrush"] as System.Windows.Media.Brush);
			(string, string)[] bgColors = BgColors;
			for (int i = 0; i < bgColors.Length; i++)
			{
				var (text2, tip2) = bgColors[i];
				Dot(text2, tip2, Frozen(ThemeManager.C(text2)));
			}
		}
		static string Fmt(double v)
		{
			if (!(v <= 0.0))
			{
				if (!(v >= 100.0))
				{
					return (int)v + "%";
				}
				return Loc.T("без фона");
			}
			return Loc.T("нет");
		}
		static TextBlock T(string text, double size, string brush, FontWeight? w = null)
		{
			TextBlock textBlock2 = new TextBlock();
			textBlock2.Text = Loc.T(text);
			textBlock2.FontSize = size;
			textBlock2.FontWeight = w ?? FontWeights.Normal;
			textBlock2.TextWrapping = TextWrapping.Wrap;
			textBlock2.SetResourceReference(TextBlock.ForegroundProperty, brush);
			return textBlock2;
		}
	}

	private FrameworkElement MakeGrip()
	{
		Border g = new Border
		{
			Width = 22.0,
			Height = 22.0,
			CornerRadius = new CornerRadius(11.0),
			Opacity = 0.0,
			Tag = "nodrag",
			Cursor = System.Windows.Input.Cursors.SizeNWSE,
			HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Bottom,
			Margin = new Thickness(0.0, 0.0, -10.0, -10.0),
			Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(200, 30, 30, 34)),
			BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(120, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
			BorderThickness = new Thickness(1.0),
			Child = new TextBlock
			{
				Text = "\ue740",
				FontFamily = (System.Windows.Media.FontFamily)System.Windows.Application.Current.FindResource("IconFont"),
				FontSize = 10.0,
				Foreground = System.Windows.Media.Brushes.White,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			},
			ToolTip = "Потяните, чтобы изменить размер"
		};
		System.Windows.Point start = default(System.Windows.Point);
		double startScale = 1.0;
		double baseW = 1.0;
		g.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
		{
			if (!_cfg.Locked)
			{
				start = PointToScreen(e.GetPosition(this));
				startScale = _scale.ScaleX;
				baseW = Math.Max(60.0, View.ActualWidth);
				g.CaptureMouse();
				e.Handled = true;
			}
		};
		g.MouseMove += delegate(object s, System.Windows.Input.MouseEventArgs e)
		{
			if (g.IsMouseCaptured)
			{
				System.Windows.Point point = PointToScreen(e.GetPosition(this));
				double dpiScaleX = VisualTreeHelper.GetDpi(this).DpiScaleX;
				double num = (point.X - start.X) / dpiScaleX;
				double num2 = (point.Y - start.Y) / dpiScaleX;
				double num3 = ((Math.Abs(num) > Math.Abs(num2)) ? num : (num2 * (View.ActualWidth / Math.Max(1.0, View.ActualHeight))));
				double num4 = Math.Clamp(startScale * (baseW * startScale + num3) / (baseW * startScale), 0.6, 2.2);
				ScaleTransform scale3 = _scale;
				double scaleX2 = (_scale.ScaleY = num4);
				scale3.ScaleX = scaleX2;
			}
		};
		g.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
		{
			if (g.IsMouseCaptured)
			{
				g.ReleaseMouseCapture();
				_cfg.Scale = Math.Round(_scale.ScaleX * 20.0) / 20.0;
				ScaleTransform scale = _scale;
				double scaleX = (_scale.ScaleY = _cfg.Scale);
				scale.ScaleX = scaleX;
				_mgr.Moved();
				try
				{
					View?.Rescaled();
				}
				catch (Exception ex)
				{
					Log.Write("widget rescale: " + ex.Message);
				}
				e.Handled = true;
			}
		};
		return g;
	}

	private IntPtr Hook(IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled)
	{
		if (msg == 70)
		{
			WINDOWPOS structure = Marshal.PtrToStructure<WINDOWPOS>(l);
			if ((structure.flags & 4) == 0 && structure.hwndInsertAfter != HWND_BOTTOM)
			{
				structure.hwndInsertAfter = HWND_BOTTOM;
				Marshal.StructureToPtr(structure, l, fDeleteOld: false);
			}
		}
		return IntPtr.Zero;
	}

	private void Keep()
	{
		Away = false;
		double virtualScreenWidth = SystemParameters.VirtualScreenWidth;
		double virtualScreenHeight = SystemParameters.VirtualScreenHeight;
		if (!OnAnyScreen() || base.Left > SystemParameters.VirtualScreenLeft + virtualScreenWidth - 60.0 || base.Top > SystemParameters.VirtualScreenTop + virtualScreenHeight - 60.0 || base.Left < SystemParameters.VirtualScreenLeft - base.ActualWidth + 60.0 || base.Top < SystemParameters.VirtualScreenTop - 10.0)
		{
			Away = true;
			base.Left = SystemParameters.WorkArea.Left + 60.0;
			base.Top = SystemParameters.WorkArea.Top + 90.0;
		}
	}

	public void BackToPlace()
	{
		if (base.IsLoaded)
		{
			base.Left = _cfg.X;
			base.Top = _cfg.Y;
			Keep();
		}
	}

	public bool On(Rectangle area)
	{
		if (_hwnd != IntPtr.Zero && Native.GetWindowRect(_hwnd, out var r))
		{
			return area.Contains((r.Left + r.Right) / 2, (r.Top + r.Bottom) / 2);
		}
		return false;
	}

	private bool OnAnyScreen()
	{
		if (_hwnd == IntPtr.Zero || !Native.GetWindowRect(_hwnd, out var r))
		{
			return true;
		}
		Rectangle me = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
		return Screen.AllScreens.Any(delegate(Screen s)
		{
			Rectangle rectangle = Rectangle.Intersect(s.Bounds, me);
			return rectangle.Width >= 60 && rectangle.Height >= 40;
		});
	}

	private void OnDown(object sender, MouseButtonEventArgs e)
	{
		if (_cfg.Locked || e.ClickCount > 1)
		{
			return;
		}
		for (DependencyObject dependencyObject = e.OriginalSource as DependencyObject; dependencyObject != null; dependencyObject = ((dependencyObject is Visual || dependencyObject is Visual3D) ? VisualTreeHelper.GetParent(dependencyObject) : LogicalTreeHelper.GetParent(dependencyObject)))
		{
			if (dependencyObject is System.Windows.Controls.Primitives.ButtonBase || dependencyObject is System.Windows.Controls.TextBox || dependencyObject is Slider || dependencyObject is System.Windows.Controls.Primitives.ScrollBar || (dependencyObject is FrameworkElement frameworkElement && frameworkElement.Tag as string == "nodrag"))
			{
				return;
			}
		}
		double left = base.Left;
		double top = base.Top;
		try
		{
			DragMove();
		}
		catch
		{
		}
		if (Math.Abs(base.Left - left) < 3.0 && Math.Abs(base.Top - top) < 3.0)
		{
			base.Left = left;
			base.Top = top;
			if (Mouse.LeftButton == MouseButtonState.Released && e.OriginalSource is UIElement uIElement)
			{
				uIElement.RaiseEvent(new MouseButtonEventArgs(e.MouseDevice, e.Timestamp, MouseButton.Left)
				{
					RoutedEvent = Mouse.MouseUpEvent,
					Source = uIElement
				});
			}
		}
		else
		{
			Away = false;
			base.Left = Math.Round(base.Left / 10.0) * 10.0;
			base.Top = Math.Round(base.Top / 10.0) * 10.0;
			_cfg.X = base.Left;
			_cfg.Y = base.Top;
			_mgr.Moved();
		}
	}

	private void BuildMenu()
	{
		System.Windows.Controls.ContextMenu contextMenu = new System.Windows.Controls.ContextMenu();
		WidgetView view = View;
		PhotoWidget pw = view as PhotoWidget;
		if (pw != null)
		{
			System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
			{
				Header = "Выбрать фото…"
			};
			menuItem.Click += delegate
			{
				pw.Pick();
			};
			contextMenu.Items.Add(menuItem);
		}
		View.FillMenu(contextMenu);
		if (!OwnLook(_cfg.Type))
		{
			System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem
			{
				Header = Loc.T("Фон и прозрачность…")
			};
			menuItem2.Click += delegate
			{
				if (Pro.Require(Loc.T("Фон и прозрачность виджетов")))
				{
					base.Dispatcher.BeginInvoke(new Action(ShowLookPanel), DispatcherPriority.Background);
				}
			};
			contextMenu.Items.Add(menuItem2);
		}
		System.Windows.Controls.MenuItem menuItem3 = new System.Windows.Controls.MenuItem
		{
			Header = "Обычный размер"
		};
		menuItem3.Click += delegate
		{
			_cfg.Scale = 1.0;
			ScaleTransform scale = _scale;
			double scaleX = (_scale.ScaleY = 1.0);
			scale.ScaleX = scaleX;
			_mgr.Moved();
			try
			{
				View?.Rescaled();
			}
			catch
			{
			}
		};
		contextMenu.Items.Add(menuItem3);
		System.Windows.Controls.MenuItem lockItem = new System.Windows.Controls.MenuItem
		{
			Header = (_cfg.Locked ? "Открепить" : "Закрепить на месте")
		};
		lockItem.Click += delegate
		{
			_cfg.Locked = !_cfg.Locked;
			lockItem.Header = (_cfg.Locked ? "Открепить" : "Закрепить на месте");
			_mgr.SaveNow();
		};
		System.Windows.Controls.MenuItem menuItem4 = new System.Windows.Controls.MenuItem
		{
			Header = "Убрать с рабочего стола"
		};
		menuItem4.Click += delegate
		{
			_mgr.Remove(_cfg.Id);
			Hub.Island?.ShowActivity("\ue74d", "#8E8E93", "Виджет убран", null, null, 6.0, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[1] { (Loc.T("Вернуть"), _mgr.Undo, true) });
		};
		System.Windows.Controls.MenuItem menuItem5 = new System.Windows.Controls.MenuItem
		{
			Header = "Все виджеты…"
		};
		menuItem5.Click += delegate
		{
			Hub.Island.Expand(Hub.Island.WidgetsP);
		};
		contextMenu.Items.Add(lockItem);
		contextMenu.Items.Add(menuItem5);
		contextMenu.Items.Add(new Separator());
		contextMenu.Items.Add(menuItem4);
		base.ContextMenu = contextMenu;
	}

	public void CloseForGood()
	{
		_forGood = true;
		Close();
	}
}
