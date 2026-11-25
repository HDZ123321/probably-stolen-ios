using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildSelling")]
internal static class BuildSellingDeliverySingleBuyPatch
{
	private static void Prefix()
	{
		try
		{
			DeliverySingleBuy.Begin();
		}
		catch (Exception ex)
		{
			ModLogger.Error("送货单件购买前置失败: " + ex);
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
			ModLogger.Error("送货单件购买收尾失败: " + ex);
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
			ModLogger.Error("送货单件购买收尾兜底失败: " + ex);
		}
		return __exception;
	}
}
