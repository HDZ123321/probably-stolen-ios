namespace SmartInventoryArrange;

internal sealed record SmartInsertItem(GameItem Item, GameGridInventory Source, int Amount, int ObservedCount, string QueuedGeometry, string Id, OpenInventories.Target SourceWindow)
{
	internal int QueuedUniqueId { get; init; } = Item.uniqueId;

	internal string QueuedIdentifier { get; init; } = Item.identifier;
}
