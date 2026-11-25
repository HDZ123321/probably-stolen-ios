using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildBarter")]
internal static class BuildBarterSellButtonPatch
{
	private static void Postfix(NegociationUIManager __instance, TabletButton ___primaryButton)
	{
		try
		{
			SellButtonTweak.ApplyPlain(__instance, ___primaryButton, "ui_nego_accept_offer", "接受报价");
		}
		catch (Exception ex)
		{
			ModLogger.Error("接受报价按钮调整失败: " + ex);
		}
	}
}
