using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace SmartInventoryArrange.Migration.Runtime;

internal sealed class ManagedObjectIdentityRegistry
{
	private sealed class Token
	{
		internal readonly IntPtr Value;

		internal Token(IntPtr value)
		{
			Value = value;
		}
	}

	private readonly ConditionalWeakTable<object, Token> _tokens = new ConditionalWeakTable<object, Token>();

	private readonly MainThreadGuard _mainThread = new MainThreadGuard();

	private long _next;

	private readonly ConditionalWeakTable<object, Token>.CreateValueCallback _create;

	internal ManagedObjectIdentityRegistry()
	{
		_create = CreateToken;
	}

	internal IntPtr IdentityOf(object? instance)
	{
		_mainThread.AssertCurrent();
		if (instance == null)
		{
			return IntPtr.Zero;
		}
		return _tokens.GetValue(instance, _create).Value;
	}

	private Token CreateToken(object instance)
	{
		long num = Interlocked.Increment(ref _next);
		if (num <= 0 || (IntPtr.Size == 4 && num > int.MaxValue))
		{
			throw new InvalidOperationException("Runtime identity token space exhausted.");
		}
		return new Token(new IntPtr(num));
	}

	internal static bool SameReference(object? left, object? right)
	{
		if (left != null)
		{
			return left == right;
		}
		return false;
	}
}
