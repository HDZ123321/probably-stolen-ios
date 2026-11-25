using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterCashier;

internal static class StockingCompat
{
	private const string StockButtonKey = "option_stock_button";

	internal const float RowStep = 46f;

	private const float BaseHeight = 818f;

	private const float PaperTop = 764f;

	private const float PaperExtHeight = 43f;

	private const float ShortcutInset = 16f;

	private static bool _retryPending;

	private static bool _lastActive;

	private static bool _lastSplit;

	private static float _lastShortcutX = float.NaN;

	private static readonly Vector3[] cornerBuffer = (Vector3[])(object)new Vector3[4];

	public static void Apply(NegociationUIManager manager)
	{
		Apply(manager, allowRetry: true);
	}

	private static void Apply(NegociationUIManager manager, bool allowRetry)
	{
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_0225: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Unknown result type (might be due to invalid IL or missing references)
		//IL_0310: Unknown result type (might be due to invalid IL or missing references)
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0237: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_026c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0283: Unknown result type (might be due to invalid IL or missing references)
		//IL_028f: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)manager == (Object)null || (Object)(object)manager.uiObject == (Object)null)
		{
			return;
		}
		try
		{
			Transform transform = manager.uiObject.transform;
			RectTransform val = (RectTransform)(object)((transform is RectTransform) ? transform : null);
			if ((Object)(object)val == (Object)null)
			{
				return;
			}
			bool flag = CashierItemList.CurrentMode == CashierListMode.Buying;
			bool flag2 = BargainShortcutRow.RowWouldShow();
			bool flag3 = flag && flag2 && HasStockButton(manager);
			bool flag4 = ShouldSplitWholesale();
			bool flag5 = flag2 && ModSettings.ShowAllBargain;
			int num = ((!flag5) ? 1 : 2);
			float num2 = ((flag3 || (flag4 && !flag5)) ? 46f : 0f);
			float num3 = 46f * (float)(num - 1) + num2;
			bool flag6 = num3 > 0.5f;
			if (!flag3 && flag && flag2 && allowRetry && !_retryPending && ((Behaviour)manager).isActiveAndEnabled)
			{
				_retryPending = true;
				((MonoBehaviour)manager).StartCoroutine(RetryNextFrame(manager));
			}
			float num4 = 818f + num3;
			if (!Mathf.Approximately(val.sizeDelta.y, num4))
			{
				val.sizeDelta = new Vector2(val.sizeDelta.x, num4);
			}
			Transform val2 = ((Transform)val).Find("BetterCashierShortcuts");
			if ((Object)(object)val2 != (Object)null)
			{
				RectTransform val3 = (RectTransform)(object)((val2 is RectTransform) ? val2 : null);
				if ((Object)(object)val3 != (Object)null)
				{
					float num5 = NarrowLayout.ButtonsX;
					if (flag3)
					{
						RectTransform val4 = FindStockButton(manager);
						if ((Object)(object)val4 != (Object)null)
						{
							float num6 = VisualLeft((Transform)(object)val4, val);
							RectTransform val5 = FirstShortcut(val2);
							if ((Object)(object)val5 != (Object)null)
							{
								float num7 = VisualLeft((Transform)(object)val5, val) - val3.anchoredPosition.x;
								float num8 = NarrowLayout.InnerX + NarrowLayout.InnerWidth - 16f - 16f - 256f;
								num5 = Mathf.Clamp(num6 - num7, NarrowLayout.ButtonsX, Mathf.Max(NarrowLayout.ButtonsX, num8));
								if (!Mathf.Approximately(_lastShortcutX, num5))
								{
									_lastShortcutX = num5;
									ModLogger.Msg($"兼容布局: 一键上货外框左缘={num6:F1}，快捷键内缩={num7:F1}，快捷键行 x={num5:F1}");
								}
							}
						}
					}
					float num9 = 0f - (706f + num2);
					Vector2 anchoredPosition = val3.anchoredPosition;
					if (!Mathf.Approximately(anchoredPosition.x, num5) || !Mathf.Approximately(anchoredPosition.y, num9))
					{
						val3.anchoredPosition = new Vector2(num5, num9);
					}
					float num10 = ((num > 1) ? 88f : 42f);
					if (!Mathf.Approximately(val3.sizeDelta.y, num10))
					{
						val3.sizeDelta = new Vector2(val3.sizeDelta.x, num10);
					}
				}
			}
			Image val6 = EnsureFill(val);
			if ((Object)(object)val6 != (Object)null)
			{
				if (((Component)val6).gameObject.activeSelf != flag6)
				{
					((Component)val6).gameObject.SetActive(flag6);
				}
				if (flag6)
				{
					float num11 = 764f * (num4 / 818f);
					float num12 = Mathf.Max(43f, num11 - 764f);
					WildNetworkUI.SetRect(((Graphic)val6).rectTransform, NarrowLayout.ButtonsX, 764f, NarrowLayout.ButtonsWidth, num12);
					((Graphic)val6).color = TabletStyle.SCREEN;
				}
			}
			SellButtonTweak.Reapply();
			if (flag3 != _lastActive)
			{
				_lastActive = flag3;
				if (flag3)
				{
					ModLogger.Msg($"兼容布局: 检测到一键上货按钮，快捷键下移 {46f}，面板高 {num4}");
				}
				else if (flag && !flag2)
				{
					ModLogger.Msg("兼容布局: 快捷议价已关闭，不再为它让位，恢复原版布局");
				}
				else
				{
					ModLogger.Msg("兼容布局: 没有一键上货按钮，保持原版布局");
				}
			}
			if (flag4 != _lastSplit)
			{
				_lastSplit = flag4;
				ModLogger.Msg(flag4 ? $"分开显示让位: 批发客人 + 购买/批发两个按钮，快捷键下移 {46f}，面板高 {num4}" : "分开显示让位: 恢复单行布局");
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("顾客上货助手兼容布局失败: " + ex);
		}
	}

	private static IEnumerator RetryNextFrame(NegociationUIManager manager)
	{
		yield return null;
		_retryPending = false;
		if ((Object)(object)manager != (Object)null && (Object)(object)manager.uiObject != (Object)null)
		{
			Apply(manager, allowRetry: false);
		}
	}

	private static RectTransform FirstShortcut(Transform container)
	{
		TabletButton[] componentsInChildren = ((Component)container).GetComponentsInChildren<TabletButton>(true);
		foreach (TabletButton val in componentsInChildren)
		{
			if ((Object)(object)val != (Object)null && ((Component)val).gameObject.activeInHierarchy)
			{
				Transform transform = ((Component)val).transform;
				return (RectTransform)(object)((transform is RectTransform) ? transform : null);
			}
		}
		return null;
	}

	private static float VisualLeft(Transform target, RectTransform root)
	{
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		float num = float.MaxValue;
		bool flag = false;
		Image[] componentsInChildren = ((Component)target).GetComponentsInChildren<Image>(true);
		Rect rect;
		foreach (Image val in componentsInChildren)
		{
			if ((Object)(object)val == (Object)null || !((Behaviour)val).enabled || !((Component)val).gameObject.activeInHierarchy)
			{
				continue;
			}
			Vector3[] array = cornerBuffer;
			((Graphic)val).rectTransform.GetWorldCorners(array);
			for (int j = 0; j < 4; j++)
			{
				float x = ((Transform)root).InverseTransformPoint(array[j]).x;
				rect = root.rect;
				float num2 = x + rect.width * root.pivot.x;
				if (num2 < num)
				{
					num = num2;
				}
				flag = true;
			}
		}
		if (!flag)
		{
			RectTransform val2 = (RectTransform)(object)((target is RectTransform) ? target : null);
			if ((Object)(object)val2 != (Object)null)
			{
				Vector3[] array2 = (Vector3[])(object)new Vector3[4];
				val2.GetWorldCorners(array2);
				float x2 = ((Transform)root).InverseTransformPoint(array2[0]).x;
				rect = root.rect;
				num = x2 + rect.width * root.pivot.x;
			}
			else
			{
				num = 0f;
			}
		}
		return num;
	}

	internal static bool StockButtonPresent(NegociationUIManager manager)
	{
		try
		{
			return (Object)(object)manager != (Object)null && (Object)(object)manager.uiObject != (Object)null && (Object)(object)FindStockButton(manager) != (Object)null;
		}
		catch
		{
			return false;
		}
	}

	internal static float StockButtonRightInPanel(NegociationUIManager manager, RectTransform panel)
	{
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)manager == (Object)null || (Object)(object)panel == (Object)null)
			{
				return 0f;
			}
			RectTransform val = FindStockButton(manager);
			if ((Object)(object)val == (Object)null)
			{
				return 0f;
			}
			float num = float.MinValue;
			bool flag = false;
			Image[] componentsInChildren = ((Component)val).GetComponentsInChildren<Image>(true);
			foreach (Image val2 in componentsInChildren)
			{
				if ((Object)(object)val2 == (Object)null || !((Behaviour)val2).enabled || !((Component)val2).gameObject.activeInHierarchy)
				{
					continue;
				}
				Vector3[] array = cornerBuffer;
				((Graphic)val2).rectTransform.GetWorldCorners(array);
				for (int j = 0; j < 4; j++)
				{
					float x = ((Transform)panel).InverseTransformPoint(array[j]).x;
					Rect rect = panel.rect;
					float num2 = x + rect.width * panel.pivot.x;
					if (num2 > num)
					{
						num = num2;
					}
					flag = true;
				}
			}
			return flag ? num : 0f;
		}
		catch
		{
			return 0f;
		}
	}

	private static bool HasStockButton(NegociationUIManager manager)
	{
		return (Object)(object)FindStockButton(manager) != (Object)null;
	}

	internal static bool ShouldSplitWholesale()
	{
		try
		{
			if (ModSettings.MergeBuyWholesale || !BargainShortcutRow.RowWouldShow())
			{
				return false;
			}
			if (CashierItemList.CurrentMode != CashierListMode.Selling)
			{
				return false;
			}
			StoreClient val = CurrentClient();
			if (val == null || !val.isOfferWholesale)
			{
				return false;
			}
			EmporiumEntry instance = EmporiumEntry.Instance;
			return (Object)(object)instance != (Object)null && instance.GetAllNonOwendItemCount() != 0;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static StoreClient CurrentClient()
	{
		try
		{
			PlayerStore instance = PlayerStore.Instance;
			if (instance == null || instance.currentClientInstance == null)
			{
				return null;
			}
			return instance.currentClientInstance.GetClientBlueprint();
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static RectTransform FindStockButton(NegociationUIManager manager)
	{
		NegotiationTabletFrame component = manager.uiObject.GetComponent<NegotiationTabletFrame>();
		if ((Object)(object)component == (Object)null || (Object)(object)((TabletFrame)component).buttonHost == (Object)null)
		{
			return null;
		}
		string text = null;
		try
		{
			string localizedUI = LocHelper.GetLocalizedUI("option_stock_button", Array.Empty<object>());
			if (!string.IsNullOrEmpty(localizedUI) && localizedUI != "option_stock_button")
			{
				text = localizedUI.Trim();
			}
		}
		catch
		{
		}
		TabletButton[] componentsInChildren = ((Component)((TabletFrame)component).buttonHost).GetComponentsInChildren<TabletButton>(true);
		foreach (TabletButton val in componentsInChildren)
		{
			if ((Object)(object)val == (Object)null)
			{
				continue;
			}
			TMP_Text componentInChildren = ((Component)val).GetComponentInChildren<TMP_Text>(true);
			if (!((Object)(object)componentInChildren == (Object)null) && !string.IsNullOrEmpty(componentInChildren.text))
			{
				string text2 = componentInChildren.text.Trim();
				if ((text != null && text2 == text) || text2.Contains("上货") || text2.IndexOf("stock", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					Transform transform = ((Component)val).transform;
					return (RectTransform)(object)((transform is RectTransform) ? transform : null);
				}
			}
		}
		return null;
	}

	private static Image EnsureFill(RectTransform root)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		Transform val = ((Transform)root).Find("BetterCashierExtFill");
		if ((Object)(object)val != (Object)null)
		{
			return ((Component)val).GetComponent<Image>();
		}
		Image val2 = TabletUI.NewFlat((Transform)(object)root, "BetterCashierExtFill", NarrowLayout.ButtonsX, 764f, NarrowLayout.ButtonsWidth, 43f, TabletStyle.SCREEN, false);
		if ((Object)(object)val2 != (Object)null)
		{
			((Graphic)val2).raycastTarget = false;
			((Component)val2).transform.SetSiblingIndex(0);
		}
		return val2;
	}
}
