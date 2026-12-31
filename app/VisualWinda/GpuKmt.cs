using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace VisualWinda;

public static class GpuKmt
{
	private struct ENUM2
	{
		public uint NumAdapters;

		public IntPtr pAdapters;
	}

	private struct ADAPTERINFO
	{
		public uint hAdapter;

		public uint LuidLow;

		public int LuidHigh;

		public uint NumOfSources;

		public int Precise;
	}

	private sealed class Adapter
	{
		public uint Low;

		public int High;

		public int Nodes;

		public long[] Prev;
	}

	private const int Size = 808;

	private const int OffLuid = 4;

	private const int OffResult = 24;

	private const int OffNodeId = 800;

	private const int TypeAdapter = 0;

	private const int TypeNode = 5;

	private static List<Adapter> _list;

	private static long _prevTicks;

	[DllImport("gdi32.dll")]
	private static extern int D3DKMTEnumAdapters2(ref ENUM2 e);

	[DllImport("gdi32.dll")]
	private static extern int D3DKMTCloseAdapter(ref uint h);

	[DllImport("gdi32.dll")]
	private static extern int D3DKMTQueryStatistics(IntPtr p);

	public static bool Available()
	{
		try
		{
			Init();
			return _list.Count > 0;
		}
		catch (Exception ex)
		{
			Log.Write("gpu kmt: " + ex.Message);
			return false;
		}
	}

	private static void Init()
	{
		if (_list != null)
		{
			return;
		}
		_list = new List<Adapter>();
		ENUM2 e = default(ENUM2);
		if (D3DKMTEnumAdapters2(ref e) != 0 || e.NumAdapters == 0)
		{
			return;
		}
		int num = Marshal.SizeOf<ADAPTERINFO>();
		nint num2 = Marshal.AllocHGlobal(num * (int)e.NumAdapters);
		try
		{
			e.pAdapters = num2;
			if (D3DKMTEnumAdapters2(ref e) != 0)
			{
				return;
			}
			for (int i = 0; i < e.NumAdapters; i++)
			{
				ADAPTERINFO aDAPTERINFO = Marshal.PtrToStructure<ADAPTERINFO>(num2 + i * num);
				uint h = aDAPTERINFO.hAdapter;
				D3DKMTCloseAdapter(ref h);
				bool ok;
				(int, long) tuple = Query(aDAPTERINFO.LuidLow, aDAPTERINFO.LuidHigh, 0, 0, out ok);
				if (ok)
				{
					var (num3, _) = tuple;
					if (num3 > 0 && num3 <= 64)
					{
						_list.Add(new Adapter
						{
							Low = aDAPTERINFO.LuidLow,
							High = aDAPTERINFO.LuidHigh,
							Nodes = num3,
							Prev = new long[num3]
						});
					}
				}
			}
		}
		finally
		{
			Marshal.FreeHGlobal(num2);
		}
		foreach (Adapter item in _list)
		{
			for (int j = 0; j < item.Nodes; j++)
			{
				item.Prev[j] = Query(item.Low, item.High, 5, j, out var _).running;
			}
		}
		_prevTicks = Stopwatch.GetTimestamp();
	}

	private static (int nodeCount, long running) Query(uint low, int high, int type, int node, out bool ok)
	{
		IntPtr intPtr = Marshal.AllocHGlobal(808);
		try
		{
			for (int i = 0; i < 808; i += 8)
			{
				Marshal.WriteInt64(intPtr, i, 0L);
			}
			Marshal.WriteInt32(intPtr, 0, type);
			Marshal.WriteInt32(intPtr, 4, (int)low);
			Marshal.WriteInt32(intPtr, 8, high);
			Marshal.WriteInt32(intPtr, 800, node);
			ok = D3DKMTQueryStatistics(intPtr) == 0;
			if (!ok)
			{
				return (nodeCount: 0, running: 0L);
			}
			return (nodeCount: Marshal.ReadInt32(intPtr, 28), running: Marshal.ReadInt64(intPtr, 24));
		}
		finally
		{
			Marshal.FreeHGlobal(intPtr);
		}
	}

	public static double Read()
	{
		try
		{
			Init();
			if (_list.Count == 0)
			{
				return -1.0;
			}
			long timestamp = Stopwatch.GetTimestamp();
			double num = (double)(timestamp - _prevTicks) * 10000000.0 / (double)Stopwatch.Frequency;
			_prevTicks = timestamp;
			double num2 = 0.0;
			foreach (Adapter item2 in _list)
			{
				for (int i = 0; i < item2.Nodes; i++)
				{
					bool ok;
					long item = Query(item2.Low, item2.High, 5, i, out ok).running;
					if (ok)
					{
						if (num > 0.0 && item >= item2.Prev[i])
						{
							num2 = Math.Max(num2, (double)(item - item2.Prev[i]) / num * 100.0);
						}
						item2.Prev[i] = item;
					}
				}
			}
			return Math.Clamp(num2, 0.0, 100.0);
		}
		catch
		{
			return -1.0;
		}
	}
}
