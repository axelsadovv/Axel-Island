using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NAudio.Wave;

namespace VisualWinda;

public sealed class AudioPulse
{
	private WasapiLoopbackCapture _cap;

	private volatile float _rms;

	public bool Running => _cap != null;

	public double Rms => _rms;

	public void Start()
	{
		if (_cap != null)
		{
			return;
		}
		try
		{
			WasapiLoopbackCapture cap = new WasapiLoopbackCapture();
			cap.DataAvailable += delegate(object? s, WaveInEventArgs e)
			{
				try
				{
					if (e.BytesRecorded >= 8)
					{
						WaveFormat waveFormat = cap.WaveFormat;
						double num = 0.0;
						int num2 = 0;
						if (waveFormat.Encoding == WaveFormatEncoding.IeeeFloat || waveFormat.BitsPerSample == 32)
						{
							for (int i = 0; i + 4 <= e.BytesRecorded; i += 8)
							{
								float num3 = BitConverter.ToSingle(e.Buffer, i);
								num += (double)(num3 * num3);
								num2++;
							}
						}
						else if (waveFormat.BitsPerSample == 16)
						{
							for (int j = 0; j + 2 <= e.BytesRecorded; j += 4)
							{
								double num4 = (double)BitConverter.ToInt16(e.Buffer, j) / 32768.0;
								num += num4 * num4;
								num2++;
							}
						}
						_rms = ((num2 > 0) ? ((float)Math.Sqrt(num / (double)num2)) : 0f);
					}
				}
				catch
				{
				}
			};
			cap.RecordingStopped += delegate
			{
				_rms = 0f;
			};
			cap.StartRecording();
			_cap = cap;
		}
		catch (Exception ex)
		{
			Log.Write("pulse: " + ex.Message);
			_cap = null;
		}
	}

	public void Stop()
	{
		try
		{
			_cap?.StopRecording();
		}
		catch
		{
		}
		try
		{
			_cap?.Dispose();
		}
		catch
		{
		}
		_cap = null;
		_rms = 0f;
	}

	public static Color? DominantColor(BitmapSource src)
	{
		try
		{
			if (src == null)
			{
				return null;
			}
			FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(new TransformedBitmap(src, new ScaleTransform(32.0 / (double)src.PixelWidth, 32.0 / (double)src.PixelHeight)), PixelFormats.Bgra32, null, 0.0);
			int pixelWidth = formatConvertedBitmap.PixelWidth;
			int pixelHeight = formatConvertedBitmap.PixelHeight;
			byte[] array = new byte[pixelWidth * pixelHeight * 4];
			formatConvertedBitmap.CopyPixels(array, pixelWidth * 4, 0);
			double num = 0.0;
			double num2 = 0.0;
			double num3 = 0.0;
			double num4 = 0.0;
			for (int i = 0; i < array.Length; i += 4)
			{
				double num5 = (double)(int)array[i] / 255.0;
				double num6 = (double)(int)array[i + 1] / 255.0;
				double num7 = (double)(int)array[i + 2] / 255.0;
				double num8 = Math.Max(num7, Math.Max(num6, num5));
				double num9 = Math.Min(num7, Math.Min(num6, num5));
				double num10 = ((num8 == 0.0) ? 0.0 : ((num8 - num9) / num8));
				double num11 = num10 * num10 * num8 + 0.002;
				num += num7 * num11;
				num2 += num6 * num11;
				num3 += num5 * num11;
				num4 += num11;
			}
			num /= num4;
			num2 /= num4;
			num3 /= num4;
			double num12 = Math.Max(num, Math.Max(num2, num3));
			if (num12 < 0.001)
			{
				return Color.FromRgb(140, 140, 160);
			}
			double num13 = 0.95 / num12;
			num = Math.Min(1.0, num * num13);
			num2 = Math.Min(1.0, num2 * num13);
			num3 = Math.Min(1.0, num3 * num13);
			double num14 = Math.Min(num, Math.Min(num2, num3));
			if (num12 - num14 < 0.25)
			{
				num = Math.Min(1.0, num * 1.05);
			}
			return Color.FromRgb((byte)(num * 255.0), (byte)(num2 * 255.0), (byte)(num3 * 255.0));
		}
		catch
		{
			return null;
		}
	}
}
