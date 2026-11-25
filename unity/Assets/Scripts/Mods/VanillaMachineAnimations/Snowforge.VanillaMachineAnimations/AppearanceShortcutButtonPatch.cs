using HarmonyLib;

namespace Snowforge.VanillaMachineAnimations;

[HarmonyPatch(typeof(ModConfigWindow), "BuildEntry")]
internal static class AppearanceShortcutButtonPatch
{
	private static bool Prefix(CustomUIBuilder __0, ConfigEntry __2)
	{
		return !AppearanceShortcut.TryBuildKeyButton(__0, __2);
	}
}
