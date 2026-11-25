using System;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildGunOrder")]
internal static class GunMarketLayoutPatch
{
	private static void Postfix(NegociationUIManager __instance)
	{
		try
		{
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
			float cardWidth = NarrowLayout.CardWidth;
			string localizedUI = LocHelper.GetLocalizedUI("ui_nego_market", Array.Empty<object>());
			RectTransform content = ((TabletFrame)component).content;
			bool flag = false;
			int num = 0;
			for (int i = 0; i < ((Transform)content).childCount; i++)
			{
				Transform child = ((Transform)content).GetChild(i);
				RectTransform val2 = (RectTransform)(object)((child is RectTransform) ? child : null);
				if ((Object)(object)val2 == (Object)null)
				{
					continue;
				}
				if (((Object)val2).name == "SubHeader")
				{
					flag = IsMarketHeader(val2, localizedUI);
				}
				else
				{
					if (!flag || ((Object)val2).name != "TextRow")
					{
						continue;
					}
					Transform obj = ((Transform)val2).Find("Text");
					RectTransform val3 = (RectTransform)(object)((obj is RectTransform) ? obj : null);
					if ((Object)(object)val3 != (Object)null)
					{
						WildNetworkUI.SetRect(val3, 4f, 0f, cardWidth - 8f, 28f);
						TextMeshProUGUI component2 = ((Component)val3).GetComponent<TextMeshProUGUI>();
						if ((Object)(object)component2 != (Object)null)
						{
							if (((TMP_Text)component2).fontSize > 18f)
							{
								((TMP_Text)component2).fontSize = 18f;
							}
							((TMP_Text)component2).enableAutoSizing = true;
							((TMP_Text)component2).fontSizeMin = 10f;
							((TMP_Text)component2).fontSizeMax = Mathf.Min(18f, ((TMP_Text)component2).fontSize);
						}
					}
					Transform obj2 = ((Transform)val2).Find("Separator");
					RectTransform val4 = (RectTransform)(object)((obj2 is RectTransform) ? obj2 : null);
					if ((Object)(object)val4 != (Object)null)
					{
						WildNetworkUI.SetRect(val4, 0f, 28f, cardWidth, 2f);
					}
					num++;
				}
			}
			if (num > 0)
			{
				ModLogger.Msg("枪械市场行收窄: " + num + " 行");
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("枪械市场行收窄失败: " + ex);
		}
	}

	private static bool IsMarketHeader(RectTransform header, string marketLabel)
	{
		Transform obj = ((Transform)header).Find("Text");
		RectTransform val = (RectTransform)(object)((obj is RectTransform) ? obj : null);
		if ((Object)(object)val == (Object)null)
		{
			return false;
		}
		TextMeshProUGUI component = ((Component)val).GetComponent<TextMeshProUGUI>();
		if ((Object)(object)component == (Object)null || string.IsNullOrEmpty(((TMP_Text)component).text))
		{
			return false;
		}
		string text = ((TMP_Text)component).text.Trim();
		if (!string.IsNullOrEmpty(marketLabel) && text == marketLabel.Trim())
		{
			return true;
		}
		if (text == "市场与商人" || text == "市场與商人")
		{
			return true;
		}
		if (text.IndexOf("Market", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return text.IndexOf("merchant", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		return false;
	}
}
