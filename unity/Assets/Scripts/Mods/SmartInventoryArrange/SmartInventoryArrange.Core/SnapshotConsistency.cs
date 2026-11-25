using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartInventoryArrange.Core;

public static class SnapshotConsistency
{
	public static bool SameNativeObject(nint left, nint right)
	{
		if (left != 0)
		{
			return left == right;
		}
		return false;
	}

	public static void AssertSame(InventoryObservation expected, InventoryObservation actual, string stage)
	{
		List<string> differences = new List<string>();
		Diff("inventoryPointer", expected.Pointer, actual.Pointer);
		Diff("containerGeometry", expected.Geometry, actual.Geometry);
		Diff("itemCount", expected.Items.Count, actual.Items.Count);
		if (expected.Pointer == 0 || actual.Pointer == 0)
		{
			differences.Add("inventoryPointer: null");
		}
		HashSet<IntPtr> hashSet = expected.Items.Select((SnapshotItem x) => x.Pointer).ToHashSet();
		Dictionary<IntPtr, SnapshotItem> dictionary = new Dictionary<IntPtr, SnapshotItem>();
		foreach (SnapshotItem item in actual.Items)
		{
			if (item.Pointer == 0)
			{
				differences.Add("currentMember: null-pointer");
				continue;
			}
			if (!dictionary.TryAdd(item.Pointer, item))
			{
				differences.Add($"duplicateMember: pointer={item.Pointer}");
			}
			if (!hashSet.Contains(item.Pointer))
			{
				differences.Add($"unexpectedMember: id={item.StableId}, pointer={item.Pointer}");
			}
		}
		if (hashSet.Count != expected.Items.Count || hashSet.Contains((IntPtr)0))
		{
			differences.Add("capturedMembers: invalid-or-duplicate-pointer");
		}
		foreach (SnapshotItem item2 in expected.Items.OrderBy<SnapshotItem, string>((SnapshotItem i) => i.StableId, StringComparer.Ordinal))
		{
			string text = $"item={item2.StableId}, fixed={!item2.Movable}, pointer={item2.Pointer}";
			if (!dictionary.TryGetValue(item2.Pointer, out var value))
			{
				differences.Add(text + ", member: missing");
				continue;
			}
			Diff(text + ", stableId", item2.StableId, value.StableId);
			Diff(text + ", movable", item2.Movable, value.Movable);
			Diff(text + ", parentPointer", item2.ParentPointer, value.ParentPointer);
			if (item2.Movable && !SameNativeObject(item2.ParentPointer, expected.Pointer))
			{
				differences.Add(text + ", capturedParent: not-target");
			}
			Diff(text + ", state", item2.State, value.State);
			if (item2.Pose == null || value.Pose == null)
			{
				differences.Add(text + $", shape: oldPresent={item2.Pose != null}, newPresent={value.Pose != null}");
				continue;
			}
			Diff(text + ", x", item2.Pose.X, value.Pose.X);
			Diff(text + ", y", item2.Pose.Y, value.Pose.Y);
			Diff(text + ", orientation", item2.Pose.Orientation, value.Pose.Orientation);
			Diff(text + ", width", item2.Pose.Width, value.Pose.Width);
			Diff(text + ", height", item2.Pose.Height, value.Pose.Height);
			Diff(text + ", cells", item2.Pose.Cells, value.Pose.Cells);
		}
		if (differences.Count > 0)
		{
			throw new InvalidOperationException($"Snapshot guard rejected stage={stage}; differences={differences.Count}; " + string.Join(" | ", differences.Take(12)));
		}
		void Diff(string field, object? before, object? after)
		{
			if (!object.Equals(before, after))
			{
				differences.Add(string.Format("{0}: old={1}, new={2}", field, before ?? "null", after ?? "null"));
			}
		}
	}
}
