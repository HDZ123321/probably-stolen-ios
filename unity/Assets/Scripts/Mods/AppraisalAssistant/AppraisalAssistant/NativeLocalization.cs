using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;

namespace AppraisalAssistant;

internal static class NativeLocalization
{
	private static bool ready;

	private static Harmony harmony;

	internal static void ApplyFont(TMP_Text text, string locale)
	{
		FontLoader instance = FontLoader.Instance;
		if (!((Object)(object)text == (Object)null) && !((Object)(object)instance == (Object)null))
		{
			locale = Localization.Normalize(locale);
			TMP_FontAsset val = ((locale == "ja") ? instance.japaneseFont : ((locale == "zh") ? instance.simplifiedChineseFont : instance.notoSans));
			if ((Object)(object)val != (Object)null && (Object)(object)text.font != (Object)(object)val)
			{
				text.font = val;
			}
		}
	}

	internal static void Enable()
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Expected O, but got Unknown
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Expected O, but got Unknown
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Expected O, but got Unknown
		if (harmony == null)
		{
			harmony = new Harmony("kale.appraisal_assistant.locale-readiness");
			harmony.Patch((MethodBase)typeof(MainMenuUIController).GetMethod("HandleLocaleDropdown"), (HarmonyMethod)null, new HarmonyMethod(typeof(NativeLocalization).GetMethod("ObserveMenuReady", BindingFlags.Static | BindingFlags.NonPublic)), (HarmonyMethod)null, (HarmonyMethod)null);
			harmony.Patch((MethodBase)typeof(LocHelper).GetMethod("GetCurrentLocaleCode"), (HarmonyMethod)null, new HarmonyMethod(typeof(NativeLocalization).GetMethod("ObserveLocale", BindingFlags.Static | BindingFlags.NonPublic)), (HarmonyMethod)null, (HarmonyMethod)null);
		}
	}

	private static void ObserveMenuReady()
	{
		ready = true;
	}

	private static void ObserveLocale(string __result)
	{
		if (!string.IsNullOrEmpty(__result))
		{
			ready = true;
		}
	}

	internal static void ObserveLoadedSession()
	{
		ready = true;
	}

	internal static void Disable()
	{
		ready = false;
		if (harmony == null)
		{
			return;
		}
		try
		{
			harmony.UnpatchAll("kale.appraisal_assistant.locale-readiness");
		}
		finally
		{
			harmony = null;
		}
	}

	internal static bool TryReadLocale(out string code)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		code = null;
		if (!ready)
		{
			return false;
		}
		Locale currentLocale = ModHelper.GetCurrentLocale();
		if ((Object)(object)currentLocale == (Object)null)
		{
			return false;
		}
		LocaleIdentifier identifier = currentLocale.Identifier;
		code = identifier.Code;
		return true;
	}
}
