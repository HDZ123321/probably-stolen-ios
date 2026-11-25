using System;
using System.Reflection;
using HarmonyLib;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(ItemContextHandler), "TriggerButton")]
internal static class ContextTriggerPatch
{
	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.Menu, typeof(ContextTriggerPatch));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.Menu, __exception, __originalMethod);
	}

	private static bool Prefix(ItemContextHandler __instance, RichTextElement button)
	{
		try
		{
			if (!SmartArrangeMod.Lifecycle.Enabled || !StartupCompatibility.Available(CompatFeature.Menu) || !NativeSmartMenu.IsCurrent(__instance))
			{
				return true;
			}
			bool flag = button == NativeSmartMenu.PreserveButton;
			if (!flag && button != NativeSmartMenu.Button)
			{
				return true;
			}
			UnifiedSettingsGui? gui = SettingsRuntime.Gui;
			if (gui != null && gui.BlocksPointer)
			{
				return false;
			}
			GameGridInventory val = MenuAccess.Inventory(__instance);
			if (val == null)
			{
				return true;
			}
			PixelWindow obj = MenuAccess.Window(__instance);
			if (obj != null)
			{
				obj.Hide();
			}
			SmartArrangeMod.Run(val, flag);
			return false;
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("context-menu-dispatch", error);
			return true;
		}
	}
}
