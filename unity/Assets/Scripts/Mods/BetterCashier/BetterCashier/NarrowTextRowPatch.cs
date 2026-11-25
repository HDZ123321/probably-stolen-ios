using System;
using HarmonyLib;
using UnityEngine;

namespace BetterCashier;

[HarmonyPatch(typeof(TabletUI), "TextRow")]
internal static class NarrowTextRowPatch
{
	private static void Postfix(RectTransform __result)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (!((Object)(object)__result == (Object)null) && NarrowRowUtil.InTablet((Transform)(object)__result))
			{
				float cardWidth = NarrowLayout.CardWidth;
				__result.sizeDelta = new Vector2(cardWidth, __result.sizeDelta.y);
				Transform obj = ((Transform)__result).Find("Text");
				RectTransform val = (RectTransform)(object)((obj is RectTransform) ? obj : null);
				if ((Object)(object)val != (Object)null)
				{
					val.anchoredPosition = new Vector2(4f, val.anchoredPosition.y);
					val.sizeDelta = new Vector2(cardWidth - 8f, val.sizeDelta.y);
				}
				NarrowRowUtil.SetWidth((Transform)(object)__result, "Separator", cardWidth);
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("文本行宽度失败: " + ex);
		}
	}
}
