using HarmonyLib;
using UnityEngine;

namespace Snowforge.VanillaMachineAnimations;

[HarmonyPatch(typeof(ModConfigWindow), "Open")]
internal static class ModSettingsPatch
{
	private static void Postfix(LoadedMod mod, CustomUIWindow __result)
	{
		if (!(mod?.Manifest?.ID != "sfi.vanillamachineanimations") && __result != null)
		{
			ScriptFontSwap.Apply(__result.frame?.titleText, VanillaMachineAnimationsMod.Text("mod_name", mod.Manifest.Name));
			ScriptFontSwap.Apply(__result.Get("section_General")?.text, VanillaMachineAnimationsMod.Text("hotkey_section", "Shortcut"));
			CustomUIElement val = __result.Get("label_appearance_hotkey_enabled");
			if ((Object)(object)val?.text != (Object)null)
			{
				ScriptFontSwap.Apply(val.text, val.GetText());
			}
			VanillaToggleAppearance.LocalizeSettings(__result);
			AutomaticPlayback.LocalizeSettings(__result);
		}
	}
}
