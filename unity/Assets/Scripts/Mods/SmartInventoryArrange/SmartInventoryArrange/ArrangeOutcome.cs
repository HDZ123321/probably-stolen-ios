namespace SmartInventoryArrange;

internal enum ArrangeOutcome
{
	Running,
	Applied,
	Unchanged,
	NoCandidate,
	Empty,
	InventoryChanged,
	Cancelled,
	NotSortable,
	Failed
}
