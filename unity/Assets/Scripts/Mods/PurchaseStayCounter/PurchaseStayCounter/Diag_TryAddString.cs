using System;
using HarmonyLib;

namespace PurchaseStayCounter;

[HarmonyPatch(typeof(PlayerStore), "TryAddDirectSellingItemToTable", new Type[]
{
	typeof(string),
	typeof(bool),
	typeof(bool),
	typeof(bool),
	typeof(int)
})]
internal static class Diag_TryAddString
{
	private static void Postfix(object[] __args, bool __result)
	{
		if (PscDiag.On)
		{
			string text = ((__args != null && __args.Length != 0) ? (__args[0] as string) : "?");
			PscDiag.Log("③ 上柜(按 id) " + text + " -> " + (__result ? "成功" : "被跳过") + "  " + PscDiag.Front());
		}
	}
}
