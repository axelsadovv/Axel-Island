using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace VisualWinda;

public sealed class ScreenGrab : IDisposable
{
	private struct BITMAPINFO
	{
		public int size;

		public int w;

		public int h;

		public short planes;

		public short bpp;

		public int comp;

		public int img;

		public int xp;

		public int yp;

		public int used;

		public int imp;

		public int c0;
	}

	private struct CURSORINFO
	{
		public int size;

		public int flags;

		public IntPtr cur;

		public int x;

		public int y;
	}

	private struct ICONINFO
	{
		public bool icon;

		public int x;

		public int y;

		public IntPtr mask;

		public IntPtr color;
	}

	private readonly Rectangle _r;

	private readonly IntPtr _screen;

	private readonly IntPtr _dc;

	private readonly IntPtr _bmp;

	private readonly IntPtr _old;

	private readonly IntPtr _bits;

	private readonly byte[] _rgb;

	private readonly byte[] _prev;

	public readonly byte[] Nv12;

	public int W { get; }

	public int H { get; }

	public ScreenGrab(Rectangle screen, int maxW)
	{
		_r = screen;
		double num = Math.Min(1.0, (double)maxW / (double)Math.Max(screen.Width, screen.Height));
		W = Math.Max(16, (int)((double)screen.Width * num) & -2);
		H = Math.Max(16, (int)((double)screen.Height * num) & -2);
		_screen = GetDC(IntPtr.Zero);
		_dc = CreateCompatibleDC(_screen);
		BITMAPINFO bi = new BITMAPINFO
		{
			size = 40,
			w = W,
			h = -H,
			planes = 1,
			bpp = 32
		};
		_bmp = CreateDIBSection(_dc, ref bi, 0u, out _bits, IntPtr.Zero, 0u);
		if (_bmp == IntPtr.Zero)
		{
			throw new InvalidOperationException("нет памяти под кадр");
		}
		_old = SelectObject(_dc, _bmp);
		SetStretchBltMode(_dc, (W == screen.Width) ? 3 : 4);
		SetBrushOrgEx(_dc, 0, 0, IntPtr.Zero);
		_rgb = new byte[W * H * 4];
		_prev = new byte[W * H * 4];
		Nv12 = new byte[W * H * 3 / 2];
	}

	public bool Take(out bool changed)
	{
		changed = false;
		if (!((W == _r.Width && H == _r.Height) ? BitBlt(_dc, 0, 0, W, H, _screen, _r.X, _r.Y, 13369376u) : StretchBlt(_dc, 0, 0, W, H, _screen, _r.X, _r.Y, _r.Width, _r.Height, 13369376u)))
		{
			return false;
		}
		Cursor();
		GdiFlush();
		Marshal.Copy(_bits, _rgb, 0, _rgb.Length);
		changed = !((ReadOnlySpan<byte>)_rgb.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)_prev);
		if (changed)
		{
			Buffer.BlockCopy(_rgb, 0, _prev, 0, _rgb.Length);
			ToNv12(_rgb, Nv12, W, H);
		}
		return true;
	}

	public Bitmap Copy()
	{
		using Bitmap bitmap = new Bitmap(W, H, W * 4, PixelFormat.Format32bppRgb, _bits);
		return bitmap.Clone(new Rectangle(0, 0, W, H), PixelFormat.Format24bppRgb);
	}

	private void Cursor()
	{
		CURSORINFO cURSORINFO = default(CURSORINFO);
		cURSORINFO.size = Marshal.SizeOf<CURSORINFO>();
		CURSORINFO c = cURSORINFO;
		if (!GetCursorInfo(ref c) || (c.flags & 1) == 0 || !_r.Contains(c.x, c.y))
		{
			return;
		}
		int num = 0;
		int num2 = 0;
		if (GetIconInfo(c.cur, out var i))
		{
			num = i.x;
			num2 = i.y;
			DeleteObject(i.mask);
			if (i.color != IntPtr.Zero)
			{
				DeleteObject(i.color);
			}
		}
		double num3 = (double)W / (double)_r.Width;
		DrawIconEx(_dc, (int)((double)(c.x - _r.X - num) * num3), (int)((double)(c.y - _r.Y - num2) * num3), c.cur, 0, 0, 0u, IntPtr.Zero, 3u);
	}

	public static void ToNv12(byte[] s, byte[] d, int w, int h)
	{
		int uv = w * h;
		Parallel.For(0, h / 2, new ParallelOptions
		{
			MaxDegreeOfParallelism = 4
		}, delegate(int j)
		{
			ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(s, j * 2 * w * 4, w * 4);
			ReadOnlySpan<byte> readOnlySpan2 = new ReadOnlySpan<byte>(s, (j * 2 + 1) * w * 4, w * 4);
			Span<byte> span = new Span<byte>(d, j * 2 * w, w);
			Span<byte> span2 = new Span<byte>(d, (j * 2 + 1) * w, w);
			Span<byte> span3 = new Span<byte>(d, uv + j * w, w);
			int num = 0;
			int num2 = 0;
			while (num + 1 < w)
			{
				int num3 = readOnlySpan[num2];
				int num4 = readOnlySpan[num2 + 1];
				int num5 = readOnlySpan[num2 + 2];
				int num6 = readOnlySpan[num2 + 4];
				int num7 = readOnlySpan[num2 + 5];
				int num8 = readOnlySpan[num2 + 6];
				int num9 = readOnlySpan2[num2];
				int num10 = readOnlySpan2[num2 + 1];
				int num11 = readOnlySpan2[num2 + 2];
				int num12 = readOnlySpan2[num2 + 4];
				int num13 = readOnlySpan2[num2 + 5];
				int num14 = readOnlySpan2[num2 + 6];
				span[num] = (byte)(66 * num5 + 129 * num4 + 25 * num3 + 4224 >> 8);
				span[num + 1] = (byte)(66 * num8 + 129 * num7 + 25 * num6 + 4224 >> 8);
				span2[num] = (byte)(66 * num11 + 129 * num10 + 25 * num9 + 4224 >> 8);
				span2[num + 1] = (byte)(66 * num14 + 129 * num13 + 25 * num12 + 4224 >> 8);
				int num15 = num5 + num8 + num11 + num14;
				int num16 = num4 + num7 + num10 + num13;
				int num17 = num3 + num6 + num9 + num12;
				span3[num] = (byte)(-38 * num15 - 74 * num16 + 112 * num17 + 131584 >> 10);
				span3[num + 1] = (byte)(112 * num15 - 94 * num16 - 18 * num17 + 131584 >> 10);
				num += 2;
				num2 += 8;
			}
		});
	}

	public void Dispose()
	{
		SelectObject(_dc, _old);
		DeleteObject(_bmp);
		DeleteDC(_dc);
		ReleaseDC(IntPtr.Zero, _screen);
	}

	[DllImport("user32.dll")]
	private static extern IntPtr GetDC(IntPtr h);

	[DllImport("user32.dll")]
	private static extern int ReleaseDC(IntPtr h, IntPtr dc);

	[DllImport("user32.dll")]
	private static extern bool GetCursorInfo(ref CURSORINFO c);

	[DllImport("user32.dll")]
	private static extern bool GetIconInfo(IntPtr h, out ICONINFO i);

	[DllImport("user32.dll")]
	private static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon, int w, int h, uint step, IntPtr br, uint flags);

	[DllImport("gdi32.dll")]
	private static extern IntPtr CreateCompatibleDC(IntPtr dc);

	[DllImport("gdi32.dll")]
	private static extern bool DeleteDC(IntPtr dc);

	[DllImport("gdi32.dll")]
	private static extern bool DeleteObject(IntPtr o);

	[DllImport("gdi32.dll")]
	private static extern IntPtr SelectObject(IntPtr dc, IntPtr o);

	[DllImport("gdi32.dll")]
	private static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFO bi, uint use, out IntPtr bits, IntPtr sec, uint off);

	[DllImport("gdi32.dll")]
	private static extern int SetStretchBltMode(IntPtr dc, int m);

	[DllImport("gdi32.dll")]
	private static extern bool SetBrushOrgEx(IntPtr dc, int x, int y, IntPtr p);

	[DllImport("gdi32.dll", SetLastError = true)]
	private static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, uint rop);

	[DllImport("gdi32.dll", SetLastError = true)]
	private static extern bool StretchBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, int sw, int sh, uint rop);

	[DllImport("gdi32.dll")]
	private static extern bool GdiFlush();
}
