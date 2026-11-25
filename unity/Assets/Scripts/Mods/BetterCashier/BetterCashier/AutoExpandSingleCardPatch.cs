using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "Rebuild")]
[HarmonyPriority(400)]
internal static class AutoExpandSingleCardPatch
{
	private static GameItem lastSingle;

	private static void Prefix(ref GameItem ___selectedItem, ref GameItem ___autoSelectedItem)
	{
		try
		{
			if (!ModSettings.ExpandDetail)
			{
				lastSingle = null;
				___selectedItem = null;
				___autoSelectedItem = null;
				return;
			}
			GameItem val = CashierItemList.SingleCardTarget();
			if (val == null)
			{
				lastSingle = null;
			}
			else if (___selectedItem != null)
			{
				lastSingle = val;
			}
			else if (lastSingle != val)
			{
				lastSingle = val;
				___selectedItem = val;
				___autoSelectedItem = val;
				ModLogger.Msg("单卡自动展开: " + val.GetDisplayName(false));
			}
		}
		catch (Exception ex)
		{
			ModLogger.Error("单卡自动展开失败: " + ex);
		}
	}
}
