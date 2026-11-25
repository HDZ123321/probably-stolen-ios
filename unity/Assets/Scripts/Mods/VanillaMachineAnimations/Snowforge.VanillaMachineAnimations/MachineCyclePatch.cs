using HarmonyLib;

namespace Snowforge.VanillaMachineAnimations;

[HarmonyPatch(typeof(MachineHelper), "OnMachineActioned")]
internal static class MachineCyclePatch
{
	private static void Postfix(GameItem __0)
	{
		bool flag = AutomaticPlayback.ObserveGameActivity;
		if (flag)
		{
			bool flag2;
			switch ((__0 != null) ? __0.identifier : null)
			{
			case "furnace":
			case "evaporator":
			case "moisture_farm":
			case "water_purifier":
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = flag2;
		}
		if (flag)
		{
			MachinePlayback.RecordCycle(__0);
		}
	}
}
