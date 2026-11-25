using System.Collections.Generic;
using UnityEngine;

namespace ItemDurabilityBars;

internal static class OverlayManager
{
	private static readonly Dictionary<GameItemElement, DurabilityAppearance> Views = new Dictionary<GameItemElement, DurabilityAppearance>();

	internal static void Refresh(GameItemElement item)
	{
		if (!ModEntry.Enabled || item.IsDestroyed() || (Object)(object)item.handler == (Object)null || (Object)(object)item.background == (Object)null || (Object)(object)item.fakeBackground == (Object)null)
		{
			return;
		}
		if (((GameItem)item).isDebugMenu || !DurabilityData.IsSupported((GameItem)(object)item))
		{
			Remove(item);
			return;
		}
		if (!Views.TryGetValue(item, out DurabilityAppearance value) || (Object)(object)value == (Object)null)
		{
			value = ((Component)item.handler).gameObject.AddComponent<DurabilityAppearance>();
			Views[item] = value;
			value.Initialize(item);
		}
		value.Refresh();
	}

	internal static void ItemChanged(GameItemElement item)
	{
		if (ModEntry.Enabled)
		{
			Refresh(item);
			RefreshPackage(((GameItem)item).parentInventory);
			PitcherFilterAlert.Refresh(item);
			PitcherFilterAlert.RefreshOwner(((GameItem)item).parentInventory);
		}
	}

	internal static void RefreshAppearance(GameItemElement item)
	{
		if (ModEntry.Enabled)
		{
			if (Views.TryGetValue(item, out DurabilityAppearance value) && (Object)(object)value != (Object)null)
			{
				value.Refresh(readData: false);
			}
			PitcherFilterAlert.Refresh(item, readData: false);
		}
	}

	internal static void RefreshPackage(GameInventory? inventory)
	{
		if (!ModEntry.Enabled || !(inventory is GameGridInventory))
		{
			return;
		}
		GraphNodeStorage parent = inventory.parent;
		PixelWindow val = (PixelWindow)(object)((parent is PixelWindow) ? parent : null);
		if (val == null)
		{
			return;
		}
		foreach (GameItem parentItem in val.parentItems)
		{
			GameItemElement val2 = (GameItemElement)(object)((parentItem is GameItemElement) ? parentItem : null);
			if (val2 != null && ((GameItem)val2).contentWindow == val && DurabilityData.IsPackage((GameItem)(object)val2))
			{
				Refresh(val2);
			}
		}
	}

	internal static void RefreshFeature(ItemFeature feature)
	{
		if (ModEntry.Enabled && !(feature.identifier != "DURABILITY_TAG") && feature.parentItemUniqueId != 0 && !((Object)(object)EmporiumEntry.Instance == (Object)null))
		{
			GameItem parentItem = feature.GetParentItem();
			GameItemElement val = (GameItemElement)(object)((parentItem is GameItemElement) ? parentItem : null);
			if (val != null)
			{
				Refresh(val);
				PitcherFilterAlert.RefreshOwner(((GameItem)val).parentInventory);
			}
		}
	}

	internal static void AttachExisting()
	{
		if (!ModEntry.Enabled || (Object)(object)RenderHandler.current == (Object)null)
		{
			return;
		}
		TreeNodeRender[] array = Object.FindObjectsOfType<TreeNodeRender>(true);
		foreach (TreeNodeRender val in array)
		{
			PixelElement element = val.element;
			GameItemElement val2 = (GameItemElement)(object)((element is GameItemElement) ? element : null);
			if (val2 != null && (Object)(object)val == (Object)(object)val2.handler)
			{
				Refresh(val2);
				PitcherFilterAlert.Refresh(val2);
				continue;
			}
			PixelElement element2 = val.element;
			GameSlotInventory val3 = (GameSlotInventory)(object)((element2 is GameSlotInventory) ? element2 : null);
			if (val3 != null && (Object)(object)val == (Object)(object)val3.handler)
			{
				FilterSlotAppearance.Refresh(val3);
			}
		}
	}

	internal static void ApplySettings()
	{
		foreach (DurabilityAppearance value in Views.Values)
		{
			if ((Object)(object)value != (Object)null)
			{
				value.Restore();
			}
		}
		SpriteWearCache.Shared.ClearVariants();
		AttachExisting();
	}

	internal static void Remove(GameItemElement item)
	{
		if (Views.TryGetValue(item, out DurabilityAppearance value))
		{
			Views.Remove(item);
			if ((Object)(object)value != (Object)null)
			{
				value.Release();
			}
		}
	}

	internal static void Forget(GameItemElement item, DurabilityAppearance view)
	{
		if (Views.TryGetValue(item, out DurabilityAppearance value) && value == view)
		{
			Views.Remove(item);
		}
	}

	internal static void Clear()
	{
		List<DurabilityAppearance> list = new List<DurabilityAppearance>(Views.Values);
		Views.Clear();
		foreach (DurabilityAppearance item in list)
		{
			if ((Object)(object)item != (Object)null)
			{
				item.Release();
			}
		}
		PitcherFilterAlert.Clear();
		SpriteWearCache.Shared.Clear();
		FilterSlotAppearance.Clear();
	}
}
