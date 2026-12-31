using System;
using System.Windows;
using System.Windows.Controls;

namespace VisualWinda;

public sealed class SystemWidget : WidgetView
{
	private readonly (TextBlock val, Border fill, Border host)[] _rows = new(TextBlock, Border, Border)[3];

	private readonly Sparkline _spark = new Sparkline
	{
		Height = 34.0,
		Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
	};

	public SystemWidget()
		: base(270.0, 200.0)
	{
		StackPanel stackPanel = new StackPanel();
		Grid element = new Grid
		{
			Children = { (UIElement)Txt("НАГРУЗКА", 11.0, "FgFaintBrush", FontWeights.SemiBold) }
		};
		stackPanel.Children.Add(element);
		stackPanel.Children.Add(_spark);
		string[] array = new string[3] { "Процессор", "Видеокарта", "Память" };
		string[] array2 = new string[3] { "#0A84FF", "#30D158", "#BF7BFF" };
		for (int i = 0; i < 3; i++)
		{
			Grid grid = new Grid
			{
				Margin = new Thickness(0.0, 0.0, 0.0, 2.0)
			};
			grid.Children.Add(Txt(array[i], 12.5, "FgDimBrush"));
			TextBlock textBlock = Txt("—", 12.5, "FgBrush", FontWeights.SemiBold);
			textBlock.HorizontalAlignment = HorizontalAlignment.Right;
			grid.Children.Add(textBlock);
			stackPanel.Children.Add(grid);
			Border fill;
			Border border = Bar(out fill, array2[i]);
			border.Margin = new Thickness(0.0, 2.0, 0.0, 8.0);
			stackPanel.Children.Add(border);
			_rows[i] = (val: textBlock, fill: fill, host: border);
		}
		Child = stackPanel;
	}

	public override void Attached()
	{
		Hub.Stats.Acquire();
		Hub.Stats.Changed += Fill;
	}

	public override void Detached()
	{
		Hub.Stats.Release();
		Hub.Stats.Changed -= Fill;
	}

	private void Fill()
	{
		SystemStats stats = Hub.Stats;
		_spark.Push(stats.Cpu);
		_rows[0].val.Text = Math.Round(stats.Cpu) + "%";
		WidgetView.SetBar(_rows[0].fill, stats.Cpu / 100.0, _rows[0].host.ActualWidth);
		_rows[1].val.Text = ((stats.Gpu < 0.0) ? "—" : (Math.Round(stats.Gpu) + "%"));
		WidgetView.SetBar(_rows[1].fill, Math.Max(0.0, stats.Gpu) / 100.0, _rows[1].host.ActualWidth);
		_rows[2].val.Text = $"{stats.RamUsedGb:0.0} / {Math.Round(stats.RamTotalGb)} " + Loc.T("ГБ");
		WidgetView.SetBar(_rows[2].fill, (stats.RamTotalGb > 0.0) ? (stats.RamUsedGb / stats.RamTotalGb) : 0.0, _rows[2].host.ActualWidth);
	}
}
