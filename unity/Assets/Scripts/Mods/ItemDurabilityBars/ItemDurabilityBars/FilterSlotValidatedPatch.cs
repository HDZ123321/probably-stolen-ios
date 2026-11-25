using HarmonyLib;

namespace ItemDurabilityBars;

[HarmonyPatch(typeof(GameSlotInventory), "Validate")]
internal static class FilterSlotValidatedPatch
{
	private static void Postfix(GameSlotInventory __instance)
	{
		FilterSlotAppearance.Refresh(__instance);
		PitcherFilterAlert.RefreshOwner((GameInventory?)(object)__instance);
	}
}
