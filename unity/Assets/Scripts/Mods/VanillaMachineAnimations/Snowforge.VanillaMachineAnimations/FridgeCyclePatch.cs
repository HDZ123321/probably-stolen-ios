using HarmonyLib;

namespace Snowforge.VanillaMachineAnimations;

[HarmonyPatch(typeof(MachineHelper), "TryDrawCyclePower")]
internal static class FridgeCyclePatch
{
	private static void Postfix(GameItem __0, bool __result)
	{
		if (AutomaticPlayback.ObserveGameActivity && __result && ((__0 != null) ? __0.identifier : null) == "fridge")
		{
			MachinePlayback.RecordCycle(__0);
		}
	}
}
