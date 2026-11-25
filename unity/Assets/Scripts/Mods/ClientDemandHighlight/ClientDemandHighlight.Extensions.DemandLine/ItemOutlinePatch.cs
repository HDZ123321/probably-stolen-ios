namespace ClientDemandHighlight.Extensions.DemandLine;

internal static class ItemOutlinePatch
{
	internal static void Postfix(GameItemElement __instance)
	{
		BorderPainter.Evaluate(__instance);
	}
}
