using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildSelling")]
internal static class BuildSellingSellButtonPatch
{
	private static void Postfix(NegociationUIManager __instance, TabletButton ___primaryButton, TabletButton ___secondaryButton)
	{
		try
		{
			SellButtonTweak.Apply(__instance, ___primaryButton, ___secondaryButton, "ui_nego_buy_items", selling: true);
		}
		catch (Exception ex)
		{
			ModLogger.Error("购买按钮调整失败: " + ex);
		}
	}
}
