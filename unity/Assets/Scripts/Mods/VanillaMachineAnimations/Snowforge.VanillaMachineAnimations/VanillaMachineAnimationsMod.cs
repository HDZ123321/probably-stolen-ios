using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Snowforge.VanillaMachineAnimations;

public sealed class VanillaMachineAnimationsMod : IMod
{
	internal const string Id = "sfi.vanillamachineanimations";

	internal const string SettingsSection = "General";

	private Harmony production;

	internal static bool Active { get; private set; }

	public void Init(ModManifest manifest)
	{
		AppearanceShortcut.RegisterSettings();
		AutomaticPlayback.RegisterSettings();
		VanillaToggleAppearance.RegisterSettings();
	}

	public void OnEnable()
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected O, but got Unknown
		if (!Active)
		{
			production = new Harmony("sfi.vanillamachineanimations.production");
			ProductionPatches.Install(production);
			ModHook.OnModAssetsLoaded += MachineAnimationAssets.OnAssetsLoaded;
			SceneManager.sceneUnloaded += OnSceneUnloaded;
			Active = true;
			VanillaToggleAppearance.RefreshPatches();
		}
	}

	public void OnDisable()
	{
		Active = false;
		VanillaToggleAppearance.RefreshPatches();
		ModHook.OnModAssetsLoaded -= MachineAnimationAssets.OnAssetsLoaded;
		SceneManager.sceneUnloaded -= OnSceneUnloaded;
		ResetScene();
		FridgeAppearance.Reset();
		MachineAnimationAssets.Reset();
		try
		{
			Harmony obj = production;
			if (obj != null)
			{
				obj.UnpatchAll(production.Id);
			}
		}
		catch (Exception arg)
		{
			Debug.LogWarning((object)string.Format("[{0}] Could not remove production observers: {1}", "sfi.vanillamachineanimations", arg));
		}
		production = null;
	}

	private static void OnSceneUnloaded(Scene scene)
	{
		ResetScene();
	}

	private static void ResetScene()
	{
		AppearanceShortcut.CloseCapture();
		AnimationWindow.Close();
		MachinePlayback.ClearScene();
	}

	internal static string Text(string key, string fallback)
	{
		string localized = ModHelper.GetLocalized("sfi.vanillamachineanimations", key, Array.Empty<object>());
		if (!string.IsNullOrEmpty(localized) && !(localized == key))
		{
			return localized;
		}
		return fallback;
	}
}
