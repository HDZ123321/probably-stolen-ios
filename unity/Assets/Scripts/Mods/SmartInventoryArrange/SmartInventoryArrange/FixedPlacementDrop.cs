using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(ItemMouseDragHandler), "EndDrag", new Type[] { typeof(bool) })]
internal static class FixedPlacementDrop
{
	private sealed record Claimed(FixedPlacementController.Request Request, GameInventory? Inventory, GameItem? Item, SlotMarker? Slot);

	private static readonly FieldInfo Dragged = AccessTools.Field(typeof(ItemMouseDragHandler), "currentItem");

	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.AltPlacement, typeof(FixedPlacementDrop));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.AltPlacement, __exception, __originalMethod);
	}

	[HarmonyPriority(800)]
	private static void Prefix(ItemMouseDragHandler __instance, ref bool __0, object[] __args, bool __runOriginal, int ___currentRemove, ref GameInventory? ___lastInventory, ref GameItem? ___lastItem, ref SlotMarker? ___lastSlot, out Claimed? __state)
	{
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		__state = null;
		try
		{
			if ((!__runOriginal | __0) || __args == null || __args.Length != 1 || !__instance.IsDraggingItem)
			{
				return;
			}
			ItemMultiSelectHandler current = ItemMultiSelectHandler.current;
			if ((current != null && current.IsGroupDragging) || !FixedPlacementController.Enabled || !Application.isFocused)
			{
				return;
			}
			UnifiedSettingsGui? gui = SettingsRuntime.Gui;
			if ((gui != null && gui.Model.IsOpen) || !InputRecovery.Read().Alt || !FixedPlacementController.CanSchedule)
			{
				return;
			}
			object? value = Dragged.GetValue(__instance);
			GameItemElement val = (GameItemElement)((value is GameItemElement) ? value : null);
			if (!(((val != null) ? ((GameItem)val).parentInventory : null) is GameGridInventory) || ___currentRemove < 1)
			{
				return;
			}
			Vector2 val2 = (Vector2)(MInput.mousePosition);
			GameItem val3 = RenderHandler.RaycastElement<GameItem>(val2, val.fakeBackground);
			GameInventory obj = ((val3 != null && (object)val3 != val) ? val3.parentInventory : RenderHandler.RaycastFindParentElement<GameInventory>(val2, val.fakeBackground));
			GameGridInventory val4 = (GameGridInventory)(object)((obj is GameGridInventory) ? obj : null);
			if (val4 == null)
			{
				return;
			}
			SlotMarker val5 = ((GameInventory)val4).TryInventorySlot((GameItem)(object)val, ___currentRemove, val.GetFakeRotatorCenteredPosition(), (GridShape)(object)val.tempShape, ((GameItem)val).modifiedState);
			if (val5 == null || (object)val5.inventory != val4 || (object)val5.item != val)
			{
				return;
			}
			GridShape itemGridShape = val5.itemGridShape;
			if (itemGridShape == null || ((GameInventory)val4).CheckShapePlacement((GameItem)(object)val, itemGridShape, new List<GameItem> { (GameItem)(object)val }))
			{
				return;
			}
			HashSet<GameItem> hashSet = FixedPlacementController.Blockers(val4, (GameItem)(object)val, itemGridShape).ToHashSet();
			if (hashSet.Count == 0)
			{
				return;
			}
			if (val3 != null && hashSet.Contains(val3) && val3.identifier == ((GameItem)val).identifier && val3.MayStack((GameItem)(object)val))
			{
				SlotMarker stackSlot = val3.GetStackSlot((GameItem)(object)val);
				if (stackSlot != null && stackSlot.numTransfer > 0 && stackSlot.targetItem == val3)
				{
					return;
				}
			}
			FixedPlacementController.Request request = FixedPlacementController.Capture(val4, (GameItem)(object)val, itemGridShape, ___currentRemove, hashSet);
			__state = new Claimed(request, ___lastInventory, ___lastItem, ___lastSlot);
			__0 = true;
			__args[0] = true;
			___lastInventory = null;
			___lastItem = null;
			___lastSlot = null;
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("fixed-placement-drop", error);
		}
	}

	private static void Postfix(ItemMouseDragHandler __instance, Claimed? __state, bool __runOriginal)
	{
		try
		{
			if (__state != null && __runOriginal && !__instance.IsDraggingItem)
			{
				FixedPlacementController.Start(__state.Request);
			}
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("fixed-placement-dispatch", error);
		}
	}

	private static void Finalizer(Claimed? __state, bool __runOriginal, ref GameInventory? ___lastInventory, ref GameItem? ___lastItem, ref SlotMarker? ___lastSlot)
	{
		if (!(__state == null || __runOriginal))
		{
			if (___lastInventory == null)
			{
				___lastInventory = __state.Inventory;
			}
			if (___lastItem == null)
			{
				___lastItem = __state.Item;
			}
			if (___lastSlot == null)
			{
				___lastSlot = __state.Slot;
			}
		}
	}
}
