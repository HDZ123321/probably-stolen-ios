using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch]
internal static class LowerChemistFactoryScopePatch
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		Type[] arguments = new Type[1] { typeof(bool) };
		yield return ModReflect.Target(typeof(StoreClientList), "CreateLowerLevelChemist", arguments);
		yield return ModReflect.Target(typeof(StoreClientListBarter), "CreateLowerLevelChemistBarter", arguments);
	}

	private static void Prefix()
	{
		PortraitPools.EnterFactory(5);
	}

	private static void Finalizer()
	{
		PortraitPools.LeaveFactory();
	}
}
