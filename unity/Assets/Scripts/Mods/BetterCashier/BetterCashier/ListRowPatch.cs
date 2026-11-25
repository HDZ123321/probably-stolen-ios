using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(TabletUI), "ListRow")]
internal static class ListRowPatch
{
	private static void Postfix(TabletListRow __result, TabletSkin skin, string name, string right, bool refused)
	{
		CashierItemList.OnRowCreated(__result, skin, name, right, refused);
	}
}
