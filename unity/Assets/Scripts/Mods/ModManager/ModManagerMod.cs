using System;
using System.Collections;
using UnityEngine;

public sealed class ModManagerMod : IMod
{
	public const string ModId = "modmanager";

	private ModLog log;

	private bool running;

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
			ModManagerSettings.Load(log);
			ModHook.OnModAssetsLoaded += OnModAssetsLoaded;
			ModHelper.AddDebugFunction("modmanager", "Mod Manager", "Open the mod manager", (Action)ModManagerPanel.Toggle, true);
			ModHelper.AddGameOptionSection("modmanager", "keys", (Func<string>)(() => ModManagerPanel.L("section_keys")));
			ModHelper.AddGameOptionKeyBind("modmanager", "keys", "open_panel", (Func<string>)(() => ModManagerPanel.L("option_hotkey")), (Func<KeyCode>)(() => ModManagerSettings.Hotkey), (Action<KeyCode>)delegate(KeyCode key)
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				ModManagerSettings.Hotkey = key;
			}, (Func<string>)(() => ModManagerPanel.L("option_hotkey_tip")));
			ModHelper.StartCoroutine("modmanager", WatchHotkey());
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

	private IEnumerator WatchHotkey()
	{
		while (running)
		{
			yield return null;
			KeyCode hotkey = ModManagerSettings.Hotkey;
			if ((int)hotkey != 0 && !KeyBindHelper.IsCapturing && !StoreUIManager.IsTextFieldFocused() && MInput.GetKeyDown(hotkey))
			{
				ModManagerPanel.Toggle();
			}
		}
	}
}
