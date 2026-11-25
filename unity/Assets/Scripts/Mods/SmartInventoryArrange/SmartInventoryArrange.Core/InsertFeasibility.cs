using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartInventoryArrange.Core;

internal sealed class InsertFeasibility
{
	private readonly bool[,] _open;

	private readonly ulong[]? _rows;

	private readonly int _w;

	private readonly int _h;

	private readonly int _rowRun;

	private readonly int _colRun;

	internal int FreeAfterResidents { get; }

	internal InsertFeasibility(LayoutProblem board, IReadOnlyList<Placement> residents)
	{
		_w = board.Width;
		_h = board.Height;
		_open = (bool[,])board.Usable.Clone();
		foreach (Placement item in board.Fixed)
		{
			Cell[] rawCells = item.Mask.RawCells;
			for (int i = 0; i < rawCells.Length; i++)
			{
				Cell cell = rawCells[i];
				_open[item.X + cell.X, item.Y + cell.Y] = false;
			}
		}
		_rows = ((_w <= 64) ? new ulong[_h] : null);
		int num = 0;
		int[] array = new int[_w];
		for (int j = 0; j < _h; j++)
		{
			int num2 = 0;
			for (int k = 0; k < _w; k++)
			{
				if (!_open[k, j])
				{
					num2 = 0;
					array[k] = 0;
					continue;
				}
				num++;
				if (_rows != null)
				{
					_rows[j] |= (ulong)(1L << k);
				}
				_rowRun = Math.Max(_rowRun, ++num2);
				_colRun = Math.Max(_colRun, ++array[k]);
			}
		}
		FreeAfterResidents = num - residents.Sum((Placement r) => r.Mask.Area);
	}

	internal bool AnyIncoming(IReadOnlyList<LayoutItem> incoming)
	{
		return incoming.Any((LayoutItem i) => i.Area <= FreeAfterResidents && i.Orientations.Any((Orientation o) => Count(o.Mask, 1) != 0));
	}

	internal bool CouldPlace(LayoutItem[] required)
	{
		if (required.Any((LayoutItem i) => i.Orientations.Count == 0))
		{
			return false;
		}
		foreach (IGrouping<string, LayoutItem> item in required.GroupBy<LayoutItem, string>((LayoutItem i) => string.Join("|", i.Orientations.Select((Orientation o) => o.Mask.Signature).Distinct<string>(StringComparer.Ordinal).OrderBy<string, string>((string s) => s, StringComparer.Ordinal)), StringComparer.Ordinal))
		{
			int num = item.Count();
			foreach (Orientation item2 in from g in item.First().Orientations.GroupBy<Orientation, string>((Orientation o) => o.Mask.Signature, StringComparer.Ordinal)
				select g.First())
			{
				num -= Count(item2.Mask, num);
				if (num == 0)
				{
					break;
				}
			}
			if (num != 0)
			{
				return false;
			}
		}
		return true;
	}

	private int Count(ShapeMask shape, int limit)
	{
		int num = _w - shape.Width;
		int num2 = _h - shape.Height;
		if (num < 0 || num2 < 0 || (shape.Area == shape.Width * shape.Height && (shape.Width > _rowRun || shape.Height > _colRun)))
		{
			return 0;
		}
		int num3 = 0;
		if (_rows != null)
		{
			ulong num4 = (ulong)((num == 63) ? (-1) : ((1L << num + 1) - 1));
			for (int i = 0; i <= num2; i++)
			{
				ulong num5 = num4;
				Cell[] rawCells = shape.RawCells;
				for (int j = 0; j < rawCells.Length; j++)
				{
					Cell cell = rawCells[j];
					num5 &= _rows[i + cell.Y] >> cell.X;
					if (num5 == 0L)
					{
						break;
					}
				}
				while (num5 != 0L)
				{
					if (++num3 == limit)
					{
						return limit;
					}
					num5 &= num5 - 1;
				}
			}
		}
		else
		{
			for (int k = 0; k <= num2; k++)
			{
				for (int l = 0; l <= num; l++)
				{
					bool flag = true;
					Cell[] rawCells = shape.RawCells;
					for (int j = 0; j < rawCells.Length; j++)
					{
						Cell cell2 = rawCells[j];
						if (!_open[l + cell2.X, k + cell2.Y])
						{
							flag = false;
							break;
						}
					}
					if (flag && ++num3 == limit)
					{
						return num3;
					}
				}
			}
		}
		return num3;
	}
}
