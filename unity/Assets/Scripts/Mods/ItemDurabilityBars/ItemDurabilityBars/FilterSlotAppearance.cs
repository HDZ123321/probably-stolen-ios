using UnityEngine;
using UnityEngine.UI;

namespace ItemDurabilityBars;

public sealed class FilterSlotAppearance : MonoBehaviour
{
	private Image? image;

	private Sprite? original;

	private Sprite? applied;

	internal static void Refresh(GameSlotInventory slot)
	{
		if (!ModEntry.Enabled || (Object)(object)slot.handler == (Object)null || (Object)(object)slot.backgroundImage == (Object)null)
		{
			return;
		}
		Image val = slot.backgroundImage.image;
		FilterSlotAppearance filterSlotAppearance = ((Component)slot.handler).GetComponent<FilterSlotAppearance>();
		if ((Object)(object)val == (Object)null || (Object)(object)val.sprite == (Object)null || (!FilterSlotArtwork.IsOutline(val.sprite) && (((Object)val.sprite).name != "water_filter" || (Object)(object)val.sprite != (Object)(object)RenderHandler.TryLoadFromAtlas("Items/items_amenities", "water_filter"))))
		{
			if ((Object)(object)filterSlotAppearance != (Object)null)
			{
				filterSlotAppearance.Restore();
			}
			return;
		}
		if ((Object)(object)filterSlotAppearance == (Object)null)
		{
			filterSlotAppearance = ((Component)slot.handler).gameObject.AddComponent<FilterSlotAppearance>();
		}
		filterSlotAppearance.Apply(val);
	}

	private void Apply(Image target)
	{
		((Behaviour)this).enabled = false;
		if ((Object)(object)image != (Object)(object)target)
		{
			Restore();
			image = target;
		}
		if ((Object)(object)applied == (Object)null || (Object)(object)image.sprite != (Object)(object)applied)
		{
			original = image.sprite;
			applied = null;
		}
		if (!((Object)(object)original == (Object)null))
		{
			Sprite val = FilterSlotArtwork.Get(original);
			if ((Object)(object)val == (Object)null)
			{
				Restore();
			}
			else
			{
				image.sprite = (applied = val);
			}
		}
	}

	internal static void Clear()
	{
		FilterSlotAppearance[] array = Object.FindObjectsOfType<FilterSlotAppearance>(true);
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Release();
		}
		FilterSlotArtwork.Clear();
	}

	private void Release()
	{
		Restore();
		Object.Destroy((Object)(object)this);
	}

	private void Restore()
	{
		if ((Object)(object)image != (Object)null && (Object)(object)applied != (Object)null && (Object)(object)image.sprite == (Object)(object)applied)
		{
			image.sprite = original;
		}
		image = null;
		original = (applied = null);
	}

	private void OnDestroy()
	{
		Restore();
	}
}
