using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(GameItem), "GetSplitItem")]
internal static class SmartInsertSplitCreated
{
	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.MakeRoom, typeof(SmartInsertSplitCreated));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.MakeRoom, __exception, __originalMethod);
	}

	internal static GameItem CreateSplit(string identifier, bool isOwned)
	{
		GameItem val = DirectoryMaster.Item(identifier, isOwned);
		try
		{
			SmartInsertTransaction.Move active = SmartInsertSplitJournal.Active;
			if (StartupCompatibility.Available(CompatFeature.MakeRoom) && active != null && active.SplitAmount > 0)
			{
				active.SplitInstance = val;
			}
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("split-journal-created", error);
		}
		return val;
	}

	[HarmonyPriority(0)]
	internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		MethodInfo factory = AccessTools.Method(typeof(DirectoryMaster), "Item", new Type[2]
		{
			typeof(string),
			typeof(bool)
		}, (Type[])null);
		MethodInfo operand = AccessTools.Method(typeof(SmartInsertSplitCreated), "CreateSplit", (Type[])null, (Type[])null);
		List<CodeInstruction> list = instructions.Select((Func<CodeInstruction, CodeInstruction>)((CodeInstruction i) => new CodeInstruction(i))).ToList();
		CodeInstruction[] array = list.Where((CodeInstruction i) => CodeInstructionExtensions.Calls(i, factory)).ToArray();
		if (array.Length != 1)
		{
			StartupCompatibility.Disable(CompatFeature.MakeRoom, $"Native split factory call changed; expected exactly one, found {array.Length}. No split observation installed; room-making disabled.", AccessTools.Method(typeof(GameItem), "GetSplitItem", (Type[])null, (Type[])null));
			return list;
		}
		if (!StartupCompatibility.Available(CompatFeature.MakeRoom))
		{
			return list;
		}
		array[0].operand = operand;
		return list;
	}
}
