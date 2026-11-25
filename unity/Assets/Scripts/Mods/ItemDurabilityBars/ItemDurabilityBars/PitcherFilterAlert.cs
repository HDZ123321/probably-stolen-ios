using System;
using UnityEngine;
using UnityEngine.UI;

namespace ItemDurabilityBars;

public sealed class PitcherFilterAlert : MonoBehaviour
{
	private sealed class SpriteLayer
	{
		private readonly Image image;

		private Sprite? original;

		private Sprite? applied;

		internal SpriteLayer(Image image)
		{
			this.image = image;
		}

		internal void Draw(int? state)
		{
			if ((Object)(object)image == (Object)null)
			{
				return;
			}
			if ((Object)(object)applied == (Object)null || (Object)(object)image.sprite != (Object)(object)applied)
			{
				original = image.sprite;
				applied = null;
			}
			if (!state.HasValue)
			{
				Restore();
			}
			else if (((Behaviour)image).enabled && !((Object)(object)original == (Object)null))
			{
				Sprite val = FilterAlertArtwork.Get(original, state.Value);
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

		internal void Restore()
		{
			if ((Object)(object)image != (Object)null && (Object)(object)applied != (Object)null && (Object)(object)image.sprite == (Object)(object)applied)
			{
				image.sprite = original;
			}
			applied = null;
		}
	}

	internal const int Missing = -1;

	internal const int Unknown = -2;

	private GameItemElement? item;

	private SpriteLayer? normal;

	private SpriteLayer? preview;

	private int? state;

	private bool readPending;

	internal static void Refresh(GameItemElement item, bool readData = true)
	{
		if (!ModEntry.Enabled || ((GameItem)item).identifier != "water_pitcher" || item.IsDestroyed() || (Object)(object)item.handler == (Object)null || (Object)(object)item.background == (Object)null || (Object)(object)item.fakeBackground == (Object)null)
		{
			return;
		}
		PitcherFilterAlert pitcherFilterAlert = ((Component)item.handler).GetComponent<PitcherFilterAlert>();
		if (!DisplaySettings.ShowPitcherFilterStatus)
		{
			if ((Object)(object)pitcherFilterAlert != (Object)null)
			{
				pitcherFilterAlert.Release();
			}
			return;
		}
		if ((Object)(object)pitcherFilterAlert == (Object)null)
		{
			if (!readData || ((GameItem)item).isDebugMenu)
			{
				return;
			}
			pitcherFilterAlert = ((Component)item.handler).gameObject.AddComponent<PitcherFilterAlert>();
			pitcherFilterAlert.item = item;
			pitcherFilterAlert.normal = new SpriteLayer(item.background.image);
			pitcherFilterAlert.preview = new SpriteLayer(item.fakeBackground.image);
		}
		pitcherFilterAlert.readPending |= readData;
		((Behaviour)pitcherFilterAlert).enabled = true;
	}

	internal static void RefreshOwner(GameInventory? inventory)
	{
		if (!ModEntry.Enabled || !(inventory is GameSlotInventory))
		{
			return;
		}
		GraphNodeStorage parent = inventory.parent;
		PixelWindow val = (PixelWindow)(object)((parent is PixelWindow) ? parent : null);
		if (val == null || (object)val.childElement != inventory)
		{
			return;
		}
		foreach (GameItem parentItem in val.parentItems)
		{
			GameItemElement val2 = (GameItemElement)(object)((parentItem is GameItemElement) ? parentItem : null);
			if (val2 != null && ((GameItem)val2).contentWindow == val)
			{
				Refresh(val2);
			}
		}
	}

	internal static int? ReadState(GameItem pitcher)
	{
		if (DisplaySettings.ShowPitcherFilterStatus && !(pitcher.identifier != "water_pitcher"))
		{
			PixelWindow contentWindow = pitcher.contentWindow;
			PixelElement obj = ((contentWindow != null) ? contentWindow.childElement : null);
			GameSlotInventory val = (GameSlotInventory)(object)((obj is GameSlotInventory) ? obj : null);
			if (val != null)
			{
				GameItem childItem = val.childItem;
				if (childItem == null)
				{
					return -1;
				}
				TagSystem modifiedState = childItem.modifiedState;
				if (((modifiedState != null) ? modifiedState.dict : null) == null || !childItem.modifiedState.dict.TryGetValue("WATER_FILTER", out var value) || value == null || !value.IsEnabled())
				{
					return null;
				}
				if (!DurabilityData.TryReadDurability(childItem, out var data))
				{
					return -2;
				}
				return (data.Current != 0) ? Math.Max(1, (int)((long)data.Current * 100L / data.Maximum)) : 0;
			}
		}
		return null;
	}

	private void LateUpdate()
	{
		((Behaviour)this).enabled = false;
		if (item == null)
		{
			return;
		}
		if (!ModEntry.Enabled || !DisplaySettings.ShowPitcherFilterStatus || item.IsDestroyed())
		{
			Release();
			return;
		}
		if (readPending)
		{
			readPending = false;
			state = (((GameItem)item).isDebugMenu ? ((int?)null) : ReadState((GameItem)(object)item));
		}
		normal?.Draw(state);
		preview?.Draw(state);
	}

	internal static void Clear()
	{
		PitcherFilterAlert[] array = Object.FindObjectsOfType<PitcherFilterAlert>(true);
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Release();
		}
		FilterAlertArtwork.Clear();
	}

	private void Release()
	{
		((Behaviour)this).enabled = false;
		RestoreLayers();
		item = null;
		Object.Destroy((Object)(object)this);
	}

	private void OnDestroy()
	{
		RestoreLayers();
	}

	private void RestoreLayers()
	{
		normal?.Restore();
		preview?.Restore();
		normal = (preview = null);
	}
}
