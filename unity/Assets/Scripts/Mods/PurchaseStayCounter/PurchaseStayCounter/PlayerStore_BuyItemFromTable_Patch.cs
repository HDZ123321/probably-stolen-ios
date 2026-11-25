using HarmonyLib;

namespace PurchaseStayCounter;

[HarmonyPatch(typeof(PlayerStore), "BuyItemFromTable")]
internal static class PlayerStore_BuyItemFromTable_Patch
{
	private static void Prefix(object[] __args)
	{
		PscState.Enter(PlayerStore_BuyItem_Patch.FirstItem(__args));
	}

	private static void Finalizer()
	{
		PscState.Exit();
	}
}
