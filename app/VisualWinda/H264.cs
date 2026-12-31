using System;
using System.Runtime.InteropServices;

namespace VisualWinda;

public sealed class H264 : IDisposable
{
	private struct OUTINFO
	{
		public uint dwFlags;

		public uint cbSize;

		public uint cbAlignment;
	}

	private struct OUTPUT
	{
		public uint dwStreamID;

		[MarshalAs(UnmanagedType.Interface)]
		public IMFSample pSample;

		public uint dwStatus;

		public IntPtr pEvents;
	}

	[ComImport]
	[Guid("901db4c7-31ce-41a2-85dc-8fa0bf41b8da")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface ICodecAPI
	{
		void IsSupported();

		void IsModifiable();

		void GetParameterRange();

		void GetParameterValues();

		void GetDefaultValue();

		void GetValue();

		[PreserveSig]
		int SetValue([In] ref Guid api, [In][MarshalAs(UnmanagedType.Struct)] ref object v);
	}

	[ComImport]
	[Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IMFMediaType
	{
		void GetItem();

		void GetItemType();

		void CompareItem();

		void Compare();

		[PreserveSig]
		int GetUINT32([In][MarshalAs(UnmanagedType.LPStruct)] Guid k, out uint v);

		void GetUINT64();

		void GetDouble();

		void GetGUID();

		void GetStringLength();

		void GetString();

		void GetAllocatedString();

		void GetBlobSize();

		void GetBlob();

		void GetAllocatedBlob();

		void GetUnknown();

		void SetItem();

		void DeleteItem();

		void DeleteAllItems();

		void SetUINT32([In][MarshalAs(UnmanagedType.LPStruct)] Guid k, uint v);

		void SetUINT64([In][MarshalAs(UnmanagedType.LPStruct)] Guid k, ulong v);

		void SetDouble();

		void SetGUID([In][MarshalAs(UnmanagedType.LPStruct)] Guid k, [In][MarshalAs(UnmanagedType.LPStruct)] Guid v);

		void SetString();

		void SetBlob();

		void SetUnknown();

		void LockStore();

		void UnlockStore();

		void GetCount();

		void GetItemByIndex();

		void CopyAllItems();

		void GetMajorType();

		void IsCompressedFormat();

		void IsEqual();

		void GetRepresentation();

		void FreeRepresentation();
	}

	[ComImport]
	[Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IMFSample
	{
		void GetItem();

		void GetItemType();

		void CompareItem();

		void Compare();

		[PreserveSig]
		int GetUINT32([In][MarshalAs(UnmanagedType.LPStruct)] Guid k, out uint v);

		void GetUINT64();

		void GetDouble();

		void GetGUID();

		void GetStringLength();

		void GetString();

		void GetAllocatedString();

		void GetBlobSize();

		void GetBlob();

		void GetAllocatedBlob();

		void GetUnknown();

		void SetItem();

		void DeleteItem();

		void DeleteAllItems();

		void SetUINT32();

		void SetUINT64();

		void SetDouble();

		void SetGUID();

		void SetString();

		void SetBlob();

		void SetUnknown();

		void LockStore();

		void UnlockStore();

		void GetCount();

		void GetItemByIndex();

		void CopyAllItems();

		void GetSampleFlags();

		void SetSampleFlags();

		void GetSampleTime();

		void SetSampleTime(long t);

		void GetSampleDuration();

		void SetSampleDuration(long t);

		void GetBufferCount();

		void GetBufferByIndex();

		[PreserveSig]
		int ConvertToContiguousBuffer(out IMFMediaBuffer b);

		void AddBuffer(IMFMediaBuffer b);

		void RemoveBufferByIndex();

		void RemoveAllBuffers();

		void GetTotalLength();

		void CopyToBuffer();
	}

	[ComImport]
	[Guid("045FA593-8799-42b8-BC8D-8968C6453507")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IMFMediaBuffer
	{
		[PreserveSig]
		int Lock(out IntPtr p, out int max, out int len);

		void Unlock();

		void GetCurrentLength();

		void SetCurrentLength(int len);

		void GetMaxLength();
	}

	[ComImport]
	[Guid("bf94c121-5b05-4e6f-8000-ba598961414d")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IMFTransform
	{
		void GetStreamLimits();

		void GetStreamCount();

		void GetStreamIDs();

		void GetInputStreamInfo();

		[PreserveSig]
		int GetOutputStreamInfo(uint id, out OUTINFO i);

		void GetAttributes();

		void GetInputStreamAttributes();

		void GetOutputStreamAttributes();

		void DeleteInputStream();

		void AddInputStreams();

		void GetInputAvailableType();

		void GetOutputAvailableType();

		[PreserveSig]
		int SetInputType(uint id, IMFMediaType t, uint flags);

		[PreserveSig]
		int SetOutputType(uint id, IMFMediaType t, uint flags);

		void GetInputCurrentType();

		void GetOutputCurrentType();

		void GetInputStatus();

		void GetOutputStatus();

		void SetOutputBounds();

		void ProcessEvent();

		[PreserveSig]
		int ProcessMessage(uint msg, IntPtr p);

		[PreserveSig]
		int ProcessInput(uint id, IMFSample s, uint flags);

		[PreserveSig]
		int ProcessOutput(uint flags, uint n, [In][Out][MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] OUTPUT[] o, out uint status);
	}

	private readonly IMFTransform _mft;

	private readonly ICodecAPI _api;

	private readonly int _fps;

	private readonly int _outSize;

	private readonly bool _ownOut;

	private long _t;

	private static bool _started;

	private static readonly Guid SubH264 = new Guid("34363248-0000-0010-8000-00AA00389B71");

	private static readonly Guid SubNV12 = new Guid("3231564E-0000-0010-8000-00AA00389B71");

	private static readonly Guid MtMajor = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");

	private static readonly Guid MtSub = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");

	private static readonly Guid MtSize = new Guid("1652c33d-d6b2-4012-b834-72030849a37d");

	private static readonly Guid MtRate = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");

	private static readonly Guid MtAspect = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");

	private static readonly Guid MtInterlace = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");

	private static readonly Guid MtBitrate = new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e");

	private static readonly Guid MtProfile = new Guid("ad76a80b-2d5c-4e0b-b375-64e520137036");

	private static readonly Guid LowLatency = new Guid("9c27891a-ed7a-40e1-88e8-b22727a024ee");

	private static readonly Guid RateMode = new Guid("1c0608e9-370c-4710-8a58-cb6181c42423");

	private static readonly Guid Bitrate = new Guid("f7222374-2144-4815-b550-a37f8e12ee52");

	private static readonly Guid Gop = new Guid("95f31b26-95a4-41aa-9303-246a7fc6eef1");

	private static readonly Guid BFrames = new Guid("8d390aac-dc5c-4200-b57f-814d04babab2");

	private static readonly Guid ForceKey = new Guid("398c1b98-8353-475a-9ef2-8f265d260345");

	public int W { get; }

	public int H { get; }

	public H264(int w, int h, int fps, int bitrate)
	{
		W = w;
		H = h;
		_fps = fps;
		if (!_started)
		{
			Check(MFStartup(131184u, 1u));
			_started = true;
		}
		_mft = (IMFTransform)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("6CA50344-051A-4DED-9779-A43305165E35"), throwOnError: true));
		_api = _mft as ICodecAPI;
		Set(LowLatency, true);
		Set(RateMode, 0u);
		Set(Bitrate, (uint)bitrate);
		Set(Gop, (uint)(fps * 4));
		Set(BFrames, 0u);
		IMFMediaType iMFMediaType = NewType(SubH264, w, h, fps);
		iMFMediaType.SetUINT32(MtBitrate, (uint)bitrate);
		iMFMediaType.SetUINT32(MtProfile, 77u);
		Check(_mft.SetOutputType(0u, iMFMediaType, 0u));
		Check(_mft.SetInputType(0u, NewType(SubNV12, w, h, fps), 0u));
		Marshal.ReleaseComObject(iMFMediaType);
		Check(_mft.GetOutputStreamInfo(0u, out var i));
		_ownOut = (i.dwFlags & 0x100) != 0;
		_outSize = Math.Max((int)i.cbSize, w * h);
		_mft.ProcessMessage(268435456u, IntPtr.Zero);
		_mft.ProcessMessage(268435459u, IntPtr.Zero);
	}

	public void SetBitrate(int bps)
	{
		Set(Bitrate, (uint)bps);
	}

	public byte[] Encode(byte[] nv12, bool key, out bool isKey)
	{
		isKey = false;
		if (key)
		{
			Set(ForceKey, 1u);
		}
		Check(MFCreateMemoryBuffer(nv12.Length, out var b));
		Check(MFCreateSample(out var s));
		int len;
		try
		{
			Check(b.Lock(out var p, out var _, out len));
			Marshal.Copy(nv12, 0, p, nv12.Length);
			b.Unlock();
			b.SetCurrentLength(nv12.Length);
			s.AddBuffer(b);
			long num = 10000000L / (long)_fps;
			s.SetSampleTime(_t);
			s.SetSampleDuration(num);
			_t += num;
			Check(_mft.ProcessInput(0u, s, 0u));
		}
		finally
		{
			Marshal.ReleaseComObject(s);
			Marshal.ReleaseComObject(b);
		}
		byte[] array = null;
		while (true)
		{
			IMFSample s2 = null;
			IMFMediaBuffer b2 = null;
			if (!_ownOut)
			{
				Check(MFCreateSample(out s2));
				Check(MFCreateMemoryBuffer(_outSize, out b2));
				s2.AddBuffer(b2);
			}
			OUTPUT[] array2 = new OUTPUT[1]
			{
				new OUTPUT
				{
					pSample = s2
				}
			};
			uint status;
			int num2 = _mft.ProcessOutput(0u, 1u, array2, out status);
			try
			{
				if (num2 == -1072861838)
				{
					return array;
				}
				Check(num2);
				IMFSample pSample = array2[0].pSample;
				if (pSample == null)
				{
					return array;
				}
				Check(pSample.ConvertToContiguousBuffer(out var b3));
				Check(b3.Lock(out var p2, out len, out var len2));
				int num3 = ((array != null) ? array.Length : 0);
				Array.Resize(ref array, num3 + len2);
				Marshal.Copy(p2, array, num3, len2);
				b3.Unlock();
				Marshal.ReleaseComObject(b3);
				isKey |= HasIdr(array, num3);
				if (_ownOut)
				{
					Marshal.ReleaseComObject(pSample);
				}
			}
			finally
			{
				if (s2 != null)
				{
					Marshal.FinalReleaseComObject(s2);
				}
				if (b2 != null)
				{
					Marshal.ReleaseComObject(b2);
				}
			}
		}
	}

	private static bool HasIdr(byte[] d, int from)
	{
		for (int i = from; i + 3 < d.Length; i++)
		{
			if (d[i] == 0 && d[i + 1] == 0 && d[i + 2] == 1)
			{
				switch (d[i + 3] & 0x1F)
				{
				case 5:
					return true;
				case 1:
					return false;
				}
				i += 2;
			}
		}
		return false;
	}

	public void Dispose()
	{
		try
		{
			_mft.ProcessMessage(268435457u, IntPtr.Zero);
		}
		catch
		{
		}
		try
		{
			Marshal.FinalReleaseComObject(_mft);
		}
		catch
		{
		}
	}

	private static IMFMediaType NewType(Guid sub, int w, int h, int fps)
	{
		Check(MFCreateMediaType(out var t));
		Guid v = new Guid("73646976-0000-0010-8000-00AA00389B71");
		t.SetGUID(MtMajor, v);
		t.SetGUID(MtSub, sub);
		t.SetUINT64(MtSize, (ulong)(((long)w << 32) | (uint)h));
		t.SetUINT64(MtRate, (ulong)(((long)fps << 32) | 1));
		t.SetUINT64(MtAspect, 4294967297uL);
		t.SetUINT32(MtInterlace, 2u);
		return t;
	}

	private void Set(Guid id, object v)
	{
		try
		{
			_api?.SetValue(ref id, ref v);
		}
		catch
		{
		}
	}

	private static void Check(int hr)
	{
		if (hr < 0)
		{
			Marshal.ThrowExceptionForHR(hr);
		}
	}

	[DllImport("mfplat.dll")]
	private static extern int MFStartup(uint ver, uint flags);

	[DllImport("mfplat.dll")]
	private static extern int MFCreateMediaType(out IMFMediaType t);

	[DllImport("mfplat.dll")]
	private static extern int MFCreateSample(out IMFSample s);

	[DllImport("mfplat.dll")]
	private static extern int MFCreateMemoryBuffer(int size, out IMFMediaBuffer b);
}
