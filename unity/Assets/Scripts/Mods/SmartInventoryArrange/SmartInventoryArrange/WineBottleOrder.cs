using System;
using System.Collections.Generic;
using System.Linq;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

public static class WineBottleOrder
{
	public const string TargetItemId = "wine_bottle";

	private static int StateRank(int? value)
	{
		bool flag;
		if (value.HasValue)
		{
			int valueOrDefault = value.GetValueOrDefault();
			if ((uint)valueOrDefault <= 2u)
			{
				flag = true;
				goto IL_001b;
			}
		}
		flag = false;
		goto IL_001b;
		IL_001b:
		if (!flag)
		{
			if (!value.HasValue)
			{
				return 4;
			}
			return 3;
		}
		return value.Value;
	}

	public static int Compare(WineBottleInfo a, WineBottleInfo b)
	{
		int num = StringComparer.Ordinal.Compare(a.CurrentName, b.CurrentName);
		if (num != 0)
		{
			return num;
		}
		num = StateRank(a.ContainerState).CompareTo(StateRank(b.ContainerState));
		if (num != 0)
		{
			return num;
		}
		num = Nullable.Compare(a.ContainerState, b.ContainerState);
		if (num != 0)
		{
			return num;
		}
		num = ((!a.AgeDays.HasValue) ? 1 : 0).CompareTo((!b.AgeDays.HasValue) ? 1 : 0);
		if (num != 0)
		{
			return num;
		}
		if (a.AgeDays.HasValue)
		{
			num = b.AgeDays.Value.CompareTo(a.AgeDays.Value);
			if (num != 0)
			{
				return num;
			}
		}
		return StringComparer.Ordinal.Compare(a.StableId, b.StableId);
	}

	public static IReadOnlyList<Placement> Apply(LayoutProblem problem, IReadOnlyList<Placement> placements, IReadOnlyList<WineBottleInfo> metadata)
	{
		Dictionary<string, LayoutItem> wine = problem.Items.Where((LayoutItem i) => StringComparer.Ordinal.Equals(i.ItemId, "wine_bottle")).ToDictionary<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal);
		if (wine.Count < 2)
		{
			return placements;
		}
		if (!Native34Solver.ValidateLayout(problem, placements))
		{
			throw new InvalidOperationException("Wine ordering requires a complete legal layout.");
		}
		Dictionary<string, WineBottleInfo> byId = metadata.Where((WineBottleInfo i) => wine.ContainsKey(i.StableId)).ToDictionary<WineBottleInfo, string>((WineBottleInfo i) => i.StableId, StringComparer.Ordinal);
		if (wine.Keys.Any((string id) => !byId.ContainsKey(id)))
		{
			throw new InvalidOperationException("Wine ordering metadata missing for a movable wine instance.");
		}
		WineBottleInfo[] array = wine.Keys.Select((string id) => byId[id]).OrderBy((WineBottleInfo i) => i, Comparer<WineBottleInfo>.Create(Compare)).ToArray();
		Placement[] array2 = (from p in placements
			where wine.ContainsKey(p.StableId)
			orderby p.Y, p.X
			select p).ThenBy<Placement, string>((Placement p) => p.StableId, StringComparer.Ordinal).ToArray();
		if (array2.Length != array.Length)
		{
			throw new InvalidOperationException("Wine slot conservation check failed.");
		}
		Dictionary<string, Placement> assigned = new Dictionary<string, Placement>(StringComparer.Ordinal);
		bool flag = false;
		for (int num = 0; num < array2.Length; num++)
		{
			Placement slot = array2[num];
			LayoutItem layoutItem = wine[array[num].StableId];
			Orientation orientation = (from o in layoutItem.Orientations
				where o.Mask.Signature == slot.Mask.Signature
				orderby (o.GameOrientation != slot.GameOrientation) ? 1 : 0, o.GameOrientation
				select o).FirstOrDefault();
			if (orientation == null)
			{
				throw new InvalidOperationException($"Wine ordering incompatible native shape: instance={layoutItem.StableId}, slot={slot.X},{slot.Y}; no layout applied.");
			}
			assigned.Add(slot.StableId, new Placement(layoutItem.StableId, slot.X, slot.Y, orientation.GameOrientation, slot.Mask, layoutItem.PrimaryCategory, slot.Mask.Width > slot.Mask.Height));
			flag |= slot.StableId != layoutItem.StableId || slot.GameOrientation != orientation.GameOrientation;
		}
		if (!flag)
		{
			return placements;
		}
		Placement[] array3 = placements.Select((Placement p) => (!assigned.TryGetValue(p.StableId, out Placement value)) ? p : value).ToArray();
		if (!Native34Solver.ValidateLayout(problem, array3))
		{
			throw new InvalidOperationException("Wine ordering final legality check failed.");
		}
		return array3;
	}
}
