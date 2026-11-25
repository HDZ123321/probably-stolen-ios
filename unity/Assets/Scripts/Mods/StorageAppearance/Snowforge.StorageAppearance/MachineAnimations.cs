using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Snowforge.StorageAppearance;

internal static class MachineAnimations
{
	private sealed class AnimatedItem
	{
		internal readonly MachineAnimation Animation;

		internal bool Optimized;

		internal Sprite LastFrame;

		internal AnimatedItem(MachineAnimation animation, bool optimized)
		{
			Animation = animation;
			Optimized = optimized;
		}
	}

	private static readonly Dictionary<string, MachineAnimation> Clips = new Dictionary<string, MachineAnimation>();

	private static readonly Dictionary<GameItemElement, AnimatedItem> Items = new Dictionary<GameItemElement, AnimatedItem>();

	private static readonly List<GameItemElement> DestroyedItems = new List<GameItemElement>();

	internal static long Now => (long)(Time.unscaledTimeAsDouble * 1000.0);

	internal static MachineAnimation Get(LoadedMod mod, string name, Sprite still)
	{
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		if (Clips.TryGetValue(name, out var value))
		{
			return value;
		}
		if (!MachineAnimationFrames.Durations.TryGetValue(name, out var value2) || mod == null || !mod.Sprites.TryGetValue(name + "__frames", out var value3) || (Object)(object)value3 == (Object)null)
		{
			return null;
		}
		Texture2D texture = value3.texture;
		Rect rect = still.rect;
		int num = (int)rect.width;
		int num2 = (value2.Length + 8 - 1) / 8;
		if ((Object)(object)texture == (Object)null || ((Texture)texture).width != 8 * num || ((Texture)texture).height != num2 * num)
		{
			return null;
		}
		value = new MachineAnimation(texture, still, value2);
		Clips.Add(name, value);
		return value;
	}

	internal static void Track(GameItemElement item, MachineAnimation animation, bool optimized)
	{
		if (Items.TryGetValue(item, out var value) && value.Animation == animation)
		{
			value.Optimized |= optimized;
		}
		else
		{
			Items[item] = new AnimatedItem(animation, optimized);
		}
	}

	internal static void Forget(GameItemElement item)
	{
		Items.Remove(item);
	}

	internal static void Update()
	{
		if (!SkinCatalog.Active)
		{
			return;
		}
		long now = Now;
		foreach (KeyValuePair<GameItemElement, AnimatedItem> item in Items)
		{
			GameItemElement key = item.Key;
			if (key.IsDestroyed())
			{
				DestroyedItems.Add(key);
				continue;
			}
			AnimatedItem value = item.Value;
			Sprite val = value.Animation.FrameAt(now);
			if (value.Optimized)
			{
				if ((Object)(object)value.LastFrame != (Object)(object)val)
				{
					value.LastFrame = val;
					key.ApplyAnimationFrame(val);
				}
			}
			else
			{
				TreeNodeRender background = key.background;
				ShowFrame((background != null) ? background.image : null, val);
				TreeNodeRender fakeBackground = key.fakeBackground;
				ShowFrame((fakeBackground != null) ? fakeBackground.image : null, val);
			}
		}
		foreach (GameItemElement destroyedItem in DestroyedItems)
		{
			Items.Remove(destroyedItem);
		}
		DestroyedItems.Clear();
		AppearanceWindow.UpdateAnimationPreviews(now);
	}

	internal static void ShowFrame(Image image, Sprite frame)
	{
		if ((Object)(object)image != (Object)null && (Object)(object)image.sprite != (Object)(object)frame)
		{
			image.sprite = frame;
		}
	}

	internal static void Reset()
	{
		Items.Clear();
		DestroyedItems.Clear();
		foreach (MachineAnimation value in Clips.Values)
		{
			value.Release();
		}
		Clips.Clear();
	}
}
