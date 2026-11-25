using System;
using System.Reflection;
using HarmonyLib;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(SlotMarker), "TryAcceptOnce")]
internal static class PostInsertNativeAccept
{
	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.AfterInsert, typeof(PostInsertNativeAccept));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.AfterInsert, __exception, __originalMethod);
	}

	private static void Prefix(SlotMarker __instance, out PostInsertArrange.Acceptance? __state)
	{
		__state = null;
		try
		{
			__state = PostInsertArrange.BeforeAccept(__instance);
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("post-insert-observe", error);
		}
	}

	private static void Postfix(SlotMarker __instance, int __result, PostInsertArrange.Acceptance? __state)
	{
		try
		{
			PostInsertArrange.AfterAccept(__instance, __result, __state);
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("post-insert-accepted", error);
		}
	}
}
