using System.Collections.Generic;

namespace SiaCanon63.Core;

internal sealed record FixedPlacementPlan(IReadOnlyList<Placement> Movables, int LocalMoves, bool KeepResidentPoses = false);
