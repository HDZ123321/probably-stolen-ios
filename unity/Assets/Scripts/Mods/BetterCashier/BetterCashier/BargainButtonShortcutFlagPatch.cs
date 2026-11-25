using System;
using HarmonyLib;
using UnityEngine;

namespace BetterCashier;

[HarmonyPatch(typeof(BargainButton), "OnPointerEnter")]
internal static class BargainButtonShortcutFlagPatch
{
	private static void Prefix(BargainButton __instance)
	{
		try
		{
			BargainPreviewHover bargainPreviewHover = (((Object)(object)__instance != (Object)null) ? ((Component)__instance).GetComponent<BargainPreviewHover>() : null);
			RepMultiplierLine.TooltipFromShortcut = (Object)(object)bargainPreviewHover != (Object)null && bargainPreviewHover.FromShortcut;
		}
		catch (Exception)
		{
			RepMultiplierLine.TooltipFromShortcut = false;
		}
	}

	private static void Postfix()
	{
		RepMultiplierLine.TooltipFromShortcut = false;
	}
}
