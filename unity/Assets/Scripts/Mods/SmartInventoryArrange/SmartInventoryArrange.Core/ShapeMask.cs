using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartInventoryArrange.Core;

public sealed class ShapeMask
{
	public int Width { get; }

	public int Height { get; }

	public IReadOnlyList<Cell> Cells { get; }

	internal Cell[] RawCells { get; }

	public int Area => Cells.Count;

	public string Signature { get; }

	public ShapeMask(IEnumerable<Cell> cells)
	{
		Cell[] array = (from c in cells.Distinct()
			orderby c.Y, c.X
			select c).ToArray();
		if (array.Length == 0)
		{
			throw new ArgumentException("Shape must contain at least one cell.");
		}
		int minX = array.Min((Cell c) => c.X);
		int minY = array.Min((Cell c) => c.Y);
		Cell[] source = (RawCells = (Cell[])(Cells = (from c in array
			select new Cell(c.X - minX, c.Y - minY) into c
			orderby c.Y, c.X
			select c).ToArray()));
		Width = source.Max((Cell c) => c.X) + 1;
		Height = source.Max((Cell c) => c.Y) + 1;
		Signature = string.Join(";", source.Select((Cell c) => $"{c.X},{c.Y}"));
	}

	internal static ShapeMask FromScannedRows(List<Cell> ordered, int offsetX, int offsetY)
	{
		return new ShapeMask(ordered, offsetX, offsetY);
	}

	private ShapeMask(List<Cell> ordered, int offsetX, int offsetY)
	{
		Cell[] array = new Cell[ordered.Count];
		int num = 0;
		int num2 = 0;
		int num3 = ordered.Count - 1;
		for (int i = 0; i < array.Length; i++)
		{
			Cell cell = ordered[i];
			int num4 = cell.X - offsetX;
			int num5 = cell.Y - offsetY;
			array[i] = new Cell(num4, num5);
			num = Math.Max(num, num4);
			num2 = Math.Max(num2, num5);
			num3 = checked(num3 + 1 + DecimalDigits(num4) + DecimalDigits(num5));
		}
		RawCells = array;
		Cells = array;
		Width = num + 1;
		Height = num2 + 1;
		Signature = string.Create(num3, array, delegate(Span<char> span, Cell[] coords)
		{
			int num6 = 0;
			for (int j = 0; j < coords.Length; j++)
			{
				Cell cell2 = coords[j];
				if (num6 != 0)
				{
					span[num6++] = ';';
				}
				int x = cell2.X;
				ref Span<char> reference = ref span;
				int num7 = num6;
				x.TryFormat(reference.Slice(num7, reference.Length - num7), out var charsWritten);
				num6 += charsWritten;
				span[num6++] = ',';
				x = cell2.Y;
				reference = ref span;
				num7 = num6;
				x.TryFormat(reference.Slice(num7, reference.Length - num7), out var charsWritten2);
				num6 += charsWritten2;
			}
		});
	}

	private static int DecimalDigits(int value)
	{
		int num = 1;
		while (value >= 10)
		{
			value /= 10;
			num++;
		}
		return num;
	}

	public ShapeMask Rotate90()
	{
		return new ShapeMask(Cells.Select((Cell c) => new Cell(Height - 1 - c.Y, c.X)));
	}
}
