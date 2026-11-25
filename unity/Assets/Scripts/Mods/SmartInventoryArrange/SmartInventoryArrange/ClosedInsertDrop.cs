using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class ClosedInsertDrop
{
	private static readonly MethodInfo? FindTab = AccessTools.Method(typeof(MachineryTabs), "FindDropInventoryAt", new Type[3]
	{
		typeof(Vector2),
		typeof(TreeNodeRender),
		typeof(PixelElement)
	}, (Type[])null);

	internal static SmartInsertRequest? Resolve(GameItem? owner, GameItemElement? dragged, IReadOnlyList<(GameItem Item, int Amount)> requests, FacilityDropNotice? facilityNotice = null)
	{
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		if (!StartupCompatibility.Available(CompatFeature.Undo) || requests.Count == 0 || requests.Count > 256)
		{
			return null;
		}
		GameGridInventory val = null;
		if (owner == null)
		{
			if (FindTab == null)
			{
				return null;
			}
			object? obj = FindTab.Invoke(null, new object[3]
			{
				(Vector2)(MInput.mousePosition),
				(dragged != null) ? dragged.fakeBackground : null,
				(dragged is PixelElement) ? dragged : null
			});
			val = (GameGridInventory)((obj is GameGridInventory) ? obj : null);
			owner = ((val != null) ? ((GameInventory)val).GetParentItem() : null);
		}
		else if (requests.Any<(GameItem, int)>(((GameItem Item, int Amount) r) => r.Item == owner || (r.Item.identifier == owner.identifier && owner.MayStack(r.Item))))
		{
			return null;
		}
		bool flag = val == null && owner != null && ClosedInsertScope.IsFacilityCandidate(owner);
		if (flag && (!StartupCompatibility.Available(CompatFeature.FacilityDrop) || requests.Any<(GameItem, int)>(((GameItem Item, int Amount) r) => ((GameItemFunc)r.Item).slotPriorityFunc != null || r.Item.MayTarget(owner)) || !requests.Any<(GameItem, int)>(((GameItem Item, int Amount) r) => owner.MayHaveValidInventorySlot(r.Item))))
		{
			return null;
		}
		if (owner != null)
		{
			ClosedInsertScope closedInsertScope = ClosedInsertScope.Capture(owner, val, flag);
			if (closedInsertScope != null)
			{
				SmartInsertRequest smartInsertRequest = SmartInsertController.Capture(closedInsertScope.NativeOrder[0].Grid, requests, closedInsertScope);
				if ((object)smartInsertRequest != null)
				{
					if (!flag)
					{
						return smartInsertRequest;
					}
					return smartInsertRequest with
					{
						FacilityNotice = (facilityNotice ?? FacilityDropNotice.For(smartInsertRequest.Items[0].Item, owner))
					};
				}
			}
		}
		return null;
	}
}
