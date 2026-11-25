using HarmonyLib;

namespace ItemDurabilityBars;

[HarmonyPatch(typeof(GameItemElement), "ValidateSelect")]
internal static class ItemValidatedPatch
{
	private static void Postfix(GameItemElement __instance)
	{
		OverlayManager.ItemChanged(__instance);
	}
}
