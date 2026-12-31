using System;
using System.Runtime.InteropServices;

namespace VisualWinda;

public static class KeepAwake
{
	private const uint CONTINUOUS = 2147483648u;

	private const uint SYSTEM = 1u;

	private const uint DISPLAY = 2u;

	public static bool On { get; private set; }

	public static event Action Changed;

	[DllImport("kernel32.dll")]
	private static extern uint SetThreadExecutionState(uint flags);

	public static void Set(bool on)
	{
		if (on != On)
		{
			On = on;
			SetThreadExecutionState(on ? 2147483651u : 2147483648u);
			KeepAwake.Changed?.Invoke();
		}
	}

	public static void Toggle()
	{
		Set(!On);
		Hub.Island?.ShowActivity(On ? "\ue706" : "\ue708", On ? "#FF9F0A" : "#636366", On ? "Не сплю" : "Можно спать", On ? "Компьютер и экран не уснут, пока не выключите" : "Компьютер снова засыпает как обычно", delegate
		{
			Toggle();
		}, 3.0, force: true, null, eyes: false, null, round: false, claude: false, null, startled: false, urgent: true);
	}
}
