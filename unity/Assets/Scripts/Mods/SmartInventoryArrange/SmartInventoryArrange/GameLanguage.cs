using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace SmartInventoryArrange;

internal static class GameLanguage
{
	private static string? _code;

	private static int _nextFrame;

	internal static string? LocaleCode => _code;

	internal static bool Chinese
	{
		get
		{
			//IL_0037: Unknown result type (might be due to invalid IL or missing references)
			//IL_003c: Unknown result type (might be due to invalid IL or missing references)
			//IL_003d: Unknown result type (might be due to invalid IL or missing references)
			//IL_003f: Invalid comparison between Unknown and I4
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_0046: Invalid comparison between Unknown and I4
			string code = _code;
			if (code != null)
			{
				return code.Equals("zh", StringComparison.OrdinalIgnoreCase) || code.StartsWith("zh-", StringComparison.OrdinalIgnoreCase) || code.StartsWith("zh_", StringComparison.OrdinalIgnoreCase);
			}
			SystemLanguage systemLanguage = Application.systemLanguage;
			return (int)systemLanguage == 6 || (int)systemLanguage - 40 <= 1;
		}
	}

	internal static bool Russian
	{
		get
		{
			//IL_0009: Unknown result type (might be due to invalid IL or missing references)
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			string code = _code;
			if (code == null)
			{
				return ((object)Application.systemLanguage/*cast due to constrained. prefix*/).ToString() == "Russian";
			}
			if (!code.Equals("ru", StringComparison.OrdinalIgnoreCase) && !code.StartsWith("ru-", StringComparison.OrdinalIgnoreCase))
			{
				return code.StartsWith("ru_", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}
	}

	internal static string Text(string chinese, string english)
	{
		if (!Russian)
		{
			if (!Chinese)
			{
				return english;
			}
			return chinese;
		}
		return RussianText.Translate(english);
	}

	internal static void Reset()
	{
		_code = null;
		_nextFrame = 0;
	}

	internal static void Tick()
	{
		if (Time.frameCount >= _nextFrame)
		{
			_nextFrame = Time.frameCount + 30;
			Refresh();
		}
	}

	internal static void Refresh()
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Invalid comparison between Unknown and I4
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (!LocalizationSettings.HasSettings)
			{
				return;
			}
			AsyncOperationHandle<Locale> selectedLocaleAsync = LocalizationSettings.SelectedLocaleAsync;
			if (!selectedLocaleAsync.IsValid() || !selectedLocaleAsync.IsDone || (int)selectedLocaleAsync.Status != 1)
			{
				return;
			}
			Locale result = selectedLocaleAsync.Result;
			if (!((Object)(object)result == (Object)null))
			{
				LocaleIdentifier identifier = result.Identifier;
				string code = identifier.Code;
				if (!string.IsNullOrWhiteSpace(code))
				{
					_code = code;
				}
			}
		}
		catch
		{
		}
	}
}
