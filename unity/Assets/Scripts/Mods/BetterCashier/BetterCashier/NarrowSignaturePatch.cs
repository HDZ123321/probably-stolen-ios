using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildSignature")]
internal static class NarrowSignaturePatch
{
	private static void Postfix(ref string __result)
	{
		__result = (__result ?? string.Empty) + "|bc_narrow=" + (ModSettings.NarrowPanel ? 1 : 0) + "|bc_quick=" + (ModSettings.QuickBargain ? 1 : 0) + "|bc_expand=" + (ModSettings.ExpandDetail ? 1 : 0) + "|bc_stack=" + (ModSettings.StackCards ? 1 : 0) + "|bc_merge=" + (ModSettings.MergeBuyWholesale ? 1 : 0) + "|bc_pnl=" + (ModSettings.ShowDealPnl ? 1 : 0) + "|bc_btn=" + (int)ModSettings.SellBuyButton + "|bc_all=" + (ModSettings.ShowAllBargain ? 1 : 0) + "|bc_doc=" + (ModSettings.AllowDoctorBargain ? 1 : 0) + "|bc_fac=" + (ModSettings.ShowClientFaction ? 1 : 0) + "|bc_crime=" + (ModSettings.Get(SettingKey.ShowCrimeValue) ? 1 : 0) + "|bc_vbtn=" + (ModSettings.VanillaButtonWidth ? 1 : 0) + "|bc_bbar=" + (ModSettings.ShowBottomBar ? 1 : 0);
	}
}
