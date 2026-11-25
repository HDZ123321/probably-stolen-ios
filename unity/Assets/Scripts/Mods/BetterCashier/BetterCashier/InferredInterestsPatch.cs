using System;
using HarmonyLib;

namespace BetterCashier;

[HarmonyPatch(typeof(NegociationUIManager), "BuildInfoBlock")]
internal static class InferredInterestsPatch
{
	private static void Postfix(NegociationUIManager __instance, StoreClient storeClient, ref float __result)
	{
		try
		{
			ClientInfoTweak.AddInferredInterests(__instance, storeClient, ref __result);
		}
		catch (Exception ex)
		{
			ModLogger.Error("补兴趣标签失败: " + ex);
		}
	}
}
