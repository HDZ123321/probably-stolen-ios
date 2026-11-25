namespace SmartInventoryArrange.Core.RowBandPacking;

internal sealed record Winner(Pin[] Pins, int H, int F, int Enclosed, int Unlock, long BigDebt, int[] RowFill);
