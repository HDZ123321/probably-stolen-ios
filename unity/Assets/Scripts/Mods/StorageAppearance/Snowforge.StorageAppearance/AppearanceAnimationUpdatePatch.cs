using HarmonyLib;

namespace Snowforge.StorageAppearance;

[HarmonyPatch(typeof(InputActionManager), "Update")]
internal static class AppearanceAnimationUpdatePatch
{
	private static void Postfix()
	{
		MachineAnimations.Update();
	}
}
