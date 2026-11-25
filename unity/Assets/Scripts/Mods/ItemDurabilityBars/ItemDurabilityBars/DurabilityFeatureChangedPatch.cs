using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace ItemDurabilityBars;

[HarmonyPatch]
internal static class DurabilityFeatureChangedPatch
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return AccessTools.DeclaredMethod(typeof(ItemFeature), "DiscoverFeature", (Type[])null, (Type[])null);
		yield return AccessTools.DeclaredMethod(typeof(ItemFeature), "SetFeatureDiscovered", (Type[])null, (Type[])null);
		yield return AccessTools.DeclaredMethod(typeof(ItemFeature), "SetExposed", (Type[])null, (Type[])null);
		yield return AccessTools.DeclaredMethod(typeof(ItemFeature), "SetPublicHidden", (Type[])null, (Type[])null);
	}

	private static void Postfix(ItemFeature __instance)
	{
		OverlayManager.RefreshFeature(__instance);
	}
}
