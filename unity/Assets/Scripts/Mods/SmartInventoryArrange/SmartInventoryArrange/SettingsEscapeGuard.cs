using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(WindowsHandler), "Cancel")]
internal static class SettingsEscapeGuard
{
	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.SettingsInput, typeof(SettingsEscapeGuard));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.SettingsInput, __exception, __originalMethod);
	}

	private static bool Prefix(ref bool __result)
	{
		try
		{
			if (Application.isFocused)
			{
				UnifiedSettingsGui? gui = SettingsRuntime.Gui;
				if (gui != null && gui.BlocksCancel)
				{
					__result = true;
					return false;
				}
			}
			return true;
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("settings-escape", error);
			return true;
		}
	}
}
