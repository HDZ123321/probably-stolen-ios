namespace SmartInventoryArrange;

internal sealed class SettingsHotkeys
{
	internal SettingsBinding Capture;

	internal bool IsOpen;

	internal SettingsHotkey Open { get; private set; } = SettingsHotkey.DefaultOpen;

	internal SettingsHotkey Arrange { get; private set; } = SettingsHotkey.None;

	internal SettingsHotkey Undo { get; private set; } = SettingsHotkey.None;

	internal bool TrySet(SettingsBinding target, SettingsHotkey key, out string error)
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		error = "";
		if ((uint)(target - 1) > 2u)
		{
			error = "请选择快捷键。";
			return false;
		}
		if (target == SettingsBinding.Open && !key.Bound)
		{
			error = "设置窗口必须保留一个快捷键。";
			return false;
		}
		if (key.Bound && !SettingsHotkey.Valid(key.Key))
		{
			error = "请选择键盘按键，Esc 用于取消。";
			return false;
		}
		if (key.Bound && ((target != SettingsBinding.Open && key == Open) || (target != SettingsBinding.Arrange && key == Arrange) || (target != SettingsBinding.Undo && key == Undo)))
		{
			error = "快捷键重复，请选择其他按键或组合。";
			return false;
		}
		switch (target)
		{
		case SettingsBinding.Open:
			Open = key;
			break;
		case SettingsBinding.Arrange:
			Arrange = key;
			break;
		default:
			Undo = key;
			break;
		}
		Capture = SettingsBinding.None;
		return true;
	}

	internal void Reset()
	{
		Open = SettingsHotkey.DefaultOpen;
		Arrange = SettingsHotkey.None;
		Undo = SettingsHotkey.None;
		Capture = SettingsBinding.None;
	}
}
