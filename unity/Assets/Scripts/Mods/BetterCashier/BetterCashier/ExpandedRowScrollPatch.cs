using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "Rebuild")]
internal static class ExpandedRowScrollPatch
{
	private static void Postfix(NegociationUIManager __instance)
	{
		try
		{
			ExpandedRowLayout.AfterRebuild(__instance);
		}
		catch (Exception ex)
		{
			ModLogger.Error("展开滚动修正失败: " + ex);
		}
	}
}
