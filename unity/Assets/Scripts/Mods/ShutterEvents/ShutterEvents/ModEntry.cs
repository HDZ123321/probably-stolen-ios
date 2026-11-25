namespace ShutterEvents;

public class ModEntry : IMod
{
	public const string ModId = "shutter_events";

	internal static ModLog Log;

	public void Init(ModManifest manifest)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected O, but got Unknown
		Log = new ModLog(manifest);
		BoardSettings.Initialize(manifest.ID);
		Log.Log((object)"Shutter Events initialized.");
	}

	public void OnEnable()
	{
		Board.Enable();
		ModHook.OnWakingUpLate += Board.OnMorning;
		ModHook.OnGameLoadedLate += Board.OnLoaded;
		ModHook.OnShutterOpenedLate += Board.OnOpened;
		ModHook.OnShutterClosedEarly += Board.Remove;
		ModHook.OnShutterClosedLate += Board.OnClosed;
		ModHook.OnGoingSleepEarly += Board.Remove;
		ModHook.OnModConfigApplied += OnConfigApplied;
	}

	public void OnDisable()
	{
		ModHook.OnWakingUpLate -= Board.OnMorning;
		ModHook.OnGameLoadedLate -= Board.OnLoaded;
		ModHook.OnShutterOpenedLate -= Board.OnOpened;
		ModHook.OnShutterClosedEarly -= Board.Remove;
		ModHook.OnShutterClosedLate -= Board.OnClosed;
		ModHook.OnGoingSleepEarly -= Board.Remove;
		ModHook.OnModConfigApplied -= OnConfigApplied;
		Board.Disable();
	}

	private static void OnConfigApplied(string modId)
	{
		if (modId == "shutter_events")
		{
			Board.Build();
		}
	}

	internal static string L(string key, params object[] args)
	{
		return ModHelper.GetLocalized("shutter_events", key, args);
	}
}
