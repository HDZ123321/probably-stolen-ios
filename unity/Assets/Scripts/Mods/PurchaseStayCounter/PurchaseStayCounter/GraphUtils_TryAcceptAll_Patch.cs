using System;
using HarmonyLib;

namespace PurchaseStayCounter;

[HarmonyPatch(typeof(GraphUtils), "TryAcceptAll", new Type[]
{
	typeof(GraphNodeStorage),
	typeof(GameItem),
	typeof(int)
})]
internal static class GraphUtils_TryAcceptAll_Patch
{
	private static bool Prefix(object[] __args, ref int __result)
	{
		object item;
		if (__args == null || __args.Length <= 1)
		{
			item = null;
		}
		else
		{
			object obj = __args[1];
			item = ((obj is GameItem) ? obj : null);
		}
		if (!PscState.ShouldSkip((GameItem)item))
		{
			return true;
		}
		__result = 0;
		return false;
	}
}
