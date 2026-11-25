using System;
using System.Collections.Generic;

namespace ItemDurabilityBars;

internal readonly struct DurabilityData
{
	internal int Current { get; }

	internal int Maximum { get; }

	internal float Fraction => (float)Current / (float)Maximum;

	private DurabilityData(int current, int maximum)
	{
		Maximum = maximum;
		Current = Math.Max(0, Math.Min(current, maximum));
	}

	internal static bool IsSupported(GameItem item)
	{
		if (!DisplaySettings.IsEnabled(item.identifier))
		{
			return false;
		}
		TagSystem modifiedState = item.modifiedState;
		Dictionary<string, TagState> dictionary = ((modifiedState != null) ? modifiedState.dict : null);
		if (dictionary != null)
		{
			if (!Enabled(dictionary, "DURABILITY_TAG") && !Enabled(dictionary, "CAGE_TAG") && !Enabled(dictionary, "USE_COUNT_ITEM_TAG") && !Enabled(dictionary, "MAKESHIFT_REACTOR_TAG") && !Enabled(dictionary, "GUTTERFLOW_PELLET_TAG") && !Enabled(dictionary, "INDUSTRIAL_FISH_FEED_TAG") && !Enabled(dictionary, "WATER_TANK_TAG") && !Enabled(dictionary, "TURBO_BOOST_ADV"))
			{
				return IsPackage(item);
			}
			return true;
		}
		return false;
	}

	internal static bool IsPackage(GameItem item)
	{
		return PackageKind(item.identifier).Maximum > 0;
	}

	internal static bool TryRead(GameItem item, out DurabilityData data)
	{
		data = default(DurabilityData);
		if (!DisplaySettings.IsEnabled(item.identifier))
		{
			return false;
		}
		TagSystem modifiedState = item.modifiedState;
		Dictionary<string, TagState> dictionary = ((modifiedState != null) ? modifiedState.dict : null);
		if (dictionary == null)
		{
			return false;
		}
		if (Enabled(dictionary, "DURABILITY_TAG"))
		{
			return TryReadDurability(item, out data);
		}
		if (!TryReadMeter(dictionary, "CAGE_TAG", "CAGE_HEALTH_TAG", "CAGE_MAX_HEALTH_TAG", out data) && !TryReadMeter(dictionary, "USE_COUNT_ITEM_TAG", "CURRENT_USE_COUNT_INT", "MAX_USE_COUNT_INT", out data) && !TryReadMeter(dictionary, "MAKESHIFT_REACTOR_TAG", "REACTOR_INTEGRITY_INT", "REACTOR_MAX_INTEGRITY_INT", out data) && !TryReadFeed(dictionary, out data) && !TryReadPackage(item, out data) && !TryReadWaterTank(dictionary, out data))
		{
			return TryReadTurboCharge(dictionary, out data);
		}
		return true;
	}

	internal static bool TryReadDurability(GameItem item, out DurabilityData data)
	{
		data = default(DurabilityData);
		TagSystem modifiedState = item.modifiedState;
		Dictionary<string, TagState> dictionary = ((modifiedState != null) ? modifiedState.dict : null);
		if (dictionary == null || !Enabled(dictionary, "DURABILITY_TAG") || !Read(dictionary, "DURABILITY_TAG", out var value) || !Read(dictionary, "MAX_DURABILITY_TAG", out var value2) || value2 <= 0)
		{
			return false;
		}
		ItemFeature val = ((item.itemFeatures == null) ? null : item.FindItemFeatureByID("DURABILITY_TAG"));
		if (val != null)
		{
			bool flag = val.IsExposed() || val.IsFeatureDiscovered();
			if (val.isDisabled || (!flag && (!val.IsInitiallyShown() || val.GetPublicHidden())))
			{
				return false;
			}
			if (!flag && !val.IsFeatureMatch() && !Read(dictionary, "DURABILITY_FAKE_TAG", out value))
			{
				return false;
			}
		}
		data = new DurabilityData(value, value2);
		return true;
	}

	private static bool TryReadMeter(Dictionary<string, TagState> tags, string kind, string currentTag, string maximumTag, out DurabilityData data)
	{
		data = default(DurabilityData);
		if (!Enabled(tags, kind) || !Read(tags, currentTag, out var value) || !Read(tags, maximumTag, out var value2) || value2 <= 0)
		{
			return false;
		}
		data = new DurabilityData(value, value2);
		return true;
	}

	private static bool TryReadFeed(Dictionary<string, TagState> tags, out DurabilityData data)
	{
		data = default(DurabilityData);
		int num = (Enabled(tags, "GUTTERFLOW_PELLET_TAG") ? 4000 : (Enabled(tags, "INDUSTRIAL_FISH_FEED_TAG") ? 5000 : 0));
		if (num == 0 || !Read(tags, "CALORIE_VALUE_TAG", out var value))
		{
			return false;
		}
		data = new DurabilityData(value, num);
		return true;
	}

	private static bool TryReadPackage(GameItem item, out DurabilityData data)
	{
		data = default(DurabilityData);
		var (text, num) = PackageKind(item.identifier);
		if (text != null)
		{
			PixelWindow contentWindow = item.contentWindow;
			PixelElement obj = ((contentWindow != null) ? contentWindow.childElement : null);
			GameGridInventory val = (GameGridInventory)(object)((obj is GameGridInventory) ? obj : null);
			if (val != null)
			{
				int num2 = 0;
				foreach (GameItem item2 in val.items)
				{
					TagSystem modifiedState = item2.modifiedState;
					Dictionary<string, TagState> dictionary = ((modifiedState != null) ? modifiedState.dict : null);
					if (dictionary != null && Enabled(dictionary, text) && item2.unitCount > 0 && (!(text == "WATER_TESTING_STRIP_TAG") || !Enabled(dictionary, "IS_SPENT")) && (!(text == "SEED") || !Enabled(dictionary, "CONTAINER_TAG")))
					{
						num2 += Math.Min(item2.unitCount, num - num2);
						if (num2 == num)
						{
							break;
						}
					}
				}
				data = new DurabilityData(num2, num);
				return true;
			}
		}
		return false;
	}

	private static (string? Tag, int Maximum) PackageKind(string identifier)
	{
		return identifier switch
		{
			"water_tablet_container" => (Tag: "WATER_PURIFICATION_TABLET", Maximum: 9), 
			"nutrient_tablet_container" => (Tag: "NUTRIENT_TABLET", Maximum: 9), 
			"water_test_container" => (Tag: "WATER_TESTING_STRIP_TAG", Maximum: 10), 
			"nutrifruit_seed_packet" => (Tag: "SEED", Maximum: 9), 
			_ => (Tag: null, Maximum: 0), 
		};
	}

	private static bool TryReadWaterTank(Dictionary<string, TagState> tags, out DurabilityData data)
	{
		data = default(DurabilityData);
		if (!Enabled(tags, "WATER_TANK_TAG") || !Enabled(tags, "LIQUID_CONTAINER_TAG") || !Read(tags, "LIQUID_CONTAINER_CAPACITY", out var value) || value <= 0)
		{
			return false;
		}
		long num = 0L;
		foreach (KeyValuePair<string, TagState> tag in tags)
		{
			if (tag.Key.StartsWith("CURRENT_PART_", StringComparison.Ordinal) && tag.Value != null)
			{
				num += tag.Value.GetInt();
			}
		}
		data = new DurabilityData((int)Math.Max(0L, Math.Min(num, value)), value);
		return true;
	}

	private static bool TryReadTurboCharge(Dictionary<string, TagState> tags, out DurabilityData data)
	{
		data = default(DurabilityData);
		if (!Enabled(tags, "TURBO_BOOST_ADV"))
		{
			return false;
		}
		Read(tags, "CURRENT_CHARGE_TAG", out var value);
		data = new DurabilityData(value, 15);
		return true;
	}

	private static bool Read(Dictionary<string, TagState> tags, string key, out int value)
	{
		value = 0;
		if (!tags.TryGetValue(key, out TagState value2) || value2 == null)
		{
			return false;
		}
		value = value2.GetInt();
		return true;
	}

	private static bool Enabled(Dictionary<string, TagState> tags, string key)
	{
		if (tags.TryGetValue(key, out TagState value) && value != null)
		{
			return value.IsEnabled();
		}
		return false;
	}
}
