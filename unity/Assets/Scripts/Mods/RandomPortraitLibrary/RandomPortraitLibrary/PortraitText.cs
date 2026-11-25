using System;

namespace RandomPortraitLibrary;

internal static class PortraitText
{
	internal const string ChineseTitle = "路人立绘扩展";

	internal const string EnglishTitle = "Generic NPC Portrait Expansion";

	internal const string ChineseSection = "改造体";

	internal static string ModTitle(ModManifest manifest)
	{
		if (manifest.ID != "ps_random_portrait_library_03")
		{
			return manifest.Name;
		}
		if (!UsesChinese(LocHelper.GetCurrentLocaleCode()))
		{
			return "Generic NPC Portrait Expansion";
		}
		return "路人立绘扩展";
	}

	internal static string AugmentedSection(string locale)
	{
		if (!UsesChinese(locale))
		{
			return "Augmented";
		}
		return "改造体";
	}

	internal static string AugmentedLabel(string locale)
	{
		if (!UsesChinese(locale))
		{
			return "Expand Augmented portraits (raises difficulty)";
		}
		return "是否为改造体开启扩展立绘（扩展立绘会增加难度）";
	}

	private static bool UsesChinese(string locale)
	{
		if (!string.IsNullOrEmpty(locale))
		{
			if (!string.Equals(locale, "zh", StringComparison.OrdinalIgnoreCase) && !locale.StartsWith("zh-", StringComparison.OrdinalIgnoreCase))
			{
				return locale.StartsWith("zh_", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}
		return false;
	}
}
