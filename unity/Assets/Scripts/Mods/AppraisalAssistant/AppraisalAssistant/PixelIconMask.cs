using System;

namespace AppraisalAssistant;

internal sealed class PixelIconMask
{
	internal int Width { get; }

	internal int Height { get; }

	internal byte[] Alpha { get; }

	private PixelIconMask(int width, int height, byte[] alpha)
	{
		Width = width;
		Height = height;
		Alpha = alpha;
	}

	internal static PixelIconMask FromRows(string[] rows)
	{
		if (rows == null || rows.Length == 0 || rows.Length > 64 || rows[0] == null || rows[0].Length == 0 || rows[0].Length > 64)
		{
			throw new ArgumentException("Invalid pixel icon");
		}
		int length = rows[0].Length;
		byte[] array = new byte[length * rows.Length];
		for (int i = 0; i < rows.Length; i++)
		{
			if (rows[i] == null || rows[i].Length != length)
			{
				throw new ArgumentException("Unequal icon rows");
			}
			for (int j = 0; j < length; j++)
			{
				char c = rows[i][j];
				if (c != '0' && c != '1')
				{
					throw new ArgumentException("Invalid icon pixel");
				}
				array[(rows.Length - 1 - i) * length + j] = (byte)((c == '1') ? byte.MaxValue : 0);
			}
		}
		return new PixelIconMask(length, rows.Length, array);
	}
}
