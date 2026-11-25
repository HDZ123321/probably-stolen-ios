using System;
using System.Collections.Generic;
using UnityEngine;

namespace BetterCashier;

internal static class BargainPreview
{
	private static BargainPreviewKind kind;

	private static int percent;

	private static Dictionary<GameItem, long> cache;

	private static bool pinned;

	internal static BargainPreviewKind Kind => kind;

	internal static int Percent => percent;

	internal static bool Active
	{
		get
		{
			if (kind != BargainPreviewKind.None)
			{
				return percent > 0;
			}
			return false;
		}
	}

	internal static bool Pinned => pinned;

	internal static void Begin(BargainPreviewKind value, int magnitude)
	{
		magnitude = Mathf.Abs(magnitude);
		if (pinned || kind != value || percent != magnitude)
		{
			kind = value;
			percent = magnitude;
			cache = null;
		}
	}

	internal static void End(BargainPreviewKind value, int magnitude)
	{
		if (!pinned && kind == value && percent == Mathf.Abs(magnitude))
		{
			Clear();
		}
	}

	internal static void Pin(BargainPreviewKind value, int magnitude)
	{
		magnitude = Mathf.Abs(magnitude);
		bool num = kind != value || percent != magnitude;
		kind = value;
		percent = magnitude;
		pinned = true;
		if (num)
		{
			cache = null;
		}
		BargainPreviewTicker.RequestRefresh();
	}

	internal static void Unpin()
	{
		if (pinned)
		{
			Clear();
			BargainPreviewTicker.RequestRefresh();
		}
	}

	internal static void Clear()
	{
		kind = BargainPreviewKind.None;
		percent = 0;
		cache = null;
		pinned = false;
	}

	internal static void Prepare(List<GameItem> items)
	{
		cache = null;
		if (!Active || items == null)
		{
			return;
		}
		cache = new Dictionary<GameItem, long>(items.Count);
		for (int i = 0; i < items.Count; i++)
		{
			GameItem val = items[i];
			if (val != null && !cache.ContainsKey(val))
			{
				cache[val] = Compute(val);
			}
		}
	}

	internal static long ValueOf(GameItem item)
	{
		if (item == null)
		{
			return 0L;
		}
		if (!Active)
		{
			return item.GetNegociatedValue();
		}
		if (cache != null && cache.TryGetValue(item, out var value))
		{
			return value;
		}
		return Compute(item);
	}

	private static long Compute(GameItem item)
	{
		long negociatedValue = item.GetNegociatedValue();
		string text = FeatureId(kind);
		if (string.IsNullOrEmpty(text) || item.FindItemFeatureByID(text) != null)
		{
			return negociatedValue;
		}
		ItemFeature val = CreateFeature(kind, percent);
		if (val == null)
		{
			return negociatedValue;
		}
		item.AddItemFeature(val);
		try
		{
			return item.GetNegociatedValue();
		}
		catch (Exception)
		{
			return negociatedValue;
		}
		finally
		{
			item.RemoveItemFeature(val);
		}
	}

	private static string FeatureId(BargainPreviewKind value)
	{
		return value switch
		{
			BargainPreviewKind.SellDiscount => "bargainDiscount", 
			BargainPreviewKind.SellMarkup => "bargainMarkup", 
			BargainPreviewKind.BuyMarkup => "bargainBuyingMarkup", 
			BargainPreviewKind.BuyDiscount => "bargainBuyingDiscount", 
			_ => null, 
		};
	}

	private static ItemFeature CreateFeature(BargainPreviewKind value, int magnitude)
	{
		return (ItemFeature)(value switch
		{
			BargainPreviewKind.SellDiscount => ItemFeatureList.BargainDiscount(magnitude), 
			BargainPreviewKind.SellMarkup => ItemFeatureList.BargainMarkup(magnitude), 
			BargainPreviewKind.BuyMarkup => ItemFeatureList.BargainBuyingMarkup(magnitude), 
			BargainPreviewKind.BuyDiscount => ItemFeatureList.BargainBuyingDiscount(magnitude), 
			_ => null, 
		});
	}

	internal static int PreviewBudget(int budget)
	{
		if (!Active || budget <= 0)
		{
			return budget;
		}
		switch (kind)
		{
		case BargainPreviewKind.SellDiscount:
			return budget + RNG.MultiplyAndRound(budget, (double)((float)percent / 100f * 2f), false);
		case BargainPreviewKind.SellMarkup:
		{
			int num = MarkupBudgetCutPercent(percent);
			return Mathf.Max(0, budget - RNG.MultiplyAndRound(budget, (double)((float)num / 100f), false));
		}
		default:
			return budget;
		}
	}

	internal static int MarkupBudgetCutPercent(int offer)
	{
		int[] array = new int[4] { 10, 25, 50, 75 };
		int[] array2 = new int[4] { 10, 15, 20, 25 };
		int result = array2[0];
		for (int i = 0; i < array.Length && i < array2.Length; i++)
		{
			if (offer >= array[i])
			{
				result = array2[i];
			}
		}
		return result;
	}
}
