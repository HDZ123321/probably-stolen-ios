using HarmonyLib;

namespace Snowforge.VanillaMachineAnimations;

[HarmonyPatch(typeof(CustomUIManager), "Update")]
internal static class AppearanceShortcutCapturePatch
{
	private static void Postfix()
	{
		AppearanceShortcut.PollCapture();
	}
}
