using System;
using HarmonyLib;
using UnityEngine;

namespace BetterCashier;

[HarmonyPatch(typeof(BargainUIManager), "DockToTablet")]
internal static class NarrowBargainDockPatch
{
	private static float dockedWidth = -1f;

	private static bool dockedLeft;

	private static readonly string[] ShellParts = new string[5] { "Plate", "Frame", "Scanlines", "Line", "Spine" };

	private static void Postfix(BargainUIManager __instance, ZoomFollower ___follower)
	{
		try
		{
			if (!((Object)(object)__instance == (Object)null) && !((Object)(object)__instance.uiObject == (Object)null) && !((Object)(object)NegociationUIManager.Instance == (Object)null) && !((Object)(object)NegociationUIManager.Instance.uiObject == (Object)null))
			{
				Transform transform = NegociationUIManager.Instance.uiObject.transform;
				RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
				Transform transform2 = __instance.uiObject.transform;
				RectTransform val2 = (RectTransform)(object)((transform2 is RectTransform) ? transform2 : null);
				if (!((Object)(object)val == (Object)null) && !((Object)(object)val2 == (Object)null))
				{
					DockPanel(val2, val, ___follower);
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("议价面板对齐失败: " + ex);
		}
	}

	internal static void RedockBargain()
	{
		try
		{
			BargainUIManager instance = BargainUIManager.Instance;
			if (!((Object)(object)instance == (Object)null) && !((Object)(object)instance.uiObject == (Object)null) && instance.uiObject.activeSelf && !((Object)(object)NegociationUIManager.Instance == (Object)null) && !((Object)(object)NegociationUIManager.Instance.uiObject == (Object)null))
			{
				Transform transform = NegociationUIManager.Instance.uiObject.transform;
				RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
				Transform transform2 = instance.uiObject.transform;
				RectTransform val2 = (RectTransform)(object)((transform2 is RectTransform) ? transform2 : null);
				if (!((Object)(object)val == (Object)null) && !((Object)(object)val2 == (Object)null))
				{
					DockPanel(val2, val, instance.uiObject.GetComponent<ZoomFollower>());
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("议价面板重新贴合失败: " + ex);
		}
	}

	internal static void RefreshDockIfStale()
	{
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)BargainUIManager.Instance == (Object)null || (Object)(object)BargainUIManager.Instance.uiObject == (Object)null || !BargainUIManager.Instance.uiObject.activeSelf)
		{
			return;
		}
		bool flag = Mathf.Abs(dockedWidth - NarrowLayout.PanelWidth) >= 0.5f || dockedLeft != ModSettings.BargainLeft;
		if (!flag)
		{
			try
			{
				object obj;
				if (!((Object)(object)NegociationUIManager.Instance != (Object)null))
				{
					obj = null;
				}
				else
				{
					Transform transform = NegociationUIManager.Instance.uiObject.transform;
					obj = ((transform is RectTransform) ? transform : null);
				}
				RectTransform val = (RectTransform)obj;
				Transform transform2 = BargainUIManager.Instance.uiObject.transform;
				RectTransform val2 = (RectTransform)(object)((transform2 is RectTransform) ? transform2 : null);
				if ((Object)(object)val != (Object)null && (Object)(object)val2 != (Object)null)
				{
					float panelWidth = ((val2.sizeDelta.x > 1f) ? val2.sizeDelta.x : 400f);
					float num = val.anchoredPosition.x + PanelOffsetX(NarrowLayout.PanelWidth, panelWidth, dockedLeft) * ((Transform)val).localScale.x;
					if (Mathf.Abs(val2.anchoredPosition.x - num) > 8f)
					{
						flag = true;
						ModLogger.Msg("议价面板跑位，重新贴合: 实际=" + val2.anchoredPosition.x.ToString("F0") + " 期望=" + num.ToString("F0"));
					}
				}
			}
			catch (Exception)
			{
			}
		}
		if (flag)
		{
			RedockBargain();
		}
	}

	private static float PanelOffsetX(float tabletWidth, float panelWidth, bool left)
	{
		if (left)
		{
			return 0f - ((tabletWidth + panelWidth) * 0.5f - 26f);
		}
		if (!(Mathf.Abs(tabletWidth - 644f) < 0.5f))
		{
			return (tabletWidth + panelWidth) * 0.5f - 46f;
		}
		return 476f;
	}

	internal static void DockPanel(RectTransform panel, RectTransform tablet, ZoomFollower follower)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)panel == (Object)null) && !((Object)(object)tablet == (Object)null))
		{
			float x = ((Transform)tablet).localScale.x;
			float panelWidth = ((panel.sizeDelta.x > 1f) ? panel.sizeDelta.x : 400f);
			float panelWidth2 = NarrowLayout.PanelWidth;
			bool bargainLeft = ModSettings.BargainLeft;
			float num = PanelOffsetX(panelWidth2, panelWidth, bargainLeft);
			panel.anchoredPosition = tablet.anchoredPosition + new Vector2(num * x, 0f);
			MirrorShell(panel, bargainLeft);
			if ((Object)(object)follower != (Object)null)
			{
				follower.SetTarget((Transform)(object)tablet, 1f, x);
			}
			dockedWidth = panelWidth2;
			dockedLeft = bargainLeft;
		}
	}

	private static void MirrorShell(RectTransform panel, bool mirror)
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		BargainMirrorMarker bargainMirrorMarker = ((Component)panel).GetComponent<BargainMirrorMarker>();
		if ((Object)(object)bargainMirrorMarker == (Object)null)
		{
			bargainMirrorMarker = ((Component)panel).gameObject.AddComponent<BargainMirrorMarker>();
		}
		if (bargainMirrorMarker.mirrored == mirror)
		{
			return;
		}
		float num = ((panel.sizeDelta.x > 1f) ? panel.sizeDelta.x : 400f);
		float num2 = (mirror ? (-1f) : 1f);
		string[] shellParts = ShellParts;
		foreach (string text in shellParts)
		{
			Transform obj = ((Transform)panel).Find(text);
			RectTransform val = (RectTransform)(object)((obj is RectTransform) ? obj : null);
			if (!((Object)(object)val == (Object)null))
			{
				Vector2 anchoredPosition = val.anchoredPosition;
				Vector3 localScale = ((Transform)val).localScale;
				((Transform)val).localScale = new Vector3(num2 * Mathf.Abs(localScale.x), localScale.y, localScale.z);
				val.anchoredPosition = new Vector2(num - anchoredPosition.x, anchoredPosition.y);
			}
		}
		Transform obj2 = ((Transform)panel).Find("Inner");
		RectTransform val2 = (RectTransform)(object)((obj2 is RectTransform) ? obj2 : null);
		if ((Object)(object)val2 != (Object)null)
		{
			Vector2 anchoredPosition2 = val2.anchoredPosition;
			val2.anchoredPosition = new Vector2(num - anchoredPosition2.x - val2.sizeDelta.x, anchoredPosition2.y);
		}
		bargainMirrorMarker.mirrored = mirror;
	}
}
