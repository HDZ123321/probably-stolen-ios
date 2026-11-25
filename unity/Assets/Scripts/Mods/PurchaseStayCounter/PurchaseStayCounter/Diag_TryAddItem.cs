using System;
using HarmonyLib;

namespace PurchaseStayCounter;

[HarmonyPatch(typeof(PlayerStore), "TryAddDirectSellingItemToTable", new Type[]
{
	typeof(GameItem),
	typeof(bool),
	typeof(bool),
	typeof(bool),
	typeof(int)
})]
internal static class Diag_TryAddItem
{
	private static void Postfix(object[] __args, bool __result)
	{
		if (PscDiag.On)
		{
			object obj;
			if (__args == null || __args.Length == 0)
			{
				obj = null;
			}
			else
			{
				object obj2 = __args[0];
				obj = ((obj2 is GameItem) ? obj2 : null);
			}
			GameItem it = (GameItem)obj;
			PscDiag.Log("③' 上柜(按件) " + PscDiag.Id(it) + " -> " + (__result ? "成功" : "失败") + "  " + PscDiag.Front());
		}
	}
}
