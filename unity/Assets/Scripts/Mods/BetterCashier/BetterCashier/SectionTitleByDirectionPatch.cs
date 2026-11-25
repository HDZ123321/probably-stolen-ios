using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "SectionTitle")]
internal static class SectionTitleByDirectionPatch
{
	private static void Postfix(StoreClient storeClient, ref string __result)
	{
		try
		{
			__result = ClientInfoTweak.FixSectionTitle(storeClient, __result);
		}
		catch (Exception ex)
		{
			ModLogger.Error("修正买卖标题失败: " + ex);
		}
	}
}
