using System;
using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch(typeof(ModConfigWindow), "Open", new Type[] { typeof(LoadedMod) })]
internal static class AugmentedOptionSectionPatch
{
	private static readonly Action<ConfigEntry, string> SetSection = (Action<ConfigEntry, string>)Delegate.CreateDelegate(typeof(Action<ConfigEntry, string>), AccessTools.PropertySetter(typeof(ConfigEntry), "Section"));

	private static void Prefix(LoadedMod __0)
	{
		if (__0 != null && __0.Manifest != null && !(__0.Manifest.ID != "ps_random_portrait_library_03"))
		{
			ConfigEntry val = ModConfig.For("ps_random_portrait_library_03").Get("expandedDisguisedAugPortraits");
			if (val != null)
			{
				SetSection(val, PortraitText.AugmentedSection(LocHelper.GetCurrentLocaleCode()));
			}
		}
	}
}
