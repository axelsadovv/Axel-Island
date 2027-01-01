using System;

namespace AxelIsland;

public sealed class WidgetInfo
{
	public string Type;

	public string Name;

	public string Desc;

	public string Glyph;

	public string Color;

	public Func<WidgetView> Create;
}
