using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static TabletUI;

namespace BetterCashier;

internal static class ClientInfoTweak
{
	private const int MaxInferredTags = 6;

	private static string lastLog;

	private static string lastTitle;

	public static StoreClient CurrentClient()
	{
		try
		{
			if (PlayerStore.Instance == null || PlayerStore.Instance.currentClientInstance == null)
			{
				return null;
			}
			return PlayerStore.Instance.currentClientInstance.GetClientBlueprint();
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static bool? LastPlacedIsOwned()
	{
		NegociationUIManager instance = NegociationUIManager.Instance;
		if ((Object)(object)instance == (Object)null || (Object)(object)EmporiumEntry.Instance == (Object)null)
		{
			return null;
		}
		GameItem currentNegociatedItem = instance.currentNegociatedItem;
		if (currentNegociatedItem == null)
		{
			return null;
		}
		if ((object)currentNegociatedItem.parentInventory != EmporiumEntry.Instance.backInvinvElement)
		{
			return null;
		}
		try
		{
			return GeneralHelper.IsItemOwned(currentNegociatedItem);
		}
		catch (Exception)
		{
			return null;
		}
	}

	public static string FixSectionTitle(StoreClient client, string original)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Invalid comparison between Unknown and I4
		if (client == null || (int)client.clientIntent != 3)
		{
			return original;
		}
		if ((Object)(object)EmporiumEntry.Instance == (Object)null)
		{
			return original;
		}
		bool? flag = LastPlacedIsOwned();
		if (!flag.HasValue)
		{
			return original;
		}
		string localizedUI = LocHelper.GetLocalizedUI(flag.Value ? "ui_nego_title_buying" : "ui_nego_title_selling", Array.Empty<object>());
		if (string.IsNullOrEmpty(localizedUI))
		{
			return original;
		}
		if (localizedUI != lastTitle)
		{
			lastTitle = localizedUI;
			GameItem currentNegociatedItem = NegociationUIManager.Instance.currentNegociatedItem;
			string text = ((currentNegociatedItem != null) ? currentNegociatedItem.GetDisplayName(false) : "?");
			ModLogger.Msg("买卖型客人标题: " + localizedUI + "（" + client.displayName + "，最后放置=" + text + (flag.Value ? " 玩家商品" : " 客人商品") + "）");
		}
		return localizedUI;
	}

	private static bool HasTagInterests(StoreClient client)
	{
		if (!client.IsClientBuying() || client.clientBuyingTagList == null)
		{
			return false;
		}
		foreach (string clientBuyingTag in client.clientBuyingTagList)
		{
			if (TypeHelper.ALL_TYPES_LIST.Contains(clientBuyingTag))
			{
				return true;
			}
		}
		return false;
	}

	private static List<TagSpec> InferInterests(StoreClient client)
	{
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		List<TagSpec> list = new List<TagSpec>();
		if (client.willAcceptItem == null || (Object)(object)EmporiumEntry.Instance == (Object)null)
		{
			return list;
		}
		List<GameItem> list2;
		try
		{
			list2 = ((IEnumerable<GameItem>)EmporiumEntry.Instance.GetBackInvItems()).Where((Func<GameItem, bool>)GeneralHelper.IsItemOwned).ToList();
		}
		catch (Exception)
		{
			return list;
		}
		HashSet<string> hashSet = new HashSet<string>();
		foreach (GameItem item in list2)
		{
			if (item == null)
			{
				continue;
			}
			bool flag;
			try
			{
				flag = client.willAcceptItem(item);
			}
			catch (Exception)
			{
				flag = false;
			}
			if (!flag)
			{
				continue;
			}
			List<string> gameItemType;
			try
			{
				gameItemType = item.GetGameItemType();
			}
			catch (Exception)
			{
				continue;
			}
			if (gameItemType == null)
			{
				continue;
			}
			foreach (string item2 in gameItemType)
			{
				if (string.IsNullOrEmpty(item2) || item2 == "CONTRABAND" || !TypeHelper.ALL_TYPES_LIST.Contains(item2) || !hashSet.Add(item2))
				{
					continue;
				}
				string typeDisplayName = TypeHelper.GetTypeDisplayName(item2);
				if (!string.IsNullOrEmpty(typeDisplayName))
				{
					list.Add(new TagSpec(typeDisplayName, TabletStyle.TAG_INTEREST_BG, TabletStyle.TAG_INTEREST_TEXT, (Sprite)null, (Func<string>)null));
					if (list.Count >= 6)
					{
						return list;
					}
				}
			}
		}
		return list;
	}

	public static void AddInferredInterests(NegociationUIManager manager, StoreClient client, ref float result)
	{
		if (client == null || !client.IsClientBuying() || HasTagInterests(client) || (Object)(object)manager == (Object)null || (Object)(object)manager.uiObject == (Object)null)
		{
			return;
		}
		List<TagSpec> list = InferInterests(client);
		if (list.Count == 0)
		{
			return;
		}
		NegotiationTabletFrame component = manager.uiObject.GetComponent<NegotiationTabletFrame>();
		if (!((Object)(object)component == (Object)null) && !((Object)(object)((TabletFrame)component).infoHost == (Object)null))
		{
			float num = ((result > 0f) ? (result + 8f) : 0f);
			float num2 = TabletUI.InfoRow((TabletSkin)(object)component, (Transform)(object)((TabletFrame)component).infoHost, num, LocHelper.GetLocalizedUI("ui_nego_interests", Array.Empty<object>()), (IList<TagSpec>)list);
			result = num + num2;
			string text = string.Join("|", list.Select((TagSpec s) => s.text));
			if (text != lastLog)
			{
				lastLog = text;
				ModLogger.Msg("补推断兴趣标签: " + text);
			}
		}
	}
}
