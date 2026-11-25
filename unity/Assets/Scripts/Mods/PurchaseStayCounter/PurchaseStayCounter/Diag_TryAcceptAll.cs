using System;
using HarmonyLib;

namespace PurchaseStayCounter;

[HarmonyPatch(typeof(GraphUtils), "TryAcceptAll", new Type[]
{
	typeof(GraphNodeStorage),
	typeof(GameItem),
	typeof(int)
})]
internal static class Diag_TryAcceptAll
{
	private static void Prefix(object[] __args)
	{
		if (!PscDiag.On)
		{
			return;
		}
		object obj;
		if (__args == null || __args.Length <= 1)
		{
			obj = null;
		}
		else
		{
			object obj2 = __args[1];
			obj = ((obj2 is GameItem) ? obj2 : null);
		}
		GameItem it = (GameItem)obj;
		bool flag;
		try
		{
			flag = PscState.InWindow;
		}
		catch
		{
			flag = false;
		}
		if (flag)
		{
			object obj4;
			if (__args == null || __args.Length == 0)
			{
				obj4 = null;
			}
			else
			{
				object obj5 = __args[0];
				obj4 = ((obj5 is GraphNodeStorage) ? obj5 : null);
			}
			GraphNodeStorage val = (GraphNodeStorage)obj4;
			string text;
			try
			{
				text = ((val == null) ? "<null>" : ((object)val).GetType().Name);
			}
			catch
			{
				text = "?";
			}
			PscDiag.Log("⑤ 窗口内收纳 " + PscDiag.Id(it) + " -> " + text);
		}
	}
}
