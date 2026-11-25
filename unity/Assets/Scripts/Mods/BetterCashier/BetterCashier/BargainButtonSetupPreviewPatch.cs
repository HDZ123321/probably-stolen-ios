using System;
using HarmonyLib;
using UnityEngine;

namespace BetterCashier;

[HarmonyPatch(typeof(BargainButton), "Setup")]
internal static class BargainButtonSetupPreviewPatch
{
	private static void Postfix(BargainButton __instance, BargainType type, int magnitude)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (!((Object)(object)__instance == (Object)null) && !((Object)(object)((Component)__instance).GetComponent<BargainPreviewHover>() != (Object)null))
			{
				BargainPreviewKind bargainPreviewKind = KindOf(type);
				if (bargainPreviewKind != BargainPreviewKind.None)
				{
					((Component)__instance).gameObject.AddComponent<BargainPreviewHover>().Setup(bargainPreviewKind, magnitude, fromShortcut: false);
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("原版议价按钮挂预览失败: " + ex);
		}
	}

	private static BargainPreviewKind KindOf(BargainType type)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Expected I4, but got Unknown
		return (int)type switch
		{
			0 => BargainPreviewKind.SellDiscount, 
			1 => BargainPreviewKind.SellMarkup, 
			2 => BargainPreviewKind.BuyMarkup, 
			3 => BargainPreviewKind.BuyDiscount, 
			_ => BargainPreviewKind.None, 
		};
	}
}
