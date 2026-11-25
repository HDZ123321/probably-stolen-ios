using System;
using System.Collections.Generic;
using System.Linq;

namespace SiaTemplate63.Core;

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

	public ShapeMask Rotate90()
	{
		return new ShapeMask(Cells.Select((Cell c) => new Cell(Height - 1 - c.Y, c.X)));
	}
}
