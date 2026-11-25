using System.Collections.Generic;

namespace SmartInventoryArrange.Core;

internal sealed record FixedPlacementPlan(IReadOnlyList<Placement> Movables, int LocalMoves, bool KeepResidentPoses = false);
