using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(GameItem), "TryFindOneValidInventorySlot", new Type[] { typeof(GameItem) })]
internal static class PageRouteNativeSlot
{
	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.ContentRouting, typeof(PageRouteNativeSlot));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.ContentRouting, __exception, __originalMethod);
	}

	private static bool Prefix(GameItem __instance, GameItem __0, ref SlotMarker? __result)
	{
		try
		{
			PageRouteGesture active = PageRouteGesture.Active;
			if (active == null || active.Frame != Time.frameCount || !Application.isFocused || !SmartArrangeMod.Lifecycle.IsCurrent(active.Request.Lifecycle) || !SmartInsertController.RequestCurrent(active.Request.Epoch) || !SettingsRuntime.RouteByContents || !SmartInsertController.CanQueueRoute || __instance != active.Request.ClosedScope?.Owner || !active.Request.Items.Any((SmartInsertItem i) => i.Item == __0))
			{
				return true;
			}
			active.Intercepted.Add(__0);
			__result = null;
			return false;
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("storage-routing-native-slot", error);
			return true;
		}
	}
}
