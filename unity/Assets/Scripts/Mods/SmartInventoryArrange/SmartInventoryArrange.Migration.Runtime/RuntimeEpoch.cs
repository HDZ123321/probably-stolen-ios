namespace SmartInventoryArrange.Migration.Runtime;

internal sealed class RuntimeEpoch
{
	internal bool Enabled { get; private set; }

	internal long Generation { get; private set; }

	internal void Enable()
	{
		Enabled = true;
		Invalidate();
	}

	internal void Disable()
	{
		Enabled = false;
		Invalidate();
	}

	internal void Invalidate()
	{
		checked
		{
			Generation++;
		}
	}

	internal bool IsCurrent(long generation)
	{
		if (Enabled)
		{
			return generation == Generation;
		}
		return false;
	}
}
