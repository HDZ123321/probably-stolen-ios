using System;
using System.Collections.Generic;

namespace Snowforge.VanillaMachineAnimations;

internal static class MachineCatalog
{
	internal static readonly Dictionary<string, MachineDefinition> Machines = new Dictionary<string, MachineDefinition>(StringComparer.Ordinal)
	{
		["furnace"] = new MachineDefinition("furnace", "furnace", "tool2", "furnace", "furnace_on"),
		["printer"] = new MachineDefinition("printer", "printer", "tool2", "printer_off", "printer_on"),
		["desequencer"] = new MachineDefinition("desequencer", "desequencer", "tool", "desequencer", "desequencer_r"),
		["blender"] = new MachineDefinition("blender", "blender", "tool2", "blender", "blender_b"),
		["heating_plate"] = new MachineDefinition("heating_plate", "heating_plate", "tool2", "heating_plate", "heating_plate_b"),
		["evaporator"] = new MachineDefinition("evaporator", "evaporator", "tool2", "evaporator", "evaporator_b"),
		["chem_finisher"] = new MachineDefinition("chem_finisher", "chem_finisher", "tool2", "chem_finisher", "chem_finisher_b"),
		["moisture_farm"] = new MachineDefinition("moisture_farm", "moisture_farm", "tool", "moisture_farm", "moisture_farm_w"),
		["water_purifier"] = new MachineDefinition("water_purifier", "purifier", "tool2", "purifier", "purifier_w"),
		["bottle_printer"] = new MachineDefinition("bottle_printer", "bottle_printer", "tool", "bottle_printer"),
		["wine_rack"] = new MachineDefinition("wine_rack", "wine_rack", "winemaking", "wine_rack"),
		["fridge"] = new MachineDefinition("fridge", "fridge", "ship", "fridge"),
		["hydroponic"] = new MachineDefinition("hydroponic", "hydroponic_idle", "hydroponic_plant", "hydroponic", "hydroponic_off"),
		["plant_dna_manipulator"] = new MachineDefinition("plant_dna_manipulator", "dna_manipulator", "hydroponic_plant", "dna_manipulator", "dna_manipulator_working"),
		["animal_cage"] = new MachineDefinition("animal_cage", "animal_cage", "husbandry", "animal_cage"),
		["ras"] = new MachineDefinition("ras", "ras_full", "aquaculture", "ras_empty", "ras", "ras_full"),
		["security_alarm"] = new MachineDefinition("security_alarm", "alarm_system", "tool", "alarm_system", "alarm_system_r"),
		["powerblock"] = new MachineDefinition("powerblock", "powerblock", "tool", "powerblock", "powerblock_on"),
		["makeshift_reactor"] = new MachineDefinition("makeshift_reactor", "makeshift_reactor", "ship", "makeshift_reactor"),
		["recharger"] = new MachineDefinition("recharger", "tool", new string[1] { "recharger_base" }, "vanilla__recharger_animation"),
		["mirage_projector"] = new MachineDefinition("mirage_projector", "tool2", new string[1] { "projector" }, "vanilla__mirage_projector_animation")
	};

	internal static bool TryGet(GameItem item, out MachineDefinition machine)
	{
		machine = null;
		if (item != null && item.identifier != null && !item.useSpriteFromMod && Machines.TryGetValue(item.identifier, out machine) && string.Equals(machine.Atlas, item.spriteAtlasPath, StringComparison.Ordinal))
		{
			return Array.IndexOf(machine.Sprites, item.spritePath) >= 0;
		}
		return false;
	}
}
