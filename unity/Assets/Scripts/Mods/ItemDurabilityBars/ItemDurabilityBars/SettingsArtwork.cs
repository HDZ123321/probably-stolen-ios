using UnityEngine;

namespace ItemDurabilityBars;

internal static class SettingsArtwork
{
	internal static bool TryGet(string id, out string atlas, out string sprite)
	{
		(string, string) tuple;
		switch (id)
		{
		case "water_filter":
		case "water_filter_adv":
		case "portable_water_purifier":
		case "water_tablet_container":
		case "water_test_container":
			tuple = ("Items/items_amenities", id);
			break;
		case "hydroreed_filter":
		case "nutrient_tablet_container":
		case "nutrifruit_seed_packet":
			tuple = ("Items/items_hydroponic_plant", id);
			break;
		case "kotton_fabric":
			tuple = ("Items/items_armor", id);
			break;
		case "animal_cage":
			tuple = ("Items/items_husbandry", id);
			break;
		case "neuroactive_perfume":
			tuple = ("Items/items_amenities", "perfume1");
			break;
		case "pheromone_perfume":
			tuple = ("Items/items_amenities", "perfume2");
			break;
		case "self_refilling_neuroactive_perfume":
			tuple = ("Items/items_misc", "eleanor_perfume");
			break;
		case "module_extractor":
			tuple = ("Items/items_module", id);
			break;
		case "serum_red":
			tuple = ("Items/items_medical", "red_serum");
			break;
		case "serum_green":
			tuple = ("Items/items_medical", "green_serum");
			break;
		case "makeshift_reactor":
			tuple = ("Items/items_ship", id);
			break;
		case "gutterflow_pellet":
			tuple = ("Items/items_aquaculture", "fish_food");
			break;
		case "industrial_fish_feed":
			tuple = ("Items/items_aquaculture", "fish_food2");
			break;
		case "water_tank":
			tuple = ("Items/items_tool2", id);
			break;
		case "turbo_booster_adv":
			tuple = ("Items/items_tool", id);
			break;
		case "water_pitcher":
			tuple = ("Items/water_container4", "pitcher");
			break;
		default:
			tuple = ("", "");
			break;
		}
		(atlas, sprite) = tuple;
		return atlas.Length > 0;
	}

	internal static Sprite? Load(string id)
	{
		if (!TryGet(id, out string atlas, out string sprite))
		{
			return null;
		}
		return RenderHandler.TryLoadFromAtlas(atlas, sprite);
	}

	internal static Sprite? RemainingThird(Sprite source, int brightness, SpriteWearCache cache)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		Rect rect = source.rect;
		float width = rect.width;
		rect = source.rect;
		return cache.Get(source, 1, 3, (width > rect.height) ? WearDirection.LeftToRight : WearDirection.TopToBottom, brightness);
	}
}
