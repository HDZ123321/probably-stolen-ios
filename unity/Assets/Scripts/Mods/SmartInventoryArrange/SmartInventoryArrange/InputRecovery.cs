using System;
using System.Collections.Generic;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class InputRecovery
{
	private const double LogCooldown = 60.0;

	private const double HintDuration = 4.0;

	private static readonly (KeyCode Key, InputModifier Flag)[] Keys = new(KeyCode, InputModifier)[8]
	{
		((KeyCode)306, InputModifier.LeftCtrl),
		((KeyCode)305, InputModifier.RightCtrl),
		((KeyCode)308, InputModifier.LeftAlt),
		((KeyCode)307, InputModifier.RightAlt),
		((KeyCode)304, InputModifier.LeftShift),
		((KeyCode)303, InputModifier.RightShift),
		((KeyCode)311, InputModifier.LeftWin),
		((KeyCode)312, InputModifier.RightWin)
	};

	private static InputModifiers _sample;

	private static int _sampleFrame = -1;

	private static bool _needBaseline = true;

	private static readonly Dictionary<string, double> LastLog = new Dictionary<string, double>(StringComparer.Ordinal);

	private static readonly HashSet<string> Faults = new HashSet<string>(StringComparer.Ordinal);

	private static (string Cn, string En, string Ru) _hint;

	private static double _hintUntil;

	internal static InputModifiers RawForDiagnostics()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		InputModifier inputModifier = InputModifier.None;
		(KeyCode, InputModifier)[] keys = Keys;
		for (int i = 0; i < keys.Length; i++)
		{
			var (val, inputModifier2) = keys[i];
			if (MInput.GetKey(val))
			{
				inputModifier |= inputModifier2;
			}
		}
		return new InputModifiers(inputModifier, inputModifier);
	}

	internal static void FocusChanged()
	{
		_sampleFrame = -1;
		_needBaseline = true;
		_sample = default(InputModifiers);
		_hintUntil = 0.0;
	}

	internal static InputModifiers Read()
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		if (!Application.isFocused)
		{
			FocusChanged();
			return default(InputModifiers);
		}
		if (_sampleFrame == Time.frameCount)
		{
			return _sample;
		}
		InputModifier inputModifier = InputModifier.None;
		InputModifier inputModifier2 = InputModifier.None;
		(KeyCode, InputModifier)[] keys = Keys;
		for (int i = 0; i < keys.Length; i++)
		{
			var (val, inputModifier3) = keys[i];
			if (MInput.GetKey(val))
			{
				inputModifier |= inputModifier3;
			}
			if (MInput.GetKeyDown(val))
			{
				inputModifier2 |= inputModifier3;
			}
		}
		InputModifier inputModifier4 = ((!_needBaseline) ? _sample.Active : InputModifier.None) | inputModifier2;
		_sample = new InputModifiers(inputModifier, inputModifier & ~inputModifier4);
		_sampleFrame = Time.frameCount;
		_needBaseline = false;
		return _sample;
	}

	internal static void Ignored(string command, SettingsHotkey key, string reason, InputModifiers state, bool show = true)
	{
		double now = SmartInsertFeedback.Now;
		if (LastLog.TryGetValue(reason, out var value) && now - value < 60.0)
		{
			return;
		}
		LastLog[reason] = now;
		try
		{
			MonoLog.Warning($"SIA_INPUT_STATE action={command} shortcut={key} reason={reason} focused={Application.isFocused} raw={state.Raw} accepted={state.Active} unconfirmed={state.Unconfirmed}");
		}
		catch (Exception)
		{
		}
		if (show)
		{
			(string, string, string) hint;
			switch (reason)
			{
			case "modifiers-mismatch":
			{
				InputModifier inputModifier = (InputModifier)((key.Ctrl ? 3 : 0) | (key.Alt ? 12 : 0) | (key.Shift ? 48 : 0));
				InputModifier num = state.Raw & ~inputModifier & (InputModifier.Ctrl | InputModifier.Alt | InputModifier.Shift);
				InputModifier inputModifier2 = state.Unconfirmed & inputModifier;
				string text = ModifierNames(num | inputModifier2);
				_hint = ((text.Length > 0) ? (Cn: "请重新按一下 " + text + "，再试快捷键。", En: "Tap " + text + ", then try the shortcut again.", Ru: "Нажмите " + text + " ещё раз и повторите сочетание.") : (Cn: $"此快捷键设为 {key}。", En: $"This shortcut is set to {key}.", Ru: $"Для этого действия назначено {key}."));
				break;
			}
			case "typing":
				hint = ("请先退出文字输入，再试快捷键。", "Finish typing, then try the shortcut again.", "Завершите ввод текста и повторите сочетание.");
				goto IL_024a;
			case "settings-window":
				hint = ("请先关闭设置，再试快捷键。", "Close settings, then try the shortcut again.", "Закройте настройки и повторите сочетание.");
				goto IL_024a;
			case "rebinding":
				hint = ("正在修改快捷键；Esc 取消。", "Changing a shortcut; press Esc to cancel.", "Назначение клавиши: Esc отменяет.");
				goto IL_024a;
			case "waiting-release":
				hint = ("请松开快捷键，然后再按一次。", "Release the shortcut, then press it again.", "Отпустите клавишу и нажмите её снова.");
				goto IL_024a;
			case "no-undo":
				hint = ("没有可撤销的整理。", "There is no arrangement to undo.", "Нет сортировки, которую можно отменить.");
				goto IL_024a;
			default:
				{
					hint = ("已有整理任务正在执行。", "An arrangement is already running.", "Сортировка уже выполняется.");
					goto IL_024a;
				}
				IL_024a:
				_hint = hint;
				break;
			}
			_hintUntil = now + 4.0;
		}
	}

	private static string ModifierNames(InputModifier value)
	{
		List<string> list = new List<string>(3);
		if ((value & InputModifier.Ctrl) != InputModifier.None)
		{
			list.Add("Ctrl");
		}
		if ((value & InputModifier.Alt) != InputModifier.None)
		{
			list.Add("Alt");
		}
		if ((value & InputModifier.Shift) != InputModifier.None)
		{
			list.Add("Shift");
		}
		return string.Join(" / ", list);
	}

	internal static void ClearHint()
	{
		_hintUntil = 0.0;
	}

	internal static string Hint(double now)
	{
		if (!(now >= _hintUntil))
		{
			return FixedRules.L(_hint.Cn, _hint.En, _hint.Ru);
		}
		return "";
	}

	internal static void PatchFault(string source, Exception error)
	{
		try
		{
			if (Faults.Add(source))
			{
				MonoLog.Warning("SIA_INPUT_PATCH_ERROR source=" + source + " exception=" + error.GetType().Name + " message=" + error.Message.Replace('\r', ' ').Replace('\n', ' '));
			}
		}
		catch (Exception)
		{
		}
	}
}
