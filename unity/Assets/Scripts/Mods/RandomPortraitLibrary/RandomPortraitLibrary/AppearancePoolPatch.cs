using System.Collections.Generic;
using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch(typeof(SpriteDict), "GetPool")]
internal static class AppearancePoolPatch
{
	private static void Postfix(string __0, int __1, ref List<string> __result)
	{
		__result = PortraitPools.Expand(__0, __1, __result);
	}
}
