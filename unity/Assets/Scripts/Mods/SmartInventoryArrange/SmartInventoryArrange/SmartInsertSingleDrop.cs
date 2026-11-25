using System;
using System.Reflection;
using HarmonyLib;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(ItemMouseDragHandler), "EndDrag")]
internal static class SmartInsertSingleDrop
{
	private sealed record Drop(SmartInsertRequest? Request, FacilityDropNotice? Preview);

	private static readonly FieldInfo Item = AccessTools.Field(typeof(ItemMouseDragHandler), "currentItem");

	private static readonly FieldInfo Target = AccessTools.Field(typeof(ItemMouseDragHandler), "lastInventory");

	private static readonly FieldInfo TargetItem = AccessTools.Field(typeof(ItemMouseDragHandler), "lastItem");

	private static readonly FieldInfo Amount = AccessTools.Field(typeof(ItemMouseDragHandler), "currentRemove");

	private static readonly FieldInfo? LastSlot = AccessTools.Field(typeof(ItemMouseDragHandler), "lastSlot");

	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.MakeRoom, typeof(SmartInsertSingleDrop));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.MakeRoom, __exception, __originalMethod);
	}

	private static void Prefix(ItemMouseDragHandler __instance, object[] __args, bool __runOriginal, out Drop? __state)
	{
		__state = null;
		try
		{
			if (!__runOriginal || PageRouteGesture.Active != null || NativeInsertUndoCapture.Active != null || !SmartArrangeMod.Lifecycle.Enabled)
			{
				return;
			}
			bool autoInsert = SettingsRuntime.AutoInsert;
			if (autoInsert)
			{
				SmartInsertController.Cancel("new-single-drop");
			}
			if (__args.Length != 0)
			{
				object obj = __args[0];
				if (obj is bool && (bool)obj)
				{
					goto IL_006e;
				}
			}
			object? value = Item.GetValue(__instance);
			GameItem val = (GameItem)((value is GameItem) ? value : null);
			if (val == null)
			{
				goto IL_006e;
			}
			object? value2 = TargetItem.GetValue(__instance);
			GameItem val2 = (GameItem)((value2 is GameItem) ? value2 : null);
			FacilityDropNotice facilityDropNotice = FacilityDropPreview.Take(val, val2);
			if (facilityDropNotice != null)
			{
				__state = new Drop(null, facilityDropNotice);
			}
			if (!autoInsert)
			{
				return;
			}
			(GameItem, int)[] array = new(GameItem, int)[1] { (val, (int)Amount.GetValue(__instance)) };
			object? value3 = Target.GetValue(__instance);
			GameInventory val3 = (GameInventory)((value3 is GameInventory) ? value3 : null);
			SmartInsertRequest smartInsertRequest = null;
			if (val2 == null)
			{
				GameGridInventory val4 = (GameGridInventory)(object)((val3 is GameGridInventory) ? val3 : null);
				if (val4 != null)
				{
					smartInsertRequest = SmartInsertController.Capture(val4, array);
					if (smartInsertRequest != null)
					{
						object? obj2 = LastSlot?.GetValue(__instance);
						SlotMarker val5 = (SlotMarker)((obj2 is SlotMarker) ? obj2 : null);
						if (val5 != null && (object)val5.inventory == val4)
						{
							GridShape itemGridShape = val5.itemGridShape;
							if (itemGridShape != null)
							{
								smartInsertRequest = smartInsertRequest with
								{
									DropAnchor = new Cell(itemGridShape.minX - val4.inventoryShape.minX, itemGridShape.minY - val4.inventoryShape.minY)
								};
							}
						}
					}
					goto IL_01a3;
				}
			}
			if (SettingsRuntime.IncludeHiddenPages && val3 == null)
			{
				smartInsertRequest = ClosedInsertDrop.Resolve(val2, (GameItemElement?)(object)((val is GameItemElement) ? val : null), array, facilityDropNotice);
			}
			goto IL_01a3;
			IL_006e:
			FacilityDropPreview.Clear();
			return;
			IL_01a3:
			if (smartInsertRequest != null)
			{
				__state = new Drop(smartInsertRequest, facilityDropNotice);
				NativeInsertUndoCapture.Active = smartInsertRequest;
			}
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("smart-insert-drop-observe", error);
		}
	}

	private static void Postfix(Drop? __state, bool __runOriginal)
	{
		if (__state == null || !__runOriginal)
		{
			return;
		}
		SmartInsertRequest request = __state.Request;
		if ((object)NativeInsertUndoCapture.Active == request)
		{
			NativeInsertUndoCapture.Active = null;
		}
		try
		{
			if (request != null)
			{
				SmartInsertController.Queue(request);
			}
			else
			{
				__state.Preview?.ShowFailure();
			}
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("smart-insert-drop-complete", error);
		}
	}

	private static Exception? Finalizer(Drop? __state, Exception? __exception)
	{
		SmartInsertRequest smartInsertRequest = __state?.Request;
		if ((object)smartInsertRequest != null && (object)NativeInsertUndoCapture.Active == smartInsertRequest)
		{
			NativeInsertUndoCapture.Active = null;
		}
		return __exception;
	}
}
