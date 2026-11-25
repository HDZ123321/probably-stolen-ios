using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartInventoryArrange.Core;

public static class GunUnlockBound
{
	public sealed record Proof(int Value, int Isolated, int OddPairOnly, string Components, bool Truncated);

	private sealed record ShapeClass(int Count, ShapeMask[] Poses);

	private sealed record Neighbor(int Class, int Dx, ShapeMask Pose);

	private const int ProbeLimit = 250000;

	public static bool IsGun(LayoutItem item)
	{
		return item.Categories.Contains<string>("FIREARM", StringComparer.Ordinal);
	}

	public static bool HasMovableGun(LayoutProblem p)
	{
		return p.Items.Any(IsGun);
	}

	public static Proof Analyze(LayoutProblem p)
	{
		return Analyze(p, null);
	}

	internal static Proof Analyze(LayoutProblem p, GenerationWork? work)
	{
		work?.Debit(WorkStage.Proof, 25000 + 350L * (long)p.Items.Count);
		if (work != null)
		{
			foreach (LayoutItem item in p.Items)
			{
				if (!IsGun(item))
				{
					continue;
				}
				foreach (Orientation orientation in item.Orientations)
				{
					work.Debit(WorkStage.Proof, 700 + 120L * (long)orientation.Mask.Area);
				}
			}
		}
		ShapeClass[] types = (from g in (from i in p.Items.Where(IsGun)
				select (from g in (from o in i.Orientations
						select o.Mask into m
						where m.Width <= m.Height && m.Width <= p.Width && m.Height <= p.Height
						select m).GroupBy<ShapeMask, string>((ShapeMask m) => m.Signature, StringComparer.Ordinal)
					select g.First()).OrderBy<ShapeMask, string>((ShapeMask m) => m.Signature, StringComparer.Ordinal).ToArray()).GroupBy<ShapeMask[], string>((ShapeMask[] a) => string.Join("|", a.Select((ShapeMask m) => m.Signature)), StringComparer.Ordinal).OrderBy<IGrouping<string, ShapeMask[]>, string>((IGrouping<string, ShapeMask[]> g) => g.Key, StringComparer.Ordinal)
			select new ShapeClass(g.Count(), g.First())).ToArray();
		if (types.Length == 0)
		{
			return new Proof(0, 0, 0, "", Truncated: false);
		}
		int num = 0;
		int num2 = types.Length;
		int[] parent = Enumerable.Range(0, num2).ToArray();
		bool[] edges = new bool[num2];
		bool[] triple = new bool[num2];
		Dictionary<ShapeMask, HashSet<Cell>> cells = new Dictionary<ShapeMask, HashSet<Cell>>();
		for (int num3 = 0; num3 < num2; num3++)
		{
			ShapeMask[] poses = types[num3].Poses;
			foreach (ShapeMask shapeMask in poses)
			{
				List<Neighbor> list = new List<Neighbor>();
				for (int num5 = 0; num5 < num2; num5++)
				{
					work?.Debit(WorkStage.Proof, 80 + 80L * (long)types[num5].Poses.Length);
					if (num3 == num5 && types[num3].Count < 2)
					{
						continue;
					}
					ShapeMask[] poses2 = types[num5].Poses;
					foreach (ShapeMask shapeMask2 in poses2)
					{
						if (shapeMask2.Height != shapeMask.Height)
						{
							continue;
						}
						for (int num7 = 1 - shapeMask2.Width; num7 < shapeMask.Width; num7++)
						{
							work?.Debit(WorkStage.Proof, 120L);
							if (++num > 250000)
							{
								return new Proof(0, 0, 0, "proof-work-cap", Truncated: true);
							}
							if (Math.Max(shapeMask.Width, num7 + shapeMask2.Width) - Math.Min(0, num7) <= p.Width && Disjoint(shapeMask, 0, shapeMask2, num7))
							{
								list.Add(new Neighbor(num5, num7, shapeMask2));
								edges[num3] = (edges[num5] = true);
								parent[Root(num5)] = Root(num3);
							}
						}
					}
				}
				if (triple[num3])
				{
					continue;
				}
				for (int num8 = 0; num8 < list.Count; num8++)
				{
					if (triple[num3])
					{
						break;
					}
					for (int num9 = 0; num9 < num8; num9++)
					{
						work?.Debit(WorkStage.Proof, 130L);
						if (++num > 250000)
						{
							return new Proof(0, 0, 0, "proof-work-cap", Truncated: true);
						}
						Neighbor neighbor = list[num8];
						Neighbor neighbor2 = list[num9];
						if ((neighbor.Class != neighbor2.Class || types[neighbor.Class].Count >= ((neighbor.Class == num3) ? 3 : 2)) && Math.Max(shapeMask.Width, Math.Max(neighbor.Dx + neighbor.Pose.Width, neighbor2.Dx + neighbor2.Pose.Width)) - Math.Min(0, Math.Min(neighbor.Dx, neighbor2.Dx)) <= p.Width && Disjoint(neighbor.Pose, neighbor.Dx, neighbor2.Pose, neighbor2.Dx))
						{
							triple[num3] = true;
							break;
						}
					}
				}
			}
		}
		int num10 = (from i in Enumerable.Range(0, num2)
			where !edges[i]
			select i).Sum((int i) => types[i].Count);
		int num11 = 0;
		List<string> list2 = new List<string>();
		foreach (IGrouping<int, int> item2 in (from i in Enumerable.Range(0, num2)
			where edges[i]
			select i).GroupBy(Root))
		{
			int num12 = item2.Sum((int i) => types[i].Count);
			bool flag = !item2.Any((int i) => triple[i]);
			if (flag && (num12 & 1) != 0)
			{
				num11++;
			}
			string arg = string.Join("/", from h in (from m in item2.SelectMany((int i) => types[i].Poses)
					select m.Height).Distinct()
				orderby h
				select h);
			list2.Add(string.Format("{0}@{1}/{2}", num12, arg, flag ? "pair-only" : "may-triple"));
		}
		return new Proof(num10 + num11, num10, num11, string.Join(";", list2), Truncated: false);
		bool Disjoint(ShapeMask a, int x, ShapeMask b, int y)
		{
			work?.Debit(WorkStage.Proof, 90 + 35L * (long)(a.Area + b.Area));
			if (x + a.Width <= y || y + b.Width <= x)
			{
				return true;
			}
			if (!cells.TryGetValue(a, out HashSet<Cell> value))
			{
				cells.Add(a, value = a.Cells.ToHashSet());
			}
			foreach (Cell cell in b.Cells)
			{
				if (value.Contains(new Cell(cell.X + y - x, cell.Y)))
				{
					return false;
				}
			}
			return true;
		}
		int Root(int j)
		{
			while (parent[j] != j)
			{
				j = parent[j];
			}
			return j;
		}
	}

	public static bool Certifies(BlockSegmentChecks.Counts counts, int heightBound, int gunBound)
	{
		if (counts.H == heightBound && counts.B == 0 && counts.E == 0)
		{
			return counts.GunUnlock == gunBound;
		}
		return false;
	}
}
