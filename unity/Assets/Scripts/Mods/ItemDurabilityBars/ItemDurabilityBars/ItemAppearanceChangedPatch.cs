using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ItemDurabilityBars;

[HarmonyPatch]
internal static class ItemAppearanceChangedPatch
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return AccessTools.DeclaredMethod(typeof(GameItemElement), "GridFlipX", (Type[])null, (Type[])null);
		yield return AccessTools.DeclaredMethod(typeof(GameItemElement), "GridFlipY", (Type[])null, (Type[])null);
		yield return AccessTools.DeclaredMethod(typeof(GameItemElement), "GridRotCCW", (Type[])null, (Type[])null);
		yield return AccessTools.DeclaredMethod(typeof(GameItemElement), "GridRotCW", (Type[])null, (Type[])null);
		yield return AccessTools.DeclaredMethod(typeof(GameItemElement), "GridRot180", (Type[])null, (Type[])null);
		yield return AccessTools.DeclaredMethod(typeof(GameItemElement), "ValidatePartialSprite", (Type[])null, (Type[])null);
		yield return AccessTools.DeclaredMethod(typeof(GameItemElement), "ApplyAnimationFrame", (Type[])null, (Type[])null);
		yield return AccessTools.DeclaredMethod(typeof(GameItemElement), "ToggleBackground", (Type[])null, (Type[])null);
		yield return AccessTools.DeclaredMethod(typeof(GameItemElement), "ToggleFakeBackground", new Type[2]
		{
			typeof(bool),
			typeof(Vector4)
		}, (Type[])null);
	}

	private static void Postfix(GameItemElement __instance)
	{
		OverlayManager.RefreshAppearance(__instance);
	}
}
