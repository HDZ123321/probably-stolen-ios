using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch(typeof(StoreClientListSpec), "CreateRetiredChemist")]
internal static class RetiredChemistPortraitPatch
{
	private static void Postfix(StoreClient __result)
	{
		PortraitPools.ApplyRetired(__result, "retired_chemist");
	}
}
