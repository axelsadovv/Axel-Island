using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace VisualWinda;

public sealed class DisksWidget : WidgetView
{
	private readonly StackPanel _list = new StackPanel();

	private int _n;

	public DisksWidget()
		: base(280.0, 120.0)
	{
		Child = new StackPanel
		{
			Children = 
			{
				(UIElement)Txt("ДИСКИ", 11.0, "FgFaintBrush", FontWeights.SemiBold),
				(UIElement)_list
			}
		};
		Fill();
	}

	public override void Tick()
	{
		if (++_n % 30 == 0)
		{
			Fill();
		}
	}

	private void Fill()
	{
		_list.Children.Clear();
		List<DriveInfo> list = DriveInfo.GetDrives().Where(delegate(DriveInfo d)
		{
			try
			{
				return d.DriveType == DriveType.Fixed && d.IsReady;
			}
			catch
			{
				return false;
			}
		}).Take(4)
			.ToList();
		base.Height = 62 + list.Count * 48;
		foreach (DriveInfo item in list)
		{
			double num = item.TotalSize;
			double num2 = item.AvailableFreeSpace;
			Grid grid = new Grid
			{
				Margin = new Thickness(0.0, 8.0, 0.0, 0.0)
			};
			string text = (string.IsNullOrWhiteSpace(item.VolumeLabel) ? "Локальный диск" : item.VolumeLabel);
			grid.Children.Add(Txt(item.Name.TrimEnd('\\') + "  " + text, 12.5, "FgBrush", FontWeights.Medium));
			TextBlock textBlock = Txt(Fmt.Size((long)num2) + " свободно", 11.5, "FgDimBrush");
			textBlock.HorizontalAlignment = HorizontalAlignment.Right;
			grid.Children.Add(textBlock);
			_list.Children.Add(grid);
			double used = 1.0 - num2 / num;
			Border fill;
			Border host = Bar(out fill, (used > 0.9) ? "#FF453A" : ((used > 0.75) ? "#FF9F0A" : "#0A84FF"), 6.0);
			host.Margin = new Thickness(0.0, 5.0, 0.0, 0.0);
			_list.Children.Add(host);
			host.Loaded += delegate
			{
				WidgetView.SetBar(fill, used, host.ActualWidth);
			};
		}
	}
}
