public sealed class GlyphFont
{
	public readonly int Ascent;

	public readonly int Descent;

	private readonly string _chars;

	private readonly short[] _info;

	private readonly byte[] _bits;

	private readonly int[] _offset;

	public GlyphFont(int ascent, int descent, string chars, short[] info, byte[] bits)
	{
		Ascent = ascent;
		Descent = descent;
		_chars = chars;
		_info = info;
		_bits = bits;
		_offset = new int[chars.Length];
		int num = 0;
		for (int i = 0; i < chars.Length; i++)
		{
			_offset[i] = num;
			num += (info[i * 5 + 3] + 1) / 2 * info[i * 5 + 4];
		}
	}

	private int Index(char c)
	{
		int num = _chars.IndexOf(c);
		return (num >= 0) ? num : _chars.IndexOf('?');
	}

	public int Length64(string s)
	{
		int num = 0;
		foreach (char c in s)
		{
			int num2 = Index(c);
			if (num2 >= 0)
			{
				num += _info[num2 * 5];
			}
		}
		return num;
	}

	public void Draw(uint[] buf, int bw, int bh, string s, int pen64, int baseline, uint color)
	{
		foreach (char c in s)
		{
			int num = Index(c);
			if (num < 0)
			{
				continue;
			}
			int num2 = (pen64 + 32 >> 6) + _info[num * 5 + 1];
			int num3 = baseline + _info[num * 5 + 2];
			int num4 = _info[num * 5 + 3];
			int num5 = _info[num * 5 + 4];
			int num6 = (num4 + 1) / 2;
			int num7 = _offset[num];
			for (int j = 0; j < num5; j++)
			{
				for (int k = 0; k < num4; k++)
				{
					int num8 = _bits[num7 + j * num6 + (k >> 1)];
					int num9 = (((k & 1) == 0) ? (num8 >> 4) : (num8 & 0xF));
					if (num9 != 0)
					{
						int num10 = num2 + k;
						int num11 = num3 + j;
						if (num10 >= 0 && num11 >= 0 && num10 < bw && num11 < bh)
						{
							int num12 = num11 * bw + num10;
							buf[num12] = Blend(buf[num12], color, num9);
						}
					}
				}
			}
			pen64 += _info[num * 5];
		}
	}

	private static uint Blend(uint dst, uint src, int a)
	{
		if (a >= 15)
		{
			return src;
		}
		int num = (int)(((dst >> 16) & 0xFF) * (15 - a) + ((src >> 16) & 0xFF) * a + 7) / 15;
		int num2 = (int)(((dst >> 8) & 0xFF) * (15 - a) + ((src >> 8) & 0xFF) * a + 7) / 15;
		int num3 = (int)((dst & 0xFF) * (15 - a) + (src & 0xFF) * a + 7) / 15;
		return (uint)(-16777216 | (num << 16) | (num2 << 8) | num3);
	}
}
