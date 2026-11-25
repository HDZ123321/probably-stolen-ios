using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch(typeof(StoreClient), "GetSprite")]
internal static class SavedAugAppearancePatch
{
	private static void Postfix(StoreClient __instance, ref string __result)
	{
		string vanillaAugAppearance = PortraitPools.GetVanillaAugAppearance(__instance, __result);
		if (vanillaAugAppearance != __result)
		{
			__instance.spriteName = vanillaAugAppearance;
			__result = vanillaAugAppearance;
		}
	}
}
