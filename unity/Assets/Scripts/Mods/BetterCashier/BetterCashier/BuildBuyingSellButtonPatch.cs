using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildBuying")]
internal static class BuildBuyingSellButtonPatch
{
	private static void Postfix(NegociationUIManager __instance, TabletButton ___primaryButton, TabletButton ___secondaryButton)
	{
		try
		{
			SellButtonTweak.Apply(__instance, ___primaryButton, ___secondaryButton, "ui_nego_sell_items", selling: false);
		}
		catch (Exception ex)
		{
			ModLogger.Error("出售按钮调整失败: " + ex);
		}
	}
}
