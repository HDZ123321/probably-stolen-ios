using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "Rebuild")]
[HarmonyPriority(600)]
internal static class BargainPersistencePatch
{
	private static void Prefix()
	{
		BargainPersistence.EnsureApplied();
	}
}
