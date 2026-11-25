using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildInfoDealer")]
internal static class BuildInfoDealerSellButtonPatch
{
	private static void Postfix(NegociationUIManager __instance, TabletButton ___primaryButton)
	{
		try
		{
			SellButtonTweak.ApplyPlain(__instance, ___primaryButton, "ui_nego_purchase_info", "购买情报");
		}
		catch (Exception ex)
		{
			ModLogger.Error("购买情报按钮调整失败: " + ex);
		}
	}
}
