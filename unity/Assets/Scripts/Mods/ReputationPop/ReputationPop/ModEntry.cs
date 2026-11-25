namespace ReputationPop;

public class ModEntry : IMod
{
	public const string ModId = "reputation_pop";

	internal static ModLog Log;

	private bool active;

	public void Init(ModManifest manifest)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected O, but got Unknown
		Log = new ModLog(manifest);
		Log.Log((object)"Reputation Pop initialized.");
	}

	public void OnEnable()
	{
		if (!active)
		{
			active = true;
			Pop.Enable();
			ModHook.OnGameLoadedEarly += Pop.Clear;
			ModHook.OnGoingSleepEarly += Pop.Clear;
		}
	}

	public void OnDisable()
	{
		active = false;
		ModHook.OnGameLoadedEarly -= Pop.Clear;
		ModHook.OnGoingSleepEarly -= Pop.Clear;
		Pop.Disable();
	}

	internal static string L(string key, params object[] args)
	{
		return ModHelper.GetLocalized("reputation_pop", key, args);
	}
}
