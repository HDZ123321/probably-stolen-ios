using System;
using HarmonyLib;
using UnityEngine;

namespace BetterCashier;

[HarmonyPatch(typeof(TabletUI), "ListRow")]
internal static class NarrowListRowPatch
{
	private static void Postfix(TabletListRow __result)
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)__result == (Object)null || !NarrowRowUtil.InTablet(((Component)__result).transform))
			{
				return;
			}
			float cardWidth = NarrowLayout.CardWidth;
			Transform transform = ((Component)__result).transform;
			RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
			if ((Object)(object)val != (Object)null)
			{
				val.sizeDelta = new Vector2(cardWidth, val.sizeDelta.y);
			}
			Transform val2 = (((Object)(object)val != (Object)null) ? ((Transform)val).Find("Visuals") : null);
			if ((Object)(object)val2 != (Object)null)
			{
				RectTransform val3 = (RectTransform)(object)((val2 is RectTransform) ? val2 : null);
				if ((Object)(object)val3 != (Object)null)
				{
					val3.sizeDelta = new Vector2(cardWidth, val3.sizeDelta.y);
				}
				float num = cardWidth - 130f - 6f;
				NarrowRowUtil.SetX(val2, "Right", num, 130f);
				NarrowRowUtil.SetX(val2, "Name", 12f, num - 12f - 8f);
				NarrowRowUtil.SetWidth(val2, "Separator", cardWidth);
			}
			if ((Object)(object)val != (Object)null)
			{
				NarrowRowUtil.SetWidth((Transform)(object)val, "Frame", cardWidth);
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("情报行宽度失败: " + ex);
		}
	}
}
