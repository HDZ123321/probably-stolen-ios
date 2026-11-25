using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartInventoryArrange.Core;

internal static class ModuleVisualOrder
{
	private readonly record struct Entry(int Index, string ItemId, ModuleSeries Series, Placement Pose)
	{
		internal int Anchor(int width)
		{
			return (Pose.Y + Pose.Mask.RawCells[0].Y) * width + Pose.X + Pose.Mask.RawCells[0].X;
		}

		internal Entry At(int x, int y)
		{
			return this with
			{
				Pose = Pose with
				{
					X = x,
					Y = y
				}
			};
		}
	}

	internal static ModuleSeries Classify(string itemId, string? moduleType)
	{
		switch (moduleType)
		{
		case "MODULE_TYPE_UNIVERSAL":
		{
			ModuleSeries result;
			switch (itemId)
			{
			case "system_module_quality":
			case "system_module_fineness":
				result = ModuleSeries.Quality;
				break;
			case "system_module_performance":
			case "system_module_overclock":
				result = ModuleSeries.Performance;
				break;
			case "system_module_efficiancy":
			case "system_module_eco":
			case "system_module_streamlining":
				result = ModuleSeries.Efficiency;
				break;
			case "system_capped_neural_core":
			case "system_uncapped_neural_core":
				result = ModuleSeries.NeuralCore;
				break;
			default:
				result = ModuleSeries.None;
				break;
			}
			return result;
		}
		case "MODULE_TYPE_HYDROPONIC":
			return ModuleSeries.Hydroponic;
		case "MODULE_TYPE_ALARM":
			return ModuleSeries.Alarm;
		case "MODULE_TYPE_FURNACE":
			return ModuleSeries.Furnace;
		case "MODULE_TYPE_NAVIGATION":
			return ModuleSeries.Navigation;
		case "MODULE_TYPE_HULL":
			return ModuleSeries.Hull;
		case "MODULE_TYPE_PRINTER":
			return ModuleSeries.Printer;
		case "MODULE_TYPE_CHEM":
			return ModuleSeries.Chemical;
		case "MODULE_TYPE_EVAPORATOR":
			return ModuleSeries.Evaporator;
		case "MODULE_TYPE_SCAV_SCANNER":
			return ModuleSeries.Scanner;
		case "MODULE_TYPE_DNA_MANIPULATOR":
			return ModuleSeries.DnaManipulator;
		default:
			return ModuleSeries.None;
		}
	}

	internal static IReadOnlyList<Placement> Apply(LayoutProblem problem, IReadOnlyList<Placement> placements, IReadOnlyDictionary<string, ModuleSeries> series)
	{
		if (series.Count < 2)
		{
			return placements;
		}
		if (!Native34Solver.ValidateLayout(problem, placements))
		{
			return placements;
		}
		Dictionary<string, string> consistent = (from g in problem.Items.GroupBy<LayoutItem, string>((LayoutItem i) => i.ItemId, StringComparer.Ordinal)
			where g.Select((LayoutItem i) => series.GetValueOrDefault(i.StableId)).Distinct().Take(2)
				.Count() == 1
			select g).SelectMany((IGrouping<string, LayoutItem> g) => g.Where((LayoutItem i) => series.ContainsKey(i.StableId))).ToDictionary<LayoutItem, string, string>((LayoutItem i) => i.StableId, (LayoutItem i) => i.ItemId, StringComparer.Ordinal);
		Entry[] array = (from e in placements.Select((Placement p, int i) => new Entry(i, consistent.GetValueOrDefault(p.StableId) ?? "", series.GetValueOrDefault(p.StableId), p))
			where e.ItemId.Length != 0 && e.Series != ModuleSeries.None
			select e).ToArray();
		if (array.Length < 2)
		{
			return placements;
		}
		Entry[] ordered = array.OrderBy((Entry e) => e.Series).ThenBy((Entry e) => e.Pose.Mask, Comparer<ShapeMask>.Create(CompareShape)).ThenBy<Entry, string>((Entry e) => e.ItemId, StringComparer.Ordinal)
			.ThenBy((Entry e) => e.Anchor(problem.Width))
			.ToArray();
		List<Entry> list = new List<Entry>(array.Length);
		foreach (IGrouping<string, Entry> item in ordered.GroupBy<Entry, string>((Entry e) => e.Pose.Mask.Signature, StringComparer.Ordinal))
		{
			Placement[] array2 = (from e in item
				orderby e.Anchor(problem.Width)
				select e.Pose).ToArray();
			int num = 0;
			foreach (Entry item2 in item)
			{
				Placement placement = array2[num++];
				list.Add(item2.At(placement.X, placement.Y));
			}
		}
		Entry[] best = array;
		(int SeriesRuns, int SeriesRegions, int SeriesDescents, int ShapeDescents, int ShapeRuns, int TypeRuns, int TypeRegions) bestScore = Rank(array, problem.Width);
		Consider(list.ToArray());
		if (ordered.Any((Entry e) => e.Pose.Mask.Signature != ordered[0].Pose.Mask.Signature))
		{
			Entry[] array3 = FillFootprint(ordered, problem.Width, problem.Height);
			if (array3 != null)
			{
				Consider(array3);
			}
		}
		if (best == array)
		{
			return placements;
		}
		Placement[] array4 = placements.ToArray();
		Entry[] array5 = best;
		for (int num2 = 0; num2 < array5.Length; num2++)
		{
			Entry entry = array5[num2];
			array4[entry.Index] = entry.Pose;
		}
		if (!Native34Solver.ValidateLayout(problem, array4))
		{
			return placements;
		}
		return array4;
		void Consider(Entry[] candidate)
		{
			(int, int, int, int, int, int, int) tuple = Rank(candidate, problem.Width);
			if (tuple.CompareTo(bestScore) < 0)
			{
				best = candidate;
				bestScore = tuple;
			}
		}
	}

	private static int CompareShape(ShapeMask a, ShapeMask b)
	{
		int num = b.Area.CompareTo(a.Area);
		if (num != 0)
		{
			return num;
		}
		num = b.Height.CompareTo(a.Height);
		if (num != 0)
		{
			return num;
		}
		num = b.Width.CompareTo(a.Width);
		if (num == 0)
		{
			return StringComparer.Ordinal.Compare(a.Signature, b.Signature);
		}
		return num;
	}

	private static Entry[]? FillFootprint(Entry[] ordered, int width, int height)
	{
		bool[] free = new bool[checked(width * height)];
		for (int i = 0; i < ordered.Length; i++)
		{
			Entry entry = ordered[i];
			Cell[] rawCells = entry.Pose.Mask.RawCells;
			for (int j = 0; j < rawCells.Length; j++)
			{
				Cell cell = rawCells[j];
				free[(entry.Pose.Y + cell.Y) * width + entry.Pose.X + cell.X] = true;
			}
		}
		bool[] array = new bool[ordered.Length];
		Entry[] array2 = new Entry[ordered.Length];
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		int k = 0;
		int num = 0;
		int num2 = 0;
		for (int l = 0; l < ordered.Length; l++)
		{
			for (; k < free.Length && !free[k]; k++)
			{
			}
			if (k == free.Length)
			{
				return null;
			}
			hashSet.Clear();
			bool flag = false;
			for (int m = num; m < ordered.Length; m++)
			{
				if (array[m])
				{
					continue;
				}
				Entry entry2 = ordered[m];
				ShapeMask mask = entry2.Pose.Mask;
				if (!hashSet.Add(mask.Signature))
				{
					continue;
				}
				if (++num2 > 4096)
				{
					return null;
				}
				Cell cell2 = mask.RawCells[0];
				int x = k % width - cell2.X;
				int y = k / width - cell2.Y;
				if (x >= 0 && y >= 0 && x + mask.Width <= width && y + mask.Height <= height && !mask.RawCells.Any((Cell c) => !free[(y + c.Y) * width + x + c.X]))
				{
					Cell[] rawCells = mask.RawCells;
					for (int i = 0; i < rawCells.Length; i++)
					{
						Cell cell3 = rawCells[i];
						free[(y + cell3.Y) * width + x + cell3.X] = false;
					}
					flag = (array[m] = true);
					array2[l] = entry2.At(x, y);
					for (; num < array.Length && array[num]; num++)
					{
					}
					break;
				}
			}
			if (!flag)
			{
				return null;
			}
		}
		return array2;
	}

	private static (int SeriesRuns, int SeriesRegions, int SeriesDescents, int ShapeDescents, int ShapeRuns, int TypeRuns, int TypeRegions) Rank(Entry[] entries, int width)
	{
		int num = 1;
		int num2 = 0;
		int num3 = 0;
		int num4 = 1;
		int num5 = 1;
		Entry[] array = entries.OrderBy((Entry e) => e.Anchor(width)).ToArray();
		for (int num6 = 1; num6 < array.Length; num6++)
		{
			Entry entry = array[num6 - 1];
			Entry entry2 = array[num6];
			if (entry.Series != entry2.Series)
			{
				num++;
				if ((int)entry.Series > (int)entry2.Series)
				{
					num2++;
				}
			}
			else if (CompareShape(entry.Pose.Mask, entry2.Pose.Mask) > 0)
			{
				num3++;
			}
			if (entry.Series != entry2.Series || entry.Pose.Mask.Signature != entry2.Pose.Mask.Signature)
			{
				num4++;
			}
			if (entry.Series != entry2.Series || entry.ItemId != entry2.ItemId)
			{
				num5++;
			}
		}
		int item = (from e in entries
			group e by e.Series).Sum((IGrouping<ModuleSeries, Entry> g) => Native34Solver.InstanceComponents(g.Select((Entry e) => e.Pose).ToArray()));
		int item2 = entries.GroupBy<Entry, string>((Entry e) => e.ItemId, StringComparer.Ordinal).Sum((IGrouping<string, Entry> g) => Native34Solver.InstanceComponents(g.Select((Entry e) => e.Pose).ToArray()));
		return (SeriesRuns: num, SeriesRegions: item, SeriesDescents: num2, ShapeDescents: num3, ShapeRuns: num4, TypeRuns: num5, TypeRegions: item2);
	}
}
