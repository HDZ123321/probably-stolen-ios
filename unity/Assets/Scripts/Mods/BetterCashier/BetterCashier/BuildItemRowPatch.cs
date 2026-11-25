using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildItemRow")]
internal static class BuildItemRowPatch
{
	private static void Prefix(GameItem item)
	{
		CashierItemList.BeginRow(item);
	}

	private static void Postfix()
	{
		CashierItemList.EndRow();
	}
}
