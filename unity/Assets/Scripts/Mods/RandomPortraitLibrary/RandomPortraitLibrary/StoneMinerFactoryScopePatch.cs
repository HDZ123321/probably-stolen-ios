using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch]
internal static class StoneMinerFactoryScopePatch
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return ModReflect.Target(typeof(StoreClientList), "CreateMiner", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListMinor), "CreateMinerMinor", new Type[0]);
	}

	private static void Prefix()
	{
		PortraitPools.EnterFactory(3);
	}

	private static void Finalizer()
	{
		PortraitPools.LeaveFactory();
	}
}
