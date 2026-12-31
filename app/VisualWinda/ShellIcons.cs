using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VisualWinda;

public static class ShellIcons
{
	[ComImport]
	[Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IShellItemImageFactory
	{
		[PreserveSig]
		int GetImage(SIZE size, int flags, out IntPtr phbm);
	}

	private struct SIZE
	{
		public int cx;

		public int cy;
	}

	private struct BITMAPINFOHEADER
	{
		public int biSize;

		public int biWidth;

		public int biHeight;

		public short biPlanes;

		public short biBitCount;

		public int biCompression;

		public int biSizeImage;

		public int biXPelsPerMeter;

		public int biYPelsPerMeter;

		public int biClrUsed;

		public int biClrImportant;
	}

	private struct DIBSECTION
	{
		public int bmType;

		public int bmWidth;

		public int bmHeight;

		public int bmWidthBytes;

		public short bmPlanes;

		public short bmBitsPixel;

		public IntPtr bmBits;

		public BITMAPINFOHEADER dsBmih;

		public int f1;

		public int f2;

		public int f3;

		public IntPtr dshSection;

		public int dsOffset;
	}

	private static int _iconErr;

	[DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
	private static extern void SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory ppv);

	[DllImport("gdi32.dll")]
	private static extern bool DeleteObject(IntPtr h);

	[DllImport("gdi32.dll")]
	private static extern int GetObject(IntPtr h, int size, ref DIBSECTION ds);

	private static ImageSource FromHBitmap(IntPtr h)
	{
		DIBSECTION ds = default(DIBSECTION);
		if (GetObject(h, Marshal.SizeOf<DIBSECTION>(), ref ds) == 0 || ds.bmBits == IntPtr.Zero || ds.bmBitsPixel != 32)
		{
			BitmapSource bitmapSource = Imaging.CreateBitmapSourceFromHBitmap(h, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
			bitmapSource.Freeze();
			return bitmapSource;
		}
		int bmWidth = ds.bmWidth;
		int num = Math.Abs(ds.bmHeight);
		int num2 = Math.Abs(ds.bmWidthBytes);
		byte[] array = new byte[num2 * num];
		Marshal.Copy(ds.bmBits, array, 0, array.Length);
		if (ds.dsBmih.biHeight > 0)
		{
			byte[] array2 = new byte[num2];
			for (int i = 0; i < num / 2; i++)
			{
				Buffer.BlockCopy(array, i * num2, array2, 0, num2);
				Buffer.BlockCopy(array, (num - 1 - i) * num2, array, i * num2, num2);
				Buffer.BlockCopy(array2, 0, array, (num - 1 - i) * num2, num2);
			}
		}
		bool flag = false;
		for (int j = 3; j < array.Length; j += 4)
		{
			if (array[j] != 0)
			{
				flag = true;
				break;
			}
		}
		BitmapSource bitmapSource2 = BitmapSource.Create(bmWidth, num, 96.0, 96.0, flag ? PixelFormats.Pbgra32 : PixelFormats.Bgr32, null, array, num2);
		bitmapSource2.Freeze();
		return bitmapSource2;
	}

	public static ImageSource Get(string parsingName, int size = 64)
	{
		IntPtr phbm = IntPtr.Zero;
		try
		{
			Guid riid = typeof(IShellItemImageFactory).GUID;
			SHCreateItemFromParsingName(parsingName, IntPtr.Zero, ref riid, out var ppv);
			if (ppv.GetImage(new SIZE
			{
				cx = size,
				cy = size
			}, 5, out phbm) != 0 || phbm == IntPtr.Zero)
			{
				return null;
			}
			return FromHBitmap(phbm);
		}
		catch (Exception ex)
		{
			if (_iconErr++ < 3)
			{
				Log.Write("shell icon " + parsingName + ": " + ex.GetType().Name + " " + ex.Message);
			}
			return null;
		}
		finally
		{
			if (phbm != IntPtr.Zero)
			{
				DeleteObject(phbm);
			}
		}
	}

	public static List<AppEntry> AppsFolder()
	{
		List<AppEntry> res = new List<AppEntry>();
		Thread thread = new Thread((ThreadStart)delegate
		{
			try
			{
				dynamic val = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
				dynamic val2 = val.NameSpace("shell:AppsFolder");
				foreach (dynamic item in val2.Items())
				{
					string text = item.Name;
					string text2 = item.Path;
					if (!string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(text2))
					{
						res.Add(new AppEntry
						{
							Name = text,
							Path = "shell:AppsFolder\\" + text2
						});
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("apps: " + ex.Message);
			}
		});
		thread.SetApartmentState(ApartmentState.STA);
		thread.IsBackground = true;
		thread.Start();
		thread.Join(10000);
		return res;
	}
}
