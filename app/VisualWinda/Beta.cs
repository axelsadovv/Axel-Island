using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace VisualWinda;

public static class Beta
{
	public const int Hours = 36;

	private const string Key = "Software\\VisualWinda";

	private const string DownloadUrl = "https://t.me/HelperWindaCHat_bot?start=get";

	private static readonly DateTime? Built = ReadBuilt();

	public static bool IsBeta => Built.HasValue;

	public static DateTime ExpiresUtc => Built.Value.AddHours(36.0);

	private static DateTime? ReadBuilt()
	{
		AssemblyMetadataAttribute assemblyMetadataAttribute = typeof(Beta).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault((AssemblyMetadataAttribute x) => x.Key == "BetaBuiltUtc");
		if (assemblyMetadataAttribute == null || !DateTime.TryParse(assemblyMetadataAttribute.Value, null, DateTimeStyles.RoundtripKind, out var result))
		{
			return null;
		}
		return result.ToUniversalTime();
	}

	private static DateTime Now(DateTime? server = null)
	{
		DateTime dateTime = DateTime.UtcNow;
		if (server > dateTime)
		{
			dateTime = server.Value;
		}
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\VisualWinda");
			string name = "BetaSeen" + Built.Value.Ticks;
			if (registryKey.GetValue(name) is string s && long.TryParse(s, out var result) && result > dateTime.Ticks && result < DateTime.MaxValue.Ticks)
			{
				dateTime = new DateTime(result, DateTimeKind.Utc);
			}
			registryKey.SetValue(name, dateTime.Ticks.ToString());
		}
		catch
		{
		}
		return dateTime;
	}

	private static bool Expired(DateTime? server = null)
	{
		if (!IsBeta)
		{
			return false;
		}
		DateTime dateTime = Now(server);
		if (!(dateTime >= ExpiresUtc))
		{
			return dateTime < Built.Value.AddHours(-1.0);
		}
		return true;
	}

	public static bool BlockAtStartup()
	{
		if (!IsBeta)
		{
			return false;
		}
		if (!Expired())
		{
			Log.Write($"beta build, expires {ExpiresUtc:u}");
			return false;
		}
		ShowExpired();
		return true;
	}

	public static void Watch()
	{
		if (!IsBeta)
		{
			return;
		}
		DispatcherTimer t = new DispatcherTimer
		{
			Interval = TimeSpan.FromMinutes(1L)
		};
		DateTime nextServer = DateTime.MinValue;
		t.Tick += async delegate
		{
			DateTime? server = null;
			if (DateTime.UtcNow >= nextServer)
			{
				nextServer = DateTime.UtcNow.AddHours(1.0);
				server = await ServerTime();
			}
			if (Expired(server))
			{
				t.Stop();
				ShowExpired();
				Application.Current.Shutdown();
			}
		};
		t.Start();
	}

	private static async Task<DateTime?> ServerTime()
	{
		try
		{
			using HttpClient http = new HttpClient
			{
				Timeout = TimeSpan.FromSeconds(5L)
			};
			using HttpResponseMessage httpResponseMessage = await http.SendAsync(new HttpRequestMessage(HttpMethod.Head, "https://visual-winda-bot.visualwinda.workers.dev/"));
			return httpResponseMessage.Headers.Date?.UtcDateTime;
		}
		catch
		{
			return null;
		}
	}

	private static void ShowExpired()
	{
		Log.Write("beta expired");
		Window w = new Window
		{
			Title = "Visual Winda",
			Width = 440.0,
			SizeToContent = SizeToContent.Height,
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
			ResizeMode = ResizeMode.NoResize,
			Topmost = true,
			Background = new SolidColorBrush(Color.FromRgb(24, 24, 30)),
			ShowInTaskbar = true
		};
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(28.0, 24.0, 28.0, 24.0)
		};
		stackPanel.Children.Add(new TextBlock
		{
			Text = "\ud83e\uddea Тестовая версия закончилась",
			FontSize = 20.0,
			FontWeight = FontWeights.SemiBold,
			Foreground = Brushes.White,
			Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = "Эта тестовая версия работает 36 часов, и её время вышло. Поставь обычную версию Visual Winda, все настройки сохранятся.",
			TextWrapping = TextWrapping.Wrap,
			FontSize = 14.0,
			Foreground = new SolidColorBrush(Color.FromRgb(200, 200, 210)),
			Margin = new Thickness(0.0, 0.0, 0.0, 20.0)
		});
		StackPanel row = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right
		};
		B("Скачать обычную", main: true).Click += delegate
		{
			try
			{
				Process.Start(new ProcessStartInfo("https://t.me/HelperWindaCHat_bot?start=get")
				{
					UseShellExecute = true
				});
			}
			catch
			{
			}
			w.Close();
		};
		B("Закрыть", main: false).Click += delegate
		{
			w.Close();
		};
		stackPanel.Children.Add(row);
		w.Content = stackPanel;
		w.ShowDialog();
		Button B(string text, bool main)
		{
			Button button = new Button
			{
				Content = text,
				Padding = new Thickness(16.0, 8.0, 16.0, 8.0),
				Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
				FontSize = 14.0,
				Cursor = Cursors.Hand,
				Foreground = Brushes.White,
				BorderThickness = new Thickness(0.0),
				Background = (main ? new SolidColorBrush(Color.FromRgb(110, 70, byte.MaxValue)) : new SolidColorBrush(Color.FromRgb(50, 50, 60)))
			};
			row.Children.Add(button);
			return button;
		}
	}
}
