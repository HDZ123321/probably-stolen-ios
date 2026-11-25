using System;
using System.Collections.Generic;

namespace AppraisalAssistant;

internal sealed class WindowMeasurementCache
{
	private readonly Dictionary<string, (TextMeasurementKey Key, WindowMeasuredSize Size, double Time)> _entries = new Dictionary<string, (TextMeasurementKey, WindowMeasuredSize, double)>();

	private readonly int _capacity;

	internal int Count => _entries.Count;

	internal WindowMeasurementCache(int capacity = 256)
	{
		_capacity = Math.Max(1, capacity);
	}

	internal bool TryGet(string id, TextMeasurementKey key, double now, out WindowMeasuredSize size)
	{
		size = default(WindowMeasuredSize);
		if (!double.IsNaN(now) && !double.IsInfinity(now) && _entries.TryGetValue(id, out (TextMeasurementKey, WindowMeasuredSize, double) value) && key == value.Item1 && now >= value.Item3 && now - value.Item3 <= 1.0)
		{
			size = value.Item2;
			return true;
		}
		return false;
	}

	internal void Store(string id, TextMeasurementKey key, WindowMeasuredSize size, double now)
	{
		if (size.Valid && !double.IsNaN(now) && !double.IsInfinity(now))
		{
			if (!_entries.ContainsKey(id) && _entries.Count >= _capacity)
			{
				_entries.Clear();
			}
			_entries[id] = (key, size, now);
		}
	}

	internal void Clear()
	{
		_entries.Clear();
	}
}
