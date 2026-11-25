using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(ItemContextHandler), "OnEventPress")]
internal static class DisabledSortRightClickPatch
{
	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.DisabledMenu, typeof(DisabledSortRightClickPatch));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.DisabledMenu, __exception, __originalMethod);
	}

	internal static bool BlockRightClickSortMenu()
	{
		if (!SmartArrangeMod.Lifecycle.Enabled || !StartupCompatibility.Available(CompatFeature.DisabledMenu))
		{
			return EmporiumOption.SortMenuDisabled;
		}
		return false;
	}

	[HarmonyPriority(0)]
	internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		MethodInfo option = AccessTools.PropertyGetter(typeof(EmporiumOption), "SortMenuDisabled") ?? throw new MissingMethodException("EmporiumOption.SortMenuDisabled");
		MethodInfo operand = AccessTools.Method(typeof(DisabledSortRightClickPatch), "BlockRightClickSortMenu", (Type[])null, (Type[])null);
		List<CodeInstruction> list = instructions.Select((Func<CodeInstruction, CodeInstruction>)((CodeInstruction i) => new CodeInstruction(i))).ToList();
		CodeInstruction[] array = list.Where((CodeInstruction i) => CodeInstructionExtensions.Calls(i, option)).ToArray();
		if (array.Length != 1)
		{
			StartupCompatibility.Disable(CompatFeature.DisabledMenu, $"Native right-click option gate changed: expected one exact call, found {array.Length}. Native menu preference unchanged.", AccessTools.Method(typeof(ItemContextHandler), "OnEventPress", (Type[])null, (Type[])null));
			return list;
		}
		if (!StartupCompatibility.Available(CompatFeature.DisabledMenu))
		{
			return list;
		}
		array[0].operand = operand;
		return list;
	}
}
