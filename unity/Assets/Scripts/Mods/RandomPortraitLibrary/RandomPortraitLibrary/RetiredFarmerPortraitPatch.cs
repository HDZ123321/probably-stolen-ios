using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch(typeof(StoreClientListSpec), "CreateRetiredFarmer")]
internal static class RetiredFarmerPortraitPatch
{
	private static void Postfix(StoreClient __result)
	{
		PortraitPools.ApplyRetired(__result, "retired_farmer");
	}
}
