using System;
using System.Collections.Generic;
using UnityEngine;

namespace BetterCashier;

internal static class TabletBottomBar
{
	private struct ArtKey(Sprite source, int targetWidth, bool hideBottom) : IEquatable<ArtKey>
	{
		public readonly Sprite Source = source;

		public readonly int TargetWidth = targetWidth;

		public readonly bool HideBottom = hideBottom;

		public bool Equals(ArtKey other)
		{
			if (Source == other.Source && TargetWidth == other.TargetWidth)
			{
				return HideBottom == other.HideBottom;
			}
			return false;
		}

		public override bool Equals(object obj)
		{
			if (obj is ArtKey)
			{
				return Equals((ArtKey)obj);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return ((((((Object)(object)Source != (Object)null) ? ((object)Source).GetHashCode() : 0) * 397) ^ TargetWidth) * 397) ^ (HideBottom ? 1 : 0);
		}
	}

	private const float RefYRatio = 0.89242053f;

	private const float CutYRatio = 0.93398535f;

	private const float HitThreshold = 0.05f;

	private static readonly Dictionary<ArtKey, Sprite> processedCache = new Dictionary<ArtKey, Sprite>();

	private static bool alphaSaved;

	private static float originalAlphaThreshold;

	internal static void ApplyArt(NegotiationTabletFrame tablet, Sprite vanillaSprite)
	{
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)tablet == (Object)null || (Object)(object)((TabletFrame)tablet).art == (Object)null || (Object)(object)vanillaSprite == (Object)null)
		{
			return;
		}
		if (!alphaSaved)
		{
			originalAlphaThreshold = ((TabletFrame)tablet).art.alphaHitTestMinimumThreshold;
			alphaSaved = true;
		}
		int num;
		Rect textureRect;
		if (!((Object)(object)tablet.artNormal != (Object)null))
		{
			num = 0;
		}
		else
		{
			textureRect = tablet.artNormal.textureRect;
			num = Mathf.RoundToInt(textureRect.width);
		}
		int num2 = num;
		textureRect = vanillaSprite.textureRect;
		int num3 = Mathf.RoundToInt(textureRect.width);
		bool flag = !ModSettings.ShowBottomBar;
		bool flag2 = num2 > num3 && num3 > 0;
		if (!flag && !flag2)
		{
			((TabletFrame)tablet).art.alphaHitTestMinimumThreshold = originalAlphaThreshold;
			if ((Object)(object)((TabletFrame)tablet).art.sprite != (Object)(object)vanillaSprite)
			{
				((TabletFrame)tablet).art.sprite = vanillaSprite;
			}
			return;
		}
		int targetWidth = Mathf.Max(num3, num2);
		Sprite processed = GetProcessed(vanillaSprite, targetWidth, flag);
		if ((Object)(object)processed != (Object)null)
		{
			if ((Object)(object)((TabletFrame)tablet).art.sprite != (Object)(object)processed)
			{
				((TabletFrame)tablet).art.sprite = processed;
			}
			((TabletFrame)tablet).art.alphaHitTestMinimumThreshold = 0.05f;
		}
		else
		{
			((TabletFrame)tablet).art.alphaHitTestMinimumThreshold = originalAlphaThreshold;
			if ((Object)(object)((TabletFrame)tablet).art.sprite != (Object)(object)vanillaSprite)
			{
				((TabletFrame)tablet).art.sprite = vanillaSprite;
			}
		}
	}

	private static Sprite GetProcessed(Sprite source, int targetWidth, bool hideBottom)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_0190: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Expected O, but got Unknown
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)source == (Object)null || (Object)(object)source.texture == (Object)null)
		{
			return null;
		}
		Rect textureRect = source.textureRect;
		int rx = Mathf.RoundToInt(textureRect.x);
		int ry = Mathf.RoundToInt(textureRect.y);
		int num = Mathf.RoundToInt(textureRect.width);
		int num2 = Mathf.RoundToInt(textureRect.height);
		if (num <= 0 || num2 <= 0)
		{
			return null;
		}
		int num3 = Mathf.Max(num, targetWidth);
		ArtKey key = new ArtKey(source, num3, hideBottom);
		if (processedCache.TryGetValue(key, out var value) && (Object)(object)value != (Object)null && (Object)(object)value.texture != (Object)null)
		{
			return value;
		}
		try
		{
			Color32[] array = ExtractPixels((Texture)(object)source.texture, rx, ry, num, num2);
			if (array == null || array.Length != num * num2)
			{
				return null;
			}
			Color32[] array2;
			if (num3 == num)
			{
				array2 = array;
			}
			else
			{
				array2 = (Color32[])(object)new Color32[num3 * num2];
				for (int i = 0; i < num2; i++)
				{
					int num4 = i * num;
					int num5 = i * num3;
					for (int j = 0; j < num; j++)
					{
						array2[num5 + j] = array[num4 + j];
					}
				}
			}
			if (hideBottom && !TrimBottomBar(array2, num3, num2))
			{
				return null;
			}
			Texture2D val = new Texture2D(num3, num2, (TextureFormat)4, false)
			{
				filterMode = ((Texture)source.texture).filterMode,
				wrapMode = (TextureWrapMode)1
			};
			val.SetPixels32(array2);
			val.Apply(false, false);
			Sprite val2 = Sprite.Create(val, new Rect(0f, 0f, (float)num3, (float)num2), new Vector2(0.5f, 0.5f), source.pixelsPerUnit, 0u, (SpriteMeshType)0, source.border);
			((Object)val2).name = ((Object)source).name + (hideBottom ? "_NoBottomBar" : "") + ((num3 > num) ? ("_Pad" + num3) : "");
			processedCache[key] = val2;
			ModLogger.Msg("收银台底图处理: " + ((Object)val2).name + " (" + num3 + "x" + num2 + ")");
			return val2;
		}
		catch (Exception ex)
		{
			ModLogger.Error("收银台底图处理失败: " + ex);
			return null;
		}
	}

	private static bool TrimBottomBar(Color32[] pixels, int stride, int h)
	{
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		int num = Mathf.Clamp(Mathf.RoundToInt((float)h * 0.89242053f), 0, h - 1);
		int num2 = Mathf.Clamp(Mathf.RoundToInt((float)h * 0.93398535f), num + 1, h - 1);
		int num3 = h - 1 - num;
		int num4 = h - 1 - num2;
		int num5 = -1;
		int num6 = -1;
		int num7 = num3 * stride;
		for (int i = 0; i < stride; i++)
		{
			if (pixels[num7 + i].a >= 128)
			{
				if (num5 < 0)
				{
					num5 = i;
				}
				num6 = i;
			}
		}
		if (num5 < 0 || num6 <= num5 + 10)
		{
			return false;
		}
		Color32 val = pixels[num7 + num5];
		Color32 val2 = default(Color32);
		val2 = new Color32((byte)0, (byte)0, (byte)0, (byte)0);
		for (int num8 = num3 - 1; num8 > num4; num8--)
		{
			int num9 = num8 * stride;
			for (int j = 0; j < stride; j++)
			{
				pixels[num9 + j] = ((j >= num5 && j <= num6) ? pixels[num7 + j] : val2);
			}
		}
		int num10 = num4 * stride;
		for (int k = 0; k < stride; k++)
		{
			pixels[num10 + k] = ((k >= num5 && k <= num6) ? val : val2);
		}
		for (int num11 = num4 - 1; num11 >= 0; num11--)
		{
			int num12 = num11 * stride;
			for (int l = 0; l < stride; l++)
			{
				pixels[num12 + l] = val2;
			}
		}
		return true;
	}

	private static Color32[] ExtractPixels(Texture srcTex, int rx, int ry, int w, int h)
	{
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Invalid comparison between Unknown and I4
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Expected O, but got Unknown
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = (Texture2D)(object)((srcTex is Texture2D) ? srcTex : null);
		if ((Object)(object)val != (Object)null && ((Texture)val).isReadable)
		{
			return ToColor32(val.GetPixels(rx, ry, w, h));
		}
		int width = srcTex.width;
		int height = srcTex.height;
		if (width <= 0 || height <= 0)
		{
			return null;
		}
		RenderTextureReadWrite val2 = (RenderTextureReadWrite)(((int)QualitySettings.activeColorSpace == 1) ? 2 : 0);
		RenderTexture temporary = RenderTexture.GetTemporary(width, height, 0, (RenderTextureFormat)0, val2);
		RenderTexture active = RenderTexture.active;
		Texture2D val3 = null;
		try
		{
			Graphics.Blit(srcTex, temporary);
			RenderTexture.active = temporary;
			val3 = new Texture2D(width, height, (TextureFormat)4, false);
			val3.ReadPixels(new Rect(0f, 0f, (float)width, (float)height), 0, 0, false);
			return ToColor32(val3.GetPixels(rx, ry, w, h));
		}
		finally
		{
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
			if ((Object)(object)val3 != (Object)null)
			{
				Object.Destroy((Object)(object)val3);
			}
		}
	}

	private static Color32[] ToColor32(Color[] source)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		if (source == null)
		{
			return null;
		}
		Color32[] array = (Color32[])(object)new Color32[source.Length];
		for (int i = 0; i < source.Length; i++)
		{
			array[i] = (Color32)(source[i]);
		}
		return array;
	}
}
