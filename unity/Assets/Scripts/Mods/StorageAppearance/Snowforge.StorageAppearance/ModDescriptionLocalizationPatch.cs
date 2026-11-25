using HarmonyLib;
using TMPro;
using UnityEngine;

namespace Snowforge.StorageAppearance;

[HarmonyPatch(typeof(ModUIManager), "ShowMod")]
internal static class ModDescriptionLocalizationPatch
{
	private static void Postfix(LoadedMod mod, CustomUIWindow ___handle)
	{
		if (!(mod?.Manifest?.ID != "sfi.storageappearance"))
		{
			TextMeshProUGUI val = ((___handle == null) ? null : ___handle.Get("detail_description")?.text);
			if ((Object)(object)val != (Object)null)
			{
				ScriptFontSwap.Apply(val, StorageAppearanceMod.Text("mod_description", mod.Manifest.Description));
			}
		}
	}
}
