using System;
using System.Windows.Media;

namespace VisualWinda;

public sealed class LauncherItem
{
	public string Title { get; set; }

	public string Hint { get; set; }

	public string Glyph { get; set; }

	public ImageSource Image { get; set; }

	public Action Run { get; set; }

	public bool KeepOpen { get; set; }

	public bool Raw { get; set; }
}
