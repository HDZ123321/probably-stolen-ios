using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterCashier;

internal static class SellButtonTweak
{
	private const float Height = 42f;

	private const float Padding = 32f;

	private const float MinWidth = 96f;

	private const float MaxWidth = 256f;

	private const float RightMargin = 16f;

	private static string lastSummary;

	private static string lastVerdict;

	private static string lastWholesaleDetail;

	private static Action relayout;

	private const float VanillaWidth = 256f;

	internal static void Reapply()
	{
		Action action = relayout;
		if (action == null)
		{
			return;
		}
		try
		{
			action();
		}
		catch (Exception ex)
		{
			ModLogger.Error("主按钮重排失败: " + ex);
		}
	}

	private static string ShortCta(string key)
	{
		try
		{
			string localizedUI = LocHelper.GetLocalizedUI(key, new object[1] { 1 });
			string localizedUI2 = LocHelper.GetLocalizedUI(key, new object[1] { 2 });
			if (string.IsNullOrEmpty(localizedUI))
			{
				return null;
			}
			int num = -1;
			for (int i = 0; i < localizedUI.Length; i++)
			{
				char c = localizedUI[i];
				if (char.IsDigit(c) || c == '(' || c == '（')
				{
					num = i;
					break;
				}
			}
			if (num > 0)
			{
				string text = localizedUI.Substring(0, num).Trim();
				if (text.Length > 0)
				{
					return text;
				}
			}
			if (string.IsNullOrEmpty(localizedUI2))
			{
				return localizedUI.Trim();
			}
			int num2 = Mathf.Min(localizedUI.Length, localizedUI2.Length);
			int j;
			for (j = 0; j < num2 && localizedUI[j] == localizedUI2[j]; j++)
			{
			}
			string text2 = localizedUI.Substring(0, j).TrimEnd();
			return (text2.Length > 0) ? text2 : localizedUI.Trim();
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static string VanillaSellLabel()
	{
		try
		{
			NegociationUIManager instance = NegociationUIManager.Instance;
			int num = (((Object)(object)instance != (Object)null) ? instance.GetSellableItem().Count : 0);
			string localizedUI = LocHelper.GetLocalizedUI("ui_nego_sell_items", new object[1] { num });
			return string.IsNullOrEmpty(localizedUI) ? null : localizedUI;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static string VanillaBuyLabel()
	{
		try
		{
			int num = TotalNonOwnedCount();
			PlayerStore instance = PlayerStore.Instance;
			StoreClient val = ((instance != null && instance.currentClientInstance != null) ? instance.currentClientInstance.GetClientBlueprint() : null);
			if (val != null && val.isMultiBuyDisabled && num > 1)
			{
				num = 1;
			}
			string localizedUI = LocHelper.GetLocalizedUI("ui_nego_buy_items", new object[1] { num });
			return string.IsNullOrEmpty(localizedUI) ? null : localizedUI;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static string WholesaleLabel()
	{
		try
		{
			string localizedUI = LocHelper.GetLocalizedUI("ui_nego_accept_wholesale", Array.Empty<object>());
			if (string.IsNullOrEmpty(localizedUI))
			{
				return LocText.Wholesale;
			}
			if (localizedUI.IndexOf("批发", StringComparison.Ordinal) >= 0)
			{
				return "批发";
			}
			int num = localizedUI.IndexOf("wholesale", StringComparison.OrdinalIgnoreCase);
			if (num >= 0)
			{
				return LocText.Capitalize(localizedUI.Substring(num).Trim());
			}
			return localizedUI;
		}
		catch (Exception)
		{
			return LocText.Wholesale;
		}
	}

	private static int CounterItemCount()
	{
		try
		{
			EmporiumEntry instance = EmporiumEntry.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return 0;
			}
			return instance.GetNonOwnedItemsBack().Count;
		}
		catch (Exception)
		{
			return 0;
		}
	}

	private static int TotalNonOwnedCount()
	{
		try
		{
			EmporiumEntry instance = EmporiumEntry.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return 0;
			}
			return instance.GetAllNonOwendItemCount();
		}
		catch (Exception)
		{
			return 0;
		}
	}

	public static void Apply(NegociationUIManager manager, TabletButton primary, TabletButton secondary, string shortLabelKey, bool selling)
	{
		if ((Object)(object)manager == (Object)null || (Object)(object)primary == (Object)null || (Object)(object)manager.uiObject == (Object)null)
		{
			return;
		}
		NegotiationTabletFrame component = manager.uiObject.GetComponent<NegotiationTabletFrame>();
		if ((Object)(object)component == (Object)null || (Object)(object)((TabletFrame)component).buttonHost == (Object)null || (Object)(object)primary.label == (Object)null || (Object)(object)((Component)primary).transform.parent != (Object)(object)((TabletFrame)component).buttonHost)
		{
			return;
		}
		relayout = delegate
		{
			Apply(manager, primary, secondary, shortLabelKey, selling);
		};
		bool flag = (Object)(object)secondary != (Object)null && (Object)(object)((Component)secondary).transform.parent == (Object)(object)((TabletFrame)component).buttonHost && (Object)(object)((Component)secondary).gameObject != (Object)null;
		if (!selling && CashierItemList.IsDonationClient())
		{
			Layout(manager, component, primary, ((TMP_Text)primary.label).text, "捐赠", forceLabel: true);
			return;
		}
		if (selling)
		{
			if (flag && !ModSettings.MergeBuyWholesale)
			{
				LayoutSeparate(manager, component, primary, secondary);
				return;
			}
			int num = CounterItemCount();
			int num2 = TotalNonOwnedCount();
			bool flag2 = num > 0 && num >= num2;
			bool flag3 = flag && RefreshWholesale(secondary);
			bool flag4 = CanBuyCounter();
			bool flag5 = flag && (num == 0 || (flag2 && (flag3 || !flag4)));
			if (flag && !flag5 && !flag4 && flag3)
			{
				flag5 = true;
			}
			string text = string.Format("旗标={0} 批发按钮={1} 自身激活={2} 层级激活={3} 柜台件数={4}/{5} 全上柜={6} 批发可点={7} 购买可点={8} 显示={9}", flag, (Object)(object)secondary != (Object)null, (Object)(object)secondary != (Object)null && ((Component)secondary).gameObject.activeSelf, (Object)(object)secondary != (Object)null && ((Component)secondary).gameObject.activeInHierarchy, num, num2, flag2, flag3, flag4, flag5 ? "批发" : "购买");
			if (text != lastVerdict)
			{
				lastVerdict = text;
				ModLogger.Msg("主按钮判断: " + text);
			}
			TabletButton val = (flag5 ? secondary : primary);
			TabletButton val2 = (flag5 ? primary : secondary);
			if ((Object)(object)val2 != (Object)null && (Object)(object)val2 != (Object)(object)val && ((Component)val2).gameObject.activeSelf)
			{
				((Component)val2).gameObject.SetActive(false);
			}
			if ((Object)(object)val != (Object)null)
			{
				if (!((Component)val).gameObject.activeSelf)
				{
					((Component)val).gameObject.SetActive(true);
				}
				string text2 = ShortCta(shortLabelKey);
				string text3 = (ModSettings.VanillaButtonWidth ? VanillaBuyLabel() : null);
				string wantedLabel = (flag5 ? WholesaleLabel() : (string.IsNullOrEmpty(text3) ? text2 : text3));
				Layout(manager, component, val, wantedLabel, flag5 ? "批发" : "购买", forceLabel: true);
				SetWholesaleBanner(component, flag5);
			}
			return;
		}
		string wantedLabel2 = ShortCta(shortLabelKey);
		if (ModSettings.VanillaButtonWidth)
		{
			string text4 = VanillaSellLabel();
			if (!string.IsNullOrEmpty(text4))
			{
				wantedLabel2 = text4;
			}
		}
		Layout(manager, component, primary, wantedLabel2, "出售", forceLabel: true);
	}

	public static void ApplyPlain(NegociationUIManager manager, TabletButton primary, string labelKey, string tag)
	{
		if ((Object)(object)manager == (Object)null || (Object)(object)primary == (Object)null || (Object)(object)primary.label == (Object)null || (Object)(object)manager.uiObject == (Object)null)
		{
			return;
		}
		NegotiationTabletFrame component = manager.uiObject.GetComponent<NegotiationTabletFrame>();
		if ((Object)(object)component == (Object)null || (Object)(object)((TabletFrame)component).buttonHost == (Object)null || (Object)(object)((Component)primary).transform.parent != (Object)(object)((TabletFrame)component).buttonHost)
		{
			return;
		}
		relayout = delegate
		{
			ApplyPlain(manager, primary, labelKey, tag);
		};
		string text = null;
		if (!string.IsNullOrEmpty(labelKey))
		{
			try
			{
				text = LocHelper.GetLocalizedUI(labelKey, Array.Empty<object>());
			}
			catch (Exception)
			{
				text = null;
			}
		}
		if (string.IsNullOrEmpty(text))
		{
			text = ((TMP_Text)primary.label).text;
		}
		Layout(manager, component, primary, text, tag, forceLabel: true);
	}

	private static void SetWholesaleBanner(NegotiationTabletFrame frame, bool visible)
	{
		try
		{
			if ((Object)(object)frame == (Object)null || (Object)(object)((TabletFrame)frame).content == (Object)null)
			{
				return;
			}
			bool flag = false;
			for (int i = 0; i < ((Transform)((TabletFrame)frame).content).childCount; i++)
			{
				Transform child = ((Transform)((TabletFrame)frame).content).GetChild(i);
				if (!((Object)(object)child == (Object)null) && !(((Object)child).name != "SubHeader") && ((Component)child).gameObject.activeSelf != visible)
				{
					((Component)child).gameObject.SetActive(visible);
					flag = true;
				}
			}
			if (flag)
			{
				LayoutRebuilder.MarkLayoutForRebuild(((TabletFrame)frame).content);
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("批发横幅显隐失败: " + ex);
		}
	}

	private static bool RefreshWholesale(TabletButton wholesale)
	{
		try
		{
			if ((Object)(object)wholesale == (Object)null)
			{
				return false;
			}
			int wholesalePrice = PlayerStore.Instance.GetWholesalePrice();
			int playerCash = PlayerStore.Instance.playerCash;
			bool flag = NegociationUIManager.IsTradeLocked();
			bool flag2 = wholesalePrice >= 0 && playerCash >= wholesalePrice && !flag;
			if (wholesale.Interactable != flag2)
			{
				wholesale.SetInteractable(flag2);
			}
			string text = $"批发可点: 价={wholesalePrice} 钱={playerCash} 锁={flag} → {flag2}";
			if (text != lastWholesaleDetail)
			{
				lastWholesaleDetail = text;
				ModLogger.Msg(text);
			}
			return flag2;
		}
		catch (Exception ex)
		{
			ModLogger.Error("批发按钮状态校正失败: " + ex);
			return false;
		}
	}

	private static bool CanBuyCounter()
	{
		try
		{
			if (NegociationUIManager.IsTradeLocked())
			{
				return false;
			}
			EmporiumEntry instance = EmporiumEntry.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return false;
			}
			List<GameItem> nonOwnedItemsBack = instance.GetNonOwnedItemsBack();
			if (nonOwnedItemsBack == null || nonOwnedItemsBack.Count == 0)
			{
				return false;
			}
			PlayerStore instance2 = PlayerStore.Instance;
			if (instance2 == null)
			{
				return false;
			}
			StoreClient val = ((instance2.currentClientInstance != null) ? instance2.currentClientInstance.GetClientBlueprint() : null);
			if (val != null && val.isRegularSellDisable)
			{
				return false;
			}
			long num;
			if (val != null && val.isMultiBuyDisabled && nonOwnedItemsBack.Count > 1)
			{
				num = ((nonOwnedItemsBack[0] != null) ? Math.Abs(nonOwnedItemsBack[0].GetNegociatedValue()) : 0);
			}
			else
			{
				num = 0L;
				for (int i = 0; i < nonOwnedItemsBack.Count; i++)
				{
					if (nonOwnedItemsBack[i] != null)
					{
						num += Math.Abs(nonOwnedItemsBack[i].GetNegociatedValue());
					}
				}
			}
			return num <= instance2.playerCash;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static float LeftInPanel(RectTransform panel, RectTransform target)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Vector3[] array = (Vector3[])(object)new Vector3[4];
			Vector3[] array2 = (Vector3[])(object)new Vector3[4];
			panel.GetWorldCorners(array);
			target.GetWorldCorners(array2);
			float num = ((Transform)panel).lossyScale.x;
			if (Mathf.Abs(num) < 0.0001f)
			{
				num = 1f;
			}
			return (array2[0].x - array[0].x) / num;
		}
		catch (Exception)
		{
			return NarrowLayout.ButtonsX;
		}
	}

	private static void ButtonSpan(NegociationUIManager manager, RectTransform panel, ButtonPos pos, out float minX, out float maxX)
	{
		float innerX = NarrowLayout.InnerX;
		float num = innerX + NarrowLayout.InnerWidth - 16f;
		minX = innerX;
		maxX = num;
		if (QuickSpans(manager, pos, out var leftEnd, out var rightStart))
		{
			switch (pos)
			{
			case ButtonPos.Right:
				minX = leftEnd + 8f;
				break;
			case ButtonPos.Left:
				maxX = rightStart - 8f;
				break;
			default:
				minX = leftEnd + 8f;
				maxX = rightStart - 8f;
				break;
			}
			if (maxX - minX < 96f)
			{
				minX = innerX;
				maxX = num;
			}
		}
	}

	private static bool QuickSpans(NegociationUIManager manager, ButtonPos pos, out float leftEnd, out float rightStart)
	{
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		leftEnd = 0f;
		rightStart = 0f;
		try
		{
			if (!ModSettings.QuickBargain || (Object)(object)manager == (Object)null || (Object)(object)manager.uiObject == (Object)null)
			{
				return false;
			}
			Transform val = manager.uiObject.transform.Find("BetterCashierShortcuts");
			if ((Object)(object)val == (Object)null || !((Component)val).gameObject.activeSelf)
			{
				return false;
			}
			float x = ((RectTransform)val).anchoredPosition.x;
			float num = NarrowLayout.InnerX + NarrowLayout.InnerWidth - 16f;
			switch (pos)
			{
			case ButtonPos.Left:
				leftEnd = num - 256f;
				rightStart = num - 256f;
				break;
			case ButtonPos.Center:
				leftEnd = x + 16f + 124f;
				rightStart = num - 124f;
				break;
			default:
				leftEnd = x + 16f + 256f;
				rightStart = num;
				break;
			}
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static void Layout(NegociationUIManager manager, NegotiationTabletFrame frame, TabletButton button, string wantedLabel, string tag, bool forceLabel)
	{
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)button == (Object)null || (Object)(object)button.label == (Object)null)
			{
				return;
			}
			if (!string.IsNullOrEmpty(wantedLabel) && (forceLabel || (!string.IsNullOrEmpty(((TMP_Text)button.label).text) && ((TMP_Text)button.label).text.StartsWith(wantedLabel))))
			{
				((TMP_Text)button.label).text = wantedLabel;
			}
			((TMP_Text)button.label).enableAutoSizing = false;
			((TMP_Text)button.label).fontSize = 22f;
			float num = 0f;
			try
			{
				num = ((TMP_Text)button.label).GetPreferredValues(((TMP_Text)button.label).text).x;
			}
			catch (Exception)
			{
				num = 0f;
			}
			if (num <= 0f)
			{
				num = ((((TMP_Text)button.label).text != null) ? ((float)((TMP_Text)button.label).text.Length * 18f) : 0f);
			}
			object obj;
			if (!((Object)(object)manager.uiObject != (Object)null))
			{
				obj = null;
			}
			else
			{
				Transform transform = manager.uiObject.transform;
				obj = ((transform is RectTransform) ? transform : null);
			}
			RectTransform val = (RectTransform)obj;
			float num2 = (((Object)(object)val != (Object)null) ? LeftInPanel(val, ((TabletFrame)frame).buttonHost) : NarrowLayout.ButtonsX);
			ButtonPos sellBuyButton = ModSettings.SellBuyButton;
			ButtonSpan(manager, val, sellBuyButton, out var minX, out var maxX);
			float num3 = Mathf.Max(96f, maxX - minX);
			float num4 = ((!ModSettings.VanillaButtonWidth) ? Mathf.Clamp(Mathf.Ceil(num) + 32f, 96f, Mathf.Min(256f, num3)) : Mathf.Clamp(256f, 96f, Mathf.Max(96f, num3)));
			float num5;
			string text;
			switch (sellBuyButton)
			{
			case ButtonPos.Left:
				num5 = minX;
				text = "居左";
				break;
			case ButtonPos.Center:
				num5 = minX + (maxX - minX - num4) * 0.5f;
				text = "居中";
				break;
			default:
				num5 = maxX - num4;
				text = "居右";
				break;
			}
			if (sellBuyButton != ButtonPos.Right)
			{
				float num6 = StockingCompat.StockButtonRightInPanel(manager, val);
				if (num6 > 0f)
				{
					float num7 = num6 + 8f;
					if (num5 < num7)
					{
						num5 = Mathf.Min(num7, maxX - num4);
						text += "(避开上货按钮)";
					}
				}
			}
			float num8 = Mathf.Max(0f, num5 - num2);
			ApplyGeometry(button, num8, num4);
			string text2 = $"{tag}|{((TMP_Text)button.label).text}|{num4:F0}|{num2:F0}|{minX:F0}|{maxX:F0}|{text}";
			if (text2 != lastSummary)
			{
				lastSummary = text2;
				ModLogger.Msg($"主按钮[{tag}]: “{((TMP_Text)button.label).text}” 宽={num4:F0} x={num8:F0} 左={num2:F0} 可用={minX:F0}~{maxX:F0} {text}");
			}
		}
		catch (Exception ex2)
		{
			ModLogger.Error("主按钮排版失败: " + ex2);
		}
	}

	private static float AlignX(ButtonPos pos, float minX, float maxX, float width)
	{
		return pos switch
		{
			ButtonPos.Left => minX, 
			ButtonPos.Center => minX + (maxX - minX - width) * 0.5f, 
			_ => maxX - width, 
		};
	}

	private static void ApplyGeometry(TabletButton button, float x, float width)
	{
		ApplyGeometry(button, x, width, 0f);
	}

	private static void ApplyGeometry(TabletButton button, float x, float width, float y)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Expected O, but got Unknown
		if (!((Object)(object)button == (Object)null))
		{
			WildNetworkUI.SetRect((RectTransform)((Component)button).transform, x, y, width, 42f);
			if ((Object)(object)button.face != (Object)null)
			{
				WildNetworkUI.SetRect(((Graphic)button.face).rectTransform, 6f, 6f, width - 12f, 34f);
			}
			if ((Object)(object)button.inner != (Object)null)
			{
				WildNetworkUI.SetRect(((Graphic)button.inner).rectTransform, 4f, 4f, width - 8f, 34f);
			}
			if ((Object)(object)button.label != (Object)null)
			{
				WildNetworkUI.SetRect(((TMP_Text)button.label).rectTransform, 4f, 4f, width - 8f, 34f);
			}
		}
	}

	private static float MeasureButtonWidth(TabletButton button)
	{
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)button == (Object)null || (Object)(object)button.label == (Object)null)
		{
			return 96f;
		}
		((TMP_Text)button.label).enableAutoSizing = false;
		if (!Mathf.Approximately(((TMP_Text)button.label).fontSize, 22f))
		{
			((TMP_Text)button.label).fontSize = 22f;
		}
		float num = 0f;
		try
		{
			num = ((TMP_Text)button.label).GetPreferredValues(((TMP_Text)button.label).text).x;
		}
		catch (Exception)
		{
			num = 0f;
		}
		if (num <= 0f)
		{
			num = ((((TMP_Text)button.label).text != null) ? ((float)((TMP_Text)button.label).text.Length * 18f) : 0f);
		}
		return Mathf.Clamp(Mathf.Ceil(num) + 32f, 96f, 256f);
	}

	private static void LayoutSeparate(NegociationUIManager manager, NegotiationTabletFrame frame, TabletButton primary, TabletButton secondary)
	{
		try
		{
			if ((Object)(object)secondary == (Object)null || (Object)(object)primary == (Object)null)
			{
				return;
			}
			if (!((Component)primary).gameObject.activeSelf)
			{
				((Component)primary).gameObject.SetActive(true);
			}
			if (!((Component)secondary).gameObject.activeSelf)
			{
				((Component)secondary).gameObject.SetActive(true);
			}
			object obj;
			if (!((Object)(object)manager.uiObject != (Object)null))
			{
				obj = null;
			}
			else
			{
				Transform transform = manager.uiObject.transform;
				obj = ((transform is RectTransform) ? transform : null);
			}
			RectTransform val = (RectTransform)obj;
			float num = (((Object)(object)val != (Object)null) ? LeftInPanel(val, ((TabletFrame)frame).buttonHost) : NarrowLayout.ButtonsX);
			ButtonPos sellBuyButton = ModSettings.SellBuyButton;
			float num2 = MeasureButtonWidth(primary);
			float num3 = MeasureButtonWidth(secondary);
			if (StockingCompat.ShouldSplitWholesale())
			{
				float innerX = NarrowLayout.InnerX;
				float num4 = NarrowLayout.InnerX + NarrowLayout.InnerWidth - 16f;
				ButtonSpan(manager, val, sellBuyButton, out var minX, out var maxX);
				bool showAllBargain = ModSettings.ShowAllBargain;
				num3 = Mathf.Clamp(num3, 96f, Mathf.Min(256f, Mathf.Max(96f, showAllBargain ? (maxX - minX) : (num4 - innerX))));
				num2 = Mathf.Clamp(num2, 96f, Mathf.Min(256f, Mathf.Max(96f, maxX - minX)));
				float num5 = Mathf.Max(0f, (showAllBargain ? AlignX(sellBuyButton, minX, maxX, num3) : AlignX(sellBuyButton, innerX, num4, num3)) - num);
				float num6 = Mathf.Max(0f, AlignX(sellBuyButton, minX, maxX, num2) - num);
				ApplyGeometry(secondary, num5, num3, 0f);
				ApplyGeometry(primary, num6, num2, 46f);
				string text = $"分开+让位|{((TMP_Text)primary.label).text}|{num2:F0}|{((TMP_Text)secondary.label).text}|{num3:F0}|{num}";
				if (text != lastSummary)
				{
					lastSummary = text;
					ModLogger.Msg($"主按钮[分开+让位]: “{((TMP_Text)primary.label).text}” 宽={num2:F0} x={num6:F0} y=+{46f:F0}（第二行）；“{((TMP_Text)secondary.label).text}” 宽={num3:F0} x={num5:F0} y=0");
				}
				return;
			}
			ButtonSpan(manager, val, sellBuyButton, out var minX2, out var maxX2);
			float num7 = Mathf.Max(192f, maxX2 - minX2);
			if (num2 + num3 + 10f > num7)
			{
				float num8 = (num7 - 10f) / (num2 + num3);
				num2 = Mathf.Max(96f, num2 * num8);
				num3 = Mathf.Max(96f, num3 * num8);
			}
			float num9 = num2 + 10f + num3;
			float num10 = Mathf.Max(0f, sellBuyButton switch
			{
				ButtonPos.Left => minX2, 
				ButtonPos.Center => minX2 + (maxX2 - minX2 - num9) * 0.5f, 
				_ => maxX2 - num9, 
			} - num);
			float num11 = Mathf.Max(0f, num10 + num2 + 10f);
			ApplyGeometry(primary, num10, num2);
			ApplyGeometry(secondary, num11, num3);
			string text2 = $"分开显示|{((TMP_Text)primary.label).text}|{num2:F0}|{((TMP_Text)secondary.label).text}|{num3}|{num:F0}";
			if (text2 != lastSummary)
			{
				lastSummary = text2;
				ModLogger.Msg($"主按钮[分开]: “{((TMP_Text)primary.label).text}” 宽={num2:F0} x={num10:F0}；“{((TMP_Text)secondary.label).text}” 宽={num3:F0} x={num11:F0}");
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("购买/批发按钮分开排版失败: " + ex);
		}
	}
}
