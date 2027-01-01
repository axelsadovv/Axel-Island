using System.Collections.Generic;
using System.Threading.Tasks;

namespace AxelIsland;

public sealed class ClaudeRequest
{
	public string Tool;

	public string Project;

	public string Details;

	public string SessionId;

	public List<ClaudeQuestion> Questions;

	public TaskCompletionSource<string> Answer = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
}
