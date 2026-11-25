using System;
using System.Collections.Generic;

namespace ClientDemandHighlight.Extensions.DemandLine;

internal static class DemandRules
{
	private readonly struct ClientKind
	{
		internal readonly bool Buying;

		internal readonly bool Selling;

		internal readonly bool Inspector;

		internal readonly bool Barter;

		internal readonly bool BuysEverything;

		internal ClientKind(bool buying, bool selling, bool inspector, bool barter, bool buysEverything)
		{
			Buying = buying;
			Selling = selling;
			Inspector = inspector;
			Barter = barter;
			BuysEverything = buysEverything;
		}
	}

	private enum Gate
	{
		Locked,
		SearchBlocked,
		MachineInUse
	}

	private enum IgnoreScope
	{
		None,
		SelfOnly,
		Whole
	}

	private const int MaxDepth = 8;

	private static readonly HashSet<string> ContentsIgnoredIds = new HashSet<string>(StringComparer.Ordinal)
	{
		"toolbox", "desequencer", "security_alarm", "mirage_projector", "bottle_printer", "livestock_feed_dispenser", "aug_scanner", "recharger", "turbo_booster_adv", "turbo_booster_hypertech",
		"water_tablet_container", "water_test_container", "water_pitcher", "blender", "heating_plate", "evaporator", "plant_dna_manipulator", "vacuum_robot", "wine_bottle"
	};

	private static readonly HashSet<string> SelfJudgedIgnoredIds = new HashSet<string>(StringComparer.Ordinal) { "water_tablet_container", "water_test_container", "water_pitcher" };

	private const string WineBottleId = "wine_bottle";

	private static HashSet<string> _userIgnored = new HashSet<string>(StringComparer.Ordinal);

	private const string EnergyCellType = "ENERGY_CELL";

	private const string ModuleType = "MODULE";

	private const string NodeType = "NODE";

	private const string PrinterChipTag = "PRINTER_CHIP_TAG";

	private const string DesequencerChipTag = "DESEQUENCER_TARGET_ID_TAG";

	private const string MachineType = "MACHINE";

	internal static StoreClient? CurrentClient()
	{
		try
		{
			PlayerStore instance = PlayerStore.Instance;
			if (instance == null)
			{
				return null;
			}
			StoreClientInstance currentClientInstance = instance.currentClientInstance;
			if (currentClientInstance == null)
			{
				return null;
			}
			return currentClientInstance.GetClientBlueprint();
		}
		catch (Exception ex)
		{
			Core.Problem("取当前客户失败：", ex);
			return null;
		}
	}

	internal static OutlineStyle Classify(StoreClient? client, GameItem item)
	{
		if (client == null && !Config.AlwaysHighlightIllegal)
		{
			return OutlineStyle.None;
		}
		if (item == null)
		{
			return OutlineStyle.None;
		}
		if (InsideLockedContainer(item) || IsBehindLock(item))
		{
			return OutlineStyle.None;
		}
		bool immovable = IsImmovable(item);
		if (client == null)
		{
			return ClassifyIllegal(item, inspection: false, immovable);
		}
		ClientKind clientKind = KindOf(client);
		if (clientKind.Inspector)
		{
			if (!InsideSearchBlockedContainer(item))
			{
				return ClassifyIllegal(item, inspection: true, immovable);
			}
			return OutlineStyle.None;
		}
		if (clientKind.Selling && IsClientGoods(item))
		{
			if (!Config.HighlightClientGoods)
			{
				return OutlineStyle.None;
			}
			return ClassifyIllegal(item, inspection: false, immovable);
		}
		if (!clientKind.Buying)
		{
			return OutlineStyle.None;
		}
		if (clientKind.BuysEverything)
		{
			return OutlineStyle.None;
		}
		return ClassifyBuyer(client, item, immovable, clientKind.Barter);
	}

	private static ClientKind KindOf(StoreClient client)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Invalid comparison between Unknown and I4
		//IL_000c: Invalid comparison between Unknown and I4
		try
		{
			ClientIntent clientIntent = client.clientIntent;
			bool inspector = (int)clientIntent == 4;
			bool flag = (int)clientIntent == 6;
			bool flag2 = client.IsClientBuying() || flag;
			bool selling = client.IsClientSelling() || flag;
			return new ClientKind(flag2, selling, inspector, flag, !flag && flag2 && Config.IgnoreMerchantDemand && BuysEverything(client));
		}
		catch (Exception ex)
		{
			Core.Problem("读客户意图失败：", ex);
			return new ClientKind(buying: true, selling: false, inspector: false, barter: false, buysEverything: false);
		}
	}

	private static bool BuysEverything(StoreClient client)
	{
		try
		{
			List<string> clientBuyingTagList = client.clientBuyingTagList;
			if (clientBuyingTagList == null)
			{
				return false;
			}
			return clientBuyingTagList.Contains("ALL_TYPE") || clientBuyingTagList.Contains("ALL_TYPE_EXCEPT_CONTRABAND");
		}
		catch (Exception ex)
		{
			Core.Problem("读客户求购标签失败：", ex);
			return false;
		}
	}

	private static bool BarterWants(StoreClient client, GameItem item)
	{
		try
		{
			List<BarterCondition> list = client.barterOffer?.conditions;
			if (list == null || list.Count == 0)
			{
				return client.IsClientBuyingThisItem(item);
			}
			for (int i = 0; i < list.Count; i++)
			{
				BarterCondition val = list[i];
				if (val != null && val.IsItemValid(item))
				{
					return true;
				}
			}
		}
		catch (Exception ex)
		{
			Core.Problem("判定以物易物需求失败：", ex);
		}
		return false;
	}

	private static bool IsClientGoods(GameItem item)
	{
		try
		{
			return !GeneralHelper.IsItemOwned(item);
		}
		catch (Exception ex)
		{
			Core.Problem("读物品归属失败：", ex);
			return true;
		}
	}

	private static bool IsLocked(GameItem item)
	{
		try
		{
			if (item.IsTag("LOCKED_CONTAINER_TAG") && Locked(item))
			{
				return true;
			}
			if (item.IsGameItemType("SUPPLY_CRATE") && Locked(item))
			{
				return true;
			}
			return item.contentWindow?.isLocked ?? false;
		}
		catch (Exception ex)
		{
			Core.Problem("读锁标记失败：", ex);
			return false;
		}
	}

	private static bool Locked(GameItem item)
	{
		TagState tagReadonly = item.GetTagReadonly("LOCK_STATUS");
		if (tagReadonly != null)
		{
			return tagReadonly.GetBool();
		}
		return false;
	}

	private static bool IsBehindLock(GameItem item)
	{
		try
		{
			return item.IsTag("ITEM_BEHIND_LOCK_TAG");
		}
		catch (Exception ex)
		{
			Core.Problem("读锁标记失败：", ex);
			return false;
		}
	}

	private static bool IsImmovable(GameItem item)
	{
		try
		{
			if (item.IsTag("DEBRIS_PILE_TAG"))
			{
				return true;
			}
			Func<GameItem, GameInventory, bool> mayInventoryRemoveItemFunc = ((GameItemFunc)item).mayInventoryRemoveItemFunc;
			return mayInventoryRemoveItemFunc != null && !mayInventoryRemoveItemFunc(item, item.parentInventory);
		}
		catch (Exception ex)
		{
			Core.Problem("读不可移动标记失败：", ex);
			return false;
		}
	}

	private static bool IsPinned(GameItem item)
	{
		try
		{
			return ItemPinHelper.IsPinned(item);
		}
		catch (Exception ex)
		{
			Core.Problem("读固定标记失败：", ex);
			return false;
		}
	}

	private static bool IsSearchBlockedContainer(GameItem item)
	{
		try
		{
			return ContrabandHelper.IsBlockSearchContainer(item);
		}
		catch (Exception ex)
		{
			Core.Problem("读避检容器标记失败：", ex);
			return false;
		}
	}

	private static bool Inside(GameItem item, Gate gate)
	{
		GameItem val = item;
		for (int i = 0; i < 8; i++)
		{
			try
			{
				GameInventory parentInventory = val.parentInventory;
				if (parentInventory == null)
				{
					return false;
				}
				GameItem parentItem = parentInventory.GetParentItem();
				if (parentItem == null)
				{
					return false;
				}
				switch (gate)
				{
				case Gate.Locked:
					if (IsLocked(parentItem))
					{
						return true;
					}
					break;
				case Gate.SearchBlocked:
					if (IsSearchBlockedContainer(parentItem))
					{
						return true;
					}
					break;
				case Gate.MachineInUse:
				{
					string text = IdOf(parentItem);
					if (Config.IgnoreMachineContents && text != null && ContentsIgnoredIds.Contains(text))
					{
						return true;
					}
					if (UserIgnored(text))
					{
						return true;
					}
					if (Config.IgnoreMachineContents && MachineAreas.KindOf(text, parentItem, parentInventory) == AreaKind.Drop)
					{
						return true;
					}
					break;
				}
				}
				val = parentItem;
			}
			catch (Exception ex)
			{
				Core.Problem("上溯容器失败：", ex);
				return false;
			}
		}
		return false;
	}

	private static bool InsideLockedContainer(GameItem item)
	{
		return Inside(item, Gate.Locked);
	}

	private static string? IdOf(GameItem item)
	{
		try
		{
			return item.identifier;
		}
		catch (Exception ex)
		{
			Core.Problem("读物品 id 失败：", ex);
			return null;
		}
	}

	private static IgnoreScope ScopeOf(string? id, GameItem item)
	{
		if (id == null)
		{
			return IgnoreScope.None;
		}
		if (ContentsIgnoredIds.Contains(id))
		{
			if (id == "wine_bottle")
			{
				if (!IsFinishedWine(item))
				{
					return IgnoreScope.Whole;
				}
				return IgnoreScope.None;
			}
			if (!SelfJudgedIgnoredIds.Contains(id))
			{
				return IgnoreScope.Whole;
			}
			return IgnoreScope.None;
		}
		if (!MachineAreas.IsPartialIgnored(id))
		{
			return IgnoreScope.None;
		}
		return IgnoreScope.SelfOnly;
	}

	private static bool IsFinishedWine(GameItem item)
	{
		try
		{
			return WineHelper.IsFinishedWine(item);
		}
		catch (Exception ex)
		{
			Core.Problem("读酒瓶状态失败：", ex);
			return false;
		}
	}

	private static bool UserIgnored(string? id)
	{
		if (id != null && _userIgnored.Count != 0)
		{
			return _userIgnored.Contains(id);
		}
		return false;
	}

	internal static void SetUserIgnored(HashSet<string>? ids)
	{
		_userIgnored = ids ?? new HashSet<string>(StringComparer.Ordinal);
	}

	private static bool IsIgnoredType(GameItem item, string type)
	{
		try
		{
			return item.IsTag(type);
		}
		catch (Exception ex)
		{
			Core.Problem("判定物品类型失败：", ex);
			return false;
		}
	}

	private static bool IsChip(GameItem item)
	{
		try
		{
			if (item.IsTag("PRINTER_CHIP_TAG"))
			{
				return true;
			}
			return item.IsTag("DESEQUENCER_TARGET_ID_TAG") && !item.IsGameItemType("MACHINE");
		}
		catch (Exception ex)
		{
			Core.Problem("判定物品类型失败：", ex);
			return false;
		}
	}

	private static bool InsideIgnoredContents(GameItem item)
	{
		return Inside(item, Gate.MachineInUse);
	}

	private static bool InsideSearchBlockedContainer(GameItem item)
	{
		return Inside(item, Gate.SearchBlocked);
	}

	private static OutlineStyle ClassifyBuyer(StoreClient client, GameItem item, bool immovable, bool barter)
	{
		string text = IdOf(item);
		if ((Config.IgnoreMachineContents || _userIgnored.Count != 0) && InsideIgnoredContents(item))
		{
			return OutlineStyle.None;
		}
		if (Config.IgnoreMachineContents && ScopeOf(text, item) == IgnoreScope.Whole)
		{
			return OutlineStyle.None;
		}
		OutlineStyle outlineStyle = ((!immovable) ? ClassifySelf(client, item, text, barter) : OutlineStyle.None);
		if (outlineStyle != OutlineStyle.None)
		{
			return outlineStyle;
		}
		if (IsLocked(item))
		{
			return OutlineStyle.None;
		}
		if ((Config.IgnoreMachineContents && text != null && ContentsIgnoredIds.Contains(text)) || UserIgnored(text))
		{
			return OutlineStyle.None;
		}
		return ClassifyContents(client, item, barter);
	}

	private static OutlineStyle ClassifyIllegal(GameItem item, bool inspection, bool immovable)
	{
		OutlineStyle outlineStyle = ((!immovable) ? ClassifyByIllegality(item) : OutlineStyle.None);
		if (outlineStyle != OutlineStyle.None)
		{
			return outlineStyle;
		}
		if (IsLocked(item))
		{
			return OutlineStyle.None;
		}
		if (inspection && IsSearchBlockedContainer(item))
		{
			return OutlineStyle.None;
		}
		return ClassifyIllegalContents(item, inspection);
	}

	private static bool HasContent(GameItem item)
	{
		try
		{
			return item.contentWindow != null || item.examineWindow != null;
		}
		catch (Exception ex)
		{
			Core.Problem("读内容窗口失败：", ex);
			return true;
		}
	}

	private static List<GameItem> ScanTargets(GameItem item)
	{
		if (Config.IgnoreMachineContents)
		{
			List<GameInventory> list = MachineAreas.KeptAreas(item);
			if (list != null)
			{
				List<GameItem> list2 = new List<GameItem>(16);
				for (int i = 0; i < list.Count; i++)
				{
					try
					{
						List<GameItem> list3 = GraphUtils.FindAllChildrenType<GameItem>((GraphNodeStorage)(object)list[i], (Func<GameItem, bool>)null, (Func<GameItem, bool>)null);
						if (list3 != null && list3.Count > 0)
						{
							list2.AddRange(list3);
						}
					}
					catch (Exception ex)
					{
						Core.Problem("遍历保留区失败：", ex);
					}
				}
				return list2;
			}
		}
		return item.FindAllChildItems();
	}

	private static OutlineStyle ClassifyContents(StoreClient client, GameItem item, bool barter)
	{
		if (!HasContent(item))
		{
			return OutlineStyle.None;
		}
		try
		{
			List<GameItem> list = ScanTargets(item);
			if (list == null)
			{
				return OutlineStyle.None;
			}
			for (int i = 0; i < list.Count; i++)
			{
				GameItem val = list[i];
				if (val != null)
				{
					OutlineStyle outlineStyle = ClassifySelf(client, val, IdOf(val), barter);
					if (outlineStyle != OutlineStyle.None && !IsBehindLock(val) && !InsideLockedContainer(val) && (!Config.IgnoreMachineContents || !InsideIgnoredContents(val)))
					{
						return outlineStyle;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Core.Problem("遍历容器内容失败：", ex);
		}
		return OutlineStyle.None;
	}

	private static OutlineStyle ClassifyIllegalContents(GameItem item, bool inspection)
	{
		if (!HasContent(item))
		{
			return OutlineStyle.None;
		}
		try
		{
			List<GameItem> list = item.FindAllChildItems();
			if (list == null)
			{
				return OutlineStyle.None;
			}
			for (int i = 0; i < list.Count; i++)
			{
				GameItem val = list[i];
				if (val != null && !IsBehindLock(val) && !InsideLockedContainer(val) && (!inspection || !InsideSearchBlockedContainer(val)))
				{
					OutlineStyle outlineStyle = ClassifyByIllegality(val);
					if (outlineStyle != OutlineStyle.None)
					{
						return outlineStyle;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Core.Problem("遍历容器内容失败：", ex);
		}
		return OutlineStyle.None;
	}

	private static OutlineStyle ClassifySelf(StoreClient client, GameItem item, string? id, bool barter)
	{
		if (UserIgnored(id))
		{
			return OutlineStyle.None;
		}
		if (Config.IgnorePinnedItems && IsPinned(item))
		{
			return OutlineStyle.None;
		}
		if (Config.IgnoreMachineContents && ScopeOf(id, item) != IgnoreScope.None)
		{
			return OutlineStyle.None;
		}
		if (Config.IgnoreEnergyCells && IsIgnoredType(item, "ENERGY_CELL"))
		{
			return OutlineStyle.None;
		}
		if (Config.IgnoreModulesNodes && (IsIgnoredType(item, "MODULE") || IsIgnoredType(item, "NODE")))
		{
			return OutlineStyle.None;
		}
		if (Config.IgnoreChips && IsChip(item))
		{
			return OutlineStyle.None;
		}
		bool flag;
		try
		{
			flag = (barter ? BarterWants(client, item) : client.IsClientBuyingThisItem(item));
		}
		catch (Exception ex)
		{
			Core.Problem("判定单件物品失败：", ex);
			return OutlineStyle.None;
		}
		if (!flag)
		{
			return OutlineStyle.None;
		}
		OutlineStyle outlineStyle = ClassifyByIllegality(item);
		if (outlineStyle == OutlineStyle.None)
		{
			return OutlineStyle.Normal;
		}
		return outlineStyle;
	}

	private static OutlineStyle ClassifyByIllegality(GameItem item)
	{
		try
		{
			if (ContrabandHelper.IsContraband(item))
			{
				return OutlineStyle.Contraband;
			}
			if (StolenHelper.IsStolenItem(item))
			{
				return OutlineStyle.Stolen;
			}
		}
		catch (Exception ex)
		{
			Core.Problem("判定赃物 / 违禁品失败：", ex);
		}
		return OutlineStyle.None;
	}
}
