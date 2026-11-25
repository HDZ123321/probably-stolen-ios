using System;
using System.Collections.Generic;
using System.Linq;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

public static class DefaultOrientationPolicy
{
	public static IReadOnlyList<Orientation> Allowed(bool enabled, IReadOnlyList<Orientation> native, IReadOnlyList<string> categories)
	{
		if (enabled && !IsFirearm(categories))
		{
			return Allowed(enabled, native);
		}
		return native;
	}

	private static bool IsFirearm(IReadOnlyList<string> categories)
	{
		return categories.Contains<string>("FIREARM", StringComparer.Ordinal);
	}

	public static IReadOnlyList<Orientation> Allowed(bool enabled, IReadOnlyList<Orientation> native)
	{
		if (!enabled)
		{
			return native;
		}
		Orientation[] array = native.Where((Orientation o) => o.GameOrientation == 0).ToArray();
		if (array.Length != 1)
		{
			throw new InvalidOperationException("Default orientation requires exactly one native orientation 0.");
		}
		return array;
	}

	public static void Validate(bool enabled, IReadOnlyList<Placement> placements)
	{
		if (enabled && placements.Any((Placement p) => p.GameOrientation != 0))
		{
			throw new InvalidOperationException("Default orientation policy rejected non-default candidate.");
		}
	}

	public static void Validate(bool enabled, IReadOnlyList<Placement> placements, IReadOnlyList<LayoutItem> items)
	{
		if (!enabled)
		{
			return;
		}
		Dictionary<string, LayoutItem> dictionary = items.ToDictionary<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal);
		foreach (Placement p in placements)
		{
			if (!dictionary.TryGetValue(p.StableId, out var value) || (!IsFirearm(value.Categories) && p.GameOrientation != 0) || !value.Orientations.Any((Orientation o) => o.GameOrientation == p.GameOrientation && o.Mask.Signature == p.Mask.Signature))
			{
				throw new InvalidOperationException("Default orientation policy rejected candidate outside captured native permissions: " + p.StableId);
			}
		}
	}
}
