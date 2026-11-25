using System;
using System.Collections.Generic;
using UnityEngine;

namespace ItemDurabilityBars;

internal sealed class SpriteWearCache
{
	private sealed class Entry
	{
		private readonly Sprite source;

		private readonly WearPixels pixels;

		private readonly Dictionary<(WearDirection, int, int), Sprite> variants = new Dictionary<(WearDirection, int, int), Sprite>();

		private bool failed;

		internal Entry(Sprite source, Color32[] original)
		{
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_002d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0032: Unknown result type (might be due to invalid IL or missing references)
			//IL_004c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0059: Unknown result type (might be due to invalid IL or missing references)
			//IL_0066: Unknown result type (might be due to invalid IL or missing references)
			this.source = source;
			Rect rect = source.rect;
			int width = Mathf.RoundToInt(rect.width);
			rect = source.rect;
			int height = Mathf.RoundToInt(rect.height);
			pixels = new WearPixels(original, width, height, PreservedArea(((Object)source).name, width, height), WearArea(((Object)source).name, width, height), ProgressArea(((Object)source).name, width, height));
		}

		internal Sprite? Get(int current, int maximum, WearDirection direction, int brightness)
		{
			//IL_004b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0050: Unknown result type (might be due to invalid IL or missing references)
			//IL_0066: Unknown result type (might be due to invalid IL or missing references)
			//IL_006b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0081: Unknown result type (might be due to invalid IL or missing references)
			//IL_0086: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00bf: Expected O, but got Unknown
			//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
			//IL_010c: Unknown result type (might be due to invalid IL or missing references)
			//IL_011a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0132: Unknown result type (might be due to invalid IL or missing references)
			if (failed)
			{
				return null;
			}
			int num = pixels.StepCount(current, maximum, direction);
			if (num == 0)
			{
				return source;
			}
			(WearDirection, int, int) key = (direction, num, brightness);
			if (variants.TryGetValue(key, out Sprite value))
			{
				return value;
			}
			Texture2D val = null;
			Sprite val2 = null;
			try
			{
				Rect rect = source.rect;
				int num2 = Mathf.RoundToInt(rect.width);
				rect = source.rect;
				int num3 = Mathf.RoundToInt(rect.height);
				val = new Texture2D(num2, num3, (TextureFormat)4, false)
				{
					name = ((Object)source).name + "_durability",
					filterMode = ((Texture)source.texture).filterMode,
					wrapMode = (TextureWrapMode)1
				};
				val.SetPixels32(pixels.Build(num, direction, brightness));
				val.Apply(false, false);
				val2 = Sprite.Create(val, new Rect(0f, 0f, (float)num2, (float)num3), new Vector2(source.pivot.x / (float)num2, source.pivot.y / (float)num3), source.pixelsPerUnit, 0u, (SpriteMeshType)0, source.border);
				((Object)val2).name = ((Object)val).name;
				variants.Add(key, val2);
				return val2;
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
				failed = true;
				ModLog? log = ModEntry.Log;
				if (log != null)
				{
					log.Warning((object)("Cannot build durability appearance for '" + ((Object)source).name + "': " + ex.Message));
				}
				return null;
			}
		}

		internal void Dispose()
		{
			foreach (Sprite value in variants.Values)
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
			variants.Clear();
		}
	}

	internal static readonly SpriteWearCache Shared = new SpriteWearCache();

	private readonly Dictionary<Sprite, Entry?> entries = new Dictionary<Sprite, Entry>();

	internal Sprite? Get(Sprite source, int current, int maximum, WearDirection direction, int brightness = 0)
	{
		if ((Object)(object)source == (Object)null)
		{
			return null;
		}
		if (current >= maximum || maximum <= 0)
		{
			return source;
		}
		if (!entries.TryGetValue(source, out Entry value))
		{
			try
			{
				value = new Entry(source, ReadPixels(source));
			}
			catch (Exception ex)
			{
				ModLog? log = ModEntry.Log;
				if (log != null)
				{
					log.Warning((object)("Cannot recolor sprite '" + ((Object)source).name + "': " + ex.Message));
				}
				value = null;
			}
			entries[source] = value;
		}
		return value?.Get(current, maximum, direction, Math.Max(-100, Math.Min(brightness, 100)));
	}

	internal Sprite? Get(Sprite source, int current, int maximum, GridShape shape, int brightness = 0)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)source == (Object)null)
		{
			return null;
		}
		string name = ((Object)source).name;
		Rect rect = source.rect;
		int width = Mathf.RoundToInt(rect.width);
		rect = source.rect;
		RectInt val = WearArea(name, width, Mathf.RoundToInt(rect.height));
		return Get(source, current, maximum, WearPixels.DirectionFor(shape, val.width > 0), brightness);
	}

	internal void ClearVariants()
	{
		foreach (Entry value in entries.Values)
		{
			value?.Dispose();
		}
	}

	internal void Clear()
	{
		ClearVariants();
		entries.Clear();
	}

	internal static RectInt PreservedArea(string spriteName, int width, int height)
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		if (width == 48 && height == 32)
		{
			switch (spriteName)
			{
			case "turbo_booster_adv":
			case "turbo_booster_adv_charging":
			case "turbo_booster_adv_ready":
				return new RectInt(26, 22, 3, 3);
			}
		}
		return default(RectInt);
	}

	internal static RectInt WearArea(string spriteName, int width, int height)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		if (width != 16 || height != 32 || (!(spriteName == "red_serum") && !(spriteName == "green_serum")))
		{
			return default(RectInt);
		}
		return new RectInt(0, 0, 16, 16);
	}

	internal static RectInt ProgressArea(string spriteName, int width, int height)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		RectInt result = WearArea(spriteName, width, height);
		if (result.width <= 0)
		{
			result = default(RectInt);
			return result;
		}
		return new RectInt(4, 6, 8, 10);
	}

	internal static Color32[] ReadPixels(Sprite source)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Invalid comparison between Unknown and I4
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Expected O, but got Unknown
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Invalid comparison between Unknown and I4
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Invalid comparison between Unknown and I4
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Invalid comparison between Unknown and I4
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Invalid comparison between Unknown and I4
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Invalid comparison between Unknown and I4
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Invalid comparison between Unknown and I4
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Unknown result type (might be due to invalid IL or missing references)
		Texture2D texture = source.texture;
		Rect textureRect = source.textureRect;
		Vector2 textureRectOffset = source.textureRectOffset;
		Rect rect = source.rect;
		int num = Mathf.RoundToInt(rect.width);
		rect = source.rect;
		int num2 = Mathf.RoundToInt(rect.height);
		int num3 = Mathf.RoundToInt(textureRect.width);
		int num4 = Mathf.RoundToInt(textureRect.height);
		int num5 = Mathf.RoundToInt(textureRectOffset.x);
		int num6 = Mathf.RoundToInt(textureRectOffset.y);
		if (num <= 0 || num2 <= 0 || num3 <= 0 || num4 <= 0 || num5 < 0 || num6 < 0 || num5 + num3 > num || num6 + num4 > num2)
		{
			throw new InvalidOperationException("Unsupported sprite rectangle.");
		}
		SpritePackingRotation val = (SpritePackingRotation)(source.packed ? ((int)source.packingRotation) : 0);
		if ((int)val != 0 && (int)val != 1 && (int)val != 2 && (int)val != 3)
		{
			throw new InvalidOperationException("Unsupported atlas packing rotation.");
		}
		RenderTexture active = RenderTexture.active;
		RenderTexture val2 = null;
		Texture2D val3 = null;
		try
		{
			val2 = RenderTexture.GetTemporary(num3, num4, 0, (RenderTextureFormat)0);
			((Texture)val2).filterMode = (FilterMode)0;
			Graphics.Blit((Texture)(object)texture, val2, new Vector2(textureRect.width / (float)((Texture)texture).width, textureRect.height / (float)((Texture)texture).height), new Vector2(textureRect.x / (float)((Texture)texture).width, textureRect.y / (float)((Texture)texture).height));
			RenderTexture.active = val2;
			val3 = new Texture2D(num3, num4, (TextureFormat)4, false);
			val3.ReadPixels(new Rect(0f, 0f, (float)num3, (float)num4), 0, 0);
			Color32[] pixels = val3.GetPixels32();
			Color32[] array = (Color32[])(object)new Color32[num * num2];
			for (int i = 0; i < num4; i++)
			{
				for (int j = 0; j < num3; j++)
				{
					int num7 = (((int)val == 1 || (int)val == 3) ? (num3 - 1 - j) : j);
					int num8 = (((int)val == 2 || (int)val == 3) ? (num4 - 1 - i) : i);
					array[(i + num6) * num + j + num5] = pixels[num8 * num3 + num7];
				}
			}
			return array;
		}
		finally
		{
			RenderTexture.active = active;
			if ((Object)(object)val3 != (Object)null)
			{
				Object.Destroy((Object)(object)val3);
			}
			if ((Object)(object)val2 != (Object)null)
			{
				RenderTexture.ReleaseTemporary(val2);
			}
		}
	}
}
