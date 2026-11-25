using HarmonyLib;

namespace ItemDurabilityBars;

[HarmonyPatch(typeof(GameItemElement), "Destroy")]
internal static class ItemDestroyedPatch
{
	private static void Prefix(GameItemElement __instance)
	{
		OverlayManager.Remove(__instance);
	}
}
