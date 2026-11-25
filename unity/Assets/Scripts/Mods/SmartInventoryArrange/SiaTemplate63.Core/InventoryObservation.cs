using System.Collections.Generic;

namespace SiaTemplate63.Core;

public sealed record InventoryObservation(nint Pointer, string Geometry, IReadOnlyList<SnapshotItem> Items);
