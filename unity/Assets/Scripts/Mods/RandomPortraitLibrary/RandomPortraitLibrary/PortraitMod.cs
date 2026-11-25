using System;

namespace RandomPortraitLibrary;

public sealed class PortraitMod : IMod
{
	internal const string ModId = "ps_random_portrait_library_03";

	internal const string AugExpansionKey = "expandedDisguisedAugPortraits";

	private ModManifest manifest;

	private ConfigEntry<bool> augExpansion;

	public void Init(ModManifest manifest)
	{
		this.manifest = manifest;
		augExpansion = ModConfig.For(manifest.ID).Define("expandedDisguisedAugPortraits", false, "改造体", (Func<string>)(() => PortraitText.AugmentedLabel(LocHelper.GetCurrentLocaleCode())), (Func<string>)null, false);
	}

	public void OnEnable()
	{
		PortraitPools.Enable(manifest, augExpansion);
	}

	public void OnDisable()
	{
		PortraitPools.Disable(manifest);
	}
}
