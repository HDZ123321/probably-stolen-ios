using System;
using System.Collections.Generic;
using UnityEngine;

namespace ItemDurabilityBars;

internal static class FilterAlertArtwork
{
	private sealed class Entry
	{
		private readonly Sprite source;

		private readonly Color32[] pixels;

		private readonly Dictionary<int, Sprite> variants = new Dictionary<int, Sprite>();

		private bool failed;

		internal Entry(Sprite source, Color32[] pixels)
		{
			this.source = source;
			this.pixels = pixels;
		}

		internal Sprite? Get(int state)
		{
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			//IL_002b: Unknown result type (might be due to invalid IL or missing references)
			//IL_004d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0054: Unknown result type (might be due to invalid IL or missing references)
			//IL_005c: Expected O, but got Unknown
			//IL_008f: Unknown result type (might be due to invalid IL or missing references)
			//IL_009a: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
			if (failed)
			{
				return null;
			}
			if (variants.TryGetValue(state, out Sprite value))
			{
				return value;
			}
			Texture2D val = null;
			Sprite val2 = null;
			try
			{
				val = new Texture2D(48, 64, (TextureFormat)4, false)
				{
					name = ((Object)source).name + "_filter_" + state,
					filterMode = (FilterMode)0,
					wrapMode = (TextureWrapMode)1
				};
				val.SetPixels32(Build(pixels, 48, 64, state));
				val.Apply(false, false);
				val2 = Sprite.Create(val, new Rect(0f, 0f, 48f, 64f), new Vector2(source.pivot.x / 48f, source.pivot.y / 64f), source.pixelsPerUnit, 0u, (SpriteMeshType)0, source.border);
				((Object)val2).name = ((Object)val).name;
				variants.Add(state, val2);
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
					log.Warning((object)("Cannot draw pitcher filter status: " + ex.Message));
				}
				return null;
			}
		}

		internal void Dispose()
		{
			foreach (Sprite value in variants.Values)
			{
				Object.Destroy((Object)(object)value.texture);
				Object.Destroy((Object)(object)value);
			}
			variants.Clear();
		}
	}

	internal const int Width = 48;

	internal const int Height = 64;

	private static readonly Dictionary<Sprite, Entry?> Entries = new Dictionary<Sprite, Entry>();

	private static readonly (int X, int Y)[] Slot = CreateSlot();

	private static readonly HashSet<(int, int)> Fibers = new HashSet<(int, int)>
	{
		(15, 9),
		(16, 9),
		(21, 10),
		(22, 10),
		(14, 11),
		(18, 11),
		(19, 12),
		(22, 12)
	};

	private static readonly HashSet<(int, int)> Flecks = new HashSet<(int, int)>
	{
		(18, 9),
		(16, 11),
		(20, 11)
	};

	private static readonly (int Level, Color32 Color)[] LampStops = new(int, Color32)[5]
	{
		(100, C(94, 175, 77)),
		(75, C(155, 196, 70)),
		(50, C(211, 212, 73)),
		(25, C(227, 216, 85)),
		(1, C(232, 224, 103))
	};

	internal static Sprite? Get(Sprite source, int state)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		if (!Entries.TryGetValue(source, out Entry value))
		{
			try
			{
				if (((Object)source).name != "pitcher")
				{
					goto IL_004e;
				}
				Rect rect = source.rect;
				if (rect.width != 48f)
				{
					goto IL_004e;
				}
				rect = source.rect;
				if (rect.height != 64f)
				{
					goto IL_004e;
				}
				value = new Entry(source, SpriteWearCache.ReadPixels(source));
				goto end_IL_0012;
				IL_004e:
				value = null;
				end_IL_0012:;
			}
			catch (Exception ex)
			{
				value = null;
				ModLog? log = ModEntry.Log;
				if (log != null)
				{
					log.Warning((object)("Cannot read pitcher artwork: " + ex.Message));
				}
			}
			Entries[source] = value;
		}
		return value?.Get(state);
	}

	internal static Color32[] Build(Color32[] original, int width, int height, int state)
	{
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_0335: Unknown result type (might be due to invalid IL or missing references)
		//IL_034b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0361: Unknown result type (might be due to invalid IL or missing references)
		//IL_0377: Unknown result type (might be due to invalid IL or missing references)
		//IL_038d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0416: Unknown result type (might be due to invalid IL or missing references)
		//IL_041b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0420: Unknown result type (might be due to invalid IL or missing references)
		//IL_0425: Unknown result type (might be due to invalid IL or missing references)
		//IL_042f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0432: Unknown result type (might be due to invalid IL or missing references)
		//IL_0440: Unknown result type (might be due to invalid IL or missing references)
		//IL_0445: Unknown result type (might be due to invalid IL or missing references)
		//IL_044c: Unknown result type (might be due to invalid IL or missing references)
		//IL_044e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0455: Unknown result type (might be due to invalid IL or missing references)
		//IL_0457: Unknown result type (might be due to invalid IL or missing references)
		//IL_0462: Unknown result type (might be due to invalid IL or missing references)
		//IL_0467: Unknown result type (might be due to invalid IL or missing references)
		//IL_046e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0470: Unknown result type (might be due to invalid IL or missing references)
		//IL_047b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0480: Unknown result type (might be due to invalid IL or missing references)
		//IL_0487: Unknown result type (might be due to invalid IL or missing references)
		//IL_0489: Unknown result type (might be due to invalid IL or missing references)
		//IL_0494: Unknown result type (might be due to invalid IL or missing references)
		//IL_0499: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0405: Unknown result type (might be due to invalid IL or missing references)
		//IL_040a: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0283: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_030e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_026d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0257: Unknown result type (might be due to invalid IL or missing references)
		//IL_0236: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_0213: Unknown result type (might be due to invalid IL or missing references)
		//IL_01eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		if (width != 48 || height != 64 || original.Length != 3072 || state < -2 || state > 100)
		{
			throw new ArgumentException("Unsupported pitcher artwork or filter state.");
		}
		Color32[] result = (Color32[])original.Clone();
		Color32 cream = C(213, 210, 184);
		Row(7, 15, 22);
		Row(8, 13, 14);
		Row(8, 23, 24);
		Row(13, 13, 14);
		Row(13, 23, 24);
		Row(14, 15, 22);
		for (int i = 9; i <= 12; i++)
		{
			Put((i == 10 || i == 11) ? 11 : 12, i, cream);
			Put(25, i, cream);
		}
		int num = ((state > 0) ? Math.Max(1, (Slot.Length * state + 50) / 100) : 0);
		for (int j = 0; j < Slot.Length; j++)
		{
			(int, int) item = Slot[j];
			Color32 val;
			if (state == -1)
			{
				int num2 = ((item.Item1 >= 15 && item.Item1 <= 22) ? 8 : ((item.Item1 == 12) ? 10 : 9));
				val = ((item.Item2 == num2) ? C(53, 52, 59) : ((item.Item2 == Bottom(item.Item1)) ? C(107, 117, 113) : C(83, 95, 94)));
			}
			else
			{
				bool flag = Fibers.Contains(item);
				bool flag2 = Flecks.Contains(item);
				val = ((state != -2) ? ((j >= num) ? ((state != 0) ? (flag ? C(84, 105, 90) : (flag2 ? C(125, 142, 122) : C(107, 126, 109))) : (flag ? C(76, 96, 83) : (flag2 ? C(114, 132, 117) : C(98, 117, 103)))) : (flag ? C(159, 171, 137) : (flag2 ? C(199, 201, 167) : C(186, 190, 154)))) : (flag ? C(125, 139, 124) : (flag2 ? C(160, 167, 150) : C(146, 155, 144))));
				if (item.Item2 == Bottom(item.Item1))
				{
					val = Mix(val, C(75, 93, 79), 0.2);
				}
			}
			Put(item.Item1, item.Item2, val);
		}
		Put(34, 9, C(70, 81, 73));
		Put(35, 9, C(70, 81, 73));
		Put(36, 9, C(70, 81, 73));
		Put(33, 10, C(100, 112, 100));
		Put(37, 10, C(68, 82, 74));
		Color32[] array;
		if (state < 0)
		{
			array = (Color32[])(object)new Color32[6]
			{
				C(77, 101, 72),
				C(46, 72, 48),
				C(32, 53, 39),
				C(35, 56, 40),
				C(26, 45, 33),
				C(20, 37, 28)
			};
		}
		else
		{
			Color32 val2 = LampColor(state);
			Color32 b = C(0, 0, 0);
			array = (Color32[])(object)new Color32[6]
			{
				Mix(val2, cream, 0.38),
				val2,
				Mix(val2, b, 0.15),
				Mix(val2, b, 0.18),
				Mix(val2, b, 0.25),
				Mix(val2, b, 0.36)
			};
		}
		for (int k = 0; k < array.Length; k++)
		{
			Put(34 + k % 3, 10 + k / 3, array[k]);
		}
		return result;
		void Put(int x, int y, Color32 color)
		{
			//IL_0029: Unknown result type (might be due to invalid IL or missing references)
			//IL_002a: Unknown result type (might be due to invalid IL or missing references)
			int num3 = (63 - y) * 48 + x;
			color.a = original[num3].a;
			result[num3] = color;
		}
		void Row(int y, int left, int right)
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			for (int l = left; l <= right; l++)
			{
				Put(l, y, cream);
			}
		}
	}

	internal static Color32 LampColor(int state)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		if (state < 0)
		{
			return C(33, 54, 39);
		}
		if (state == 0)
		{
			return C(190, 71, 62);
		}
		state = Math.Min(100, state);
		for (int i = 0; i + 1 < LampStops.Length; i++)
		{
			if (state >= LampStops[i + 1].Level)
			{
				return Mix(LampStops[i].Color, LampStops[i + 1].Color, (double)(LampStops[i].Level - state) / (double)(LampStops[i].Level - LampStops[i + 1].Level));
			}
		}
		return LampStops[LampStops.Length - 1].Color;
	}

	private static int Bottom(int x)
	{
		if (x < 15 || x > 22)
		{
			if (x != 12)
			{
				return 12;
			}
			return 11;
		}
		return 13;
	}

	private static (int X, int Y)[] CreateSlot()
	{
		List<(int, int)> list = new List<(int, int)>();
		for (int i = 8; i <= 13; i++)
		{
			int num;
			switch (i)
			{
			default:
				num = 13;
				break;
			case 10:
			case 11:
				num = 12;
				break;
			case 8:
			case 13:
				num = 15;
				break;
			}
			int num2 = ((i == 8 || i == 13) ? 22 : 24);
			for (int j = num; j <= num2; j++)
			{
				list.Add((j, i));
			}
		}
		list.Sort(((int X, int Y) a, (int X, int Y) b) => (a.X * 20 + a.Y * 7).CompareTo(b.X * 20 + b.Y * 7));
		return list.ToArray();
	}

	private static Color32 C(int r, int g, int b)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		return new Color32((byte)r, (byte)g, (byte)b, byte.MaxValue);
	}

	private static Color32 Mix(Color32 a, Color32 b, double t)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		return C((int)Math.Round((double)(int)a.r * (1.0 - t) + (double)(int)b.r * t), (int)Math.Round((double)(int)a.g * (1.0 - t) + (double)(int)b.g * t), (int)Math.Round((double)(int)a.b * (1.0 - t) + (double)(int)b.b * t));
	}

	internal static void Clear()
	{
		foreach (Entry value in Entries.Values)
		{
			value?.Dispose();
		}
		Entries.Clear();
	}
}
