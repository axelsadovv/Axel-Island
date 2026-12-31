using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace VisualWinda;

internal static class LawLinks
{
	public const int TermsV = 1;

	public const int ProfileV = 1;

	public static void AskOnce()
	{
		if (App.TestMode || (Settings.Current.TermsV >= 1 && !Friends.NeedAgree))
		{
			return;
		}
		DispatcherTimer t = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(20L)
		};
		t.Tick += delegate
		{
			IslandWindow island = Hub.Island;
			if (island != null && island.QuietForUpdate && Settings.Current.WelcomeDone)
			{
				t.Stop();
				if (Settings.Current.TermsV < 1)
				{
					new SetupWindow("", 0, renew: true).Show();
				}
				else if (Friends.NeedAgree)
				{
					Hub.Island?.ShowActivity("\ue716", "#30D158", Loc.T("Сообщество на паузе"), Loc.T("Подтвердите согласие, и друзья вернутся"), delegate
					{
						Hub.Island?.OpenSettings("friends");
					}, 12.0, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[1] { (Loc.T("Открыть"), delegate
					{
						Hub.Island?.OpenSettings("friends");
					}, true) });
				}
			}
		};
		t.Start();
	}

	public static void Open(string page)
	{
		try
		{
			Process.Start(new ProcessStartInfo("https://visual-winda-bot.visualwinda.workers.dev/r/" + page)
			{
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	public static Hyperlink Link(string text, string page)
	{
		Hyperlink hyperlink = new Hyperlink(new Run(text));
		hyperlink.Cursor = Cursors.Hand;
		hyperlink.Click += delegate
		{
			Open(page);
		};
		return hyperlink;
	}

	public static TextBlock Row(Brush color, params (string text, string page)[] links)
	{
		TextBlock textBlock = new TextBlock
		{
			FontSize = 12.0,
			TextWrapping = TextWrapping.Wrap
		};
		for (int i = 0; i < links.Length; i++)
		{
			var (text, page) = links[i];
			if (textBlock.Inlines.Count > 0)
			{
				textBlock.Inlines.Add("     ");
			}
			Hyperlink hyperlink = Link(text, page);
			if (color != null)
			{
				hyperlink.Foreground = color;
			}
			else
			{
				hyperlink.SetResourceReference(TextElement.ForegroundProperty, "AccentBrush");
			}
			textBlock.Inlines.Add(hyperlink);
		}
		return textBlock;
	}
}
