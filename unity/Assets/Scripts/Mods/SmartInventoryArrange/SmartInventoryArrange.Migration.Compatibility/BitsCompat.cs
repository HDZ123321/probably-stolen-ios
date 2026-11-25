namespace SmartInventoryArrange.Migration.Compatibility;

internal static class BitsCompat
{
	internal static int PopCount(uint value)
	{
		value -= (value >> 1) & 0x55555555;
		value = (value & 0x33333333) + ((value >> 2) & 0x33333333);
		return (int)(((value + (value >> 4)) & 0xF0F0F0F) * 16843009 >> 24);
	}

	internal static int TrailingZeroCount(uint value)
	{
		if (value == 0)
		{
			return 32;
		}
		int num = 0;
		while ((value & 1) == 0)
		{
			num++;
			value >>= 1;
		}
		return num;
	}
}
