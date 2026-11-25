using HarmonyLib;

namespace ItemDurabilityBars;

[HarmonyPatch(typeof(ModConfigWindow), "Open")]
internal static class SettingsWindowOpenedPatch
{
	private static void Postfix(CustomUIWindow __result)
	{
		SettingsPreview.Attach(__result);
	}
}
