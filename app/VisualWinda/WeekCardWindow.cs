using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace VisualWinda;

public sealed class WeekCardWindow : Window
{
	private static WeekCardWindow _open;

	public static void ShowCard()
	{
		if (!Pro.Require("Итоги недели"))
		{
			return;
		}
		if (_open != null)
		{
			_open.Activate();
			return;
		}
		BitmapSource bmp;
		try
		{
			bmp = WeekCard.Render();
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			return;
		}
		_open = new WeekCardWindow(bmp);
		_open.Closed += delegate
		{
			_open = null;
		};
		_open.Show();
		_open.Activate();
	}

	private WeekCardWindow(BitmapSource bmp)
	{
		WeekCardWindow weekCardWindow = this;
		base.Title = "Итоги недели";
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = Brushes.Transparent;
		base.ResizeMode = ResizeMode.NoResize;
		base.SizeToContent = SizeToContent.WidthAndHeight;
		base.WindowStartupLocation = WindowStartupLocation.CenterScreen;
		base.Topmost = true;
		base.ShowInTaskbar = true;
		double num = Math.Min(700.0, SystemParameters.WorkArea.Height - 280.0);
		double width = num * 1080.0 / 1920.0;
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(20.0)
		};
		Border child = new Border
		{
			Background = new SolidColorBrush(Color.FromRgb(26, 27, 33)),
			CornerRadius = new CornerRadius(22.0),
			Padding = new Thickness(18.0),
			Effect = new DropShadowEffect
			{
				BlurRadius = 30.0,
				ShadowDepth = 0.0,
				Opacity = 0.5
			},
			Child = stackPanel
		};
		Grid grid = new Grid
		{
			Margin = new Thickness(2.0, 0.0, 0.0, 12.0)
		};
		grid.Children.Add(new TextBlock
		{
			Text = "Итоги недели",
			Foreground = Brushes.White,
			FontSize = 16.0,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center
		});
		Button button = Btn("Закрыть", primary: false);
		button.HorizontalAlignment = HorizontalAlignment.Right;
		button.Click += delegate
		{
			weekCardWindow.Close();
		};
		grid.Children.Add(button);
		stackPanel.Children.Add(grid);
		stackPanel.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(14.0),
			ClipToBounds = true,
			Width = width,
			Height = num,
			Child = new Image
			{
				Source = bmp,
				Width = width,
				Height = num
			}
		});
		TextBlock hint = new TextBlock
		{
			Text = "Выложи в сторис или отправь друзьям",
			Foreground = new SolidColorBrush(Color.FromRgb(154, 157, 168)),
			FontSize = 13.0,
			Margin = new Thickness(2.0, 12.0, 0.0, 10.0)
		};
		stackPanel.Children.Add(hint);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		Button button2 = Btn("Сохранить картинку", primary: true);
		button2.Click += delegate
		{
			try
			{
				string text = WeekCard.Save(bmp);
				hint.Text = "Сохранено в Картинки › Visual Winda";
				ScreenTools.Open("explorer.exe /select,\"" + text + "\"");
			}
			catch (Exception ex2)
			{
				Log.Write(ex2);
				hint.Text = "Не получилось сохранить";
			}
		};
		Button button3 = Btn("Скопировать", primary: false);
		button3.Margin = new Thickness(10.0, 0.0, 0.0, 0.0);
		button3.Click += delegate
		{
			try
			{
				Clipboard.SetImage(bmp);
				hint.Text = "Скопировано, вставь в Telegram или сторис";
			}
			catch (Exception ex)
			{
				Log.Write(ex);
				hint.Text = "Не получилось скопировать";
			}
		};
		stackPanel2.Children.Add(button2);
		stackPanel2.Children.Add(button3);
		stackPanel.Children.Add(stackPanel2);
		base.Content = new Border
		{
			Padding = new Thickness(24.0),
			Child = child
		};
		base.MouseLeftButtonDown += delegate
		{
			try
			{
				weekCardWindow.DragMove();
			}
			catch
			{
			}
		};
		base.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				weekCardWindow.Close();
			}
		};
	}

	private static Button Btn(string text, bool primary)
	{
		Button obj = new Button
		{
			Content = text,
			FontSize = 14.0,
			Padding = new Thickness(16.0, 9.0, 16.0, 9.0),
			Cursor = Cursors.Hand,
			Foreground = (primary ? Brushes.Black : Brushes.White),
			Background = new SolidColorBrush(primary ? Color.FromRgb(byte.MaxValue, 159, 10) : Color.FromRgb(46, 48, 56)),
			BorderThickness = new Thickness(0.0)
		};
		ControlTemplate controlTemplate = new ControlTemplate(typeof(Button));
		FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(Border));
		frameworkElementFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(10.0));
		frameworkElementFactory.SetBinding(Border.BackgroundProperty, new Binding("Background")
		{
			RelativeSource = RelativeSource.TemplatedParent
		});
		frameworkElementFactory.SetBinding(Border.PaddingProperty, new Binding("Padding")
		{
			RelativeSource = RelativeSource.TemplatedParent
		});
		FrameworkElementFactory frameworkElementFactory2 = new FrameworkElementFactory(typeof(ContentPresenter));
		frameworkElementFactory2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
		frameworkElementFactory.AppendChild(frameworkElementFactory2);
		controlTemplate.VisualTree = frameworkElementFactory;
		obj.Template = controlTemplate;
		return obj;
	}
}
