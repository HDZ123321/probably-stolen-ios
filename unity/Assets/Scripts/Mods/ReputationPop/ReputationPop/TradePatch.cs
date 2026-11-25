using System;
using HarmonyLib;

namespace ReputationPop;

[HarmonyPatch(typeof(StoreReputation), "OnItemTraded")]
public static class TradePatch
{
	private static void Prefix(string factionId, out double __state)
	{
		__state = double.NaN;
		try
		{
			StoreReputation storeReputation = StoreReputation.GetStoreReputation(factionId);
			if (storeReputation != null)
			{
				__state = storeReputation.GetReputationExact();
			}
		}
		catch (Exception)
		{
		}
	}

	private static void Postfix(string factionId, double __state)
	{
		try
		{
			if (!double.IsNaN(__state))
			{
				StoreReputation storeReputation = StoreReputation.GetStoreReputation(factionId);
				if (storeReputation != null)
				{
					Pop.Record(factionId, storeReputation.GetReputationExact() - __state);
				}
			}
		}
		catch (Exception ex)
		{
			if (ModEntry.Log != null)
			{
				ModEntry.Log.Error((object)("trade patch failed: " + ex));
			}
		}
	}
}
