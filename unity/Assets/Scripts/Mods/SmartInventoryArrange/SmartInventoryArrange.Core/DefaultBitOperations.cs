namespace SmartInventoryArrange.Core;

internal static class DefaultBitOperations
{
	internal static int PopCount(ulong n)
	{
		n -= (n >> 1) & 0x5555555555555555L;
		n = (n & 0x3333333333333333L) + ((n >> 2) & 0x3333333333333333L);
		n = (n + (n >> 4)) & 0xF0F0F0F0F0F0F0FL;
		return (int)(n * 72340172838076673L >> 56);
	}

	internal static int LeadingZeroCount(ulong n)
	{
		if (n == 0L)
		{
			return 64;
		}
		int num = 0;
		if (n >> 32 == 0L)
		{
			num += 32;
			n <<= 32;
		}
		if (n >> 48 == 0L)
		{
			num += 16;
			n <<= 16;
		}
		if (n >> 56 == 0L)
		{
			num += 8;
			n <<= 8;
		}
		if (n >> 60 == 0L)
		{
			num += 4;
			n <<= 4;
		}
		if (n >> 62 == 0L)
		{
			num += 2;
			n <<= 2;
		}
		return num + (int)((n >> 63) ^ 1);
	}

	internal static int TrailingZeroCount(ulong n)
	{
		if (n != 0L)
		{
			return 63 - LeadingZeroCount(n & (0 - n));
		}
		return 64;
	}

	internal static int Log2(ulong n)
	{
		if (n != 0L)
		{
			return 63 - LeadingZeroCount(n);
		}
		return 0;
	}
}
