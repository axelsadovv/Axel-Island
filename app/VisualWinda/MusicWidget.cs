using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VisualWinda;

public sealed class MusicWidget : WidgetView
{
	private readonly Border _art = new Border
	{
		Width = 78.0,
		Height = 78.0,
		CornerRadius = new CornerRadius(16.0)
	};

	private readonly ImageBrush _artBrush = new ImageBrush
	{
		Stretch = Stretch.UniformToFill
	};

	private readonly TextBlock _title;

	private readonly TextBlock _artist;

	private readonly TextBlock _play;

	private readonly Border _fill;

	private readonly Border _barHost;

	private bool _demo;

	private double _demoPos = 0.32;

	private static ImageSource _cover;

	public MusicWidget()
		: base(340.0, 128.0)
	{
		Grid grid = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = GridLength.Auto
				},
				new ColumnDefinition()
			}
		};
		_art.SetResourceReference(Border.BackgroundProperty, "CardStrongBrush");
		grid.Children.Add(_art);
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(14.0, 0.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		_title = Txt("Ничего не играет", 14.0, "FgBrush", FontWeights.SemiBold);
		_artist = Txt("Включите музыку", 12.0, "FgDimBrush");
		_barHost = Bar(out _fill, "#FFFFFF", 4.0);
		_barHost.Margin = new Thickness(0.0, 8.0, 0.0, 4.0);
		_fill.SetResourceReference(Border.BackgroundProperty, "FgBrush");
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(-6.0, 0.0, 0.0, 0.0)
		};
		stackPanel2.Children.Add(IconButton("\ue892", Hub.Media.Previous, 30.0, 12.0));
		Button button = IconButton("\ue768", Hub.Media.PlayPause, 34.0, 15.0);
		_play = (TextBlock)button.Content;
		stackPanel2.Children.Add(button);
		stackPanel2.Children.Add(IconButton("\ue893", Hub.Media.Next, 30.0, 12.0));
		stackPanel.Children.Add(_title);
		stackPanel.Children.Add(_artist);
		stackPanel.Children.Add(_barHost);
		stackPanel.Children.Add(stackPanel2);
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(stackPanel);
		Child = grid;
		Hub.Media.Changed += Fill;
		Fill();
	}

	public override void Detached()
	{
		Hub.Media.Changed -= Fill;
	}

	public override void PreviewMode()
	{
		_demo = true;
		Hub.Media.Changed -= Fill;
		_title.Text = "Ночной город";
		_artist.Text = "Visual Band";
		_artBrush.ImageSource = DemoCover();
		_art.Background = _artBrush;
		_play.Text = "\ue769";
		Tick();
	}

	private static ImageSource DemoCover()
	{
		if (_cover != null)
		{
			return _cover;
		}
		DrawingVisual drawingVisual = new DrawingVisual();
		using (DrawingContext drawingContext = drawingVisual.RenderOpen())
		{
			drawingContext.DrawRectangle(new LinearGradientBrush(Color.FromRgb(43, 15, 84), Color.FromRgb(240, 90, 126), 90.0), null, new Rect(0.0, 0.0, 156.0, 156.0));
			LinearGradientBrush brush = new LinearGradientBrush(Color.FromRgb(byte.MaxValue, 224, 107), Color.FromRgb(byte.MaxValue, 95, 158), 90.0);
			drawingContext.PushClip(new RectangleGeometry(new Rect(0.0, 0.0, 156.0, 102.96000000000001)));
			drawingContext.DrawEllipse(brush, null, new Point(78.0, 93.6), 46.8, 46.8);
			drawingContext.Pop();
			for (int i = 0; i < 4; i++)
			{
				drawingContext.DrawRectangle(new SolidColorBrush(Color.FromRgb(201, 62, 130)), null, new Rect(0.0, 156.0 * (0.46 + (double)i * 0.05), 156.0, 1.5 + (double)i));
			}
			drawingContext.DrawRectangle(new SolidColorBrush(Color.FromRgb(26, 8, 54)), null, new Rect(0.0, 102.96000000000001, 156.0, 53.040000000000006));
			Pen pen = new Pen(new SolidColorBrush(Color.FromArgb(200, 77, 232, byte.MaxValue)), 1.2);
			for (int j = -6; j <= 6; j++)
			{
				drawingContext.DrawLine(pen, new Point(78.0 + (double)(j * 6), 102.96000000000001), new Point(78.0 + (double)(j * 34), 156.0));
			}
			for (int k = 0; k < 5; k++)
			{
				double y = 102.96000000000001 + Math.Pow((double)k / 4.0, 1.8) * 156.0 * 0.34;
				drawingContext.DrawLine(pen, new Point(0.0, y), new Point(156.0, y));
			}
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(156, 156, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(drawingVisual);
		renderTargetBitmap.Freeze();
		_cover = renderTargetBitmap;
		return renderTargetBitmap;
	}

	private void Fill()
	{
		if (!_demo)
		{
			MediaService media = Hub.Media;
			_title.Text = (media.HasMedia ? Loc.Raw(media.Title) : "Ничего не играет");
			_artist.Text = (media.HasMedia ? Loc.Raw(media.Artist) : "Включите музыку в любом плеере");
			_artBrush.ImageSource = media.Art;
			_art.Background = ((media.Art != null) ? _artBrush : ((Brush)FindResource("CardStrongBrush")));
			_play.Text = (media.IsPlaying ? "\ue769" : "\ue768");
			Tick();
		}
	}

	public override void Tick()
	{
		if (_demo)
		{
			_demoPos = ((_demoPos >= 1.0) ? 0.0 : (_demoPos + 1.0 / 204.0));
			_fill.Width = Math.Max(2.0, ((_barHost.ActualWidth > 0.0) ? _barHost.ActualWidth : 200.0) * _demoPos);
		}
		else
		{
			MediaService media = Hub.Media;
			double value = ((media.Duration.TotalSeconds > 0.0) ? (media.Position.TotalSeconds / media.Duration.TotalSeconds) : 0.0);
			_fill.Width = Math.Max(2.0, ((_barHost.ActualWidth > 0.0) ? _barHost.ActualWidth : 200.0) * Math.Clamp(value, 0.0, 1.0));
		}
	}
}
