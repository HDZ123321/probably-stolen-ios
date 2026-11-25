using System.Collections.Generic;

namespace SiaCanon63.Core;

public sealed record InventoryObservation(nint Pointer, string Geometry, IReadOnlyList<SnapshotItem> Items);
