using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace SiaTemplate63.Migration.Compatibility;

internal sealed class ManagedReferenceComparer<T> : IEqualityComparer<T> where T : class
{
	internal static readonly ManagedReferenceComparer<T> Instance = new ManagedReferenceComparer<T>();

	public bool Equals(T? left, T? right)
	{
		return left == right;
	}

	public int GetHashCode(T value)
	{
		return RuntimeHelpers.GetHashCode(value);
	}
}
