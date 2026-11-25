using HarmonyLib;

namespace Snowforge.VanillaMachineAnimations;

[HarmonyPatch(typeof(ModUIManager), "ShowMod")]
internal static class ModDescriptionPatch
{
	private static void Postfix(LoadedMod mod, CustomUIWindow ___handle)
	{
		if (!(mod?.Manifest?.ID != "sfi.vanillamachineanimations"))
		{
			ScriptFontSwap.Apply((___handle == null) ? null : ___handle.Get("detail_description")?.text, VanillaMachineAnimationsMod.Text("mod_description", mod.Manifest.Description));
		}
	}
}
