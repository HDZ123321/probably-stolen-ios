using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch(typeof(StoreClientList), "CreateRareLowerLevelChemist")]
internal static class RareLowerChemistFactoryScopePatch
{
	private static void Prefix()
	{
		PortraitPools.EnterFactory(8);
	}

	private static void Finalizer()
	{
		PortraitPools.LeaveFactory();
	}
}
