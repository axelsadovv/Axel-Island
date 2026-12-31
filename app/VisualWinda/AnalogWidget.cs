using System.Windows;

namespace VisualWinda;

public sealed class AnalogWidget : WidgetView
{
	private readonly AnalogFace _face = new AnalogFace();

	public AnalogWidget()
		: base(180.0, 180.0)
	{
		base.Padding = new Thickness(14.0);
		base.CornerRadius = new CornerRadius(90.0);
		Child = _face;
	}

	public override void Tick()
	{
		_face.InvalidateVisual();
	}
}
