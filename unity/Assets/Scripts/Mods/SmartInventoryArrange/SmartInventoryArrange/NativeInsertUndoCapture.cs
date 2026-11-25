using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(SlotMarker), "TryAcceptOnce")]
internal static class NativeInsertUndoCapture
{
	private sealed record Observation(SmartInsertRequest Request, GameItem Item, InsertUndo.Pose Source, GameItem? Receiver, InsertUndo.Pose ReceiverPose);

	internal static SmartInsertRequest? Active;

	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.MakeRoom, typeof(NativeInsertUndoCapture));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.MakeRoom, __exception, __originalMethod);
	}

	private static void Prefix(SlotMarker __instance, out Observation? __state)
	{
		__state = null;
		SmartInsertRequest active = Active;
		if (active == null)
		{
			return;
		}
		try
		{
			if (active.Undo.Invalid)
			{
				return;
			}
			GameItem item = __instance.item;
			if (item != null)
			{
				GameItem targetItem = __instance.targetItem;
				GameInventory obj = ((targetItem != null) ? targetItem.parentInventory : null) ?? __instance.inventory;
				if (active.AcceptsNativePage((GameGridInventory?)(object)((obj is GameGridInventory) ? obj : null)) && active.Items.Any((SmartInsertItem i) => i.Item == item && (object)i.Source == item.parentInventory))
				{
					__state = new Observation(active, item, InsertUndo.Pose.Read(item), targetItem, (targetItem != null) ? InsertUndo.Pose.Read(targetItem) : default(InsertUndo.Pose));
				}
			}
		}
		catch (Exception error)
		{
			active.Undo.Invalidate();
			InputRecovery.PatchFault("smart-insert-native-undo-observe", error);
		}
	}

	private static void Postfix(SlotMarker __instance, int __result, Observation? __state)
	{
		if ((object)__state == null)
		{
			return;
		}
		InsertUndo undo = __state.Request.Undo;
		try
		{
			if (__result <= 0)
			{
				return;
			}
			GameItem val = __state.Receiver ?? __instance.item ?? throw new InvalidOperationException("Native drop did not return an item.");
			InsertUndo.Pose after = InsertUndo.Pose.Read(val);
			InsertUndo.Pose after2 = InsertUndo.Pose.Read(__state.Item);
			bool num;
			if (__state.Request.AcceptsNativePage(after.Inventory))
			{
				if (val != __state.Item)
				{
					if (__state.Source.Count - after2.Count == __result)
					{
						num = after.Count - ((__state.Receiver != null) ? __state.ReceiverPose.Count : 0) != __result;
						goto IL_00ef;
					}
				}
				else if (after.Count == __state.Source.Count)
				{
					num = __result != __state.Source.Count;
					goto IL_00ef;
				}
			}
			goto IL_00f1;
			IL_00ef:
			if (!num)
			{
				undo.Note(__state.Item, __state.Source, after2);
				if (val != __state.Item)
				{
					undo.Note(val, (__state.Receiver != null) ? __state.ReceiverPose : new InsertUndo.Pose(null, 0, null, ""), after);
				}
				PageRouteGesture contentRoute = __state.Request.ContentRoute;
				if (contentRoute == null)
				{
					return;
				}
				GameGridInventory grid = after.Inventory;
				if (grid != null)
				{
					contentRoute.Received(grid, reflow: false);
					contentRoute.AcceptedUnits += __result;
					int tab = __state.Request.ClosedScope.Pages.First((ClosedInsertScope.Page p) => p.Grid == grid).Tab;
					contentRoute.Timing.Selected.Add("N:" + tab + ":native");
					contentRoute.Timing.Native.Add(tab.ToString());
				}
				return;
			}
			goto IL_00f1;
			IL_00f1:
			throw new InvalidOperationException("Native drop quantity or target changed during observation.");
		}
		catch (Exception error)
		{
			undo.Invalidate();
			InputRecovery.PatchFault("smart-insert-native-undo-observe", error);
		}
	}
}
