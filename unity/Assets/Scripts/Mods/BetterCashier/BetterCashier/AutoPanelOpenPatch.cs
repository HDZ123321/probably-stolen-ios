using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(StoreUIManager), "Update")]
internal static class AutoPanelOpenPatch
{
	private static void Postfix()
	{
		AutoPanelOpen.Tick();
	}
}
