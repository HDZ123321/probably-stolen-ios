using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "CreateWindow")]
internal static class NarrowLayoutCreatePatch
{
	private static void Postfix(NegociationUIManager __instance)
	{
		NarrowLayout.Apply(__instance);
	}
}
