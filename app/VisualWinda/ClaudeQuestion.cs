using System.Collections.Generic;

namespace VisualWinda;

public sealed class ClaudeQuestion
{
	public string Text;

	public string Header;

	public bool Multi;

	public List<(string label, string description)> Options = new List<(string, string)>();
}
