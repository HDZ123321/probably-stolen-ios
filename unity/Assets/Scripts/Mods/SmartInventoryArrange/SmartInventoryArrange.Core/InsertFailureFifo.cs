using System.Collections.Generic;
using System.Linq;

namespace SmartInventoryArrange.Core;

internal sealed class InsertFailureFifo
{
	internal const int Capacity = 32;

	private readonly Queue<InsertFailureKey> _queue = new Queue<InsertFailureKey>(32);

	private readonly HashSet<InsertFailureKey> _entries = new HashSet<InsertFailureKey>();

	internal int Count => _entries.Count;

	internal bool HasRoute(string route)
	{
		return _queue.Any((InsertFailureKey key) => key.Route == route);
	}

	internal bool Contains(InsertFailureKey key)
	{
		return _entries.Contains(key);
	}

	internal void RememberNoLayout(InsertFailureKey key)
	{
		if (_entries.Add(key))
		{
			_queue.Enqueue(key);
			if (_queue.Count > 32)
			{
				_entries.Remove(_queue.Dequeue());
			}
		}
	}

	internal void Clear()
	{
		_entries.Clear();
		_queue.Clear();
	}
}
