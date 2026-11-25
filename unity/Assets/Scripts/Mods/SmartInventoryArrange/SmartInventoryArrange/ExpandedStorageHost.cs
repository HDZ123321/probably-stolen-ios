using System;

namespace SmartInventoryArrange;

internal static class ExpandedStorageHost
{
	internal static bool IsKnownId(string? name)
	{
		if (!(name == "expanded_storage_save_bag"))
		{
			return name?.StartsWith("expanded_storage_save_bag_", StringComparison.Ordinal) ?? false;
		}
		return true;
	}

	internal static bool Is(GameItem item)
	{
		if (!IsKnownId(item.identifier))
		{
			return false;
		}
		GridShape modifiedShape = item.modifiedShape;
		if (modifiedShape == null)
		{
			return false;
		}
		for (int i = 0; i < modifiedShape.globalHeight; i++)
		{
			for (int j = 0; j < modifiedShape.globalWidth; j++)
			{
				if (modifiedShape.Get(modifiedShape.minX + j, modifiedShape.minY + i) != 0)
				{
					return false;
				}
			}
		}
		return true;
	}
}
