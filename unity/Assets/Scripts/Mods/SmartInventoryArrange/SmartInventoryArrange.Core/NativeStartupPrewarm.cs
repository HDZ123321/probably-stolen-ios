using System.Threading;

namespace SmartInventoryArrange.Core;

internal static class NativeStartupPrewarm
{
	internal readonly record struct Report(long MainNodes, long ChildNodes, bool Gun, bool Rect, bool Word);

	internal static Report Run(CancellationToken cancellation)
	{
		return Native34Solver.WarmNativePaths(cancellation);
	}
}
