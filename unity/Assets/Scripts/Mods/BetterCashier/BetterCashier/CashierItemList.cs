using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterCashier;

internal static class CashierItemList
{
	internal const float CardHeight = 78f;

	private const float ProfitWidth = 168f;

	private const float ProfitTextWidth = 150f;

	private static readonly Color ClampGlowColor = new Color(0.95f, 0.72f, 0.25f, 0.26f);

	private static CashierListMode mode = CashierListMode.None;

	private static GameItem pendingItem;

	private static GameItem expandedItem;

	private static CashierItemCard selectedCard;

	private static string lastDetail;

	private static string lastRefresh;

	private static bool lastEmpty;

	private static float lastWidth = -1f;

	private static readonly List<CashierItemCard> currentBuild = new List<CashierItemCard>();

	private static readonly List<GameItem> builtItems = new List<GameItem>();

	private static readonly List<CashierItemCard> cardQuery = new List<CashierItemCard>();

	private static bool refreshing;

	private static readonly Dictionary<string, LoadedMod> modById = new Dictionary<string, LoadedMod>(StringComparer.OrdinalIgnoreCase);

	private static float nextModScan;

	private static float ContentWidth => NarrowLayout.CardWidth;

	public static CashierListMode CurrentMode => mode;

	private static string UnitText(long unit)
	{
		return LocText.UnitPrice + unit.ToString("N0", CultureInfo.InvariantCulture);
	}

	public static void BeginRow(GameItem item)
	{
		pendingItem = item;
		if (item != null)
		{
			builtItems.Add(item);
		}
	}

	public static void BeginBuying()
	{
		mode = CashierListMode.Buying;
		currentBuild.Clear();
		builtItems.Clear();
	}

	public static void BeginSelling()
	{
		mode = CashierListMode.Selling;
		currentBuild.Clear();
		builtItems.Clear();
	}

	public static void EndRow()
	{
		pendingItem = null;
	}

	public static void MarkExpanded(GameItem item)
	{
		expandedItem = item;
	}

	public static void MarkSelected(CashierItemCard card)
	{
		selectedCard = card;
	}

	public static void BeginRebuild(NegociationUIManager manager)
	{
		expandedItem = null;
		selectedCard = null;
		mode = CashierListMode.None;
		currentBuild.Clear();
		builtItems.Clear();
		ExpandedRowLayout.Reset();
	}

	private static Sprite LoadIcon(GameItem item)
	{
		try
		{
			if (item == null || string.IsNullOrEmpty(item.spritePath))
			{
				return null;
			}
			if (item.useSpriteFromMod)
			{
				if (string.IsNullOrEmpty(item.spriteAtlasPath))
				{
					return null;
				}
				LoadedMod val = FindMod(item.spriteAtlasPath);
				if (val != null && val.Sprites != null && val.Sprites.TryGetValue(item.spritePath, out var value) && (Object)(object)value != (Object)null)
				{
					return value;
				}
				return RenderHandler.unknownSprite;
			}
			if (string.IsNullOrEmpty(item.spriteAtlasPath))
			{
				return null;
			}
			return RenderHandler.TryLoadFromAtlas(item.spriteAtlasPath, item.spritePath);
		}
		catch
		{
			return null;
		}
	}

	private static LoadedMod FindMod(string id)
	{
		if (modById.TryGetValue(id, out var value))
		{
			return value;
		}
		if (Time.unscaledTime < nextModScan)
		{
			return null;
		}
		nextModScan = Time.unscaledTime + 1f;
		modById.Clear();
		List<LoadedMod> mods = ModLoader.Mods;
		if (mods == null)
		{
			return null;
		}
		for (int i = 0; i < mods.Count; i++)
		{
			LoadedMod val = mods[i];
			if (val != null && val.Manifest != null && !string.IsNullOrEmpty(val.Manifest.ID))
			{
				modById[val.Manifest.ID] = val;
			}
		}
		modById.TryGetValue(id, out value);
		return value;
	}

	private static void Place(RectTransform rt, float x, float y, float w, float h)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)rt == (Object)null))
		{
			rt.anchorMin = new Vector2(0f, 1f);
			rt.anchorMax = new Vector2(0f, 1f);
			rt.pivot = new Vector2(0f, 1f);
			rt.anchoredPosition = new Vector2(x, 0f - y);
			rt.sizeDelta = new Vector2(w, h);
		}
	}

	private static void ApplyCardWidth(CashierItemCard card)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Expected O, but got Unknown
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)card == (Object)null || (Object)(object)card.Row == (Object)null)
		{
			return;
		}
		try
		{
			RectTransform val = (RectTransform)((Component)card.Row).transform;
			val.sizeDelta = new Vector2(ContentWidth, val.sizeDelta.y);
			Transform obj = ((Transform)val).Find("Visuals");
			RectTransform val2 = (RectTransform)(object)((obj is RectTransform) ? obj : null);
			if ((Object)(object)val2 != (Object)null)
			{
				Place(val2, 0f, 0f, ContentWidth, 78f);
			}
			if ((Object)(object)card.Row.hoverVisual != (Object)null)
			{
				RectTransform val3 = (RectTransform)card.Row.hoverVisual.transform;
				val3.sizeDelta = new Vector2(ContentWidth, 78f);
				Transform obj2 = ((Transform)val3).Find("Bar");
				RectTransform val4 = (RectTransform)(object)((obj2 is RectTransform) ? obj2 : null);
				if ((Object)(object)val4 != (Object)null)
				{
					val4.sizeDelta = new Vector2(val4.sizeDelta.x, 78f);
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("卡片宽度重设失败: " + ex);
		}
	}

	private static void ApplyClickable(TabletListRow row)
	{
		if ((Object)(object)row == (Object)null)
		{
			return;
		}
		if (ModSettings.ExpandDetail)
		{
			row.selected = false;
			row.selectable = true;
			return;
		}
		row.selectable = false;
		row.selected = false;
		if ((Object)(object)row.hoverVisual != (Object)null)
		{
			row.hoverVisual.SetActive(false);
		}
	}

	private static void RelayoutVisuals(CashierItemCard card, bool refused, TabletSkin skin)
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0249: Unknown result type (might be due to invalid IL or missing references)
		//IL_0324: Unknown result type (might be due to invalid IL or missing references)
		//IL_0329: Unknown result type (might be due to invalid IL or missing references)
		//IL_0336: Unknown result type (might be due to invalid IL or missing references)
		//IL_033b: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e2: Expected O, but got Unknown
		if ((Object)(object)card == (Object)null || (Object)(object)card.Row == (Object)null || card.Item == null)
		{
			return;
		}
		Transform obj = ((Transform)(RectTransform)((Component)card.Row).transform).Find("Visuals");
		RectTransform val = (RectTransform)(object)((obj is RectTransform) ? obj : null);
		if ((Object)(object)val == (Object)null)
		{
			return;
		}
		float num = 58f;
		float num2 = (78f - num) * 0.5f;
		float num3 = num2 + num * 0.5f;
		bool flag = mode == CashierListMode.Buying && ModSettings.ShowDealPnl;
		float w = (flag ? 150f : (ContentWidth - 86f));
		Transform obj2 = ((Transform)val).Find("Name");
		TextMeshProUGUI val2 = ((obj2 != null) ? ((Component)obj2).GetComponent<TextMeshProUGUI>() : null);
		if ((Object)(object)val2 != (Object)null)
		{
			Place(((TMP_Text)val2).rectTransform, 76f, num2, w, 34f);
			((TMP_Text)val2).enableAutoSizing = false;
			((TMP_Text)val2).fontSize = 22f;
			((TMP_Text)val2).enableWordWrapping = false;
			((TMP_Text)val2).overflowMode = (TextOverflowModes)1;
		}
		Transform obj3 = ((Transform)val).Find("Count");
		TextMeshProUGUI val3 = ((obj3 != null) ? ((Component)obj3).GetComponent<TextMeshProUGUI>() : null);
		if ((Object)(object)val3 != (Object)null)
		{
			((Component)val3).gameObject.SetActive(false);
		}
		card.Count = val3;
		Transform obj4 = ((Transform)val).Find("Unit");
		TextMeshProUGUI val4 = ((obj4 != null) ? ((Component)obj4).GetComponent<TextMeshProUGUI>() : null);
		if ((Object)(object)val4 != (Object)null)
		{
			Place(((TMP_Text)val4).rectTransform, 76f, num2 + 34f, ContentWidth - 86f, 24f);
			((TMP_Text)val4).fontSize = 17f;
			((TMP_Text)val4).enableAutoSizing = false;
			((TMP_Text)val4).overflowMode = (TextOverflowModes)1;
			((Component)val4).gameObject.SetActive(false);
		}
		Transform obj5 = ((Transform)val).Find("Right");
		TextMeshProUGUI val5 = ((obj5 != null) ? ((Component)obj5).GetComponent<TextMeshProUGUI>() : null);
		if ((Object)(object)val5 != (Object)null)
		{
			Place(((TMP_Text)val5).rectTransform, ContentWidth - 168f, 48f, 160f, 24f);
			((TMP_Text)val5).fontSize = 20f;
		}
		Transform obj6 = ((Transform)val).Find("Profit");
		TextMeshProUGUI val6 = ((obj6 != null) ? ((Component)obj6).GetComponent<TextMeshProUGUI>() : null);
		if ((Object)(object)val6 == (Object)null && flag && (Object)(object)skin != (Object)null)
		{
			val6 = TabletUI.NewText(skin, (Transform)(object)val, "Profit", ContentWidth - 172f, 4f, 168f, 26f, (FontRole)0, 17f, TabletStyle.GREEN, (TextAlignmentOptions)4100, false);
		}
		if ((Object)(object)val6 != (Object)null)
		{
			Place(((TMP_Text)val6).rectTransform, ContentWidth - 172f, 4f, 168f, 26f);
			((TMP_Text)val6).fontSize = 17f;
			((TMP_Text)val6).alignment = (TextAlignmentOptions)4100;
			((TMP_Text)val6).overflowMode = (TextOverflowModes)1;
			((Graphic)val6).raycastTarget = false;
			((Component)val6).gameObject.SetActive(flag);
		}
		card.Profit = val6;
		Transform obj7 = ((Transform)val).Find("Icon");
		Image val7 = ((obj7 != null) ? ((Component)obj7).GetComponent<Image>() : null);
		Sprite val8 = LoadIcon(card.Item);
		if ((Object)(object)val7 != (Object)null && (Object)(object)val8 != (Object)null)
		{
			if ((Object)(object)val7.sprite != (Object)(object)val8)
			{
				val7.sprite = val8;
			}
			Rect rect = val8.rect;
			float width = rect.width;
			rect = val8.rect;
			float height = rect.height;
			float num4 = ((width > 0.01f && height > 0.01f) ? (width / height) : 1f);
			float num5 = 56f * num4;
			float num6 = 56f;
			if (num5 > 60f)
			{
				num5 = 60f;
				num6 = 60f / Mathf.Max(0.01f, num4);
			}
			float x = 8f + (60f - num5) * 0.5f;
			float y = num3 - 30f + (60f - num6) * 0.5f;
			Place((RectTransform)((Component)val7).transform, x, y, num5, num6);
			val7.preserveAspect = false;
		}
	}

	internal static TabletListRow BuildCardFor(NegociationUIManager manager, GameItem item, string right, bool refused, Func<string> tooltip, Action onClick)
	{
		try
		{
			if ((Object)(object)manager == (Object)null || (Object)(object)manager.uiObject == (Object)null || item == null)
			{
				return null;
			}
			NegotiationTabletFrame component = manager.uiObject.GetComponent<NegotiationTabletFrame>();
			if ((Object)(object)component == (Object)null || (Object)(object)((TabletFrame)component).content == (Object)null)
			{
				return null;
			}
			BeginRow(item);
			TabletListRow result = TabletUI.ListRow((TabletSkin)(object)component, (Transform)(object)((TabletFrame)component).content, item.GetDisplayName(false), right, refused, tooltip, onClick);
			EndRow();
			return result;
		}
		catch (Exception ex)
		{
			ModLogger.Error("展开项卡片创建失败: " + ex);
			return null;
		}
	}

	public static void OnRowCreated(TabletListRow row, TabletSkin skin, string displayName, string right, bool refused)
	{
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Expected O, but got Unknown
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Unknown result type (might be due to invalid IL or missing references)
		//IL_0234: Unknown result type (might be due to invalid IL or missing references)
		//IL_0239: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0419: Unknown result type (might be due to invalid IL or missing references)
		//IL_041e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0429: Unknown result type (might be due to invalid IL or missing references)
		//IL_0452: Unknown result type (might be due to invalid IL or missing references)
		//IL_0461: Unknown result type (might be due to invalid IL or missing references)
		GameItem val = pendingItem;
		if ((Object)(object)row == (Object)null || (Object)(object)skin == (Object)null || val == null || mode == CashierListMode.None)
		{
			return;
		}
		((Component)row).gameObject.SetActive(true);
		CashierItemCard component = ((Component)row).GetComponent<CashierItemCard>();
		if ((Object)(object)component != (Object)null)
		{
			component.Item = val;
			component.Refused = refused;
			component.RefusalText = right;
			if ((Object)(object)component.Layout == (Object)null)
			{
				component.Layout = ((Component)row).GetComponent<LayoutElement>();
			}
			if ((Object)(object)component.Layout != (Object)null)
			{
				component.Layout.preferredHeight = 78f;
				component.Layout.minHeight = 78f;
			}
			if ((Object)(object)component.Total != (Object)null)
			{
				((TMP_Text)component.Total).fontSize = 20f;
			}
			ApplyCardWidth(component);
			ApplyClickable(row);
			RelayoutVisuals(component, refused, skin);
			currentBuild.Add(component);
			return;
		}
		try
		{
			RectTransform val2 = (RectTransform)((Component)row).transform;
			LayoutElement val3 = ((Component)val2).GetComponent<LayoutElement>();
			if ((Object)(object)val3 == (Object)null)
			{
				val3 = ((Component)val2).gameObject.AddComponent<LayoutElement>();
			}
			val3.preferredHeight = 78f;
			val3.minHeight = 78f;
			val2.sizeDelta = new Vector2(ContentWidth, 78f);
			Transform obj = ((Transform)val2).Find("Visuals");
			RectTransform val4 = (RectTransform)(object)((obj is RectTransform) ? obj : null);
			if ((Object)(object)val4 == (Object)null)
			{
				return;
			}
			Place(val4, 0f, 0f, ContentWidth, 78f);
			Image val5 = null;
			if ((Object)(object)((Transform)val4).Find("CardBorder") == (Object)null)
			{
				val5 = TabletUI.NewStretched((Transform)(object)val4, "CardBorder", skin.frame2, TabletStyle.INK);
				if ((Object)(object)val5 != (Object)null)
				{
					((Component)val5).transform.SetAsFirstSibling();
				}
			}
			else
			{
				val5 = ((Component)((Transform)val4).Find("CardBorder")).GetComponent<Image>();
			}
			float num = 58f;
			float y;
			float num2 = (y = (78f - num) * 0.5f) + num * 0.5f - 30f;
			Sprite val6 = LoadIcon(val);
			if ((Object)(object)val6 != (Object)null && (Object)(object)((Transform)val4).Find("Icon") == (Object)null)
			{
				Rect rect = val6.rect;
				float width = rect.width;
				rect = val6.rect;
				float height = rect.height;
				float num3 = ((width > 0.01f && height > 0.01f) ? (width / height) : 1f);
				float num4 = 56f * num3;
				float num5 = 56f;
				if (num4 > 60f)
				{
					num4 = 60f;
					num5 = 60f / Mathf.Max(0.01f, num3);
				}
				float num6 = 8f + (60f - num4) * 0.5f;
				float num7 = num2 + (60f - num5) * 0.5f;
				Image val7 = TabletUI.NewImage((Transform)(object)val4, "Icon", num6, num7, num4, num5, val6, Color.white, false);
				if ((Object)(object)val7 != (Object)null)
				{
					val7.preserveAspect = false;
					((Graphic)val7).raycastTarget = false;
				}
			}
			Transform obj2 = ((Transform)val4).Find("Name");
			TextMeshProUGUI val8 = ((obj2 != null) ? ((Component)obj2).GetComponent<TextMeshProUGUI>() : null);
			if ((Object)(object)val8 != (Object)null)
			{
				Place(((TMP_Text)val8).rectTransform, 76f, y, ContentWidth - 86f, 34f);
				((TMP_Text)val8).enableAutoSizing = false;
				((TMP_Text)val8).fontSize = 22f;
				((TMP_Text)val8).enableWordWrapping = false;
				((TMP_Text)val8).overflowMode = (TextOverflowModes)1;
				((TMP_Text)val8).alignment = (TextAlignmentOptions)4097;
				((TMP_Text)val8).text = displayName;
			}
			Transform obj3 = ((Transform)val4).Find("Right");
			TextMeshProUGUI val9 = ((obj3 != null) ? ((Component)obj3).GetComponent<TextMeshProUGUI>() : null);
			if ((Object)(object)val9 != (Object)null)
			{
				Place(((TMP_Text)val9).rectTransform, ContentWidth - 168f, 48f, 160f, 24f);
				((TMP_Text)val9).fontSize = 20f;
				((TMP_Text)val9).alignment = (TextAlignmentOptions)4100;
			}
			Transform val10 = ((Transform)val4).Find("Separator");
			if ((Object)(object)val10 != (Object)null)
			{
				((Component)val10).gameObject.SetActive(false);
			}
			if ((Object)(object)row.hoverVisual != (Object)null)
			{
				RectTransform val11 = (RectTransform)row.hoverVisual.transform;
				val11.sizeDelta = new Vector2(ContentWidth, 78f);
				Transform obj4 = ((Transform)val11).Find("Bar");
				RectTransform val12 = (RectTransform)(object)((obj4 is RectTransform) ? obj4 : null);
				if ((Object)(object)val12 != (Object)null)
				{
					val12.sizeDelta = new Vector2(val12.sizeDelta.x, 78f);
				}
			}
			CashierItemCard cashierItemCard = ((Component)val2).gameObject.AddComponent<CashierItemCard>();
			cashierItemCard.Item = val;
			cashierItemCard.Row = row;
			cashierItemCard.Name = val8;
			cashierItemCard.Unit = null;
			cashierItemCard.Total = val9;
			cashierItemCard.Border = val5;
			cashierItemCard.Layout = val3;
			cashierItemCard.Refused = refused;
			cashierItemCard.RefusalText = right;
			RelayoutVisuals(cashierItemCard, refused, skin);
			if ((Object)(object)val9 != (Object)null)
			{
				((TMP_Text)val9).text = right;
			}
			ApplyClickable(row);
			currentBuild.Add(cashierItemCard);
		}
		catch (Exception ex)
		{
			ModLogger.Error("商品卡片创建失败: " + ex);
		}
	}

	internal static GameItem SingleCardTarget()
	{
		try
		{
			EmporiumEntry instance = EmporiumEntry.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return null;
			}
			List<GameItem> backInvItems = instance.GetBackInvItems();
			if (backInvItems == null || backInvItems.Count == 0)
			{
				return null;
			}
			Dictionary<string, GameItem> dictionary = new Dictionary<string, GameItem>();
			Dictionary<string, GameItem> dictionary2 = new Dictionary<string, GameItem>();
			for (int i = 0; i < backInvItems.Count; i++)
			{
				GameItem val = backInvItems[i];
				if (val == null)
				{
					continue;
				}
				bool flag;
				try
				{
					flag = GeneralHelper.IsItemOwned(val);
				}
				catch (Exception)
				{
					continue;
				}
				string key = GroupKey(val);
				if (flag)
				{
					if (!dictionary.ContainsKey(key))
					{
						dictionary[key] = val;
					}
				}
				else if (!dictionary2.ContainsKey(key))
				{
					dictionary2[key] = val;
				}
			}
			if (dictionary.Count == 1 && dictionary2.Count == 0)
			{
				using Dictionary<string, GameItem>.ValueCollection.Enumerator enumerator = dictionary.Values.GetEnumerator();
				if (enumerator.MoveNext())
				{
					return enumerator.Current;
				}
			}
			if (dictionary2.Count == 1 && dictionary.Count == 0)
			{
				using Dictionary<string, GameItem>.ValueCollection.Enumerator enumerator = dictionary2.Values.GetEnumerator();
				if (enumerator.MoveNext())
				{
					return enumerator.Current;
				}
			}
			return null;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static string GroupKey(GameItem item)
	{
		if (!ModSettings.StackCards)
		{
			return "uid|" + ((object)item).GetHashCode();
		}
		long num = DisplayValue(item);
		int num2 = Mathf.Max(1, item.unitCount);
		long num3 = (long)Math.Round((double)num / (double)num2);
		return item.GetDisplayName(false) + "|" + item.spriteAtlasPath + "|" + item.spritePath + "|" + num3;
	}

	internal static bool IsDonationClient()
	{
		try
		{
			PlayerStore instance = PlayerStore.Instance;
			if (instance == null || instance.currentClientInstance == null)
			{
				return false;
			}
			StoreClient clientBlueprint = instance.currentClientInstance.GetClientBlueprint();
			if (clientBlueprint == null || clientBlueprint.clientItemFeatureBuying == null)
			{
				return false;
			}
			return clientBlueprint.clientItemFeatureBuying.Contains("bribeDonation");
		}
		catch (Exception)
		{
			return false;
		}
	}

	internal static long DisplayValue(GameItem item)
	{
		if (item == null)
		{
			return 0L;
		}
		try
		{
			return IsDonationClient() ? item.GetDonationCreditValue() : item.GetNegociatedValue();
		}
		catch (Exception)
		{
			return 0L;
		}
	}

	internal static long DealProfit(out int itemCount)
	{
		itemCount = 0;
		try
		{
			NegociationUIManager instance = NegociationUIManager.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return 0L;
			}
			List<GameItem> sellableItem = instance.GetSellableItem();
			if (sellableItem == null)
			{
				return 0L;
			}
			long num = 0L;
			for (int i = 0; i < sellableItem.Count; i++)
			{
				GameItem val = sellableItem[i];
				if (val != null)
				{
					long num2 = (BargainPreview.Active ? BargainPreview.ValueOf(val) : DisplayValue(val));
					num += num2 - BoughtPrice(val);
					itemCount++;
				}
			}
			return num;
		}
		catch (Exception)
		{
			return 0L;
		}
	}

	private static bool MultiBuyDisabled()
	{
		try
		{
			PlayerStore instance = PlayerStore.Instance;
			if (instance == null || instance.currentClientInstance == null)
			{
				return false;
			}
			return instance.currentClientInstance.GetClientBlueprint()?.isMultiBuyDisabled ?? false;
		}
		catch
		{
			return false;
		}
	}

	public static void RequestRefresh(NegociationUIManager manager)
	{
		if (!((Object)(object)manager == (Object)null))
		{
			Refresh(manager);
		}
	}

	public static void Refresh(NegociationUIManager manager)
	{
		if (refreshing)
		{
			return;
		}
		refreshing = true;
		try
		{
			RefreshCore(manager);
		}
		finally
		{
			refreshing = false;
		}
	}

	private static void RefreshCore(NegociationUIManager manager)
	{
		if ((Object)(object)manager == (Object)null || (Object)(object)manager.uiObject == (Object)null)
		{
			return;
		}
		NegotiationTabletFrame component = manager.uiObject.GetComponent<NegotiationTabletFrame>();
		if ((Object)(object)component == (Object)null || (Object)(object)((TabletFrame)component).content == (Object)null)
		{
			return;
		}
		cardQuery.Clear();
		((Component)((TabletFrame)component).content).GetComponentsInChildren<CashierItemCard>(true, cardQuery);
		List<CashierItemCard> list = cardQuery;
		if (list == null || list.Count == 0)
		{
			if (!lastEmpty)
			{
				lastEmpty = true;
				ModLogger.Msg("商品卡片刷新: 没有卡片，跳过");
			}
			return;
		}
		lastEmpty = false;
		if (!ModSettings.ExpandDetail)
		{
			for (int num = ((Transform)((TabletFrame)component).content).childCount - 1; num >= 0; num--)
			{
				Transform child = ((Transform)((TabletFrame)component).content).GetChild(num);
				if ((Object)(object)child != (Object)null && ((Object)child).name == "SelectedRow")
				{
					Object.Destroy((Object)(object)((Component)child).gameObject);
				}
			}
		}
		float contentWidth = ContentWidth;
		if (lastWidth >= 0f && Mathf.Abs(lastWidth - contentWidth) > 0.5f)
		{
			int num2 = 0;
			for (int i = 0; i < list.Count; i++)
			{
				CashierItemCard cashierItemCard = list[i];
				if (!((Object)(object)cashierItemCard == (Object)null) && !((Object)(object)cashierItemCard.Row == (Object)null) && cashierItemCard.Item != null)
				{
					ApplyCardWidth(cashierItemCard);
					RelayoutVisuals(cashierItemCard, cashierItemCard.Refused, (TabletSkin)(object)component);
					num2++;
				}
			}
			ModLogger.Msg("面板宽度变化: " + lastWidth.ToString("F0") + "→" + contentWidth.ToString("F0") + "，重排卡片 " + num2 + " 张");
		}
		lastWidth = contentWidth;
		try
		{
			List<CashierItemCard> list2 = new List<CashierItemCard>();
			Dictionary<GameItem, int> dictionary = new Dictionary<GameItem, int>();
			foreach (CashierItemCard item in list)
			{
				if ((Object)(object)item == (Object)null || item.Item == null || (Object)(object)item.Row == (Object)null || (!((Component)item.Row).gameObject.activeSelf && !currentBuild.Contains(item)))
				{
					continue;
				}
				ApplyClickable(item.Row);
				if (dictionary.TryGetValue(item.Item, out var value))
				{
					CashierItemCard cashierItemCard2 = list2[value];
					if (PreferNewer(item, cashierItemCard2))
					{
						SetCollapsed(cashierItemCard2, collapsed: true);
						list2[value] = item;
					}
					else
					{
						SetCollapsed(item, collapsed: true);
					}
				}
				else
				{
					dictionary[item.Item] = list2.Count;
					if (builtItems.Count <= 0 || builtItems.Contains(item.Item))
					{
						list2.Add(item);
					}
				}
			}
			if (list2.Count == 0)
			{
				ModLogger.Msg("商品卡片刷新: 没有可用卡片，跳过（共 " + list.Count + "）");
				return;
			}
			int num3 = 0;
			List<CashierItemCard> list3 = new List<CashierItemCard>();
			Dictionary<CashierItemCard, long> dictionary2 = new Dictionary<CashierItemCard, long>();
			if (mode == CashierListMode.None)
			{
				foreach (CashierItemCard item2 in list2)
				{
					list3.Add(item2);
					dictionary2[item2] = DisplayValue(item2.Item);
					SetClampGlow(item2, on: false);
				}
				num3 = list2.Count;
			}
			else if (mode == CashierListMode.Selling && MultiBuyDisabled())
			{
				foreach (CashierItemCard item3 in list2)
				{
					int num4 = Mathf.Max(1, item3.Item.unitCount);
					long num5 = DisplayValue(item3.Item);
					long unit = ((num4 > 0) ? ((long)Math.Round((double)num5 / (double)num4)) : 0);
					Show(item3, item3.Item.GetDisplayName(false), num4, unit, num5, refusedOnly: false, 0L);
					item3.SetSelected((Object)(object)item3 == (Object)(object)selectedCard);
					SetClampGlow(item3, on: false);
					list3.Add(item3);
					dictionary2[item3] = num5;
					num3++;
				}
			}
			else
			{
				Dictionary<string, List<CashierItemCard>> dictionary3 = new Dictionary<string, List<CashierItemCard>>();
				List<string> list4 = new List<string>();
				foreach (CashierItemCard item4 in list2)
				{
					if (item4.Refused)
					{
						Show(item4, item4.Item.GetDisplayName(false), 1, 0L, 0L, refusedOnly: true, 0L);
						if ((Object)(object)item4.Total != (Object)null)
						{
							((TMP_Text)item4.Total).text = item4.RefusalText;
						}
						list3.Add(item4);
						dictionary2[item4] = 0L;
						num3++;
					}
					else
					{
						string text = GroupKey(item4.Item);
						if (!dictionary3.TryGetValue(text, out var value2))
						{
							value2 = (dictionary3[text] = new List<CashierItemCard>());
							list4.Add(text);
						}
						value2.Add(item4);
					}
				}
				GameItem val = null;
				if (mode == CashierListMode.Buying)
				{
					PlayerStore instance = PlayerStore.Instance;
					if (instance != null && instance.currentClientInstance != null)
					{
						val = FindClampDoubleItem(instance.currentClientInstance.GetClientBlueprint());
					}
				}
				foreach (string item5 in list4)
				{
					List<CashierItemCard> list6 = dictionary3[item5];
					if (list6.Count == 0)
					{
						continue;
					}
					CashierItemCard cashierItemCard3 = list6[0];
					for (int j = 0; j < list6.Count; j++)
					{
						if (currentBuild.Contains(list6[j]))
						{
							cashierItemCard3 = list6[j];
							break;
						}
					}
					if (!currentBuild.Contains(cashierItemCard3))
					{
						for (int k = 0; k < list6.Count; k++)
						{
							if ((Object)(object)list6[k].Row != (Object)null && ((Component)list6[k].Row).gameObject.activeSelf)
							{
								cashierItemCard3 = list6[k];
								break;
							}
						}
					}
					if ((Object)(object)selectedCard != (Object)null && list6.Contains(selectedCard))
					{
						cashierItemCard3 = selectedCard;
					}
					long num6 = 0L;
					int num7 = 0;
					long num8 = 0L;
					foreach (CashierItemCard item6 in list6)
					{
						num6 += DisplayValue(item6.Item);
						num7 += Mathf.Max(1, item6.Item.unitCount);
						num8 += BoughtPrice(item6.Item);
					}
					long unit2 = ((num7 > 0) ? ((long)Math.Round((double)num6 / (double)num7)) : 0);
					long profit = num6 - num8;
					bool showProfit = mode == CashierListMode.Buying && ModSettings.ShowDealPnl;
					bool flag = false;
					if (val != null)
					{
						for (int l = 0; l < list6.Count; l++)
						{
							if ((Object)(object)list6[l] != (Object)null && list6[l].Item == val)
							{
								flag = true;
								break;
							}
						}
					}
					Show(cashierItemCard3, cashierItemCard3.Item.GetDisplayName(false), num7, unit2, num6, refusedOnly: false, profit, showProfit);
					cashierItemCard3.SetSelected((Object)(object)cashierItemCard3 == (Object)(object)selectedCard);
					SetClampGlow(cashierItemCard3, flag);
					list3.Add(cashierItemCard3);
					dictionary2[cashierItemCard3] = num6;
					foreach (CashierItemCard item7 in list6)
					{
						if ((Object)(object)item7 != (Object)(object)cashierItemCard3)
						{
							SetCollapsed(item7, collapsed: true);
						}
					}
					num3++;
				}
			}
			HashSet<CashierItemCard> hashSet = new HashSet<CashierItemCard>(list3);
			foreach (CashierItemCard item8 in list2)
			{
				if (!hashSet.Contains(item8))
				{
					SetCollapsed(item8, collapsed: true);
				}
			}
			foreach (CashierItemCard item9 in list3)
			{
				SetCollapsed(item9, collapsed: false);
			}
			if (mode != CashierListMode.Selling || !MultiBuyDisabled())
			{
				SortByTotal(list3, dictionary2);
			}
			string text2 = "";
			if (ModLogger.Verbose)
			{
				foreach (CashierItemCard item10 in list2)
				{
					text2 = text2 + item10.Item.GetDisplayName(false) + "×" + item10.Item.unitCount + "@" + DisplayValue(item10.Item) + "; ";
				}
			}
			if (text2.Length > 0 && text2 != lastDetail)
			{
				lastDetail = text2;
				ModLogger.Msg("商品清单: " + text2);
			}
			string text3 = $"{mode}|{list2.Count}|{list.Count}|{num3}|{ModSettings.StackCards}";
			if (text3 != lastRefresh)
			{
				lastRefresh = text3;
				ModLogger.Msg("商品卡片刷新: 模式=" + mode.ToString() + " 卡片=" + list2.Count + " 行=" + list.Count + " 显示=" + num3 + " 堆叠=" + (ModSettings.StackCards ? "开" : "关"));
			}
			LayoutRebuilder.MarkLayoutForRebuild(((TabletFrame)component).content);
		}
		catch (Exception ex)
		{
			ModLogger.Error("商品列表刷新失败: " + ex);
		}
	}

	internal static GameItem FindClampDoubleItem(StoreClient client)
	{
		try
		{
			if (client == null || !client.useClientBudget)
			{
				return null;
			}
			NegociationUIManager instance = NegociationUIManager.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return null;
			}
			List<GameItem> sellableItem = instance.GetSellableItem();
			if (sellableItem == null || sellableItem.Count == 0)
			{
				return null;
			}
			long num = 0L;
			GameItem val = null;
			for (int i = 0; i < sellableItem.Count; i++)
			{
				GameItem val2 = sellableItem[i];
				if (val2 == null)
				{
					continue;
				}
				long num2 = Math.Abs(val2.GetNegociatedValue());
				if (num2 > 0)
				{
					num += num2;
					if (val == null && GeneralHelper.IsItemOwned(val2))
					{
						val = val2;
					}
				}
			}
			if (val == null || num <= client.GetBudget())
			{
				return null;
			}
			return val;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static void SetClampGlow(CashierItemCard card, bool on)
	{
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)card == (Object)null || (Object)(object)card.Row == (Object)null)
			{
				return;
			}
			Transform obj = ((Component)card.Row).transform.Find("Visuals");
			RectTransform val = (RectTransform)(object)((obj is RectTransform) ? obj : null);
			if ((Object)(object)val == (Object)null)
			{
				return;
			}
			Transform val2 = ((Transform)val).Find("ClampGlow");
			Image val3 = (((Object)(object)val2 != (Object)null) ? ((Component)val2).GetComponent<Image>() : null);
			if ((Object)(object)val3 == (Object)null)
			{
				if (!on)
				{
					return;
				}
				val3 = TabletUI.NewStretched((Transform)(object)val, "ClampGlow", (Sprite)null, ClampGlowColor);
				if ((Object)(object)val3 == (Object)null)
				{
					return;
				}
				((Graphic)val3).raycastTarget = false;
				((Component)val3).transform.SetSiblingIndex(1);
			}
			if (((Component)val3).gameObject.activeSelf != on)
			{
				((Component)val3).gameObject.SetActive(on);
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("抹零高亮失败: " + ex);
		}
	}

	private static void SortByTotal(List<CashierItemCard> displayed, Dictionary<CashierItemCard, long> totals)
	{
		if (displayed == null || displayed.Count < 2)
		{
			return;
		}
		Dictionary<CashierItemCard, int> rank = new Dictionary<CashierItemCard, int>();
		for (int i = 0; i < displayed.Count; i++)
		{
			rank[displayed[i]] = i;
		}
		displayed.Sort(delegate(CashierItemCard a, CashierItemCard b)
		{
			long value = (totals.ContainsKey(a) ? totals[a] : 0);
			int num4 = (totals.ContainsKey(b) ? totals[b] : 0).CompareTo(value);
			if (num4 != 0)
			{
				return num4;
			}
			string strA = ((a.Item != null) ? a.Item.GetDisplayName(false) : "");
			string strB = ((b.Item != null) ? b.Item.GetDisplayName(false) : "");
			int num5 = string.CompareOrdinal(strA, strB);
			if (num5 != 0)
			{
				return num5;
			}
			int num6 = (rank.ContainsKey(a) ? rank[a] : 0);
			int value2 = (rank.ContainsKey(b) ? rank[b] : 0);
			return num6.CompareTo(value2);
		});
		for (int num = 0; num < displayed.Count; num++)
		{
			CashierItemCard cashierItemCard = displayed[num];
			if ((Object)(object)cashierItemCard != (Object)null && (Object)(object)cashierItemCard.Row != (Object)null)
			{
				((Component)cashierItemCard.Row).transform.SetSiblingIndex(num);
			}
		}
		Transform parent = ((Component)displayed[0].Row).transform.parent;
		List<Transform> list = new List<Transform>();
		for (int num2 = 0; num2 < parent.childCount; num2++)
		{
			Transform child = parent.GetChild(num2);
			if ((Object)(object)((Component)child).GetComponent<CashierItemCard>() == (Object)null && ((Component)child).gameObject.activeSelf)
			{
				list.Add(child);
			}
		}
		for (int num3 = 0; num3 < list.Count; num3++)
		{
			list[num3].SetSiblingIndex(num3);
		}
	}

	private static bool PreferNewer(CashierItemCard candidate, CashierItemCard current)
	{
		bool flag = currentBuild.Contains(candidate);
		bool flag2 = currentBuild.Contains(current);
		if (flag != flag2)
		{
			return flag;
		}
		return ((Component)candidate).transform.GetSiblingIndex() > ((Component)current).transform.GetSiblingIndex();
	}

	private static void SetCollapsed(CashierItemCard card, bool collapsed)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected O, but got Unknown
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)card == (Object)null || (Object)(object)card.Row == (Object)null)
		{
			return;
		}
		((Component)card.Row).gameObject.SetActive(true);
		RectTransform val = (RectTransform)((Component)card.Row).transform;
		Transform obj = ((Transform)val).Find("Visuals");
		RectTransform val2 = (RectTransform)(object)((obj is RectTransform) ? obj : null);
		if ((Object)(object)val2 != (Object)null)
		{
			((Component)val2).gameObject.SetActive(!collapsed);
		}
		LayoutElement val3 = (((Object)(object)card.Layout != (Object)null) ? card.Layout : ((Component)val).GetComponent<LayoutElement>());
		if ((Object)(object)val3 != (Object)null)
		{
			float num = 78f;
			Transform val4 = ((Transform)val).Find("SelectedRow");
			if ((Object)(object)val4 != (Object)null)
			{
				RectTransform val5 = (RectTransform)(object)((val4 is RectTransform) ? val4 : null);
				if ((Object)(object)val5 != (Object)null)
				{
					num += val5.sizeDelta.y;
				}
			}
			val3.ignoreLayout = collapsed;
			val3.preferredHeight = (collapsed ? 0f : num);
			val3.minHeight = (collapsed ? 0f : num);
		}
		Graphic component = ((Component)val).GetComponent<Graphic>();
		if ((Object)(object)component != (Object)null)
		{
			component.raycastTarget = !collapsed;
		}
		card.Row.selectable = !collapsed;
	}

	private static long BoughtPrice(GameItem item)
	{
		try
		{
			if (item == null || !item.IsTag("BOUGHT_PRICE_TAG"))
			{
				return 0L;
			}
			return item.GetTagReadonly("BOUGHT_PRICE_TAG").GetInt();
		}
		catch (Exception)
		{
			return 0L;
		}
	}

	private static float EstimateNameWidth(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return 0f;
		}
		float num = 0f;
		foreach (char c in text)
		{
			num = ((c != ' ') ? ((c < '⺀') ? (num + 11f) : (num + 22f)) : (num + 6f));
		}
		return num;
	}

	private static float MeasureName(TextMeshProUGUI tmp, string text)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)tmp == (Object)null || string.IsNullOrEmpty(text))
		{
			return 0f;
		}
		float num = 0f;
		try
		{
			num = ((TMP_Text)tmp).GetPreferredValues(text).x;
		}
		catch (Exception)
		{
		}
		if (!(num > 0f))
		{
			return EstimateNameWidth(text);
		}
		return num;
	}

	private static string FitName(TextMeshProUGUI tmp, string name, float maxW)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)tmp == (Object)null || string.IsNullOrEmpty(name) || maxW <= 0f)
		{
			return name;
		}
		try
		{
			if (((TMP_Text)tmp).GetPreferredValues(name).x <= maxW)
			{
				return name;
			}
			int num = 1;
			int num2 = name.Length - 1;
			int num3 = 0;
			while (num <= num2)
			{
				int num4 = (num + num2) / 2;
				string text = name.Substring(0, num4).TrimEnd() + "…";
				if (((TMP_Text)tmp).GetPreferredValues(text).x <= maxW)
				{
					num3 = num4;
					num = num4 + 1;
				}
				else
				{
					num2 = num4 - 1;
				}
			}
			if (num3 > 0)
			{
				return name.Substring(0, num3).TrimEnd() + "…";
			}
			return name.Substring(0, 1) + "…";
		}
		catch (Exception)
		{
			return name;
		}
	}

	private static void Show(CashierItemCard card, string name, int count, long unit, long total, bool refusedOnly, long profit = 0L, bool showProfit = false)
	{
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)card == (Object)null)
		{
			return;
		}
		float y = 10f;
		float num = 0f;
		if ((Object)(object)card.Profit != (Object)null)
		{
			((Component)card.Profit).gameObject.SetActive(showProfit);
			if (showProfit)
			{
				((Graphic)card.Profit).color = ((profit >= 0) ? TabletStyle.GREEN : TabletStyle.RED);
				((TMP_Text)card.Profit).text = ((profit >= 0) ? "+" : "-") + TabletUI.Credits(Math.Abs(profit));
				try
				{
					num = ((TMP_Text)card.Profit).GetPreferredValues(((TMP_Text)card.Profit).text).x;
				}
				catch (Exception)
				{
					num = 0f;
				}
				if (num <= 0f)
				{
					num = 90f;
				}
				num = Mathf.Min(num, 140f);
			}
		}
		float num2 = (showProfit ? Mathf.Max(80f, ContentWidth - 12f - num - 76f) : (ContentWidth - 86f));
		string text = ((count > 1) ? ("×" + count) : null);
		float num3 = 0f;
		if ((Object)(object)card.Name != (Object)null)
		{
			((TMP_Text)card.Name).text = name;
			try
			{
				num3 = ((TMP_Text)card.Name).GetPreferredValues(name).x;
			}
			catch (Exception)
			{
				num3 = 0f;
			}
			if (num3 <= 0f)
			{
				num3 = EstimateNameWidth(name);
			}
			num3 = Mathf.Min(num3, num2);
		}
		float num4 = 0f;
		if (text != null && (Object)(object)card.Name != (Object)null)
		{
			try
			{
				num4 = ((TMP_Text)card.Name).GetPreferredValues(text).x;
			}
			catch (Exception)
			{
				num4 = 0f;
			}
			if (num4 <= 0f)
			{
				num4 = (float)text.Length * 13f;
			}
			num4 = Mathf.Min(num4, 80f);
		}
		if ((Object)(object)card.Count != (Object)null)
		{
			((Component)card.Count).gameObject.SetActive(false);
		}
		float num5 = ((num4 > 0f) ? 6f : 0f);
		float num6 = ((!(num4 > 0f) || !(num3 + num5 + num4 <= num2)) ? (num2 - ((num4 > 0f) ? (num4 + num5) : 0f)) : (num3 + 1f));
		if ((Object)(object)card.Name != (Object)null)
		{
			Place(((TMP_Text)card.Name).rectTransform, 76f, y, Mathf.Max(40f, num6), 34f);
			((TMP_Text)card.Name).text = name;
		}
		if ((Object)(object)card.Unit != (Object)null)
		{
			((Component)card.Unit).gameObject.SetActive(false);
		}
		if ((Object)(object)card.Name != (Object)null && !refusedOnly)
		{
			float maxW = Mathf.Max(40f, num2 - ((num4 > 0f) ? (num4 + 6f) : 0f));
			string text2 = FitName(card.Name, name, maxW);
			string text3 = ((num4 > 0f) ? (text2 + " ×" + count) : text2);
			float num7 = MeasureName(card.Name, text3);
			((TMP_Text)card.Name).alignment = (TextAlignmentOptions)257;
			((TMP_Text)card.Name).overflowMode = (TextOverflowModes)0;
			Place(((TMP_Text)card.Name).rectTransform, 76f, 6f, Mathf.Max(40f, num7 + 4f), 52f);
			((TMP_Text)card.Name).text = text3 + "\n<size=17><color=#414554A6>" + UnitText(unit) + "</color></size>";
			if ((Object)(object)card.Count != (Object)null)
			{
				((Component)card.Count).gameObject.SetActive(false);
			}
		}
		else if ((Object)(object)card.Name != (Object)null)
		{
			((TMP_Text)card.Name).alignment = (TextAlignmentOptions)4097;
			((TMP_Text)card.Name).overflowMode = (TextOverflowModes)1;
			Place(((TMP_Text)card.Name).rectTransform, 76f, y, Mathf.Max(40f, num6), 34f);
		}
		card.ShownUnit = unit;
		card.ShownRefused = refusedOnly;
		if ((Object)(object)card.Total != (Object)null)
		{
			((TMP_Text)card.Total).text = TabletUI.Credits(total);
		}
	}
}
