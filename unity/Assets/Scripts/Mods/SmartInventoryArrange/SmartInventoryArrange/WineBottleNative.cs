using System;
using System.Collections.Generic;
using SmartInventoryArrange.Serialization;

namespace SmartInventoryArrange;

internal static class WineBottleNative
{
	internal static bool IsWine(GameItem item)
	{
		return StringComparer.Ordinal.Equals(item.identifier, "wine_bottle");
	}

	private static int? ReadInt(GameItem item, string key)
	{
		TagSystem state = item.state;
		Dictionary<string, TagState> dictionary = ((state != null) ? state.dict : null);
		if (dictionary == null || !dictionary.ContainsKey(key))
		{
			return null;
		}
		return dictionary[key]?.valueInt;
	}

	internal static WineBottleInfo Read(GameItem item, string stableId)
	{
		return new WineBottleInfo(stableId, item.GetDisplayName(true) ?? "", ReadInt(item, "WINE_CONTAINER_STATE"), ReadInt(item, "AGE_INT"));
	}

	internal static string FingerprintSuffix(GameItem item)
	{
		return GameJson.Serialize(Read(item, ""));
	}
}
