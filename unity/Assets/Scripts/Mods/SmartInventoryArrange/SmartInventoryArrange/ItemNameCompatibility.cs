using System;
using System.Collections.Generic;

namespace SmartInventoryArrange;

public static class ItemNameCompatibility
{
	internal static readonly Dictionary<string, Func<string>> Providers = new Dictionary<string, Func<string>>(StringComparer.Ordinal);

	public static void Register(string itemId, Func<string> currentName)
	{
		NativeIdentity.AssertMainThread();
		if (string.IsNullOrWhiteSpace(itemId))
		{
			throw new ArgumentException("Item ID required.", "itemId");
		}
		if (currentName == null)
		{
			throw new ArgumentNullException("currentName");
		}
		Providers[itemId] = currentName;
		ItemNameResolver.Invalidate(itemId);
		if (!FixedRules.Items.ContainsKey(itemId))
		{
			FixedRules.Items[itemId] = new FixedRules.Item
			{
				Id = itemId,
				MetadataKnown = false
			};
		}
	}

	public static void Unregister(string itemId)
	{
		NativeIdentity.AssertMainThread();
		Providers.Remove(itemId);
		ItemNameResolver.Invalidate(itemId);
	}
}
