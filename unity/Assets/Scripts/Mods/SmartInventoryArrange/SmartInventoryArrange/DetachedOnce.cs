using System;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace SmartInventoryArrange;

internal struct DetachedOnce<T> where T : class
{
	private T? _value;

	private ExceptionDispatchInfo? _failure;

	private bool _building;

	internal bool IsValueCreated => Volatile.Read(ref _value) != null;

	internal T Get<TSource>(TSource source, Func<TSource, T> build) where TSource : class
	{
		T val = Volatile.Read(ref _value);
		if (val != null)
		{
			return val;
		}
		lock (source)
		{
			if (_value != null)
			{
				return _value;
			}
			_failure?.Throw();
			if (_building)
			{
				throw new InvalidOperationException("ValueFactory attempted to access the Value property of this instance.");
			}
			_building = true;
			try
			{
				val = build(source);
				Volatile.Write(ref _value, val);
				return val;
			}
			catch (Exception source2)
			{
				_failure = ExceptionDispatchInfo.Capture(source2);
				throw;
			}
			finally
			{
				_building = false;
			}
		}
	}
}
