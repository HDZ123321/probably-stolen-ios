using System;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildBuying")]
internal static class DonationTotalPatch
{
	private static void Postfix(NegociationUIManager __instance, NegotiationTabletFrame ___frame)
	{
		try
		{
			if (!CashierItemList.IsDonationClient() || (Object)(object)___frame == (Object)null || (Object)(object)((TabletFrame)___frame).footer == (Object)null)
			{
				return;
			}
			long num = DonationSum();
			string localizedUI = LocHelper.GetLocalizedUI("ui_nego_total", Array.Empty<object>());
			bool flag = false;
			for (int i = 0; i < ((Transform)((TabletFrame)___frame).footer).childCount; i++)
			{
				Transform child = ((Transform)((TabletFrame)___frame).footer).GetChild(i);
				if ((Object)(object)child == (Object)null || ((Object)child).name != "FooterRow")
				{
					continue;
				}
				Transform val = child.Find("Label");
				Transform val2 = child.Find("Value");
				if (!((Object)(object)val == (Object)null) && !((Object)(object)val2 == (Object)null))
				{
					TextMeshProUGUI component = ((Component)val).GetComponent<TextMeshProUGUI>();
					TextMeshProUGUI component2 = ((Component)val2).GetComponent<TextMeshProUGUI>();
					if (!((Object)(object)component == (Object)null) && !((Object)(object)component2 == (Object)null) && !string.IsNullOrEmpty(localizedUI) && ((TMP_Text)component).text.Contains(localizedUI))
					{
						((TMP_Text)component2).text = TabletUI.Credits(num);
						flag = true;
					}
				}
			}
			if (flag)
			{
				ModLogger.Msg("捐赠总计: 已给=" + num);
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("捐赠总计修正失败: " + ex);
		}
	}

	private static long DonationSum()
	{
		long num = 0L;
		try
		{
			EmporiumEntry instance = EmporiumEntry.Instance;
			PlayerStore instance2 = PlayerStore.Instance;
			if ((Object)(object)instance == (Object)null || instance2 == null || instance2.currentClientInstance == null)
			{
				return 0L;
			}
			StoreClient clientBlueprint = instance2.currentClientInstance.GetClientBlueprint();
			if (clientBlueprint == null)
			{
				return 0L;
			}
			foreach (GameItem backInvItem in instance.GetBackInvItems())
			{
				if (backInvItem != null && GeneralHelper.IsItemOwned(backInvItem) && clientBlueprint.IsClientBuyingThisItem(backInvItem))
				{
					num += backInvItem.GetDonationCreditValue();
				}
			}
			return num;
		}
		catch (Exception)
		{
			return num;
		}
	}
}
