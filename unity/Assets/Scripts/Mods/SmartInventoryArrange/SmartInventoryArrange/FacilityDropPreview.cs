using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SmartInventoryArrange;

[HarmonyPatch(typeof(RichTextGenerator), "InsertItemInOtherItem", new Type[]
{
	typeof(GameItem),
	typeof(GameItem),
	typeof(bool),
	typeof(RichTextBuilder)
})]
internal static class FacilityDropPreview
{
	private static FacilityDropNotice? _deferred;

	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.FacilityDrop, typeof(FacilityDropPreview));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.FacilityDrop, __exception, __originalMethod);
	}

	internal static void Clear()
	{
		_deferred = null;
	}

	internal static FacilityDropNotice? Take(GameItem? item, GameItem? owner)
	{
		FacilityDropNotice deferred = _deferred;
		_deferred = null;
		if (item == null || owner == null || deferred == null || !deferred.Matches(item, owner))
		{
			return null;
		}
		return deferred;
	}

	private static bool Prefix(GameItem __0, GameItem __1, bool __2, ref RichText? __result)
	{
		try
		{
			int num;
			if (SmartArrangeMod.Lifecycle.Enabled && Application.isFocused)
			{
				ItemMouseDragHandler current = ItemMouseDragHandler.current;
				if (current != null && current.IsDraggingItem)
				{
					num = ((current.GetCurrentItem() != __0) ? 1 : 0);
					goto IL_0033;
				}
			}
			num = 1;
			goto IL_0033;
			IL_0033:
			if (((uint)num | (__2 ? 1u : 0u)) != 0)
			{
				return true;
			}
			if (SettingsRuntime.RouteByContents && PageRouteGesture.CanDeferPreview(__1, __0))
			{
				OverlayHandler current2 = OverlayHandler.current;
				if (current2 != null)
				{
					current2.HideTooltip();
				}
				__result = null;
				return false;
			}
			if (SettingsRuntime.AutoInsert && SettingsRuntime.IncludeHiddenPages && StartupCompatibility.Available(CompatFeature.FacilityDrop))
			{
				UnifiedSettingsGui? gui = SettingsRuntime.Gui;
				if (gui == null || !gui.Model.IsOpen)
				{
					if (ClosedInsertScope.IsFacilityCandidate(__1) && !__1.contentWindow.IsVisible() && ((GameItemFunc)__0).slotPriorityFunc == null)
					{
						GameInventory parentInventory = __0.parentInventory;
						GameGridInventory val = (GameGridInventory)(object)((parentInventory is GameGridInventory) ? parentInventory : null);
						if (val != null)
						{
							FacilityDropNotice? deferred = _deferred;
							if (deferred == null || !deferred.Matches(__0, __1))
							{
								if (__0.MayTarget(__1) || !ClosedInsertScope.CanDeferFacilityPreview(__1) || !OpenInventories.Contains(val, requireSortable: false))
								{
									return true;
								}
								_deferred = FacilityDropNotice.For(__0, __1);
							}
							OverlayHandler current3 = OverlayHandler.current;
							if (current3 != null)
							{
								current3.HideTooltip();
							}
							__result = null;
							return false;
						}
					}
					return true;
				}
			}
			return true;
		}
		catch (Exception error)
		{
			_deferred = null;
			InputRecovery.PatchFault("facility-drop-preview", error);
			return true;
		}
	}
}
