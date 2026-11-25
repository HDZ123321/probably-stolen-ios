using System;
using System.Reflection;
using HarmonyLib;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(GameItem), "GetSplitItem")]
internal static class SmartInsertSplitBegin
{
	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.MakeRoom, typeof(SmartInsertSplitBegin));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.MakeRoom, __exception, __originalMethod);
	}

	private static void Prefix(GameItem __instance, int requestedAmount)
	{
		try
		{
			SmartInsertTransaction.Move active = SmartInsertSplitJournal.Active;
			if (StartupCompatibility.Available(CompatFeature.MakeRoom) && active != null && active.Request.Item == __instance && requestedAmount > 0 && requestedAmount < active.OriginalCount)
			{
				active.SplitAmount = requestedAmount;
			}
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("split-journal-input", error);
		}
	}
}
