using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;

namespace VisualWinda;

public static class QuickTranslate
{
	private static bool _busy;

	public static string HotkeyText => Hotkeys.Text("translate");

	[DllImport("user32.dll")]
	private static extern uint GetClipboardSequenceNumber();

	private static bool Down(int vk)
	{
		return (Native.GetAsyncKeyState(vk) & 0x8000) != 0;
	}

	[DllImport("user32.dll")]
	private static extern IntPtr GetKeyboardLayout(uint thread);

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

	[DllImport("user32.dll")]
	private static extern int ToUnicodeEx(uint vk, uint scan, byte[] state, [Out][MarshalAs(UnmanagedType.LPWStr)] StringBuilder buf, int size, uint flags, IntPtr hkl);

	[DllImport("user32.dll")]
	private static extern uint MapVirtualKeyEx(uint code, uint type, IntPtr hkl);

	public static bool AltGrChar(int vk)
	{
		if (!Down(165) || Down(164) || vk == 0)
		{
			return false;
		}
		try
		{
			uint pid;
			IntPtr keyboardLayout = GetKeyboardLayout(GetWindowThreadProcessId(Native.GetForegroundWindow(), out pid));
			byte[] array = new byte[256];
			byte b;
			array[165] = (b = 128);
			array[17] = (array[162] = (array[18] = b));
			if (Down(16))
			{
				array[16] = 128;
			}
			StringBuilder stringBuilder = new StringBuilder(8);
			int num = ToUnicodeEx((uint)vk, MapVirtualKeyEx((uint)vk, 0u, keyboardLayout), array, stringBuilder, stringBuilder.Capacity, 4u, keyboardLayout);
			if (num <= 0 || stringBuilder[0] < ' ')
			{
				return false;
			}
			string text = stringBuilder.ToString(0, num);
			List<Native.INPUT> list = new List<Native.INPUT>();
			string text2 = text;
			foreach (char wScan in text2)
			{
				bool[] array2 = new bool[2] { false, true };
				foreach (bool flag in array2)
				{
					list.Add(new Native.INPUT
					{
						type = 1u,
						U = new Native.InputUnion
						{
							ki = new Native.KEYBDINPUT
							{
								wScan = wScan,
								dwFlags = (4u | (flag ? 2u : 0u))
							}
						}
					});
				}
			}
			Native.SendInput((uint)list.Count, list.ToArray(), Marshal.SizeOf<Native.INPUT>());
			return true;
		}
		catch
		{
			return false;
		}
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetClassName(IntPtr h, StringBuilder s, int n);

	private static bool IsConsole(IntPtr h)
	{
		StringBuilder stringBuilder = new StringBuilder(64);
		GetClassName(h, stringBuilder, 64);
		string text = stringBuilder.ToString();
		switch (text)
		{
		default:
			return text == "PseudoConsoleWindow";
		case "ConsoleWindowClass":
		case "CASCADIA_HOSTING_WINDOW_CLASS":
		case "mintty":
			return true;
		}
	}

	public static async Task<string> Grab(string key, int waits)
	{
		if (_busy)
		{
			return null;
		}
		_busy = true;
		try
		{
			return await GrabSelected(key, waits);
		}
		catch (Exception ex)
		{
			Log.Write(ex);
			return null;
		}
		finally
		{
			_busy = false;
		}
	}

	private static async Task<string> GrabSelected(string key, int waits)
	{
		int mainVk = Hotkeys.MainVk(key);
		for (int i = 0; i < 60; i++)
		{
			if (!Down(18) && !Down(17) && !Down(16) && !Down(91) && !Down(92) && !Down(67) && (mainVk == 0 || !Down(mainVk)))
			{
				break;
			}
			await Task.Delay(25);
		}
		if (Down(18) || Down(16))
		{
			Native.SendKeyUp(18);
			Native.SendKeyUp(16);
			await Task.Delay(30);
		}
		Hub.Clipboard.Quiet(2500);
		DataObject old = Snapshot();
		uint seq = GetClipboardSequenceNumber();
		Native.SendKeys(17, (ushort)(IsConsole(Native.GetForegroundWindow()) ? 45u : 67u));
		for (int i = 0; i < waits; i++)
		{
			if (GetClipboardSequenceNumber() != seq)
			{
				break;
			}
			await Task.Delay(25);
		}
		string text = null;
		if (GetClipboardSequenceNumber() != seq)
		{
			await Task.Delay(40);
			for (int i = 0; i < 5; i++)
			{
				if (text != null)
				{
					break;
				}
				try
				{
					text = (Clipboard.ContainsText() ? Clipboard.GetText() : "");
				}
				catch (ExternalException)
				{
					await Task.Delay(60);
				}
			}
			if (old != null)
			{
				Put(old);
			}
		}
		if (string.IsNullOrWhiteSpace(text) && GetClipboardSequenceNumber() == seq && Elevated.ForegroundIsAdmin())
		{
			Hub.Island?.ShowActivity("", "#FF9F0A", Loc.T("Окно запущено от администратора"), Loc.T("Скопируйте текст сами, потом нажмите") + " " + Hotkeys.Text(key), null, 3.5, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			return null;
		}
		return text?.Trim() ?? "";
	}

	public static async void Run()
	{
		int num = Hotkeys.MainVk("translate");
		if (AltGrChar((num == 0) ? 67 : num) || _busy || !Pro.Require("Быстрый перевод"))
		{
			return;
		}
		_busy = true;
		try
		{
			string text = await GrabSelected("translate", 48);
			if (text == null)
			{
				return;
			}
			if (string.IsNullOrWhiteSpace(text))
			{
				Hub.Island?.ShowActivity("\ue8c1", "#0A84FF", Loc.T("Сначала выделите текст"), Loc.T("Потом нажмите") + " " + HotkeyText, null, 2.6, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
				return;
			}
			text = text.Trim();
			if (text.Length > 4000)
			{
				text = text.Substring(0, 4000);
			}
			Hub.Island?.ShowActivity("\ue8c1", "#0A84FF", Loc.T("Перевожу…"), Loc.Raw(Short(text, 60)), null, 10.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
			string text3;
			try
			{
				text3 = (await TextTools.Translate(text))?.Trim();
			}
			catch (Exception ex)
			{
				Log.Write(ex);
				Hub.Island?.ShowActivity("\ue8c1", "#FF453A", Loc.T("Нет связи с переводчиком"), Loc.T("Проверьте интернет"), null, 3.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
				return;
			}
			if (!string.IsNullOrEmpty(text3))
			{
				Show(text, text3);
			}
		}
		catch (Exception ex2)
		{
			Log.Write(ex2);
		}
		finally
		{
			_busy = false;
		}
	}

	public static async void Debug(string text)
	{
		try
		{
			string text2 = await TextTools.Translate(text);
			Log.Write("quick translate test: " + text2);
			Show(text, text2);
		}
		catch (Exception ex)
		{
			Log.Write(ex);
		}
	}

	private static void Show(string text, string tr)
	{
		IslandWindow island = Hub.Island;
		if (island == null)
		{
			return;
		}
		if (tr.Length > 90 && !island.InGame)
		{
			OpenFull();
			return;
		}
		double seconds = Math.Clamp(4.0 + (double)tr.Length / 12.0, 4.0, 12.0);
		island.ShowActivity("\ue8c1", "#0A84FF", Loc.Raw(Short(tr, 90)), Loc.Raw(Short(text, 70)), island.InGame ? null : new Action(OpenFull), seconds, force: true, null, eyes: false, null, round: false, claude: false, new(string, Action, bool)[1] { (Loc.T("Копировать"), delegate
		{
			Restore(tr, remember: true);
		}, false) }, startled: false, urgent: true);
		void OpenFull()
		{
			island.OcrP.SetText(text);
			island.Expand(island.OcrP);
			island.OcrP.ShowTranslation();
		}
	}

	private static DataObject Snapshot()
	{
		string[] array = new string[4] { "ExcludeClipboardContentFromMonitorProcessing", "Clipboard Viewer Ignore", "CanIncludeInClipboardHistory", "CanUploadToCloudClipboard" };
		try
		{
			DataObject dataObject = new DataObject();
			bool flag = false;
			string[] array2 = new string[3]
			{
				DataFormats.UnicodeText,
				DataFormats.Html,
				DataFormats.Rtf
			};
			foreach (string format in array2)
			{
				if (Clipboard.ContainsData(format) && Clipboard.GetData(format) is string data)
				{
					dataObject.SetData(format, data);
					flag = true;
				}
			}
			if (Clipboard.ContainsFileDropList())
			{
				dataObject.SetFileDropList(Clipboard.GetFileDropList());
				flag = true;
				if (Clipboard.GetData("Preferred DropEffect") is MemoryStream memoryStream)
				{
					dataObject.SetData("Preferred DropEffect", new MemoryStream(memoryStream.ToArray()));
				}
			}
			if (Clipboard.GetData("PNG") is MemoryStream memoryStream2)
			{
				dataObject.SetData("PNG", new MemoryStream(memoryStream2.ToArray()));
				flag = true;
			}
			if (Clipboard.ContainsImage())
			{
				BitmapSource image = Clipboard.GetImage();
				if (image != null)
				{
					dataObject.SetImage(image);
					flag = true;
				}
			}
			array2 = array;
			foreach (string format2 in array2)
			{
				if (flag && Clipboard.ContainsData(format2))
				{
					dataObject.SetData(format2, (Clipboard.GetData(format2) is MemoryStream memoryStream3) ? new MemoryStream(memoryStream3.ToArray()) : new MemoryStream(new byte[4]));
				}
			}
			return flag ? dataObject : null;
		}
		catch (Exception ex)
		{
			Log.Write("translate clip: " + ex.Message);
			return null;
		}
	}

	private static void Put(DataObject d)
	{
		Hub.Clipboard.Quiet(1500);
		for (int i = 0; i < 6; i++)
		{
			try
			{
				Clipboard.SetDataObject(d, copy: true);
				break;
			}
			catch (ExternalException)
			{
				Thread.Sleep(60);
			}
		}
	}

	private static void Restore(string t, bool remember = false)
	{
		if (!remember)
		{
			Hub.Clipboard.Quiet(1500);
		}
		if (remember)
		{
			Hub.Clipboard.SetText(t);
			return;
		}
		for (int i = 0; i < 6; i++)
		{
			try
			{
				Clipboard.SetDataObject(t, copy: true);
				break;
			}
			catch (ExternalException)
			{
				Thread.Sleep(60);
			}
		}
	}

	private static string Short(string t, int n)
	{
		t = (t ?? "").Replace("\r", " ").Replace("\n", " ");
		if (t.Length <= n)
		{
			return t;
		}
		return t.Substring(0, n) + "…";
	}
}
