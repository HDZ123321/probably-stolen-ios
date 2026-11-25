using System;
using System.Reflection;
using HarmonyLib;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(ItemContextHandler), "OnEventInit")]
internal static class ContextInitPatch
{
	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.Menu, typeof(ContextInitPatch));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.Menu, __exception, __originalMethod);
	}

	private static void Postfix(ItemContextHandler __instance, bool __result)
	{
		try
		{
			if (__result)
			{
				NativeSmartMenu.TryOpen(__instance);
			}
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("context-menu-init", error);
		}
	}
}
