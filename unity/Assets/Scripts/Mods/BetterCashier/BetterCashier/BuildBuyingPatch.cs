using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildBuying")]
internal static class BuildBuyingPatch
{
	private static void Prefix()
	{
		CashierItemList.BeginBuying();
	}

	private static void Postfix(NegociationUIManager __instance)
	{
		CashierItemList.RequestRefresh(__instance);
	}
}
