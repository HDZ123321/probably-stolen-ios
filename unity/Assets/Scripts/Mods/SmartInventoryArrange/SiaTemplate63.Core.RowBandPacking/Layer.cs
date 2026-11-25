namespace SiaTemplate63.Core.RowBandPacking;

internal sealed record Layer(State? Previous, Tile Tile, int X, int Y);
