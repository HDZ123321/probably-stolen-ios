using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "RefreshClientHeader")]
internal static class RefreshClientHeaderPatch
{
	private static void Postfix(NegociationUIManager __instance)
	{
		try
		{
			ClientHeaderTweak.Apply(__instance);
		}
		catch (Exception ex)
		{
			ModLogger.Error("客人名字放大失败: " + ex);
		}
	}
}
