using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(ItemMultiSelectHandler), "EndGroupDrag")]
internal static class SmartInsertGroupDrop
{
	private static readonly FieldInfo Selected = AccessTools.Field(typeof(ItemMultiSelectHandler), "selectedItems");

	private static readonly MethodInfo Precise = AccessTools.Method(typeof(ItemMultiSelectHandler), "IsPreciseModifierHeld", (Type[])null, (Type[])null);

	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.MakeRoom, typeof(SmartInsertGroupDrop));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.MakeRoom, __exception, __originalMethod);
	}

	private static void Prefix(ItemMultiSelectHandler __instance, bool __runOriginal, out SmartInsertRequest? __state)
	{
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		__state = null;
		try
		{
			if (!__runOriginal || PageRouteGesture.Active != null || !SettingsRuntime.AutoInsert || NativeInsertUndoCapture.Active != null || !SmartArrangeMod.Lifecycle.Enabled)
			{
				return;
			}
			SmartInsertController.Cancel("new-group-drop");
			GameItem[] array = ((IEnumerable)Selected.GetValue(__instance)).Cast<GameItem>().ToArray();
			if (array.Length != 0 && !(bool)Precise.Invoke(null, null))
			{
				GameItem val = RenderHandler.RaycastElement<GameItem>((Vector2)(MInput.mousePosition), (TreeNodeRender)null);
				if (Enumerable.Contains(array, val))
				{
					val = null;
				}
				GameInventory val2 = ((val == null) ? RenderHandler.RaycastFindParentElement<GameInventory>((Vector2)(MInput.mousePosition), (TreeNodeRender)null) : null);
				(GameItem, int)[] array2 = array.Select((GameItem i) => (i: i, unitCount: i.unitCount)).ToArray();
				GameGridInventory val3 = (GameGridInventory)(object)((val2 is GameGridInventory) ? val2 : null);
				if (val3 != null)
				{
					__state = SmartInsertController.Capture(val3, array2);
				}
				else if (SettingsRuntime.IncludeHiddenPages && val2 == null)
				{
					__state = ClosedInsertDrop.Resolve(val, null, array2);
				}
				NativeInsertUndoCapture.Active = __state;
			}
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("smart-insert-group-observe", error);
		}
	}

	private static void Postfix(SmartInsertRequest? __state, bool __runOriginal)
	{
		if (__state == null || !__runOriginal)
		{
			return;
		}
		if ((object)NativeInsertUndoCapture.Active == __state)
		{
			NativeInsertUndoCapture.Active = null;
		}
		try
		{
			SmartInsertController.Queue(__state);
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("smart-insert-group-complete", error);
		}
	}

	private static Exception? Finalizer(SmartInsertRequest? __state, Exception? __exception)
	{
		if ((object)NativeInsertUndoCapture.Active == __state)
		{
			NativeInsertUndoCapture.Active = null;
		}
		return __exception;
	}
}
