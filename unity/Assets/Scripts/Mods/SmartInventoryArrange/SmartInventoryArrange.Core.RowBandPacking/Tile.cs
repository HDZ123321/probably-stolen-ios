namespace SmartInventoryArrange.Core.RowBandPacking;

internal sealed record Tile(ulong Kinds, int NGroups, int W, int H, int Area, int Unlock, Pin[] Pins, ulong[] Rows, ulong[] NeedsLeft, ulong RightSide, long BigDebt, long SizeWeight, int Serial);
