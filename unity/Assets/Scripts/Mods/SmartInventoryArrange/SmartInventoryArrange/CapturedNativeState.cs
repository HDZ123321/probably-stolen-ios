using System;
using System.Collections.Generic;
using System.Linq;
using SmartInventoryArrange.Core;
using SmartInventoryArrange.Serialization;

namespace SmartInventoryArrange;

internal sealed class CapturedNativeState
{
	private readonly CapturedOrder _order;

	private readonly StateTag[] _tags;

	private DetachedOnce<ItemStateSnapshot> _snapshot;

	internal string Prefix { get; }

	internal ReadOnlySpan<StateTag> Tags => _tags;

	internal ItemStateSnapshot Snapshot => _snapshot.Get(this, (CapturedNativeState self) => new ItemStateSnapshot(self.Prefix, GameJson.Serialize(self._order.Materialize()), self._tags));

	internal string? ModuleType => _tags.FirstOrDefault((StateTag t) => t.Key == "MODULE_TYPE" && !t.Missing && t.Enabled)?.Text;

	internal bool IsMaterialized
	{
		get
		{
			if (!_snapshot.IsValueCreated)
			{
				return _order.IsMaterialized;
			}
			return true;
		}
	}

	internal CapturedNativeState(string prefix, CapturedOrder order, IEnumerable<StateTag> tags)
		: this(prefix, order, tags.ToArray())
	{
	}

	internal CapturedNativeState(string prefix, CapturedOrder order, StateTag[] tags)
	{
		Prefix = prefix;
		_order = order;
		_tags = tags;
	}

	internal bool SameContent(CapturedNativeState other)
	{
		if (_order.SameValues(other._order))
		{
			return Enumerable.SequenceEqual(_tags, other._tags);
		}
		return false;
	}

	internal bool SameValues(CapturedNativeState other)
	{
		if (this == other)
		{
			return true;
		}
		if (Prefix == other.Prefix && _order.SameValues(other._order) && Enumerable.SequenceEqual(_tags, other._tags))
		{
			return true;
		}
		return Snapshot.Fingerprint == other.Snapshot.Fingerprint;
	}
}
