using System;
using System.Linq;

namespace SmartInventoryArrange.Core;

public readonly record struct BudgetPlan(long Compatibility, long Slab, long Columns, long RootSlice, long MaxRootSlice, int MaxHeights, long CertifiedColumns = 0L, long CompatibilityExtension = 0L)
{
	public static BudgetPlan Zero => new BudgetPlan(0L, 0L, 0L, 1L, 1L, 0, 0L, 0L);

	public static BudgetPlan Research(LayoutProblem p)
	{
		int num = 0;
		bool[,] usable = p.Usable;
		int upperBound = usable.GetUpperBound(0);
		int upperBound2 = usable.GetUpperBound(1);
		for (int i = usable.GetLowerBound(0); i <= upperBound; i++)
		{
			for (int j = usable.GetLowerBound(1); j <= upperBound2; j++)
			{
				if (usable[i, j])
				{
					num++;
				}
			}
		}
		bool flag = p.Items.Any((LayoutItem layoutItem) => layoutItem.Categories.Contains<string>("FIREARM", StringComparer.Ordinal));
		if (num > 100)
		{
			if (num <= 300)
			{
				if (flag)
				{
					return new BudgetPlan(1800L, 4200L, 6000L, 250L, 1000L, 3, 2000L, 0L);
				}
				return new BudgetPlan(100000L, 118000L, 16000L, 1500L, 9000L, 4, 24000L, 0L);
			}
			if (flag)
			{
				return new BudgetPlan(0L, 500000L, 500000L, 700L, 35000L, 4, 0L, 0L);
			}
			return new BudgetPlan(0L, 500000L, 500000L, 1000L, 35000L, 4, 0L, 0L);
		}
		if (flag)
		{
			return new BudgetPlan(800L, 1600L, 2500L, 160L, 600L, 3, 0L, 0L);
		}
		return new BudgetPlan(26000L, 30000L, 6500L, 350L, 2000L, 3, 6500L, 0L);
	}
}
