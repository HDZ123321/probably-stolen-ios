using UnityEngine;
using UnityEngine.UI;

namespace ItemDurabilityBars;

public sealed class DurabilityAppearance : MonoBehaviour
{
	private sealed class SpriteLayer
	{
		private readonly Image image;

		private Sprite? original;

		private Sprite? applied;

		internal bool Visible
		{
			get
			{
				if ((Object)(object)image != (Object)null)
				{
					return ((Behaviour)image).isActiveAndEnabled;
				}
				return false;
			}
		}

		internal SpriteLayer(Image image)
		{
			this.image = image;
			original = image.sprite;
		}

		internal void Draw(bool worn, DurabilityData value, GridShape? shape, int brightness)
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
			if (!worn || shape == null)
			{
				Restore();
			}
			else
			{
				if (!Visible || (Object)(object)original == (Object)null)
				{
					return;
				}
				Sprite val = SpriteWearCache.Shared.Get(original, value.Current, value.Maximum, shape, brightness);
				if ((Object)(object)val == (Object)null)
				{
					Restore();
					return;
				}
				if ((Object)(object)image.sprite != (Object)(object)val)
				{
					image.sprite = val;
				}
				applied = (((Object)(object)val == (Object)(object)original) ? null : val);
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

	private GameItemElement? item;

	private SpriteLayer? normal;

	private SpriteLayer? preview;

	private DurabilityData data;

	private bool hasData;

	private bool readPending;

	internal void Initialize(GameItemElement value)
	{
		item = value;
		normal = new SpriteLayer(value.background.image);
		preview = new SpriteLayer(value.fakeBackground.image);
	}

	internal void Refresh(bool readData = true)
	{
		readPending |= readData;
		((Behaviour)this).enabled = true;
	}

	private void LateUpdate()
	{
		((Behaviour)this).enabled = false;
		if (item == null)
		{
			return;
		}
		if (!ModEntry.Enabled || item.IsDestroyed())
		{
			Release();
			return;
		}
		if (readPending)
		{
			readPending = false;
			hasData = DurabilityData.TryRead((GameItem)(object)item, out data);
		}
		bool worn = hasData && !((GameItem)item).isDebugMenu && data.Current < data.Maximum;
		int brightness = DisplaySettings.GetBrightness(((GameItem)item).identifier);
		normal?.Draw(worn, data, ((GameItem)item).modifiedShape, brightness);
		preview?.Draw(worn, data, (GridShape?)(object)item.tempShape, brightness);
	}

	internal void Restore()
	{
		normal?.Restore();
		preview?.Restore();
	}

	internal void Release()
	{
		((Behaviour)this).enabled = false;
		if (item != null)
		{
			OverlayManager.Forget(item, this);
		}
		normal?.Restore();
		preview?.Restore();
		normal = (preview = null);
		item = null;
		Object.Destroy((Object)(object)this);
	}

	private void OnDestroy()
	{
		if (item != null)
		{
			OverlayManager.Forget(item, this);
		}
		normal?.Restore();
		preview?.Restore();
	}
}
