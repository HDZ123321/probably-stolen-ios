using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace SmartInventoryArrange.Core.RowBandPacking;

internal sealed class Search
{
	private const int BeamWidth = 20;

	private const int PairLimitPerSize = 5;

	private readonly Input input;

	private readonly int expansionLimit;

	private readonly CancellationToken cancellation;

	private readonly int W;

	private readonly int H;

	private readonly int cap;

	private readonly Item[] items;

	private readonly string[] names;

	private readonly int[][] groups;

	private readonly int[] kind;

	private readonly int[][] widths;

	private readonly int[][] heights;

	private readonly int[] areas;

	private readonly ulong all;

	private readonly ulong[] blocked;

	private readonly int[,] rightPrefix;

	private readonly ulong[,] fits;

	private readonly ulong allKinds;

	private readonly List<Tile> singles = new List<Tile>();

	private readonly List<Tile> tiles = new List<Tile>();

	private int serial;

	private int expanded;

	private Winner? best;

	public Search(Input p, int expansionLimit, CancellationToken cancellation)
	{
		if (expansionLimit < 0)
		{
			throw new ArgumentOutOfRangeException("expansionLimit");
		}
		this.expansionLimit = expansionLimit;
		this.cancellation = cancellation;
		Check();
		input = p;
		W = p.Width;
		H = p.Height;
		cap = p.Cap;
		items = p.Items;
		if (W < 1 || W > 63 || H < 1 || H > 63 || cap > H)
		{
			throw new ArgumentException("Unsupported row-band dimensions");
		}
		names = items.Select((Item i) => i.Kind).Distinct<string>(StringComparer.Ordinal).OrderBy<string, string>((string s) => s, StringComparer.Ordinal)
			.ToArray();
		if (names.Length > 63)
		{
			throw new ArgumentException("Too many groups for row-band packing");
		}
		kind = items.Select((Item i) => Array.IndexOf(names, i.Kind)).ToArray();
		groups = names.Select((string _, int i) => (from j in Enumerable.Range(0, items.Length)
			where kind[j] == i
			select j).ToArray()).ToArray();
		widths = items.Select((Item i) => i.Poses.Select((Pose o) => o.W).ToArray()).ToArray();
		heights = items.Select((Item i) => i.Poses.Select((Pose o) => o.H).ToArray()).ToArray();
		areas = items.Select((Item i) => i.Poses[0].Cells.Length).ToArray();
		all = (ulong)((1L << W) - 1);
		allKinds = (ulong)((1L << names.Length) - 1);
		fits = new ulong[W + 1, cap + 1];
		blocked = new ulong[H];
		int[][] disabled = p.Disabled;
		foreach (int[] array in disabled)
		{
			blocked[array[1]] |= (ulong)(1L << array[0]);
		}
		rightPrefix = new int[cap + 1, W + 1];
		for (int num2 = 0; num2 < cap; num2++)
		{
			for (int num3 = 0; num3 <= W; num3++)
			{
				rightPrefix[num2 + 1, num3] = rightPrefix[num2, num3] + DefaultBitOperations.PopCount((all & ~blocked[num2]) >> num3);
			}
		}
	}

	public Winner? Run()
	{
		Check();
		BuildTiles();
		foreach (Tile single in singles)
		{
			fits[single.W, single.H] |= single.Kinds;
		}
		for (int i = 1; i <= W; i++)
		{
			for (int j = 1; j <= cap; j++)
			{
				fits[i, j] |= fits[i - 1, j] | fits[i, j - 1];
			}
		}
		int total = areas.Sum();
		if (groups.Length == 0)
		{
			throw new ArgumentException("Cohort is not empty");
		}
		if (!names.Where((string _, int num3) => !singles.Any((Tile s) => s.Kinds == (ulong)(1L << num3))).Any())
		{
			List<State>[] array = (from _ in Enumerable.Range(0, groups.Length)
				select new List<State>()).ToArray();
			int num = 0;
			array[0].Add(new State());
			for (int num2 = 0; num2 < array.Length; num2++)
			{
				foreach (State item in array[num2])
				{
					foreach (Tile tile in tiles)
					{
						if ((++num & 0x1F) == 0)
						{
							Check();
						}
						if ((item.Used & tile.Kinds) != 0L || item.Unlock + tile.Unlock > input.RefUnlock)
						{
							continue;
						}
						if (item.EndX > 0)
						{
							if (expanded == expansionLimit)
							{
								Check();
								return null;
							}
							Try(item, tile, start: false, total, array);
						}
						if (expanded == expansionLimit)
						{
							Check();
							return null;
						}
						Try(item, tile, start: true, total, array);
					}
				}
			}
		}
		Check();
		return best;
	}

	private void Check()
	{
		cancellation.ThrowIfCancellationRequested();
	}

	private void Try(State s, Tile t, bool start, int total, List<State>[] beams)
	{
		expanded++;
		int i = (start ? (s.Y + s.H) : s.Y);
		int num = ((!start) ? s.EndX : 0);
		if (start)
		{
			for (; i < cap && (blocked[i] & all) == all; i++)
			{
			}
		}
		int num2 = (start ? t.H : Math.Max(s.H, t.H));
		int num3 = num + t.W;
		int num4 = s.Count + t.NGroups;
		if (num3 > W || i + num2 > cap || (!start && ((s.LockedH > 0 && s.LockedH != num2) || (t.NGroups > 1 && t.H != num2))))
		{
			return;
		}
		if (!start)
		{
			ulong[] needsLeft = t.NeedsLeft;
			foreach (ulong num5 in needsLeft)
			{
				if ((s.Right & num5) == 0L)
				{
					return;
				}
			}
		}
		for (int k = 0; k < t.H; k++)
		{
			if (((t.Rows[k] << num) & blocked[i + k]) != 0L)
			{
				return;
			}
		}
		int num6 = s.UsedArea + t.Area;
		if (total - num6 > rightPrefix[cap, 0] - rightPrefix[i + num2, 0] + rightPrefix[i + num2, num3] - rightPrefix[i, num3])
		{
			return;
		}
		int num7 = s.Waste + (start ? (rightPrefix[i, 0] - rightPrefix[s.Y, 0] - s.OpenArea) : 0);
		int num8 = ((!start) ? s.OpenArea : 0) + t.Area;
		int num9 = s.Unlock + t.Unlock;
		int num10 = ((t.NGroups > 1) ? t.H : ((!start) ? s.LockedH : 0));
		ulong num11 = s.Used | t.Kinds;
		ulong num12 = fits[W - num3, (num10 > 0) ? num10 : (cap - i)] | fits[W, cap - i - num2];
		if ((allKinds & ~num11 & ~num12) != 0L)
		{
			return;
		}
		long num13 = s.BigDebt + t.BigDebt + i * t.SizeWeight;
		int num14 = rightPrefix[i + num2, 0] - rightPrefix[i, 0] - rightPrefix[i + num2, num3] + rightPrefix[i, num3] - num8;
		(int, int, int, int, long, int) key = (3 * num7 + 2 * num14 + W - num3, -num3, i + num2, -num6, num13, serial++);
		if (num4 < groups.Length)
		{
			List<State> list = beams[num4];
			if (list.Count >= 20)
			{
				if (key.CompareTo(list[list.Count - 1].Key) >= 0)
				{
					return;
				}
			}
			int num15 = -1;
			for (int l = 0; l < list.Count; l++)
			{
				State state = list[l];
				if (state.Used == num11 && state.Y == i && state.H == num2 && state.EndX == num3 && state.LockedH == num10 && state.Right == t.RightSide && state.Waste == num7 && state.Unlock == num9 && state.OpenArea == num8)
				{
					num15 = l;
					break;
				}
			}
			if (num15 >= 0)
			{
				if (key.CompareTo(list[num15].Key) >= 0)
				{
					return;
				}
				list.RemoveAt(num15);
			}
			State item = new State
			{
				Prev = s,
				Tile = t,
				Used = num11,
				Right = t.RightSide,
				Y = i,
				H = num2,
				EndX = num3,
				LockedH = num10,
				UsedArea = num6,
				OpenArea = num8,
				Waste = num7,
				Unlock = num9,
				Count = num4,
				BigDebt = num13,
				Serial = key.Item6,
				Key = key
			};
			int m;
			for (m = 0; m < list.Count && key.CompareTo(list[m].Key) >= 0; m++)
			{
			}
			if (m == list.Count)
			{
				list.Add(item);
			}
			else
			{
				list.Insert(m, item);
			}
			if (list.Count > 20)
			{
				list.RemoveAt(list.Count - 1);
			}
		}
		else
		{
			Layer leaf = new Layer(s, t, num, i);
			Assess(leaf, num9, num13, i + num2);
		}
	}

	private void BuildTiles()
	{
		int tileSerial = 0;
		int g;
		for (g = 0; g < groups.Length; g++)
		{
			Check();
			int[] array = groups[g];
			int[] def = array.Select((int j) => Array.FindIndex(items[j].Poses, (Pose pose2) => pose2.Orientation == 0)).ToArray();
			HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
			if (def.All((int d) => d >= 0))
			{
				int dx = array.Select((int i, int n) => widths[i][def[n]]).Max();
				int dy = array.Select((int i, int n) => heights[i][def[n]]).Max();
				int c;
				for (c = 1; c <= array.Length && c * dx <= W; c++)
				{
					if ((array.Length + c - 1) / c * dy <= cap)
					{
						Add(array.Select((int id, int z) => new Pin(id, def[z], z % c * dx, z / c * dy)).ToArray());
					}
				}
			}
			if (array.Length < 2 || !array.All((int j) => items[j].Gun))
			{
				continue;
			}
			Item item = items[array[0]];
			foreach (Pose a in item.Poses.Where((Pose pose2) => pose2.W <= pose2.H))
			{
				foreach (Pose item3 in item.Poses.Where((Pose pose2) => pose2.W <= pose2.H && pose2.H == a.H))
				{
					for (int num = 2; num <= array.Length; num++)
					{
						if ((array.Length + num - 1) / num * a.H > cap)
						{
							continue;
						}
						List<Pin> list = new List<Pin>(array.Length);
						bool flag = true;
						for (int num2 = 0; num2 * num < array.Length && flag; num2++)
						{
							ulong[] used = new ulong[a.H];
							int num3 = -1;
							for (int num4 = num2 * num; num4 < Math.Min(array.Length, (num2 + 1) * num); num4++)
							{
								int num5 = array[num4];
								int o = (((num4 - num2 * num) % 2 == 0) ? a.Orientation : item3.Orientation);
								int num6 = Array.FindIndex(items[num5].Poses, (Pose pp) => pp.Orientation == o);
								if (num6 < 0 || heights[num5][num6] != a.H || widths[num5][num6] > a.H)
								{
									flag = false;
									break;
								}
								Pose pose = items[num5].Poses[num6];
								int x;
								for (x = num3 + 1; x + widths[num5][num6] <= W && pose.Cells.Any((int[] v) => (used[v[1]] & (ulong)(1L << v[0] + x)) != 0); x++)
								{
								}
								if (x + widths[num5][num6] > W)
								{
									flag = false;
									break;
								}
								int[][] cells = pose.Cells;
								foreach (int[] array2 in cells)
								{
									used[array2[1]] |= (ulong)(1L << array2[0] + x);
								}
								list.Add(new Pin(num5, num6, x, num2 * a.H));
								num3 = x;
							}
						}
						if (flag)
						{
							Add(list.ToArray());
						}
					}
				}
			}
			void Add(Pin[] array4)
			{
				Check();
				string item2 = string.Join(";", array4.Select((Pin v) => $"{v.Pose},{v.X},{v.Y}"));
				if (seen.Add(item2))
				{
					Search search = this;
					long kinds = 1L << g;
					int num11 = tileSerial;
					tileSerial = num11 + 1;
					Tile tile3 = search.Make(array4, (ulong)kinds, 1, num11);
					if ((object)tile3 != null)
					{
						singles.Add(tile3);
					}
				}
			}
		}
		tiles.AddRange(singles);
		foreach (IGrouping<int, Tile> item4 in from s in singles
			where s.Area == s.W * s.H
			group s by s.W)
		{
			Tile[] array3 = item4.OrderByDescending((Tile tile3) => tile3.Pins.Max((Pin pin) => areas[pin.Id])).ThenBy((Tile t) => t.Serial).ToArray();
			Dictionary<int, int> dictionary = new Dictionary<int, int>();
			for (int num8 = 0; num8 < array3.Length; num8++)
			{
				for (int num9 = num8 + 1; num9 < array3.Length; num9++)
				{
					if ((num9 & 0x1F) == 0)
					{
						Check();
					}
					Tile p = array3[num8];
					Tile tile = array3[num9];
					int num10 = p.H + tile.H;
					if ((p.Kinds & tile.Kinds) == 0L && num10 <= cap && dictionary.GetValueOrDefault(num10) < 5)
					{
						Pin[] q = p.Pins.Concat(tile.Pins.Select((Pin pin) => pin with
						{
							Y = pin.Y + p.H
						})).ToArray();
						Tile tile2 = Make(q, p.Kinds | tile.Kinds, 2, tileSerial++);
						if ((object)tile2 != null)
						{
							tiles.Add(tile2);
							dictionary[num10] = dictionary.GetValueOrDefault(num10) + 1;
						}
					}
				}
			}
		}
		tiles.Sort((Tile tile3, Tile b) => (-tile3.W, -tile3.Area, tile3.H, tile3.Serial).CompareTo((-b.W, -b.Area, b.H, b.Serial)));
	}

	private Tile? Make(Pin[] q, ulong kinds, int n, int tserial)
	{
		int num = 0;
		int num2 = 0;
		Pin[] array = q;
		for (int i = 0; i < array.Length; i++)
		{
			Pin pin = array[i];
			num = Math.Max(num, pin.X + widths[pin.Id][pin.Pose]);
			num2 = Math.Max(num2, pin.Y + heights[pin.Id][pin.Pose]);
		}
		if (num > W || num2 > cap)
		{
			return null;
		}
		int[] array2 = new int[num * num2];
		ulong[] array3 = new ulong[num2];
		int[] roots = Enumerable.Range(0, q.Length).ToArray();
		int num3 = 0;
		long num4 = 0L;
		long num5 = 0L;
		for (int j = 0; j < q.Length; j++)
		{
			Pin pin2 = q[j];
			long num6 = (long)areas[pin2.Id] * (long)areas[pin2.Id];
			num4 += num6 * pin2.Y;
			num5 += num6;
			int[][] cells = items[pin2.Id].Poses[pin2.Pose].Cells;
			foreach (int[] array4 in cells)
			{
				int num7 = pin2.X + array4[0];
				int num8 = pin2.Y + array4[1];
				int num9 = num8 * num + num7;
				if (array2[num9] != 0)
				{
					return null;
				}
				array2[num9] = j + 1;
				array3[num8] |= (ulong)(1L << num7);
				num3++;
			}
		}
		List<ulong> list = new List<ulong>();
		for (int k = 0; k < q.Length; k++)
		{
			Pin pin3 = q[k];
			ulong num10 = 0uL;
			bool flag = false;
			int[][] cells = items[pin3.Id].Poses[pin3.Pose].Cells;
			foreach (int[] array5 in cells)
			{
				int num11 = pin3.X + array5[0];
				int num12 = pin3.Y + array5[1];
				int num13 = num12 * num + num11;
				if (num11 == 0)
				{
					num10 |= (ulong)(1L << num12);
				}
				if (num11 > 0)
				{
					int num14 = array2[num13 - 1] - 1;
					if (num14 >= 0 && num14 != k)
					{
						flag = true;
						Join(k, num14);
					}
				}
				if (num12 > 0)
				{
					int num15 = array2[num13 - num] - 1;
					if (num15 >= 0 && num15 != k)
					{
						Join(k, num15);
					}
				}
			}
			if (!flag)
			{
				if (num10 == 0L)
				{
					return null;
				}
				list.Add(num10);
			}
		}
		Dictionary<int, int> dictionary = new Dictionary<int, int>();
		for (int l = 0; l < q.Length; l++)
		{
			int key = kind[q[l].Id];
			int num16 = Find(l);
			if (dictionary.TryGetValue(key, out var value) && value != num16)
			{
				return null;
			}
			dictionary[key] = num16;
		}
		Pin[] array6 = q.Where((Pin p) => items[p.Id].Gun).ToArray();
		bool[] array7 = new bool[array6.Length];
		for (int num17 = 0; num17 < array6.Length; num17++)
		{
			for (int num18 = num17 + 1; num18 < array6.Length; num18++)
			{
				Pin pin4 = array6[num17];
				Pin pin5 = array6[num18];
				int num19 = widths[pin4.Id][pin4.Pose];
				int num20 = heights[pin4.Id][pin4.Pose];
				int num21 = widths[pin5.Id][pin5.Pose];
				int num22 = heights[pin5.Id][pin5.Pose];
				if (num19 <= num20 && num21 <= num22 && num20 == num22 && pin4.Y == pin5.Y && Math.Min(pin4.X + num19, pin5.X + num21) > Math.Max(pin4.X, pin5.X))
				{
					array7[num17] = true;
					array7[num18] = true;
				}
			}
		}
		ulong num23 = 0uL;
		for (int num24 = 0; num24 < num2; num24++)
		{
			if ((array3[num24] & (ulong)(1L << num - 1)) != 0L)
			{
				num23 |= (ulong)(1L << num24);
			}
		}
		return new Tile(kinds, n, num, num2, num3, array7.Count((bool v) => !v), q, array3, list.ToArray(), num23, num4, num5, tserial);
		int Find(int num25)
		{
			while (roots[num25] != num25)
			{
				roots[num25] = roots[roots[num25]];
				num25 = roots[num25];
			}
			return num25;
		}
		void Join(int num25, int num26)
		{
			if (kind[q[num25].Id] == kind[q[num26].Id])
			{
				roots[Find(num25)] = Find(num26);
			}
		}
	}

	private void Assess(Layer leaf, int unlock, long debt, int h)
	{
		List<Pin> pins = new List<Pin>(items.Length);
		ulong[] used = new ulong[H];
		ulong[] boxes = new ulong[H];
		int bottomStart = h;
		Add(leaf.Tile, leaf.X, leaf.Y);
		State state = leaf.Previous;
		while (state?.Tile != null)
		{
			Add(state.Tile, state.EndX - state.Tile.W, state.Y);
			state = state.Prev;
		}
		int num = 0;
		for (int i = 0; i < bottomStart; i++)
		{
			int num2 = ((used[i] != 0L) ? (64 - DefaultBitOperations.LeadingZeroCount(used[i])) : 0);
			num += DefaultBitOperations.PopCount((all & ~(used[i] | blocked[i])) >> num2);
		}
		if (best != null && best.Enclosed == 0 && num > best.F)
		{
			return;
		}
		int num3 = Enclosed(used, boxes, h);
		if (best != null)
		{
			int num4 = (num3 != 0).CompareTo(best.Enclosed != 0);
			int num5 = num.CompareTo(best.F);
			int num6 = num4;
			if (num6 == 0)
			{
				num6 = num5;
			}
			if (num6 == 0)
			{
				num6 = debt.CompareTo(best.BigDebt);
			}
			for (int j = 0; j < H; j++)
			{
				if (num6 != 0)
				{
					break;
				}
				num6 = best.RowFill[j].CompareTo(DefaultBitOperations.PopCount(used[j]));
			}
			if (num6 == 0)
			{
				num6 = num3.CompareTo(best.Enclosed);
			}
			if (num6 == 0)
			{
				num6 = h.CompareTo(best.H);
			}
			if (num6 >= 0)
			{
				return;
			}
		}
		best = new Winner(pins.ToArray(), h, num, num3, unlock, debt, used.Select((ulong y) => DefaultBitOperations.PopCount(y)).ToArray());
		void Add(Tile t, int x, int y)
		{
			for (int k = 0; k < t.H; k++)
			{
				used[y + k] |= t.Rows[k] << x;
			}
			Pin[] pins2 = t.Pins;
			for (int l = 0; l < pins2.Length; l++)
			{
				Pin pin = pins2[l];
				Pin item = pin with
				{
					X = pin.X + x,
					Y = pin.Y + y
				};
				pins.Add(item);
				int num7 = heights[item.Id][item.Pose];
				if (item.Y + num7 == h)
				{
					bottomStart = Math.Min(bottomStart, item.Y);
				}
				if (items[item.Id].Gun)
				{
					ulong num8 = (ulong)((1L << widths[item.Id][item.Pose]) - 1 << item.X);
					for (int m = item.Y; m < item.Y + num7; m++)
					{
						boxes[m] |= num8;
					}
				}
			}
		}
	}

	private int Enclosed(ulong[] used, ulong[] boxes, int height)
	{
		ulong[] array = new ulong[H];
		ulong[] array2 = new ulong[H];
		for (int i = 0; i < H; i++)
		{
			array[i] = all & ~(used[i] | blocked[i]);
		}
		for (int j = Math.Min(height, H - 1); j < H; j++)
		{
			array2[j] = array[j];
		}
		bool flag;
		do
		{
			flag = false;
			for (int k = 0; k < 2; k++)
			{
				for (int l = 0; l < H; l++)
				{
					int num = ((k == 0) ? (H - 1 - l) : l);
					ulong num2 = array2[num];
					if (num > 0)
					{
						num2 |= array2[num - 1];
					}
					if (num < H - 1)
					{
						num2 |= array2[num + 1];
					}
					num2 &= array[num];
					while (true)
					{
						ulong num3 = num2 | (((num2 << 1) | (num2 >> 1)) & array[num]);
						if (num3 == num2)
						{
							break;
						}
						num2 = num3;
					}
					if (num2 != array2[num])
					{
						flag = true;
						array2[num] = num2;
					}
				}
			}
		}
		while (flag);
		int num4 = 0;
		for (int m = 0; m < H; m++)
		{
			num4 += DefaultBitOperations.PopCount(array[m] & ~(array2[m] | boxes[m]));
		}
		return num4;
	}
}
