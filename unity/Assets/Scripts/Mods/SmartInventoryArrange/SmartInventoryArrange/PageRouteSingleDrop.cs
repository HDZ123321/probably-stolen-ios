using System;
using System.Reflection;
using HarmonyLib;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(ItemMouseDragHandler), "EndDrag", new Type[] { typeof(bool) })]
internal static class PageRouteSingleDrop
{
	private static readonly FieldInfo Item = AccessTools.Field(typeof(ItemMouseDragHandler), "currentItem");

	private static readonly FieldInfo Owner = AccessTools.Field(typeof(ItemMouseDragHandler), "lastItem");

	private static readonly FieldInfo Inventory = AccessTools.Field(typeof(ItemMouseDragHandler), "lastInventory");

	private static readonly FieldInfo Amount = AccessTools.Field(typeof(ItemMouseDragHandler), "currentRemove");

	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.ContentRouting, typeof(PageRouteSingleDrop));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.ContentRouting, __exception, __originalMethod);
	}

	[HarmonyPriority(800)]
	private static void Prefix(ItemMouseDragHandler __instance, bool __0, bool __runOriginal, out PageRouteGesture? __state)
	{
		__state = null;
		try
		{
			if (!__runOriginal || __0 || !SettingsRuntime.RouteByContents || Inventory.GetValue(__instance) != null)
			{
				return;
			}
			object? value = Item.GetValue(__instance);
			GameItem val = (GameItem)((value is GameItem) ? value : null);
			if (val != null)
			{
				object? value2 = Owner.GetValue(__instance);
				GameItem val2 = (GameItem)((value2 is GameItem) ? value2 : null);
				if (val2 != null && Amount.GetValue(__instance) is int item)
				{
					__state = PageRouteGesture.Begin(val2, new(GameItem, int)[1] { (val, item) });
				}
			}
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("storage-routing-single", error);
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
