using HarmonyLib;

namespace PurchaseStayCounter;

[HarmonyPatch(typeof(PlayerStore), "BuyItem")]
internal static class Diag_BuyItem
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
			PscDiag.Log("① 买入 " + PscDiag.Id(it) + "  " + PscDiag.Front());
		}
	}

	private static void Finalizer(object[] __args)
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
			GameItem val = (GameItem)obj;
			string text;
			try
			{
				text = ((val != null && val.parentInventory != null) ? "有" : "无");
			}
			catch
			{
				text = "err";
			}
			PscDiag.Log("④ 买入结束 " + PscDiag.Id(val) + " 挂载=" + text + "  " + PscDiag.Front());
		}
	}
}
