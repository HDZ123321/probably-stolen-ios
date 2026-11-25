using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using static TabletUI;

namespace BetterCashier;

[HarmonyPatch(typeof(TabletUI), "InfoRow")]
internal static class InfoRowLayoutPatch
{
	private static void Postfix(TabletSkin skin, Transform host, float y, string label, IList<TagSpec> tags, ref float __result)
	{
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)host == (Object)null || tags == null || tags.Count == 0 || (Object)(object)((Component)host).GetComponentInParent<NegotiationTabletFrame>() == (Object)null)
			{
				return;
			}
			float innerWidth = NarrowLayout.InnerWidth;
			List<RectTransform> list = new List<RectTransform>();
			for (int i = 0; i < host.childCount; i++)
			{
				Transform child = host.GetChild(i);
				RectTransform val = (RectTransform)(object)((child is RectTransform) ? child : null);
				if (!((Object)(object)val == (Object)null) && !(((Object)val).name == "Probe"))
				{
					list.Add(val);
				}
			}
			int num = tags.Count + 1;
			if (list.Count < num)
			{
				return;
			}
			int num2 = list.Count - num;
			TextMeshProUGUI component = ((Component)list[num2]).GetComponent<TextMeshProUGUI>();
			float num3 = 126f;
			if ((Object)(object)component != (Object)null)
			{
				num3 = ((TMP_Text)component).rectTransform.anchoredPosition.x + Mathf.Max(24f, ((TMP_Text)component).rectTransform.sizeDelta.x);
			}
			float num4 = Mathf.Max(24f, num3 + 4f);
			float num5 = innerWidth - 8f;
			float num6 = Mathf.Max(80f, num5 - num4);
			float num7 = 0f;
			float num8 = num4;
			int num9 = 1;
			for (int j = num2 + 1; j < list.Count; j++)
			{
				RectTransform val2 = list[j];
				float num10 = Mathf.Max(8f, val2.sizeDelta.x);
				if (num10 > num6)
				{
					if (num8 > num4)
					{
						num8 = num4;
						num7 += 27f;
						num9++;
					}
				}
				else if (num8 > num4 && num8 + num10 > num4 + num6)
				{
					num8 = num4;
					num7 += 27f;
					num9++;
				}
				val2.anchoredPosition = new Vector2(num8, 0f - (y + num7));
				num8 += num10 + 8f;
			}
			__result = num7 + 23f;
			if (num9 > 1)
			{
				ModLogger.Msg("兴趣标签换行: 标签=" + tags.Count + " 行=" + num9 + " 行高=" + __result);
			}
		}
		catch (Exception ex)
		{
			ModLogger.Msg("兴趣标签重排失败: " + ex.Message);
		}
	}
}
