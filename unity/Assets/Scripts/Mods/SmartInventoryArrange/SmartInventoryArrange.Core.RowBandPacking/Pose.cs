using System.Linq;

namespace SmartInventoryArrange.Core.RowBandPacking;

internal sealed record Pose(int Orientation, int[][] Cells)
{
	public int W { get; } = Cells.Max((int[] c) => c[0]) + 1;

	public int H { get; } = Cells.Max((int[] c) => c[1]) + 1;
}
