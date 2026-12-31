using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class KeysSetupWindow : Window
{
	private static KeysSetupWindow _open;

	private readonly int[] _keys = KeysLayout.Current;

	private readonly List<Button> _btns = new List<Button>();

	private readonly DispatcherTimer _wait = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(20L)
	};

	private readonly TextBlock _hint;

	private int _slot = -1;

	private HashSet<int> _held = new HashSet<int>();

	private int _cand = -1;

	private bool _combo;

	public static void ShowOne()
	{
		if (_open != null)
		{
			_open.Activate();
			return;
		}
		_open = new KeysSetupWindow();
		_open.Closed += delegate
		{
			_open = null;
		};
		_open.Show();
		_open.Activate();
	}

	private KeysSetupWindow()
	{
		base.Title = Loc.T("Свои клавиши");
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = Brushes.Transparent;
		base.ResizeMode = ResizeMode.NoResize;
		base.SizeToContent = SizeToContent.WidthAndHeight;
		base.WindowStartupLocation = WindowStartupLocation.CenterScreen;
		base.Topmost = true;
		base.ShowInTaskbar = false;
		Border border = new Border
		{
			CornerRadius = new CornerRadius(22.0),
			Padding = new Thickness(22.0),
			BorderThickness = new Thickness(1.0)
		};
		border.SetResourceReference(Border.BackgroundProperty, "IslandBrush");
		border.SetResourceReference(Border.BorderBrushProperty, "IslandBorderBrush");
		StackPanel stackPanel = new StackPanel();
		TextBlock textBlock = new TextBlock
		{
			Text = Loc.T("Свои клавиши"),
			FontSize = 18.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 0.0, 0.0, 4.0)
		};
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		_hint = new TextBlock
		{
			Text = Loc.T("Нажмите на клавишу ниже, потом ту, которую показывать"),
			FontSize = 12.5,
			Opacity = 0.7,
			TextWrapping = TextWrapping.Wrap,
			MaxWidth = 256.0,
			Margin = new Thickness(0.0, 0.0, 0.0, 14.0)
		};
		_hint.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
		stackPanel.Children.Add(textBlock);
		stackPanel.Children.Add(_hint);
		Canvas canvas = new Canvas
		{
			Width = 256.0,
			Height = 190.0
		};
		(int, int, int)[] array = new(int, int, int)[9]
		{
			(1, 0, 1),
			(2, 0, 1),
			(3, 0, 1),
			(0, 1, 1),
			(1, 1, 1),
			(2, 1, 1),
			(3, 1, 1),
			(0, 2, 1),
			(1, 2, 3)
		};
		for (int i = 0; i < array.Length; i++)
		{
			int slot = i;
			Button button = new Button
			{
				Width = (double)array[i].Item3 * 58.0 + (double)(array[i].Item3 - 1) * 8.0,
				Height = 58.0,
				FontWeight = FontWeights.Bold,
				Cursor = Cursors.Hand,
				Focusable = false,
				Padding = new Thickness(0.0),
				HorizontalContentAlignment = HorizontalAlignment.Center
			};
			button.Style = (Style)FindResource("Chip");
			button.SetResourceReference(Control.ForegroundProperty, "FgBrush");
			button.Click += delegate
			{
				Pick(slot);
			};
			Canvas.SetLeft(button, (double)array[i].Item1 * 66.0);
			Canvas.SetTop(button, (double)array[i].Item2 * 66.0);
			canvas.Children.Add(button);
			_btns.Add(button);
		}
		stackPanel.Children.Add(canvas);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(0.0, 16.0, 0.0, 0.0)
		};
		Button button2 = new Button
		{
			Content = Loc.T("Как было"),
			Padding = new Thickness(14.0, 6.0, 14.0, 6.0),
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0),
			Focusable = false,
			Style = (Style)FindResource("Chip")
		};
		button2.SetResourceReference(Control.ForegroundProperty, "FgBrush");
		button2.Click += delegate
		{
			Array.Copy(KeysLayout.Default, _keys, _keys.Length);
			_slot = -1;
			_wait.Stop();
			KeysLayout.Set(_keys);
			Paint();
		};
		Button button3 = new Button
		{
			Content = Loc.T("Готово"),
			Padding = new Thickness(18.0, 6.0, 18.0, 6.0),
			Focusable = false,
			Style = (Style)FindResource("Primary")
		};
		button3.Click += delegate
		{
			Close();
		};
		stackPanel2.Children.Add(button2);
		stackPanel2.Children.Add(button3);
		stackPanel.Children.Add(stackPanel2);
		border.Child = stackPanel;
		base.Content = border;
		base.MouseLeftButtonDown += delegate
		{
			try
			{
				DragMove();
			}
			catch
			{
			}
		};
		_wait.Tick += delegate
		{
			Listen();
		};
		base.Deactivated += delegate
		{
			if (_slot >= 0)
			{
				_slot = -1;
				_wait.Stop();
				Paint();
			}
		};
		base.Closed += delegate
		{
			_wait.Stop();
		};
		Paint();
	}

	private void Paint()
	{
		for (int i = 0; i < _btns.Count; i++)
		{
			string text = KeysLayout.Name(_keys[i]);
			_btns[i].Content = ((i == _slot) ? "…" : ((text == "") ? Loc.T("ПРОБЕЛ") : text));
			_btns[i].FontSize = (((text.Length > 2 || text == "") && i != _slot) ? 13 : 20);
			if (i == _slot)
			{
				_btns[i].SetResourceReference(Control.BackgroundProperty, "AccentBrush");
			}
			else
			{
				_btns[i].SetResourceReference(Control.BackgroundProperty, "CardBrush");
			}
		}
		_hint.Text = ((_slot >= 0) ? Loc.T("Теперь нажмите клавишу на клавиатуре (Esc — отмена)") : Loc.T("Нажмите на клавишу ниже, потом ту, которую показывать"));
	}

	private void Pick(int slot)
	{
		_slot = slot;
		_held = new HashSet<int>(Enumerable.Range(1, 254).Where(Down));
		_cand = -1;
		_combo = false;
		_wait.Start();
		Paint();
	}

	private static bool Down(int vk)
	{
		return (Native.GetAsyncKeyState(vk) & 0x8000) != 0;
	}

	private void Listen()
	{
		if (_slot < 0)
		{
			_wait.Stop();
			return;
		}
		for (int i = 1; i < 255; i++)
		{
			if (!Down(i))
			{
				_held.Remove(i);
				if (i != _cand)
				{
					continue;
				}
				bool num = !_combo;
				_cand = -1;
				_combo = false;
				if (num)
				{
					_wait.Stop();
					if (i != 27)
					{
						_keys[_slot] = KeysLayout.Norm(i);
						KeysLayout.Set(_keys);
					}
					_slot = -1;
					Paint();
					break;
				}
			}
			else
			{
				if (_held.Contains(i) || i == 1 || i == 2 || i == _cand || i == 16 || i == 17 || i == 18)
				{
					continue;
				}
				if (_cand >= 0)
				{
					_combo = true;
					_held.Add(i);
					continue;
				}
				switch (i)
				{
				case 91:
				case 92:
					_held.Add(i);
					break;
				case 27:
					_wait.Stop();
					_slot = -1;
					Paint();
					return;
				default:
					_cand = i;
					break;
				}
			}
		}
	}
}
