namespace VisualWinda;

public static class Hub
{
	public static IslandWindow Island;

	public static MediaService Media;

	public static WeatherService Weather;

	public static ClipboardService Clipboard;

	public static TimerService Timer;

	public static StopwatchService Stopwatch = new StopwatchService();

	public static AppIndex Apps;

	public static NotesStore Notes;

	public static ScreenTools Screen;

	public static ScreenRecorder Recorder;

	public static SystemStats Stats;

	public static CalendarService Calendar;

	public static ClaudeBridge Claude;

	public static WidgetManager Widgets;

	public static AudioWatch Audio;

	public static VoiceService Voice;

	public static IdleWatcher Idle;

	public static PetWindow Pet;

	public static NotificationWatcher Notifications;

	public static string DebugNav;
}
