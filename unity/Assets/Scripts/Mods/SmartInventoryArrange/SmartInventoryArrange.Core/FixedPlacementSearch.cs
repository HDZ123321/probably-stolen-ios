using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace SmartInventoryArrange.Core;

internal sealed class FixedPlacementSearch
{
	private readonly LayoutProblem _withoutAnchor;

	private readonly IReadOnlyList<Placement> _originals;

	internal LayoutProblem Problem { get; }

	internal Placement Anchor { get; }

	private FixedPlacementSearch(LayoutProblem before, LayoutProblem after, IReadOnlyList<Placement> originals, Placement anchor)
	{
		_withoutAnchor = before;
		Problem = after;
		_originals = originals;
		Anchor = anchor;
	}

	internal static FixedPlacementSearch? Create(LayoutProblem source, IReadOnlyList<Placement> originals, Placement exact)
	{
		Placement placement = source.Fixed.SingleOrDefault((Placement p) => p.StableId == exact.StableId);
		if (placement == null || placement.Mask.Area != exact.Mask.Area || !Native34Solver.ValidateLayout(source, originals))
		{
			return null;
		}
		Placement[] array = source.Fixed.Where((Placement p) => p.StableId != exact.StableId).ToArray();
		Placement[] fixedItems = array.Append(exact).ToArray();
		if (!Native34Solver.ValidateLayout(With(fixedItems, Array.Empty<LayoutItem>()), Array.Empty<Placement>()))
		{
			return null;
		}
		return new FixedPlacementSearch(With(array, source.Items), With(fixedItems, source.Items), originals, exact);
		LayoutProblem With(IReadOnlyList<Placement> readOnlyList, IReadOnlyList<LayoutItem> items)
		{
			return new LayoutProblem
			{
				Width = source.Width,
				Height = source.Height,
				Usable = source.Usable,
				Fixed = readOnlyList,
				Items = items,
				CategoryOrder = source.CategoryOrder
			};
		}
	}

	internal static FixedPlacementSearch? Incoming(LayoutProblem source, IReadOnlyList<Placement> originals, Placement exact)
	{
		if (!Native34Solver.ValidateLayout(source, originals))
		{
			return null;
		}
		LayoutProblem layoutProblem = new LayoutProblem
		{
			Width = source.Width,
			Height = source.Height,
			Usable = source.Usable,
			Fixed = source.Fixed.Append(exact).ToArray(),
			Items = source.Items,
			CategoryOrder = source.CategoryOrder
		};
		if (!Native34Solver.ValidateLayout(new LayoutProblem
		{
			Width = layoutProblem.Width,
			Height = layoutProblem.Height,
			Usable = layoutProblem.Usable,
			Fixed = layoutProblem.Fixed
		}, Array.Empty<Placement>()))
		{
			return null;
		}
		return new FixedPlacementSearch(source, layoutProblem, originals, exact);
	}

	internal FixedPlacementPlan? Solve(bool vanillaOrientation, CancellationToken token, Func<LayoutResult, LayoutResult>? order = null)
	{
		token.ThrowIfCancellationRequested();
		if (Native34Solver.ValidateLayout(Problem, _originals))
		{
			return new FixedPlacementPlan(_originals, 0, KeepResidentPoses: true);
		}
		LayoutItem layoutItem = new LayoutItem
		{
			StableId = Anchor.StableId,
			PrimaryCategory = Anchor.Category,
			Orientations = new Orientation[1]
			{
				new Orientation(Anchor.GameOrientation, Anchor.Mask, Anchor.Rotated)
			}
		};
		LocalInsertPlanner localInsertPlanner = new LocalInsertPlanner(_withoutAnchor, _originals, new LayoutItem[1] { layoutItem }, new Cell(Anchor.X, Anchor.Y), () => token.IsCancellationRequested, exactDrop: true);
		Placement[] array = localInsertPlanner.Find(Array.Empty<Placement>(), 1);
		if (array != null && array.Length == _originals.Count + 1 && array[^1] == Anchor && localInsertPlanner.Moves > 0)
		{
			Placement[] array2 = array.Take(_originals.Count).ToArray();
			if (Native34Solver.ValidateLayout(Problem, array2))
			{
				return new FixedPlacementPlan(array2, localInsertPlanner.Moves);
			}
		}
		using Native34Solver.SearchSession searchSession = new Native34Solver
		{
			DefaultOrientationVisuals = vanillaOrientation
		}.CreateFixedPlacementSession(Problem);
		LayoutResult result = searchSession.Advance(250000, 64, token).Result;
		if (!result.Complete)
		{
			return null;
		}
		result = order?.Invoke(result) ?? result;
		token.ThrowIfCancellationRequested();
		if (!Native34Solver.ValidateLayout(Problem, result.Placements))
		{
			throw new InvalidOperationException("Fixed placement produced an invalid complete layout.");
		}
		return new FixedPlacementPlan(result.Placements, 0);
	}
}
