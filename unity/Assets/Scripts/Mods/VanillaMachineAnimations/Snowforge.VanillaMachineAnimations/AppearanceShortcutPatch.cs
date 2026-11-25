using HarmonyLib;

namespace Snowforge.VanillaMachineAnimations;

[HarmonyPatch(typeof(InputActionManager), "Update")]
internal static class AppearanceShortcutPatch
{
	private static void Postfix()
	{
		MachinePlayback.Update();
		AppearanceShortcut.OpenHovered();
	}
}
