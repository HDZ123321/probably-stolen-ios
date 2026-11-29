using System;
using HarmonyLib;

namespace RandomPortraitLibrary;

[HarmonyPatch(typeof(ModConfigWindow), "Open", new Type[] { typeof(LoadedMod) })]
internal static class AugmentedOptionSectionPatch
{
	private static void Prefix(LoadedMod __0)
	{
		if (__0 != null && __0.Manifest != null && !(__0.Manifest.ID != "ps_random_portrait_library_03"))
		{
			ConfigEntry val = ModConfig.For("ps_random_portrait_library_03").Get("expandedDisguisedAugPortraits");
			if (val != null)
			{
				// Baked into Assembly-CSharp, so ConfigEntry's internal setter is reachable directly.
				// The desktop build bound it through Delegate.CreateDelegate, which IL2CPP cannot
				// guarantee for a property accessor.
				val.Section = PortraitText.AugmentedSection(LocHelper.GetCurrentLocaleCode());
			}
		}
	}
}
