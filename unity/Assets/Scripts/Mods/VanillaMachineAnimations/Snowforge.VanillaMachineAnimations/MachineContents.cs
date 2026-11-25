using System;
using System.Collections.Generic;

namespace Snowforge.VanillaMachineAnimations;

internal static class MachineContents
{
	internal static bool IsWineRackFull(GameItem machine)
	{
		GraphNodeStorage bodyStorage = MachineHelper.GetBodyStorage(machine, 2);
		GameGridInventory val = (GameGridInventory)(object)((bodyStorage is GameGridInventory) ? bodyStorage : null);
		if (val != null)
		{
			return IsFull(val);
		}
		return false;
	}

	internal static bool IsRechargerFullAndCharged(GameItem machine)
	{
		GraphNodeStorage bodyStorage = MachineHelper.GetBodyStorage(machine, 0);
		GameGridInventory val = (GameGridInventory)(object)((bodyStorage is GameGridInventory) ? bodyStorage : null);
		if (val != null && IsFull(val))
		{
			return ((GameInventory)val).childItems.TrueForAll((Predicate<GameItem>)PowerHelper.IsPowerSourceFull);
		}
		return false;
	}

	private static bool IsFull(GameGridInventory grid)
	{
		List<GameItem> childItems = ((GameInventory)grid).childItems;
		if (grid.inventoryShape == null || childItems == null || childItems.Count == 0)
		{
			return false;
		}
		foreach (GameItem item in childItems)
		{
			if (item == null || (object)item.parentInventory != grid || item.unitCount <= 0)
			{
				return false;
			}
		}
		return !grid.HasFreeCell();
	}

	internal static MachineOccupancy Inspect(GameItem machine)
	{
		PixelWindow contentWindow = machine.contentWindow;
		if (contentWindow == null)
		{
			return MachineOccupancy.Empty;
		}
		object obj;
		if (!(machine.identifier == "ras"))
		{
			obj = null;
		}
		else
		{
			GameSlotInventory waterSlot = MachineRAS.GetWaterSlot(machine);
			obj = ((waterSlot != null) ? waterSlot.childItem : null);
		}
		GameItem builtInTank = (GameItem)obj;
		bool hasModules = false;
		PixelElement childElement = contentWindow.childElement;
		MachineryPanelRow val = (MachineryPanelRow)(object)((childElement is MachineryPanelRow) ? childElement : null);
		if (val == null)
		{
			if (HasWorkItems((GraphNodeStorage)(object)contentWindow, builtInTank, modulePanel: false, ref hasModules))
			{
				return MachineOccupancy.WorkItems;
			}
			if (!hasModules)
			{
				return MachineOccupancy.Empty;
			}
			return MachineOccupancy.ModulesOnly;
		}
		List<GraphNodeStorage> list = new List<GraphNodeStorage>();
		foreach (MachineryPanel panel in val.Panels)
		{
			bool flag = panel == null || panel.isHidden;
			if (!flag)
			{
				bool flag2;
				switch (panel.role)
				{
				case "note":
				case "chip":
				case "dispenser":
				case "filters":
				case "butcher":
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				flag = flag2;
			}
			if (flag || (panel.role == "power" && machine.identifier != "mirage_projector"))
			{
				continue;
			}
			panel.CollectStorage(list);
			foreach (GraphNodeStorage item in list)
			{
				if (HasWorkItems(item, builtInTank, panel.role == "module", ref hasModules))
				{
					return MachineOccupancy.WorkItems;
				}
			}
			list.Clear();
		}
		if (!hasModules)
		{
			return MachineOccupancy.Empty;
		}
		return MachineOccupancy.ModulesOnly;
	}

	private static bool HasWorkItems(GraphNodeStorage root, GameItem builtInTank, bool modulePanel, ref bool hasModules)
	{
		GameInventory val = (GameInventory)(object)((root is GameInventory) ? root : null);
		if (val != null)
		{
			return HasWorkItemInInventory(val, builtInTank, modulePanel, ref hasModules);
		}
		foreach (GameInventory item in GraphUtils.FindChildrenType<GameInventory>(root, (Func<GameInventory, bool>)null, (Func<GameInventory, bool>)((GameInventory _) => false)))
		{
			if (HasWorkItemInInventory(item, builtInTank, modulePanel, ref hasModules))
			{
				return true;
			}
		}
		return false;
	}

	private static bool HasWorkItemInInventory(GameInventory inventory, GameItem builtInTank, bool modulePanel, ref bool hasModules)
	{
		GameSlotInventory val = (GameSlotInventory)(object)((inventory is GameSlotInventory) ? inventory : null);
		if (val != null && val.isHidden)
		{
			return false;
		}
		List<GameItem> childItems = inventory.childItems;
		if (childItems == null)
		{
			return false;
		}
		foreach (GameItem item in childItems)
		{
			if (item == null || item.parentInventory != inventory || item.unitCount <= 0 || GeneralHelper.IsDisplayOnly(item))
			{
				continue;
			}
			GameItemElement val2 = (GameItemElement)(object)((item is GameItemElement) ? item : null);
			if ((val2 == null || !val2.IsDestroyed()) && (item != builtInTank || WaterHelper.GetTotalVolume(item) > 0))
			{
				if (!modulePanel && !item.IsTag("MODULE_TAG"))
				{
					return true;
				}
				hasModules = true;
			}
		}
		return false;
	}
}
