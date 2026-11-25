using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch(typeof(StoreClientListTier), "CreateHospitalAdmin")]
internal static class UpperHospitalFactoryScopePatch
{
	private static void Prefix()
	{
		PortraitPools.EnterFactory(4);
	}

	private static void Finalizer()
	{
		PortraitPools.LeaveFactory();
	}
}
