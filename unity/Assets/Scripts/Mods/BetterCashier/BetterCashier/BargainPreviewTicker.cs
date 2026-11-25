using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterCashier;

internal sealed class BargainPreviewTicker : MonoBehaviour
{
	private TextMeshProUGUI budgetValue;

	private TextMeshProUGUI totalValue;

	private string budgetOriginal;

	private string totalOriginal;

	private Color budgetColor;

	private Color totalColor;

	private List<GameItem> items;

	private StoreClient client;

	private bool playerSold;

	private bool wholesale;

	private long previewTotal;

	private int previewBudget;

	private int previewWholesale;

	private float nextNumbers;

	private BargainPreviewKind lastKind;

	private int lastPercent;

	private static bool refreshNow;

	private static string lastNote;

	private float next;

	private float nextSync;

	private BargainShortcutRow shortcutRow;

	private bool shortcutRowLookupDone;

	internal static void RequestRefresh()
	{
		refreshNow = true;
	}

	private void Awake()
	{
		Restore();
		BargainPreview.Clear();
	}

	private void Update()
	{
		if (Time.unscaledTime >= nextSync)
		{
			nextSync = Time.unscaledTime + 0.1f;
			SyncShortcutRow();
		}
		if (!BargainPreview.Active)
		{
			Restore();
		}
		else if (refreshNow || Time.unscaledTime >= next)
		{
			refreshNow = false;
			next = Time.unscaledTime + 0.05f;
			Apply();
		}
	}

	private void SyncShortcutRow()
	{
		if (!shortcutRowLookupDone)
		{
			shortcutRow = ((Component)this).GetComponentInChildren<BargainShortcutRow>(true);
			shortcutRowLookupDone = true;
		}
		if (!((Object)(object)shortcutRow == (Object)null))
		{
			shortcutRow.SynchronizeVisibility();
		}
	}

	private void OnDisable()
	{
		try
		{
			Restore();
			BargainConfirmPopup.Dismiss();
		}
		catch (Exception)
		{
		}
		BargainPreview.Clear();
	}

	private void OnDestroy()
	{
		try
		{
			Restore();
			BargainConfirmPopup.Dismiss();
		}
		catch (Exception)
		{
		}
		BargainPreview.Clear();
	}

	private void Apply()
	{
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02af: Unknown result type (might be due to invalid IL or missing references)
		//IL_037a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0373: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			NegociationUIManager instance = NegociationUIManager.Instance;
			if ((Object)(object)instance == (Object)null || (Object)(object)instance.uiObject == (Object)null)
			{
				Restore();
				return;
			}
			TabletFrame component = instance.uiObject.GetComponent<TabletFrame>();
			if ((Object)(object)component == (Object)null || (Object)(object)component.footer == (Object)null)
			{
				Restore();
				return;
			}
			TextMeshProUGUI val = FindValue((Transform)(object)component.footer, LocHelper.GetLocalizedUI("ui_nego_client_budget", Array.Empty<object>()));
			TextMeshProUGUI val2 = FindValue((Transform)(object)component.footer, LocHelper.GetLocalizedUI("ui_nego_total", Array.Empty<object>()));
			bool flag = false;
			if ((Object)(object)val2 == (Object)null)
			{
				val2 = FindValue((Transform)(object)component.footer, LocHelper.GetLocalizedUI("ui_nego_total_wholesale", Array.Empty<object>()));
				flag = (Object)(object)val2 != (Object)null;
			}
			if ((Object)(object)val2 == (Object)null)
			{
				Restore();
				return;
			}
			bool flag2 = (Object)(object)val != (Object)(object)budgetValue || (Object)(object)val2 != (Object)(object)totalValue;
			if (flag2)
			{
				Restore();
				budgetValue = val;
				totalValue = val2;
				budgetOriginal = (((Object)(object)val != (Object)null) ? ((TMP_Text)val).text : null);
				totalOriginal = ((TMP_Text)val2).text;
				budgetColor = (((Object)(object)val != (Object)null) ? ((Graphic)val).color : Color.clear);
				totalColor = ((Graphic)val2).color;
				wholesale = flag;
				CaptureTrade();
			}
			if (items == null)
			{
				Restore();
				return;
			}
			bool flag3 = lastKind != BargainPreview.Kind || lastPercent != BargainPreview.Percent;
			if (flag2 || flag3 || Time.unscaledTime >= nextNumbers)
			{
				lastKind = BargainPreview.Kind;
				lastPercent = BargainPreview.Percent;
				BargainPreview.Prepare(items);
				previewTotal = 0L;
				for (int i = 0; i < items.Count; i++)
				{
					previewTotal += Math.Abs(BargainPreview.ValueOf(items[i]));
				}
				previewBudget = BargainPreview.PreviewBudget((client != null) ? client.GetBudget() : 0);
				previewWholesale = ((wholesale && client != null) ? WholesalePreview(client) : 0);
				nextNumbers = Time.unscaledTime + 1f;
			}
			if ((Object)(object)budgetValue != (Object)null)
			{
				SetText(budgetValue, TabletUI.Credits((long)previewBudget));
			}
			if (wholesale && client != null)
			{
				string text = " <color=#" + ColorUtility.ToHtmlStringRGB(TabletStyle.GREEN) + ">(" + client.wholesaleDiscount + "%)</color>";
				SetText(totalValue, TabletUI.Credits(previewTotal) + " / " + TabletUI.Credits((long)previewWholesale) + text);
			}
			else
			{
				SetText(totalValue, TabletUI.Credits(previewTotal));
			}
			bool flag4 = (((Object)(object)budgetValue != (Object)null) ? (previewTotal > previewBudget) : (playerSold && previewTotal > PlayerStore.Instance.playerCash));
			SetColor(totalValue, flag4 ? TabletStyle.RED : TabletStyle.INK);
			RefreshPnl(component);
		}
		catch (Exception ex)
		{
			ModLogger.Error("议价预览失败: " + ex);
			Restore();
		}
	}

	private void CaptureTrade()
	{
		try
		{
			items = null;
			client = null;
			playerSold = CashierItemList.CurrentMode == CashierListMode.Buying;
			PlayerStore instance = PlayerStore.Instance;
			if (instance == null || instance.currentClientInstance == null)
			{
				return;
			}
			client = instance.currentClientInstance.GetClientBlueprint();
			if (client == null)
			{
				return;
			}
			items = RepMultiplierLine.TradeItems(client, playerSold);
			if (ModLogger.Verbose)
			{
				string text = BargainPreview.Kind.ToString() + " " + BargainPreview.Percent + "% 商品 " + ((items != null) ? items.Count : 0) + " 件 预算 " + client.GetBudget() + "→" + BargainPreview.PreviewBudget(client.GetBudget());
				if (!string.Equals(text, lastNote, StringComparison.Ordinal))
				{
					lastNote = text;
					ModLogger.Msg("议价预览: " + text);
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("议价预览取货失败: " + ex);
			items = null;
		}
	}

	private static int WholesalePreview(StoreClient client)
	{
		try
		{
			EmporiumEntry instance = EmporiumEntry.Instance;
			if ((Object)(object)instance == (Object)null || client == null)
			{
				return 0;
			}
			List<GameItem> allNonOwnedItem = instance.GetAllNonOwnedItem();
			if (allNonOwnedItem == null)
			{
				return 0;
			}
			int num = 0;
			for (int i = 0; i < allNonOwnedItem.Count; i++)
			{
				if (allNonOwnedItem[i] != null)
				{
					num += (int)Math.Abs(BargainPreview.ValueOf(allNonOwnedItem[i]));
				}
			}
			return RNG.CalculatePercentageOff(num, client.wholesaleDiscount);
		}
		catch (Exception)
		{
			return 0;
		}
	}

	private void Restore()
	{
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		bool num = (Object)(object)budgetValue != (Object)null || (Object)(object)totalValue != (Object)null;
		if ((Object)(object)budgetValue != (Object)null)
		{
			SetText(budgetValue, budgetOriginal);
			((Graphic)budgetValue).color = budgetColor;
		}
		if ((Object)(object)totalValue != (Object)null)
		{
			SetText(totalValue, totalOriginal);
			((Graphic)totalValue).color = totalColor;
		}
		budgetValue = null;
		totalValue = null;
		budgetOriginal = null;
		totalOriginal = null;
		items = null;
		client = null;
		nextNumbers = 0f;
		lastKind = BargainPreviewKind.None;
		lastPercent = 0;
		if (!num)
		{
			return;
		}
		NegociationUIManager instance = NegociationUIManager.Instance;
		if ((Object)(object)instance != (Object)null && (Object)(object)instance.uiObject != (Object)null)
		{
			TabletFrame component = instance.uiObject.GetComponent<TabletFrame>();
			if ((Object)(object)component != (Object)null)
			{
				RefreshPnl(component);
			}
		}
	}

	private static void RefreshPnl(TabletFrame frame)
	{
		if (!((Object)(object)frame == (Object)null) && !((Object)(object)frame.footer == (Object)null))
		{
			Transform val = ((Transform)frame.footer).Find("BetterCashierPnl");
			if ((Object)(object)val != (Object)null)
			{
				DealPnlTicker.Refresh(val);
			}
			CrimeBar.Refresh();
			RepMultiplierLine.RefreshCurrent();
		}
	}

	private static TextMeshProUGUI FindValue(Transform footer, string label)
	{
		if ((Object)(object)footer == (Object)null || string.IsNullOrEmpty(label))
		{
			return null;
		}
		for (int i = 0; i < footer.childCount; i++)
		{
			Transform child = footer.GetChild(i);
			RectTransform val = (RectTransform)(object)((child is RectTransform) ? child : null);
			if ((Object)(object)val == (Object)null || ((Object)val).name != "FooterRow")
			{
				continue;
			}
			Transform val2 = ((Transform)val).Find("Label");
			TextMeshProUGUI val3 = (((Object)(object)val2 != (Object)null) ? ((Component)val2).GetComponent<TextMeshProUGUI>() : null);
			if (!((Object)(object)val3 == (Object)null) && string.Equals(((TMP_Text)val3).text, label, StringComparison.Ordinal))
			{
				Transform val4 = ((Transform)val).Find("Value");
				if (!((Object)(object)val4 != (Object)null))
				{
					return null;
				}
				return ((Component)val4).GetComponent<TextMeshProUGUI>();
			}
		}
		return null;
	}

	private static void SetText(TextMeshProUGUI target, string body)
	{
		if (!((Object)(object)target == (Object)null) && body != null && !string.Equals(((TMP_Text)target).text, body, StringComparison.Ordinal))
		{
			((TMP_Text)target).text = body;
		}
	}

	private static void SetColor(TextMeshProUGUI target, Color color)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)target != (Object)null && ((Graphic)target).color != color)
		{
			((Graphic)target).color = color;
		}
	}
}
