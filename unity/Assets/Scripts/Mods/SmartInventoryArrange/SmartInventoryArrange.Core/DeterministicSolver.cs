using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace SmartInventoryArrange.Core;

public sealed class DeterministicSolver
{
	private sealed class State
	{
		public bool[,] Occupied = new bool[0, 0];

		public List<Placement> Placements = new List<Placement>();

		public LayoutScore Score;
	}

	private enum PackingHeuristic
	{
		BestShortSideFit,
		BestAreaFit,
		BottomLeft,
		ContactPoint,
		CategoryContact
	}

	private readonly record struct FreeRect(int X, int Y, int Width, int Height)
	{
		public int Right => X + Width;

		public int Bottom => Y + Height;

		public int Area => Width * Height;

		public bool Contains(int x, int y, int width, int height)
		{
			if (x >= X && y >= Y && x + width <= Right)
			{
				return y + height <= Bottom;
			}
			return false;
		}

		public bool Contains(FreeRect other)
		{
			if (other.X >= X && other.Y >= Y && other.Right <= Right)
			{
				return other.Bottom <= Bottom;
			}
			return false;
		}
	}

	private sealed record AtomicBlock(string Key, string Category, IReadOnlyList<(LayoutItem item, Orientation orientation, int dx, int dy)> Entries, int Width, int Height, int Order);

	private sealed class BlockState
	{
		public bool[,] Occupied = new bool[0, 0];

		public List<Placement> Placements = new List<Placement>();

		public int Bottom;

		public int Raggedness;

		public int CategoryPenalty;

		public string Tie = string.Empty;

		public string VisualTie = string.Empty;
	}

	private Stopwatch? _activeWatch;

	public int BeamWidth { get; init; } = 32;

	public int CandidatesPerState { get; init; } = 24;

	public TimeSpan TimeBudget { get; init; } = TimeSpan.FromMilliseconds(250.0);

	public string Diagnostic { get; private set; } = string.Empty;

	private bool OutOfTime()
	{
		if (_activeWatch != null)
		{
			return _activeWatch.Elapsed >= TimeBudget;
		}
		return false;
	}

	public static double OccupancyRatio(LayoutProblem p)
	{
		int num = 0;
		for (int i = 0; i < p.Height; i++)
		{
			for (int j = 0; j < p.Width; j++)
			{
				if (p.Usable[j, i])
				{
					num++;
				}
			}
		}
		if (num == 0)
		{
			return 1.0;
		}
		return Math.Clamp((double)(p.Fixed.Sum((Placement x) => x.Mask.Area) + p.Items.Sum((LayoutItem x) => x.Area)) / (double)num, 0.0, 1.0);
	}

	public static string DensityMode(LayoutProblem p)
	{
		double num = OccupancyRatio(p);
		if (!(num >= 0.92))
		{
			if (!(num >= 0.8))
			{
				return "aesthetic";
			}
			return "balanced";
		}
		return "dense";
	}

	private static (string name, int a, int b)[] ComparisonFields(LayoutProblem p, LayoutScore a, LayoutScore b)
	{
		string text = DensityMode(p);
		if (!(text == "dense"))
		{
			if (!(text == "balanced"))
			{
				return new(string, int, int)[20]
				{
					("placedCount", a.PlacedCount, b.PlacedCount),
					("placedArea", a.PlacedArea, b.PlacedArea),
					("typeRegions", a.NegativeTypeRuns, b.NegativeTypeRuns),
					("typeRows", a.SameTypeRowAlignment, b.SameTypeRowAlignment),
					("typeEdges", a.SameTypeHorizontalContact, b.SameTypeHorizontalContact),
					("cohortRegions", a.NegativeCohortRuns, b.NegativeCohortRuns),
					("cohortRows", a.CohortRowAlignment, b.CohortRowAlignment),
					("cohortEdges", a.CohortHorizontalContact, b.CohortHorizontalContact),
					("orientationConsistency", a.OrientationConsistency, b.OrientationConsistency),
					("verticalPreference", a.VerticalPreference, b.VerticalPreference),
					("priorityOrder", a.PriorityOrderAlignment, b.PriorityOrderAlignment),
					("categoryOrder", a.CategoryOrderAlignment, b.CategoryOrderAlignment),
					("largeFirst", a.LargeFirstAlignment, b.LargeFirstAlignment),
					("typeContact", a.SameTypeContact, b.SameTypeContact),
					("categoryEdges", a.SameCategoryContact, b.SameCategoryContact),
					("topLeft", a.TopLeftCompactness, b.TopLeftCompactness),
					("edgeRegularity", a.RowRegularity, b.RowRegularity),
					("fragments", a.NegativeFragments, b.NegativeFragments),
					("categoryInterleaving", a.NegativeInterleaving, b.NegativeInterleaving),
					("rotations", a.NegativeRotations, b.NegativeRotations)
				};
			}
			return new(string, int, int)[17]
			{
				("placedCount", a.PlacedCount, b.PlacedCount),
				("placedArea", a.PlacedArea, b.PlacedArea),
				("typeRegions", a.NegativeTypeRuns, b.NegativeTypeRuns),
				("typeRows", a.SameTypeRowAlignment, b.SameTypeRowAlignment),
				("typeEdges", a.SameTypeHorizontalContact, b.SameTypeHorizontalContact),
				("cohortRegions", a.NegativeCohortRuns, b.NegativeCohortRuns),
				("fragments", a.NegativeFragments, b.NegativeFragments),
				("edgeRegularity", a.RowRegularity, b.RowRegularity),
				("categoryEdges", a.SameCategoryContact, b.SameCategoryContact),
				("categoryInterleaving", a.NegativeInterleaving, b.NegativeInterleaving),
				("priorityOrder", a.PriorityOrderAlignment, b.PriorityOrderAlignment),
				("categoryOrder", a.CategoryOrderAlignment, b.CategoryOrderAlignment),
				("largeFirst", a.LargeFirstAlignment, b.LargeFirstAlignment),
				("orientationConsistency", a.OrientationConsistency, b.OrientationConsistency),
				("verticalPreference", a.VerticalPreference, b.VerticalPreference),
				("rotations", a.NegativeRotations, b.NegativeRotations),
				("topLeft", a.TopLeftCompactness, b.TopLeftCompactness)
			};
		}
		return new(string, int, int)[18]
		{
			("placedCount", a.PlacedCount, b.PlacedCount),
			("placedArea", a.PlacedArea, b.PlacedArea),
			("typeRegions", a.NegativeTypeRuns, b.NegativeTypeRuns),
			("typeRows", a.SameTypeRowAlignment, b.SameTypeRowAlignment),
			("typeEdges", a.SameTypeHorizontalContact, b.SameTypeHorizontalContact),
			("cohortRegions", a.NegativeCohortRuns, b.NegativeCohortRuns),
			("cohortRows", a.CohortRowAlignment, b.CohortRowAlignment),
			("categoryEdges", a.SameCategoryContact, b.SameCategoryContact),
			("categoryInterleaving", a.NegativeInterleaving, b.NegativeInterleaving),
			("priorityOrder", a.PriorityOrderAlignment, b.PriorityOrderAlignment),
			("categoryOrder", a.CategoryOrderAlignment, b.CategoryOrderAlignment),
			("largeFirst", a.LargeFirstAlignment, b.LargeFirstAlignment),
			("fragments", a.NegativeFragments, b.NegativeFragments),
			("edgeRegularity", a.RowRegularity, b.RowRegularity),
			("orientationConsistency", a.OrientationConsistency, b.OrientationConsistency),
			("verticalPreference", a.VerticalPreference, b.VerticalPreference),
			("rotations", a.NegativeRotations, b.NegativeRotations),
			("topLeft", a.TopLeftCompactness, b.TopLeftCompactness)
		};
	}

	public static int CompareForProblem(LayoutProblem p, LayoutScore a, LayoutScore b)
	{
		(string, int, int)[] array = ComparisonFields(p, a, b);
		for (int i = 0; i < array.Length; i++)
		{
			(string, int, int) tuple = array[i];
			int num = tuple.Item2.CompareTo(tuple.Item3);
			if (num != 0)
			{
				return num;
			}
		}
		return -StringComparer.Ordinal.Compare(a.StableTie, b.StableTie);
	}

	public static string FirstDifferingMetric(LayoutProblem p, LayoutScore candidate, LayoutScore baseline)
	{
		(string, int, int)[] array = ComparisonFields(p, candidate, baseline);
		for (int i = 0; i < array.Length; i++)
		{
			(string, int, int) tuple = array[i];
			if (tuple.Item2 != tuple.Item3)
			{
				return $"{tuple.Item1}:candidate={tuple.Item2},baseline={tuple.Item3}";
			}
		}
		if (!StringComparer.Ordinal.Equals(candidate.StableTie, baseline.StableTie))
		{
			return "stableTie";
		}
		return "equal";
	}

	public LayoutResult Solve(LayoutProblem p, IReadOnlyList<Placement>? original = null)
	{
		ValidateProblem(p);
		string text = DensityMode(p);
		double num = OccupancyRatio(p);
		Stopwatch stopwatch = (_activeWatch = Stopwatch.StartNew());
		bool[,] baseOcc = new bool[p.Width, p.Height];
		for (int i = 0; i < p.Height; i++)
		{
			for (int j = 0; j < p.Width; j++)
			{
				baseOcc[j, i] = !p.Usable[j, i];
			}
		}
		foreach (Placement item2 in p.Fixed)
		{
			Mark(baseOcc, item2, value: true);
		}
		Dictionary<string, int> categoryArea = p.Items.GroupBy<LayoutItem, string>((LayoutItem layoutItem) => layoutItem.PrimaryCategory, StringComparer.Ordinal).ToDictionary<IGrouping<string, LayoutItem>, string, int>((IGrouping<string, LayoutItem> g) => g.Key, (IGrouping<string, LayoutItem> g) => g.Sum((LayoutItem layoutItem) => layoutItem.Area), StringComparer.Ordinal);
		LayoutItem[] array = p.Items.OrderBy((LayoutItem item2) => EstimateLegalPositions(p, baseOcc, item2)).ThenByDescending((LayoutItem layoutItem) => layoutItem.Complexity).ThenByDescending((LayoutItem layoutItem) => layoutItem.Area)
			.ThenByDescending((LayoutItem layoutItem) => layoutItem.Orientations.Max((Orientation o) => Math.Max(o.Mask.Width, o.Mask.Height)))
			.ThenBy((LayoutItem layoutItem) => layoutItem.Orientations.Count)
			.ThenBy<LayoutItem, string>((LayoutItem layoutItem) => layoutItem.StableId, StringComparer.Ordinal)
			.ToArray();
		LayoutItem[] array2 = VisualOrder(p, p.Items).ToArray();
		string diagnostic;
		string diagnostic2;
		Placement[][] obj = new Placement[2][]
		{
			AtomicSkylineBlocks(p, baseOcc, array2, portraitOnly: true, out diagnostic),
			AtomicSkylineBlocks(p, baseOcc, array2, portraitOnly: false, out diagnostic2)
		};
		Diagnostic = "atomic skyline: portrait=" + diagnostic + "; any=" + diagnostic2;
		State state = null;
		Placement[][] array3 = obj;
		foreach (Placement[] array4 in array3)
		{
			if (array4 != null && array4.Length == p.Items.Count)
			{
				bool[,] array5 = BuildOccupied(p, array4);
				LayoutScore layoutScore = Score(p, p.Fixed.Concat(array4).ToArray(), array5);
				State state2 = new State
				{
					Occupied = array5,
					Placements = p.Fixed.Concat(array4).ToList(),
					Score = layoutScore
				};
				if (state == null || CompareForProblem(p, layoutScore, state.Score) > 0)
				{
					state = state2;
				}
			}
		}
		if (text == "aesthetic" && state != null && state.Score.NegativeTypeRuns == 0)
		{
			Placement[] placements = state.Placements.Where((Placement x) => p.Fixed.All((Placement f) => f.StableId != x.StableId)).OrderBy<Placement, string>((Placement x) => x.StableId, StringComparer.Ordinal).ToArray();
			stopwatch.Stop();
			(int, int) tuple = FragmentMetrics(p, state.Occupied);
			Diagnostic = $"mode={text}, occupancy={num:P1}, complete atomic mixed-shape skyline-block seed";
			return new LayoutResult(Complete: true, placements, state.Score, UsedFallback: false, stopwatch.Elapsed >= TimeBudget, stopwatch.Elapsed, tuple.Item1, tuple.Item2);
		}
		List<Placement> placements2 = new List<Placement>(p.Fixed);
		List<State> list = new List<State>
		{
			new State
			{
				Occupied = baseOcc,
				Placements = placements2,
				Score = Score(p, placements2, baseOcc, includeStableTie: false)
			}
		};
		bool flag = false;
		LayoutItem[] array6 = array2;
		foreach (LayoutItem item in array6)
		{
			if (OutOfTime())
			{
				flag = true;
				break;
			}
			List<State> list2 = new List<State>();
			foreach (State item3 in list)
			{
				if (OutOfTime())
				{
					flag = true;
					break;
				}
				Placement[] array7 = EnumerateCandidates(p, item3, item, categoryArea).Take(CandidatesPerState).ToArray();
				foreach (Placement placement in array7)
				{
					if (OutOfTime())
					{
						flag = true;
						break;
					}
					bool[,] array8 = (bool[,])item3.Occupied.Clone();
					Mark(array8, placement, value: true);
					List<Placement> placements3 = new List<Placement>(item3.Placements) { placement };
					list2.Add(new State
					{
						Occupied = array8,
						Placements = placements3,
						Score = Score(p, placements3, array8, includeStableTie: false)
					});
				}
				if (flag)
				{
					break;
				}
			}
			if (flag || list2.Count == 0)
			{
				break;
			}
			list = list2.OrderByDescending((State s) => s.Score).ThenBy<State, string>((State s) => PlacementKey(s.Placements), StringComparer.Ordinal).Take(BeamWidth)
				.ToList();
		}
		State state3 = list.OrderByDescending((State s) => s.Score).ThenBy<State, string>((State s) => PlacementKey(s.Placements), StringComparer.Ordinal).First();
		state3.Score = Score(p, state3.Placements, state3.Occupied);
		Placement[] array9 = state3.Placements.Where((Placement x) => p.Fixed.All((Placement f) => f.StableId != x.StableId)).ToArray();
		bool flag2 = array9.Length == p.Items.Count;
		LayoutItem[] array10 = array2;
		LayoutItem[] array11 = (from layoutItem in p.Items
			orderby layoutItem.Area descending, layoutItem.Complexity descending
			select layoutItem).ThenBy<LayoutItem, string>((LayoutItem layoutItem) => layoutItem.StableId, StringComparer.Ordinal).ToArray();
		List<Placement[]> list3 = new List<Placement[]>
		{
			(text == "dense" && original != null) ? DenseSlotReassignment(p, original) : null,
			state?.Placements.Where((Placement x) => p.Fixed.All((Placement f) => f.StableId != x.StableId)).OrderBy<Placement, string>((Placement x) => x.StableId, StringComparer.Ordinal).ToArray(),
			GreedyShelfGroups(p, baseOcc, array10, allowHorizontal: false),
			GreedyShelfGroups(p, baseOcc, array10, allowHorizontal: true),
			GreedyFirstFit(p, baseOcc, array10, reverseX: false),
			GreedyFirstFit(p, baseOcc, array10, reverseX: true)
		};
		if (!OutOfTime())
		{
			LayoutItem[][] array12 = new LayoutItem[3][] { array10, array, array11 };
			foreach (LayoutItem[] items in array12)
			{
				PackingHeuristic[] array13 = (PackingHeuristic[])Enum.GetValues(typeof(PackingHeuristic));
				foreach (PackingHeuristic heuristic in array13)
				{
					if (OutOfTime())
					{
						flag = true;
						break;
					}
					list3.Add(GreedyMaxRects(p, baseOcc, items, heuristic, text == "dense"));
				}
			}
		}
		foreach (Placement[] item4 in list3)
		{
			if (item4 != null)
			{
				bool[,] array14 = BuildOccupied(p, item4);
				LayoutScore layoutScore2 = Score(p, p.Fixed.Concat(item4).ToArray(), array14);
				if (!flag2 || CompareForProblem(p, layoutScore2, state3.Score) > 0)
				{
					array9 = item4;
					flag2 = true;
					state3 = new State
					{
						Occupied = array14,
						Placements = p.Fixed.Concat(item4).ToList(),
						Score = layoutScore2
					};
				}
			}
		}
		if (!OutOfTime() && original != null && original.Count == p.Items.Count)
		{
			Placement[] array15 = ImproveCompleteLayout(p, original, stopwatch);
			if (array15 != null)
			{
				LayoutScore layoutScore3 = Evaluate(p, array15);
				if (!flag2 || CompareForProblem(p, layoutScore3, state3.Score) > 0)
				{
					array9 = array15;
					flag2 = true;
					bool[,] occupied = BuildOccupied(p, array15);
					state3 = new State
					{
						Occupied = occupied,
						Placements = p.Fixed.Concat(array15).ToList(),
						Score = layoutScore3
					};
				}
			}
		}
		if (!flag2)
		{
			Placement[] array16 = OriginalLayout(p);
			if (array16 != null)
			{
				bool[,] array17 = (bool[,])baseOcc.Clone();
				Placement[] array7 = array16;
				foreach (Placement p2 in array7)
				{
					Mark(array17, p2, value: true);
				}
				Placement[] placements4 = p.Fixed.Concat(array16).ToArray();
				stopwatch.Stop();
				var (holes, narrowFragments) = FragmentMetrics(p, array17);
				return new LayoutResult(Complete: true, array16, Score(p, placements4, array17), UsedFallback: true, flag, stopwatch.Elapsed, holes, narrowFragments);
			}
		}
		stopwatch.Stop();
		(int, int) tuple3 = FragmentMetrics(p, state3.Occupied);
		Diagnostic = $"mode={text}, occupancy={num:P1}; {Diagnostic}";
		return new LayoutResult(flag2, array9, state3.Score, UsedFallback: false, flag, stopwatch.Elapsed, tuple3.Item1, tuple3.Item2);
	}

	private static Placement[]? AtomicSkylineBlocks(LayoutProblem p, bool[,] baseOcc, IReadOnlyList<LayoutItem> items, bool portraitOnly, out string diagnostic)
	{
		diagnostic = "building";
		List<AtomicBlock> list = new List<AtomicBlock>();
		int num = 0;
		foreach (IGrouping<string, LayoutItem> item5 in items.GroupBy<LayoutItem, string>((LayoutItem i) => ItemTypeKey(i.StableId), StringComparer.Ordinal))
		{
			LayoutItem[] array = item5.OrderBy<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal).ToArray();
			List<(LayoutItem item, Orientation orientation, int dx, int dy)> list2 = new List<(LayoutItem item, Orientation orientation, int dx, int dy)>();
			int num2 = 0;
			int num3 = 0;
			int num4 = 0;
			int num5 = 0;
			LayoutItem[] array2 = array;
			foreach (LayoutItem layoutItem in array2)
			{
				Orientation orientation = PreferredOrientations(layoutItem, portraitOnly).FirstOrDefault();
				if (orientation == null)
				{
					diagnostic = "no " + (portraitOnly ? "portrait" : "legal") + " orientation for " + item5.Key + "/" + layoutItem.StableId;
					return null;
				}
				if (orientation.Mask.Width > p.Width)
				{
					diagnostic = "item wider than container: " + item5.Key + "/" + layoutItem.StableId;
					return null;
				}
				if (num2 > 0 && num2 + orientation.Mask.Width > p.Width)
				{
					num3 += num4;
					num2 = 0;
					num4 = 0;
				}
				if (num3 + orientation.Mask.Height > p.Height)
				{
					diagnostic = "wrapped family taller than container: " + item5.Key;
					return null;
				}
				list2.Add((layoutItem, orientation, num2, num3));
				num2 += orientation.Mask.Width;
				num5 = Math.Max(num5, num2);
				num4 = Math.Max(num4, orientation.Mask.Height);
			}
			int height = num3 + num4;
			list.Add(new AtomicBlock(item5.Key, array[0].PrimaryCategory, list2, num5, height, num++));
		}
		diagnostic = $"built {list.Count} mixed-shape families";
		List<BlockState> list3 = new List<BlockState>
		{
			new BlockState
			{
				Occupied = (bool[,])baseOcc.Clone()
			}
		};
		foreach (AtomicBlock item6 in list.OrderBy((AtomicBlock b) => b.Order))
		{
			List<BlockState> list4 = new List<BlockState>();
			foreach (BlockState item7 in list3)
			{
				List<(int x, int y, int bottom, int holes, int categoryDistance, int edge, string tie)> list5 = new List<(int x, int y, int bottom, int holes, int categoryDistance, int edge, string tie)>();
				for (int num7 = 0; num7 <= p.Width - item6.Width; num7++)
				{
					for (int num8 = 0; num8 <= p.Height - item6.Height; num8++)
					{
						bool flag = true;
						foreach (var entry in item6.Entries)
						{
							if (!Fits(p, item7.Occupied, entry.orientation.Mask, num7 + entry.dx, num8 + entry.dy))
							{
								flag = false;
								break;
							}
						}
						if (flag)
						{
							int item = num8 + item6.Height;
							int item2 = SkylineHoles(item7.Occupied, num7, num8, item6.Width);
							int item3 = CategoryBlockDistance(item7.Placements, item6.Category, num7, num8, item6.Width, item6.Height);
							int item4 = ((num7 == 0) ? 1 : 0);
							list5.Add((num7, num8, item, item2, item3, item4, $"{num8:D3},{num7:D3}"));
							break;
						}
					}
				}
				foreach (var item8 in (from v in list5
					orderby v.categoryDistance, v.bottom, v.holes, v.edge descending, v.y, v.x
					select v).ThenBy<(int, int, int, int, int, int, string), string>(((int x, int y, int bottom, int holes, int categoryDistance, int edge, string tie) v) => v.tie, StringComparer.Ordinal).Take(18))
				{
					bool[,] occupied = (bool[,])item7.Occupied.Clone();
					List<Placement> list6 = new List<Placement>(item7.Placements);
					foreach (var entry2 in item6.Entries)
					{
						Placement placement = new Placement(entry2.item.StableId, item8.Item1 + entry2.dx, item8.Item2 + entry2.dy, entry2.orientation.GameOrientation, entry2.orientation.Mask, entry2.item.PrimaryCategory, entry2.orientation.Rotated);
						Mark(occupied, placement, value: true);
						list6.Add(placement);
					}
					list4.Add(new BlockState
					{
						Occupied = occupied,
						Placements = list6,
						Bottom = Math.Max(item7.Bottom, item8.Item3),
						Raggedness = 0,
						CategoryPenalty = item7.CategoryPenalty + item8.Item5,
						Tie = string.Empty,
						VisualTie = item7.VisualTie + $"{item8.Item2:D3},{item8.Item1:D3};"
					});
				}
			}
			if (list4.Count == 0)
			{
				diagnostic = "no skyline position for " + item6.Key;
				return null;
			}
			list3 = (from s in list4
				orderby s.CategoryPenalty, s.Bottom
				select s).ThenBy<BlockState, string>((BlockState s) => s.VisualTie, StringComparer.Ordinal).Take(24).ToList();
		}
		return (from s in list3
			orderby s.CategoryPenalty, s.Bottom
			select s).ThenBy<BlockState, string>((BlockState s) => s.VisualTie, StringComparer.Ordinal).First().Placements.OrderBy<Placement, string>((Placement x) => x.StableId, StringComparer.Ordinal).ToArray();
	}

	private static int CategoryBlockDistance(IReadOnlyList<Placement> placed, string category, int x, int y, int width, int height)
	{
		int num = int.MaxValue;
		bool flag = false;
		int num2 = x + width;
		int num3 = y + height;
		foreach (Placement item in placed)
		{
			if (StringComparer.Ordinal.Equals(item.Category, category))
			{
				flag = true;
				int num4 = item.X + item.Mask.Width;
				int num5 = item.Y + item.Mask.Height;
				int num6 = Math.Max(0, Math.Max(item.X - num2, x - num4));
				int num7 = Math.Max(0, Math.Max(item.Y - num3, y - num5));
				num = Math.Min(num, num6 + num7);
			}
		}
		if (!flag)
		{
			return 0;
		}
		return num;
	}

	private static int SkylineHoles(bool[,] occupied, int x, int y, int width)
	{
		int num = 0;
		for (int i = x; i < x + width; i++)
		{
			for (int j = 0; j < y; j++)
			{
				if (!occupied[i, j])
				{
					num++;
				}
			}
		}
		return num;
	}

	private static Placement[]? GreedyShelfGroups(LayoutProblem p, bool[,] baseOcc, IReadOnlyList<LayoutItem> items, bool allowHorizontal)
	{
		bool[,] occupied = (bool[,])baseOcc.Clone();
		List<Placement> list = new List<Placement>();
		foreach (IGrouping<string, LayoutItem> item2 in items.GroupBy<LayoutItem, string>(ShelfCohortKey, StringComparer.Ordinal))
		{
			LayoutItem[] array = item2.OrderBy<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal).ToArray();
			Placement[] array2 = FindWholeRowPlan(p, occupied, array, portraitOnly: true);
			if (array2 == null && allowHorizontal)
			{
				array2 = FindWholeRowPlan(p, occupied, array, portraitOnly: false);
			}
			if (array2 != null)
			{
				Placement[] array3 = array2;
				foreach (Placement placement in array3)
				{
					Mark(occupied, placement, value: true);
					list.Add(placement);
				}
				continue;
			}
			LayoutItem[] array4 = array;
			foreach (LayoutItem item in array4)
			{
				Placement placement2 = BestShelfPlacement(p, occupied, list, item, portraitOnly: true);
				if (placement2 == null && allowHorizontal)
				{
					placement2 = BestShelfPlacement(p, occupied, list, item, portraitOnly: false);
				}
				if (placement2 == null)
				{
					return null;
				}
				Mark(occupied, placement2, value: true);
				list.Add(placement2);
			}
		}
		return list.OrderBy<Placement, string>((Placement x) => x.StableId, StringComparer.Ordinal).ToArray();
	}

	private static Placement[]? FindWholeRowPlan(LayoutProblem p, bool[,] occupied, IReadOnlyList<LayoutItem> items, bool portraitOnly)
	{
		if (items.Count == 0)
		{
			return Array.Empty<Placement>();
		}
		List<(Placement[] placements, int orientationBand, int y, int x, int rotations)> list = new List<(Placement[] placements, int orientationBand, int y, int x, int rotations)>();
		foreach (Orientation leader in PreferredOrientations(items[0], portraitOnly))
		{
			Orientation[] array = new Orientation[items.Count];
			array[0] = leader;
			bool flag = true;
			for (int i = 1; i < items.Count; i++)
			{
				array[i] = PreferredOrientations(items[i], portraitOnly).FirstOrDefault((Orientation o) => o.Mask.Signature == leader.Mask.Signature) ?? PreferredOrientations(items[i], portraitOnly).FirstOrDefault((Orientation o) => o.Mask.Width == leader.Mask.Width && o.Mask.Height == leader.Mask.Height);
				if (array[i] == null)
				{
					flag = false;
					break;
				}
			}
			if (!flag)
			{
				continue;
			}
			int num = array.Sum((Orientation o) => o.Mask.Width);
			if (num > p.Width)
			{
				continue;
			}
			int num2 = array.Max((Orientation o) => o.Mask.Height);
			for (int num3 = 0; num3 <= p.Height - num2; num3++)
			{
				for (int num4 = 0; num4 <= p.Width - num; num4++)
				{
					bool[,] occupied2 = (bool[,])occupied.Clone();
					Placement[] array2 = new Placement[items.Count];
					int num5 = num4;
					bool flag2 = true;
					for (int num6 = 0; num6 < items.Count; num6++)
					{
						Orientation orientation = array[num6];
						if (!Fits(p, occupied2, orientation.Mask, num5, num3))
						{
							flag2 = false;
							break;
						}
						array2[num6] = new Placement(items[num6].StableId, num5, num3, orientation.GameOrientation, orientation.Mask, items[num6].PrimaryCategory, orientation.Rotated);
						Mark(occupied2, array2[num6], value: true);
						num5 += orientation.Mask.Width;
					}
					if (flag2)
					{
						int item = ((leader.Mask.Height <= leader.Mask.Width) ? ((leader.Mask.Height == leader.Mask.Width) ? 1 : 2) : 0);
						list.Add((array2, item, num3, num4, array2.Count((Placement q) => q.Rotated)));
					}
				}
			}
		}
		return (from v in (from v in list
				orderby v.orientationBand, v.y, v.x, v.rotations
				select v).ThenBy<(Placement[] placements, int orientationBand, int y, int x, int rotations), string>(((Placement[] placements, int orientationBand, int y, int x, int rotations) v) => PlacementKey(v.placements), StringComparer.Ordinal)
			select v.placements).FirstOrDefault();
	}

	private static Placement? BestShelfPlacement(LayoutProblem p, bool[,] occupied, IReadOnlyList<Placement> placed, LayoutItem item, bool portraitOnly)
	{
		List<(Placement placement, int band, int row, int horizontal, int contact)> list = new List<(Placement placement, int band, int row, int horizontal, int contact)>();
		foreach (Orientation item3 in PreferredOrientations(item, portraitOnly))
		{
			for (int i = 0; i <= p.Height - item3.Mask.Height; i++)
			{
				for (int j = 0; j <= p.Width - item3.Mask.Width; j++)
				{
					if (Fits(p, occupied, item3.Mask, j, i))
					{
						Placement placement = new Placement(item.StableId, j, i, item3.GameOrientation, item3.Mask, item.PrimaryCategory, item3.Rotated);
						int item2 = ((item3.Mask.Height <= item3.Mask.Width) ? ((item3.Mask.Height == item3.Mask.Width) ? 1 : 2) : 0);
						list.Add((placement, item2, SameTypeRowMates(placed, placement), HorizontalTypeContact(placed, placement), TypeContact(placed, placement)));
					}
				}
			}
		}
		return (from v in list
			orderby v.band, v.row descending, v.horizontal descending, v.contact descending, v.placement.Y, v.placement.X, v.placement.Rotated, v.placement.GameOrientation
			select v.placement).FirstOrDefault();
	}

	private static IEnumerable<Orientation> PreferredOrientations(LayoutItem item, bool portraitOnly)
	{
		IOrderedEnumerable<Orientation> orderedEnumerable = from o in item.Orientations
			orderby o.Mask.Height > o.Mask.Width descending, o.Mask.Height - o.Mask.Width descending, o.Rotated, o.GameOrientation
			select o;
		if (!portraitOnly)
		{
			return orderedEnumerable;
		}
		return orderedEnumerable.Where((Orientation o) => o.Mask.Height >= o.Mask.Width);
	}

	private static Placement[]? GreedyMaxRects(LayoutProblem p, bool[,] baseOcc, IReadOnlyList<LayoutItem> items, PackingHeuristic heuristic, bool dense)
	{
		bool[,] array = (bool[,])baseOcc.Clone();
		List<FreeRect> list = BuildFreeRectangles(p, array);
		List<Placement> list2 = new List<Placement>();
		foreach (LayoutItem item4 in items)
		{
			List<(Placement p, int orient, int a, int b, int c, int d)> list3 = new List<(Placement p, int orient, int a, int b, int c, int d)>();
			foreach (Orientation o in item4.Orientations.OrderBy((Orientation orientation) => orientation.GameOrientation))
			{
				for (int y = 0; y <= p.Height - o.Mask.Height; y++)
				{
					int x;
					for (x = 0; x <= p.Width - o.Mask.Width; x++)
					{
						if (Fits(p, array, o.Mask, x, y))
						{
							Placement placement = new Placement(item4.StableId, x, y, o.GameOrientation, o.Mask, item4.PrimaryCategory, o.Rotated);
							FreeRect[] array2 = list.Where((FreeRect r) => r.Contains(x, y, o.Mask.Width, o.Mask.Height)).ToArray();
							int num = ((array2.Length == 0) ? 536870911 : array2.Min((FreeRect r) => r.Area - o.Mask.Width * o.Mask.Height));
							int num2 = ((array2.Length == 0) ? 536870911 : array2.Min((FreeRect r) => Math.Min(r.Width - o.Mask.Width, r.Height - o.Mask.Height)));
							int item = ((array2.Length == 0) ? 536870911 : array2.Min((FreeRect r) => Math.Max(r.Width - o.Mask.Width, r.Height - o.Mask.Height)));
							int num3 = OccupiedContact(p, array, placement);
							int num4 = CategoryContact(list2, placement);
							int item2 = ((o.Mask.Height <= o.Mask.Width) ? ((o.Mask.Height == o.Mask.Width) ? 1 : 2) : 0);
							(int, int, int, int) tuple = heuristic switch
							{
								PackingHeuristic.BestShortSideFit => (num2, item, y, x), 
								PackingHeuristic.BestAreaFit => (num, num2, y, x), 
								PackingHeuristic.BottomLeft => (y, x, num, num2), 
								PackingHeuristic.ContactPoint => (-num3, y, x, num), 
								_ => (-num4, y, x, num), 
							};
							list3.Add((placement, item2, tuple.Item1, tuple.Item2, tuple.Item3, tuple.Item4));
						}
					}
				}
			}
			if (list3.Count == 0)
			{
				return null;
			}
			Placement item3 = (dense ? (from v in list3
				orderby v.a, v.b, v.c, v.d, v.orient
				select v) : (from v in list3
				orderby v.orient, v.a, v.b, v.c, v.d
				select v)).ThenBy<(Placement p, int orient, int a, int b, int c, int d), int>(((Placement p, int orient, int a, int b, int c, int d) v) => v.p.GameOrientation).ThenBy<(Placement p, int orient, int a, int b, int c, int d), string>(((Placement p, int orient, int a, int b, int c, int d) v) => v.p.StableId, StringComparer.Ordinal).First()
				.Item1;
			list2.Add(item3);
			Mark(array, item3, value: true);
			foreach (Cell cell in item3.Mask.Cells)
			{
				SubtractCell(list, item3.X + cell.X, item3.Y + cell.Y);
			}
		}
		return list2.OrderBy<Placement, string>((Placement placement2) => placement2.StableId, StringComparer.Ordinal).ToArray();
	}

	private static int OccupiedContact(LayoutProblem p, bool[,] occ, Placement placement)
	{
		int num = 0;
		foreach (Cell cell2 in placement.Mask.Cells)
		{
			Cell[] array = new Cell[4]
			{
				new Cell(1, 0),
				new Cell(-1, 0),
				new Cell(0, 1),
				new Cell(0, -1)
			};
			for (int i = 0; i < array.Length; i++)
			{
				Cell cell = array[i];
				int num2 = placement.X + cell2.X + cell.X;
				int num3 = placement.Y + cell2.Y + cell.Y;
				if ((uint)num2 >= p.Width || (uint)num3 >= p.Height || occ[num2, num3] || !p.Usable[num2, num3])
				{
					num++;
				}
			}
		}
		return num;
	}

	private static List<FreeRect> BuildFreeRectangles(LayoutProblem p, bool[,] occ)
	{
		List<FreeRect> list = new List<FreeRect>
		{
			new FreeRect(0, 0, p.Width, p.Height)
		};
		for (int i = 0; i < p.Height; i++)
		{
			for (int j = 0; j < p.Width; j++)
			{
				if (occ[j, i] || !p.Usable[j, i])
				{
					SubtractCell(list, j, i);
				}
			}
		}
		return list;
	}

	private static void SubtractCell(List<FreeRect> free, int x, int y)
	{
		List<FreeRect> list = new List<FreeRect>();
		foreach (FreeRect item in free)
		{
			if (x < item.X || x >= item.Right || y < item.Y || y >= item.Bottom)
			{
				list.Add(item);
				continue;
			}
			if (x > item.X)
			{
				list.Add(new FreeRect(item.X, item.Y, x - item.X, item.Height));
			}
			if (x + 1 < item.Right)
			{
				list.Add(new FreeRect(x + 1, item.Y, item.Right - x - 1, item.Height));
			}
			if (y > item.Y)
			{
				list.Add(new FreeRect(item.X, item.Y, item.Width, y - item.Y));
			}
			if (y + 1 < item.Bottom)
			{
				list.Add(new FreeRect(item.X, y + 1, item.Width, item.Bottom - y - 1));
			}
		}
		List<FreeRect> list2 = list.Where((FreeRect r) => r.Width > 0 && r.Height > 0).Distinct().ToList();
		free.Clear();
		for (int num = 0; num < list2.Count; num++)
		{
			bool flag = false;
			for (int num2 = 0; num2 < list2.Count; num2++)
			{
				if (flag)
				{
					break;
				}
				if (num != num2 && list2[num2].Contains(list2[num]))
				{
					flag = true;
				}
			}
			if (!flag)
			{
				free.Add(list2[num]);
			}
		}
		free.Sort(delegate(FreeRect a, FreeRect b)
		{
			int num3 = a.Y.CompareTo(b.Y);
			if (num3 != 0)
			{
				return num3;
			}
			num3 = a.X.CompareTo(b.X);
			if (num3 != 0)
			{
				return num3;
			}
			num3 = a.Area.CompareTo(b.Area);
			if (num3 != 0)
			{
				return num3;
			}
			num3 = a.Width.CompareTo(b.Width);
			return (num3 == 0) ? a.Height.CompareTo(b.Height) : num3;
		});
	}

	private static Placement[]? GreedyFirstFit(LayoutProblem p, bool[,] baseOcc, IReadOnlyList<LayoutItem> items, bool reverseX)
	{
		bool[,] occupied = (bool[,])baseOcc.Clone();
		List<Placement> list = new List<Placement>();
		foreach (LayoutItem item2 in items)
		{
			List<(Placement p, int band, int row, int horizontal, int contact, int step)> list2 = new List<(Placement p, int band, int row, int horizontal, int contact, int step)>();
			foreach (Orientation item3 in PreferredOrientations(item2, portraitOnly: false))
			{
				for (int i = 0; i <= p.Height - item3.Mask.Height; i++)
				{
					for (int j = 0; j <= p.Width - item3.Mask.Width; j++)
					{
						int x = (reverseX ? (p.Width - item3.Mask.Width - j) : j);
						if (Fits(p, occupied, item3.Mask, x, i))
						{
							Placement placement = new Placement(item2.StableId, x, i, item3.GameOrientation, item3.Mask, item2.PrimaryCategory, item3.Rotated);
							int item = ((item3.Mask.Height <= item3.Mask.Width) ? ((item3.Mask.Height == item3.Mask.Width) ? 1 : 2) : 0);
							list2.Add((placement, item, SameTypeRowMates(list, placement), HorizontalTypeContact(list, placement), TypeContact(list, placement), j));
						}
					}
				}
			}
			Placement placement2 = (from v in list2
				orderby v.band, v.row descending, v.horizontal descending, v.contact descending, v.p.Y, v.step, v.p.GameOrientation
				select v.p).FirstOrDefault();
			if (placement2 == null)
			{
				return null;
			}
			Mark(occupied, placement2, value: true);
			list.Add(placement2);
		}
		return list.OrderBy<Placement, string>((Placement placement3) => placement3.StableId, StringComparer.Ordinal).ToArray();
	}

	private static Placement[]? DenseSlotReassignment(LayoutProblem p, IReadOnlyList<Placement> original)
	{
		Placement[] array = original.OrderBy<Placement, string>((Placement x) => x.StableId, StringComparer.Ordinal).ToArray();
		try
		{
			BuildOccupied(p, array);
		}
		catch
		{
			return null;
		}
		Dictionary<string, LayoutItem> itemById = p.Items.ToDictionary<LayoutItem, string>((LayoutItem x) => x.StableId, StringComparer.Ordinal);
		List<Placement> list = new List<Placement>(array.Length);
		foreach (IGrouping<string, Placement> item2 in array.GroupBy<Placement, string>((Placement x) => x.Mask.Signature, StringComparer.Ordinal).OrderBy<IGrouping<string, Placement>, string>((IGrouping<string, Placement> g) => g.Key, StringComparer.Ordinal))
		{
			Placement[] slots = (from x in item2
				orderby x.Y, x.X
				select x).ThenBy<Placement, string>((Placement x) => x.StableId, StringComparer.Ordinal).ToArray();
			LayoutItem[] array2 = VisualOrder(p, item2.Select((Placement x) => itemById[x.StableId])).ToArray();
			int i;
			for (i = 0; i < slots.Length; i++)
			{
				LayoutItem item = array2[i];
				Placement source = array.Single((Placement x) => x.StableId == item.StableId);
				Orientation orientation = (from o in item.Orientations
					where StringComparer.Ordinal.Equals(o.Mask.Signature, slots[i].Mask.Signature)
					orderby (o.GameOrientation != source.GameOrientation) ? 1 : 0, o.Rotated, o.GameOrientation
					select o).FirstOrDefault();
				if (orientation == null)
				{
					return null;
				}
				list.Add(new Placement(item.StableId, slots[i].X, slots[i].Y, orientation.GameOrientation, orientation.Mask, item.PrimaryCategory, orientation.Rotated));
			}
		}
		Placement[] array3 = list.OrderBy<Placement, string>((Placement x) => x.StableId, StringComparer.Ordinal).ToArray();
		try
		{
			BuildOccupied(p, array3);
			return array3;
		}
		catch
		{
			return null;
		}
	}

	private Placement[]? ImproveCompleteLayout(LayoutProblem p, IReadOnlyList<Placement> original, Stopwatch sw)
	{
		Placement[] array = original.OrderBy<Placement, string>((Placement x) => x.StableId, StringComparer.Ordinal).ToArray();
		bool[,] occ;
		try
		{
			occ = BuildOccupied(p, array);
		}
		catch (Exception ex)
		{
			Diagnostic = ex.Message;
			return null;
		}
		LayoutScore layoutScore = Score(p, p.Fixed.Concat(array).ToArray(), occ);
		Dictionary<string, LayoutItem> dictionary = p.Items.ToDictionary<LayoutItem, string>((LayoutItem x) => x.StableId, StringComparer.Ordinal);
		for (int num = 0; num < 4; num++)
		{
			if (!(sw.Elapsed < TimeBudget))
			{
				break;
			}
			bool flag = false;
			string[] array2 = array.Select((Placement x) => x.StableId).OrderBy<string, string>((string x) => x, StringComparer.Ordinal).ToArray();
			foreach (string id in array2)
			{
				if (sw.Elapsed >= TimeBudget)
				{
					break;
				}
				LayoutItem layoutItem = dictionary[id];
				int index = Array.FindIndex(array, (Placement x) => x.StableId == id);
				Placement placement = array[index];
				Placement[] movable = array.Where((Placement _, int i) => i != index).ToArray();
				bool[,] array3 = BuildOccupied(p, movable);
				Placement placement2 = placement;
				LayoutScore layoutScore2 = layoutScore;
				foreach (Orientation item in from x in layoutItem.Orientations
					orderby x.Rotated, x.GameOrientation
					select x)
				{
					for (int num3 = 0; num3 <= p.Height - item.Mask.Height; num3++)
					{
						for (int num4 = 0; num4 <= p.Width - item.Mask.Width; num4++)
						{
							if (sw.Elapsed >= TimeBudget)
							{
								break;
							}
							if (Fits(p, array3, item.Mask, num4, num3))
							{
								Placement placement3 = new Placement(id, num4, num3, item.GameOrientation, item.Mask, layoutItem.PrimaryCategory, item.Rotated);
								Placement[] array4 = (Placement[])array.Clone();
								array4[index] = placement3;
								bool[,] array5 = (bool[,])array3.Clone();
								Mark(array5, placement3, value: true);
								LayoutScore layoutScore3 = Score(p, p.Fixed.Concat(array4).ToArray(), array5);
								if (CompareForProblem(p, layoutScore3, layoutScore2) > 0)
								{
									layoutScore2 = layoutScore3;
									placement2 = placement3;
								}
							}
						}
					}
				}
				if (!SamePlacement(placement, placement2))
				{
					array[index] = placement2;
					layoutScore = layoutScore2;
					flag = true;
				}
			}
			if (!flag)
			{
				break;
			}
		}
		return array.OrderBy<Placement, string>((Placement x) => x.StableId, StringComparer.Ordinal).ToArray();
	}

	private static bool SamePlacement(Placement a, Placement b)
	{
		if (a.StableId == b.StableId && a.X == b.X && a.Y == b.Y)
		{
			return a.GameOrientation == b.GameOrientation;
		}
		return false;
	}

	private static bool[,] BuildOccupied(LayoutProblem p, IReadOnlyList<Placement> movable)
	{
		bool[,] array = new bool[p.Width, p.Height];
		for (int i = 0; i < p.Height; i++)
		{
			for (int j = 0; j < p.Width; j++)
			{
				array[j, i] = !p.Usable[j, i];
			}
		}
		Dictionary<(int, int), string> dictionary = new Dictionary<(int, int), string>();
		foreach (Placement item in p.Fixed.Concat(movable))
		{
			foreach (Cell cell in item.Mask.Cells)
			{
				int num = item.X + cell.X;
				int num2 = item.Y + cell.Y;
				if ((uint)num >= p.Width || (uint)num2 >= p.Height)
				{
					throw new InvalidOperationException($"Out of bounds: {item.StableId} at {item.X},{item.Y} o={item.GameOrientation} mask={item.Mask.Width}x{item.Mask.Height} cell={num},{num2}");
				}
				if (!p.Usable[num, num2])
				{
					throw new InvalidOperationException($"Disabled cell: {item.StableId} at {num},{num2}");
				}
				if (dictionary.TryGetValue((num, num2), out var value))
				{
					throw new InvalidOperationException($"Overlap cell {num},{num2}: {item.StableId} at {item.X},{item.Y} o={item.GameOrientation} mask={item.Mask.Width}x{item.Mask.Height} with {value}");
				}
			}
			foreach (Cell cell2 in item.Mask.Cells)
			{
				dictionary[(item.X + cell2.X, item.Y + cell2.Y)] = item.StableId;
			}
			Mark(array, item, value: true);
		}
		return array;
	}

	public static (int holes, int narrow, int raggedness) EvaluateSpaceMetrics(LayoutProblem p, IReadOnlyList<Placement> movable)
	{
		bool[,] occ = BuildOccupied(p, movable);
		(int, int) tuple = FragmentMetrics(p, occ);
		return (holes: tuple.Item1, narrow: tuple.Item2, raggedness: Raggedness(p, occ));
	}

	public static LayoutScore Evaluate(LayoutProblem p, IReadOnlyList<Placement> movable)
	{
		ValidateProblem(p);
		bool[,] array = new bool[p.Width, p.Height];
		for (int i = 0; i < p.Height; i++)
		{
			for (int j = 0; j < p.Width; j++)
			{
				array[j, i] = !p.Usable[j, i];
			}
		}
		Placement[] array2 = p.Fixed.Concat(movable).ToArray();
		Placement[] array3 = array2;
		foreach (Placement p2 in array3)
		{
			Mark(array, p2, value: true);
		}
		return Score(p, array2, array);
	}

	private IEnumerable<Placement> EnumerateCandidates(LayoutProblem p, State state, LayoutItem item, Dictionary<string, int> categoryArea)
	{
		List<(Placement placement, int verticalBand, int rowMates, int horizontalTypeContact, int typeContact, int categoryContact)> list = new List<(Placement placement, int verticalBand, int rowMates, int horizontalTypeContact, int typeContact, int categoryContact)>();
		foreach (Orientation item3 in item.Orientations.OrderBy((Orientation x) => x.GameOrientation))
		{
			for (int num = 0; num <= p.Height - item3.Mask.Height; num++)
			{
				for (int num2 = 0; num2 <= p.Width - item3.Mask.Width; num2++)
				{
					if (OutOfTime())
					{
						return list.Select<(Placement placement, int verticalBand, int rowMates, int horizontalTypeContact, int typeContact, int categoryContact), Placement>(((Placement placement, int verticalBand, int rowMates, int horizontalTypeContact, int typeContact, int categoryContact) c) => c.placement);
					}
					if (Fits(p, state.Occupied, item3.Mask, num2, num))
					{
						Placement placement = new Placement(item.StableId, num2, num, item3.GameOrientation, item3.Mask, item.PrimaryCategory, item3.Rotated);
						int item2 = ((item3.Mask.Height <= item3.Mask.Width) ? ((item3.Mask.Height == item3.Mask.Width) ? 1 : 2) : 0);
						list.Add((placement, item2, SameTypeRowMates(state.Placements, placement), HorizontalTypeContact(state.Placements, placement), TypeContact(state.Placements, placement), CategoryContact(state.Placements, placement)));
					}
				}
			}
		}
		return from c in (from c in list
				orderby c.verticalBand, c.rowMates descending, c.horizontalTypeContact descending, c.typeContact descending, c.categoryContact descending, c.placement.Y, c.placement.X, c.placement.GameOrientation
				select c).ThenBy<(Placement placement, int verticalBand, int rowMates, int horizontalTypeContact, int typeContact, int categoryContact), string>(((Placement placement, int verticalBand, int rowMates, int horizontalTypeContact, int typeContact, int categoryContact) c) => c.placement.StableId, StringComparer.Ordinal)
			select c.placement;
	}

	private static int CategoryAnchor(LayoutProblem p, int categoryIndex)
	{
		if (categoryIndex == int.MaxValue || p.CategoryOrder.Count <= 1)
		{
			return 0;
		}
		return (int)Math.Round((double)((p.Width - 1) * categoryIndex) / (double)(p.CategoryOrder.Count - 1));
	}

	private static IEnumerable<LayoutItem> VisualOrder(LayoutProblem p, IEnumerable<LayoutItem> items)
	{
		LayoutItem[] source = items.ToArray();
		Dictionary<string, (int area, int edge)> groupSize = source.GroupBy<LayoutItem, string>((LayoutItem i) => VisualGroupKey(i), StringComparer.Ordinal).ToDictionary<IGrouping<string, LayoutItem>, string, (int, int)>((IGrouping<string, LayoutItem> g) => g.Key, (IGrouping<string, LayoutItem> g) => (area: g.Max((LayoutItem i) => i.Area), edge: g.Max((LayoutItem i) => i.Orientations.Max((Orientation o) => Math.Max(o.Mask.Width, o.Mask.Height)))), StringComparer.Ordinal);
		return (from i in source
			orderby i.VisualPriority, (!p.CategoryOrder.TryGetValue(i.PrimaryCategory, out var value)) ? int.MaxValue : value, groupSize[VisualGroupKey(i)].area descending, groupSize[VisualGroupKey(i)].edge descending
			select i).ThenBy<LayoutItem, string>((LayoutItem i) => ItemTypeKey(i.StableId), StringComparer.Ordinal).ThenByDescending((LayoutItem i) => i.Area).ThenByDescending((LayoutItem i) => i.Complexity)
			.ThenBy<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal);
	}

	private static string VisualGroupKey(LayoutItem i)
	{
		return ItemTypeKey(i.StableId);
	}

	private static string ShelfCohortKey(LayoutItem i)
	{
		Orientation orientation = (from x in i.Orientations
			orderby x.Mask.Height > x.Mask.Width descending, x.Mask.Height - x.Mask.Width descending, x.Rotated, x.GameOrientation
			select x).First();
		return i.PrimaryCategory + "\u001e" + orientation.Mask.Width + "x" + orientation.Mask.Height + "a" + orientation.Mask.Area;
	}

	private static string ShelfCohortKey(Placement p)
	{
		int num = Math.Min(p.Mask.Width, p.Mask.Height);
		int num2 = Math.Max(p.Mask.Width, p.Mask.Height);
		return p.Category + "\u001e" + num + "x" + num2 + "a" + p.Mask.Area;
	}

	private static int EstimateLegalPositions(LayoutProblem p, bool[,] occupied, LayoutItem item)
	{
		int num = 0;
		foreach (Orientation orientation in item.Orientations)
		{
			for (int i = 0; i <= p.Height - orientation.Mask.Height; i++)
			{
				for (int j = 0; j <= p.Width - orientation.Mask.Width; j++)
				{
					if (Fits(p, occupied, orientation.Mask, j, i))
					{
						num++;
					}
				}
			}
		}
		return num;
	}

	private static bool Fits(LayoutProblem p, bool[,] occupied, ShapeMask mask, int x, int y)
	{
		foreach (Cell cell in mask.Cells)
		{
			int num = x + cell.X;
			int num2 = y + cell.Y;
			if ((uint)num >= p.Width || (uint)num2 >= p.Height || !p.Usable[num, num2] || occupied[num, num2])
			{
				return false;
			}
		}
		return true;
	}

	private static void Mark(bool[,] occupied, Placement p, bool value)
	{
		foreach (Cell cell in p.Mask.Cells)
		{
			occupied[p.X + cell.X, p.Y + cell.Y] = value;
		}
	}

	private static int TypeContact(IReadOnlyList<Placement> placed, Placement q)
	{
		string type = ItemTypeKey(q.StableId);
		int num = 0;
		foreach (Placement item in placed.Where((Placement p) => ItemTypeKey(p.StableId) == type))
		{
			foreach (Cell cell in item.Mask.Cells)
			{
				foreach (Cell cell2 in q.Mask.Cells)
				{
					if (Math.Abs(item.X + cell.X - (q.X + cell2.X)) + Math.Abs(item.Y + cell.Y - (q.Y + cell2.Y)) == 1)
					{
						num++;
					}
				}
			}
		}
		return num;
	}

	private static int SameTypeRowMates(IReadOnlyList<Placement> placed, Placement q)
	{
		string type = ItemTypeKey(q.StableId);
		return placed.Count((Placement p) => ItemTypeKey(p.StableId) == type && p.Y == q.Y && p.Mask.Height == q.Mask.Height);
	}

	private static int HorizontalTypeContact(IReadOnlyList<Placement> placed, Placement q)
	{
		string type = ItemTypeKey(q.StableId);
		int num = 0;
		foreach (Placement item in placed.Where((Placement p) => ItemTypeKey(p.StableId) == type))
		{
			foreach (Cell cell in item.Mask.Cells)
			{
				foreach (Cell cell2 in q.Mask.Cells)
				{
					if (item.Y + cell.Y == q.Y + cell2.Y && Math.Abs(item.X + cell.X - (q.X + cell2.X)) == 1)
					{
						num++;
					}
				}
			}
		}
		return num;
	}

	private static (int extraRuns, int rowPairs, int horizontalContact) ShelfMetrics(IReadOnlyList<Placement> movable, Func<Placement, string> key)
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		foreach (IGrouping<string, Placement> item in from g in movable.GroupBy<Placement, string>(key, StringComparer.Ordinal)
			where g.Count() > 1
			select g)
		{
			Placement[] array = item.OrderBy<Placement, string>((Placement p) => p.StableId, StringComparer.Ordinal).ToArray();
			int[] parent = Enumerable.Range(0, array.Length).ToArray();
			for (int num4 = 0; num4 < array.Length; num4++)
			{
				for (int num5 = num4 + 1; num5 < array.Length; num5++)
				{
					if (array[num4].Y == array[num5].Y)
					{
						num2++;
					}
					bool flag = false;
					foreach (Cell cell in array[num4].Mask.Cells)
					{
						foreach (Cell cell2 in array[num5].Mask.Cells)
						{
							int num6 = Math.Abs(array[num4].X + cell.X - (array[num5].X + cell2.X));
							int num7 = Math.Abs(array[num4].Y + cell.Y - (array[num5].Y + cell2.Y));
							if (num6 + num7 == 1)
							{
								flag = true;
								if (num7 == 0)
								{
									num3++;
								}
							}
						}
					}
					if (flag)
					{
						Union(num4, num5);
					}
				}
			}
			num += Enumerable.Range(0, array.Length).Select(Find).Distinct()
				.Count() - 1;
			int Find(int x)
			{
				while (parent[x] != x)
				{
					parent[x] = parent[parent[x]];
					x = parent[x];
				}
				return x;
			}
			void Union(int x, int y)
			{
				x = Find(x);
				y = Find(y);
				if (x != y)
				{
					parent[y] = x;
				}
			}
		}
		return (extraRuns: num, rowPairs: num2, horizontalContact: num3);
	}

	private static int CategoryContact(IReadOnlyList<Placement> placed, Placement q)
	{
		int num = 0;
		foreach (Placement item in placed.Where((Placement p) => p.Category == q.Category))
		{
			foreach (Cell cell in item.Mask.Cells)
			{
				foreach (Cell cell2 in q.Mask.Cells)
				{
					if (Math.Abs(item.X + cell.X - (q.X + cell2.X)) + Math.Abs(item.Y + cell.Y - (q.Y + cell2.Y)) == 1)
					{
						num++;
					}
				}
			}
		}
		return num;
	}

	private static LayoutScore Score(LayoutProblem p, IReadOnlyList<Placement> placements, bool[,] occ, bool includeStableTie = true)
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		Dictionary<(int, int), Placement> dictionary = new Dictionary<(int, int), Placement>();
		foreach (Placement placement3 in placements)
		{
			foreach (Cell cell in placement3.Mask.Cells)
			{
				dictionary[(placement3.X + cell.X, placement3.Y + cell.Y)] = placement3;
			}
		}
		foreach (KeyValuePair<(int, int), Placement> item in dictionary)
		{
			(int, int)[] array = new(int, int)[2]
			{
				(1, 0),
				(0, 1)
			};
			for (int i = 0; i < array.Length; i++)
			{
				(int, int) tuple = array[i];
				if (dictionary.TryGetValue((item.Key.Item1 + tuple.Item1, item.Key.Item2 + tuple.Item2), out var value) && !(item.Value.StableId == value.StableId))
				{
					if (ItemTypeKey(item.Value.StableId) == ItemTypeKey(value.StableId))
					{
						num++;
					}
					if (item.Value.Category == value.Category)
					{
						num2++;
					}
					else
					{
						num3++;
					}
				}
			}
		}
		HashSet<string> movableIds = p.Items.Select((LayoutItem layoutItem3) => layoutItem3.StableId).ToHashSet<string>(StringComparer.Ordinal);
		Placement[] array2 = placements.Where((Placement x) => movableIds.Contains(x.StableId)).ToArray();
		Dictionary<string, LayoutItem> dictionary2 = p.Items.ToDictionary<LayoutItem, string>((LayoutItem x) => x.StableId, StringComparer.Ordinal);
		int num5 = 0;
		int num6 = 0;
		int num7 = 0;
		for (int num8 = 0; num8 < array2.Length; num8++)
		{
			for (int num9 = num8 + 1; num9 < array2.Length; num9++)
			{
				Placement placement = array2[num8];
				Placement placement2 = array2[num9];
				int num10 = placement.Y * p.Width + placement.X;
				int num11 = placement2.Y * p.Width + placement2.X;
				LayoutItem layoutItem = dictionary2[placement.StableId];
				LayoutItem layoutItem2 = dictionary2[placement2.StableId];
				if (layoutItem.VisualPriority != layoutItem2.VisualPriority)
				{
					num5 += ((layoutItem.VisualPriority < layoutItem2.VisualPriority == num10 < num11) ? 1 : (-1));
				}
				int value2;
				int num12 = (p.CategoryOrder.TryGetValue(layoutItem.PrimaryCategory, out value2) ? value2 : int.MaxValue);
				int value3;
				int num13 = (p.CategoryOrder.TryGetValue(layoutItem2.PrimaryCategory, out value3) ? value3 : int.MaxValue);
				if (num12 != num13)
				{
					num6 += ((num12 < num13 == num10 < num11) ? 1 : (-1));
				}
				if (placement.Category == placement2.Category && placement.Mask.Area != placement2.Mask.Area)
				{
					num7 += ((placement.Mask.Area > placement2.Mask.Area == num10 < num11) ? 1 : (-1));
				}
			}
		}
		foreach (IGrouping<string, Placement> item2 in array2.GroupBy<Placement, string>((Placement x) => ItemTypeKey(x.StableId), StringComparer.Ordinal))
		{
			num4 += item2.GroupBy<Placement, string>((Placement x) => x.Mask.Signature, StringComparer.Ordinal).Max((IGrouping<string, Placement> x) => x.Count());
		}
		int verticalPreference = array2.Count((Placement x) => x.Mask.Height > x.Mask.Width);
		(int, int, int) tuple2 = ShelfMetrics(array2, (Placement placement3) => ItemTypeKey(placement3.StableId));
		(int, int, int) tuple3 = ShelfMetrics(array2, ShelfCohortKey);
		int topLeftCompactness = -array2.Sum((Placement x) => x.Y * p.Width + x.X);
		int rowRegularity = -Raggedness(p, occ);
		int num14 = array2.Count((Placement x) => x.Rotated);
		(int, int) tuple4 = FragmentMetrics(p, occ);
		return new LayoutScore(placements.Count, placements.Sum((Placement x) => x.Mask.Area), -tuple2.Item1, tuple2.Item2, tuple2.Item3, -tuple3.Item1, tuple3.Item2, tuple3.Item3, num4, verticalPreference, num5, num6, num7, num, num2, topLeftCompactness, rowRegularity, -(tuple4.Item1 * 8 + tuple4.Item2), -num3, -num14, includeStableTie ? PlacementKey(placements) : string.Empty);
	}

	private static int Raggedness(LayoutProblem p, bool[,] occ)
	{
		int num = 0;
		int num2 = 0;
		int num3 = -1;
		for (int i = 0; i < p.Height; i++)
		{
			int num4 = -1;
			for (int j = 0; j < p.Width; j++)
			{
				if (p.Usable[j, i] && occ[j, i])
				{
					num4 = j;
				}
			}
			if (num4 < 0)
			{
				continue;
			}
			for (int k = 0; k <= num4; k++)
			{
				if (p.Usable[k, i] && !occ[k, i])
				{
					num++;
				}
			}
			if (num3 >= 0)
			{
				num2 += Math.Abs(num3 - num4);
			}
			num3 = num4;
		}
		return num * 4 + num2;
	}

	private static (int holes, int narrow) FragmentMetrics(LayoutProblem p, bool[,] occ)
	{
		bool[,] array = new bool[p.Width, p.Height];
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < p.Height; i++)
		{
			for (int j = 0; j < p.Width; j++)
			{
				if (array[j, i] || occ[j, i] || !p.Usable[j, i])
				{
					continue;
				}
				Queue<Cell> queue = new Queue<Cell>();
				queue.Enqueue(new Cell(j, i));
				array[j, i] = true;
				int num3 = 0;
				bool flag = false;
				while (queue.Count > 0)
				{
					Cell cell = queue.Dequeue();
					num3++;
					flag |= cell.X == 0 || cell.Y == 0 || cell.X == p.Width - 1 || cell.Y == p.Height - 1;
					Cell[] array2 = new Cell[4]
					{
						new Cell(1, 0),
						new Cell(-1, 0),
						new Cell(0, 1),
						new Cell(0, -1)
					};
					for (int k = 0; k < array2.Length; k++)
					{
						Cell cell2 = array2[k];
						int num4 = cell.X + cell2.X;
						int num5 = cell.Y + cell2.Y;
						if ((uint)num4 < p.Width && (uint)num5 < p.Height && !array[num4, num5] && !occ[num4, num5] && p.Usable[num4, num5])
						{
							array[num4, num5] = true;
							queue.Enqueue(new Cell(num4, num5));
						}
					}
				}
				if (!flag)
				{
					num += num3;
				}
				if (num3 <= 2)
				{
					num2 += num3;
				}
			}
		}
		return (holes: num, narrow: num2);
	}

	private static int EdgeRegularity(LayoutProblem p, bool[,] occ)
	{
		int num = 0;
		for (int i = 0; i < p.Height; i++)
		{
			for (int j = 0; j < p.Width; j++)
			{
				if (occ[j, i])
				{
					if (j == 0 || occ[j - 1, i])
					{
						num++;
					}
					if (i == 0 || occ[j, i - 1])
					{
						num++;
					}
				}
			}
		}
		return num;
	}

	private static string ItemTypeKey(string stableId)
	{
		int num = stableId.IndexOf('\u001f');
		if (num >= 0)
		{
			return stableId.Substring(0, num);
		}
		return stableId;
	}

	private static string PlacementKey(IEnumerable<Placement> placements)
	{
		return string.Join("|", from x in placements.OrderBy<Placement, string>((Placement x) => x.StableId, StringComparer.Ordinal)
			select $"{x.StableId}:{x.X},{x.Y},{x.GameOrientation}");
	}

	private static Placement[]? OriginalLayout(LayoutProblem p)
	{
		bool[,] array = new bool[p.Width, p.Height];
		for (int i = 0; i < p.Height; i++)
		{
			for (int j = 0; j < p.Width; j++)
			{
				array[j, i] = !p.Usable[j, i];
			}
		}
		foreach (Placement item in p.Fixed)
		{
			if (!Fits(p, array, item.Mask, item.X, item.Y))
			{
				return null;
			}
			Mark(array, item, value: true);
		}
		List<Placement> list = new List<Placement>();
		foreach (LayoutItem i2 in p.Items.OrderBy<LayoutItem, string>((LayoutItem layoutItem) => layoutItem.StableId, StringComparer.Ordinal))
		{
			Orientation orientation = i2.Orientations.FirstOrDefault((Orientation o) => o.GameOrientation == i2.OriginalOrientation) ?? i2.Orientations[0];
			if (!Fits(p, array, orientation.Mask, i2.OriginalX, i2.OriginalY))
			{
				return null;
			}
			Placement placement = new Placement(i2.StableId, i2.OriginalX, i2.OriginalY, orientation.GameOrientation, orientation.Mask, i2.PrimaryCategory, orientation.Mask.Width > orientation.Mask.Height);
			Mark(array, placement, value: true);
			list.Add(placement);
		}
		return list.ToArray();
	}

	public static string DescribeSplits(IReadOnlyList<Placement> placements)
	{
		List<string> list = new List<string>();
		foreach (IGrouping<string, Placement> item in from g in placements.Where((Placement p) => p.Category != "~fixed").GroupBy<Placement, string>((Placement p) => ItemTypeKey(p.StableId), StringComparer.Ordinal)
			where g.Count() > 1
			select g)
		{
			int num = HorizontalRunCount(item.ToArray());
			if (num > 1)
			{
				list.Add(item.Key + "x" + num);
			}
		}
		if (list.Count != 0)
		{
			return string.Join(",", list.OrderBy<string, string>((string x) => x, StringComparer.Ordinal).Take(16));
		}
		return "none";
	}

	private static int HorizontalRunCount(IReadOnlyList<Placement> a)
	{
		int[] parent = Enumerable.Range(0, a.Count).ToArray();
		for (int i = 0; i < a.Count; i++)
		{
			for (int j = i + 1; j < a.Count; j++)
			{
				bool flag = false;
				foreach (Cell cell in a[i].Mask.Cells)
				{
					foreach (Cell cell2 in a[j].Mask.Cells)
					{
						if (Math.Abs(a[i].X + cell.X - (a[j].X + cell2.X)) + Math.Abs(a[i].Y + cell.Y - (a[j].Y + cell2.Y)) == 1)
						{
							flag = true;
						}
					}
				}
				if (flag)
				{
					Union(i, j);
				}
			}
		}
		return Enumerable.Range(0, a.Count).Select(Find).Distinct()
			.Count();
		int Find(int x)
		{
			while (parent[x] != x)
			{
				parent[x] = parent[parent[x]];
				x = parent[x];
			}
			return x;
		}
		void Union(int x, int y)
		{
			x = Find(x);
			y = Find(y);
			if (x != y)
			{
				parent[y] = x;
			}
		}
	}

	public static void ValidateProblem(LayoutProblem p)
	{
		if (p.Width <= 0 || p.Height <= 0 || p.Usable.GetLength(0) != p.Width || p.Usable.GetLength(1) != p.Height)
		{
			throw new ArgumentException("Invalid warehouse dimensions.");
		}
		if (p.Items.Select((LayoutItem i) => i.StableId).Distinct<string>(StringComparer.Ordinal).Count() != p.Items.Count)
		{
			throw new ArgumentException("Stable IDs must be unique.");
		}
		if (p.Items.Any((LayoutItem i) => i.Orientations.Count == 0))
		{
			throw new ArgumentException("Every item needs an orientation.");
		}
	}
}
