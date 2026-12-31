using System;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace VisualWinda;

public sealed class NetworkWidget : WidgetView
{
	private readonly TextBlock _down;

	private readonly TextBlock _up;

	private readonly Sparkline _spark = new Sparkline
	{
		Height = 40.0,
		Margin = new Thickness(0.0, 8.0, 0.0, 0.0),
		Max = 1.0,
		Color = ThemeManager.C("#32D74B")
	};

	private long _rx = -1L;

	private long _tx = -1L;

	private DateTime _at;

	private bool _busy;

	public NetworkWidget()
		: base(260.0, 150.0)
	{
		StackPanel stackPanel = new StackPanel
		{
			Children = { (UIElement)Txt("ИНТЕРНЕТ", 11.0, "FgFaintBrush", FontWeights.SemiBold) }
		};
		Grid grid = new Grid
		{
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		stackPanel2.Children.Add(Icon("\ue74b", 14.0, "#32D74B"));
		_down = Big("—", 20.0);
		_down.Margin = new Thickness(6.0, 0.0, 0.0, 0.0);
		stackPanel2.Children.Add(_down);
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		stackPanel3.Children.Add(Icon("\ue74a", 14.0, "#0A84FF"));
		_up = Big("—", 20.0);
		_up.Margin = new Thickness(6.0, 0.0, 0.0, 0.0);
		stackPanel3.Children.Add(_up);
		Grid.SetColumn(stackPanel3, 1);
		grid.Children.Add(stackPanel2);
		grid.Children.Add(stackPanel3);
		stackPanel.Children.Add(grid);
		stackPanel.Children.Add(_spark);
		Child = stackPanel;
	}

	public override async void Tick()
	{
		if (_busy)
		{
			return;
		}
		_busy = true;
		try
		{
			(long, long) obj = await Task.Run(delegate
			{
				long num3 = 0L;
				long num4 = 0L;
				NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
				foreach (NetworkInterface networkInterface in allNetworkInterfaces)
				{
					if (networkInterface.OperationalStatus == OperationalStatus.Up && networkInterface.NetworkInterfaceType != NetworkInterfaceType.Loopback)
					{
						IPv4InterfaceStatistics iPv4Statistics = networkInterface.GetIPv4Statistics();
						num3 += iPv4Statistics.BytesReceived;
						num4 += iPv4Statistics.BytesSent;
					}
				}
				return (r: num3, t: num4);
			});
			long item = obj.Item1;
			long item2 = obj.Item2;
			DateTime now = DateTime.Now;
			if (_rx >= 0)
			{
				double num = Math.Max(0.2, (now - _at).TotalSeconds);
				double num2 = Math.Max(0.0, (double)(item - _rx) / num);
				double bytesPerSec = Math.Max(0.0, (double)(item2 - _tx) / num);
				_down.Text = Speed(num2);
				_up.Text = Speed(bytesPerSec);
				_spark.Push(num2 / 1024.0 / 1024.0 * 8.0);
			}
			_rx = item;
			_tx = item2;
			_at = now;
		}
		catch
		{
		}
		finally
		{
			_busy = false;
		}
	}

	private static string Speed(double bytesPerSec)
	{
		double num = bytesPerSec * 8.0 / 1000000.0;
		if (num >= 1.0)
		{
			return num.ToString((num >= 100.0) ? "0" : "0.0", WidgetView.Ru) + " Мбит";
		}
		return (bytesPerSec * 8.0 / 1000.0).ToString("0", WidgetView.Ru) + " Кбит";
	}
}
