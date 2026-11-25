using System;
using System.Collections.Generic;
using System.Linq;
using SmartInventoryArrange.Core;
using SmartInventoryArrange.Serialization;

namespace SmartInventoryArrange;

public static class InstanceOrder
{
	public const string Policy = "semantic-slots-v3:real-state-appraisal-ignored;name;empty-last;usable-sealed-rustfree;wine-2-1-0-age-desc-ferment-asc;water-grade-then-volume;food-fresh-first;absolute-remaining-desc;quality-before-quantity;stable-id";

	public static long? SumVolume(IReadOnlyList<int?> components)
	{
		long num = 0L;
		bool flag = false;
		foreach (int? component in components)
		{
			if (component.HasValue)
			{
				num += component.Value;
				flag = true;
			}
		}
		if (!flag)
		{
			return null;
		}
		return num;
	}

	private static int Number<T>(T? a, T? b, bool descending = false) where T : struct, IComparable<T>
	{
		int num = ((!a.HasValue) ? 1 : 0).CompareTo((!b.HasValue) ? 1 : 0);
		if (num != 0)
		{
			return num;
		}
		if (a.HasValue)
		{
			if (!descending)
			{
				return a.Value.CompareTo(b.Value);
			}
			return b.Value.CompareTo(a.Value);
		}
		return 0;
	}

	private static double? Finite(double? n)
	{
		if (!n.HasValue || !double.IsFinite(n.Value))
		{
			return null;
		}
		return n;
	}

	private static int? WineRank(int? value)
	{
		return value switch
		{
			2 => 0, 
			1 => 1, 
			0 => 2, 
			_ => null, 
		};
	}

	internal static string? SupplyBoxContentId(string id)
	{
		return id switch
		{
			"water_tablet_container" => "water_tablet", 
			"water_test_container" => "water_test_strip", 
			"nutrient_tablet_container" => "nutrient_tablet", 
			_ => null, 
		};
	}

	public static int Compare(InstanceOrderInfo a, InstanceOrderInfo b)
	{
		int num = StringComparer.Ordinal.Compare(a.ItemId, b.ItemId);
		if (num != 0)
		{
			return num;
		}
		if (SupplyBoxContentId(a.ItemId) != null)
		{
			num = Number(a.RemainingUses, b.RemainingUses, descending: true);
			if (num != 0)
			{
				return num;
			}
		}
		num = Number(a.BrewingFruitQuality, b.BrewingFruitQuality, descending: true);
		if (num != 0)
		{
			return num;
		}
		num = StringComparer.Ordinal.Compare(a.CurrentName, b.CurrentName);
		if (num != 0)
		{
			return num;
		}
		if (a.IsEmpty.HasValue || b.IsEmpty.HasValue)
		{
			num = Number(a.IsEmpty, b.IsEmpty);
			if (num != 0)
			{
				return num;
			}
		}
		num = StringComparer.Ordinal.Compare(a.Purpose, b.Purpose);
		if (num != 0)
		{
			return num;
		}
		num = StringComparer.Ordinal.Compare(a.Profile, b.Profile);
		if (num != 0)
		{
			return num;
		}
		num = Number(a.Expired, b.Expired);
		if (num != 0)
		{
			return num;
		}
		num = Number(a.Unavailable, b.Unavailable);
		if (num != 0)
		{
			return num;
		}
		num = Number(a.Opened, b.Opened);
		if (num != 0)
		{
			return num;
		}
		num = Number(a.Rusted, b.Rusted);
		if (num != 0)
		{
			return num;
		}
		num = Number(a.Dented, b.Dented);
		if (num != 0)
		{
			return num;
		}
		num = Number(a.Counterfeit, b.Counterfeit);
		if (num != 0)
		{
			return num;
		}
		switch (a.Profile)
		{
		case "wine":
			num = Number(WineRank(a.WineState), WineRank(b.WineState));
			if (num != 0)
			{
				return num;
			}
			if (a.WineState == 2)
			{
				num = Number(a.AgeDays, b.AgeDays, descending: true);
				if (num != 0)
				{
					return num;
				}
			}
			if (a.WineState == 1)
			{
				num = Number(a.FermentationRemaining, b.FermentationRemaining);
				if (num != 0)
				{
					return num;
				}
			}
			break;
		case "water":
			num = Number(a.QualityRank, b.QualityRank);
			if (num != 0)
			{
				return num;
			}
			num = Number(a.VolumeUl, b.VolumeUl, descending: true);
			if (num != 0)
			{
				return num;
			}
			break;
		case "chemical":
			num = Number(a.QualityRank, b.QualityRank);
			if (num != 0)
			{
				return num;
			}
			num = Number(Finite(a.Purity), Finite(b.Purity), descending: true);
			if (num != 0)
			{
				return num;
			}
			num = Number(a.VolumeUl, b.VolumeUl, descending: true);
			if (num != 0)
			{
				return num;
			}
			break;
		case "ingot":
			num = Number(a.QualityRank, b.QualityRank);
			if (num != 0)
			{
				return num;
			}
			break;
		case "food":
			num = Number(a.FreshnessRank, b.FreshnessRank);
			if (num != 0)
			{
				return num;
			}
			break;
		case "energy":
			num = Number(a.RemainingEnergy, b.RemainingEnergy, descending: true);
			if (num != 0)
			{
				return num;
			}
			break;
		case "uses":
			num = Number(a.RemainingUses, b.RemainingUses, descending: true);
			if (num != 0)
			{
				return num;
			}
			break;
		case "durability":
			num = Number(a.Durability, b.Durability, descending: true);
			if (num != 0)
			{
				return num;
			}
			break;
		case "condition":
			num = Number(a.EquipmentRank, b.EquipmentRank);
			if (num != 0)
			{
				return num;
			}
			break;
		}
		return StringComparer.Ordinal.Compare(a.StableId, b.StableId);
	}

	public static string ShapeClass(LayoutItem i)
	{
		return GameJson.Serialize(i.Orientations.Select((Orientation o) => o.Mask.Signature).Concat((i.OriginalMask == null) ? ((IEnumerable<string>)Array.Empty<string>()) : ((IEnumerable<string>)new string[1] { i.OriginalMask.Signature })).Distinct<string>(StringComparer.Ordinal)
			.OrderBy<string, string>((string s) => s, StringComparer.Ordinal));
	}

	public static IReadOnlyList<Placement> Apply(LayoutProblem problem, IReadOnlyList<Placement> placements, IReadOnlyList<InstanceOrderInfo> metadata)
	{
		return Apply(problem, placements, metadata, null);
	}

	internal static IReadOnlyList<Placement> ApplyPreservingPose(LayoutProblem problem, IReadOnlyList<Placement> placements, IReadOnlyList<InstanceOrderInfo> metadata, IReadOnlyDictionary<string, bool> flipped)
	{
		return Apply(problem, placements, metadata, flipped);
	}

	private static IReadOnlyList<Placement> Apply(LayoutProblem problem, IReadOnlyList<Placement> placements, IReadOnlyList<InstanceOrderInfo> metadata, IReadOnlyDictionary<string, bool>? flipped)
	{
		if (!Native34Solver.ValidateLayout(problem, placements))
		{
			throw new InvalidOperationException("Instance ordering requires a complete legal layout.");
		}
		Dictionary<string, LayoutItem> dictionary = problem.Items.ToDictionary<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal);
		Dictionary<string, InstanceOrderInfo> info = metadata.ToDictionary<InstanceOrderInfo, string>((InstanceOrderInfo i) => i.StableId, StringComparer.Ordinal);
		if (info.Count != dictionary.Count || dictionary.Values.Any((LayoutItem i) => !info.TryGetValue(i.StableId, out var value) || value.ItemId != i.ItemId))
		{
			throw new InvalidOperationException("Instance ordering metadata identity/membership mismatch.");
		}
		Dictionary<string, Placement> bySlot = placements.ToDictionary<Placement, string>((Placement q) => q.StableId, StringComparer.Ordinal);
		Dictionary<string, Placement> assigned = new Dictionary<string, Placement>(StringComparer.Ordinal);
		bool flag = false;
		foreach (IGrouping<(string, string, (string, int, bool, bool, string)?), LayoutItem> item in (from i in problem.Items
			group i by (ItemId: i.ItemId, Shape: ShapeClass(i), Pose: SelectedPose(i))).OrderBy<IGrouping<(string, string, (string, int, bool, bool, string)?), LayoutItem>, string>((IGrouping<(string ItemId, string Shape, (string Mask, int Orientation, bool Flipped, bool Rotated, string Category)? Pose), LayoutItem> g) => g.Key.ItemId, StringComparer.Ordinal).ThenBy<IGrouping<(string, string, (string, int, bool, bool, string)?), LayoutItem>, string>((IGrouping<(string ItemId, string Shape, (string Mask, int Orientation, bool Flipped, bool Rotated, string Category)? Pose), LayoutItem> g) => g.Key.Shape, StringComparer.Ordinal))
		{
			if (item.Count() < 2)
			{
				continue;
			}
			InstanceOrderInfo[] source = item.Select((LayoutItem i) => info[i.StableId]).ToArray();
			string[] profiles = (from x in source
				select x.Profile into x
				where x != "name"
				select x).Distinct<string>(StringComparer.Ordinal).ToArray();
			bool profileConflict = profiles.Length > 1;
			InstanceOrderInfo[] array = source.Select((InstanceOrderInfo m) => (!profileConflict) ? ((!(m.Profile == "name") || profiles.Length != 1) ? m : m with
			{
				Profile = profiles[0]
			}) : new InstanceOrderInfo(m.StableId, m.ItemId, m.CurrentName)
			{
				IsUnidentified = m.IsUnidentified,
				BrewingFruitQuality = m.BrewingFruitQuality
			}).OrderBy((InstanceOrderInfo i) => i, Comparer<InstanceOrderInfo>.Create(Compare)).ToArray();
			Placement[] array2 = (from i in item
				select bySlot[i.StableId] into q
				orderby q.Y, q.X
				select q).ThenBy<Placement, string>((Placement q) => q.StableId, StringComparer.Ordinal).ToArray();
			for (int num = 0; num < array2.Length; num++)
			{
				Placement slot = array2[num];
				LayoutItem layoutItem = dictionary[array[num].StableId];
				if (flipped != null)
				{
					bool flag2 = slot.StableId == layoutItem.StableId;
					assigned.Add(slot.StableId, flag2 ? slot : slot with
					{
						StableId = layoutItem.StableId
					});
					flag = flag || !flag2;
					continue;
				}
				IEnumerable<Orientation> source2 = layoutItem.Orientations.AsEnumerable();
				if (layoutItem.OriginalMask != null)
				{
					source2 = source2.Append(new Orientation(layoutItem.OriginalOrientation, layoutItem.OriginalMask, Rotated: false));
				}
				Orientation orientation = (from o in source2
					where o.Mask.Signature == slot.Mask.Signature
					orderby (o.GameOrientation != slot.GameOrientation) ? 1 : 0, o.GameOrientation
					select o).FirstOrDefault();
				if (orientation == null)
				{
					throw new InvalidOperationException("Instance ordering incompatible native shape; no layout applied.");
				}
				bool flag3 = slot.StableId == layoutItem.StableId && slot.GameOrientation == orientation.GameOrientation;
				assigned.Add(slot.StableId, flag3 ? slot : new Placement(layoutItem.StableId, slot.X, slot.Y, orientation.GameOrientation, slot.Mask, layoutItem.PrimaryCategory, slot.Mask.Width > slot.Mask.Height));
				flag = flag || !flag3;
			}
		}
		if (!flag)
		{
			return placements;
		}
		Placement[] array3 = placements.Select((Placement q) => (!assigned.TryGetValue(q.StableId, out Placement value)) ? q : value).ToArray();
		if (!Native34Solver.ValidateLayout(problem, array3))
		{
			throw new InvalidOperationException("Instance ordering final conservation/legality check failed.");
		}
		return array3;
		(string Mask, int Orientation, bool Flipped, bool Rotated, string Category)? SelectedPose(LayoutItem item)
		{
			if (flipped == null)
			{
				return null;
			}
			Placement placement = bySlot[item.StableId];
			return (placement.Mask.Signature, placement.GameOrientation, flipped[item.StableId], placement.Rotated, placement.Category);
		}
	}
}
