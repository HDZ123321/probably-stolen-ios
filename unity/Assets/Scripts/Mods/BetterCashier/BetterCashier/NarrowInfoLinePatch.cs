using System;
using HarmonyLib;
using UnityEngine;

namespace BetterCashier;

[HarmonyPatch(typeof(TabletUI), "InfoLine")]
internal static class NarrowInfoLinePatch
{
	private static void Postfix(Transform host, string label)
	{
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)host == (Object)null || !NarrowRowUtil.InTablet(host))
			{
				return;
			}
			float num = (string.IsNullOrEmpty(label) ? 24f : 138f);
			float num2 = NarrowLayout.InnerWidth - num;
			for (int num3 = host.childCount - 1; num3 >= 0; num3--)
			{
				Transform child = host.GetChild(num3);
				if (!(((Object)child).name != "InfoValue"))
				{
					RectTransform val = (RectTransform)(object)((child is RectTransform) ? child : null);
					if ((Object)(object)val != (Object)null)
					{
						val.anchoredPosition = new Vector2(num, val.anchoredPosition.y);
						val.sizeDelta = new Vector2(num2, val.sizeDelta.y);
					}
					break;
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("信息行宽度失败: " + ex);
		}
	}
}
