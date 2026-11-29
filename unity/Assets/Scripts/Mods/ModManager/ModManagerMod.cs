using System;
using System.Collections;
using UnityEngine;

public sealed class ModManagerMod : IMod
{
	public const string ModId = "modmanager";

	private ModLog log;

	private bool running;

	private GameObject tickerHost;

	private ModManagerTicker ticker;

	/// <summary>
	/// True once <see cref="OnEnable"/> has run and before <see cref="OnDisable"/>.
	/// The mod panel UI uses it to decide whether the "Mod Manager" entry can do anything.
	/// </summary>
	public static bool IsRunning { get; private set; }

	/// <summary>
	/// Opens the manager window when the mod is enabled. Called by the mod panel in the main
	/// menu, which is the only entry a touch device can reach: the hotkey needs a keyboard,
	/// and the debug panel that hosts <c>AddDebugFunction</c> needs a <c>dev.txt</c> marker
	/// inside the read-only app bundle.
	/// </summary>
	public static bool TryToggle()
	{
		if (!IsRunning)
		{
			return false;
		}
		ModManagerPanel.Toggle();
		return true;
	}

	/// <summary>
	/// Caption for the mod panel's entry. Uses the mod's own localized string when it is
	/// running, and a plain English label otherwise, because the localization files are
	/// only loaded for enabled mods.
	/// </summary>
	public static string Label()
	{
		if (!IsRunning)
		{
			return "Mod Manager";
		}
		string text = ModManagerPanel.L("window_title");
		if (string.IsNullOrEmpty(text) || text == "window_title")
		{
			return "Mod Manager";
		}
		return text;
	}

	public void Init(ModManifest manifest)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Expected O, but got Unknown
		log = new ModLog(manifest);
	}

	public void OnEnable()
	{
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		if (!running)
		{
			running = true;
			IsRunning = true;
			ModManagerSettings.Load(log);
			ModHook.OnModAssetsLoaded += OnModAssetsLoaded;
			ModHelper.AddDebugFunction("modmanager", "Mod Manager", "Open the mod manager", (Action)ModManagerPanel.Toggle, true);
			ModHelper.AddGameOptionSection("modmanager", "keys", (Func<string>)(() => ModManagerPanel.L("section_keys")));
			ModHelper.AddGameOptionKeyBind("modmanager", "keys", "open_panel", (Func<string>)(() => ModManagerPanel.L("option_hotkey")), (Func<KeyCode>)(() => ModManagerSettings.Hotkey), (Action<KeyCode>)delegate(KeyCode key)
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				ModManagerSettings.Hotkey = key;
			}, (Func<string>)(() => ModManagerPanel.L("option_hotkey_tip")));
			StartTicker();
			if (log != null)
			{
				log.Log((object)("ready, press " + ((object)ModManagerSettings.Hotkey/*cast due to constrained. prefix*/).ToString() + " to open the mod manager"));
			}
		}
	}

	public void OnDisable()
	{
		if (running)
		{
			running = false;
			IsRunning = false;
			StopTicker();
			ModHook.OnModAssetsLoaded -= OnModAssetsLoaded;
			ModHelper.RemoveDebugFunctions("modmanager");
			ModHelper.RemoveGameOptions("modmanager");
			ModHelper.StopAllCoroutines("modmanager");
			ModManagerPanel.Close();
			if (log != null)
			{
				log.Log((object)"disabled");
			}
		}
	}

	private void OnModAssetsLoaded(LoadedMod mod)
	{
		if (mod != null && mod.Manifest != null && log != null)
		{
			log.Log((object)("assets loaded for " + mod.Manifest.ID));
		}
	}

	/// <summary>
	/// Starts the hotkey loop. A plain MonoBehaviour rather than
	/// <c>ModHelper.StartCoroutine</c>: the loader has not registered this mod yet while
	/// <see cref="OnEnable"/> runs, so a mod-owned coroutine would be refused and the
	/// hotkey would stay dead for the whole session.
	/// </summary>
	private void StartTicker()
	{
		if (ticker != null)
		{
			return;
		}
		tickerHost = new GameObject("ModManager.Ticker");
		UnityEngine.Object.DontDestroyOnLoad((UnityEngine.Object)(object)tickerHost);
		ticker = tickerHost.AddComponent<ModManagerTicker>();
		ticker.Running = true;
		ticker.OnFirstUpdate = delegate
		{
			if (log != null)
			{
				log.Log((object)"hotkey loop running");
			}
		};
	}

	private void StopTicker()
	{
		if (ticker != null)
		{
			ticker.Running = false;
			ticker.OnFirstUpdate = null;
			ticker = null;
		}
		if (tickerHost != null)
		{
			UnityEngine.Object.Destroy((UnityEngine.Object)(object)tickerHost);
			tickerHost = null;
		}
	}
}
