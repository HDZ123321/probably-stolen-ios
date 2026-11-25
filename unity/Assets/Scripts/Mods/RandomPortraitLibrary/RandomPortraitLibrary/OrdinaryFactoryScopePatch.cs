using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch]
internal static class OrdinaryFactoryScopePatch
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		return PoolPlan.OrdinaryFactories();
	}

	private static void Prefix()
	{
		PortraitPools.EnterFactory(1);
	}

	private static void Finalizer()
	{
		PortraitPools.LeaveFactory();
	}
}
