using System;

namespace SmartInventoryArrange;

internal static class PostInsertGestureFinish
{
	internal static void Run(PostInsertArrange.Gesture? state, Exception? nativeFailure)
	{
		try
		{
			PostInsertArrange.Finish(state, nativeFailure == null);
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("post-insert-gesture", error);
		}
	}
}
