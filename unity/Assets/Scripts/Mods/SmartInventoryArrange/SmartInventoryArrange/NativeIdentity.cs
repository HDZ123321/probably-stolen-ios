using System;
using SmartInventoryArrange.Migration.Runtime;

namespace SmartInventoryArrange;

internal static class NativeIdentity
{
	private static ManagedObjectIdentityRegistry? _registry;

	private static MainThreadGuard? _thread;

	internal static void Initialize()
	{
		if (_thread == null)
		{
			_thread = new MainThreadGuard();
		}
		if (_registry == null)
		{
			_registry = new ManagedObjectIdentityRegistry();
		}
		_thread.AssertCurrent();
	}

	internal static void AssertMainThread()
	{
		if (_thread == null)
		{
			throw new InvalidOperationException("Mono host is not initialized.");
		}
		_thread.AssertCurrent();
	}

	internal static IntPtr Of(object? instance)
	{
		AssertMainThread();
		return _registry.IdentityOf(instance);
	}
}
