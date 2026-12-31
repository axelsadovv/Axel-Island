using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Threading;
using System.Windows;

namespace VisualWinda;

public static class Elevated
{
	private const string TaskName = "Visual Winda";

	public static bool TaskExists => Schtasks("/Query /TN \"Visual Winda\"").code == 0;

	[DllImport("kernel32.dll")]
	private static extern uint GetOEMCP();

	private static (int code, string output) Schtasks(string args)
	{
		try
		{
			using Process process = Process.Start(new ProcessStartInfo("schtasks.exe", args)
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			});
			using MemoryStream memoryStream = new MemoryStream();
			process.StandardOutput.BaseStream.CopyTo(memoryStream);
			process.WaitForExit(5000);
			byte[] bytes = memoryStream.ToArray();
			string text = Encoding.UTF8.GetString(bytes);
			try
			{
				Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
				text = text + "\n" + Encoding.GetEncoding((int)GetOEMCP()).GetString(bytes);
			}
			catch
			{
			}
			return (code: process.ExitCode, output: text);
		}
		catch
		{
			return (code: -1, output: "");
		}
	}

	public static bool TaskPointsHere()
	{
		var (num, text) = Schtasks("/Query /TN \"Visual Winda\" /XML");
		if (num != 0 || string.IsNullOrEmpty(text))
		{
			return false;
		}
		string text2 = Environment.ProcessPath ?? "";
		if (!text.Contains(SecurityElement.Escape(text2), StringComparison.OrdinalIgnoreCase))
		{
			return text.Contains(text2, StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static bool RunTask()
	{
		return Schtasks("/Run /TN \"Visual Winda\"").code == 0;
	}

	public static bool WaitForIsland(int ms)
	{
		DateTime dateTime = DateTime.UtcNow.AddMilliseconds(ms);
		while (DateTime.UtcNow < dateTime)
		{
			try
			{
				if (Mutex.TryOpenExisting("VisualWinda.SingleInstance", out Mutex result))
				{
					result.Dispose();
					return true;
				}
			}
			catch (UnauthorizedAccessException)
			{
				return true;
			}
			catch
			{
			}
			Thread.Sleep(250);
		}
		return false;
	}

	public static bool Install(string exe)
	{
		try
		{
			string contents = $"<?xml version=\"1.0\" encoding=\"UTF-16\"?>\n<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\n  <RegistrationInfo><Description>Visual Winda — запуск острова с правами администратора (для FPS в играх)</Description></RegistrationInfo>\n  <Principals><Principal id=\"Author\"><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>\n  <Settings>\n    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>\n    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>\n    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>\n    <AllowStartOnDemand>true</AllowStartOnDemand>\n    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>\n    <Priority>5</Priority>\n  </Settings>\n  <Actions Context=\"Author\"><Exec><Command>{SecurityElement.Escape(exe)}</Command><Arguments>--elevated</Arguments><WorkingDirectory>{SecurityElement.Escape(Path.GetDirectoryName(exe))}</WorkingDirectory></Exec></Actions>\n</Task>";
			string text = Path.Combine(Path.GetTempPath(), "visualwinda-task.xml");
			File.WriteAllText(text, contents, Encoding.Unicode);
			using Process process = Process.Start(new ProcessStartInfo("schtasks.exe", $"/Create /TN \"{"Visual Winda"}\" /XML \"{text}\" /F")
			{
				UseShellExecute = true,
				Verb = "runas",
				WindowStyle = ProcessWindowStyle.Hidden
			});
			process.WaitForExit(30000);
			try
			{
				File.Delete(text);
			}
			catch
			{
			}
			return process.ExitCode == 0;
		}
		catch (Exception ex)
		{
			Log.Write("elevated: " + ex.Message);
			return false;
		}
	}

	[DllImport("kernel32.dll")]
	private static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(IntPtr h);

	[DllImport("advapi32.dll")]
	private static extern bool OpenProcessToken(IntPtr p, uint access, out IntPtr token);

	[DllImport("advapi32.dll")]
	private static extern bool GetTokenInformation(IntPtr token, int cls, out int info, int len, out int ret);

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

	private static bool ProcessIsAdmin(uint pid)
	{
		IntPtr intPtr = OpenProcess(4096u, inherit: false, pid);
		if (intPtr == IntPtr.Zero)
		{
			return false;
		}
		try
		{
			IntPtr token;
			return OpenProcessToken(intPtr, 8u, out token) && Check(token);
		}
		finally
		{
			CloseHandle(intPtr);
		}
		static bool Check(IntPtr t)
		{
			try
			{
				int info;
				int ret;
				return GetTokenInformation(t, 20, out info, 4, out ret) && info != 0;
			}
			finally
			{
				CloseHandle(t);
			}
		}
	}

	public static bool ForegroundIsAdmin()
	{
		try
		{
			GetWindowThreadProcessId(Native.GetForegroundWindow(), out var pid);
			return pid != 0 && ProcessIsAdmin(pid) && !ProcessIsAdmin((uint)Environment.ProcessId);
		}
		catch
		{
			return false;
		}
	}

	public static void Remove(IEnumerable<int> pids = null)
	{
		string text = "schtasks /Delete /TN \"Visual Winda\" /F";
		if (pids != null)
		{
			foreach (int pid in pids)
			{
				text = $"taskkill /F /PID {pid} & " + text;
			}
		}
		try
		{
			Process.Start(new ProcessStartInfo("cmd.exe", "/c " + text)
			{
				UseShellExecute = true,
				Verb = "runas",
				WindowStyle = ProcessWindowStyle.Hidden
			})?.WaitForExit(15000);
		}
		catch
		{
		}
	}

	public static void EnableAndRestart()
	{
		if (!Install(Environment.ProcessPath))
		{
			Hub.Island?.ShowActivity(null, "#FF9F0A", Loc.T("Без разрешения FPS не включить"), Loc.T("Windows не дала права администратора"), null, 4.0, force: true);
			return;
		}
		Process.Start(new ProcessStartInfo("cmd.exe", "/c timeout /t 2 /nobreak >nul & schtasks /Run /TN \"Visual Winda\"")
		{
			CreateNoWindow = true,
			UseShellExecute = false
		});
		((App)Application.Current).Quit();
	}
}
