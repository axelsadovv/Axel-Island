using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class FolderWidget : WidgetView
{
	public sealed class Item
	{
		public string File { get; set; }

		public string From { get; set; }
	}

	public sealed class Data
	{
		public string Title { get; set; } = "Папка";


		public List<Item> Items { get; set; } = new List<Item>();

	}

	private const int Cols = 4;

	private const double Cell = 84.0;

	private const double CellH = 92.0;

	private Data _d = new Data();

	private readonly TextBox _title;

	private readonly Canvas _grid = new Canvas
	{
		ClipToBounds = false
	};

	private readonly TextBlock _hint;

	private readonly List<FrameworkElement> _cells = new List<FrameworkElement>();

	private bool _hooked;

	private static string Store => Path.Combine(Settings.Dir, "Folders");

	private string MyDir => Path.Combine(Store, base.Config?.Id ?? "x");

	public FolderWidget()
		: base(372.0, 250.0)
	{
		DockPanel dockPanel = new DockPanel();
		_title = new TextBox
		{
			FontSize = 14.0,
			FontWeight = FontWeights.SemiBold,
			Background = Brushes.Transparent,
			BorderThickness = new Thickness(0.0),
			Padding = new Thickness(2.0, 0.0, 2.0, 0.0),
			Margin = new Thickness(0.0, 0.0, 0.0, 10.0),
			Tag = "nodrag",
			ToolTip = Loc.T("Нажмите, чтобы переименовать")
		};
		_title.SetResourceReference(Control.ForegroundProperty, "FgBrush");
		_title.SetResourceReference(TextBoxBase.CaretBrushProperty, "FgBrush");
		_title.LostFocus += delegate
		{
			_d.Title = (string.IsNullOrWhiteSpace(_title.Text) ? Loc.T("Папка") : _title.Text.Trim());
			_title.Text = _d.Title;
			Save();
		};
		_title.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Return)
			{
				Keyboard.ClearFocus();
			}
		};
		DockPanel.SetDock(_title, Dock.Top);
		dockPanel.Children.Add(_title);
		Grid grid = new Grid();
		_hint = Txt(Loc.T("Перетащите сюда ярлыки с рабочего стола"), 12.5, "FgDimBrush");
		_hint.TextWrapping = TextWrapping.Wrap;
		_hint.TextTrimming = TextTrimming.None;
		_hint.TextAlignment = TextAlignment.Center;
		_hint.HorizontalAlignment = HorizontalAlignment.Center;
		grid.Children.Add(_hint);
		grid.Children.Add(_grid);
		dockPanel.Children.Add(grid);
		Child = dockPanel;
	}

	public override void Attached()
	{
		_d = LoadData(new Data());
		_d.Items.RemoveAll((Item i) => !File.Exists(i.File) && !Directory.Exists(i.File));
		_title.Text = _d.Title;
		Build();
		base.Dispatcher.BeginInvoke(new Action(HookDrop), DispatcherPriority.Loaded);
	}

	private void Save()
	{
		SaveData(_d);
	}

	public override void PreviewMode()
	{
		_title.Text = Loc.T("Папка");
	}

	[DllImport("shell32.dll")]
	private static extern void DragAcceptFiles(IntPtr h, bool accept);

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	private static extern uint DragQueryFile(IntPtr hDrop, uint i, StringBuilder s, uint n);

	[DllImport("shell32.dll")]
	private static extern void DragFinish(IntPtr hDrop);

	[DllImport("ole32.dll")]
	private static extern int RevokeDragDrop(IntPtr h);

	[DllImport("user32.dll")]
	private static extern bool ChangeWindowMessageFilterEx(IntPtr h, uint msg, uint action, IntPtr p);

	private void HookDrop()
	{
		if (_hooked)
		{
			return;
		}
		Window window = Window.GetWindow(this);
		if (window == null)
		{
			return;
		}
		HwndSource hwndSource = (HwndSource)PresentationSource.FromVisual(window);
		if (hwndSource == null)
		{
			return;
		}
		_hooked = true;
		IntPtr handle = hwndSource.Handle;
		RevokeDragDrop(handle);
		uint[] array = new uint[3] { 563u, 74u, 73u };
		foreach (uint msg2 in array)
		{
			ChangeWindowMessageFilterEx(handle, msg2, 1u, IntPtr.Zero);
		}
		DragAcceptFiles(handle, accept: true);
		hwndSource.AddHook(delegate(IntPtr hwnd, int msg, IntPtr wp, IntPtr lp, ref bool handled)
		{
			if (msg != 563)
			{
				return IntPtr.Zero;
			}
			List<string> list = new List<string>();
			uint num = DragQueryFile(wp, uint.MaxValue, null, 0u);
			for (uint num2 = 0u; num2 < num; num2++)
			{
				StringBuilder stringBuilder = new StringBuilder(1024);
				DragQueryFile(wp, num2, stringBuilder, 1024u);
				list.Add(stringBuilder.ToString());
			}
			DragFinish(wp);
			handled = true;
			Add(list);
			return IntPtr.Zero;
		});
	}

	public void DebugAdd(IEnumerable<string> files)
	{
		Add(files);
	}

	public void DebugEjectFirst()
	{
		if (_d.Items.Count > 0)
		{
			Eject(_d.Items[0]);
			Save();
			Build();
		}
	}

	private void Add(IEnumerable<string> files)
	{
		Directory.CreateDirectory(MyDir);
		foreach (string file in files)
		{
			try
			{
				if (!file.StartsWith(MyDir, StringComparison.OrdinalIgnoreCase))
				{
					string text = Path.GetExtension(file).ToLowerInvariant();
					if (text == ".lnk" || text == ".url" || text == ".appref-ms")
					{
						string text2 = Unique(Path.Combine(MyDir, Path.GetFileName(file)));
						File.Move(file, text2);
						_d.Items.Add(new Item
						{
							File = text2,
							From = file
						});
					}
					else
					{
						string text2 = Unique(Path.Combine(MyDir, Path.GetFileNameWithoutExtension(file.TrimEnd('\\')) + ".lnk"));
						MakeShortcut(text2, file);
						_d.Items.Add(new Item
						{
							File = text2,
							From = null
						});
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("folder add: " + ex.Message);
			}
		}
		Save();
		Build();
	}

	private static string Unique(string path)
	{
		if (!File.Exists(path) && !Directory.Exists(path))
		{
			return path;
		}
		string directoryName = Path.GetDirectoryName(path);
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
		string extension = Path.GetExtension(path);
		int num = 2;
		string text;
		while (true)
		{
			text = Path.Combine(directoryName, $"{fileNameWithoutExtension} ({num}){extension}");
			if (!File.Exists(text) && !Directory.Exists(text))
			{
				break;
			}
			num++;
		}
		return text;
	}

	private static void MakeShortcut(string lnk, string target)
	{
		dynamic val = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
		dynamic val2 = val.CreateShortcut(lnk);
		val2.TargetPath = target;
		try
		{
			val2.WorkingDirectory = Path.GetDirectoryName(target);
		}
		catch
		{
		}
		val2.Save();
	}

	private bool Eject(Item it)
	{
		if (!File.Exists(it.File) && !Directory.Exists(it.File))
		{
			_d.Items.Remove(it);
			return true;
		}
		string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
		string fileName = Path.GetFileName(it.From ?? it.File);
		string[] array = new string[2]
		{
			(it.From == null) ? folderPath : Path.GetDirectoryName(it.From),
			folderPath
		};
		foreach (string text in array)
		{
			try
			{
				if (!Directory.Exists(text))
				{
					continue;
				}
				File.Move(it.File, Unique(Path.Combine(text, fileName)));
				_d.Items.Remove(it);
				return true;
			}
			catch (Exception ex)
			{
				Log.Write("folder eject: " + ex.Message);
			}
		}
		return false;
	}

	public bool ReturnAll()
	{
		bool flag = true;
		foreach (Item item in _d.Items.ToList())
		{
			if (!Eject(item))
			{
				flag = false;
			}
		}
		Save();
		if (!flag)
		{
			Build();
		}
		try
		{
			if (Directory.Exists(MyDir) && !Directory.EnumerateFileSystemEntries(MyDir).Any())
			{
				Directory.Delete(MyDir);
			}
		}
		catch
		{
		}
		return flag;
	}

	public static bool ReturnAllOf(WidgetConfig cfg)
	{
		try
		{
			FolderWidget obj = new FolderWidget
			{
				Config = cfg
			};
			obj._d = obj.LoadData(new Data());
			return obj.ReturnAll();
		}
		catch (Exception ex)
		{
			Log.Write("folder return: " + ex.Message);
			return false;
		}
	}

	public static void ReturnEverything()
	{
		try
		{
			if (!Directory.Exists(Store))
			{
				return;
			}
			string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
			foreach (string item in Directory.EnumerateFiles(Store, "*", SearchOption.AllDirectories).ToList())
			{
				try
				{
					File.Move(item, Unique(Path.Combine(folderPath, Path.GetFileName(item))));
				}
				catch (Exception ex)
				{
					Log.Write("folder return: " + ex.Message);
				}
			}
		}
		catch (Exception ex2)
		{
			Log.Write("folder return: " + ex2.Message);
		}
	}

	private void Build()
	{
		_grid.Children.Clear();
		_cells.Clear();
		for (int i = 0; i < _d.Items.Count; i++)
		{
			Item it = _d.Items[i];
			FrameworkElement frameworkElement = MakeCell(it);
			_cells.Add(frameworkElement);
			_grid.Children.Add(frameworkElement);
			Place(frameworkElement, i, animate: false);
		}
		int num = Math.Max(2, (int)Math.Ceiling((double)_d.Items.Count / 4.0));
		_grid.Height = (double)num * 92.0;
		base.Height = 50.0 + (double)num * 92.0 + 16.0;
		_hint.Visibility = ((_d.Items.Count != 0) ? Visibility.Collapsed : Visibility.Visible);
	}

	private void Place(FrameworkElement cell, int index, bool animate)
	{
		double num = (double)(index % 4) * 84.0;
		double num2 = (double)(index / 4) * 92.0;
		if (!animate)
		{
			Canvas.SetLeft(cell, num);
			Canvas.SetTop(cell, num2);
		}
		else
		{
			cell.BeginAnimation(Canvas.LeftProperty, new DoubleAnimation(num, TimeSpan.FromMilliseconds(180L)));
			cell.BeginAnimation(Canvas.TopProperty, new DoubleAnimation(num2, TimeSpan.FromMilliseconds(180L)));
		}
	}

	private FrameworkElement MakeCell(Item it)
	{
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(it.File);
		StackPanel sp = new StackPanel
		{
			Width = 84.0,
			Height = 92.0,
			Background = Brushes.Transparent,
			Tag = "nodrag",
			Cursor = Cursors.Hand,
			ToolTip = fileNameWithoutExtension
		};
		ImageSource source = null;
		try
		{
			source = ShellIcons.Get(it.File) ?? IconCache.ForFile(it.File);
		}
		catch
		{
		}
		Image image = new Image
		{
			Source = source,
			Width = 46.0,
			Height = 46.0,
			Margin = new Thickness(0.0, 6.0, 0.0, 6.0),
			HorizontalAlignment = HorizontalAlignment.Center
		};
		RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
		sp.Children.Add(image);
		TextBlock textBlock = Txt(fileNameWithoutExtension, 11.5);
		textBlock.HorizontalAlignment = HorizontalAlignment.Center;
		textBlock.MaxWidth = 76.0;
		sp.Children.Add(textBlock);
		Point down = default(Point);
		bool dragging = false;
		Point grab = default(Point);
		sp.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
		{
			down = e.GetPosition(_grid);
			grab = e.GetPosition(sp);
			dragging = false;
			sp.CaptureMouse();
			e.Handled = true;
		};
		sp.MouseMove += delegate(object s, MouseEventArgs e)
		{
			if (sp.IsMouseCaptured)
			{
				Point position = e.GetPosition(_grid);
				if (dragging || !((position - down).Length < 6.0))
				{
					if (!dragging)
					{
						dragging = true;
						Panel.SetZIndex(sp, 10);
						sp.Opacity = 0.85;
						sp.BeginAnimation(Canvas.LeftProperty, null);
						sp.BeginAnimation(Canvas.TopProperty, null);
					}
					Canvas.SetLeft(sp, position.X - grab.X);
					Canvas.SetTop(sp, position.Y - grab.Y);
					int num = TargetIndex(position);
					int num2 = _d.Items.IndexOf(it);
					int i = 0;
					int num3 = 0;
					for (; i < _d.Items.Count; i++)
					{
						if (i != num2)
						{
							if (num3 == num)
							{
								num3++;
							}
							Place(_cells[i], num3, animate: true);
							num3++;
						}
					}
					sp.Opacity = (Inside(e) ? 0.85 : 0.45);
				}
			}
		};
		sp.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
		{
			if (sp.IsMouseCaptured)
			{
				sp.ReleaseMouseCapture();
				Panel.SetZIndex(sp, 0);
				sp.Opacity = 1.0;
				if (!dragging)
				{
					AppIndex.Launch(it.File);
				}
				else if (!Inside(e))
				{
					Eject(it);
					Save();
					Build();
				}
				else
				{
					int value = TargetIndex(e.GetPosition(_grid));
					_d.Items.Remove(it);
					_d.Items.Insert(Math.Clamp(value, 0, _d.Items.Count), it);
					Save();
					Build();
				}
			}
		};
		ContextMenu contextMenu = new ContextMenu();
		MenuItem menuItem = new MenuItem
		{
			Header = Loc.T("Вернуть на рабочий стол")
		};
		menuItem.Click += delegate
		{
			Eject(it);
			Save();
			Build();
		};
		contextMenu.Items.Add(menuItem);
		sp.ContextMenu = contextMenu;
		return sp;
	}

	private int TargetIndex(Point p)
	{
		int num = Math.Clamp((int)(p.X / 84.0), 0, 3);
		return Math.Clamp(Math.Max(0, (int)(p.Y / 92.0)) * 4 + num, 0, Math.Max(0, _d.Items.Count - 1));
	}

	private bool Inside(MouseEventArgs e)
	{
		Point position = e.GetPosition(this);
		if (position.X >= -10.0 && position.Y >= -10.0 && position.X <= base.ActualWidth + 10.0)
		{
			return position.Y <= base.ActualHeight + 10.0;
		}
		return false;
	}
}
