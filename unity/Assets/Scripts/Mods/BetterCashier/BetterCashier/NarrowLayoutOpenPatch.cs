using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "OpenUI")]
internal static class NarrowLayoutOpenPatch
{
	private static void Postfix(NegociationUIManager __instance)
	{
		NarrowLayout.Apply(__instance);
	}
}
