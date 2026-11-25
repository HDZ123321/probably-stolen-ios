namespace ClientDemandHighlight.Extensions.DemandLine;

internal static class HighlightDelay
{
	internal static bool Blocks(bool visible, float now, float until)
	{
		if (!visible)
		{
			return now < until;
		}
		return false;
	}
}
