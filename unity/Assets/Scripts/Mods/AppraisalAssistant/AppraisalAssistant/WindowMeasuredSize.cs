namespace AppraisalAssistant;

internal readonly record struct WindowMeasuredSize(float Width, float Height)
{
	internal bool Valid
	{
		get
		{
			if (!float.IsNaN(Width) && !float.IsInfinity(Width) && Width >= 0f && !float.IsNaN(Height) && !float.IsInfinity(Height))
			{
				return Height >= 0f;
			}
			return false;
		}
	}
}
