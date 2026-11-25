using System;
using System.Collections.Generic;
using System.Linq;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

internal sealed class NativeValidationEvidence
{
	private readonly InventoryObservation _expected;

	private readonly Dictionary<IntPtr, (SnapshotItem Item, int Index)> _byPointer;

	private readonly int[] _seen;

	private int _generation;

	internal NativeValidationEvidence(InventoryObservation expected)
	{
		_expected = expected;
		_byPointer = new Dictionary<IntPtr, (SnapshotItem, int)>();
		int num = 0;
		foreach (SnapshotItem item in expected.Items)
		{
			_byPointer.Add(item.Pointer, (item, num++));
		}
		_seen = new int[num];
	}

	internal SnapshotItem? Find(IntPtr pointer)
	{
		if (!_byPointer.TryGetValue(pointer, out (SnapshotItem, int) value))
		{
			return null;
		}
		return value.Item1;
	}

	internal void AssertSame(InventoryObservation actual, string stage, bool allowMovedPoses = false)
	{
		if (_generation == int.MaxValue)
		{
			Array.Clear(_seen, 0, _seen.Length);
			_generation = 0;
		}
		int num = ++_generation;
		bool flag = _expected.Pointer != 0 && actual.Pointer == _expected.Pointer && actual.Geometry == _expected.Geometry && actual.Items.Count == _seen.Length;
		if (flag)
		{
			foreach (SnapshotItem item in actual.Items)
			{
				if (item.Pointer == 0 || !_byPointer.TryGetValue(item.Pointer, out (SnapshotItem, int) value) || _seen[value.Item2] == num)
				{
					flag = false;
					break;
				}
				_seen[value.Item2] = num;
				var (snapshotItem, _) = value;
				if (snapshotItem.StableId != item.StableId || snapshotItem.Movable != item.Movable || snapshotItem.ParentPointer != item.ParentPointer || (snapshotItem.Movable && !SnapshotConsistency.SameNativeObject(snapshotItem.ParentPointer, _expected.Pointer)) || snapshotItem.State != item.State || ((!allowMovedPoses || !snapshotItem.Movable) && snapshotItem.Pose != item.Pose) || snapshotItem.Pose == null)
				{
					flag = false;
					break;
				}
			}
		}
		if (flag)
		{
			return;
		}
		InventoryObservation actual2 = actual;
		if (allowMovedPoses)
		{
			actual2 = actual with
			{
				Items = Array.AsReadOnly(actual.Items.Select((SnapshotItem s) => (!_byPointer.TryGetValue(s.Pointer, out (SnapshotItem, int) value2) || !value2.Item1.Movable) ? s : s with
				{
					Pose = value2.Item1.Pose
				}).ToArray())
			};
		}
		SnapshotConsistency.AssertSame(_expected, actual2, stage);
		throw new InvalidOperationException("Snapshot guard rejected stage=" + stage + "; invalid observation.");
	}
}
