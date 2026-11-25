using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildGunOrder")]
internal static class BuildGunOrderSellButtonPatch
{
	private static void Postfix(NegociationUIManager __instance, TabletButton ___primaryButton)
	{
		try
		{
			SellButtonTweak.ApplyPlain(__instance, ___primaryButton, "ui_nego_accept_offer", "接受订单");
		}
		catch (Exception ex)
		{
			ModLogger.Error("接受订单按钮调整失败: " + ex);
		}
	}
}
