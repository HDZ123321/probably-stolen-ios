using System.IO;

public static class GlyphData
{
	private static GlyphFont _small;

	private static GlyphFont _big;

	public static GlyphFont Small
	{
		get
		{
			Load();
			return _small;
		}
	}

	public static GlyphFont Big
	{
		get
		{
			Load();
			return _big;
		}
	}

	private static void Load()
	{
		if (_small != null)
		{
			return;
		}
		using Stream input = ModResource.Open(typeof(GlyphData), "glyphs.bin");
		if (input == null)
		{
			// The clock is decorative; a missing glyph table should leave the alarm
			// window blank rather than throw from a property getter on every redraw.
			return;
		}
		using BinaryReader r = new BinaryReader(input);
		_small = Read(r);
		_big = Read(r);
	}

	private static GlyphFont Read(BinaryReader r)
	{
		int ascent = r.ReadInt16();
		int descent = r.ReadInt16();
		int num = r.ReadInt16();
		char[] array = new char[num];
		for (int i = 0; i < num; i++)
		{
			array[i] = (char)r.ReadUInt16();
		}
		short[] array2 = new short[num * 5];
		for (int i = 0; i < array2.Length; i++)
		{
			array2[i] = r.ReadInt16();
		}
		byte[] bits = r.ReadBytes(r.ReadInt32());
		return new GlyphFont(ascent, descent, new string(array), array2, bits);
	}
}
