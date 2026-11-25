using System;
using System.Collections.Generic;

namespace Snowforge.VanillaMachineAnimations;

internal static class MachineActivity
{
	internal static bool CageDurabilityAllowsAnimation(int? durability, bool ignoreDurability)
	{
		if (!ignoreDurability && durability.HasValue)
		{
			return durability.Value > 0;
		}
		return true;
	}

	internal static bool IsCycleMachine(string id)
	{
		switch (id)
		{
		case "blender":
		case "furnace":
		case "chem_finisher":
		case "moisture_farm":
		case "bottle_printer":
		case "water_purifier":
		case "evaporator":
		case "fridge":
			return true;
		default:
			return false;
		}
	}

	internal static bool HasPower(GameItem item, string id)
	{
		switch (id)
		{
		case "chem_finisher":
		case "heating_plate":
		case "blender":
		case "animal_cage":
			return true;
		case "powerblock":
		case "recharger":
			return PlayerStore.Instance?.isPowerOn ?? false;
		case "makeshift_reactor":
			return ReactorHelper.ProvidesPower(item);
		default:
		{
			GameSlotInventory batterySlot = MachineHelper.GetBatterySlot(item);
			GameItem val = ((batterySlot != null) ? batterySlot.childItem : null);
			int num = ((id == "bottle_printer") ? 4 : Math.Max(1, MachineryHelper.GetMachinePowerUsage(item)));
			if (val != null)
			{
				return PowerHelper.CanDrawPowerSource(val, num);
			}
			return false;
		}
		}
	}

	internal static bool IsRunning(GameItem item, string id, GameSlotInventory heatingSlot, long heatingUntil, long now)
	{
		if (item.IsTag("BROKEN_MACHINE_TAG"))
		{
			return false;
		}
		bool flag;
		bool flag2;
		switch (id)
		{
		case "printer":
			if (item.spritePath == "printer_on" && IsWorking(item))
			{
				return MachineHelper.CanPower(item);
			}
			return false;
		case "desequencer":
		{
			TagState tagReadonly2 = item.GetTagReadonly("DESEQUENCER_STATE_TAG");
			if (((tagReadonly2 != null) ? tagReadonly2.GetString() : null) == "STATE_DESEQUENCING" && MachineHelper.CanPower(item))
			{
				GraphNodeStorage bodyStorage = MachineHelper.GetBodyStorage(item, 4);
				GameSlotInventory val3 = (GameSlotInventory)(object)((bodyStorage is GameSlotInventory) ? bodyStorage : null);
				if (val3 != null)
				{
					return val3.childItem == null;
				}
			}
			return false;
		}
		case "hydroponic":
		{
			GameSlotInventory waterSlot = MachineHydroponic.GetWaterSlot(item);
			GameItem val2 = ((waterSlot != null) ? waterSlot.childItem : null);
			if (IsWorking(item) && MachineHelper.CanPower(item))
			{
				GameSlotInventory inputSlot = MachineHydroponic.GetInputSlot(item);
				if (((inputSlot != null) ? inputSlot.childItem : null) != null && val2 != null)
				{
					return WaterHelper.GetCurrentCapacityML(val2) >= HydroponicHelper.GetWaterUsePerCycle(item);
				}
			}
			return false;
		}
		case "plant_dna_manipulator":
			if (IsWorking(item))
			{
				return MachineHelper.CanPower(item);
			}
			return false;
		case "heating_plate":
			flag = now < heatingUntil;
			if (flag)
			{
				TagState tagReadonly = item.GetTagReadonly("HEATING_PLATE_STATE");
				int? num = ((tagReadonly != null) ? new int?(tagReadonly.GetInt()) : ((int?)null));
				if (num.HasValue)
				{
					int valueOrDefault = num.GetValueOrDefault();
					if ((uint)(valueOrDefault - 1) <= 1u)
					{
						flag2 = true;
						goto IL_0252;
					}
				}
				flag2 = false;
				goto IL_0252;
			}
			goto IL_0256;
		case "animal_cage":
		{
			GameGridInventory cageInventory = AnimalCage.GetCageInventory(item);
			if (cageInventory == null)
			{
				return false;
			}
			return ((GameInventory)cageInventory).childItems?.Exists(IsLivingAnimal) == true;
		}
		case "ras":
			if (MachineRAS.HasWater(item) && MachineHelper.CanPower(item))
			{
				GameGridInventory tankGrid = MachineRAS.GetTankGrid(item);
				if (tankGrid == null)
				{
					return false;
				}
				return ((GameInventory)tankGrid).childItems?.Exists(IsLivingFish) == true;
			}
			return false;
		case "makeshift_reactor":
			if (item.parentInventory != null && GeneralHelper.IsItemOwned(item))
			{
				return ReactorHelper.ProvidesPower(item);
			}
			return false;
		case "mirage_projector":
			if (item.IsTag("IS_PROJECTOR_ACTIVE"))
			{
				return MachineHelper.CanPower(item);
			}
			return false;
		default:
			{
				return false;
			}
			IL_0252:
			flag = flag2;
			goto IL_0256;
			IL_0256:
			if (flag)
			{
				GameItem val = ((heatingSlot != null) ? heatingSlot.childItem : null);
				if (val != null)
				{
					return !WaterHelper.IsEmpty(val);
				}
			}
			return false;
		}
	}

	private static bool IsWorking(GameItem item)
	{
		return MachineProgressHelper.GetMachineState(item) == "STATE_WORKING";
	}

	private static bool IsLivingAnimal(GameItem item)
	{
		if (item != null && item.IsTag("ANIMAL_ITEM_TAG"))
		{
			return !item.IsTag("ANIMAL_IS_DEAD_TAG");
		}
		return false;
	}

	private static bool IsLivingFish(GameItem item)
	{
		if (item != null && AquacultureHelper.IsLiveStock(item))
		{
			if (!AquacultureHelper.IsFish(item))
			{
				return AquacultureHelper.IsGroup(item);
			}
			return true;
		}
		return false;
	}

	internal static long CountUnits(List<GameItem> items)
	{
		long num = 0L;
		if (items != null)
		{
			foreach (GameItem item in items)
			{
				if (item != null)
				{
					num += item.unitCount;
				}
			}
		}
		return num;
	}
}
