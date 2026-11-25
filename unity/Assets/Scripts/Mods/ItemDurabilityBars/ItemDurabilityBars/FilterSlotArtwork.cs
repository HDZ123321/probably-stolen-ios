using System;
using System.Collections.Generic;
using UnityEngine;

namespace ItemDurabilityBars;

internal static class FilterSlotArtwork
{
	private static readonly Dictionary<Sprite, Sprite?> Outlines = new Dictionary<Sprite, Sprite>();

	internal static bool IsOutline(Sprite sprite)
	{
		return Outlines.ContainsValue(sprite);
	}

	internal static Sprite? Get(Sprite source)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Expected O, but got Unknown
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		if (Outlines.TryGetValue(source, out Sprite value))
		{
			return value;
		}
		Texture2D val = null;
		Sprite val2 = null;
		try
		{
			Rect rect = source.rect;
			int num = Mathf.RoundToInt(rect.width);
			rect = source.rect;
			int num2 = Mathf.RoundToInt(rect.height);
			val = new Texture2D(num, num2, (TextureFormat)4, false)
			{
				name = ((Object)source).name + "_empty_slot",
				filterMode = ((Texture)source.texture).filterMode,
				wrapMode = (TextureWrapMode)1
			};
			val.SetPixels32(BuildOutline(SpriteWearCache.ReadPixels(source), num, num2));
			val.Apply(false, false);
			val2 = Sprite.Create(val, new Rect(0f, 0f, (float)num, (float)num2), new Vector2(source.pivot.x / (float)num, source.pivot.y / (float)num2), source.pixelsPerUnit, 0u, (SpriteMeshType)0, source.border);
			((Object)val2).name = ((Object)val).name;
		}
		catch (Exception ex)
		{
			if ((Object)(object)val2 != (Object)null)
			{
				Object.Destroy((Object)(object)val2);
			}
			if ((Object)(object)val != (Object)null)
			{
				Object.Destroy((Object)(object)val);
			}
			val2 = null;
			ModLog? log = ModEntry.Log;
			if (log != null)
			{
				log.Warning((object)("Cannot build filter slot outline: " + ex.Message));
			}
		}
		Outlines.Add(source, val2);
		return val2;
	}

	internal static Color32[] BuildOutline(Color32[] pixels, int width, int height)
	{
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		if (width <= 0 || height <= 0 || pixels.Length != (long)width * (long)height)
		{
			throw new ArgumentException("Invalid sprite pixel dimensions.");
		}
		Color32[] array = (Color32[])(object)new Color32[pixels.Length];
		for (int i = 0; i < height; i++)
		{
			for (int j = 0; j < width; j++)
			{
				int num = i * width + j;
				if (pixels[num].a >= 16 && (j <= 0 || j + 1 >= width || i <= 0 || i + 1 >= height || pixels[num - 1].a < 16 || pixels[num + 1].a < 16 || pixels[num - width].a < 16 || pixels[num + width].a < 16))
				{
					array[num] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, pixels[num].a);
				}
			}
		}
		return array;
	}

	internal static void Clear()
	{
		foreach (Sprite value in Outlines.Values)
		{
			if (!((Object)(object)value == (Object)null))
			{
				Texture2D texture = value.texture;
				Object.Destroy((Object)(object)value);
				if ((Object)(object)texture != (Object)null)
				{
					Object.Destroy((Object)(object)texture);
				}
			}
		}
		Outlines.Clear();
	}
}
