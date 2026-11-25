using System;
using UnityEngine;

namespace ItemDurabilityBars;

internal sealed class WearPixels
{
	private const byte VisibleAlphaThreshold = 16;

	private readonly Color32[] original;

	private readonly int width;

	private readonly int minX;

	private readonly int maxX;

	private readonly int minY;

	private readonly int maxY;

	private readonly RectInt preservedArea;

	private readonly RectInt progressArea;

	private RectInt ProgressBounds
	{
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_003b: Unknown result type (might be due to invalid IL or missing references)
			RectInt val = progressArea;
			if (val.width <= 0)
			{
				return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
			}
			return progressArea;
		}
	}

	internal bool HasVisiblePixels
	{
		get
		{
			if (maxX >= minX)
			{
				return maxY >= minY;
			}
			return false;
		}
	}

	internal WearPixels(Color32[] pixels, int width, int height, RectInt preservedArea = default(RectInt), RectInt wearArea = default(RectInt), RectInt progressArea = default(RectInt))
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		if (width <= 0 || height <= 0 || pixels.Length != (long)width * (long)height)
		{
			throw new ArgumentException("Invalid sprite pixel dimensions.");
		}
		original = pixels;
		this.width = width;
		this.preservedArea = preservedArea;
		this.progressArea = progressArea;
		minX = width;
		minY = height;
		maxX = (maxY = -1);
		for (int i = 0; i < height; i++)
		{
			for (int j = 0; j < width; j++)
			{
				if (pixels[i * width + j].a >= 16 && (wearArea.width <= 0 || wearArea.Contains(new Vector2Int(j, i))))
				{
					minX = Math.Min(minX, j);
					maxX = Math.Max(maxX, j);
					minY = Math.Min(minY, i);
					maxY = Math.Max(maxY, i);
				}
			}
		}
	}

	internal int StepCount(int current, int maximum, WearDirection direction)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		if (!HasVisiblePixels || maximum <= 0)
		{
			return 0;
		}
		RectInt progressBounds = ProgressBounds;
		int num = ((direction == WearDirection.LeftToRight || direction == WearDirection.RightToLeft) ? progressBounds.width : progressBounds.height);
		int num2 = maximum - Math.Max(0, Math.Min(current, maximum));
		RectInt val = progressArea;
		if (val.width > 0)
		{
			int num3 = (int)(((long)num2 * (long)num + maximum / 2) / maximum);
			if (num2 <= 0 || current <= 0 || num <= 1)
			{
				return num3;
			}
			return Math.Max(1, Math.Min(num3, num - 1));
		}
		return (int)(((long)num2 * (long)num + maximum - 1) / maximum);
	}

	internal Color32[] Build(int steps, WearDirection direction, int brightness = 0)
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		Color32[] array = (Color32[])original.Clone();
		if (steps <= 0)
		{
			return array;
		}
		brightness = Math.Max(-100, Math.Min(brightness, 100));
		RectInt progressBounds = ProgressBounds;
		int num = ((direction == WearDirection.LeftToRight || direction == WearDirection.RightToLeft) ? progressBounds.width : progressBounds.height);
		for (int i = minY; i <= maxY; i++)
		{
			for (int j = minX; j <= maxX; j++)
			{
				int num2 = direction switch
				{
					WearDirection.LeftToRight => j - progressBounds.xMin, 
					WearDirection.RightToLeft => progressBounds.xMax - 1 - j, 
					WearDirection.BottomToTop => i - progressBounds.yMin, 
					_ => progressBounds.yMax - 1 - i, 
				};
				RectInt val = progressArea;
				if (val.width > 0)
				{
					num2 = Math.Max(0, Math.Min(num2, num - 1));
				}
				int num3 = i * width + j;
				Color32 val2 = original[num3];
				if (num2 < steps && val2.a >= 16)
				{
					val = preservedArea;
					if (!val.Contains(new Vector2Int(j, i)))
					{
						int num4 = Luminance(val2) * 3 / 5;
						byte b = (byte)((brightness <= 0) ? (num4 * (100 + brightness) / 100) : (num4 + (255 - num4) * brightness / 100));
						array[num3] = new Color32(b, b, b, val2.a);
					}
				}
			}
		}
		return array;
	}

	internal static WearDirection DirectionFor(GridShape shape, bool keepLevel = false)
	{
		int num = (shape.orientation % 4 + 4) % 4;
		WearDirection wearDirection = ((keepLevel || shape.globalWidth <= shape.globalHeight) ? (num switch
		{
			1 => WearDirection.RightToLeft, 
			2 => WearDirection.BottomToTop, 
			3 => WearDirection.LeftToRight, 
			_ => WearDirection.TopToBottom, 
		}) : (num switch
		{
			1 => WearDirection.TopToBottom, 
			2 => WearDirection.RightToLeft, 
			3 => WearDirection.BottomToTop, 
			_ => WearDirection.LeftToRight, 
		}));
		WearDirection wearDirection2 = wearDirection;
		if (shape.flipped)
		{
			switch (wearDirection2)
			{
			case WearDirection.LeftToRight:
				wearDirection2 = WearDirection.RightToLeft;
				break;
			case WearDirection.RightToLeft:
				wearDirection2 = WearDirection.LeftToRight;
				break;
			}
		}
		return wearDirection2;
	}

	private static int Luminance(Color32 pixel)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		return 77 * pixel.r + 150 * pixel.g + 29 * pixel.b + 128 >> 8;
	}
}
