namespace Snowforge.VanillaMachineAnimations;

internal readonly struct MachineRotationClips
{
	private readonly MachineAnimation counterClockwise;

	private readonly MachineAnimation clockwise;

	internal bool Available
	{
		get
		{
			if (counterClockwise == null)
			{
				return clockwise != null;
			}
			return true;
		}
	}

	internal MachineRotationClips(MachineAnimation counterClockwise, MachineAnimation clockwise)
	{
		this.counterClockwise = counterClockwise;
		this.clockwise = clockwise;
	}

	internal MachineAnimation ForOrientation(int orientation, bool flipped)
	{
		return ((flipped ? (-orientation) : orientation) & 3) switch
		{
			1 => counterClockwise, 
			3 => clockwise, 
			_ => null, 
		};
	}
}
