using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Snowforge.StorageAppearance;

public sealed class StorageAppearanceMod : IMod
{
	internal const string Id = "sfi.storageappearance";

	internal const string SettingsSection = "General";

	private static readonly Type[] CorePatches = new Type[11]
	{
		typeof(AppearanceSpritePatch),
		typeof(AdvancedOptimizationCompatibility.SelectionPatch),
		typeof(AdvancedOptimizationCompatibility.PartialSpritePatch),
		typeof(ModDescriptionLocalizationPatch),
		typeof(ModSettingsLocalizationPatch),
		typeof(AppearanceAnimationUpdatePatch),
		typeof(AppearanceShortcutUpdatePatch),
		typeof(AppearanceShortcutSuppressPatch),
		typeof(AppearanceShortcutButtonPatch),
		typeof(AppearanceShortcutReadPatch),
		typeof(AppearanceShortcutWritePatch)
	};

	private Harmony harmony;

	public void Init(ModManifest manifest)
	{
		AppearanceShortcut.RegisterSettings();
	}

	public void OnEnable()
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Expected O, but got Unknown
		if (harmony != null)
		{
			return;
		}
		Harmony val = new Harmony("sfi.storageappearance");
		try
		{
			if (!Harmony.HasAnyPatches("mod.sfi.storageappearance"))
			{
				Type[] corePatches = CorePatches;
				foreach (Type type in corePatches)
				{
					val.CreateClassProcessor(type).Patch();
				}
			}
			harmony = val;
			SkinCatalog.Active = true;
			ModHook.OnModAssetsLoaded += OnAssetsLoaded;
			SceneManager.sceneUnloaded += OnSceneUnloaded;
		}
		catch (Exception arg)
		{
			val.UnpatchAll("sfi.storageappearance");
			Debug.LogError((object)string.Format("[{0}] Could not install appearance hooks: {1}", "sfi.storageappearance", arg));
			return;
		}
		VanillaToggleAppearance.Patch(harmony);
	}

	private void OnAssetsLoaded(LoadedMod mod)
	{
		SkinCatalog.OnAssetsLoaded(mod);
	}

	public void OnDisable()
	{
		if (harmony != null)
		{
			SkinCatalog.Active = false;
			ModHook.OnModAssetsLoaded -= OnAssetsLoaded;
			SceneManager.sceneUnloaded -= OnSceneUnloaded;
			AppearanceShortcut.CloseCapture();
			AppearanceWindow.Close();
			harmony.UnpatchAll("sfi.storageappearance");
			harmony = null;
			SkinCatalog.ResetRendering();
			MachineAnimations.Reset();
			SkinCatalog.ReleaseDisplaySizedSprites();
		}
	}

	private static void OnSceneUnloaded(Scene scene)
	{
		AppearanceShortcut.CloseCapture();
		AppearanceWindow.Close();
		SkinCatalog.ForgetDestroyedItems();
	}

	internal static string Text(string key, string fallback)
	{
		string localized = ModHelper.GetLocalized("sfi.storageappearance", key, Array.Empty<object>());
		if (!string.IsNullOrEmpty(localized) && !(localized == key))
		{
			return localized;
		}
		return fallback;
	}
}
