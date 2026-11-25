using System;
using UnityEngine;
using UnityEngine.UI;

namespace BetterCashier;

internal static class NarrowLayout
{
	private static string lastConfirmLog;

	public const float BaseButtonRowY = 706f;

	private static int confirmBuildStart = -1;

	public static float Factor
	{
		get
		{
			if (!ModSettings.NarrowPanel)
			{
				return 1f;
			}
			return 0.8f;
		}
	}

	public static float PanelWidth => 644f * Factor;

	public static float InnerX => 48f * Factor;

	public static float InnerWidth => 530f * Factor;

	public static float CardWidth => 502f * Factor;

	public static float ButtonsX => 32f * Factor;

	public static float ButtonsWidth => 562f * Factor;

	public static void Apply(NegociationUIManager manager)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)manager == (Object)null || (Object)(object)manager.uiObject == (Object)null)
		{
			return;
		}
		Transform transform = manager.uiObject.transform;
		RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
		if ((Object)(object)val == (Object)null)
		{
			return;
		}
		try
		{
			val.sizeDelta = new Vector2(PanelWidth, val.sizeDelta.y);
			Remap((Transform)(object)val, "Screen", 32f, 562f);
			Remap((Transform)(object)val, "Section", 48f, 530f);
			Remap((Transform)(object)val, "Frame", 46f, 534f);
			Remap((Transform)(object)val, "Buttons", 32f, 562f);
			Remap((Transform)(object)val, "ClientName", 48f, 530f);
			Remap((Transform)(object)val, "ClientSubtitle", 48f, 530f);
			Remap((Transform)(object)val, "Confirm", 48f, 530f);
			Transform obj = ((Transform)val).Find("Confirm");
			RectTransform val2 = (RectTransform)(object)((obj is RectTransform) ? obj : null);
			if ((Object)(object)val2 != (Object)null)
			{
				Remap((Transform)(object)val2, "Frame", -2f, 534f);
				Remap((Transform)(object)val2, "Text", 24f, 482f);
				Remap((Transform)(object)val2, "Buttons", 0f, 530f);
				if (((Component)val2).gameObject.activeInHierarchy)
				{
					CenterConfirmButtons(manager);
				}
			}
			Move((Transform)(object)val, "Resize", 486f);
			Move((Transform)(object)val, "Bargain", 522f);
			Move((Transform)(object)val, "Close", 558f);
			SettingsButtonPatch.Place(manager);
			Transform obj2 = ((Transform)val).Find("Section");
			RectTransform val3 = (RectTransform)(object)((obj2 is RectTransform) ? obj2 : null);
			if ((Object)(object)val3 != (Object)null)
			{
				Remap((Transform)(object)val3, "HeaderPlate", 0f, 530f);
				Remap((Transform)(object)val3, "HeaderText", 0f, 530f);
				Remap((Transform)(object)val3, "Info", 0f, 530f);
				Remap((Transform)(object)val3, "SeparatorTop", 0f, 530f);
				Remap((Transform)(object)val3, "SeparatorBottom", 0f, 530f);
				Remap((Transform)(object)val3, "Body", 0f, 530f);
				Remap((Transform)(object)val3, "Footer", 0f, 530f);
				RemapArrows(val3);
				Transform obj3 = ((Transform)val3).Find("Body");
				RectTransform val4 = (RectTransform)(object)((obj3 is RectTransform) ? obj3 : null);
				if ((Object)(object)val4 != (Object)null)
				{
					Move((Transform)(object)val4, "Scrollbar", 520f);
				}
			}
			CompressInfoBlock(manager);
			NarrowFooter(manager);
			SmallZoomProfile(manager);
			RestoreSavedZoom(manager);
			StockingCompat.Apply(manager);
			RepMultiplierLine.Apply(manager);
			SettingsPanel.ApplyTabletArt(SettingsPanel.IsOpen);
			NarrowBargainDockPatch.RefreshDockIfStale();
		}
		catch (Exception ex)
		{
			ModLogger.Error("窄面板布局失败: " + ex);
		}
	}

	private static void CompressInfoBlock(NegociationUIManager manager)
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		NegotiationTabletFrame component = manager.uiObject.GetComponent<NegotiationTabletFrame>();
		if ((Object)(object)component == (Object)null)
		{
			return;
		}
		float innerWidth = InnerWidth;
		float num = 46f;
		RectTransform infoHost = ((TabletFrame)component).infoHost;
		if ((Object)(object)infoHost != (Object)null && ((Component)((TabletFrame)component).infoHost).gameObject.activeSelf)
		{
			float y = infoHost.sizeDelta.y;
			if (y > 0f)
			{
				WildNetworkUI.SetRect(infoHost, 0f, 46f, innerWidth, y);
				num = 46f + y + 8f;
			}
			else
			{
				num = 46f;
			}
		}
		if ((Object)(object)((TabletFrame)component).separatorTop != (Object)null && ((Component)((TabletFrame)component).separatorTop).gameObject.activeSelf)
		{
			WildNetworkUI.SetRect(((Graphic)((TabletFrame)component).separatorTop).rectTransform, 0f, num, innerWidth, 2f);
			num += 10f;
		}
		float num2 = Mathf.Max(0f, 432f - num);
		WildNetworkUI.SetRect(((TabletFrame)component).body, 0f, num, innerWidth, num2);
		if ((Object)(object)((TabletFrame)component).arrowsWatermark != (Object)null)
		{
			WildNetworkUI.SetRect(((Graphic)((TabletFrame)component).arrowsWatermark).rectTransform, 265f * Factor - 97f, num + (num2 - 259f) * 0.5f, 194f, 259f);
		}
	}

	internal static void MarkConfirmBuild(NegociationUIManager manager)
	{
		confirmBuildStart = -1;
		try
		{
			if (!((Object)(object)manager == (Object)null) && !((Object)(object)manager.uiObject == (Object)null))
			{
				NegotiationTabletFrame component = manager.uiObject.GetComponent<NegotiationTabletFrame>();
				if (!((Object)(object)component == (Object)null) && !((Object)(object)component.confirmButtonHost == (Object)null))
				{
					confirmBuildStart = ((Transform)component.confirmButtonHost).childCount;
				}
			}
		}
		catch (Exception)
		{
			confirmBuildStart = -1;
		}
	}

	internal static void CenterConfirmButtons(NegociationUIManager manager)
	{
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_025b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0265: Unknown result type (might be due to invalid IL or missing references)
		//IL_0273: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)manager == (Object)null || (Object)(object)manager.uiObject == (Object)null)
		{
			return;
		}
		NegotiationTabletFrame component = manager.uiObject.GetComponent<NegotiationTabletFrame>();
		if ((Object)(object)component == (Object)null || (Object)(object)component.confirmButtonHost == (Object)null)
		{
			return;
		}
		RectTransform confirmButtonHost = component.confirmButtonHost;
		Transform transform = manager.uiObject.transform;
		RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
		float num = 530f * Factor;
		object obj;
		if (!((Object)(object)val != (Object)null))
		{
			obj = null;
		}
		else
		{
			Transform obj2 = ((Transform)val).Find("Confirm");
			obj = ((obj2 is RectTransform) ? obj2 : null);
		}
		RectTransform val2 = (RectTransform)obj;
		if ((Object)(object)val2 != (Object)null)
		{
			val2.sizeDelta = new Vector2(num, val2.sizeDelta.y);
			Transform obj3 = ((Transform)val2).Find("Frame");
			RectTransform val3 = (RectTransform)(object)((obj3 is RectTransform) ? obj3 : null);
			if ((Object)(object)val3 != (Object)null)
			{
				val3.sizeDelta = new Vector2(534f * Factor, val3.sizeDelta.y);
			}
			Transform obj4 = ((Transform)val2).Find("Text");
			RectTransform val4 = (RectTransform)(object)((obj4 is RectTransform) ? obj4 : null);
			if ((Object)(object)val4 != (Object)null)
			{
				val4.sizeDelta = new Vector2(482f * Factor, val4.sizeDelta.y);
			}
		}
		confirmButtonHost.sizeDelta = new Vector2(num, confirmButtonHost.sizeDelta.y);
		int num2 = 0;
		if (confirmBuildStart >= 0 && confirmBuildStart < ((Transform)confirmButtonHost).childCount)
		{
			num2 = confirmBuildStart;
		}
		for (int i = 0; i < num2; i++)
		{
			Transform child = ((Transform)confirmButtonHost).GetChild(i);
			RectTransform val5 = (RectTransform)(object)((child is RectTransform) ? child : null);
			if ((Object)(object)val5 != (Object)null && ((Component)val5).gameObject.activeSelf)
			{
				((Component)val5).gameObject.SetActive(false);
			}
		}
		float num3 = 0f;
		int num4 = 0;
		for (int j = num2; j < ((Transform)confirmButtonHost).childCount; j++)
		{
			Transform child2 = ((Transform)confirmButtonHost).GetChild(j);
			RectTransform val6 = (RectTransform)(object)((child2 is RectTransform) ? child2 : null);
			if (!((Object)(object)val6 == (Object)null) && ((Component)val6).gameObject.activeSelf)
			{
				num3 += val6.sizeDelta.x;
				num4++;
			}
		}
		if (num4 == 0)
		{
			return;
		}
		num3 += 16f * (float)(num4 - 1);
		float num5 = Mathf.Max(0f, (num - num3) * 0.5f);
		for (int k = num2; k < ((Transform)confirmButtonHost).childCount; k++)
		{
			Transform child3 = ((Transform)confirmButtonHost).GetChild(k);
			RectTransform val7 = (RectTransform)(object)((child3 is RectTransform) ? child3 : null);
			if (!((Object)(object)val7 == (Object)null) && ((Component)val7).gameObject.activeSelf)
			{
				val7.anchoredPosition = new Vector2(num5, val7.anchoredPosition.y);
				num5 += val7.sizeDelta.x + 16f;
			}
		}
		if (ModLogger.Verbose)
		{
			string text = "确认框按钮: 宽=" + num.ToString("F0") + " 按钮数=" + num4 + " 起点=" + Mathf.Max(0f, (num - num3) * 0.5f).ToString("F0") + " 本轮起始=" + num2;
			if (!string.Equals(text, lastConfirmLog, StringComparison.Ordinal))
			{
				lastConfirmLog = text;
				ModLogger.Msg(text);
			}
		}
	}

	private static void Remap(Transform parent, string name, float x, float width)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		Transform val = parent.Find(name);
		if (!((Object)(object)val == (Object)null))
		{
			RectTransform val2 = (RectTransform)(object)((val is RectTransform) ? val : null);
			if (!((Object)(object)val2 == (Object)null))
			{
				Vector2 anchoredPosition = val2.anchoredPosition;
				val2.anchoredPosition = new Vector2(x * Factor, anchoredPosition.y);
				val2.sizeDelta = new Vector2(width * Factor, val2.sizeDelta.y);
			}
		}
	}

	private static void Move(Transform parent, string name, float x)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		Transform val = parent.Find(name);
		if (!((Object)(object)val == (Object)null))
		{
			RectTransform val2 = (RectTransform)(object)((val is RectTransform) ? val : null);
			if (!((Object)(object)val2 == (Object)null))
			{
				Vector2 anchoredPosition = val2.anchoredPosition;
				val2.anchoredPosition = new Vector2(x * Factor, anchoredPosition.y);
			}
		}
	}

	private static void RemapArrows(RectTransform section)
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		Transform val = ((Transform)section).Find("Arrows");
		if (!((Object)(object)val == (Object)null))
		{
			RectTransform val2 = (RectTransform)(object)((val is RectTransform) ? val : null);
			if (!((Object)(object)val2 == (Object)null))
			{
				Vector2 anchoredPosition = val2.anchoredPosition;
				val2.anchoredPosition = new Vector2(265f * Factor - 97f, anchoredPosition.y);
			}
		}
	}

	private static void SmallZoomProfile(NegociationUIManager manager)
	{
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		StoreUI component = manager.uiObject.GetComponent<StoreUI>();
		if ((Object)(object)component == (Object)null)
		{
			return;
		}
		ZoomScalePatch.ApplyScales(component);
		float smallScale = ModSettings.SmallScale;
		if (SavedLevel(component.identifier) != 2)
		{
			return;
		}
		Transform val = (((Object)(object)component.zoomRoot != (Object)null) ? component.zoomRoot : ((Component)component).transform);
		if (!((Object)(object)val == (Object)null))
		{
			UIDragHandler component2 = ((Component)val).GetComponent<UIDragHandler>();
			if ((Object)(object)component2 != (Object)null)
			{
				component2.SetHomeScale(smallScale);
			}
			val.localScale = new Vector3(smallScale, smallScale, val.localScale.z);
		}
	}

	private static void RestoreSavedZoom(NegociationUIManager manager)
	{
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		StoreUI component = manager.uiObject.GetComponent<StoreUI>();
		if ((Object)(object)component == (Object)null || !component.zoomable)
		{
			return;
		}
		int num = SavedLevel(component.identifier);
		float num2 = num switch
		{
			2 => component.zoomScaleAlt, 
			3 => component.zoomScaleAlt2, 
			_ => component.zoomScaleNormal, 
		};
		if (num2 <= 0.01f)
		{
			num2 = 1f;
		}
		Transform val = (((Object)(object)component.zoomRoot != (Object)null) ? component.zoomRoot : ((Component)component).transform);
		if (!((Object)(object)val == (Object)null))
		{
			UIDragHandler component2 = ((Component)val).GetComponent<UIDragHandler>();
			if ((Object)(object)component2 != (Object)null)
			{
				component2.SetHomeScale(num2);
			}
			float num3 = (((Object)(object)component2 != (Object)null) ? (num2 * component2.DockScaleRatio) : num2);
			float x = val.localScale.x;
			if (!(Mathf.Abs(x - num3) <= 0.001f))
			{
				val.localScale = new Vector3(num3, num3, val.localScale.z);
				ModLogger.Msg("缩放校正: 档位=" + num + " 基准=" + num2.ToString("0.###") + " 停靠比例=" + (((Object)(object)component2 != (Object)null) ? component2.DockScaleRatio.ToString("0.###") : "-") + " " + x.ToString("0.###") + "→" + num3.ToString("0.###"));
			}
		}
	}

	private static int SavedLevel(string identifier)
	{
		try
		{
			PlayerStore instance = PlayerStore.Instance;
			if (instance == null || instance.storeUIZoomLevels == null || string.IsNullOrEmpty(identifier))
			{
				return 1;
			}
			int value;
			return (!instance.storeUIZoomLevels.TryGetValue(identifier, out value)) ? 1 : value;
		}
		catch
		{
			return 1;
		}
	}

	private static void NarrowFooter(NegociationUIManager manager)
	{
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		TabletFrame component = manager.uiObject.GetComponent<TabletFrame>();
		if ((Object)(object)component == (Object)null || (Object)(object)component.footer == (Object)null)
		{
			return;
		}
		bool flag = DealPnlFooter.ReserveSpace();
		for (int i = 0; i < ((Transform)component.footer).childCount; i++)
		{
			Transform child = ((Transform)component.footer).GetChild(i);
			RectTransform val = (RectTransform)(object)((child is RectTransform) ? child : null);
			if ((Object)(object)val == (Object)null || ((Object)val).name == "BetterCashierPnl")
			{
				continue;
			}
			Vector2 anchoredPosition = val.anchoredPosition;
			val.anchoredPosition = new Vector2(12f * Factor, anchoredPosition.y);
			val.sizeDelta = new Vector2(506f * Factor, val.sizeDelta.y);
			if (!(((Object)val).name == "Selector"))
			{
				Remap((Transform)(object)val, "Label", 0f, 260f);
				Remap((Transform)(object)val, "Value", 206f, 300f);
				Remap((Transform)(object)val, "Dots", 2f, 502f);
				if (flag)
				{
					DealPnlFooter.CompressRow(val, Factor);
				}
			}
		}
		DealPnlFooter.Apply(component, flag, 12f * Factor, 506f * Factor);
		CrimeBar.Apply(component, 506f * Factor);
	}
}
