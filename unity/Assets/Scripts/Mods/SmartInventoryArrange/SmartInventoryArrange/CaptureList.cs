using System;
using System.Collections.Generic;

namespace SmartInventoryArrange;

internal readonly struct CaptureList<T> : IDisposable
{
	[ThreadStatic]
	private static List<T>? _idle;

	private readonly bool _keep;

	internal readonly List<T> Values;

	internal CaptureList(bool keep)
	{
		_keep = keep;
		Values = ((keep && _idle != null) ? _idle : new List<T>());
		if (keep)
		{
			_idle = null;
		}
	}

	public void Dispose()
	{
		if (_keep)
		{
			Values.Clear();
			if (Values.Capacity <= 512 && _idle == null)
			{
				_idle = Values;
			}
		}
	}
}
