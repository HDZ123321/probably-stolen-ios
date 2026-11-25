using System;

namespace SmartInventoryArrange.Core;

internal static class InsertBudgetTable
{
	internal readonly record struct Rule(int EquivalentMs, int LocalPages, bool Extra);

	internal const int MinimumEquivalentMs = 100;

	private static readonly Rule[] Single = new Rule[3]
	{
		new Rule(275, 1, Extra: false),
		new Rule(700, 1, Extra: false),
		new Rule(700, 1, Extra: false)
	};

	private static readonly Rule[,] Hidden = new Rule[3, 4]
	{
		{
			new Rule(700, 2, Extra: false),
			new Rule(700, 3, Extra: true),
			new Rule(700, 2, Extra: false),
			new Rule(700, 1, Extra: false)
		},
		{
			new Rule(700, 2, Extra: true),
			new Rule(700, 3, Extra: true),
			new Rule(700, 2, Extra: false),
			new Rule(700, 5, Extra: true)
		},
		{
			new Rule(700, 2, Extra: true),
			new Rule(700, 3, Extra: true),
			new Rule(700, 4, Extra: true),
			new Rule(700, 5, Extra: true)
		}
	};

	internal static int Usable(bool[,] board)
	{
		int num = 0;
		int upperBound = board.GetUpperBound(0);
		int upperBound2 = board.GetUpperBound(1);
		for (int i = board.GetLowerBound(0); i <= upperBound; i++)
		{
			for (int j = board.GetLowerBound(1); j <= upperBound2; j++)
			{
				if (board[i, j])
				{
					num++;
				}
			}
		}
		return num;
	}

	internal static int Tier(int usable)
	{
		if (usable > 100)
		{
			if (usable > 300)
			{
				return 2;
			}
			return 1;
		}
		return 0;
	}

	internal static string Label(int tier)
	{
		return tier switch
		{
			1 => "101to300", 
			0 => "le100", 
			_ => "gt300", 
		};
	}

	internal static int TargetMs(int tier, int lightPages)
	{
		return Math.Min(800, tier switch
		{
			1 => 300, 
			0 => 150, 
			_ => 600, 
		} + 50 * Math.Max(0, lightPages - 1));
	}

	internal static Rule Get(int usable, int pages)
	{
		int num = Tier(usable);
		if (pages > 1)
		{
			return Hidden[num, Math.Min(5, pages) - 2];
		}
		return Single[num];
	}
}
