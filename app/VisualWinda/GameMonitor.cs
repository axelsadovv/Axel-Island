using System;
using System.Diagnostics;
using System.Security.Principal;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;

namespace VisualWinda;

public sealed class GameMonitor
{
	private static readonly Guid Dxgi = new Guid("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");

	private static readonly Guid D3D9 = new Guid("783ACA0A-790E-4D7F-8451-AA850511C6B9");

	private TraceEventSession _session;

	private int _pid;

	private readonly FrameRate _rate = new FrameRate();

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(1L)
	};

	public bool Active { get; private set; }

	public string Game { get; private set; }

	public int? Fps { get; private set; }

	public static bool IsAdmin
	{
		get
		{
			try
			{
				return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
			}
			catch
			{
				return false;
			}
		}
	}

	public event Action Changed;

	public GameMonitor()
	{
		_t.Tick += delegate
		{
			if (_session != null)
			{
				Fps = _rate.Now((double)Stopwatch.GetTimestamp() * 1000.0 / (double)Stopwatch.Frequency);
			}
			this.Changed?.Invoke();
		};
	}

	public void Start(int pid, string name)
	{
		if (!Active || pid != _pid)
		{
			Stop();
			_pid = pid;
			Game = name;
			Active = true;
			Fps = null;
			_rate.Reset();
			Hub.Stats.Acquire();
			if (IsAdmin)
			{
				StartEtw();
			}
			_t.Start();
			this.Changed?.Invoke();
		}
	}

	private void StartEtw()
	{
		try
		{
			TraceEventSession s = new TraceEventSession("VisualWinda-FPS")
			{
				StopOnDispose = true
			};
			s.EnableProvider(Dxgi, TraceEventLevel.Informational, ulong.MaxValue);
			s.EnableProvider(D3D9, TraceEventLevel.Informational, ulong.MaxValue);
			s.Source.AllEvents += delegate(TraceEvent e)
			{
				if (e.ProcessID == _pid)
				{
					int iD = (int)e.ID;
					bool flag = e.ProviderGuid == Dxgi && (iD == 42 || iD == 55);
					bool flag2 = e.ProviderGuid == D3D9 && iD == 1;
					if (flag || flag2)
					{
						uint num = 0u;
						try
						{
							num = Convert.ToUInt32(e.PayloadByName("Flags") ?? ((object)0u));
						}
						catch
						{
						}
						if ((num & 1) == 0)
						{
							ulong chain = 0uL;
							try
							{
								chain = Convert.ToUInt64(e.PayloadByName(flag ? "pIDXGISwapChain" : "pSwapchain") ?? ((object)0uL));
							}
							catch
							{
							}
							double num2 = (double)Stopwatch.GetTimestamp() * 1000.0 / (double)Stopwatch.Frequency;
							double num3 = (double)e.TimeStampQPC * 1000.0 / (double)Stopwatch.Frequency;
							if (Math.Abs(num2 - num3) > 30000.0)
							{
								num3 = num2 - (DateTime.Now - e.TimeStamp).TotalMilliseconds;
							}
							_rate.Add(chain, num3);
						}
					}
				}
			};
			_session = s;
			Task.Run(delegate
			{
				try
				{
					s.Source.Process();
				}
				catch
				{
				}
			});
		}
		catch (Exception ex)
		{
			Log.Write("fps: " + ex.Message);
			_session = null;
		}
	}

	public void Stop()
	{
		if (Active)
		{
			Active = false;
			_t.Stop();
			try
			{
				_session?.Dispose();
			}
			catch
			{
			}
			_session = null;
			string text = _rate.Summary();
			if (text != null)
			{
				Log.Write("fps: " + Game + ": " + text);
			}
			Fps = null;
			Hub.Stats.Release();
			this.Changed?.Invoke();
		}
	}

	public static void RestartAsAdmin()
	{
		try
		{
			Elevated.EnableAndRestart();
		}
		catch (Exception ex)
		{
			Log.Write("runas: " + ex.Message);
		}
	}
}
