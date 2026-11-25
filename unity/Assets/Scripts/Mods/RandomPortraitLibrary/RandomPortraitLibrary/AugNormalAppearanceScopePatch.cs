using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch]
internal static class AugNormalAppearanceScopePatch
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		Type[] arguments = new Type[2]
		{
			typeof(StoreClient),
			typeof(int)
		};
		yield return ModReflect.Target(typeof(AugHelper), "SetRandomAugFaction", arguments);
		yield return ModReflect.Target(typeof(AugHelper), "MakeDisguisedAug", arguments);
	}

	private static void Prefix(out bool __state)
	{
		PortraitPools.EnterFactory(PortraitPools.AugExpansionEnabled ? 7 : 0);
		__state = true;
	}

	private static void Postfix(StoreClient __0)
	{
		if (__0 != null && __0.isAug)
		{
			__0.spriteName = PortraitPools.GetVanillaAugAppearance(__0, __0.spriteName);
		}
	}

	private static void Finalizer(bool __state)
	{
		if (__state)
		{
			PortraitPools.LeaveFactory();
		}
	}
}
