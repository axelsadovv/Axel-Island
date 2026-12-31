using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace VisualWinda;

public sealed class PhotoWidget : WidgetView
{
	private readonly Border _photo = new Border
	{
		CornerRadius = new CornerRadius(22.0)
	};

	private readonly ScenicArt _art = new ScenicArt();

	public PhotoWidget()
		: base(280.0, 210.0)
	{
		base.Padding = new Thickness(0.0);
		base.CornerRadius = new CornerRadius(24.0);
		Grid grid = new Grid();
		Border artHost = new Border
		{
			CornerRadius = new CornerRadius(22.0),
			ClipToBounds = true,
			Child = _art
		};
		artHost.SizeChanged += delegate
		{
			artHost.Clip = new RectangleGeometry(new Rect(0.0, 0.0, artHost.ActualWidth, artHost.ActualHeight), 22.0, 22.0);
		};
		grid.Children.Add(artHost);
		grid.Children.Add(_photo);
		Child = grid;
		base.Cursor = Cursors.Hand;
		base.ToolTip = Loc.T("Двойной клик или правый клик → «Выбрать фото…» — поставить своё фото");
		base.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
		{
			if (e.ClickCount == 2)
			{
				Pick();
				e.Handled = true;
			}
		};
	}

	public override void Attached()
	{
		Show(LoadData(""));
	}

	public void Pick()
	{
		OpenFileDialog openFileDialog = new OpenFileDialog
		{
			Filter = Loc.T("Картинки") + "|*.png;*.jpg;*.jpeg;*.webp;*.bmp",
			Title = Loc.T("Выберите фото")
		};
		if (openFileDialog.ShowDialog().GetValueOrDefault())
		{
			SaveData(openFileDialog.FileName);
			Show(openFileDialog.FileName);
		}
	}

	private void Show(string path)
	{
		_photo.Background = null;
		_photo.Visibility = Visibility.Collapsed;
		if (string.IsNullOrEmpty(path) || !File.Exists(path))
		{
			return;
		}
		try
		{
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
			bitmapImage.DecodePixelWidth = 700;
			bitmapImage.UriSource = new Uri(path);
			bitmapImage.EndInit();
			bitmapImage.Freeze();
			_photo.Background = new ImageBrush(bitmapImage)
			{
				Stretch = Stretch.UniformToFill
			};
			_photo.Visibility = Visibility.Visible;
			_photo.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(500L)));
		}
		catch (Exception ex)
		{
			Log.Write("photo: " + ex.Message);
		}
	}
}
