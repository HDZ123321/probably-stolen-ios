using HarmonyLib;

namespace Snowforge.VanillaMachineAnimations;

[HarmonyPatch(typeof(MachineHeatingPlate), "HandleHeating")]
internal static class HeatingPatch
{
	private static void Postfix(GameSlotInventory __0, int __1, GameItem __2)
	{
		bool flag = AutomaticPlayback.ObserveGameActivity;
		if (flag)
		{
			bool flag2 = (uint)(__1 - 1) <= 1u;
			flag = flag2;
		}
		if (flag)
		{
			GameItem val = ((__0 != null) ? __0.childItem : null);
			if (val != null && !WaterHelper.IsEmpty(val))
			{
				MachinePlayback.RecordHeating(__2, __0);
			}
		}
	}
}
