using System;
using System.Reflection;
using HarmonyLib;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(InventorySortHelper), "Sort")]
internal static class NativeArrangeUndoCapture
{
	private sealed record CaptureState(UndoInventory.Entry[] Before, long Epoch);

	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.Undo, typeof(NativeArrangeUndoCapture));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.Undo, __exception, __originalMethod);
	}

	private static bool Prefix(GameGridInventory inventory, ref bool __result, out CaptureState? __state)
	{
		__state = null;
		if (!SmartArrangeMod.Lifecycle.Enabled || !StartupCompatibility.Available(CompatFeature.Undo))
		{
			return true;
		}
		if (ArrangeUndo.BlocksNewSort || SmartArrangeMod.Busy)
		{
			__result = false;
			return false;
		}
		PostInsertArrange.PrioritizePlayer(inventory);
		ArrangeUndo.NativeSorting = true;
		long epoch = ArrangeUndo.Epoch;
		try
		{
			__state = new CaptureState(UndoInventory.Capture(inventory), epoch);
		}
		catch (Exception exception)
		{
			ArrangeUndo.NativeSorting = false;
			SortErrorRecord.External("native-undo-capture", exception);
			__result = false;
			return false;
		}
		return true;
	}

	private static void Postfix(GameGridInventory inventory, bool __result, CaptureState? __state)
	{
		if (!__result || __state == null)
		{
			return;
		}
		try
		{
			if (!SmartArrangeMod.Lifecycle.Enabled || __state.Epoch != ArrangeUndo.Epoch)
			{
				ArrangeUndo.Discard(inventory);
			}
			else
			{
				ArrangeUndo.Remember(UndoInventory.Finish(inventory, __state.Before));
			}
		}
		catch (Exception exception)
		{
			ArrangeUndo.Discard(inventory);
			SortErrorRecord.External("native-undo-record", exception);
		}
	}

	private static Exception? Finalizer(GameGridInventory inventory, CaptureState? __state, Exception? __exception)
	{
		if (__state != null)
		{
			ArrangeUndo.NativeSorting = false;
		}
		return __exception;
	}
}
