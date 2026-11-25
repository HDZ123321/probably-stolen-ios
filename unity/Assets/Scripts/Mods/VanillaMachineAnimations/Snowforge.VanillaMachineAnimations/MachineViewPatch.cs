using HarmonyLib;

namespace Snowforge.VanillaMachineAnimations;

[HarmonyPatch(typeof(GameItemElement), "ValidateSelectLocked")]
internal static class MachineViewPatch
{
	private static void Postfix(GameItemElement __instance)
	{
		MachinePlayback.Track(__instance);
	}
}
