namespace Snowforge.VanillaMachineAnimations;

internal static class MachineNativeSprite
{
	internal static bool TryGetState(GameItem item, out bool active)
	{
		string text = item.identifier switch
		{
			"printer" => "printer_on", 
			"desequencer" => "desequencer_r", 
			"blender" => "blender_b", 
			"heating_plate" => "heating_plate_b", 
			"evaporator" => "evaporator_b", 
			"chem_finisher" => "chem_finisher_b", 
			"moisture_farm" => "moisture_farm_w", 
			"water_purifier" => "purifier_w", 
			"hydroponic" => "hydroponic", 
			"plant_dna_manipulator" => "dna_manipulator_working", 
			"ras" => "ras_full", 
			"security_alarm" => "alarm_system_r", 
			"powerblock" => "powerblock_on", 
			_ => null, 
		};
		active = text != null && item.spritePath == text;
		return text != null;
	}
}
