using System.Windows.Media;

namespace VisualWinda;

public sealed class MirrorPillState
{
	public string Text = "";

	public bool Lyric;

	public bool Eyes;

	public bool Rec;

	public ImageSource Art;

	public string Glyph;

	public Brush GlyphBrush;

	public bool Ring;

	public double RingProgress;

	public bool Weather;

	public WeatherKind WeatherKind;

	public string Temp;
}
