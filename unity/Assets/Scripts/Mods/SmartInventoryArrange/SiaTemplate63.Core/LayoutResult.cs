using System;
using System.Collections.Generic;

namespace SiaTemplate63.Core;

public sealed record LayoutResult(bool Complete, IReadOnlyList<Placement> Placements, LayoutScore Score, bool UsedFallback, bool TimedOut, TimeSpan Elapsed, int Holes, int NarrowFragments);
