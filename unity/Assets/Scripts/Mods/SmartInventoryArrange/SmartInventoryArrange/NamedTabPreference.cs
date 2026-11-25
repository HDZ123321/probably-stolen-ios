using System.Collections.Generic;
using System.Linq;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

internal static class NamedTabPreference
{
	internal static IEnumerable<(PageContentIndex.RankedTab Tab, char Layer)> Rank(string id, IReadOnlyList<string> tags, IReadOnlyList<(int Tab, PageContentIndex Index)> pages, IReadOnlyDictionary<int, NamedTabCatalog.Name>? names)
	{
		var (same, similar) = PageContentIndex.Rank(id, tags, pages);
		PageContentIndex.RankedTab[] array;
		if (names == null)
		{
			array = same;
			foreach (PageContentIndex.RankedTab item in array)
			{
				yield return (Tab: item, Layer: 'S');
			}
			array = similar;
			foreach (PageContentIndex.RankedTab item2 in array)
			{
				yield return (Tab: item2, Layer: 'C');
			}
			yield break;
		}
		(PageContentIndex.RankedTab Rank, NamedTabCatalog.Name Name)[] named = pages.Select<(int, PageContentIndex), (PageContentIndex.RankedTab, NamedTabCatalog.Name)>(((int Tab, PageContentIndex Index) p, int n) => (Rank: new PageContentIndex.RankedTab(p.Tab, n, p.Index.Count(id).Instances, p.Index.Similarity(tags)), Name: names[p.Tab])).ToArray();
		(PageContentIndex.RankedTab, int)[] array2 = (from x in named
			where !x.Name.Fallback
			select (Rank: x.Rank, Strength: x.Name.Match(id, tags)) into x
			where x.Strength != 0
			orderby x.Rank.Same != 0 descending, x.Strength descending, x.Rank.Score.Ratio descending, x.Rank.NativeRank
			select x).ToArray();
		HashSet<int> emitted = new HashSet<int>();
		(PageContentIndex.RankedTab Rank, int Strength)[] array3 = array2;
		for (int i = 0; i < array3.Length; i++)
		{
			(PageContentIndex.RankedTab, int) tuple2 = array3[i];
			if (emitted.Add(tuple2.Item1.Tab))
			{
				yield return (Tab: tuple2.Item1, Layer: 'T');
			}
		}
		array = same;
		for (int i = 0; i < array.Length; i++)
		{
			PageContentIndex.RankedTab item3 = array[i];
			if (emitted.Add(item3.Tab))
			{
				yield return (Tab: item3, Layer: 'S');
			}
		}
		array = similar;
		for (int i = 0; i < array.Length; i++)
		{
			PageContentIndex.RankedTab item4 = array[i];
			if (emitted.Add(item4.Tab))
			{
				yield return (Tab: item4, Layer: 'C');
			}
		}
		(PageContentIndex.RankedTab Rank, NamedTabCatalog.Name Name)[] array4 = named;
		for (int i = 0; i < array4.Length; i++)
		{
			(PageContentIndex.RankedTab, NamedTabCatalog.Name) tuple3 = array4[i];
			if (tuple3.Item2.Fallback && emitted.Add(tuple3.Item1.Tab))
			{
				yield return (Tab: tuple3.Item1, Layer: 'F');
			}
		}
	}
}
