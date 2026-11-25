using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch]
internal static class UpperProfessionFactoryScopePatch
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return ModReflect.Target(typeof(StoreClientListTier), "CreateUpperPrivateChef", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientList), "CreateShadyPharmacist", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListTierWeapon), "CreatePrivateSecurityContractor", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListGun), "CreateULGunSeller", new Type[0]);
		yield return ModReflect.Target(typeof(StoreClientListMorning), "CreateULHitman", new Type[0]);
	}

	private static void Prefix()
	{
		PortraitPools.EnterFactory(2);
	}

	private static void Finalizer()
	{
		PortraitPools.LeaveFactory();
	}
}
