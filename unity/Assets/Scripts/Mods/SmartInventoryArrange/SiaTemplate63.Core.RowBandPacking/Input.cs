namespace SiaTemplate63.Core.RowBandPacking;

internal sealed record Input(int Width, int Height, int Cap, int RefUnlock, int[][] Disabled, Item[] Items);
