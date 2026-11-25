using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(BargainUIManager), "OpenUI")]
internal static class NarrowBargainOpenDockPatch
{
	private static void Postfix()
	{
		NarrowBargainDockPatch.RedockBargain();
	}
}
