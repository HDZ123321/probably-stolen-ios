using System;
using System.Linq;

namespace SmartInventoryArrange.Core;

internal static class CanonicalSeedPacking
{
	internal static Placement[]? TryPack(LayoutProblem p)
	{
		LayoutItem[] array = p.Items.ToArray();
		IOrderedEnumerable<LayoutItem>[] obj = new IOrderedEnumerable<LayoutItem>[4]
		{
			from i in array
				orderby i.Area descending, i.Orientations.Max((Orientation o) => o.Mask.Height) descending
				select i,
			from i in array
				orderby i.Orientations.Min((Orientation o) => o.Mask.Width) descending, i.Area descending
				select i,
			from i in array
				orderby i.Orientations.Max((Orientation o) => o.Mask.Height) descending, i.Area descending
				select i,
			array.OrderBy<LayoutItem, string>((LayoutItem i) => i.ItemId, StringComparer.Ordinal).ThenByDescending((LayoutItem i) => i.Area)
		};
		bool[,] array2 = new bool[p.Width, p.Height];
		Placement[] array3 = new Placement[array.Length];
		IOrderedEnumerable<LayoutItem>[] array4 = obj;
		foreach (IOrderedEnumerable<LayoutItem> source in array4)
		{
			for (int num2 = 0; num2 < p.Height; num2++)
			{
				for (int num3 = 0; num3 < p.Width; num3++)
				{
					array2[num3, num2] = !p.Usable[num3, num2];
				}
			}
			foreach (Placement item in p.Fixed)
			{
				foreach (Cell cell in item.Mask.Cells)
				{
					array2[item.X + cell.X, item.Y + cell.Y] = true;
				}
			}
			int num4 = 0;
			foreach (LayoutItem item2 in source.ThenBy<LayoutItem, string>((LayoutItem i) => i.ItemId, StringComparer.Ordinal).ThenBy<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal))
			{
				Orientation orientation = null;
				int num5 = -1;
				int num6 = -1;
				int num7 = int.MaxValue;
				foreach (Orientation item3 in from o in item2.Orientations
					orderby o.Mask.Width > o.Mask.Height, o.GameOrientation
					select o)
				{
					for (int num8 = 0; num8 + item3.Mask.Height <= p.Height && num8 + item3.Mask.Height <= num7; num8++)
					{
						bool flag = false;
						for (int num9 = 0; num9 + item3.Mask.Width <= p.Width; num9++)
						{
							bool flag2 = true;
							foreach (Cell cell2 in item3.Mask.Cells)
							{
								if (array2[num9 + cell2.X, num8 + cell2.Y])
								{
									flag2 = false;
									break;
								}
							}
							if (flag2)
							{
								int num10 = num8 + item3.Mask.Height;
								if (num10 < num7 || (num10 == num7 && (num8 < num6 || (num8 == num6 && num9 < num5))))
								{
									orientation = item3;
									num5 = num9;
									num6 = num8;
									num7 = num10;
								}
								flag = true;
								break;
							}
						}
						if (flag)
						{
							break;
						}
					}
				}
				if (orientation == null)
				{
					break;
				}
				foreach (Cell cell3 in orientation.Mask.Cells)
				{
					array2[num5 + cell3.X, num6 + cell3.Y] = true;
				}
				array3[num4++] = new Placement(item2.StableId, num5, num6, orientation.GameOrientation, orientation.Mask, item2.PrimaryCategory, orientation.Rotated);
			}
			if (num4 == array.Length)
			{
				return array3.OrderBy<Placement, string>((Placement a) => a.StableId, StringComparer.Ordinal).ToArray();
			}
		}
		return null;
	}
}
