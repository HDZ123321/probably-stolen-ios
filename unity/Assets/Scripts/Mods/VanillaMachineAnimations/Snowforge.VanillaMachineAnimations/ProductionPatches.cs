using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Snowforge.VanillaMachineAnimations;

internal static class ProductionPatches
{
	internal static void Install(Harmony harmony)
	{
		Install(harmony, AccessTools.Method("MachineBlender+<>c__DisplayClass0_0:<Blender>b__2", (Type[])null, (Type[])null), "BeforeBlend", "AfterBlend", "MachineBlender");
		Install(harmony, AccessTools.Method("MachineChemFinisher+<>c__DisplayClass1_0:<ChemFinisher>b__4", (Type[])null, (Type[])null), "BeforeOutput", "AfterOutput", "MachineChemFinisher");
		Install(harmony, AccessTools.Method("MachineBottlePrinter+<>c__DisplayClass8_0:<BottlePrinter>g__TryPrint|1", new Type[2]
		{
			typeof(string),
			typeof(int)
		}, (Type[])null), "BeforeOutput", "AfterOutput", "MachineBottlePrinter");
	}

	private static void Install(Harmony harmony, MethodInfo target, string prefix, string postfix, string machine)
	{
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Expected O, but got Unknown
		//IL_006f: Expected O, but got Unknown
		try
		{
			if (target == null || target.ReturnType != typeof(void))
			{
				Debug.LogWarning((object)("[sfi.vanillamachineanimations] No compatible production observer for " + machine + "."));
			}
			else
			{
				harmony.Patch((MethodBase)target, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ProductionPatches), prefix, (Type[])null, (Type[])null)), new HarmonyMethod(AccessTools.DeclaredMethod(typeof(ProductionPatches), postfix, (Type[])null, (Type[])null)), (HarmonyMethod)null, (HarmonyMethod)null);
			}
		}
		catch (Exception arg)
		{
			Debug.LogWarning((object)string.Format("[{0}] Could not observe {1}: {2}", "sfi.vanillamachineanimations", machine, arg));
		}
	}

	private static void BeforeBlend(GameItem ___machine, GameGridInventory ___inputGrid, out long __state)
	{
		__state = Capture(___machine, ___inputGrid);
	}

	private static void AfterBlend(GameItem ___machine, GameGridInventory ___inputGrid, long __state)
	{
		if (__state >= 0 && MachineActivity.CountUnits((___inputGrid != null) ? ((GameInventory)___inputGrid).childItems : null) < __state)
		{
			MachinePlayback.RecordCycle(___machine);
		}
	}

	private static void BeforeOutput(GameItem ___machine, GameGridInventory ___outputGrid, out long __state)
	{
		__state = Capture(___machine, ___outputGrid);
	}

	private static void AfterOutput(GameItem ___machine, GameGridInventory ___outputGrid, long __state)
	{
		if (__state >= 0 && MachineActivity.CountUnits((___outputGrid != null) ? ((GameInventory)___outputGrid).childItems : null) > __state)
		{
			MachinePlayback.RecordCycle(___machine);
		}
	}

	private static long Capture(GameItem machine, GameGridInventory grid)
	{
		if (!AutomaticPlayback.ObserveGameActivity || grid == null || !MachineCatalog.TryGet(machine, out var _))
		{
			return -1L;
		}
		return MachineActivity.CountUnits(((GameInventory)grid).childItems);
	}
}
