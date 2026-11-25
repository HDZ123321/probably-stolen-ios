using HarmonyLib;
using TMPro;
using UnityEngine;

namespace Snowforge.StorageAppearance;

[HarmonyPatch(typeof(ModConfigWindow), "Open")]
internal static class ModSettingsLocalizationPatch
{
	private static void Postfix(LoadedMod mod, CustomUIWindow __result)
	{
		if (!(mod?.Manifest?.ID != "sfi.storageappearance"))
		{
			TextMeshProUGUI val = ((__result == null) ? null : __result.Get("section_General")?.text);
			if ((Object)(object)val != (Object)null)
			{
				ScriptFontSwap.Apply(val, StorageAppearanceMod.Text("appearance_controls_section", "Appearance controls"));
			}
		}
	}
}
