using System;
using System.Linq;
using System.Text.Json.Serialization;

namespace VisualWinda;

public sealed class Note
{
	public string Text { get; set; }

	public DateTime Created { get; set; } = DateTime.Now;


	public string Tab { get; set; } = "";


	[JsonIgnore]
	public bool IsChecklist => (Text ?? "").Replace("\r\n", "\n").Split('\n').Any((string l) => l.StartsWith("[ ]") || l.StartsWith("[x]", StringComparison.OrdinalIgnoreCase));

	public string DateText => Created.ToString("d MMMM, HH:mm", Loc.Culture);
}
