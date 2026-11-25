using System;
using System.Collections.Generic;
using UnityEngine.Localization;

namespace ItemDurabilityBars;

internal static class DisplaySettings
{
	internal const string PitcherStatusKey = "alert.spent_filter";

	internal const string BrightnessPrefix = "brightness.";

	internal const string Section = "Item display";

	private const string OtherSection = "Other settings";

	private static readonly Dictionary<string, ConfigEntry<bool>> Entries = new Dictionary<string, ConfigEntry<bool>>(StringComparer.Ordinal);

	private static readonly Dictionary<string, ConfigEntry<int>> BrightnessEntries = new Dictionary<string, ConfigEntry<int>>(StringComparer.Ordinal);

	private static ConfigEntry<bool>? filterAlert;

	internal static bool ShowPitcherFilterStatus => filterAlert?.Value ?? true;

	internal static void Initialize()
	{
		if (Entries.Count > 0)
		{
			return;
		}
		ModConfig config = ModHelper.GetConfig("item_durability_bars");
		Add("water_filter", () => LocHelper.GetLocalizedItem("item_water_filter_name", Array.Empty<object>()));
		Add("water_filter_adv", () => LocHelper.GetLocalizedItem("item_water_filter_adv_name", Array.Empty<object>()));
		Add("hydroreed_filter", () => LocHelper.GetLocalizedItem("item_hydroreed_filter_name", Array.Empty<object>()));
		Add("kotton_fabric", () => LocHelper.GetLocalizedItem("item_kotton_fabric_name", Array.Empty<object>()));
		Add("portable_water_purifier", () => LocHelper.GetLocalizedItem("item_portable_water_purifier_name", Array.Empty<object>()));
		Add("animal_cage", () => LocHelper.GetLocalizedMechanic("husbandry_cage_name", Array.Empty<object>()));
		Add("neuroactive_perfume", () => LocHelper.GetLocalizedItem("item_neuroactive_perfume_name", Array.Empty<object>()));
		Add("pheromone_perfume", () => LocHelper.GetLocalizedItem("item_pheromone_perfume_name", Array.Empty<object>()));
		Add("self_refilling_neuroactive_perfume", () => LocHelper.GetLocalizedItem("item_self_refilling_perfume_name", Array.Empty<object>()));
		Add("module_extractor", () => LocHelper.GetLocalizedItem("item_module_extractor_name", Array.Empty<object>()));
		Add("serum_red", () => LocHelper.GetLocalizedMechanic("liquid_livestock_steroid", Array.Empty<object>()));
		Add("serum_green", () => LocHelper.GetLocalizedMechanic("liquid_livestock_immunity", Array.Empty<object>()));
		Add("makeshift_reactor", () => LocHelper.GetLocalizedItem("item_makeshift_reactor_name", Array.Empty<object>()));
		Add("gutterflow_pellet", () => LocHelper.GetLocalizedItem("item_gutterflow_pellet_name", Array.Empty<object>()));
		Add("industrial_fish_feed", () => LocHelper.GetLocalizedItem("item_industrial_fish_feed_name", Array.Empty<object>()));
		Add("water_tablet_container", () => LocHelper.GetLocalizedItem("item_water_tablet_container_name", Array.Empty<object>()));
		Add("nutrient_tablet_container", () => LocHelper.GetLocalizedItem("item_nutrient_tablet_container_name", Array.Empty<object>()));
		Add("water_test_container", () => LocHelper.GetLocalizedItem("item_water_test_container_name", Array.Empty<object>()));
		Add("nutrifruit_seed_packet", () => LocHelper.GetLocalizedItem("item_nutrifruit_seed_packet_name", Array.Empty<object>()));
		Add("water_tank", () => LocHelper.GetLocalizedItem("item_water_tank_name", Array.Empty<object>()));
		Add("turbo_booster_adv", () => LocHelper.GetLocalizedItem("item_turbo_booster_adv_name", Array.Empty<object>()));
		filterAlert = config.Define("alert.spent_filter", true, "Other settings", (Func<string>)delegate
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			Locale currentLocale = ModHelper.GetCurrentLocale();
			object localeCode;
			if (currentLocale == null)
			{
				localeCode = null;
			}
			else
			{
				LocaleIdentifier identifier = currentLocale.Identifier;
				localeCode = identifier.Code;
			}
			return FilterAlertLabel((string?)localeCode);
		}, (Func<string>)delegate
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			Locale currentLocale = ModHelper.GetCurrentLocale();
			object localeCode;
			if (currentLocale == null)
			{
				localeCode = null;
			}
			else
			{
				LocaleIdentifier identifier = currentLocale.Identifier;
				localeCode = identifier.Code;
			}
			return FilterAlertLabel((string?)localeCode);
		}, false);
		void Add(string id, Func<string> label)
		{
			Entries.Add(id, config.Define("show." + id, true, "Item display", label, (Func<string>)null, false));
			BrightnessEntries.Add(id, config.Define("brightness." + id, 0, "Item display", (Func<string>)delegate
			{
				//IL_000c: Unknown result type (might be due to invalid IL or missing references)
				//IL_0011: Unknown result type (might be due to invalid IL or missing references)
				Locale currentLocale = ModHelper.GetCurrentLocale();
				object localeCode;
				if (currentLocale == null)
				{
					localeCode = null;
				}
				else
				{
					LocaleIdentifier identifier = currentLocale.Identifier;
					localeCode = identifier.Code;
				}
				return BrightnessLabel((string?)localeCode);
			}, (int?)(-100), (int?)100, (Func<string>)null, false));
		}
	}

	internal static bool IsEnabled(string? identifier)
	{
		if (identifier != null && Entries.TryGetValue(identifier, out ConfigEntry<bool> value))
		{
			return value.Value;
		}
		return true;
	}

	internal static int GetBrightness(string? identifier)
	{
		if (identifier == null || !BrightnessEntries.TryGetValue(identifier, out ConfigEntry<int> value))
		{
			return 0;
		}
		return Math.Max(-100, Math.Min(value.Value, 100));
	}

	internal static string BrightnessLabel(string? localeCode)
	{
		return Localize(localeCode, "灰化明暗", "Worn brightness");
	}

	internal static string BrightnessHint(string? localeCode)
	{
		return Localize(localeCode, "滑条调节灰化明暗：左暗右亮；右键滑条恢复该项默认。点击「应用」后生效。", "Sliders adjust worn brightness: left darker, right lighter. Right-click a slider to reset it. Apply to save.");
	}

	internal static string SectionLabel(string? localeCode)
	{
		return Localize(localeCode, "物品显示", "Item display");
	}

	internal static string OtherSectionLabel(string? localeCode)
	{
		return Localize(localeCode, "其他设置", "Other settings");
	}

	internal static string FilterAlertLabel(string? localeCode)
	{
		return Localize(localeCode, "水罐滤芯状态", "Water Pitcher filter status");
	}

	private static string Localize(string? localeCode, string chinese, string english)
	{
		if (localeCode == null || !localeCode.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
		{
			return english;
		}
		return chinese;
	}

	internal static void LocalizeSection(CustomUIWindow window)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		Locale currentLocale = ModHelper.GetCurrentLocale();
		object obj;
		if (currentLocale == null)
		{
			obj = null;
		}
		else
		{
			LocaleIdentifier identifier = currentLocale.Identifier;
			obj = identifier.Code;
		}
		string localeCode = (string)obj;
		CustomUIElement obj2 = window.Get("section_Item display");
		if (obj2 != null)
		{
			obj2.SetText(SectionLabel(localeCode));
		}
		CustomUIElement obj3 = window.Get("section_Other settings");
		if (obj3 != null)
		{
			obj3.SetText(OtherSectionLabel(localeCode));
		}
	}
}
