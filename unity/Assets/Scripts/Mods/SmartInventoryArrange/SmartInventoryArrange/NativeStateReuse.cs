using System;
using System.Collections.Generic;

namespace SmartInventoryArrange;

internal sealed class NativeStateReuse
{
	private readonly Dictionary<IntPtr, CapturedNativeState> _previous;

	internal int Count => _previous.Count;

	internal NativeStateReuse(IDictionary<IntPtr, CapturedNativeState> captured)
	{
		_previous = new Dictionary<IntPtr, CapturedNativeState>(captured);
	}

	internal CapturedNativeState Reuse(IntPtr instance, CapturedNativeState fresh)
	{
		if (!_previous.TryGetValue(instance, out CapturedNativeState value))
		{
			return fresh;
		}
		if (value.SameValues(fresh))
		{
			return value;
		}
		_previous[instance] = fresh;
		return fresh;
	}
}
