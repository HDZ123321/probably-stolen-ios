using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch(typeof(StoreClientListMinor), "CreateLowerLevelElder")]
internal static class LowerElderPortraitPatch
{
	private static void Postfix(StoreClient __result)
	{
		if (__result != null)
		{
			__result.spriteName = PortraitPools.PickLowerElder(__result.spriteName);
		}
	}
}
