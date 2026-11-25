using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildSelling")]
internal static class BuildSellingBargainShortcutPatch
{
	private static void Postfix(NegociationUIManager __instance)
	{
		BuildBuyingBargainShortcutPatch.Attach(__instance, BargainShortcutMode.BuySide);
	}
}
