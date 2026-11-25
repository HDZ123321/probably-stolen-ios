using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch(typeof(StoreClientListTier), "CreateLowerInventor")]
internal static class LowerInventorFactoryScopePatch
{
	private static void Prefix()
	{
		PortraitPools.EnterFactory(9);
	}

	private static void Finalizer()
	{
		PortraitPools.LeaveFactory();
	}
}
