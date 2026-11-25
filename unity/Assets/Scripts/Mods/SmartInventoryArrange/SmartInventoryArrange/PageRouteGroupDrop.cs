using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(ItemMultiSelectHandler), "EndGroupDrag")]
internal static class PageRouteGroupDrop
{
	private static readonly FieldInfo Selected = AccessTools.Field(typeof(ItemMultiSelectHandler), "selectedItems");

	private static readonly MethodInfo Precise = AccessTools.Method(typeof(ItemMultiSelectHandler), "IsPreciseModifierHeld", (Type[])null, (Type[])null);

	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.ContentRouting, typeof(PageRouteGroupDrop));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.ContentRouting, __exception, __originalMethod);
	}

	[HarmonyPriority(800)]
	private static void Prefix(ItemMultiSelectHandler __instance, bool __runOriginal, out PageRouteGesture? __state)
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		__state = null;
		try
		{
			if (!__runOriginal || !SettingsRuntime.RouteByContents || (bool)Precise.Invoke(null, null))
			{
				return;
			}
			GameItem val = RenderHandler.RaycastElement<GameItem>((Vector2)(MInput.mousePosition), (TreeNodeRender)null);
			if (val == null)
			{
				return;
			}
			GameItem[] source = ((IEnumerable)Selected.GetValue(__instance)).Cast<GameItem>().ToArray();
			if (!Enumerable.Contains(source, val))
			{
				__state = PageRouteGesture.Begin(val, source.Select((GameItem i) => (i: i, unitCount: i.unitCount)).ToArray());
			}
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("storage-routing-group", error);
		}
	}

	private static Exception? Finalizer(PageRouteGesture? __state, bool __runOriginal, Exception? __exception)
	{
		try
		{
			PageRouteGesture.End(__state, __runOriginal && __exception == null);
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("storage-routing-finish", error);
		}
		return __exception;
	}
}
