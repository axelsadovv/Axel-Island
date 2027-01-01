using System;
using System.Drawing;
using System.Windows;
using System.Windows.Forms;

namespace AxelIsland;

public sealed class TrayIcon : IDisposable
{
	private readonly NotifyIcon _ni;

	public TrayIcon()
	{
		_ni = new NotifyIcon
		{
			Text = "Axel Island",
			Visible = true,
			Icon = LoadIcon()
		};
		ContextMenuStrip contextMenuStrip = new ContextMenuStrip
		{
			Items = { 
			{
				Loc.T("Открыть остров"),
				(Image?)null,
				(EventHandler?)delegate
				{
					Hub.Island.Expand(Hub.Island.Home);
				}
			} }
		};
		ToolStripItem miLauncher = contextMenuStrip.Items.Add(LauncherText(), null, delegate
		{
			Hub.Island.OpenLauncher();
		});
		ToolStripItem miHide = contextMenuStrip.Items.Add(Loc.T("Спрятать или показать") + " (" + Hotkeys.Text("hide") + ")", null, delegate
		{
			Hub.Island.ToggleHidden();
		});
		contextMenuStrip.Opening += delegate
		{
			miLauncher.Text = LauncherText();
			miHide.Text = Loc.T("Спрятать или показать") + " (" + Hotkeys.Text("hide") + ")";
		};
		contextMenuStrip.Items.Add(Loc.T("Настройки"), null, delegate
		{
			// Let the native tray menu finish closing before activating a WPF window.
			System.Windows.Application.Current.Dispatcher.BeginInvoke(() => Hub.Island.OpenSettings(null));
		});
		contextMenuStrip.Items.Add(Loc.T("Скопировать отчёт об ошибке"), null, delegate
		{
			BugReport.Send();
		});
		contextMenuStrip.Items.Add(new ToolStripSeparator());
		contextMenuStrip.Items.Add(Loc.T("Выйти"), null, delegate
		{
			((App)System.Windows.Application.Current).Quit();
		});
		_ni.ContextMenuStrip = contextMenuStrip;
		_ni.MouseClick += delegate(object? s, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				Hub.Island.Expand(Hub.Island.Home);
			}
		};
		static string LauncherText()
		{
			return Loc.T("Командная строка") + ((Settings.Current.LauncherHotkey ? (" (" + Hotkeys.Text("launcher") + ")") : ""));
		}
	}

	private static Icon LoadIcon()
	{
		try
		{
			return Icon.ExtractAssociatedIcon(Environment.ProcessPath) ?? (Icon)SystemIcons.Application.Clone();
		}
		catch
		{
			return (Icon)SystemIcons.Application.Clone();
		}
	}

	public void Dispose()
	{
		_ni.Visible = false;
		_ni.ContextMenuStrip?.Dispose();
		_ni.Icon?.Dispose();
		_ni.Dispose();
	}
}
