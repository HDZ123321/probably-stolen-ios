using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "OpenConfirmPanel")]
internal static class ConfirmPanelLayoutPatch
{
	private static void Prefix(NegociationUIManager __instance)
	{
		try
		{
			NarrowLayout.MarkConfirmBuild(__instance);
		}
		catch (Exception ex)
		{
			ModLogger.Error("确认框按钮起点记录失败: " + ex);
		}
	}

	private static void Postfix(NegociationUIManager __instance)
	{
		NarrowLayout.CenterConfirmButtons(__instance);
	}
}
