using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace SmartInventoryArrange;

internal readonly record struct SettingsHotkey(KeyCode Key, bool Ctrl = false, bool Alt = false, bool Shift = false)
{
	internal static SettingsHotkey DefaultOpen => new SettingsHotkey((KeyCode)287);

	internal static SettingsHotkey None => new SettingsHotkey((KeyCode)0);

	internal bool Bound => (int)Key > 0;

	internal static bool Modifier(KeyCode k)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Invalid comparison between Unknown and I4
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Invalid comparison between Unknown and I4
		if ((int)k - 303 <= 7 || (int)k == 313)
		{
			return true;
		}
		return false;
	}

	internal static bool Valid(KeyCode k)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Invalid comparison between Unknown and I4
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Invalid comparison between Unknown and I4
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Invalid comparison between Unknown and I4
		bool flag = Enum.IsDefined(typeof(KeyCode), k) && (int)k != 0 && (int)k != 27 && !Modifier(k);
		if (flag)
		{
			bool flag2 = (int)k < 323;
			if (!flag2)
			{
				bool flag3 = (int)k - 326 <= 1;
				flag2 = flag3;
			}
			flag = flag2;
		}
		return flag;
	}

	public override string ToString()
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		if (Bound)
		{
			return (Ctrl ? "Ctrl+" : "") + (Alt ? "Alt+" : "") + (Shift ? "Shift+" : "") + ((object)Key/*cast due to constrained. prefix*/).ToString();
		}
		return "None";
	}

	internal static bool TryParse(string? text, out SettingsHotkey result)
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		result = None;
		if (string.IsNullOrWhiteSpace(text) || text.Trim().Equals("None", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		bool flag = false;
		bool flag2 = false;
		bool flag3 = false;
		KeyCode result2 = (KeyCode)0;
		string[] array = text.Split('+');
		for (int i = 0; i < array.Length; i++)
		{
			string text2 = array[i].Trim();
			if (text2.Equals("Ctrl", StringComparison.OrdinalIgnoreCase))
			{
				if (flag)
				{
					return false;
				}
				flag = true;
			}
			else if (text2.Equals("Alt", StringComparison.OrdinalIgnoreCase))
			{
				if (flag2)
				{
					return false;
				}
				flag2 = true;
			}
			else if (text2.Equals("Shift", StringComparison.OrdinalIgnoreCase))
			{
				if (flag3)
				{
					return false;
				}
				flag3 = true;
			}
			else if ((int)result2 != 0 || !Enum.TryParse<KeyCode>(text2, true, out result2) || !Valid(result2))
			{
				return false;
			}
		}
		if ((int)result2 == 0)
		{
			return false;
		}
		result = new SettingsHotkey(result2, flag, flag2, flag3);
		return true;
	}

	[CompilerGenerated]
	public void Deconstruct(out KeyCode Key, out bool Ctrl, out bool Alt, out bool Shift)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Expected I4, but got Unknown
		Key = (KeyCode)(int)this.Key;
		Ctrl = this.Ctrl;
		Alt = this.Alt;
		Shift = this.Shift;
	}
}
