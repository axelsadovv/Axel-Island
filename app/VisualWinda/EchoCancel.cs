using System;

namespace VisualWinda;

public sealed class EchoCancel
{
	public const int Block = 256;

	private const int N = 512;

	private const int Bins = 257;

	private const int Ch = 2;

	private readonly int _p;

	private const float A2 = 0.999f;

	private const float Leak = 0.0009999871f;

	private readonly float[][] _xr;

	private readonly float[][] _xi;

	private readonly float[][] _wr;

	private readonly float[][] _wi;

	private readonly float[][] _v;

	private readonly float[][] _prev = new float[2][]
	{
		new float[256],
		new float[256]
	};

	private readonly float[] _s = new float[257];

	private readonly float[] _den = new float[257];

	private readonly float[] _re = new float[512];

	private readonly float[] _im = new float[512];

	private readonly float[] _yr = new float[257];

	private readonly float[] _yi = new float[257];

	private int _head;

	private int _fix;

	private int _quiet = 1073741823;

	private double _inPow;

	private double _outPow;

	public static int Fixes = 4;

	private readonly float[] _cos = new float[256];

	private readonly float[] _sin = new float[256];

	public double Removed
	{
		get
		{
			if (!(_outPow > 0.0))
			{
				return 0.0;
			}
			return 10.0 * Math.Log10(_inPow / _outPow);
		}
	}

	public EchoCancel(int parts = 20)
	{
		_p = parts;
		_xr = Make();
		_xi = Make();
		_wr = Make();
		_wi = Make();
		_v = Make(0.1f);
		for (int i = 0; i < 256; i++)
		{
			_cos[i] = (float)Math.Cos(Math.PI * 2.0 * (double)i / 512.0);
			_sin[i] = (float)Math.Sin(Math.PI * 2.0 * (double)i / 512.0);
		}
		float[][] Make(float fill = 0f)
		{
			float[][] array = new float[2 * _p][];
			for (int j = 0; j < array.Length; j++)
			{
				array[j] = new float[257];
				if (fill != 0f)
				{
					Array.Fill(array[j], fill);
				}
			}
			return array;
		}
	}

	public void Process(float[] d, float[] left, float[] right)
	{
		bool flag = false;
		for (int i = 0; i < 256; i++)
		{
			if (flag)
			{
				break;
			}
			flag = Math.Abs(left[i]) > 1E-05f || Math.Abs(right[i]) > 1E-05f;
		}
		_quiet = ((!flag) ? Math.Min(_quiet + 1, 1073741823) : 0);
		if (_quiet > _p + 1)
		{
			return;
		}
		_head = (_head + _p - 1) % _p;
		for (int j = 0; j < 2; j++)
		{
			float[] sourceArray = ((j == 0) ? left : right);
			Array.Copy(_prev[j], 0, _re, 0, 256);
			Array.Copy(sourceArray, 0, _re, 256, 256);
			Array.Clear(_im);
			Array.Copy(sourceArray, _prev[j], 256);
			Fft(inverse: false);
			int num = j * _p + _head;
			Array.Copy(_re, _xr[num], 257);
			Array.Copy(_im, _xi[num], 257);
		}
		Array.Clear(_yr);
		Array.Clear(_yi);
		Array.Clear(_den);
		for (int k = 0; k < 2; k++)
		{
			for (int l = 0; l < _p; l++)
			{
				int num2 = k * _p + l;
				int num3 = k * _p + (_head + l) % _p;
				float[] array = _xr[num3];
				float[] array2 = _xi[num3];
				float[] array3 = _wr[num2];
				float[] array4 = _wi[num2];
				float[] array5 = _v[num2];
				for (int m = 0; m < 257; m++)
				{
					_yr[m] += array[m] * array3[m] - array2[m] * array4[m];
					_yi[m] += array[m] * array4[m] + array2[m] * array3[m];
					array5[m] = 0.999f * array5[m] + 0.0009999871f * (array3[m] * array3[m] + array4[m] * array4[m]);
					_den[m] += (array[m] * array[m] + array2[m] * array2[m]) * array5[m];
				}
			}
		}
		Spread(_yr, _yi);
		Fft(inverse: true);
		double num4 = 0.0;
		double num5 = 0.0;
		for (int n = 0; n < 256; n++)
		{
			num4 += (double)(d[n] * d[n]);
			d[n] -= _re[256 + n];
			num5 += (double)(d[n] * d[n]);
		}
		if (flag)
		{
			_inPow = _inPow * 0.995 + num4;
			_outPow = _outPow * 0.995 + num5 + 1E-09;
		}
		Array.Clear(_re, 0, 256);
		Array.Copy(d, 0, _re, 256, 256);
		Array.Clear(_im);
		Fft(inverse: false);
		for (int num6 = 0; num6 < 257; num6++)
		{
			_yr[num6] = _re[num6];
			_yi[num6] = _im[num6];
			_s[num6] = 0.9f * _s[num6] + 0.1f * (_yr[num6] * _yr[num6] + _yi[num6] * _yi[num6]);
			_den[num6] = 1f / (0.5f * _den[num6] + _s[num6] + 1E-06f);
		}
		for (int num7 = 0; num7 < 2; num7++)
		{
			for (int num8 = 0; num8 < _p; num8++)
			{
				int num9 = num7 * _p + num8;
				int num10 = num7 * _p + (_head + num8) % _p;
				float[] array6 = _xr[num10];
				float[] array7 = _xi[num10];
				float[] array8 = _wr[num9];
				float[] array9 = _wi[num9];
				float[] array10 = _v[num9];
				for (int num11 = 0; num11 < 257; num11++)
				{
					float num12 = array10[num11] * _den[num11];
					array8[num11] += num12 * (array6[num11] * _yr[num11] + array7[num11] * _yi[num11]);
					array9[num11] += num12 * (array6[num11] * _yi[num11] - array7[num11] * _yr[num11]);
					array10[num11] *= 1f - 0.5f * num12 * (array6[num11] * array6[num11] + array7[num11] * array7[num11]);
				}
			}
		}
		for (int num13 = 0; num13 < Fixes; num13++)
		{
			_fix = (_fix + 1) % (2 * _p);
			float[] array11 = _wr[_fix];
			float[] array12 = _wi[_fix];
			Spread(array11, array12);
			Fft(inverse: true);
			Array.Clear(_re, 256, 256);
			Array.Clear(_im);
			Fft(inverse: false);
			Array.Copy(_re, array11, 257);
			Array.Copy(_im, array12, 257);
		}
	}

	private void Spread(float[] r, float[] i)
	{
		Array.Copy(r, _re, 257);
		Array.Copy(i, _im, 257);
		_im[0] = 0f;
		_im[256] = 0f;
		for (int j = 1; j < 256; j++)
		{
			_re[512 - j] = r[j];
			_im[512 - j] = 0f - i[j];
		}
	}

	private void Fft(bool inverse)
	{
		float[] re = _re;
		float[] im = _im;
		int i = 1;
		int num = 0;
		for (; i < 512; i++)
		{
			int num2 = 256;
			while ((num & num2) != 0)
			{
				num ^= num2;
				num2 >>= 1;
			}
			num ^= num2;
			if (i < num)
			{
				ref float reference = ref re[i];
				ref float reference2 = ref re[num];
				float num3 = re[num];
				float num4 = re[i];
				reference = num3;
				reference2 = num4;
				reference = ref im[i];
				ref float reference3 = ref im[num];
				num4 = im[num];
				num3 = im[i];
				reference = num4;
				reference3 = num3;
			}
		}
		for (int num5 = 2; num5 <= 512; num5 <<= 1)
		{
			int num6 = num5 >> 1;
			int num7 = 512 / num5;
			for (int j = 0; j < 512; j += num5)
			{
				for (int k = 0; k < num6; k++)
				{
					float num8 = _cos[k * num7];
					float num9 = (inverse ? _sin[k * num7] : (0f - _sin[k * num7]));
					int num10 = j + k;
					int num11 = num10 + num6;
					float num12 = re[num11] * num8 - im[num11] * num9;
					float num13 = re[num11] * num9 + im[num11] * num8;
					re[num11] = re[num10] - num12;
					im[num11] = im[num10] - num13;
					re[num10] += num12;
					im[num10] += num13;
				}
			}
		}
		if (inverse)
		{
			for (int l = 0; l < 512; l++)
			{
				re[l] /= 512f;
				im[l] /= 512f;
			}
		}
	}
}
