using System;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BetterCashier;

[HarmonyPatch(typeof(TabletUI), "SubHeader")]
internal static class NarrowSubHeaderPatch
{
	private static void Postfix(RectTransform __result)
	{
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)__result == (Object)null || (Object)(object)((Component)__result).GetComponentInParent<NegotiationTabletFrame>() == (Object)null)
			{
				return;
			}
			float innerWidth = NarrowLayout.InnerWidth;
			Transform obj = ((Transform)__result).Find("Plate");
			RectTransform val = (RectTransform)(object)((obj is RectTransform) ? obj : null);
			if ((Object)(object)val != (Object)null)
			{
				val.sizeDelta = new Vector2(innerWidth, val.sizeDelta.y);
			}
			Transform val2 = ((Transform)__result).Find("Text");
			TextMeshProUGUI val3 = (((Object)(object)val2 != (Object)null) ? ((Component)val2).GetComponent<TextMeshProUGUI>() : null);
			if (!((Object)(object)val3 == (Object)null))
			{
				((TMP_Text)val3).rectTransform.sizeDelta = new Vector2(innerWidth, ((TMP_Text)val3).rectTransform.sizeDelta.y);
				((TMP_Text)val3).alignment = (TextAlignmentOptions)514;
				Transform obj2 = ((Transform)__result).Find("Info");
				RectTransform val4 = (RectTransform)(object)((obj2 is RectTransform) ? obj2 : null);
				if ((Object)(object)val4 != (Object)null)
				{
					float preferredWidth = ((TMP_Text)val3).preferredWidth;
					val4.anchoredPosition = new Vector2((innerWidth + preferredWidth) * 0.5f - 5f, val4.anchoredPosition.y);
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("批发横幅宽度失败: " + ex);
		}
	}
}
