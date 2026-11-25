using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch(typeof(StoreClientListSpec), "CreateRetiredAquafarmer")]
internal static class RetiredAquafarmerPortraitPatch
{
	private static void Postfix(StoreClient __result)
	{
		PortraitPools.ApplyRetired(__result, "retired_aquafarmer");
	}
}
