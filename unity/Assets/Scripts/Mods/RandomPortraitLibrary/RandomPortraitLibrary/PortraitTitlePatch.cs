using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace RandomPortraitLibrary;

[HarmonyPatch]
internal static class PortraitTitlePatch
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return ModReflect.Target(typeof(ModUIManager), "CreateRow", new Type[2]
		{
			typeof(LoadedMod),
			typeof(Transform)
		});
		yield return ModReflect.Target(typeof(ModUIManager), "ShowMod", new Type[1] { typeof(LoadedMod) });
		yield return ModReflect.Target(typeof(ModConfigWindow), "Open", new Type[1] { typeof(LoadedMod) });
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		FieldInfo name = AccessTools.Field(typeof(ModManifest), "Name");
		MethodInfo title = AccessTools.Method(typeof(PortraitText), "ModTitle", (Type[])null, (Type[])null);
		foreach (CodeInstruction instruction in instructions)
		{
			if (CodeInstructionExtensions.LoadsField(instruction, name, false))
			{
				instruction.opcode = OpCodes.Call;
				instruction.operand = title;
			}
			yield return instruction;
		}
	}
}
