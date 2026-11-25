namespace SmartInventoryArrange;

internal static class DropGestureLifetime
{
	internal static void Clear()
	{
		PageRouteGesture.Active = null;
		NativeInsertUndoCapture.Active = null;
		FacilityDropPreview.Clear();
	}
}
