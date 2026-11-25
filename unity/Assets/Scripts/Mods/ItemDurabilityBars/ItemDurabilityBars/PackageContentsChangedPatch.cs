using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace ItemDurabilityBars;

[HarmonyPatch]
internal static class PackageContentsChangedPatch
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return AccessTools.DeclaredMethod(typeof(GameGridInventory), "UncheckedAccept", (Type[])null, (Type[])null);
		yield return AccessTools.DeclaredMethod(typeof(GameGridInventory), "Expel", (Type[])null, (Type[])null);
	}

	private static void Postfix(GameGridInventory __instance, bool __result)
	{
		if (__result)
		{
			OverlayManager.RefreshPackage((GameInventory?)(object)__instance);
		}
	}
}
