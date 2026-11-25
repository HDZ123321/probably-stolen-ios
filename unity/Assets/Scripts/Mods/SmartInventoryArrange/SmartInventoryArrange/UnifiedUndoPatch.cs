using System;
using System.Reflection;
using HarmonyLib;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(InventorySortHelper), "Undo")]
internal static class UnifiedUndoPatch
{
	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.Undo, typeof(UnifiedUndoPatch));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.Undo, __exception, __originalMethod);
	}

	private static bool Prefix(GameGridInventory inventory, ref bool __result)
	{
		if (!SmartArrangeMod.Lifecycle.Enabled || !StartupCompatibility.Available(CompatFeature.Undo))
		{
			return true;
		}
		if (ArrangeUndo.BlocksNewSort || SmartArrangeMod.Busy)
		{
			__result = false;
			return false;
		}
		if (inventory == null || !ArrangeUndo.Route(inventory, out var available))
		{
			return true;
		}
		__result = available && ArrangeUndo.Start(inventory);
		return false;
	}
}
