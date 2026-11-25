using System;
using System.Reflection;
using HarmonyLib;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(ItemContextHandler), "TryOpenSortMenu")]
internal static class ContextSortOpenPatch
{
	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.Menu, typeof(ContextSortOpenPatch));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.Menu, __exception, __originalMethod);
	}

	private static bool Prefix(ItemContextHandler __instance, ref bool __result)
	{
		try
		{
			if (!SmartArrangeMod.Lifecycle.Enabled || !StartupCompatibility.Available(CompatFeature.Menu))
			{
				return true;
			}
			UnifiedSettingsGui? gui = SettingsRuntime.Gui;
			if (gui != null && gui.BlocksPointer)
			{
				__result = false;
				return false;
			}
			if (!NativeSmartMenu.TryOpen(__instance) && EmporiumOption.SortMenuDisabled)
			{
				PixelWindow obj = MenuAccess.Window(__instance);
				if (obj != null)
				{
					obj.Hide();
				}
				__result = false;
				return false;
			}
			return true;
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("context-menu-open", error);
			return true;
		}
	}
}
