using System.Collections.Generic;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

internal sealed record AltCrossPlan(IReadOnlyList<Placement> Source, IReadOnlyList<Placement> Target, string[] Returned);
