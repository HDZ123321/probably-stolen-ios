using System;
using System.Collections.Generic;
using System.Linq;

namespace SiaTemplate63.Core;

public static class InsertPlanner
{
	public static InsertPlan Plan(LayoutProblem residents, IReadOnlyList<Placement> originals, IReadOnlyList<LayoutItem> incoming, Func<bool> cancelled, int nodeBudget = 250000)
	{
		return Plan(residents, originals, incoming, cancelled, nodeBudget, null);
	}

	internal static InsertPlan Plan(LayoutProblem residents, IReadOnlyList<Placement> originals, IReadOnlyList<LayoutItem> incoming, Func<bool> cancelled, int nodeBudget, Cell? drop)
	{
		if (!Native34Solver.ValidateLayout(residents, originals))
		{
			throw new ArgumentException("Resident snapshot must be complete and legal.");
		}
		if (nodeBudget < 1 || incoming.Count == 0)
		{
			throw new ArgumentException("Incoming items and positive shared budget required.");
		}
		long nodes = 0L;
		int attempts = 0;
		Dictionary<string, int> categoryOrder = new Dictionary<string, int>(residents.CategoryOrder, StringComparer.Ordinal);
		foreach (string item in incoming.Select((LayoutItem i) => i.PrimaryCategory).Distinct<string>(StringComparer.Ordinal).OrderBy<string, string>((string result) => result, StringComparer.Ordinal))
		{
			if (!categoryOrder.ContainsKey(item))
			{
				categoryOrder[item] = categoryOrder.Count;
			}
		}
		bool[,] used = new bool[residents.Width, residents.Height];
		foreach (Placement item2 in residents.Fixed.Concat(originals))
		{
			foreach (Cell cell in item2.Mask.Cells)
			{
				used[item2.X + cell.X, item2.Y + cell.Y] = true;
			}
		}
		List<Placement> list = originals.ToList();
		bool flag = true;
		foreach (LayoutItem item3 in incoming)
		{
			Check();
			Placement placement = null;
			foreach (Orientation orientation in item3.Orientations)
			{
				for (int y = 0; y + orientation.Mask.Height <= residents.Height; y++)
				{
					if (!(placement == null))
					{
						break;
					}
					int x;
					for (x = 0; x + orientation.Mask.Width <= residents.Width; x++)
					{
						if (!(placement == null))
						{
							break;
						}
						if ((x & 0x1F) == 0)
						{
							Check();
						}
						if (orientation.Mask.Cells.All((Cell c) => residents.Usable[x + c.X, y + c.Y] && !used[x + c.X, y + c.Y]))
						{
							placement = new Placement(item3.StableId, x, y, orientation.GameOrientation, orientation.Mask, item3.PrimaryCategory, orientation.Rotated);
						}
					}
				}
				if (placement != null)
				{
					break;
				}
			}
			if (placement == null)
			{
				flag = false;
				break;
			}
			list.Add(placement);
			foreach (Cell cell2 in placement.Mask.Cells)
			{
				used[placement.X + cell2.X, placement.Y + cell2.Y] = true;
			}
		}
		if (flag)
		{
			LayoutProblem p = Union(incoming.ToArray());
			if (!Native34Solver.ValidateLayout(p, list))
			{
				throw new InvalidOperationException("Direct insertion geometry invalid.");
			}
			return Done(p, list, incoming.ToArray(), direct: true)with
			{
				SearchStop = "direct"
			};
		}
		int free = 0;
		bool[,] usable = residents.Usable;
		int upperBound = usable.GetUpperBound(0);
		int upperBound2 = usable.GetUpperBound(1);
		for (int num = usable.GetLowerBound(0); num <= upperBound; num++)
		{
			for (int num2 = usable.GetLowerBound(1); num2 <= upperBound2; num2++)
			{
				if (usable[num, num2])
				{
					free++;
				}
			}
		}
		free -= originals.Sum((Placement q) => q.Mask.Area) + residents.Fixed.Sum((Placement q) => q.Mask.Area);
		LayoutItem[] small = incoming.OrderBy((LayoutItem i) => i.Area).ThenBy<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal).ToArray();
		int num3 = 0;
		int num4 = 0;
		LayoutItem[] array = small;
		foreach (LayoutItem layoutItem in array)
		{
			if (num3 + layoutItem.Area > free)
			{
				break;
			}
			num3 += layoutItem.Area;
			num4++;
		}
		int localProbes = 0;
		bool localBudgetLimited = false;
		bool flag2 = false;
		Placement[] localCandidate = null;
		LayoutItem[] localExtra = Array.Empty<LayoutItem>();
		int localMoves = 0;
		if (num4 > 0 && (originals.Count > 0 || incoming.Count > 1))
		{
			Check();
			if (list.Count - originals.Count == num4)
			{
				localCandidate = list.ToArray();
			}
			else
			{
				LocalInsertPlanner localInsertPlanner = new LocalInsertPlanner(residents, originals, incoming, drop, cancelled);
				localCandidate = localInsertPlanner.Find(list, num4);
				localProbes = localInsertPlanner.Probes;
				localBudgetLimited = localInsertPlanner.BudgetLimited;
				localMoves = localInsertPlanner.Moves;
			}
			if (localCandidate != null)
			{
				HashSet<string> ids = new HashSet<string>(from placement2 in localCandidate.Skip(originals.Count)
					select placement2.StableId, StringComparer.Ordinal);
				localExtra = incoming.Where((LayoutItem i) => ids.Contains(i.StableId)).ToArray();
				if (localExtra.Length == num4)
				{
					return LocalResult();
				}
			}
		}
		Check();
		LayoutItem[][] array2 = (from size in new int[4]
			{
				incoming.Count,
				num4,
				Math.Max(1, num4 / 2),
				1
			}.Distinct()
			where size > localExtra.Length && size <= incoming.Count
			select (size != incoming.Count) ? small.Take(size).ToArray() : incoming.ToArray() into extra
			where extra.Sum((LayoutItem i) => i.Area) <= free
			select extra).ToArray();
		for (int num5 = 0; num5 < array2.Length; num5++)
		{
			Check();
			LayoutItem[] array3 = array2[num5];
			LayoutProblem layoutProblem = Union(array3);
			attempts++;
			using Native34Solver.SearchSession searchSession = new Native34Solver().CreateInsertionSession(layoutProblem, originals, array3.Select((LayoutItem i) => i.StableId).ToArray());
			int num6 = Math.Max(1, (nodeBudget - (int)nodes) / (array2.Length - num5));
			int num7 = 0;
			bool flag3 = true;
			while (num7 < num6)
			{
				Check();
				Native34Solver.SearchProgress searchProgress = searchSession.Advance(Math.Min(25000, num6 - num7), 16);
				num7 += (int)searchProgress.NewNodes;
				nodes += searchProgress.NewNodes;
				if (searchProgress.Result.Complete)
				{
					return Done(layoutProblem, searchProgress.Result.Placements, array3, direct: false)with
					{
						LocalProbes = localProbes,
						LocalBudgetLimited = localBudgetLimited,
						SearchStop = "global"
					};
				}
				flag3 = searchProgress.CanContinue;
				if (!searchProgress.CanContinue || searchProgress.NewNodes == 0L)
				{
					break;
				}
			}
			flag2 = flag2 || (flag3 && num7 >= num6);
			if (nodes >= nodeBudget)
			{
				break;
			}
		}
		if (localCandidate != null)
		{
			return LocalResult();
		}
		return new InsertPlan(residents, Array.Empty<Placement>(), Array.Empty<string>(), Complete: false, Direct: false, nodes, attempts, 0.0)
		{
			LocalProbes = localProbes,
			LocalBudgetLimited = localBudgetLimited,
			SearchStop = ((array2.Length == 0) ? "insufficient-area" : (flag2 ? "global-budget" : "routes-exhausted"))
		};
		void Check()
		{
			if (cancelled())
			{
				throw new OperationCanceledException("Insertion request superseded or cancelled.");
			}
		}
		InsertPlan Done(LayoutProblem problem, IReadOnlyList<Placement> q, LayoutItem[] extra, bool direct)
		{
			return new InsertPlan(problem, q, extra.Select((LayoutItem i) => i.StableId).ToArray(), Complete: true, direct, nodes, attempts, 0.0);
		}
		InsertPlan LocalResult()
		{
			LayoutProblem p2 = Union(localExtra);
			if (!Native34Solver.ValidateLayout(p2, localCandidate))
			{
				throw new InvalidOperationException("Local insertion geometry invalid.");
			}
			return Done(p2, localCandidate, localExtra, localMoves == 0)with
			{
				LocalMoves = localMoves,
				LocalProbes = localProbes,
				LocalBudgetLimited = localBudgetLimited,
				SearchStop = ((localExtra.Length == incoming.Count) ? "local" : "local-partial")
			};
		}
		LayoutProblem Union(LayoutItem[] extra)
		{
			return new LayoutProblem
			{
				Width = residents.Width,
				Height = residents.Height,
				Usable = residents.Usable,
				Fixed = residents.Fixed,
				Items = residents.Items.Concat(extra).ToArray(),
				CategoryOrder = categoryOrder
			};
		}
	}
}
