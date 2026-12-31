using System.Diagnostics;
using System.Linq;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VisualWinda;

public sealed class PingWidget : WidgetView
{
	private static readonly (string name, string host, string color)[] Hosts = new(string, string, string)[3]
	{
		("Google", "www.google.com", "#FF453A"),
		("Cloudflare", "1.1.1.1", "#FF9F0A"),
		("Steam", "store.steampowered.com", "#0A84FF")
	};

	private readonly TextBlock[] _vals = new TextBlock[3];

	private readonly Sparkline _spark = new Sparkline
	{
		Height = 42.0,
		Margin = new Thickness(0.0, 10.0, 0.0, 0.0),
		Max = 150.0
	};

	private bool _busy;

	private bool _preview;

	private int _n;

	public PingWidget()
		: base(300.0, 165.0)
	{
		StackPanel stackPanel = new StackPanel
		{
			Children = { (UIElement)Txt("ПИНГ", 11.0, "FgFaintBrush", FontWeights.SemiBold) }
		};
		Grid grid = new Grid
		{
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
		};
		for (int i = 0; i < 3; i++)
		{
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			StackPanel stackPanel2 = new StackPanel();
			_vals[i] = Big("—", 20.0);
			stackPanel2.Children.Add(_vals[i]);
			stackPanel2.Children.Add(Txt(Hosts[i].name, 11.0, "FgDimBrush"));
			Grid.SetColumn(stackPanel2, i);
			grid.Children.Add(stackPanel2);
		}
		stackPanel.Children.Add(grid);
		_spark.Color = ThemeManager.C("#64D2FF");
		stackPanel.Children.Add(_spark);
		Child = stackPanel;
	}

	public override void PreviewMode()
	{
		_preview = true;
		int[] array = new int[3] { 126, 103, 108 };
		for (int i = 0; i < 3; i++)
		{
			SetVal(i, array[i]);
		}
		int[] array2 = new int[15]
		{
			40, 42, 38, 45, 41, 39, 44, 60, 43, 40,
			41, 38, 42, 46, 40
		};
		foreach (int num in array2)
		{
			_spark.Push(num);
		}
	}

	public override void Tick()
	{
		if (_preview || _busy || _n++ % 3 != 0)
		{
			return;
		}
		_busy = true;
		Task.Run(async delegate
		{
			int[] res = await Task.WhenAll(Hosts.Select(((string name, string host, string color) h) => Measure(h.host)));
			await base.Dispatcher.InvokeAsync(delegate
			{
				for (int i = 0; i < 3; i++)
				{
					SetVal(i, res[i]);
				}
				int[] array = res.Where((int v) => v >= 0).ToArray();
				if (array.Length != 0)
				{
					_spark.Push(array.Min());
				}
				_busy = false;
			});
		});
	}

	private void SetVal(int i, int ms)
	{
		_vals[i].Text = ((ms < 0) ? "—" : (ms + Loc.T(" мс")));
		_vals[i].Foreground = new SolidColorBrush(ThemeManager.C((ms < 0) ? "#8E8E93" : ((ms < 60) ? "#30D158" : ((ms < 130) ? "#FFD60A" : "#FF453A"))));
	}

	private static async Task<int> Measure(string host)
	{
		try
		{
			using TcpClient tcp = new TcpClient();
			Stopwatch sw = Stopwatch.StartNew();
			Task conn = tcp.ConnectAsync(host, 443);
			if (await Task.WhenAny(conn, Task.Delay(2000)) != conn || conn.IsFaulted)
			{
				return -1;
			}
			return (int)sw.ElapsedMilliseconds;
		}
		catch
		{
			return -1;
		}
	}
}
