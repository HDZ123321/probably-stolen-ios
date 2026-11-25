using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterCashier;

internal sealed class RepMultiplierLine : MonoBehaviour
{
	private const string ObjectName = "BetterCashierRepLine";

	private const float LineY = 772f;

	private const float LineHeight = 44f;

	private const float MinFontSize = 12f;

	private const float MaxFontSize = 17f;

	private const float RefreshInterval = 0.25f;

	private TextMeshProUGUI text;

	private float nextRefresh = -1f;

	private string last = "\0";

	private bool logged;

	private static MethodInfo previewMultipliers;

	internal static bool TooltipFromShortcut { get; set; }

	internal static void Apply(NegociationUIManager manager)
	{
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)manager == (Object)null || (Object)(object)manager.uiObject == (Object)null)
			{
				return;
			}
			Transform transform = manager.uiObject.transform;
			Transform val = transform.Find("BetterCashierRepLine");
			RectTransform val2 = (RectTransform)(object)((transform is RectTransform) ? transform : null);
			float num = 1f;
			if ((Object)(object)val2 != (Object)null && val2.sizeDelta.y > 1f)
			{
				num = val2.sizeDelta.y / 818f;
			}
			float num2 = 772f * num;
			if (!ModSettings.ShowRepMultiplier || !ModSettings.ShowBottomBar)
			{
				if ((Object)(object)val != (Object)null)
				{
					RepMultiplierLine component = ((Component)val).GetComponent<RepMultiplierLine>();
					if ((Object)(object)component != (Object)null)
					{
						component.text = null;
					}
					Object.Destroy((Object)(object)((Component)val).gameObject);
				}
			}
			else if ((Object)(object)val == (Object)null)
			{
				TabletFrame component2 = manager.uiObject.GetComponent<TabletFrame>();
				if (!((Object)(object)component2 == (Object)null))
				{
					TextMeshProUGUI val3 = TabletUI.NewText((TabletSkin)(object)component2, transform, "BetterCashierRepLine", 0f, num2, NarrowLayout.PanelWidth, 44f, (FontRole)0, 17f, new Color(0.25f, 0.22f, 0.18f), (TextAlignmentOptions)514, false);
					if (!((Object)(object)val3 == (Object)null))
					{
						((TMP_Text)val3).text = "";
						((Graphic)val3).raycastTarget = false;
						Center(val3);
						RepMultiplierLine repMultiplierLine = ((Component)val3).gameObject.AddComponent<RepMultiplierLine>();
						repMultiplierLine.text = val3;
						repMultiplierLine.RefreshNow();
						ModLogger.Msg("声望倍率显示: 已建在底部装饰条 y=" + num2.ToString("F0"));
					}
				}
			}
			else
			{
				RectTransform val4 = (RectTransform)(object)((val is RectTransform) ? val : null);
				if ((Object)(object)val4 != (Object)null)
				{
					val4.anchoredPosition = new Vector2(0f, 0f - num2);
					val4.sizeDelta = new Vector2(NarrowLayout.PanelWidth, 44f);
				}
				RepMultiplierLine component3 = ((Component)val).GetComponent<RepMultiplierLine>();
				if ((Object)(object)component3 != (Object)null)
				{
					component3.RefreshNow();
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("声望倍率显示失败: " + ex);
		}
	}

	internal static void RefreshCurrent()
	{
		try
		{
			NegociationUIManager instance = NegociationUIManager.Instance;
			if (!((Object)(object)instance == (Object)null) && !((Object)(object)instance.uiObject == (Object)null))
			{
				Transform val = instance.uiObject.transform.Find("BetterCashierRepLine");
				RepMultiplierLine repMultiplierLine = (((Object)(object)val != (Object)null) ? ((Component)val).GetComponent<RepMultiplierLine>() : null);
				if ((Object)(object)repMultiplierLine != (Object)null)
				{
					repMultiplierLine.RefreshNow();
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("刷新声望倍率显示失败: " + ex);
		}
	}

	private void Update()
	{
		if (!((Object)(object)text == (Object)null) && !(Time.unscaledTime < nextRefresh))
		{
			RefreshNow();
		}
	}

	private void RefreshNow()
	{
		if ((Object)(object)this.text == (Object)null)
		{
			return;
		}
		nextRefresh = Time.unscaledTime + 0.25f;
		Center(this.text);
		string text = Build();
		if (!string.Equals(text, last, StringComparison.Ordinal))
		{
			if (!logged && text.Length > 0)
			{
				logged = true;
				ModLogger.Msg("声望倍率: " + text);
			}
			last = text;
			((TMP_Text)this.text).text = text;
		}
	}

	private static string Build()
	{
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		if (!ModSettings.ShowRepMultiplier || !ModSettings.ShowBottomBar)
		{
			return "";
		}
		StoreClient val = CurrentClient();
		if (val == null)
		{
			return "";
		}
		bool flag = val.IsClientBuying();
		bool flag2 = val.IsClientSelling();
		if (!flag && !flag2)
		{
			return "";
		}
		double num = val.GetTradeRepMultiplier(true);
		double num2 = val.GetTradeRepMultiplier(false);
		BargainType? previewType = null;
		int previewPercent = 0;
		if (BargainPreview.Active && TryMapPreviewKind(BargainPreview.Kind, out var type))
		{
			bool num3 = IsPreviewValidForClient(type, flag, flag2);
			BargainUIManager instance = BargainUIManager.Instance;
			if (num3 && (Object)(object)instance != (Object)null && TryPreviewMultipliers(instance, type, BargainPreview.Percent, out var sell, out var buy))
			{
				num = sell;
				num2 = buy;
				previewType = type;
				previewPercent = BargainPreview.Percent;
			}
		}
		string text = FormatSegments(flag, flag2, num, num2, val.clientFaction);
		bool flag3 = (previewType.HasValue ? ResolvePlayerSold(previewType.Value, flag, flag2) : ResolveDefaultPlayerSold(flag, flag2));
		double? multOverride = (previewType.HasValue ? new double?(flag3 ? num : num2) : ((double?)null));
		return LocText.RepMultiplierLabel + "  " + text + Estimate(val, flag3, multOverride, previewType, previewPercent, includeResult: false);
	}

	private static void Center(TextMeshProUGUI text)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Invalid comparison between Unknown and I4
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Invalid comparison between Unknown and I4
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Invalid comparison between Unknown and I4
		if (!((Object)(object)text == (Object)null))
		{
			if (((TMP_Text)text).enableWordWrapping)
			{
				((TMP_Text)text).enableWordWrapping = false;
			}
			if ((int)((TMP_Text)text).alignment != 514)
			{
				((TMP_Text)text).alignment = (TextAlignmentOptions)514;
			}
			if ((int)((TMP_Text)text).horizontalAlignment != 2)
			{
				((TMP_Text)text).horizontalAlignment = (HorizontalAlignmentOptions)2;
			}
			if ((int)((TMP_Text)text).verticalAlignment != 512)
			{
				((TMP_Text)text).verticalAlignment = (VerticalAlignmentOptions)512;
			}
			if (!((TMP_Text)text).enableAutoSizing)
			{
				((TMP_Text)text).enableAutoSizing = true;
			}
			if (!Mathf.Approximately(((TMP_Text)text).fontSizeMin, 12f))
			{
				((TMP_Text)text).fontSizeMin = 12f;
			}
			if (!Mathf.Approximately(((TMP_Text)text).fontSizeMax, 17f))
			{
				((TMP_Text)text).fontSizeMax = 17f;
			}
		}
	}

	private static string Estimate(StoreClient client, bool playerSold, double? multOverride, BargainType? previewType, int previewPercent, bool includeResult)
	{
		string text = client.clientFaction ?? string.Empty;
		StoreReputation storeReputation = StoreReputation.GetStoreReputation(text);
		if (storeReputation == null)
		{
			return "";
		}
		List<GameItem> list = TradeItems(client, playerSold);
		if (list == null || list.Count == 0)
		{
			return "";
		}
		float num = (float)(multOverride.HasValue ? multOverride.Value : client.GetTradeRepMultiplier(playerSold));
		int num2 = PreviewPostBargainBudget(client, playerSold, previewType, previewPercent);
		double reputationExact = storeReputation.GetReputationExact();
		double simAmount = reputationExact;
		HashSet<string> hashSet = ((playerSold && client.isRequireVariety) ? new HashSet<string>() : null);
		for (int num3 = list.Count - 1; num3 >= 0; num3--)
		{
			GameItem val = list[num3];
			if (val != null && (hashSet == null || (!client.IsItemInVarietyList(val) && hashSet.Add(val.identifier))))
			{
				ComputeItemValues(val, previewType, previewPercent, playerSold, out var postValue, out var preBargain);
				if (playerSold && text.Equals("FACTION_LOWER_LEVEL"))
				{
					ApplyNaloxgoneChecks(val, text, ref simAmount);
				}
				if (postValue > 0)
				{
					int num4 = postValue;
					if (playerSold && client.useClientBudget)
					{
						if (num2 < num4)
						{
							num4 = num2;
						}
						num2 -= num4;
						if (num2 < 0)
						{
							num2 = 0;
						}
					}
					float num5 = num;
					if (playerSold && postValue != num4)
					{
						num5 += 1f;
					}
					int num6 = RNG.MultiplyAndRound(preBargain, (double)num5, false);
					if (!playerSold && StolenHelper.IsStolenItem(val))
					{
						num6 = RNG.MultiplyAndRound(num6, (double)StolenHelper.GetStolenItemTradingRepBonus(val), false);
					}
					if (!playerSold && ContrabandHelper.IsSeriousContraband(val))
					{
						num6 = RNG.MultiplyAndRound(num6, (double)((float)ContrabandHelper.GetContrabandLevelInInt(val) / 2f + 1f), false);
					}
					if (text.Equals("FACTION_LOWER_LEVEL"))
					{
						num6 = RNG.MultiplyAndRound(num6, 0.66, false);
					}
					if (text.Equals("FACTION_UPPER_LEVEL"))
					{
						num6 = RNG.MultiplyAndRound(num6, 1.2000000476837158, false);
					}
					if (StartingPerk.IsDiplomatic() && num6 > 0)
					{
						num6 = RNG.MultiplyAndRound(num6, 1.3300000429153442, false);
					}
					simAmount = ClampRep(simAmount + ApplyReputationRules((double)num6 / 400.0, text));
				}
			}
		}
		double num7 = simAmount - reputationExact;
		string text2 = ((num7 < 0.0) ? "-" : "+");
		string text3 = "    " + LocText.EstimatedRep + " " + text2 + Math.Abs(num7).ToString("0.00", CultureInfo.InvariantCulture);
		if (includeResult)
		{
			text3 = text3 + " (-> " + simAmount.ToString("F2", CultureInfo.InvariantCulture) + ")";
		}
		return text3;
	}

	private static int PreviewPostBargainBudget(StoreClient client, bool playerSold, BargainType? previewType, int previewPercent)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Invalid comparison between Unknown and I4
		int num = client.GetBudget();
		if (!playerSold || !client.useClientBudget || !previewType.HasValue)
		{
			return num;
		}
		int num2 = Math.Abs(previewPercent);
		if ((int)previewType.Value == 0)
		{
			num += RNG.MultiplyAndRound(num, (double)((float)num2 / 100f * 2f), false);
		}
		else if ((int)previewType.Value == 1)
		{
			num -= RNG.MultiplyAndRound(num, (double)((float)BargainPreview.MarkupBudgetCutPercent(num2) / 100f), false);
		}
		if (num >= 0)
		{
			return num;
		}
		return 0;
	}

	private static void ComputeItemValues(GameItem item, BargainType? previewType, int previewPercent, bool playerSold, out int postValue, out int preBargain)
	{
		if (TryGetPreviewFeatureSpec(previewType, previewPercent, playerSold, out var featureId, out var creator) && item.FindItemFeatureByID(featureId) == null)
		{
			ItemFeature val = creator();
			if (val != null)
			{
				item.AddItemFeature(val);
				try
				{
					postValue = Math.Abs((int)item.GetNegociatedValue());
					preBargain = BargainUIManager.GetPreBargainValue(item, postValue);
					return;
				}
				finally
				{
					item.RemoveItemFeature(val);
				}
			}
		}
		postValue = Math.Abs((int)item.GetNegociatedValue());
		preBargain = BargainUIManager.GetPreBargainValue(item, postValue);
	}

	private static bool TryGetPreviewFeatureSpec(BargainType? previewType, int previewPercent, bool playerSold, out string featureId, out Func<ItemFeature> creator)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Expected I4, but got Unknown
		featureId = null;
		creator = null;
		if (!previewType.HasValue)
		{
			return false;
		}
		int p = Math.Abs(previewPercent);
		BargainType value = previewType.Value;
		switch ((int)value)
		{
		case 0:
			if (!playerSold)
			{
				return false;
			}
			featureId = "bargainDiscount";
			creator = () => ItemFeatureList.BargainDiscount(p);
			return true;
		case 1:
			if (!playerSold)
			{
				return false;
			}
			featureId = "bargainMarkup";
			creator = () => ItemFeatureList.BargainMarkup(p);
			return true;
		case 2:
			if (playerSold)
			{
				return false;
			}
			featureId = "bargainBuyingMarkup";
			creator = () => ItemFeatureList.BargainBuyingMarkup(p);
			return true;
		case 3:
			if (playerSold)
			{
				return false;
			}
			featureId = "bargainBuyingDiscount";
			creator = () => ItemFeatureList.BargainBuyingDiscount(p);
			return true;
		case 4:
			featureId = (playerSold ? "blackmailMarkup" : "blackmailDiscount");
			creator = (playerSold ? ((Func<ItemFeature>)(() => ItemFeatureList.BlackmailMarkup(20))) : ((Func<ItemFeature>)(() => ItemFeatureList.BlackmailDiscount(20))));
			return true;
		case 5:
			featureId = (playerSold ? "threatenMarkup" : "threatenDiscount");
			creator = (playerSold ? ((Func<ItemFeature>)(() => ItemFeatureList.ThreatenMarkup(20))) : ((Func<ItemFeature>)(() => ItemFeatureList.ThreatenDiscount(20))));
			return true;
		default:
			return false;
		}
	}

	private static void ApplyNaloxgoneChecks(GameItem item, string factionId, ref double simAmount)
	{
		ApplyNaloxgoneSingle(item, factionId, ref simAmount);
		List<GameItem> list = item.FindAllChildItems();
		if (list == null)
		{
			return;
		}
		for (int i = 0; i < list.Count; i++)
		{
			GameItem val = list[i];
			if (val != null && !val.IsTag("ITEM_BEHIND_LOCK_TAG"))
			{
				ApplyNaloxgoneSingle(val, factionId, ref simAmount);
			}
		}
	}

	private static void ApplyNaloxgoneSingle(GameItem item, string factionId, ref double simAmount)
	{
		if (item != null && string.Equals(item.identifier, "pure_white_injector", StringComparison.Ordinal))
		{
			double num = 0.0;
			if (item.IsConditionActive("freeNormal"))
			{
				num = -4.0;
			}
			else if (item.IsConditionActive("freeFree"))
			{
				num = 1.0;
			}
			if (num != 0.0)
			{
				simAmount = ClampRep(simAmount + ApplyReputationRules(num, factionId));
			}
		}
	}

	private static double ClampRep(double value)
	{
		if (value < -200.0)
		{
			return -200.0;
		}
		if (value > 200.0)
		{
			return 200.0;
		}
		return value;
	}

	private static double ApplyReputationRules(double rep, string factionId)
	{
		if (factionId == null)
		{
			factionId = string.Empty;
		}
		try
		{
			if (rep > 0.0)
			{
				if (StartingPerk.IsBlabbermouth() && (factionId.Equals("FACTION_BLACK_MARKET") || factionId.Equals("FACTION_REVOLUTION")))
				{
					rep *= 0.5;
				}
				if (StartingPerk.IsSycophant() && factionId.Equals("FACTION_UPPER_LEVEL"))
				{
					rep *= 1.25;
				}
				if (Difficulty.Rules != null)
				{
					rep *= (double)Difficulty.Rules.reputationGainMultiplier;
				}
			}
			else if (rep < 0.0)
			{
				if (factionId.Equals("FACTION_BLACK_MARKET"))
				{
					rep *= 2.0;
				}
				if (factionId.Equals("FACTION_SECURITY") && StoreReputation.IsPerkUnlocked("UL_PETITION"))
				{
					rep *= 2.0;
				}
				if (Difficulty.Rules != null)
				{
					rep *= (double)Difficulty.Rules.reputationLossMultiplier;
				}
			}
		}
		catch (Exception)
		{
		}
		return rep;
	}

	internal static List<GameItem> TradeItems(StoreClient client, bool playerSold)
	{
		try
		{
			if (playerSold)
			{
				NegociationUIManager instance = NegociationUIManager.Instance;
				return ((Object)(object)instance != (Object)null) ? instance.GetSellableItem() : null;
			}
			EmporiumEntry instance2 = EmporiumEntry.Instance;
			if ((Object)(object)instance2 == (Object)null)
			{
				return null;
			}
			List<GameItem> backInvItems = instance2.GetBackInvItems();
			if (backInvItems == null)
			{
				return null;
			}
			List<GameItem> list = new List<GameItem>();
			for (int i = 0; i < backInvItems.Count; i++)
			{
				if (backInvItems[i] != null && !GeneralHelper.IsItemOwned(backInvItems[i]))
				{
					list.Add(backInvItems[i]);
				}
			}
			if (client.isMultiBuyDisabled && list.Count > 1)
			{
				long num = FooterTotal();
				if (num > 0)
				{
					if (BargainPreview.Active)
					{
						for (int j = 0; j < list.Count; j++)
						{
							if (Math.Abs((int)BargainPreview.ValueOf(list[j])) == num)
							{
								return new List<GameItem> { list[j] };
							}
						}
					}
					for (int k = 0; k < list.Count; k++)
					{
						if (Math.Abs((int)list[k].GetNegociatedValue()) == num)
						{
							return new List<GameItem> { list[k] };
						}
					}
				}
				return new List<GameItem> { list[0] };
			}
			return list;
		}
		catch (Exception ex)
		{
			ModLogger.Error("预计声望取货失败: " + ex);
			return null;
		}
	}

	private static long FooterTotal()
	{
		try
		{
			if ((Object)(object)NegociationUIManager.Instance == (Object)null || (Object)(object)NegociationUIManager.Instance.uiObject == (Object)null)
			{
				return -1L;
			}
			TabletFrame component = NegociationUIManager.Instance.uiObject.GetComponent<TabletFrame>();
			if ((Object)(object)component == (Object)null || (Object)(object)component.footer == (Object)null)
			{
				return -1L;
			}
			string localizedUI = LocHelper.GetLocalizedUI("ui_nego_total", Array.Empty<object>());
			string localizedUI2 = LocHelper.GetLocalizedUI("ui_nego_total_wholesale", Array.Empty<object>());
			for (int i = 0; i < ((Transform)component.footer).childCount; i++)
			{
				Transform child = ((Transform)component.footer).GetChild(i);
				RectTransform val = (RectTransform)(object)((child is RectTransform) ? child : null);
				if ((Object)(object)val == (Object)null || ((Object)val).name != "FooterRow")
				{
					continue;
				}
				Transform val2 = ((Transform)val).Find("Label");
				TextMeshProUGUI val3 = (((Object)(object)val2 != (Object)null) ? ((Component)val2).GetComponent<TextMeshProUGUI>() : null);
				if ((Object)(object)val3 == (Object)null)
				{
					continue;
				}
				string a = ((TMP_Text)val3).text;
				if (string.Equals(a, localizedUI, StringComparison.Ordinal) || string.Equals(a, localizedUI2, StringComparison.Ordinal))
				{
					Transform val4 = ((Transform)val).Find("Value");
					TextMeshProUGUI val5 = (((Object)(object)val4 != (Object)null) ? ((Component)val4).GetComponent<TextMeshProUGUI>() : null);
					if (!((Object)(object)val5 == (Object)null))
					{
						return FirstNumber(((TMP_Text)val5).text);
					}
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("读取总计失败: " + ex);
		}
		return -1L;
	}

	private static long FirstNumber(string rich)
	{
		if (string.IsNullOrEmpty(rich))
		{
			return -1L;
		}
		StringBuilder stringBuilder = new StringBuilder(12);
		bool flag = false;
		foreach (char c in rich)
		{
			switch (c)
			{
			case '<':
				flag = true;
				continue;
			case '>':
				flag = false;
				continue;
			default:
				if (flag)
				{
					continue;
				}
				switch (c)
				{
				case '0':
				case '1':
				case '2':
				case '3':
				case '4':
				case '5':
				case '6':
				case '7':
				case '8':
				case '9':
					stringBuilder.Append(c);
					continue;
				default:
					if (stringBuilder.Length <= 0)
					{
						continue;
					}
					break;
				case '/':
					break;
				}
				break;
			}
			break;
		}
		if (!long.TryParse(stringBuilder.ToString(), out var result))
		{
			return -1L;
		}
		return result;
	}

	private static bool CounterHasOwnedItem()
	{
		try
		{
			EmporiumEntry instance = EmporiumEntry.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return true;
			}
			List<GameItem> backInvItems = instance.GetBackInvItems();
			if (backInvItems == null)
			{
				return true;
			}
			for (int i = 0; i < backInvItems.Count; i++)
			{
				if (backInvItems[i] != null && GeneralHelper.IsItemOwned(backInvItems[i]))
				{
					return true;
				}
			}
			return backInvItems.Count == 0;
		}
		catch (Exception)
		{
			return true;
		}
	}

	internal static string BuildTooltipRep(BargainUIManager bargain, BargainType type, int percent)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)bargain == (Object)null)
		{
			return null;
		}
		StoreClient val = CurrentClient();
		if (val == null)
		{
			return null;
		}
		bool flag = val.IsClientBuying();
		bool flag2 = val.IsClientSelling();
		if (!flag && !flag2)
		{
			return null;
		}
		if (!TryPreviewMultipliers(bargain, type, percent, out var sell, out var buy))
		{
			sell = val.GetTradeRepMultiplier(true);
			buy = val.GetTradeRepMultiplier(false);
		}
		string text = FormatSegments(flag, flag2, sell, buy, val.clientFaction);
		bool flag3 = ResolvePlayerSold(type, flag, flag2);
		string text2 = Estimate(val, flag3, flag3 ? sell : buy, type, percent, includeResult: true).Trim();
		string text3 = "<nobr>" + LocText.RepMultiplierLabel + "  " + text + "</nobr>";
		if (text2.Length <= 0)
		{
			return text3;
		}
		return text3 + "\n<nobr>" + text2 + "</nobr>";
	}

	private static bool TryMapPreviewKind(BargainPreviewKind kind, out BargainType type)
	{
		switch (kind)
		{
		case BargainPreviewKind.SellDiscount:
			type = (BargainType)0;
			return true;
		case BargainPreviewKind.SellMarkup:
			type = (BargainType)1;
			return true;
		case BargainPreviewKind.BuyMarkup:
			type = (BargainType)2;
			return true;
		case BargainPreviewKind.BuyDiscount:
			type = (BargainType)3;
			return true;
		default:
			type = (BargainType)0;
			return false;
		}
	}

	private static bool IsPreviewValidForClient(BargainType type, bool clientBuys, bool clientSells)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Invalid comparison between Unknown and I4
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Invalid comparison between Unknown and I4
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Invalid comparison between Unknown and I4
		if ((int)type == 0 || (int)type == 1)
		{
			return clientBuys;
		}
		if ((int)type == 2 || (int)type == 3)
		{
			return clientSells;
		}
		return false;
	}

	private static bool ResolvePlayerSold(BargainType type, bool clientBuys, bool clientSells)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Invalid comparison between Unknown and I4
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Invalid comparison between Unknown and I4
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Invalid comparison between Unknown and I4
		if ((int)type == 0 || (int)type == 1)
		{
			return true;
		}
		if ((int)type == 2 || (int)type == 3)
		{
			return false;
		}
		return ResolveDefaultPlayerSold(clientBuys, clientSells);
	}

	private static bool ResolveDefaultPlayerSold(bool clientBuys, bool clientSells)
	{
		if (clientBuys && !clientSells)
		{
			return true;
		}
		if (!clientBuys && clientSells)
		{
			return false;
		}
		return CounterHasOwnedItem();
	}

	private static string FormatSegments(bool clientBuys, bool clientSells, double sellMult, double buyMult, string factionId)
	{
		string text = "";
		if (clientBuys)
		{
			text += Segment(LocHelper.GetLocalizedUI("ui_nego_title_selling", Array.Empty<object>()), sellMult, factionId);
		}
		if (clientSells)
		{
			if (text.Length > 0)
			{
				text += "    ";
			}
			text += Segment(LocHelper.GetLocalizedUI("ui_nego_title_buying", Array.Empty<object>()), buyMult, factionId);
		}
		return text;
	}

	private static bool TryPreviewMultipliers(BargainUIManager bargain, BargainType type, int percent, out double sell, out double buy)
	{
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		sell = 0.0;
		buy = 0.0;
		try
		{
			_ = bargain.DiscountOffered;
			if (previewMultipliers == null)
			{
				previewMultipliers = AccessTools.Method(typeof(BargainUIManager), "ComputePreviewMultipliers", (Type[])null, (Type[])null);
			}
			if (previewMultipliers == null)
			{
				return false;
			}
			if (!(previewMultipliers.Invoke(bargain, new object[2] { type, percent }) is ValueTuple<double, double> tuple))
			{
				return false;
			}
			(sell, buy) = tuple;
			return true;
		}
		catch (Exception ex)
		{
			ModLogger.Error("声望倍率预览失败: " + ex);
			return false;
		}
	}

	private static string Segment(string label, double mult, string factionId)
	{
		return label + ": x" + mult.ToString("0.00", CultureInfo.InvariantCulture) + " [" + RepPer1000(mult, factionId).ToString("0.00", CultureInfo.InvariantCulture) + "]";
	}

	private static double RepPer1000(double tradeMult, string factionId)
	{
		double num = 1000.0 * tradeMult;
		if (factionId != null)
		{
			if (factionId.Equals("FACTION_LOWER_LEVEL"))
			{
				num *= 0.66;
			}
			else if (factionId.Equals("FACTION_UPPER_LEVEL"))
			{
				num *= 1.2;
			}
		}
		if (StartingPerk.IsDiplomatic() && num > 0.0)
		{
			num *= 1.33;
		}
		return num / 400.0;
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
}
