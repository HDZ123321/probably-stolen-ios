namespace SmartInventoryArrange;

internal readonly record struct InputModifiers(InputModifier Raw, InputModifier Unconfirmed)
{
	internal InputModifier Active => Raw & ~Unconfirmed;

	internal bool Ctrl => (Active & InputModifier.Ctrl) != 0;

	internal bool Alt => (Active & InputModifier.Alt) != 0;

	internal bool Shift => (Active & InputModifier.Shift) != 0;

	internal bool Matches(SettingsHotkey key)
	{
		if (key.Ctrl == Ctrl && key.Alt == Alt)
		{
			return key.Shift == Shift;
		}
		return false;
	}
}
