using System;

public static class ClockArt
{
	private const int ClipRows = 5;

	private const int BodyW = 54;

	private const int BodyH = 23;

	private const int FootRows = 2;

	private const int DigitW = 5;

	private const int DigitH = 9;

	private const int IconLeft = 4;

	private const int DigitLeft = 17;

	private const int Slant = 4;

	private const int Depth = 4;

	private const int DepthUp = 2;

	private const int SrcW = 58;

	private const int SrcH = 30;

	private const int W1 = 68;

	private const int H1 = 32;

	public const int Scale = 2;

	public const int W = 136;

	public const int H = 64;

	private const int IconSize = 11;

	private static readonly uint Outline = Rgb(41, 34, 52);

	private static readonly uint OutlineSoft = Rgb(60, 49, 62);

	public static readonly uint Frame = Rgb(121, 116, 110);

	internal static readonly uint FrameHi = Rgb(136, 148, 138);

	internal static readonly uint FrameMid = Rgb(100, 83, 85);

	private static readonly uint Rim = Rgb(204, 119, 85);

	private static readonly uint Cream = Rgb(224, 208, 155);

	private static readonly uint RimSoft = Rgb(214, 160, 118);

	private static readonly uint TanSoft = Rgb(206, 178, 128);

	private static readonly uint SegGhost = Rgb(219, 202, 150);

	private static readonly uint SegOn = Rgb(92, 68, 70);

	private static readonly uint SegShadow = Rgb(204, 184, 134);

	private static readonly uint SunCore = Rgb(214, 96, 70);

	private static readonly uint IconHi = Rgb(236, 170, 110);

	private static readonly uint Shadow = 940838430u;

	private static readonly uint ShadowDark = 1478106148u;

	private static readonly uint LampOn = Rgb(232, 78, 62);

	public static readonly uint BackFill = Rgb(108, 96, 95);

	private static readonly uint Comb = Rgb(176, 66, 62);

	private static readonly uint Neck = Rgb(70, 66, 76);

	private static readonly uint Feather = Rgb(84, 78, 90);

	private static readonly uint FeatherDark = Rgb(44, 38, 48);

	private static readonly uint Tail = Rgb(52, 70, 62);

	private static readonly uint Leg = Rgb(120, 96, 80);

	private static readonly uint MoonWhite = Rgb(246, 238, 206);

	private static readonly int[] Digits = new int[10] { 63, 6, 91, 79, 102, 109, 125, 7, 127, 111 };

	private static readonly string[] Sun = new string[11]
	{
		".....C.....", ".C.......C.", "....RRR....", "...RYYRC...", "..RYYRRRC..", "C.RYRRRRC.C", "..RRRRRCC..", "...RRCCC...", "....CCC....", ".C.......C.",
		".....C....."
	};

	private static readonly string[] Moon = new string[9] { "..OOOOO..", ".OwwwwwO.", "OwwwwOO..", "OwwwO....", "OwwwO....", "OwwwO....", "OwwwwOO..", ".OwwwwwO.", "..OOOOO.." };

	private static readonly string[] Rooster = new string[11]
	{
		".......KK..", "......KNOR.", ".......NK..", "......NND..", "GG...BBND..", "GGG.BBBDD..", "GGBBBBDDD..", ".GBBDDDD...", ".G.DDDD....", "....L.L....",
		"...LL.LL..."
	};

	private static readonly string[] Calendar = new string[9] { ".O.....O.", "CCCCCCCCC", "CCCCCCCCC", "O.......O", "O.O.O.O.O", "O.......O", "O.O.O.R.O", "O.......O", "OOOOOOOOO" };

	private static readonly string[] AlarmClock = new string[9] { "RR..R..RR", "RYROOORYR", "..OwOwO..", ".OwwOwwO.", ".OOOOwwO.", ".OwwwwwO.", "..OwwwO..", "...OOO...", "..O...O.." };

	private static readonly uint[] SrcBuf = new uint[1740];

	private static readonly uint[] MoonBuf = new uint[1740];

	private static readonly bool[] BackBuf = new bool[1740];

	private static readonly bool[] WhiteBuf = new bool[2176];

	private static readonly uint[] Px1Buf = new uint[2176];

	private static readonly uint[] PxBuf = new uint[8704];

	internal static uint Rgb(int r, int g, int b)
	{
		return (uint)(-16777216 | (r << 16) | (g << 8) | b);
	}

	internal static uint Mix(uint a, uint b, float t)
	{
		Func<int, int> func = (int sh) => (int)((float)((a >> sh) & 0xFF) * (1f - t) + (float)((b >> sh) & 0xFF) * t);
		return (uint)(-16777216 | (func(16) << 16) | (func(8) << 8) | func(0));
	}

	private static string[] IconFor(int hour)
	{
		if (hour >= 5 && hour < 7)
		{
			return Rooster;
		}
		if (hour >= 7 && hour < 18)
		{
			return Sun;
		}
		return Moon;
	}

	public static uint[] Render(int hour, int minute, int second, int month, int day, bool hour12, bool secondsBar, bool showDate, ClockSpot spot, bool alarm = false)
	{
		uint[] src = Clear(SrcBuf);
		Action<int, int, uint> action = delegate(int x, int y, uint c)
		{
			if (x >= 0 && x < 58 && y >= 0 && y < 30)
			{
				src[y * 58 + x] = c;
			}
		};
		bool flag = second % 2 == 0;
		bool slanted = spot.Slanted;
		bool standing = spot.Standing;
		int num = 5;
		int num2 = 27;
		bool flag2 = spot.DepthSide > 0;
		bool[] back = Clear(BackBuf);
		int num3 = (slanted ? 4 : (flag2 ? spot.DepthSide : spot.DepthTop));
		for (int num4 = 1; num4 <= num3; num4++)
		{
			int num5 = num4;
			int num6 = -(num4 * 2 + 2) / 4;
			if (!slanted)
			{
				num5 = (flag2 ? num4 : 0);
				num6 = ((!flag2) ? (-num4) : 0);
			}
			for (int num7 = num; num7 <= num2; num7++)
			{
				for (int num8 = 0; num8 < 54; num8++)
				{
					if (Ring(num8, num7, 0, num, 53, num2) >= 0)
					{
						int num9 = num8 + num5;
						int num10 = num7 + num6;
						if (num9 >= 0 && num9 < 58 && num10 >= 0 && num10 < 30)
						{
							back[num10 * 58 + num9] = true;
						}
					}
				}
			}
		}
		Func<int, int, bool> func = (int x, int y) => x >= 0 && x < 58 && y >= 0 && y < 30 && back[y * 58 + x];
		for (int num7 = 0; num7 < 30; num7++)
		{
			for (int num8 = 0; num8 < 58; num8++)
			{
				if (!back[num7 * 58 + num8])
				{
					continue;
				}
				bool num11;
				if (!slanted && !flag2)
				{
					if (func(num8 + 1, num7) && func(num8 - 1, num7))
					{
						num11 = !func(num8, num7 - 1);
						goto IL_0212;
					}
				}
				else if (func(num8 + 1, num7) && func(num8, num7 + 1))
				{
					num11 = !func(num8, num7 - 1);
					goto IL_0212;
				}
				goto IL_0235;
				IL_0212:
				if (num11)
				{
					goto IL_0235;
				}
				int num12 = (int)(spot.Flush ? spot.Top : spot.Back);
				goto IL_023a;
				IL_0235:
				num12 = (int)OutlineSoft;
				goto IL_023a;
				IL_023a:
				uint arg = (uint)num12;
				action(num8, num7, arg);
			}
		}
		if (standing)
		{
			DrawFoot(action, 5, num2 + 1, spot);
			DrawFoot(action, 45, num2 + 1, spot);
		}
		else if (!spot.Flush)
		{
			DrawClip(action, 6, spot.PostCut);
			DrawClip(action, 44, spot.PostCut);
		}
		for (int num7 = num; num7 <= num2; num7++)
		{
			for (int num8 = 0; num8 < 54; num8++)
			{
				int num13 = Ring(num8, num7, 0, num, 53, num2);
				if (num13 < 0)
				{
					continue;
				}
				bool num14;
				if (num13 == 0)
				{
					if (!slanted)
					{
						if (!flag2)
						{
							if (spot.DepthTop > 0 && num7 <= num + 1 && num8 > 1)
							{
								num14 = num8 < 52;
								goto IL_036c;
							}
						}
						else if (num8 >= 52 && num7 > num + 1)
						{
							num14 = num7 < num2 - 1;
							goto IL_036c;
						}
					}
					else if (num8 > 1)
					{
						num14 = num7 < num2 - 1;
						goto IL_036c;
					}
					goto IL_0373;
				}
				uint arg = spot.Body;
				goto IL_0390;
				IL_036c:
				if (!num14)
				{
					goto IL_0373;
				}
				uint num15 = spot.Back;
				goto IL_0381;
				IL_0373:
				num15 = OutlineSoft;
				goto IL_0381;
				IL_0381:
				arg = num15;
				goto IL_0390;
				IL_0390:
				action(num8, num7, arg);
			}
		}
		action(2, num + 4, spot.Back);
		action(2, num + 5, spot.Back);
		int num16 = 3;
		int num17 = 50;
		int num18 = num + 3;
		int num19 = num18 + 15;
		for (int num7 = num18; num7 <= num19; num7++)
		{
			for (int num8 = num16; num8 <= num17; num8++)
			{
				int num13 = Ring(num8, num7, num16, num18, num17, num19);
				if (num13 >= 0)
				{
					action(num8, num7, num13 switch
					{
						0 => FrameMid, 
						1 => (num7 - num18 <= 2 || num8 - num16 <= 2) ? RimSoft : TanSoft, 
						_ => Cream, 
					});
				}
			}
		}
		int num20 = num16 + 4;
		int num21 = num16 + 17;
		int num22 = num18 + 2 + 1;
		int num23 = 4;
		int num24 = num21 + 10 + 3;
		int num25 = num21 + 10 + 6;
		int num26 = num25 + 10;
		if (alarm)
		{
			showDate = false;
		}
		string[] array = (alarm ? AlarmClock : (showDate ? Calendar : IconFor(hour)));
		int num27 = (11 - array.Length) / 2;
		int num28 = ((array == Rooster) ? 1 : 0);
		bool flag3 = array == Moon;
		uint[] moonLayer = ((flag3 || alarm) ? Clear(MoonBuf) : null);
		Action<int, int, uint> action2 = delegate(int x, int y, uint c)
		{
			if (x >= 0 && x < 58 && y >= 0 && y < 30)
			{
				moonLayer[y * 58 + x] = c;
			}
		};
		int num29 = VisiblePad(array);
		DrawIcon((flag3 || alarm) ? action2 : action, num20 + num29, num18 + 2 + num27 + num28, array);
		bool blank = false;
		int num30;
		int num31;
		if (showDate)
		{
			num30 = month;
			num31 = day;
		}
		else
		{
			num30 = hour;
			if (hour12)
			{
				num30 = ((hour % 12 == 0) ? 12 : (hour % 12));
				blank = num30 < 10;
			}
			num31 = minute;
		}
		DrawDigit(action, num21, num22, num30 / 10, blank);
		DrawDigit(action, num21 + 5 + 1, num22, num30 % 10, blank: false);
		DrawDigit(action, num25, num22, num31 / 10, blank: false);
		DrawDigit(action, num25 + 5 + 1, num22, num31 % 10, blank: false);
		if (showDate)
		{
			for (int num32 = 0; num32 < 9; num32++)
			{
				action(num24 + 1 - num32 * 3 / 9, num22 + num32, SegOn);
			}
		}
		else
		{
			uint arg2 = ((flag || alarm) ? SegOn : SegGhost);
			action(num24, num22 + num23 - 2, arg2);
			action(num24, num22 + num23 + 2, arg2);
		}
		if (secondsBar && !showDate)
		{
			int arg3 = num18 + 13;
			int num33 = num21;
			int num34 = num26;
			int num35 = (num34 - num33) / 2 + 1;
			int num36 = num35 * (second + 1) / 60;
			for (int num32 = 0; num32 < num35; num32++)
			{
				action(num33 + num32 * 2, arg3, (num32 < num36) ? SegOn : SegGhost);
			}
		}
		for (int num7 = num18 + 2; num7 < num19 - 1; num7++)
		{
			for (int num8 = num16 + 2; num8 < num17 - 1; num8++)
			{
				if (src[num7 * 58 + num8] == SegOn)
				{
					int num32 = (num7 + 1) * 58 + (num8 + 1);
					if (src[num32] == Cream || src[num32] == SegGhost)
					{
						src[num32] = SegShadow;
					}
				}
			}
		}
		int num37 = 47;
		int num38 = num + 1;
		uint arg4 = Mix(spot.Body, uint.MaxValue, 0.25f);
		for (int num32 = 0; num32 < 2; num32++)
		{
			action(num37 + num32, num38, flag ? LampOn : OutlineSoft);
			action(num37 + num32, num38 + 1, arg4);
		}
		action(num37 - 1, num38, spot.Mid);
		action(num37 + 2, num38, arg4);
		uint[] array2 = Clear(Px1Buf);
		if (standing)
		{
			int num39 = num2 + 2 + 1;
			for (int num8 = 1; num8 < 54; num8++)
			{
				array2[num39 * 68 + num8] = Shadow;
			}
			for (int num8 = 0; num8 < 51; num8++)
			{
				array2[(num39 - 1) * 68 + num8] = Shadow;
			}
		}
		for (int num40 = (standing ? 1 : 0); num40 < 2; num40++)
		{
			for (int num7 = 0; num7 < 30; num7++)
			{
				int num41 = Shear(num7, slanted);
				for (int num8 = 0; num8 < 58; num8++)
				{
					uint arg = src[num7 * 58 + num8];
					if (arg != 0)
					{
						int num9 = num8 + num41;
						int num10 = num7;
						if (num40 == 0)
						{
							num9 += spot.ShadowX;
							num10 += spot.ShadowY;
							arg = (spot.ShadowDark ? ShadowDark : Shadow);
						}
						if (num9 >= 0 && num9 < 68 && num10 >= 0 && num10 < 32)
						{
							array2[num10 * 68 + num9] = arg;
						}
					}
				}
			}
		}
		uint[] pxBuf = PxBuf;
		for (int num7 = 0; num7 < 64; num7++)
		{
			for (int num8 = 0; num8 < 136; num8++)
			{
				pxBuf[num7 * 136 + num8] = array2[num7 / 2 * 68 + num8 / 2];
			}
		}
		if (flag3)
		{
			bool[] white = Clear(WhiteBuf);
			for (int num7 = 0; num7 < 30; num7++)
			{
				for (int num8 = 0; num8 < 58; num8++)
				{
					if (moonLayer[num7 * 58 + num8] == MoonWhite)
					{
						white[num7 * 68 + num8 + Shear(num7, slanted)] = true;
					}
				}
			}
			Func<int, int, bool> func2 = (int x, int y) => x >= 0 && x < 68 && y >= 0 && y < 32 && white[y * 68 + x];
			for (int num7 = 0; num7 < 32; num7++)
			{
				for (int num8 = 0; num8 < 68; num8++)
				{
					uint arg = (func2(num8, num7) ? MoonWhite : ((func2(num8 - 1, num7) || func2(num8 + 1, num7) || func2(num8, num7 - 1) || func2(num8, num7 + 1)) ? SegOn : 0u));
					if (arg == 0)
					{
						continue;
					}
					int num9 = num8 * 2;
					int num10 = num7 * 2 + 1;
					for (int num42 = 0; num42 < 2; num42++)
					{
						for (int num32 = 0; num32 < 2; num32++)
						{
							if (num10 + num42 < 64)
							{
								pxBuf[(num10 + num42) * 136 + num9 + num32] = arg;
							}
						}
					}
				}
			}
		}
		if (alarm)
		{
			for (int num7 = 0; num7 < 30; num7++)
			{
				for (int num8 = 0; num8 < 58; num8++)
				{
					uint arg = moonLayer[num7 * 58 + num8];
					if (arg == 0)
					{
						continue;
					}
					int num9 = (num8 + Shear(num7, slanted)) * 2;
					int num10 = num7 * 2 + 1;
					for (int num42 = 0; num42 < 2; num42++)
					{
						for (int num32 = 0; num32 < 2; num32++)
						{
							if (num10 + num42 < 64 && num9 + num32 < 136)
							{
								pxBuf[(num10 + num42) * 136 + num9 + num32] = arg;
							}
						}
					}
				}
			}
		}
		return pxBuf;
	}

	private static T[] Clear<T>(T[] a)
	{
		Array.Clear(a, 0, a.Length);
		return a;
	}

	private static int VisiblePad(string[] icon)
	{
		int num = 11;
		int num2 = -1;
		foreach (string text in icon)
		{
			for (int j = 0; j < text.Length; j++)
			{
				if (text[j] != '.')
				{
					if (j < num)
					{
						num = j;
					}
					if (j > num2)
					{
						num2 = j;
					}
				}
			}
		}
		return (11 - (num2 - num + 1)) / 2 - num;
	}

	private static int Shear(int y, bool slanted)
	{
		return slanted ? (y / 4) : 0;
	}

	private static int Ring(int x, int y, int x0, int y0, int x1, int y1)
	{
		int num = Math.Min(x - x0, x1 - x);
		int num2 = Math.Min(y - y0, y1 - y);
		return Math.Min(Math.Min(num, num2), num + num2 - 2);
	}

	private static void DrawClip(Action<int, int, uint> set, int x, int cut)
	{
		for (int i = cut; i < 5; i++)
		{
			set(x, i, Outline);
			set(x + 1, i, FrameHi);
			set(x + 2, i, FrameMid);
			set(x + 3, i, Outline);
		}
		set(x + 1, 3, Outline);
	}

	private static void DrawFoot(Action<int, int, uint> set, int x, int y, ClockSpot spot)
	{
		set(x, y, Outline);
		set(x + 1, y, spot.Hi);
		set(x + 2, y, spot.Mid);
		set(x + 3, y, Outline);
		for (int i = -1; i <= 4; i++)
		{
			set(x + i, y + 1, Outline);
		}
	}

	private static void DrawIcon(Action<int, int, uint> set, int ox, int oy, string[] icon)
	{
		for (int i = 0; i < icon.Length; i++)
		{
			for (int j = 0; j < icon[i].Length; j++)
			{
				uint arg;
				switch (icon[i][j])
				{
				case 'O':
					arg = SegOn;
					break;
				case 'R':
					arg = Rim;
					break;
				case 'C':
					arg = SunCore;
					break;
				case 'Y':
					arg = IconHi;
					break;
				case 'K':
					arg = Comb;
					break;
				case 'N':
					arg = Neck;
					break;
				case 'B':
					arg = Feather;
					break;
				case 'D':
					arg = FeatherDark;
					break;
				case 'G':
					arg = Tail;
					break;
				case 'L':
					arg = Leg;
					break;
				case 'w':
					arg = MoonWhite;
					break;
				default:
					continue;
				}
				set(ox + j, oy + i, arg);
			}
		}
	}

	private static void DrawDigit(Action<int, int, uint> set, int ox, int oy, int n, bool blank)
	{
		int mask = ((!blank) ? Digits[n] : 0);
		int num = 4;
		int num2 = 8;
		int num3 = 4;
		Seg(set, mask, 0, ox + 1, oy, ox + num - 1, oy);
		Seg(set, mask, 1, ox + num, oy + 1, ox + num, oy + num3 - 1);
		Seg(set, mask, 2, ox + num, oy + num3 + 1, ox + num, oy + num2 - 1);
		Seg(set, mask, 3, ox + 1, oy + num2, ox + num - 1, oy + num2);
		Seg(set, mask, 4, ox, oy + num3 + 1, ox, oy + num2 - 1);
		Seg(set, mask, 5, ox, oy + 1, ox, oy + num3 - 1);
		Seg(set, mask, 6, ox + 1, oy + num3, ox + num - 1, oy + num3);
	}

	private static void Seg(Action<int, int, uint> set, int mask, int bit, int x0, int y0, int x1, int y1)
	{
		uint arg = (((mask & (1 << bit)) != 0) ? SegOn : SegGhost);
		for (int i = y0; i <= y1; i++)
		{
			for (int j = x0; j <= x1; j++)
			{
				set(j, i, arg);
			}
		}
	}
}
