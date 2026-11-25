using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch(typeof(StoreClientListEvent), "CreateIceMiner")]
internal static class IceMinerFactoryScopePatch
{
	private static void Prefix()
	{
		PortraitPools.EnterFactory(6);
	}

	private static void Finalizer()
	{
		PortraitPools.LeaveFactory();
	}
}
