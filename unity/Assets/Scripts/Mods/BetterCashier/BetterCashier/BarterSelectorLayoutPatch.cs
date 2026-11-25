using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildBarter")]
internal static class BarterSelectorLayoutPatch
{
	private static string lastLog;

	private const float Factor = 0.8f;

	private const float ArrowSize = 28f;

	private static void Postfix(NegociationUIManager __instance, NegotiationTabletFrame ___frame, Button ___selectorPrev, Button ___selectorNext)
	{
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0266: Unknown result type (might be due to invalid IL or missing references)
		//IL_026b: Unknown result type (might be due to invalid IL or missing references)
		//IL_029c: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d7: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			NegotiationTabletFrame val = ___frame;
			if ((Object)(object)val == (Object)null && (Object)(object)__instance != (Object)null && (Object)(object)__instance.uiObject != (Object)null)
			{
				val = __instance.uiObject.GetComponent<NegotiationTabletFrame>();
			}
			if ((Object)(object)val == (Object)null || (Object)(object)((TabletFrame)val).footer == (Object)null)
			{
				return;
			}
			float num = 404.80002f;
			RectTransform val2 = null;
			for (int num2 = ((Transform)((TabletFrame)val).footer).childCount - 1; num2 >= 0; num2--)
			{
				Transform child = ((Transform)((TabletFrame)val).footer).GetChild(num2);
				RectTransform val3 = (RectTransform)(object)((child is RectTransform) ? child : null);
				if (!((Object)(object)val3 == (Object)null) && !(((Object)val3).name != "Selector"))
				{
					if ((Object)(object)val2 == (Object)null)
					{
						val2 = val3;
					}
					else
					{
						((Component)val3).gameObject.SetActive(false);
					}
				}
			}
			if ((Object)(object)val2 == (Object)null)
			{
				return;
			}
			Vector2 anchoredPosition = val2.anchoredPosition;
			val2.anchoredPosition = new Vector2(9.6f, anchoredPosition.y);
			val2.sizeDelta = new Vector2(num, 28f);
			object obj2;
			if (!((Object)(object)___selectorPrev != (Object)null))
			{
				Transform obj = ((Transform)val2).Find("Prev");
				obj2 = ((obj is RectTransform) ? obj : null);
			}
			else
			{
				Transform transform = ((Component)___selectorPrev).transform;
				obj2 = ((transform is RectTransform) ? transform : null);
			}
			RectTransform val4 = (RectTransform)obj2;
			object obj4;
			if (!((Object)(object)___selectorNext != (Object)null))
			{
				Transform obj3 = ((Transform)val2).Find("Next");
				obj4 = ((obj3 is RectTransform) ? obj3 : null);
			}
			else
			{
				Transform transform2 = ((Component)___selectorNext).transform;
				obj4 = ((transform2 is RectTransform) ? transform2 : null);
			}
			RectTransform val5 = (RectTransform)obj4;
			if ((Object)(object)val4 != (Object)null)
			{
				WildNetworkUI.SetRect(val4, 2f, 0f, 28f, 28f);
			}
			if ((Object)(object)val5 != (Object)null)
			{
				WildNetworkUI.SetRect(val5, num - 28f - 2f, 0f, 28f, 28f);
			}
			Transform obj5 = ((Transform)val2).Find("Label");
			RectTransform val6 = (RectTransform)(object)((obj5 is RectTransform) ? obj5 : null);
			if ((Object)(object)val6 != (Object)null)
			{
				WildNetworkUI.SetRect(val6, 34f, 0f, num - 68f, 28f);
				TextMeshProUGUI component = ((Component)val6).GetComponent<TextMeshProUGUI>();
				if ((Object)(object)component != (Object)null)
				{
					((TMP_Text)component).alignment = (TextAlignmentOptions)514;
					((TMP_Text)component).enableAutoSizing = true;
					((TMP_Text)component).fontSizeMin = 10f;
					if (((TMP_Text)component).fontSizeMax <= 0f || ((TMP_Text)component).fontSizeMax > 18f)
					{
						((TMP_Text)component).fontSizeMax = 18f;
					}
				}
			}
			string text = "以物换物箭头行: 宽=" + num.ToString("F1") + " prev=" + (((Object)(object)val4 != (Object)null) ? val4.anchoredPosition.x.ToString("F0") : "-") + " next=" + (((Object)(object)val5 != (Object)null) ? val5.anchoredPosition.x.ToString("F0") : "-") + " label=" + (((Object)(object)val6 != (Object)null) ? val6.sizeDelta.x.ToString("F0") : "-");
			if (!string.Equals(text, lastLog, StringComparison.Ordinal))
			{
				lastLog = text;
				ModLogger.Msg(text);
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("以物换物箭头行排版失败: " + ex);
		}
	}
}
