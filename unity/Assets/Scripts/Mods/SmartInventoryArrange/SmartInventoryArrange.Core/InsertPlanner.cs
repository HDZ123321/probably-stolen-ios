using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace SmartInventoryArrange.Core;

public static class InsertPlanner
{
	internal enum Pass
	{
		Combined,
		LocalOnly,
		GlobalOnly
	}

	public static InsertPlan Plan(LayoutProblem residents, IReadOnlyList<Placement> originals, IReadOnlyList<LayoutItem> incoming, Func<bool> cancelled, int nodeBudget = 250000)
	{
		return Plan(residents, originals, incoming, cancelled, nodeBudget, null);
	}

	private static (LayoutItem[] Sorted, int Fit) AreaBound(IReadOnlyList<LayoutItem> incoming, int free)
	{
		LayoutItem[] array = incoming.OrderBy((LayoutItem i) => i.Area).ThenBy<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal).ToArray();
		int num = 0;
		int num2 = 0;
		LayoutItem[] array2 = array;
		foreach (LayoutItem layoutItem in array2)
		{
			if (num + layoutItem.Area > free)
			{
				break;
			}
			num += layoutItem.Area;
			num2++;
		}
		return (Sorted: array, Fit: num2);
	}

	private static LayoutItem[][] CandidateSubsets(IReadOnlyList<LayoutItem> incoming, LayoutItem[] small, int fit, int free, int betterThan)
	{
		return (from size in new int[4]
			{
				incoming.Count,
				fit,
				Math.Max(1, fit / 2),
				1
			}.Distinct()
			where size > betterThan && size <= incoming.Count
			select (size != incoming.Count) ? small.Take(size).ToArray() : incoming.ToArray() into extra
			where extra.Sum((LayoutItem i) => i.Area) <= free
			select extra).ToArray();
	}

	internal static bool MightImprove(LayoutProblem page, IReadOnlyList<Placement> before, IReadOnlyList<LayoutItem> incoming, int betterThan)
	{
		return MightImproveCore(page, before, incoming, betterThan, null);
	}

	internal static bool MightImproveCore(LayoutProblem page, IReadOnlyList<Placement> before, IReadOnlyList<LayoutItem> incoming, int betterThan, InsertWork.Page? work)
	{
		if (work != null && !work.Try(InsertWork.Stage.Feasibility, FeasibilityUnits(page, incoming)))
		{
			return false;
		}
		InsertFeasibility insertFeasibility = new InsertFeasibility(page, before);
		var (small, fit) = AreaBound(incoming, insertFeasibility.FreeAfterResidents);
		if (work == null || work.Proof)
		{
			return CandidateSubsets(incoming, small, fit, insertFeasibility.FreeAfterResidents, betterThan).Any(insertFeasibility.CouldPlace);
		}
		return true;
	}

	private static int FeasibilityUnits(LayoutProblem page, IEnumerable<LayoutItem> items)
	{
		long num = 0L;
		foreach (LayoutItem item in items)
		{
			foreach (Orientation orientation in item.Orientations)
			{
				num += (long)orientation.Mask.Area * (long)Math.Max(0, page.Height - orientation.Mask.Height + 1) * ((page.Width <= 64) ? 1 : Math.Max(0, page.Width - orientation.Mask.Width + 1));
			}
		}
		return (int)Math.Min(2147483647L, num / 8);
	}

	internal static InsertPlan Plan(LayoutProblem residents, IReadOnlyList<Placement> originals, IReadOnlyList<LayoutItem> incoming, Func<bool> cancelled, int nodeBudget, Cell? drop, Pass pass = Pass.Combined, InsertWork.Page? work = null, int betterThan = 0)
	{
		if (nodeBudget < 1 || incoming.Count == 0)
		{
			throw new ArgumentException("Incoming items and positive shared budget required.");
		}
		if (work != null && !work.Try(InsertWork.Stage.Input, incoming.Count))
		{
			return new InsertPlan(residents, Array.Empty<Placement>(), Array.Empty<string>(), Complete: false, Direct: false, 0L, 0, 0.0)
			{
				SearchStop = "input-budget"
			};
		}
		if (!Native34Solver.ValidateLayout(residents, originals))
		{
			throw new ArgumentException("Resident snapshot must be complete and legal.");
		}
		long nodes = 0L;
		int attempts = 0;
		Dictionary<string, int> categoryOrder = new Dictionary<string, int>(residents.CategoryOrder, StringComparer.Ordinal);
		foreach (string item2 in incoming.Select((LayoutItem i) => i.PrimaryCategory).Distinct<string>(StringComparer.Ordinal).OrderBy<string, string>((string x) => x, StringComparer.Ordinal))
		{
			if (!categoryOrder.ContainsKey(item2))
			{
				categoryOrder[item2] = categoryOrder.Count;
			}
		}
		bool flag = false;
		bool[,] array = new bool[residents.Width, residents.Height];
		foreach (Placement item3 in residents.Fixed.Concat(originals))
		{
			foreach (Cell cell2 in item3.Mask.Cells)
			{
				array[item3.X + cell2.X, item3.Y + cell2.Y] = true;
			}
		}
		List<Placement> list = originals.ToList();
		bool flag2 = pass != Pass.GlobalOnly;
		int num3;
		foreach (LayoutItem item4 in incoming)
		{
			if (pass == Pass.GlobalOnly)
			{
				break;
			}
			Check();
			Placement placement = null;
			foreach (Orientation orientation in item4.Orientations)
			{
				for (int num = 0; num + orientation.Mask.Height <= residents.Height; num++)
				{
					if (!(placement == null))
					{
						break;
					}
					if (flag)
					{
						break;
					}
					for (int num2 = 0; num2 + orientation.Mask.Width <= residents.Width; num2++)
					{
						if (!(placement == null))
						{
							break;
						}
						if ((num2 & 0x1F) == 0)
						{
							Check();
						}
						if (work != null && !work.Try(InsertWork.Stage.Direct, orientation.Mask.Area))
						{
							flag = true;
							break;
						}
						bool flag3 = true;
						Cell[] rawCells = orientation.Mask.RawCells;
						for (num3 = 0; num3 < rawCells.Length; num3++)
						{
							Cell cell = rawCells[num3];
							if (!residents.Usable[num2 + cell.X, num + cell.Y] || array[num2 + cell.X, num + cell.Y])
							{
								flag3 = false;
								break;
							}
						}
						if (flag3)
						{
							placement = new Placement(item4.StableId, num2, num, orientation.GameOrientation, orientation.Mask, item4.PrimaryCategory, orientation.Rotated);
						}
					}
				}
				if (placement != null || flag)
				{
					break;
				}
			}
			if (placement == null)
			{
				flag2 = false;
				break;
			}
			list.Add(placement);
			foreach (Cell cell3 in placement.Mask.Cells)
			{
				array[placement.X + cell3.X, placement.Y + cell3.Y] = true;
			}
		}
		if (flag2)
		{
			LayoutProblem p = Union(incoming.ToArray());
			if (!Native34Solver.ValidateLayout(p, list))
			{
				throw new InvalidOperationException("Direct insertion geometry invalid.");
			}
			return Done(p, list, incoming.ToArray(), direct: true)with
			{
				SearchStop = "direct",
				MaxByArea = incoming.Count
			};
		}
		int num4 = 0;
		bool[,] usable = residents.Usable;
		num3 = usable.GetUpperBound(0);
		int upperBound = usable.GetUpperBound(1);
		for (int num5 = usable.GetLowerBound(0); num5 <= num3; num5++)
		{
			for (int num6 = usable.GetLowerBound(1); num6 <= upperBound; num6++)
			{
				if (usable[num5, num6])
				{
					num4++;
				}
			}
		}
		num4 -= originals.Sum((Placement q) => q.Mask.Area) + residents.Fixed.Sum((Placement q) => q.Mask.Area);
		(LayoutItem[], int) tuple = AreaBound(incoming, num4);
		LayoutItem[] item = tuple.Item1;
		int fit = tuple.Item2;
		InsertFeasibility proof = null;
		if (work != null && !work.Stopped && list.Count == originals.Count && pass != Pass.GlobalOnly && work.Try(InsertWork.Stage.Feasibility, FeasibilityUnits(residents, incoming)))
		{
			Check();
			proof = new InsertFeasibility(residents, originals);
			if (work.Proof && !proof.AnyIncoming(incoming))
			{
				work.NoteEarlyStop();
				return new InsertPlan(residents, Array.Empty<Placement>(), Array.Empty<string>(), Complete: false, Direct: false, 0L, 0, 0.0)
				{
					SearchStop = "necessary-local",
					MaxByArea = 0
				};
			}
		}
		int localProbes = 0;
		bool localBudgetLimited = flag;
		bool flag4 = false;
		Placement[] localCandidate = null;
		LayoutItem[] localExtra = Array.Empty<LayoutItem>();
		int localMoves = 0;
		if (pass != Pass.GlobalOnly && fit > 0 && (originals.Count > 0 || incoming.Count > 1))
		{
			Check();
			if (list.Count - originals.Count == fit)
			{
				localCandidate = list.ToArray();
			}
			else if (work == null || work.Try(InsertWork.Stage.LocalSetup))
			{
				LocalInsertPlanner localInsertPlanner = new LocalInsertPlanner(residents, originals, incoming, drop, cancelled, exactDrop: false, work);
				localCandidate = localInsertPlanner.Find(list, fit);
				localProbes = localInsertPlanner.Probes;
				localBudgetLimited = localInsertPlanner.BudgetLimited || (work?.Stopped ?? false);
				localMoves = localInsertPlanner.Moves;
			}
			else
			{
				localBudgetLimited = true;
				if (list.Count > originals.Count)
				{
					localCandidate = list.ToArray();
				}
			}
			if (localCandidate != null)
			{
				HashSet<string> ids = new HashSet<string>(from placement2 in localCandidate.Skip(originals.Count)
					select placement2.StableId, StringComparer.Ordinal);
				localExtra = incoming.Where((LayoutItem i) => ids.Contains(i.StableId)).ToArray();
				if (localExtra.Length == fit)
				{
					return LocalResult();
				}
			}
		}
		if (pass == Pass.LocalOnly)
		{
			if (localCandidate != null)
			{
				return LocalResult();
			}
			return new InsertPlan(residents, Array.Empty<Placement>(), Array.Empty<string>(), Complete: false, Direct: false, 0L, 0, 0.0)
			{
				LocalProbes = localProbes,
				LocalBudgetLimited = localBudgetLimited,
				MaxByArea = fit,
				SearchStop = "local-exhausted"
			};
		}
		Check();
		if (work != null && !work.Try(InsertWork.Stage.Subsets, incoming.Count * 4))
		{
			if (localCandidate == null)
			{
				return new InsertPlan(residents, Array.Empty<Placement>(), Array.Empty<string>(), Complete: false, Direct: false, 0L, 0, 0.0)
				{
					SearchStop = "subset-budget",
					MaxByArea = fit
				};
			}
			return LocalResult();
		}
		LayoutItem[][] array2 = CandidateSubsets(incoming, item, fit, num4, Math.Max(localExtra.Length, betterThan));
		if (array2.Length != 0 && work != null && work.Try(InsertWork.Stage.Feasibility, (int)Math.Min(2147483647L, (long)array2.Length * (long)FeasibilityUnits(residents, residents.Items.Concat(incoming)))))
		{
			if (proof == null)
			{
				proof = new InsertFeasibility(residents, originals);
			}
			if (work.Proof && !array2.Any((LayoutItem[] extra) => proof.CouldPlace(residents.Items.Concat(extra).ToArray())))
			{
				work.NoteEarlyStop();
				if (localCandidate != null)
				{
					return LocalResult();
				}
				return new InsertPlan(residents, Array.Empty<Placement>(), Array.Empty<string>(), Complete: false, Direct: false, 0L, 0, 0.0)
				{
					SearchStop = "necessary-global",
					MaxByArea = fit
				};
			}
		}
		for (int num7 = 0; num7 < array2.Length; num7++)
		{
			Check();
			LayoutItem[] array3 = array2[num7];
			if (work != null && !work.Try(InsertWork.Stage.GlobalSetup, residents.Items.Count + array3.Length))
			{
				flag4 = true;
				break;
			}
			LayoutProblem p2 = Union(array3);
			attempts++;
			using Native34Solver.SearchSession searchSession = new Native34Solver().StartBudgetedInsert(p2, originals, array3.Select((LayoutItem i) => i.StableId).ToArray(), work);
			if (searchSession == null)
			{
				flag4 = true;
				break;
			}
			int num8 = Math.Max(1, (nodeBudget - (int)nodes) / (array2.Length - num7));
			int num9 = 0;
			bool flag5 = true;
			while (num9 < num8)
			{
				Check();
				Native34Solver.SearchProgress searchProgress = searchSession.Advance(Math.Min(25000, num8 - num9), 16, CancellationToken.None, work);
				num9 += (int)searchProgress.NewNodes;
				nodes += searchProgress.NewNodes;
				if (searchProgress.Result.Complete)
				{
					return Done(p2, searchProgress.Result.Placements, array3, direct: false)with
					{
						LocalProbes = localProbes,
						LocalBudgetLimited = localBudgetLimited,
						MaxByArea = fit,
						SearchStop = "global"
					};
				}
				flag5 = searchProgress.CanContinue;
				if (!searchProgress.CanContinue || searchProgress.NewNodes == 0L || (work != null && work.Stopped))
				{
					break;
				}
			}
			flag4 |= (flag5 && num9 >= num8) || (work?.Stopped ?? false);
			if (nodes >= nodeBudget || (work != null && work.Stopped))
			{
				break;
			}
			continue;
		}
		if (localCandidate != null)
		{
			return LocalResult();
		}
		return new InsertPlan(residents, Array.Empty<Placement>(), Array.Empty<string>(), Complete: false, Direct: false, nodes, attempts, 0.0)
		{
			LocalProbes = localProbes,
			LocalBudgetLimited = localBudgetLimited,
			MaxByArea = fit,
			SearchStop = ((array2.Length == 0) ? "insufficient-area" : (flag4 ? "global-budget" : "routes-exhausted"))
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
			LayoutProblem p3 = Union(localExtra);
			if (!Native34Solver.ValidateLayout(p3, localCandidate))
			{
				throw new InvalidOperationException("Local insertion geometry invalid.");
			}
			return Done(p3, localCandidate, localExtra, localMoves == 0)with
			{
				LocalMoves = localMoves,
				LocalProbes = localProbes,
				LocalBudgetLimited = localBudgetLimited,
				MaxByArea = fit,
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
