using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class BatchInventoryPolicy
{
	internal static bool Allows(GameGridInventory inventory)
	{
		if (!IsShowcase(inventory))
		{
			return !IsMachineModuleArea(inventory);
		}
		return false;
	}

	internal static bool IsMachineModuleArea(GameGridInventory inventory)
	{
		NativeIdentity.AssertMainThread();
		TreeNodeRender val = inventory.handler;
		HashSet<IntPtr> hashSet = new HashSet<IntPtr>();
		bool flag = false;
		while ((Object)(object)val != (Object)null && hashSet.Add(NativeIdentity.Of(val)))
		{
			PixelElement element = val.element;
			MachineryPanel val2 = (MachineryPanel)(object)((element is MachineryPanel) ? element : null);
			if (val2 != null)
			{
				flag = true;
				if (string.Equals(val2.role, "module", StringComparison.Ordinal))
				{
					return true;
				}
			}
			if (val.window != null)
			{
				break;
			}
			val = val.parent;
		}
		if (flag)
		{
			return false;
		}
		GameItem parentItem = ((GameInventory)inventory).GetParentItem();
		if (parentItem?.itemTypes == null || !parentItem.itemTypes.Any((string t) => (t == "MACHINE" || t == "MACHINERY") ? true : false))
		{
			return false;
		}
		try
		{
			return MachineHelper.GetModuleInv(parentItem) == inventory;
		}
		catch (Exception exception)
		{
			SortErrorRecord.External("batch-machine-module-policy", exception, warning: true);
			return true;
		}
	}

	internal static bool IsShowcase(GameGridInventory inventory)
	{
		NativeIdentity.AssertMainThread();
		EmporiumEntry instance = EmporiumEntry.Instance;
		if ((Object)(object)instance != (Object)null)
		{
			return instance.showcaseElement == inventory;
		}
		return false;
	}
}
