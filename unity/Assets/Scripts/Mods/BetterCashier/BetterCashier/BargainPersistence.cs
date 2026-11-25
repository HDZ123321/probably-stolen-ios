using System;
using System.Collections.Generic;
using UnityEngine;

namespace BetterCashier;

internal static class BargainPersistence
{
	private const string IdDiscount = "bargainDiscount";

	private const string IdMarkup = "bargainMarkup";

	private const string IdBuyingMarkup = "bargainBuyingMarkup";

	private const string IdBuyingDiscount = "bargainBuyingDiscount";

	private static string lastLog;

	internal static void EnsureApplied()
	{
		try
		{
			BargainUIManager instance = BargainUIManager.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return;
			}
			bool discountOffered = instance.DiscountOffered;
			bool markupOffered = instance.MarkupOffered;
			bool buyingMarkupOffered = instance.BuyingMarkupOffered;
			bool buyingDiscountOffered = instance.BuyingDiscountOffered;
			if (!discountOffered && !markupOffered && !buyingMarkupOffered && !buyingDiscountOffered)
			{
				return;
			}
			EmporiumEntry instance2 = EmporiumEntry.Instance;
			if ((Object)(object)instance2 == (Object)null)
			{
				return;
			}
			List<GameItem> backInvItems = instance2.GetBackInvItems();
			if (backInvItems != null && backInvItems.Count != 0)
			{
				if (discountOffered)
				{
					Propagate(backInvItems, "bargainDiscount", true, instance.DiscountPercent, (Func<int, ItemFeature>)ItemFeatureList.BargainDiscount, false);
				}
				if (markupOffered)
				{
					Propagate(backInvItems, "bargainMarkup", true, instance.MarkupPercent, (Func<int, ItemFeature>)ItemFeatureList.BargainMarkup, true);
				}
				if (buyingMarkupOffered)
				{
					Propagate(backInvItems, "bargainBuyingMarkup", false, instance.BuyingMarkupPercent, (Func<int, ItemFeature>)ItemFeatureList.BargainBuyingMarkup, true);
				}
				if (buyingDiscountOffered)
				{
					Propagate(backInvItems, "bargainBuyingDiscount", false, instance.BuyingDiscountPercent, (Func<int, ItemFeature>)ItemFeatureList.BargainBuyingDiscount, true);
				}
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("议价特性补齐失败: " + ex);
		}
	}

	private static void Propagate(List<GameItem> items, string featureId, bool owned, int percent, Func<int, ItemFeature> factory, bool requireExisting)
	{
		if (percent <= 0)
		{
			return;
		}
		bool flag = !requireExisting;
		for (int i = 0; i < items.Count; i++)
		{
			GameItem val = items[i];
			if (val != null && val.FindItemFeatureByID(featureId) != null)
			{
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			return;
		}
		for (int j = 0; j < items.Count; j++)
		{
			GameItem val2 = items[j];
			if (val2 == null)
			{
				continue;
			}
			bool flag2;
			try
			{
				flag2 = GeneralHelper.IsItemOwned(val2);
			}
			catch (Exception)
			{
				continue;
			}
			if (flag2 == owned && val2.FindItemFeatureByID(featureId) == null)
			{
				val2.AddItemFeature(factory(percent));
				string text = "议价补齐: " + featureId + " " + percent + "% → " + val2.GetDisplayName(false);
				if (text != lastLog)
				{
					lastLog = text;
					ModLogger.Msg(text);
				}
			}
		}
	}
}
