using System.Collections.Generic;

namespace SmartInventoryArrange.Core;

public sealed record InsertPlan(LayoutProblem Problem, IReadOnlyList<Placement> Placements, string[] IncomingIds, bool Complete, bool Direct, long Nodes, int Attempts, double SearchMs)
{
	public int LocalMoves { get; internal init; }

	public int LocalProbes { get; internal init; }

	public bool LocalBudgetLimited { get; internal init; }

	public string SearchStop { get; internal init; } = "";

	internal int MaxByArea { get; init; }
}
