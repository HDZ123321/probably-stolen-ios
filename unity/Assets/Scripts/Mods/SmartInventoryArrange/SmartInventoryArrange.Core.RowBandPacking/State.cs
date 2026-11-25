namespace SmartInventoryArrange.Core.RowBandPacking;

internal sealed class State
{
	public State? Prev;

	public Tile? Tile;

	public ulong Used;

	public ulong Right;

	public int Y;

	public int H;

	public int EndX;

	public int LockedH;

	public int UsedArea;

	public int OpenArea;

	public int Waste;

	public int Unlock;

	public int Count;

	public long BigDebt;

	public int Serial;

	public (int, int, int, int, long, int) Key;
}
