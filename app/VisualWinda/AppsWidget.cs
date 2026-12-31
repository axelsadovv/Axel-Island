using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VisualWinda;

public sealed class AppsWidget : WidgetView
{
	private readonly WrapPanel _panel = new WrapPanel();

	private readonly TextBlock _hint;

	private bool _ready;

	private bool _missing;

	private int _n;

	private int _tries;

	public AppsWidget()
		: base(300.0, 112.0)
	{
		StackPanel stackPanel = new StackPanel
		{
			Children = { (UIElement)Txt("БЫСТРЫЙ ЗАПУСК", 11.0, "FgFaintBrush", FontWeights.SemiBold) }
		};
		_panel.Margin = new Thickness(-4.0, 6.0, 0.0, 0.0);
		stackPanel.Children.Add(_panel);
		_hint = Txt("Добавьте любимые приложения на главной странице острова (кнопка «+»)", 11.5, "FgFaintBrush");
		_hint.TextWrapping = TextWrapping.Wrap;
		_hint.TextTrimming = TextTrimming.None;
		_hint.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
		stackPanel.Children.Add(_hint);
		Child = stackPanel;
		Settings.Changed += Fill;
	}

	public override void Attached()
	{
		Fill();
	}

	public override void Detached()
	{
		Settings.Changed -= Fill;
	}

	public override void Tick()
	{
		if (!_ready && Hub.Apps.Ready)
		{
			Fill();
		}
		else if (_missing && _tries < 20 && ++_n % 30 == 0)
		{
			_tries++;
			Fill();
		}
	}

	private void Fill()
	{
		_panel.Children.Clear();
		_ready = Hub.Apps.Ready;
		_missing = false;
		List<AppEntry> list = Hub.Apps.Favorites().Take(7).ToList();
		_hint.Visibility = ((list.Count != 0) ? Visibility.Collapsed : Visibility.Visible);
		foreach (AppEntry item in list)
		{
			ImageSource icon = item.Icon;
			if (icon == null)
			{
				_missing = true;
			}
			Image image = new Image
			{
				Source = (icon ?? IconCache.Letter(item.Name)),
				Width = 28.0,
				Height = 28.0
			};
			RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
			Button button = new Button
			{
				Style = (Style)FindResource("Ghost"),
				Width = 40.0,
				Height = 40.0,
				Padding = new Thickness(0.0),
				ToolTip = item.Name,
				Content = image
			};
			string path = item.Path;
			button.Click += delegate
			{
				AppIndex.Launch(path);
			};
			_panel.Children.Add(button);
		}
		if (list.Count > 0)
		{
			base.Width = Math.Max(160, 44 + list.Count * 40);
		}
	}
}
