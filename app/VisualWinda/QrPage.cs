using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VisualWinda;

public sealed class QrPage : UserControl, IIslandPage
{
	private readonly Image _img = new Image
	{
		Width = 196.0,
		Height = 196.0
	};

	private readonly TextBlock _text;

	private readonly TextBlock _kind;

	private string _value = "";

	public string Title => "На телефон";

	public Size PageSize => new Size(600.0, 292.0);

	public QrPage()
	{
		RenderOptions.SetBitmapScalingMode(_img, BitmapScalingMode.NearestNeighbor);
		Grid grid = new Grid
		{
			Margin = new Thickness(18.0, 0.0, 18.0, 18.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid.Children.Add(new Border
		{
			Background = Brushes.White,
			CornerRadius = new CornerRadius(18.0),
			Padding = new Thickness(10.0),
			Child = _img,
			VerticalAlignment = VerticalAlignment.Top
		});
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(20.0, 6.0, 0.0, 0.0)
		};
		Grid.SetColumn(stackPanel, 1);
		stackPanel.Children.Add(new TextBlock
		{
			Text = "Наведите камеру телефона",
			Style = (Style)FindResource("T"),
			FontSize = 16.0,
			FontWeight = FontWeights.SemiBold
		});
		_kind = new TextBlock
		{
			Style = (Style)FindResource("TDim"),
			Margin = new Thickness(0.0, 4.0, 0.0, 14.0),
			TextWrapping = TextWrapping.Wrap
		};
		stackPanel.Children.Add(_kind);
		_text = new TextBlock
		{
			Style = (Style)FindResource("TFaint"),
			FontSize = 12.0,
			TextWrapping = TextWrapping.Wrap,
			TextTrimming = TextTrimming.CharacterEllipsis,
			MaxHeight = 64.0
		};
		stackPanel.Children.Add(new Border
		{
			Style = (Style)FindResource("Card"),
			Padding = new Thickness(12.0, 9.0, 12.0, 9.0),
			CornerRadius = new CornerRadius(12.0),
			Child = _text
		});
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 14.0, 0.0, 0.0)
		};
		wrapPanel.Children.Add(Ui.Chip(this, "Сохранить картинку", delegate
		{
			Save();
		}));
		wrapPanel.Children.Add(Ui.Chip(this, "Закрыть", delegate
		{
			Hub.Island.Collapse();
		}));
		stackPanel.Children.Add(wrapPanel);
		grid.Children.Add(stackPanel);
		base.Content = grid;
	}

	public void SetText(string t)
	{
		_value = t;
		_img.Source = TextTools.MakeQr(t, 392);
		Uri result;
		bool flag = Uri.TryCreate(t, UriKind.Absolute, out result) && (result.Scheme == "http" || result.Scheme == "https");
		_kind.Text = (flag ? "Ссылка откроется прямо на телефоне" : "Текст появится на телефоне — его можно скопировать");
		_text.Text = t;
	}

	private void Save()
	{
		try
		{
			string path = Path.Combine(ScreenTools.ScreenshotsDir, $"QR {DateTime.Now:yyyy-MM-dd HH-mm-ss}.png");
			PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
			pngBitmapEncoder.Frames.Add(BitmapFrame.Create((BitmapSource)_img.Source));
			using (FileStream stream = File.Create(path))
			{
				pngBitmapEncoder.Save(stream);
			}
			Hub.Island.Collapse();
			Hub.Island.ShowActivity("\ued14", "#30D158", "QR-код сохранён · нажмите, чтобы открыть", "Картинки › Screenshots", delegate
			{
				ScreenTools.Open(path);
			});
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	public void OnShown()
	{
	}

	public void OnHidden()
	{
	}
}
