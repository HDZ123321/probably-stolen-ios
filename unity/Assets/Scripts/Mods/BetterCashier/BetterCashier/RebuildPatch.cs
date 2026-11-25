using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "Rebuild")]
[HarmonyPriority(800)]
internal static class RebuildPatch
{
	private static void Prefix(NegociationUIManager __instance)
	{
		CashierItemList.BeginRebuild(__instance);
	}
}
