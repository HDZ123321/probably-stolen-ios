using System;
using System.Collections.Generic;
using UnityEngine;

namespace BetterCashier;

internal static class CrimePreview
{
	internal static long EstimateSaleCrime()
	{
		try
		{
			if (!ModSettings.Get(SettingKey.ShowCrimeValue))
			{
				return 0L;
			}
			NegociationUIManager instance = NegociationUIManager.Instance;
			PlayerStore instance2 = PlayerStore.Instance;
			if ((Object)(object)instance == (Object)null || instance2 == null || instance2.secData == null)
			{
				return 0L;
			}
			if (CashierItemList.CurrentMode != CashierListMode.Buying)
			{
				return 0L;
			}
			StoreClient val = CurrentClient();
			if (val == null || val.isNoContributeToEvidence)
			{
				return 0L;
			}
			List<GameItem> sellableItem = instance.GetSellableItem();
			if (sellableItem == null || sellableItem.Count == 0)
			{
				return 0L;
			}
			SecData secData = instance2.secData;
			long num = 0L;
			for (int i = 0; i < sellableItem.Count; i++)
			{
				GameItem val2 = sellableItem[i];
				if (val2 != null)
				{
					long num2 = (BargainPreview.Active ? BargainPreview.ValueOf(val2) : val2.GetNegociatedValue());
					if (val2.IsTag("STOLEN_TAG"))
					{
						int num3 = val2.GetTagReadonly("STOLEN_VALUE_INT").GetInt();
						int num4 = RNG.MultiplyAndRound((int)num2, (double)((float)num3 / 100f), false);
						num += secData.ApplyCrimeModifier(val, num4);
					}
					if (val2.IsTag("CONTRABAND_ITEM_TAG"))
					{
						num += secData.ApplyCrimeModifier(val, (int)num2);
					}
				}
			}
			if (num > 0)
			{
				if (StartingPerk.IsIntimidating())
				{
					num = RNG.MultiplyAndRound((int)num, 0.6700000166893005, false);
				}
				if (StartingPerk.IsBlabbermouth())
				{
					num = RNG.MultiplyAndRound((int)num, 1.3300000429153442, false);
				}
			}
			return num;
		}
		catch (Exception)
		{
			return 0L;
		}
	}

	internal static bool HasCrimeItem()
	{
		try
		{
			NegociationUIManager instance = NegociationUIManager.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return false;
			}
			List<GameItem> sellableItem = instance.GetSellableItem();
			if (sellableItem == null)
			{
				return false;
			}
			for (int i = 0; i < sellableItem.Count; i++)
			{
				GameItem val = sellableItem[i];
				if (val != null && (val.IsTag("STOLEN_TAG") || val.IsTag("CONTRABAND_ITEM_TAG")))
				{
					return true;
				}
			}
			return false;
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
}
