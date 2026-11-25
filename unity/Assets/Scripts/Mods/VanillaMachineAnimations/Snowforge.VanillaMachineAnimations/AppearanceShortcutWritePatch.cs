using HarmonyLib;

namespace Snowforge.VanillaMachineAnimations;

[HarmonyPatch(typeof(ModConfigWindow), "WriteWidget")]
internal static class AppearanceShortcutWritePatch
{
	private static bool Prefix(CustomUIElement __1, object __2)
	{
		return !AppearanceShortcut.TryWriteKeyButton(__1, __2);
	}
}
