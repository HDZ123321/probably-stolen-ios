using System;
using System.Collections.Generic;

namespace ClientDemandHighlight.Extensions.DemandLine;

internal static class ShapeOutline
{
	internal readonly struct Mask
	{
		internal readonly object? Shape;

		internal readonly int W;

		internal readonly int H;

		internal readonly bool[] Cells;

		internal bool Usable
		{
			get
			{
				if (W > 0 && H > 0)
				{
					return Cells.Length == W * H;
				}
				return false;
			}
		}

		internal Mask(object? shape, int w, int h, bool[] cells)
		{
			Shape = shape;
			W = w;
			H = h;
			Cells = cells;
		}
	}

	private const int MaskCacheCap = 512;

	private static readonly Dictionary<object, Mask> MaskCache = new Dictionary<object, Mask>();

	internal static readonly Mask Unusable = new Mask(null, 0, 0, Array.Empty<bool>());

	internal static void Clear()
	{
		MaskCache.Clear();
	}

	internal static Mask GetMask(object elementKey, GridShape? shape)
	{
		if (elementKey == null || shape == null)
		{
			return Unusable;
		}
		if (MaskCache.TryGetValue(elementKey, out var value) && value.Shape == shape)
		{
			return value;
		}
		Mask mask = ReadMask(shape);
		if (MaskCache.Count >= 512)
		{
			MaskCache.Clear();
		}
		MaskCache[elementKey] = mask;
		return mask;
	}

	private static Mask ReadMask(GridShape shape)
	{
		try
		{
			int width;
			int height;
			try
			{
				width = shape.width;
				height = shape.height;
			}
			catch
			{
				return Unusable;
			}
			if (width <= 0 || height <= 0 || width > 64 || height > 64)
			{
				return Unusable;
			}
			bool[] array = new bool[width * height];
			for (int i = 0; i < height; i++)
			{
				for (int j = 0; j < width; j++)
				{
					byte local;
					try
					{
						local = shape.GetLocal(j, i);
					}
					catch
					{
						return Unusable;
					}
					array[i * width + j] = local != 0;
				}
			}
			return new Mask(shape, width, height, array);
		}
		catch
		{
			return Unusable;
		}
	}
}
