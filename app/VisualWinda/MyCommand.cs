using System.Collections.Generic;
using System.Linq;

namespace VisualWinda;

public sealed class MyCommand
{
	public string Phrase { get; set; } = "";


	public List<MyStep> Steps { get; set; } = new List<MyStep>();


	public MyCommand Copy()
	{
		return new MyCommand
		{
			Phrase = Phrase,
			Steps = Steps.Select((MyStep s) => new MyStep
			{
				Kind = s.Kind,
				Target = s.Target,
				Name = s.Name
			}).ToList()
		};
	}
}
