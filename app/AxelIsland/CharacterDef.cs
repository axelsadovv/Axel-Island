using System.Collections.Generic;
using System.Windows.Media;

namespace AxelIsland;

public sealed class CharacterDef
{
	public string Id;

	public string Name;

	public string[] Rows;

	public Dictionary<char, Color> Palette;

	public char Under;
}
