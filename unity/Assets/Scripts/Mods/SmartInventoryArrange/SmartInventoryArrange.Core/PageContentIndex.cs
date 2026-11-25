using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartInventoryArrange.Core;

internal sealed class PageContentIndex
{
	internal readonly record struct Quantity(int Instances, long Units);

	internal readonly record struct Match(long Matched, long Total)
	{
		internal bool Suitable
		{
			get
			{
				if (Total > 0)
				{
					return Matched * 100 >= Total * 25;
				}
				return false;
			}
		}

		internal decimal Ratio
		{
			get
			{
				if (Total != 0L)
				{
					return (decimal)Matched / (decimal)Total;
				}
				return 0m;
			}
		}
	}

	internal readonly record struct RankedTab(int Tab, int NativeRank, int Same, Match Score);

	private const long CellMass = 1000000L;

	internal const int ThresholdPercent = 25;

	internal const int BroadWeight = 55;

	internal const int HouseholdWeight = 30;

	internal const int SpecificWeight = 100;

	private const int Exact = 2;

	private const int Related = 1;

	private static readonly HashSet<string> Broad = new HashSet<string>(StringComparer.Ordinal) { "FOOD", "MEDICAL", "MATERIAL", "SUBSTANCE", "WEAPON", "TOOL", "MODULE" };

	private static readonly HashSet<string> Detail = new HashSet<string>(StringComparer.Ordinal)
	{
		"SUPPLY_CRATE", "MEDICAL_TOOL", "ART", "WATER", "WATER_RATION", "FARMING_SUPPLIES", "CHEMICAL_SUPPLIES", "FRESH_FOOD", "PROCESSED_FOOD", "TREAT",
		"BREVAGE", "DOCUMENT", "ACCESS_CARD", "SEED", "MODIFIED_SEED", "BASIC_MATERIAL", "REFINED_MATERIAL", "ENERGY_CELL", "NARCOTIC", "POISON",
		"STORAGE", "WATER_PURIFICATION_SUPPLY", "OXYGEN_SUPPLY", "ALCOHOL", "MELEE_WEAPON", "FIREARM", "AMMUNITION", "MUNITION", "GUN_MOD", "NODE",
		"HYDROPONIC_MODULE", "ALARM_MODULE", "PRINTER_MODULE", "EVAPORATOR_MODULE", "MACHINE", "ORGAN", "ARMOR", "FILTER", "LOTTERY", "JUNK"
	};

	private static readonly (string Left, string Right)[] RelatedTags = new(string, string)[4]
	{
		("AMMUNITION", "FIREARM"),
		("AMMUNITION", "GUN_MOD"),
		("AMMUNITION", "MUNITION"),
		("WATER_RATION", "WATER")
	};

	private readonly Dictionary<string, Quantity> _items = new Dictionary<string, Quantity>(StringComparer.Ordinal);

	private readonly Dictionary<string, long> _mass = new Dictionary<string, long>(StringComparer.Ordinal);

	private long _occupied;

	internal Quantity Count(string itemId)
	{
		return _items.GetValueOrDefault(itemId);
	}

	internal static int Weight(string tag)
	{
		if (!(tag == "HOUSEHOLD_GOOD"))
		{
			if (!Broad.Contains(tag))
			{
				if (!Detail.Contains(tag))
				{
					return 0;
				}
				return 100;
			}
			return 55;
		}
		return 30;
	}

	internal void Add(string itemId, int units, int cells, IReadOnlyList<string>? tags)
	{
		if (cells <= 0)
		{
			return;
		}
		Quantity quantity = Count(itemId);
		_items[itemId] = new Quantity(quantity.Instances + 1, quantity.Units + Math.Max(units, 0));
		long num = (long)cells * 1000000L;
		_occupied += num;
		if (tags == null || tags.Count == 0)
		{
			return;
		}
		if (tags.Count == 1)
		{
			string text = tags[0];
			if (Weight(text) > 0)
			{
				_mass[text] = _mass.GetValueOrDefault(text) + num;
			}
		}
		else if (tags.Count == 2)
		{
			string text2 = tags[0];
			string text3 = tags[1];
			if (string.CompareOrdinal(text2, text3) > 0)
			{
				string text4 = text3;
				text3 = text2;
				text2 = text4;
			}
			int num2 = Weight(text2);
			int num3 = Weight(text3);
			if (text2 == text3 || num3 == 0)
			{
				if (num2 > 0)
				{
					_mass[text2] = _mass.GetValueOrDefault(text2) + num;
				}
			}
			else if (num2 == 0)
			{
				_mass[text3] = _mass.GetValueOrDefault(text3) + num;
			}
			else
			{
				long num4 = num * num2 / (num2 + num3);
				_mass[text2] = _mass.GetValueOrDefault(text2) + num4;
				_mass[text3] = _mass.GetValueOrDefault(text3) + num - num4;
			}
		}
		else
		{
			string[] array = (from tag2 in tags.Distinct<string>(StringComparer.Ordinal)
				where Weight(tag2) > 0
				select tag2).OrderBy<string, string>((string result) => result, StringComparer.Ordinal).ToArray();
			int num5 = 0;
			string[] array2 = array;
			foreach (string tag in array2)
			{
				num5 += Weight(tag);
			}
			long num7 = num;
			for (int num8 = 0; num8 < array.Length; num8++)
			{
				string text5 = array[num8];
				long num9 = ((num8 == array.Length - 1) ? num7 : (num * Weight(text5) / num5));
				_mass[text5] = _mass.GetValueOrDefault(text5) + num9;
				num7 -= num9;
			}
		}
	}

	internal Match Similarity(IReadOnlyList<string>? incomingTags)
	{
		if (_occupied == 0L || incomingTags == null || incomingTags.Count == 0)
		{
			return default(Match);
		}
		long num = 0L;
		foreach (KeyValuePair<string, long> item in _mass)
		{
			int num2 = 0;
			foreach (string incomingTag in incomingTags)
			{
				if (incomingTag == item.Key)
				{
					num2 = 2;
					break;
				}
				if (num2 != 0)
				{
					continue;
				}
				(string, string)[] relatedTags = RelatedTags;
				for (int i = 0; i < relatedTags.Length; i++)
				{
					(string, string) tuple = relatedTags[i];
					if ((incomingTag == tuple.Item1 && item.Key == tuple.Item2) || (incomingTag == tuple.Item2 && item.Key == tuple.Item1))
					{
						num2 = 1;
						break;
					}
				}
			}
			num += item.Value * num2;
		}
		return new Match(num, _occupied * 2);
	}

	internal static (RankedTab[] Same, RankedTab[] Similar) Rank(string itemId, IReadOnlyList<string> tags, IReadOnlyList<(int Tab, PageContentIndex Index)> pagesInNativeOrder)
	{
		RankedTab[] source = pagesInNativeOrder.Select<(int, PageContentIndex), RankedTab>(((int Tab, PageContentIndex Index) p, int n) => new RankedTab(p.Tab, n, p.Index.Count(itemId).Instances, p.Index.Similarity(tags))).ToArray();
		return (Same: (from p in source
			where p.Same > 0
			orderby p.Same descending, p.NativeRank
			select p).ToArray(), Similar: (from p in source
			where p.Same == 0 && p.Score.Suitable
			orderby p.Score.Ratio descending, p.NativeRank
			select p).ToArray());
	}
}
