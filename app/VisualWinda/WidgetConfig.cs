using System;

namespace VisualWinda;

public sealed class WidgetConfig
{
	public string Id { get; set; } = Guid.NewGuid().ToString("N");


	public string Type { get; set; }

	public double X { get; set; }

	public double Y { get; set; }

	public bool Locked { get; set; }

	public double Scale { get; set; } = 1.0;


	public string Data { get; set; } = "";


	public int BgOpacity { get; set; } = -1;


	public string BgColor { get; set; }

	public double CropX { get; set; } = 0.5;


	public double CropY { get; set; } = 0.5;


	public double CropZoom { get; set; } = 1.0;

}
