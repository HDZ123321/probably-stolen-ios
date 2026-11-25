using System;
using System.Collections.Generic;

namespace SiaTemplate63.Core;

public sealed class LayoutProblem
{
	public int Width { get; init; }

	public int Height { get; init; }

	public bool[,] Usable { get; init; } = new bool[0, 0];

	public IReadOnlyList<Placement> Fixed { get; init; } = Array.Empty<Placement>();

	public IReadOnlyList<LayoutItem> Items { get; init; } = Array.Empty<LayoutItem>();

	public IReadOnlyDictionary<string, int> CategoryOrder { get; init; } = new Dictionary<string, int>(StringComparer.Ordinal);
}
