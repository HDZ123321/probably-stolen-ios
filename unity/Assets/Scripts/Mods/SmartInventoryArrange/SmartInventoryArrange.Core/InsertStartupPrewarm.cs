using System.Linq;
using System.Threading;

namespace SmartInventoryArrange.Core;

internal static class InsertStartupPrewarm
{
	internal static void Run(CancellationToken cancellation)
	{
		ShapeMask s = new ShapeMask(new Cell[1]
		{
			new Cell(0, 0)
		});
		ShapeMask s2 = new ShapeMask(new Cell[2]
		{
			new Cell(0, 0),
			new Cell(1, 0)
		});
		Run(4, 2, new LayoutItem[2]
		{
			Item("warm-bar-1", "warm-bar", s2, 1),
			Item("warm-bar-2", "warm-bar", s2, 1, 1)
		}, Item("warm-box", "warm-box", Box(2)), InsertPlanner.Pass.LocalOnly);
		Run(4, 4, new LayoutItem[4]
		{
			Item("warm-dot-1", "warm-dot", s, 1, 1),
			Item("warm-dot-2", "warm-dot", s, 1, 2),
			Item("warm-dot-3", "warm-dot", s, 2, 1),
			Item("warm-dot-4", "warm-dot", s, 2, 2)
		}, Item("warm-large", "warm-large", Box(3)), InsertPlanner.Pass.GlobalOnly);
		static ShapeMask Box(int n)
		{
			return new ShapeMask(from i in Enumerable.Range(0, n * n)
				select new Cell(i % n, i / n));
		}
		static LayoutItem Item(string id, string type, ShapeMask shapeMask, int x = 0, int y = 0)
		{
			return new LayoutItem
			{
				StableId = id,
				ItemId = type,
				PrimaryCategory = "MATERIAL",
				Categories = new string[1] { "MATERIAL" },
				OriginalMask = shapeMask,
				OriginalX = x,
				OriginalY = y,
				Orientations = new Orientation[1]
				{
					new Orientation(0, shapeMask, shapeMask.Width > shapeMask.Height)
				}
			};
		}
		void Run(int w, int h, LayoutItem[] residents, LayoutItem add, InsertPlanner.Pass pass)
		{
			cancellation.ThrowIfCancellationRequested();
			bool[,] array = new bool[w, h];
			for (int i = 0; i < h; i++)
			{
				for (int j = 0; j < w; j++)
				{
					array[j, i] = true;
				}
			}
			LayoutProblem layoutProblem = new LayoutProblem
			{
				Width = w,
				Height = h,
				Usable = array,
				Items = residents
			};
			Placement[] originals = residents.Select((LayoutItem layoutItem) => new Placement(layoutItem.StableId, layoutItem.OriginalX, layoutItem.OriginalY, 0, layoutItem.OriginalMask, layoutItem.PrimaryCategory, layoutItem.Orientations[0].Rotated)).ToArray();
			InsertWork insertWork = new InsertWork(100);
			InsertPlanner.Plan(layoutProblem, originals, new LayoutItem[1] { add }, () => cancellation.IsCancellationRequested, 128, null, pass, insertWork.For(layoutProblem, 1, 0L));
		}
	}
}
