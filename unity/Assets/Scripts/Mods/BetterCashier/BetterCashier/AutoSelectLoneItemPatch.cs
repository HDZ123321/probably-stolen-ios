using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "AutoSelectLoneItem")]
internal static class AutoSelectLoneItemPatch
{
	private static bool Prefix()
	{
		return false;
	}
}
