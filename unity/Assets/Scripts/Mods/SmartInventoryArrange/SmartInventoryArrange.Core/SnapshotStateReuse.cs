using System;
using System.Collections.Generic;

namespace SmartInventoryArrange.Core;

internal sealed class SnapshotStateReuse
{
	private readonly Dictionary<IntPtr, ItemStateSnapshot> _previous;

	internal int Count => _previous.Count;

	internal SnapshotStateReuse(IDictionary<IntPtr, ItemStateSnapshot> captured)
	{
		_previous = new Dictionary<IntPtr, ItemStateSnapshot>(captured);
	}

	internal ItemStateSnapshot Reuse(IntPtr instance, ItemStateSnapshot fresh)
	{
		if (!_previous.TryGetValue(instance, out ItemStateSnapshot value))
		{
			return fresh;
		}
		if (SameValues(value, fresh))
		{
			return value;
		}
		_previous[instance] = fresh;
		return fresh;
	}

	private static bool SameValues(ItemStateSnapshot a, ItemStateSnapshot b)
	{
		if (!string.Equals(a.Prefix, b.Prefix, StringComparison.Ordinal) || !string.Equals(a.OrderJson, b.OrderJson, StringComparison.Ordinal) || a.Tags.Count != b.Tags.Count)
		{
			return false;
		}
		for (int i = 0; i < a.Tags.Count; i++)
		{
			if (a.Tags[i] != b.Tags[i])
			{
				return false;
			}
		}
		return true;
	}
}
