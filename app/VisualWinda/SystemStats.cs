using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace VisualWinda;

public sealed class SystemStats
{
	private struct FILETIME
	{
		public uint Low;

		public uint High;
	}

	private struct MEMORYSTATUSEX
	{
		public uint dwLength;

		public uint dwMemoryLoad;

		public ulong ullTotalPhys;

		public ulong ullAvailPhys;

		public ulong ullTotalPageFile;

		public ulong ullAvailPageFile;

		public ulong ullTotalVirtual;

		public ulong ullAvailVirtual;

		public ulong ullAvailExtendedVirtual;
	}

	private readonly DispatcherTimer _t = new DispatcherTimer
	{
		Interval = Perf.Slow(TimeSpan.FromSeconds(1L))
	};

	private long _idle;

	private long _kernel;

	private long _user;

	private int _users;

	private List<PerformanceCounter> _gpu = new List<PerformanceCounter>();

	private DateTime _gpuListAt = DateTime.MinValue;

	private bool _busy;

	public static string GameLoad;

	private int _gpuTick;

	private bool _useKmt;

	private bool _kmtLogged;

	public double Cpu { get; private set; }

	public double Gpu { get; private set; } = -1.0;


	public double RamUsedGb { get; private set; }

	public double RamTotalGb { get; private set; }

	public event Action Changed;

	[DllImport("kernel32.dll")]
	private static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

	[DllImport("kernel32.dll")]
	private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);

	public SystemStats()
	{
		_t.Tick += async delegate
		{
			await Sample();
		};
	}

	public void Acquire()
	{
		_users++;
		if (_users == 1)
		{
			Sample();
			_t.Start();
		}
	}

	public void Release()
	{
		_users = Math.Max(0, _users - 1);
		if (_users == 0)
		{
			_t.Stop();
		}
	}

	private static long L(FILETIME f)
	{
		return (long)(((ulong)f.High << 32) | f.Low);
	}

	private async Task Sample()
	{
		if (_busy)
		{
			return;
		}
		_busy = true;
		try
		{
			if (GetSystemTimes(out var idle, out var kernel, out var user))
			{
				long num = L(idle);
				long num2 = L(kernel);
				long num3 = L(user);
				if (_kernel != 0L)
				{
					long num4 = num - _idle;
					long num5 = num2 - _kernel;
					long num6 = num3 - _user;
					long num7 = num5 + num6;
					if (num7 > 0)
					{
						Cpu = Math.Clamp(100.0 * (double)(num7 - num4) / (double)num7, 0.0, 100.0);
					}
				}
				_idle = num;
				_kernel = num2;
				_user = num3;
			}
			MEMORYSTATUSEX mEMORYSTATUSEX = default(MEMORYSTATUSEX);
			mEMORYSTATUSEX.dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>();
			MEMORYSTATUSEX m = mEMORYSTATUSEX;
			if (GlobalMemoryStatusEx(ref m))
			{
				RamTotalGb = (double)m.ullTotalPhys / 1024.0 / 1024.0 / 1024.0;
				RamUsedGb = (double)(m.ullTotalPhys - m.ullAvailPhys) / 1024.0 / 1024.0 / 1024.0;
			}
			Gpu = await Task.Run((Func<double>)ReadGpu);
		}
		catch (Exception ex)
		{
			Log.Write("stats: " + ex.Message);
		}
		_busy = false;
		this.Changed?.Invoke();
	}

	private double ReadGpu()
	{
		if (GameLoad == "none")
		{
			return -1.0;
		}
		if (GameLoad == "light" && (_gpu.Count > 0 || _useKmt) && ++_gpuTick % 3 != 0)
		{
			return Gpu;
		}
		if (_useKmt)
		{
			return GpuKmt.Read();
		}
		try
		{
			if ((DateTime.Now - _gpuListAt).TotalSeconds > (double)((GameLoad == "light") ? 60 : 20))
			{
				foreach (PerformanceCounter item in _gpu)
				{
					item.Dispose();
				}
				_gpu = (from n in new PerformanceCounterCategory("GPU Engine").GetInstanceNames()
					where n.EndsWith("engtype_3D", StringComparison.OrdinalIgnoreCase) || n.Contains("engtype_Graphics", StringComparison.OrdinalIgnoreCase)
					select new PerformanceCounter("GPU Engine", "Utilization Percentage", n, readOnly: true)).ToList();
				foreach (PerformanceCounter item2 in _gpu)
				{
					try
					{
						item2.NextValue();
					}
					catch
					{
					}
				}
				_gpuListAt = DateTime.Now;
				if (_gpu.Count == 0)
				{
					throw new Exception("no 3D engine counters");
				}
				return Gpu;
			}
			double num = 0.0;
			foreach (PerformanceCounter item3 in _gpu)
			{
				try
				{
					num += (double)item3.NextValue();
				}
				catch
				{
				}
			}
			return Math.Clamp(num, 0.0, 100.0);
		}
		catch (Exception ex)
		{
			_useKmt = GpuKmt.Available();
			if (!_kmtLogged)
			{
				_kmtLogged = true;
				Log.Write("gpu counters failed: " + ex.Message + (_useKmt ? " → reading driver directly" : " → no gpu load"));
			}
			return _useKmt ? GpuKmt.Read() : (-1.0);
		}
	}
}
