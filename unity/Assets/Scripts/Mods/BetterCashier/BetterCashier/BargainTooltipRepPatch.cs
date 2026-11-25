using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(BargainUIManager), "GetBargainTooltip")]
internal static class BargainTooltipRepPatch
{
	private static void Postfix(BargainUIManager __instance, BargainType type, int percent, ref string __result)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (RepMultiplierLine.TooltipFromShortcut)
			{
				string text = RepMultiplierLine.BuildTooltipRep(__instance, type, percent);
				if (!string.IsNullOrEmpty(text))
				{
					__result = (string.IsNullOrEmpty(__result) ? text : (__result + "\n\n" + text));
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("悬停提示追加声望失败: " + ex);
		}
	}
}
