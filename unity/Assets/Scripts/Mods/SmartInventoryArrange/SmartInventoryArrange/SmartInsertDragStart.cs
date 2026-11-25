using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace SmartInventoryArrange;

[HarmonyPatch]
internal static class SmartInsertDragStart
{
	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.DragLifetime, typeof(SmartInsertDragStart));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.DragLifetime, __exception, __originalMethod);
	}

	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return AccessTools.Method(typeof(ItemMouseDragHandler), "StartDrag", (Type[])null, (Type[])null);
		yield return AccessTools.Method(typeof(ItemMultiSelectHandler), "StartGroupDrag", (Type[])null, (Type[])null);
	}

	private static void Prefix(MethodBase __originalMethod, bool __runOriginal)
	{
		try
		{
			if (__runOriginal && SmartArrangeMod.Lifecycle.Enabled)
			{
				DropGestureLifetime.Clear();
				SmartInsertFeedback.ClearFacilityFailure();
				FixedPlacementController.Cancel();
				if (SettingsRuntime.RouteByContents)
				{
					PostInsertArrange.SuspendForRouting();
				}
				if (SettingsRuntime.AutoInsert && !SmartInsertController.HasRoutingWork)
				{
					SmartInsertController.Cancel("new-drag");
				}
			}
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault(__originalMethod.Name, error);
		}
	}
}
