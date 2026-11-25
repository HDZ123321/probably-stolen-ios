using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildExpandedRow")]
internal static class ExpandedRowLayoutPatch
{
	private static void Postfix(NegociationUIManager __instance, GameItem item, string right, bool refused, Func<string> tooltip)
	{
		try
		{
			ExpandedRowLayout.Apply(__instance, item, right, refused, tooltip);
		}
		catch (Exception ex)
		{
			ModLogger.Error("展开行排版失败: " + ex);
		}
	}
}
