using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SmartInventoryArrange;

[HarmonyPatch]
internal static class PostInsertQuickGesture
{
	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.AfterInsert, typeof(PostInsertQuickGesture));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.AfterInsert, __exception, __originalMethod);
	}

	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return AccessTools.Method(typeof(ItemQuickTransferHandler), "OnEventRelease", new Type[1] { typeof(ISet<KeyCode>) }, (Type[])null);
		yield return AccessTools.Method(typeof(ItemQuickTransferAltHandler), "OnEventRelease", new Type[1] { typeof(ISet<KeyCode>) }, (Type[])null);
		yield return AccessTools.Method(typeof(ItemQuickTransferAltHandler1), "OnEventRelease", new Type[1] { typeof(ISet<KeyCode>) }, (Type[])null);
	}

	private static void Prefix(GameItem? ___currentItem, bool ___isQuickTransfer, bool __runOriginal, out PostInsertArrange.Gesture? __state)
	{
		__state = null;
		try
		{
			if (__runOriginal && ___isQuickTransfer && ___currentItem != null && SmartArrangeMod.Lifecycle.Enabled)
			{
				__state = PostInsertArrange.Begin(___currentItem);
			}
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("post-insert-quick", error);
		}
	}

	private static void Finalizer(PostInsertArrange.Gesture? __state, Exception? __exception)
	{
		PostInsertGestureFinish.Run(__state, __exception);
	}
}
