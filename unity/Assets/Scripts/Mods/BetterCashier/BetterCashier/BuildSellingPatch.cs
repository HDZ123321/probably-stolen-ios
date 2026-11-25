using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildSelling")]
internal static class BuildSellingPatch
{
	private static void Prefix()
	{
		CashierItemList.BeginSelling();
	}

	private static void Postfix(NegociationUIManager __instance)
	{
		CashierItemList.RequestRefresh(__instance);
	}
}
