using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

internal sealed record AltCrossInput(LayoutProblem Source, Placement[] SourceOriginal, LayoutProblem Target, Placement[] TargetOriginal, Placement Anchor, LayoutItem[] Blockers)
{
	internal static LayoutProblem Without(LayoutProblem p, HashSet<string> ids)
	{
		return new LayoutProblem
		{
			Width = p.Width,
			Height = p.Height,
			Usable = p.Usable,
			Fixed = p.Fixed.Where((Placement f) => !ids.Contains(f.StableId)).ToArray(),
			Items = p.Items.Where((LayoutItem i) => !ids.Contains(i.StableId)).ToArray(),
			CategoryOrder = p.CategoryOrder
		};
	}

	internal AltCrossPlan? Solve(bool vanilla, CancellationToken token)
	{
		FixedPlacementSearch fixedPlacementSearch = FixedPlacementSearch.Incoming(Target, TargetOriginal, Anchor);
		if (fixedPlacementSearch == null)
		{
			return null;
		}
		FixedPlacementPlan fixedPlacementPlan = fixedPlacementSearch.Solve(vanilla, token);
		if ((object)fixedPlacementPlan != null)
		{
			return new AltCrossPlan(SourceOriginal, fixedPlacementPlan.Movables, Array.Empty<string>());
		}
		token.ThrowIfCancellationRequested();
		if (Blockers.Length == 0)
		{
			return null;
		}
		HashSet<string> hashSet = Blockers.Select((LayoutItem x) => x.StableId).ToHashSet<string>(StringComparer.Ordinal);
		HashSet<string> leaving = hashSet.Select((string id) => id.Substring("alt-return:".Length)).ToHashSet<string>(StringComparer.Ordinal);
		Placement[] array = TargetOriginal.Where((Placement p) => !leaving.Contains(p.StableId)).ToArray();
		FixedPlacementSearch fixedPlacementSearch2 = FixedPlacementSearch.Incoming(Without(Target, leaving), array, Anchor);
		if (fixedPlacementSearch2 == null || !Native34Solver.ValidateLayout(fixedPlacementSearch2.Problem, array))
		{
			return null;
		}
		InsertPlan insertPlan = InsertPlanner.Plan(Source, SourceOriginal, Blockers, () => token.IsCancellationRequested);
		if (!insertPlan.Complete || insertPlan.IncomingIds.Length != hashSet.Count || !hashSet.SetEquals(insertPlan.IncomingIds))
		{
			return null;
		}
		return new AltCrossPlan(insertPlan.Placements, array, insertPlan.IncomingIds);
	}
}
