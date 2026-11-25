using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "OnBuyAllClick")]
internal static class BuyAllDeliverySingleBuyPatch
{
	private static void Prefix()
	{
		try
		{
			DeliverySingleBuy.Begin();
		}
		catch (Exception ex)
		{
			ModLogger.Error("送货单件购买点击前置失败: " + ex);
		}
	}

	private static void Postfix()
	{
		try
		{
			DeliverySingleBuy.End();
		}
		catch (Exception ex)
		{
			ModLogger.Error("送货单件购买点击收尾失败: " + ex);
		}
	}

	private static Exception Finalizer(Exception __exception)
	{
		try
		{
			DeliverySingleBuy.End();
		}
		catch (Exception ex)
		{
			ModLogger.Error("送货单件购买点击收尾兜底失败: " + ex);
		}
		return __exception;
	}
}
