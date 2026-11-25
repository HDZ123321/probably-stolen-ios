using System;
using System.Reflection;
using HarmonyLib;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(InventorySortHelper), "CanUndo")]
internal static class UnifiedCanUndoPatch
{
	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.Undo, typeof(UnifiedCanUndoPatch));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.Undo, __exception, __originalMethod);
	}

	private static bool Prefix(GameGridInventory inventory, ref bool __result)
	{
		if (inventory == null || !ArrangeUndo.Route(inventory, out var available))
		{
			return true;
		}
		__result = available;
		return false;
	}
}
