using System;
using HarmonyLib;
using UnityEngine;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "CreateWindow")]
internal static class SettingsButtonPatch
{
	private const string ButtonName = "BetterCashierSettingsButton";

	private const float ButtonWidth = 72f;

	private const float Gap = 8f;

	private static string lastPlaced;

	internal static void Place(NegociationUIManager manager)
	{
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)manager == (Object)null || (Object)(object)manager.uiObject == (Object)null)
			{
				return;
			}
			NegotiationTabletFrame component = manager.uiObject.GetComponent<NegotiationTabletFrame>();
			if ((Object)(object)component == (Object)null || (Object)(object)component.resizeButton == (Object)null)
			{
				return;
			}
			Transform transform = ((Component)component.resizeButton).transform;
			RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
			if ((Object)(object)val == (Object)null)
			{
				return;
			}
			Transform parent = ((Transform)val).parent;
			RectTransform val2 = (RectTransform)(object)((parent is RectTransform) ? parent : null);
			if ((Object)(object)val2 == (Object)null)
			{
				return;
			}
			Transform obj = ((Transform)val2).Find("BetterCashierSettingsButton");
			RectTransform val3 = (RectTransform)(object)((obj is RectTransform) ? obj : null);
			if ((Object)(object)val3 == (Object)null)
			{
				return;
			}
			object obj2;
			if (!((Object)(object)component.bargainButton != (Object)null))
			{
				obj2 = null;
			}
			else
			{
				Transform transform2 = ((Component)component.bargainButton).transform;
				obj2 = ((transform2 is RectTransform) ? transform2 : null);
			}
			RectTransform val4 = (RectTransform)obj2;
			float num = val.anchoredPosition.x;
			if ((Object)(object)val4 != (Object)null && (Object)(object)((Transform)val4).parent == (Object)(object)val2)
			{
				num = Mathf.Min(num, val4.anchoredPosition.x);
			}
			float num2 = num - 72f - 8f;
			Vector2 anchoredPosition = val3.anchoredPosition;
			if (!Mathf.Approximately(anchoredPosition.x, num2))
			{
				val3.anchoredPosition = new Vector2(num2, anchoredPosition.y);
				string text = "x=" + num2.ToString("F0") + " 参照左=" + num.ToString("F0");
				if (text != lastPlaced)
				{
					lastPlaced = text;
					ModLogger.Msg("设置按钮位置: " + text);
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("设置按钮重排失败: " + ex);
		}
	}

	private static void Postfix(NegociationUIManager __instance)
	{
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Expected O, but got Unknown
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)__instance == (Object)null || (Object)(object)__instance.uiObject == (Object)null)
			{
				return;
			}
			NegotiationTabletFrame component = __instance.uiObject.GetComponent<NegotiationTabletFrame>();
			if ((Object)(object)component == (Object)null || (Object)(object)component.resizeButton == (Object)null)
			{
				return;
			}
			Transform transform = ((Component)component.resizeButton).transform;
			RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
			if ((Object)(object)val == (Object)null)
			{
				return;
			}
			Transform parent = ((Transform)val).parent;
			RectTransform val2 = (RectTransform)(object)((parent is RectTransform) ? parent : null);
			if ((Object)(object)val2 == (Object)null || (Object)(object)((Transform)val2).Find("BetterCashierSettingsButton") != (Object)null)
			{
				return;
			}
			object obj;
			if (!((Object)(object)component.bargainButton != (Object)null))
			{
				obj = null;
			}
			else
			{
				Transform transform2 = ((Component)component.bargainButton).transform;
				obj = ((transform2 is RectTransform) ? transform2 : null);
			}
			RectTransform val3 = (RectTransform)obj;
			TabletButton val4 = TabletUI.SmallButton((TabletSkin)(object)component, (Transform)(object)val2, 0f, 0f, 72f, val.sizeDelta.y, LocText.SettingsButton, (Action)delegate
			{
				SettingsPanel.Toggle();
			});
			if (!((Object)(object)val4 == (Object)null))
			{
				RectTransform val5 = (RectTransform)((Component)val4).transform;
				((Object)val5).name = "BetterCashierSettingsButton";
				val5.anchorMin = val.anchorMin;
				val5.anchorMax = val.anchorMax;
				val5.pivot = val.pivot;
				val5.sizeDelta = new Vector2(72f, val.sizeDelta.y);
				float num = val.anchoredPosition.x;
				if ((Object)(object)val3 != (Object)null)
				{
					num = Mathf.Min(num, val3.anchoredPosition.x);
				}
				val5.anchoredPosition = new Vector2(num - 72f - 8f, val.anchoredPosition.y);
				((Transform)val5).SetAsLastSibling();
				ModLogger.Msg("设置按钮已创建: x=" + val5.anchoredPosition.x.ToString("F0") + " y=" + val5.anchoredPosition.y.ToString("F0"));
				Place(__instance);
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("设置按钮创建失败: " + ex);
		}
	}
}
