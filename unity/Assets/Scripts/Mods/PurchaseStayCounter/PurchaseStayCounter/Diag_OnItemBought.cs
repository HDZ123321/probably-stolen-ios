using HarmonyLib;

namespace PurchaseStayCounter;

[HarmonyPatch(typeof(PlayerStore), "OnItemBought")]
internal static class Diag_OnItemBought
{
	private static void Prefix(object[] __args)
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
			PscDiag.Log("② 成交回调 " + PscDiag.Id(it));
		}
	}
}
