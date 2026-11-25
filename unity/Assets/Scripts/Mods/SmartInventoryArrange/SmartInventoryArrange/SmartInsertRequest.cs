using System.Linq;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

internal sealed record SmartInsertRequest(OpenInventories.Target Target, SmartInsertItem[] Items, long Epoch, long Lifecycle, bool DefaultOrientation, bool KeepContainers, InsertUndo Undo, SmartInsertFeedback.Attempt? Feedback = null)
{
	internal Cell? DropAnchor { get; init; }

	internal InsertWork Work { get; init; } = new InsertWork(0);

	internal ClosedInsertScope? ClosedScope { get; init; }

	internal PageRouteGesture? ContentRoute { get; init; }

	internal FacilityDropNotice? FacilityNotice { get; init; }

	internal InsertBudgetTable.Rule SelectBudget(int usable, int pages)
	{
		InsertBudgetTable.Rule result = InsertBudgetTable.Get(usable, pages);
		Work.ExtendTo(result.EquivalentMs);
		return result;
	}

	internal bool AcceptsNativePage(GameGridInventory? inventory)
	{
		return ClosedScope?.NativeOrder.Any((ClosedInsertScope.Page x) => x.Grid == inventory) ?? (Target.Inventory == inventory);
	}
}
