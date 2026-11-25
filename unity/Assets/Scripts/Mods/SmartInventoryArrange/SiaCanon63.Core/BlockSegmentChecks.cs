using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace SiaCanon63.Core;

public static class BlockSegmentChecks
{
	public sealed record Counts(int H, int Hmin, int B, int E, int F, int GunUnlock, int NonL1, int Stairs, int FreeComponents, int FreeBoxPerimeter, long FreeBottom, long FreeRight, int CategoryAdjacent, int FullPrefixRows, long LargeGroupY, bool AllFreeBottomConnected, IReadOnlyDictionary<string, double> GroupFill, long ScatterAnchorSum, long LargeAnchorWeighted)
	{
		public bool AbsoluteCertificate
		{
			get
			{
				if (H == Hmin && B == 0 && E == 0)
				{
					return GunUnlock == 0;
				}
				return false;
			}
		}
	}

	private sealed record Doc(string ItemId, string[] Categories, int Group, bool Gun);

	private sealed class Context
	{
		public readonly Dictionary<string, Doc> Docs = new Dictionary<string, Doc>(StringComparer.Ordinal);

		public readonly string[] GroupIds;

		public Context(LayoutProblem p)
		{
			GroupIds = p.Items.Select((LayoutItem i) => i.ItemId).Distinct<string>(StringComparer.Ordinal).ToArray();
			Dictionary<string, int> dictionary = GroupIds.Select((string id, int n) => (id: id, n: n)).ToDictionary<(string, int), string, int>(((string id, int n) z) => z.id, ((string id, int n) z) => z.n, StringComparer.Ordinal);
			foreach (LayoutItem item in p.Items)
			{
				Docs.Add(item.StableId, new Doc(item.ItemId, item.Categories.ToArray(), dictionary[item.ItemId], item.Categories.Contains<string>("FIREARM", StringComparer.Ordinal)));
			}
		}
	}

	private sealed class AdmissionIndex
	{
		public readonly Dictionary<string, (LayoutItem Item, int Index, int Group, bool Gun)> Items;

		public readonly string[] GroupNames;

		public AdmissionIndex(LayoutProblem p)
		{
			GroupNames = p.Items.Select((LayoutItem i) => i.ItemId).Distinct<string>(StringComparer.Ordinal).ToArray();
			Dictionary<string, int> groups = GroupNames.Select((string s, int j) => (s: s, j: j)).ToDictionary<(string, int), string, int>(((string s, int j) z) => z.s, ((string s, int j) z) => z.j, StringComparer.Ordinal);
			Items = p.Items.Select((LayoutItem i, int j) => (i: i, j: j)).ToDictionary<(LayoutItem, int), string, (LayoutItem, int, int, bool)>(((LayoutItem i, int j) z) => z.i.StableId, ((LayoutItem i, int j) z) => (i: z.i, j: z.j, groups[z.i.ItemId], z.i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal)), StringComparer.Ordinal);
		}
	}

	private static readonly ConditionalWeakTable<LayoutProblem, Context> Contexts = new ConditionalWeakTable<LayoutProblem, Context>();

	private static readonly ConditionalWeakTable<LayoutProblem, AdmissionIndex> AdmissionIndices = new ConditionalWeakTable<LayoutProblem, AdmissionIndex>();

	public static string ValidateReference(LayoutProblem p, IReadOnlyList<Placement> q, bool requireConnected = true)
	{
		if (q.Count != p.Items.Count)
		{
			return "instance-count";
		}
		Dictionary<string, LayoutItem> docs = p.Items.ToDictionary<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		HashSet<Cell> hashSet2 = new HashSet<Cell>();
		foreach (Placement item in p.Fixed)
		{
			foreach (Cell cell3 in item.Mask.Cells)
			{
				Cell cell = new Cell(item.X + cell3.X, item.Y + cell3.Y);
				if (!InBounds(p, cell) || !p.Usable[cell.X, cell.Y] || !hashSet2.Add(cell))
				{
					return "fixed-geometry";
				}
			}
		}
		foreach (Placement a in q)
		{
			if (!hashSet.Add(a.StableId) || !docs.TryGetValue(a.StableId, out var value))
			{
				return "instance-identity";
			}
			if (!value.Orientations.Any((Orientation o) => o.GameOrientation == a.GameOrientation && o.Mask.Signature == a.Mask.Signature))
			{
				return "mask-orientation";
			}
			if (!value.Categories.Contains<string>("FIREARM", StringComparer.Ordinal) && a.GameOrientation != 0)
			{
				return "ordinary-rotation";
			}
			foreach (Cell cell4 in a.Mask.Cells)
			{
				Cell cell2 = new Cell(a.X + cell4.X, a.Y + cell4.Y);
				if (!InBounds(p, cell2) || !p.Usable[cell2.X, cell2.Y] || !hashSet2.Add(cell2))
				{
					return "overlap-bounds-disabled";
				}
			}
		}
		if (requireConnected)
		{
			foreach (IGrouping<string, Placement> item2 in q.GroupBy<Placement, string>((Placement placement) => docs[placement.StableId].ItemId, StringComparer.Ordinal))
			{
				if (Parts(new HashSet<Cell>(item2.SelectMany((Placement placement) => placement.Mask.Cells.Select((Cell c) => new Cell(placement.X + c.X, placement.Y + c.Y))))).Count != 1)
				{
					return "disconnected-itemid:" + item2.Key;
				}
			}
		}
		return "";
	}

	private static bool InBounds(LayoutProblem p, Cell c)
	{
		if (c.X >= 0 && c.Y >= 0 && c.X < p.Width)
		{
			return c.Y < p.Height;
		}
		return false;
	}

	internal static List<HashSet<Cell>> Parts(HashSet<Cell> source)
	{
		HashSet<Cell> hashSet = new HashSet<Cell>(source);
		List<HashSet<Cell>> list = new List<HashSet<Cell>>();
		while (hashSet.Count != 0)
		{
			HashSet<Cell>.Enumerator enumerator = hashSet.GetEnumerator();
			enumerator.MoveNext();
			Cell current = enumerator.Current;
			enumerator.Dispose();
			HashSet<Cell> hashSet2 = new HashSet<Cell> { current };
			Queue<Cell> queue = new Queue<Cell>();
			queue.Enqueue(current);
			hashSet.Remove(current);
			while (queue.Count != 0)
			{
				Cell cell = queue.Dequeue();
				Cell[] array = new Cell[4]
				{
					new Cell(cell.X - 1, cell.Y),
					new Cell(cell.X + 1, cell.Y),
					new Cell(cell.X, cell.Y - 1),
					new Cell(cell.X, cell.Y + 1)
				};
				foreach (Cell item in array)
				{
					if (hashSet.Remove(item))
					{
						hashSet2.Add(item);
						queue.Enqueue(item);
					}
				}
			}
			list.Add(hashSet2);
		}
		return list;
	}

	public static bool IsL1(IReadOnlyList<Placement> g)
	{
		if (g.Count == 0)
		{
			return true;
		}
		ShapeMask m = g[0].Mask;
		if (m.Area != m.Width * m.Height || g.Any((Placement q) => q.Mask.Signature != m.Signature))
		{
			return false;
		}
		int x = g.Min((Placement q) => q.X);
		int y = g.Min((Placement q) => q.Y);
		if (g.Any((Placement q) => (q.X - x) % m.Width != 0 || (q.Y - y) % m.Height != 0))
		{
			return false;
		}
		HashSet<Cell> hashSet = g.Select((Placement q) => new Cell((q.X - x) / m.Width, (q.Y - y) / m.Height)).ToHashSet();
		int w = hashSet.Max((Cell c) => c.X) + 1;
		int h = hashSet.Max((Cell c) => c.Y) + 1;
		if (hashSet.Count != g.Count)
		{
			return false;
		}
		bool flag = true;
		bool flag2 = true;
		for (int num = 0; num < h; num++)
		{
			for (int num2 = 0; num2 < w; num2++)
			{
				if (num < h - 1 && !hashSet.Contains(new Cell(num2, num)))
				{
					flag = false;
				}
				if (num2 < w - 1 && !hashSet.Contains(new Cell(num2, num)))
				{
					flag2 = false;
				}
			}
		}
		int num3 = hashSet.Count((Cell c) => c.Y == h - 1);
		int num4 = hashSet.Count((Cell c) => c.X == w - 1);
		for (int num5 = 0; num5 < num3; num5++)
		{
			if (!hashSet.Contains(new Cell(num5, h - 1)))
			{
				flag = false;
			}
		}
		for (int num6 = 0; num6 < num4; num6++)
		{
			if (!hashSet.Contains(new Cell(w - 1, num6)))
			{
				flag2 = false;
			}
		}
		return flag || flag2;
	}

	public static Counts MeasureReference(LayoutProblem p, IReadOnlyList<Placement> q)
	{
		Dictionary<string, LayoutItem> docs = p.Items.ToDictionary<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal);
		Placement[] source = q.Concat(p.Fixed).ToArray();
		HashSet<Cell> hashSet = source.SelectMany((Placement a) => a.Mask.Cells.Select((Cell c) => new Cell(a.X + c.X, a.Y + c.Y))).ToHashSet();
		int h = ((hashSet.Count != 0) ? (hashSet.Max((Cell c) => c.Y) + 1) : 0);
		int top = ((hashSet.Count != 0) ? hashSet.Min((Cell c) => c.Y) : 0);
		int num = 0;
		int num2;
		for (num2 = 0; num2 < p.Height; num2++)
		{
			if (num >= hashSet.Count)
			{
				break;
			}
			for (int num3 = 0; num3 < p.Width; num3++)
			{
				if (p.Usable[num3, num2])
				{
					num++;
				}
			}
		}
		if (p.Fixed.Count > 0)
		{
			num2 = Math.Max(num2, p.Fixed.Max((Placement a) => a.Y + a.Mask.Height));
		}
		Placement[] array = q.Where((Placement a) => docs[a.StableId].Categories.Contains<string>("FIREARM", StringComparer.Ordinal)).ToArray();
		HashSet<Cell> gunbox = new HashSet<Cell>();
		Placement[] array2 = array;
		foreach (Placement placement in array2)
		{
			for (int num5 = placement.Y; num5 < placement.Y + placement.Mask.Height; num5++)
			{
				for (int num6 = placement.X; num6 < placement.X + placement.Mask.Width; num6++)
				{
					gunbox.Add(new Cell(num6, num5));
				}
			}
		}
		HashSet<string> hashSet2 = new HashSet<string>(StringComparer.Ordinal);
		for (int num7 = 0; num7 < array.Length; num7++)
		{
			for (int num8 = num7 + 1; num8 < array.Length; num8++)
			{
				Placement placement2 = array[num7];
				Placement placement3 = array[num8];
				if (placement2.Mask.Width <= placement2.Mask.Height && placement3.Mask.Width <= placement3.Mask.Height && placement2.Y == placement3.Y && placement2.Mask.Height == placement3.Mask.Height && Math.Min(placement2.X + placement2.Mask.Width, placement3.X + placement3.Mask.Width) > Math.Max(placement2.X, placement3.X))
				{
					hashSet2.Add(placement2.StableId);
					hashSet2.Add(placement3.StableId);
				}
			}
		}
		HashSet<Cell> hashSet3 = new HashSet<Cell>();
		for (int num9 = 0; num9 < p.Height; num9++)
		{
			for (int num10 = 0; num10 < p.Width; num10++)
			{
				if (p.Usable[num10, num9] && !hashSet.Contains(new Cell(num10, num9)))
				{
					hashSet3.Add(new Cell(num10, num9));
				}
			}
		}
		int num11 = 0;
		int num12 = 0;
		int num13 = 0;
		int num14 = 0;
		long num15 = 0L;
		long num16 = 0L;
		bool allFreeBottomConnected = true;
		foreach (HashSet<Cell> item in Parts(hashSet3))
		{
			HashSet<Cell> hashSet4 = item.Where((Cell c) => !gunbox.Contains(c)).ToHashSet();
			if (hashSet4.Count == 0)
			{
				continue;
			}
			num13++;
			num14 += 2 * (hashSet4.Max((Cell c) => c.X) - hashSet4.Min((Cell c) => c.X) + hashSet4.Max((Cell c) => c.Y) - hashSet4.Min((Cell c) => c.Y) + 2);
			num15 += ((IEnumerable<Cell>)hashSet4).Sum((Func<Cell, long>)((Cell c) => c.Y));
			num16 += ((IEnumerable<Cell>)hashSet4).Sum((Func<Cell, long>)((Cell c) => c.X));
			if (!item.Any((Cell c) => c.Y == p.Height - 1))
			{
				allFreeBottomConnected = false;
			}
			if (item.Any((Cell c) => c.Y >= h || c.Y == p.Height - 1))
			{
				continue;
			}
			num11 += hashSet4.Count;
			foreach (HashSet<Cell> item2 in Parts(hashSet4.Where((Cell c) => c.Y >= top && c.Y < h).ToHashSet()))
			{
				if (item2.Count >= 4 && item2.Count <= 12)
				{
					num12 += item2.Count;
				}
			}
		}
		int num17 = ((h != 0) ? source.Where((Placement a) => a.Mask.Cells.Any((Cell c) => a.Y + c.Y == h - 1)).Min((Placement a) => a.Y) : 0);
		int num18 = 0;
		int num19 = 0;
		for (int num20 = 0; num20 < p.Height; num20++)
		{
			int num21 = -1;
			for (int num22 = 0; num22 < p.Width; num22++)
			{
				if (hashSet.Contains(new Cell(num22, num20)))
				{
					num21 = num22;
				}
			}
			if (num20 < num17)
			{
				for (int num23 = num21 + 1; num23 < p.Width; num23++)
				{
					if (p.Usable[num23, num20])
					{
						num18++;
					}
				}
			}
			bool flag = true;
			for (int num24 = 0; num24 < p.Width; num24++)
			{
				if (p.Usable[num24, num20] && !hashSet.Contains(new Cell(num24, num20)))
				{
					flag = false;
				}
			}
			if (flag && num19 == num20)
			{
				num19++;
			}
		}
		int num25 = 0;
		int num26 = 0;
		long num27 = 0L;
		long num28 = 0L;
		long num29 = 0L;
		Dictionary<string, double> dictionary = new Dictionary<string, double>(StringComparer.Ordinal);
		foreach (IGrouping<string, Placement> item3 in q.GroupBy<Placement, string>((Placement a) => docs[a.StableId].ItemId, StringComparer.Ordinal))
		{
			Placement[] array3 = item3.ToArray();
			Cell[] array4 = array3.SelectMany((Placement a) => a.Mask.Cells.Select((Cell c) => new Cell(a.X + c.X, a.Y + c.Y))).ToArray();
			int num30 = array4.Length;
			int num31 = (array4.Max((Cell c) => c.X) - array4.Min((Cell c) => c.X) + 1) * (array4.Max((Cell c) => c.Y) - array4.Min((Cell c) => c.Y) + 1);
			dictionary[item3.Key] = (double)num30 / (double)num31;
			num27 += (long)num30 * (long)array4.Min((Cell c) => c.Y);
			long num32 = array3.Min((Placement a) => (long)a.Y * (long)p.Width + a.X);
			int num33 = array4.Max((Cell c) => c.X) - array4.Min((Cell c) => c.X) + 1;
			if (array3.Length <= 2 || num33 == 1)
			{
				num28 += num32;
			}
			else
			{
				num29 += num30 * num32;
			}
			if (!IsL1(array3))
			{
				num25++;
			}
			foreach (IGrouping<string, Placement> item4 in array3.GroupBy<Placement, string>((Placement a) => a.Mask.Signature, StringComparer.Ordinal))
			{
				IGrouping<int, Placement>[] array5 = (from a in item4
					group a by a.Y into r
					orderby r.Key
					select r).ToArray();
				for (int num34 = 1; num34 < array5.Length; num34++)
				{
					IGrouping<int, Placement> grouping = array5[num34 - 1];
					IGrouping<int, Placement> grouping2 = array5[num34];
					int height = grouping.First().Mask.Height;
					if (grouping2.Key - grouping.Key <= height && Math.Min(grouping.Max((Placement z) => z.X + z.Mask.Width), grouping2.Max((Placement z) => z.X + z.Mask.Width)) >= Math.Max(grouping.Min((Placement z) => z.X), grouping2.Min((Placement z) => z.X)) && (grouping.Min((Placement z) => z.X) != grouping2.Min((Placement z) => z.X) || grouping2.Key - grouping.Key != height))
					{
						num26++;
					}
				}
			}
		}
		Dictionary<Cell, int> dictionary2 = new Dictionary<Cell, int>();
		for (int num35 = 0; num35 < q.Count; num35++)
		{
			foreach (Cell cell in q[num35].Mask.Cells)
			{
				dictionary2.Add(new Cell(q[num35].X + cell.X, q[num35].Y + cell.Y), num35);
			}
		}
		HashSet<(string, string)> hashSet5 = new HashSet<(string, string)>();
		foreach (KeyValuePair<Cell, int> item5 in dictionary2)
		{
			Cell[] array6 = new Cell[2]
			{
				new Cell(item5.Key.X + 1, item5.Key.Y),
				new Cell(item5.Key.X, item5.Key.Y + 1)
			};
			foreach (Cell key in array6)
			{
				if (dictionary2.TryGetValue(key, out var value) && value != item5.Value && docs[q[value].StableId].Categories.Intersect<string>(docs[q[item5.Value].StableId].Categories, StringComparer.Ordinal).Any())
				{
					string itemId = docs[q[value].StableId].ItemId;
					string itemId2 = docs[q[item5.Value].StableId].ItemId;
					if (!(itemId == itemId2))
					{
						hashSet5.Add((StringComparer.Ordinal.Compare(itemId, itemId2) < 0) ? (itemId, itemId2) : (itemId2, itemId));
					}
				}
			}
		}
		return new Counts(h, num2, num12, num11, num18, array.Length - hashSet2.Count, num25, num26, num13, num14, num15, num16, hashSet5.Count, num19, num27, allFreeBottomConnected, dictionary, num28, num29);
	}

	public static int Compare(Counts a, Counts b, bool readingOrder = true)
	{
		int[] array = new int[7]
		{
			a.NonL1,
			a.E,
			a.FreeComponents,
			a.FreeBoxPerimeter,
			-a.CategoryAdjacent,
			-a.FullPrefixRows,
			a.H
		};
		int[] array2 = new int[7]
		{
			b.NonL1,
			b.E,
			b.FreeComponents,
			b.FreeBoxPerimeter,
			-b.CategoryAdjacent,
			-b.FullPrefixRows,
			b.H
		};
		for (int i = 0; i < array.Length; i++)
		{
			int num = array[i].CompareTo(array2[i]);
			if (num != 0)
			{
				return num;
			}
			if (i == 3)
			{
				num = b.FreeBottom.CompareTo(a.FreeBottom);
				if (num != 0)
				{
					return num;
				}
				num = b.FreeRight.CompareTo(a.FreeRight);
				if (num != 0)
				{
					return num;
				}
			}
			if (i == 3 && readingOrder)
			{
				num = b.FullPrefixRows.CompareTo(a.FullPrefixRows);
				if (num != 0)
				{
					return num;
				}
				num = b.ScatterAnchorSum.CompareTo(a.ScatterAnchorSum);
				if (num != 0)
				{
					return num;
				}
				num = a.LargeAnchorWeighted.CompareTo(b.LargeAnchorWeighted);
				if (num != 0)
				{
					return num;
				}
			}
			if (i == 5)
			{
				num = a.LargeGroupY.CompareTo(b.LargeGroupY);
				if (num != 0)
				{
					return num;
				}
			}
		}
		return 0;
	}

	private static bool Shared(string[] a, string[] b)
	{
		foreach (string x in a)
		{
			foreach (string y in b)
			{
				if (StringComparer.Ordinal.Equals(x, y))
				{
					return true;
				}
			}
		}
		return false;
	}

	public static Counts Measure(LayoutProblem p, IReadOnlyList<Placement> q)
	{
		Context context = Contexts.GetValue(p, (LayoutProblem z) => new Context(z));
		int w = p.Width;
		int height = p.Height;
		int num = w * height;
		bool[] occ = new bool[num];
		int[] owner = Enumerable.Repeat(-1, num).ToArray();
		bool[] gunbox = new bool[num];
		Doc[] docs = new Doc[q.Count];
		List<int> list = new List<int>();
		int[] right = Enumerable.Repeat(-1, height).ToArray();
		int area = 0;
		int h = 0;
		int top = height;
		foreach (Placement item in p.Fixed)
		{
			Occupy(item, -1);
		}
		for (int num2 = 0; num2 < q.Count; num2++)
		{
			docs[num2] = context.Docs[q[num2].StableId];
			Occupy(q[num2], num2);
			if (!docs[num2].Gun)
			{
				continue;
			}
			list.Add(num2);
			Placement placement = q[num2];
			for (int num3 = placement.Y; num3 < placement.Y + placement.Mask.Height; num3++)
			{
				for (int num4 = placement.X; num4 < placement.X + placement.Mask.Width; num4++)
				{
					gunbox[num3 * w + num4] = true;
				}
			}
		}
		if (area == 0)
		{
			top = 0;
		}
		int num5 = 0;
		int num6;
		for (num6 = 0; num6 < height; num6++)
		{
			if (num5 >= area)
			{
				break;
			}
			for (int num7 = 0; num7 < w; num7++)
			{
				if (p.Usable[num7, num6])
				{
					num5++;
				}
			}
		}
		if (p.Fixed.Count > 0)
		{
			num6 = Math.Max(num6, p.Fixed.Max((Placement a) => a.Y + a.Mask.Height));
		}
		bool[] locked = new bool[q.Count];
		for (int num8 = 0; num8 < list.Count; num8++)
		{
			for (int num9 = num8 + 1; num9 < list.Count; num9++)
			{
				Placement placement2 = q[list[num8]];
				Placement placement3 = q[list[num9]];
				if (placement2.Mask.Width <= placement2.Mask.Height && placement3.Mask.Width <= placement3.Mask.Height && placement2.Y == placement3.Y && placement2.Mask.Height == placement3.Mask.Height && Math.Min(placement2.X + placement2.Mask.Width, placement3.X + placement3.Mask.Width) > Math.Max(placement2.X, placement3.X))
				{
					locked[list[num8]] = (locked[list[num9]] = true);
				}
			}
		}
		int gunUnlock = list.Count((int i) => !locked[i]);
		bool[] free = new bool[num];
		for (int num10 = 0; num10 < height; num10++)
		{
			for (int num11 = 0; num11 < w; num11++)
			{
				free[num10 * w + num11] = p.Usable[num11, num10] && !occ[num10 * w + num11];
			}
		}
		int[] labels = new int[num];
		int[] queue = new int[num];
		bool[] splitSeen = null;
		int[] splitQueue = null;
		int num12 = 0;
		int num13 = 0;
		int num14 = 0;
		int num15 = 0;
		int tag = 0;
		long num16 = 0L;
		long num17 = 0L;
		bool allFreeBottomConnected = true;
		int tail;
		int st;
		for (int num18 = 0; num18 < num; num18++)
		{
			if (!free[num18] || labels[num18] != 0)
			{
				continue;
			}
			tag++;
			int num19 = 0;
			tail = 1;
			queue[0] = num18;
			labels[num18] = tag;
			int num20 = 0;
			int num21 = w;
			int num22 = height;
			int num23 = 0;
			int num24 = 0;
			bool flag = false;
			bool flag2 = false;
			while (num19 < tail)
			{
				int num25 = queue[num19++];
				int num26 = num25 % w;
				int num27 = num25 / w;
				if (num27 == height - 1)
				{
					flag = true;
				}
				if (num27 >= h || num27 == height - 1)
				{
					flag2 = true;
				}
				if (!gunbox[num25])
				{
					num20++;
					num21 = Math.Min(num21, num26);
					num23 = Math.Max(num23, num26);
					num22 = Math.Min(num22, num27);
					num24 = Math.Max(num24, num27);
					num16 += num27;
					num17 += num26;
				}
				if (num26 > 0)
				{
					Push(num25 - 1);
				}
				if (num26 + 1 < w)
				{
					Push(num25 + 1);
				}
				if (num27 > 0)
				{
					Push(num25 - w);
				}
				if (num27 + 1 < height)
				{
					Push(num25 + w);
				}
			}
			if (num20 == 0)
			{
				continue;
			}
			num12++;
			num13 += 2 * (num23 - num21 + num24 - num22 + 2);
			if (!flag)
			{
				allFreeBottomConnected = false;
			}
			if (flag2)
			{
				continue;
			}
			num14 += num20;
			if (splitSeen == null)
			{
				splitSeen = new bool[num];
			}
			if (splitQueue == null)
			{
				splitQueue = new int[num];
			}
			for (int num28 = 0; num28 < tail; num28++)
			{
				int num29 = queue[num28];
				int num30 = num29 / w;
				if (splitSeen[num29] || gunbox[num29] || num30 < top || num30 >= h)
				{
					continue;
				}
				int num31 = 0;
				st = 1;
				splitQueue[0] = num29;
				splitSeen[num29] = true;
				while (num31 < st)
				{
					int num32 = splitQueue[num31++];
					int num33 = num32 % w;
					int num34 = num32 / w;
					if (num33 > 0)
					{
						Push2(num32 - 1);
					}
					if (num33 + 1 < w)
					{
						Push2(num32 + 1);
					}
					if (num34 > 0)
					{
						Push2(num32 - w);
					}
					if (num34 + 1 < height)
					{
						Push2(num32 + w);
					}
				}
				if (st >= 4 && st <= 12)
				{
					num15 += st;
				}
			}
		}
		int num35 = ((h != 0) ? (from a in p.Fixed.Concat(q)
			where a.Mask.Cells.Any((Cell c) => a.Y + c.Y == h - 1)
			select a).Min((Placement a) => a.Y) : 0);
		int num36 = 0;
		int num37 = 0;
		for (int num38 = 0; num38 < height; num38++)
		{
			if (num38 < num35)
			{
				for (int num39 = right[num38] + 1; num39 < w; num39++)
				{
					if (p.Usable[num39, num38])
					{
						num36++;
					}
				}
			}
			bool flag3 = true;
			for (int num40 = 0; num40 < w; num40++)
			{
				if (p.Usable[num40, num38] && !occ[num38 * w + num40])
				{
					flag3 = false;
					break;
				}
			}
			if (flag3 && num37 == num38)
			{
				num37++;
			}
		}
		int num41 = 0;
		int num42 = 0;
		long num43 = 0L;
		long num44 = 0L;
		long num45 = 0L;
		Dictionary<string, double> dictionary = new Dictionary<string, double>(StringComparer.Ordinal);
		foreach (IGrouping<string, Placement> item2 in q.GroupBy<Placement, string>((Placement a) => context.Docs[a.StableId].ItemId, StringComparer.Ordinal))
		{
			Placement[] array = item2.ToArray();
			int num46 = 0;
			int num47 = w;
			int num48 = height;
			int num49 = 0;
			int num50 = 0;
			long num51 = long.MaxValue;
			Placement[] array2 = array;
			foreach (Placement placement4 in array2)
			{
				num51 = Math.Min(num51, (long)placement4.Y * (long)w + placement4.X);
				foreach (Cell cell in placement4.Mask.Cells)
				{
					num46++;
					num47 = Math.Min(num47, placement4.X + cell.X);
					num49 = Math.Max(num49, placement4.X + cell.X);
					num48 = Math.Min(num48, placement4.Y + cell.Y);
					num50 = Math.Max(num50, placement4.Y + cell.Y);
				}
			}
			dictionary.Add(item2.Key, (double)num46 / (double)((num49 - num47 + 1) * (num50 - num48 + 1)));
			num43 += (long)num46 * (long)num48;
			if (array.Length <= 2 || num49 - num47 + 1 == 1)
			{
				num44 += num51;
			}
			else
			{
				num45 += num46 * num51;
			}
			if (!IsL1(array))
			{
				num41++;
			}
			foreach (IGrouping<string, Placement> item3 in array.GroupBy<Placement, string>((Placement a) => a.Mask.Signature, StringComparer.Ordinal))
			{
				IGrouping<int, Placement>[] array3 = (from a in item3
					group a by a.Y into r
					orderby r.Key
					select r).ToArray();
				for (int num53 = 1; num53 < array3.Length; num53++)
				{
					IGrouping<int, Placement> grouping = array3[num53 - 1];
					IGrouping<int, Placement> grouping2 = array3[num53];
					int height2 = grouping.First().Mask.Height;
					if (grouping2.Key - grouping.Key <= height2 && Math.Min(grouping.Max((Placement z) => z.X + z.Mask.Width), grouping2.Max((Placement z) => z.X + z.Mask.Width)) >= Math.Max(grouping.Min((Placement z) => z.X), grouping2.Min((Placement z) => z.X)) && (grouping.Min((Placement z) => z.X) != grouping2.Min((Placement z) => z.X) || grouping2.Key - grouping.Key != height2))
					{
						num42++;
					}
				}
			}
		}
		HashSet<(int, int)> pairs = new HashSet<(int, int)>();
		for (int num54 = 0; num54 < height; num54++)
		{
			for (int num55 = 0; num55 < w; num55++)
			{
				int num56 = num54 * w + num55;
				if (num55 + 1 < w)
				{
					Adjacent(owner[num56], owner[num56 + 1]);
				}
				if (num54 + 1 < height)
				{
					Adjacent(owner[num56], owner[num56 + w]);
				}
			}
		}
		return new Counts(h, num6, num15, num14, num36, gunUnlock, num41, num42, num12, num13, num16, num17, pairs.Count, num37, num43, allFreeBottomConnected, dictionary, num44, num45);
		void Adjacent(int a, int b)
		{
			if (a >= 0 && b >= 0 && a != b)
			{
				Doc doc = docs[a];
				Doc doc2 = docs[b];
				if (doc.Group != doc2.Group && Shared(doc.Categories, doc2.Categories))
				{
					pairs.Add((doc.Group < doc2.Group) ? (doc.Group, doc2.Group) : (doc2.Group, doc.Group));
				}
			}
		}
		void Occupy(Placement a, int who)
		{
			foreach (Cell cell2 in a.Mask.Cells)
			{
				int num57 = a.X + cell2.X;
				int num58 = a.Y + cell2.Y;
				int num59 = num58 * w + num57;
				if (!occ[num59])
				{
					area++;
					occ[num59] = true;
				}
				owner[num59] = who;
				right[num58] = Math.Max(right[num58], num57);
				h = Math.Max(h, num58 + 1);
				top = Math.Min(top, num58);
			}
		}
		void Push(int k)
		{
			if (free[k] && labels[k] == 0)
			{
				labels[k] = tag;
				queue[tail++] = k;
			}
		}
		void Push2(int z)
		{
			int num57 = z / w;
			if (labels[z] == tag && !splitSeen[z] && !gunbox[z] && num57 >= top && num57 < h)
			{
				splitSeen[z] = true;
				splitQueue[st++] = z;
			}
		}
	}

	public static string Validate(LayoutProblem p, IReadOnlyList<Placement> q, bool requireConnected = true)
	{
		if (q.Count != p.Items.Count)
		{
			return "instance-count";
		}
		AdmissionIndex value = AdmissionIndices.GetValue(p, (LayoutProblem z) => new AdmissionIndex(z));
		int w = p.Width;
		int h = p.Height;
		int[] board = new int[checked(w * h)];
		bool[] array = new bool[q.Count];
		int[] array2 = (requireConnected ? new int[value.GroupNames.Length] : Array.Empty<int>());
		int[] array3 = (requireConnected ? new int[array2.Length] : Array.Empty<int>());
		foreach (Placement item in p.Fixed)
		{
			if (!Paint(item, -1))
			{
				return "fixed-geometry";
			}
		}
		foreach (Placement item2 in q)
		{
			if (!value.Items.TryGetValue(item2.StableId, out (LayoutItem, int, int, bool) value2) || array[value2.Item2])
			{
				return "instance-identity";
			}
			array[value2.Item2] = true;
			bool flag = false;
			foreach (Orientation orientation in value2.Item1.Orientations)
			{
				if (item2.GameOrientation == orientation.GameOrientation && item2.Mask.Signature == orientation.Mask.Signature)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				return "mask-orientation";
			}
			if (!value2.Item4 && item2.GameOrientation != 0)
			{
				return "ordinary-rotation";
			}
			if (!Paint(item2, value2.Item3 + 1))
			{
				return "overlap-bounds-disabled";
			}
			if (requireConnected)
			{
				Cell cell = item2.Mask.Cells[0];
				array3[value2.Item3] = (item2.Y + cell.Y) * w + item2.X + cell.X;
				array2[value2.Item3] += item2.Mask.Area;
			}
		}
		if (!requireConnected)
		{
			return "";
		}
		int[] array4 = new int[board.Length];
		for (int num = 0; num < array2.Length; num++)
		{
			int num2 = num + 1;
			int num3 = 0;
			int num4 = 1;
			array4[0] = array3[num];
			board[array4[0]] = -1;
			while (num3 < num4)
			{
				int num5 = array4[num3++];
				int num6 = num5 % w;
				int num7 = num5 / w;
				if (num6 > 0 && board[num5 - 1] == num2)
				{
					board[num5 - 1] = -1;
					array4[num4++] = num5 - 1;
				}
				if (num6 + 1 < w && board[num5 + 1] == num2)
				{
					board[num5 + 1] = -1;
					array4[num4++] = num5 + 1;
				}
				if (num7 > 0 && board[num5 - w] == num2)
				{
					board[num5 - w] = -1;
					array4[num4++] = num5 - w;
				}
				if (num7 + 1 < h && board[num5 + w] == num2)
				{
					board[num5 + w] = -1;
					array4[num4++] = num5 + w;
				}
			}
			if (num4 != array2[num])
			{
				return "disconnected-itemid:" + value.GroupNames[num];
			}
		}
		return "";
		bool Paint(Placement z, int label)
		{
			foreach (Cell cell2 in z.Mask.Cells)
			{
				int num8 = z.X + cell2.X;
				int num9 = z.Y + cell2.Y;
				if ((uint)num8 >= (uint)w || (uint)num9 >= (uint)h || !p.Usable[num8, num9] || board[num9 * w + num8] != 0)
				{
					return false;
				}
				board[num9 * w + num8] = label;
			}
			return true;
		}
	}
}
