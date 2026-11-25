using System;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "GunRequirementRow", new Type[]
{
	typeof(string),
	typeof(bool),
	typeof(string)
})]
internal static class GunRequirementRowPatch
{
	private static void Postfix(NegociationUIManager __instance, string reward)
	{
		if (string.IsNullOrEmpty(reward))
		{
			return;
		}
		GameObject val = (((Object)(object)__instance != (Object)null) ? __instance.uiObject : null);
		if ((Object)(object)val == (Object)null)
		{
			return;
		}
		NegotiationTabletFrame component = val.GetComponent<NegotiationTabletFrame>();
		if ((Object)(object)component == (Object)null || (Object)(object)((TabletFrame)component).content == (Object)null)
		{
			return;
		}
		int childCount = ((Transform)((TabletFrame)component).content).childCount;
		if (childCount <= 0)
		{
			return;
		}
		RectTransform val2 = null;
		RectTransform val3 = null;
		int num = childCount - 1;
		while (num >= 0 && num >= childCount - 8)
		{
			Transform child = ((Transform)((TabletFrame)component).content).GetChild(num);
			RectTransform val4 = (RectTransform)(object)((child is RectTransform) ? child : null);
			if (!((Object)(object)val4 == (Object)null))
			{
				Transform obj = ((Transform)val4).Find("Reward");
				RectTransform val5 = (RectTransform)(object)((obj is RectTransform) ? obj : null);
				if (!((Object)(object)val5 == (Object)null))
				{
					val2 = val4;
					val3 = val5;
					break;
				}
			}
			num--;
		}
		if ((Object)(object)val2 == (Object)null || (Object)(object)val3 == (Object)null)
		{
			return;
		}
		float cardWidth = NarrowLayout.CardWidth;
		float num2 = Mathf.Clamp(cardWidth * 0.34f, 90f, 130f);
		float num3 = cardWidth - num2 - 6f;
		WildNetworkUI.SetRect(val3, num3, 0f, num2, 28f);
		Transform obj2 = ((Transform)val2).Find("Text");
		RectTransform val6 = (RectTransform)(object)((obj2 is RectTransform) ? obj2 : null);
		if ((Object)(object)val6 != (Object)null)
		{
			WildNetworkUI.SetRect(val6, 4f, 0f, Mathf.Max(60f, num3 - 8f), 28f);
			TextMeshProUGUI component2 = ((Component)val6).GetComponent<TextMeshProUGUI>();
			if ((Object)(object)component2 != (Object)null)
			{
				((TMP_Text)component2).overflowMode = (TextOverflowModes)1;
			}
		}
		Transform obj3 = ((Transform)val2).Find("Separator");
		RectTransform val7 = (RectTransform)(object)((obj3 is RectTransform) ? obj3 : null);
		if ((Object)(object)val7 != (Object)null)
		{
			WildNetworkUI.SetRect(val7, 0f, 28f, cardWidth, 2f);
		}
	}
}
