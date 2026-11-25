using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "Rebuild")]
internal static class NarrowLayoutRebuildPatch
{
	private static void Postfix(NegociationUIManager __instance)
	{
		NarrowLayout.Apply(__instance);
	}
}
