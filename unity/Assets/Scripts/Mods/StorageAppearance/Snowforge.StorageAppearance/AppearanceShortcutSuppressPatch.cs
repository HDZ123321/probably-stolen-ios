using HarmonyLib;

namespace Snowforge.StorageAppearance;

[HarmonyPatch(typeof(KeyBindHelper), "get_SuppressHotkeys")]
internal static class AppearanceShortcutSuppressPatch
{
	private static void Postfix(ref bool __result)
	{
		__result |= AppearanceShortcut.SuppressGameHotkeys;
	}
}
