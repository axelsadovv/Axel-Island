using System.Windows.Media;

namespace VisualWinda;

public sealed class AppEntry
{
	public string Name { get; set; }

	public string Path { get; set; }

	public string Args { get; set; }

	public string Fav { get; set; }

	public ImageSource Icon => IconCache.ForFile(Path.StartsWith("ms-") ? null : Path);

	public ImageSource IconOrLetter => Icon ?? IconCache.Letter(Name);

	public override string ToString()
	{
		return Name;
	}
}
