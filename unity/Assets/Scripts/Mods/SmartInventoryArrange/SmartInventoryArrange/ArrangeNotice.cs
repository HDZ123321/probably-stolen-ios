namespace SmartInventoryArrange;

internal sealed class ArrangeNotice
{
	internal long Id;

	internal long DisplayOrder;

	internal double Started;

	internal int BatchIndex;

	internal int BatchTotal;

	internal bool CanContinue;

	internal bool Silent;

	internal ArrangeOutcome Outcome;
}
