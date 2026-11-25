namespace ItemDurabilityBars;

public sealed class ModEntry : IMod
{
	internal const string Id = "item_durability_bars";

	internal static bool Enabled { get; private set; }

	internal static ModLog? Log { get; private set; }

	public void Init(ModManifest manifest)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected O, but got Unknown
		Log = new ModLog(manifest);
		DisplaySettings.Initialize();
	}

	public void OnEnable()
	{
		if (!Enabled)
		{
			Enabled = true;
			ModHook.OnModConfigApplied += OnConfigApplied;
			ModHook.OnGameLoadedNormal += OverlayManager.AttachExisting;
			OverlayManager.AttachExisting();
		}
	}

	public void OnDisable()
	{
		Enabled = false;
		ModHook.OnModConfigApplied -= OnConfigApplied;
		ModHook.OnGameLoadedNormal -= OverlayManager.AttachExisting;
		SettingsPreview.Clear();
		OverlayManager.Clear();
	}

	private static void OnConfigApplied(string modId)
	{
		if (Enabled && modId == "item_durability_bars")
		{
			OverlayManager.ApplySettings();
		}
	}
}
