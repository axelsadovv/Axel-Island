using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VisualWinda;

public sealed class MoonWidget : WidgetView
{
	private sealed class MoonDisk : FrameworkElement
	{
		private double _f;

		public double Age
		{
			get
			{
				return _f;
			}
			set
			{
				_f = value;
				InvalidateVisual();
			}
		}

		protected override void OnRender(DrawingContext dc)
		{
			double num = Math.Min(base.ActualWidth, base.ActualHeight) / 2.0 - 2.0;
			Point center = new Point(base.ActualWidth / 2.0, base.ActualHeight / 2.0);
			dc.DrawEllipse(new RadialGradientBrush(Color.FromArgb(70, 200, 220, byte.MaxValue), Color.FromArgb(0, 200, 220, byte.MaxValue)), null, center, num + 6.0, num + 6.0);
			dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(42, 45, 54)), null, center, num, num);
			double f = _f;
			double num2 = Math.Cos(Math.PI * 2.0 * f);
			bool flag = f < 0.5;
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				Point point = new Point(center.X, center.Y - num);
				Point point2 = new Point(center.X, center.Y + num);
				streamGeometryContext.BeginFigure(point, isFilled: true, isClosed: true);
				streamGeometryContext.ArcTo(point2, new Size(num, num), 0.0, isLargeArc: false, flag ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, isStroked: true, isSmoothJoin: false);
				double val = Math.Abs(num2) * num;
				SweepDirection sweepDirection = ((num2 > 0.0 != flag) ? SweepDirection.Clockwise : SweepDirection.Counterclockwise);
				streamGeometryContext.ArcTo(point, new Size(Math.Max(0.01, val), num), 0.0, isLargeArc: false, sweepDirection, isStroked: true, isSmoothJoin: false);
			}
			streamGeometry.Freeze();
			RadialGradientBrush brush = new RadialGradientBrush(Color.FromRgb(246, 242, 226), Color.FromRgb(201, 196, 176))
			{
				GradientOrigin = new Point(0.4, 0.35)
			};
			dc.DrawGeometry(brush, null, streamGeometry);
			SolidColorBrush brush2 = new SolidColorBrush(Color.FromArgb(35, 80, 70, 50));
			dc.PushClip(streamGeometry);
			dc.DrawEllipse(brush2, null, new Point(center.X - num * 0.3, center.Y - num * 0.25), num * 0.16, num * 0.14);
			dc.DrawEllipse(brush2, null, new Point(center.X + num * 0.25, center.Y + num * 0.3), num * 0.2, num * 0.17);
			dc.DrawEllipse(brush2, null, new Point(center.X + num * 0.35, center.Y - num * 0.35), num * 0.09, num * 0.08);
			dc.Pop();
		}
	}

	private const double Synodic = 29.530588853;

	private static readonly DateTime NewMoon = new DateTime(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc);

	private readonly MoonDisk _disk = new MoonDisk
	{
		Width = 74.0,
		Height = 74.0
	};

	private readonly TextBlock _pct;

	private readonly TextBlock _name;

	private readonly TextBlock _next;

	public MoonWidget()
		: base(260.0, 150.0)
	{
		Grid grid = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition(),
				new ColumnDefinition
				{
					Width = GridLength.Auto
				}
			}
		};
		StackPanel stackPanel = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel.Children.Add(Txt("ЛУНА", 11.0, "FgFaintBrush", FontWeights.SemiBold));
		_pct = Big("", 30.0);
		_name = Txt("", 13.5, "FgBrush", FontWeights.Medium);
		_next = Txt("", 11.5, "FgDimBrush");
		stackPanel.Children.Add(_pct);
		stackPanel.Children.Add(_name);
		stackPanel.Children.Add(_next);
		grid.Children.Add(stackPanel);
		Grid.SetColumn(_disk, 1);
		grid.Children.Add(_disk);
		Child = grid;
		Tick();
	}

	public static (double age, double lit) Phase(DateTime utc)
	{
		double num = ((utc - NewMoon).TotalDays % 29.530588853 + 29.530588853) % 29.530588853;
		double item = (1.0 - Math.Cos(Math.PI * 2.0 * num / 29.530588853)) / 2.0;
		return (age: num, lit: item);
	}

	public static string PhaseName(double age)
	{
		double num = age / 29.530588853;
		if (num < 0.03 || num > 0.97)
		{
			return "Новолуние";
		}
		if (num < 0.22)
		{
			return "Растущий серп";
		}
		if (num < 0.28)
		{
			return "Первая четверть";
		}
		if (num < 0.47)
		{
			return "Растущая луна";
		}
		if (num < 0.53)
		{
			return "Полнолуние";
		}
		if (num < 0.72)
		{
			return "Убывающая луна";
		}
		if (num < 0.78)
		{
			return "Последняя четверть";
		}
		return "Убывающий серп";
	}

	private static string Days(int d)
	{
		if (d % 10 != 1 || d % 100 == 11)
		{
			if (d % 10 < 2 || d % 10 > 4 || (d % 100 >= 10 && d % 100 < 20))
			{
				return "дней";
			}
			return "дня";
		}
		return "день";
	}

	public override void Tick()
	{
		var (num, num2) = Phase(DateTime.UtcNow);
		_pct.Text = Math.Round(num2 * 100.0) + "%";
		_name.Text = Loc.T(PhaseName(num));
		int num3 = (int)Math.Round(((14.7652944265 - num) % 29.530588853 + 29.530588853) % 29.530588853);
		_next.Text = ((num3 == 0) ? Loc.T("Полнолуние сегодня") : string.Format(Loc.T("до полнолуния {0}"), num3 + " " + Loc.T(Days(num3))));
		_disk.Age = num / 29.530588853;
	}
}
