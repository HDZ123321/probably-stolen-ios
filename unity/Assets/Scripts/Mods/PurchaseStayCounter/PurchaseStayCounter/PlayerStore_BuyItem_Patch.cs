using HarmonyLib;

namespace PurchaseStayCounter;

[HarmonyPatch(typeof(PlayerStore), "BuyItem")]
internal static class PlayerStore_BuyItem_Patch
{
	private static void Prefix(object[] __args)
	{
		PscState.Enter(FirstItem(__args));
	}

	private static void Finalizer()
	{
		PscState.Exit();
	}

	internal static GameItem FirstItem(object[] args)
	{
		if (args == null || args.Length == 0)
		{
			return null;
		}
		object obj = args[0];
		return (GameItem)((obj is GameItem) ? obj : null);
	}
}
