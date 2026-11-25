using System;
using System.Reflection;
using HarmonyLib;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(ItemMouseDragHandler), "EndDrag")]
internal static class PostInsertSingleGesture
{
	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.AfterInsert, typeof(PostInsertSingleGesture));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.AfterInsert, __exception, __originalMethod);
	}

	private static void Prefix(GameItem? ___currentItem, bool __runOriginal, out PostInsertArrange.Gesture? __state)
	{
		__state = null;
		try
		{
			if (__runOriginal)
			{
				__state = PostInsertArrange.Begin(___currentItem);
			}
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("post-insert-single", error);
		}
	}

	private static void Finalizer(PostInsertArrange.Gesture? __state, Exception? __exception)
	{
		PostInsertGestureFinish.Run(__state, __exception);
	}
}
