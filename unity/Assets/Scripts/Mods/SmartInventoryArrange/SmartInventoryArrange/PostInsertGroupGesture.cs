using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(ItemMultiSelectHandler), "EndGroupDrag")]
internal static class PostInsertGroupGesture
{
	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.AfterInsert, typeof(PostInsertGroupGesture));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.AfterInsert, __exception, __originalMethod);
	}

	private static void Prefix(IEnumerable ___selectedItems, bool __runOriginal, out PostInsertArrange.Gesture? __state)
	{
		__state = null;
		try
		{
			if (__runOriginal)
			{
				__state = PostInsertArrange.BeginGroup(___selectedItems);
			}
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("post-insert-group", error);
		}
	}

	private static void Finalizer(PostInsertArrange.Gesture? __state, Exception? __exception)
	{
		PostInsertGestureFinish.Run(__state, __exception);
	}
}
