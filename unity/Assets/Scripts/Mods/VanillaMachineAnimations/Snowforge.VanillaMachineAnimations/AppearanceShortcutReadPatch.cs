using HarmonyLib;

namespace Snowforge.VanillaMachineAnimations;

[HarmonyPatch(typeof(ModConfigWindow), "ReadWidget")]
internal static class AppearanceShortcutReadPatch
{
	private static bool Prefix(CustomUIElement __1, ref object __result)
	{
		if (!AppearanceShortcut.TryReadKeyButton(__1, out var value))
		{
			return true;
		}
		__result = value;
		return false;
	}
}
