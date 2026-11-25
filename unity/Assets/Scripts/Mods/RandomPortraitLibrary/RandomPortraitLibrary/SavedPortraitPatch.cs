using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch(typeof(SpriteDict), "GetSprite")]
internal static class SavedPortraitPatch
{
	private static void Prefix(ref string __0)
	{
		__0 = PortraitPools.ResolveSavedPortrait(__0);
	}
}
