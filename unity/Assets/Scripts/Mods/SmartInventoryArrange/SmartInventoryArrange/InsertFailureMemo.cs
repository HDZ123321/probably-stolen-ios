using System;
using System.Collections.Generic;
using System.Linq;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

internal static class InsertFailureMemo
{
	internal static readonly InsertFailureFifo Cache = new InsertFailureFifo();

	internal static bool Applicable(SmartInsertRequest request)
	{
		return !request.Undo.Inventories.Any();
	}

	internal static string Route(SmartInsertRequest request, LayoutItem[] models, IEnumerable<string> pages)
	{
		string[] array = new string[request.Items.Length];
		for (int i = 0; i < array.Length; i++)
		{
			SmartInsertItem smartInsertItem = request.Items[i];
			LayoutItem layoutItem = models[i];
			InsertFailureFingerprint insertFailureFingerprint = new InsertFailureFingerprint();
			insertFailureFingerprint.Add(NativeIdentity.Of(smartInsertItem.Source).ToInt64());
			insertFailureFingerprint.Add(NativeIdentity.Of(smartInsertItem.Item).ToInt64());
			insertFailureFingerprint.Add(smartInsertItem.Item.identifier);
			insertFailureFingerprint.Add(smartInsertItem.Item.uniqueId);
			insertFailureFingerprint.Add(smartInsertItem.Amount);
			insertFailureFingerprint.Add(smartInsertItem.ObservedCount);
			insertFailureFingerprint.Add(smartInsertItem.QueuedGeometry);
			insertFailureFingerprint.AddStrings(layoutItem.Categories);
			foreach (Orientation orientation in layoutItem.Orientations)
			{
				insertFailureFingerprint.Add(orientation.GameOrientation);
				insertFailureFingerprint.Add(orientation.Mask.Signature);
				insertFailureFingerprint.Add(orientation.Rotated);
			}
			array[i] = insertFailureFingerprint.Finish();
		}
		ClosedInsertScope closedScope = request.ClosedScope;
		InsertFailureScope scope = ((closedScope != null) ? (closedScope.Specified ? InsertFailureScope.SpecifiedTab : ((!closedScope.Facility) ? InsertFailureScope.ContainerIcon : InsertFailureScope.StorageFacility)) : InsertFailureScope.Open);
		string text = InsertFailureFingerprint.Route(scope, request.KeepContainers, request.DefaultOrientation, FixedRules.Revision, request.DropAnchor, pages, array);
		if (request.ContentRoute != null)
		{
			return text + "|content-routing:direct-v2";
		}
		return text;
	}

	internal static InsertFailureKey? Captured(string route, InsertInventorySnapshot[] snapshots)
	{
		try
		{
			InsertFailureFingerprint insertFailureFingerprint = new InsertFailureFingerprint();
			foreach (InsertInventorySnapshot item in snapshots.OrderBy((InsertInventorySnapshot s) => NativeIdentity.Of(s.Inventory).ToInt64()))
			{
				item.AppendFailureFingerprint(insertFailureFingerprint);
			}
			return new InsertFailureKey(route, insertFailureFingerprint.Finish());
		}
		catch (InvalidOperationException)
		{
			return null;
		}
		catch (ArgumentException)
		{
			return null;
		}
	}

	internal static IEnumerable<int> HiddenContent(string route, IEnumerable<GameGridInventory> grids, Action<InsertFailureKey?, Func<bool>?> ready)
	{
		InsertFailureFingerprint content = new InsertFailureFingerprint();
		List<(GameGridInventory Grid, string Shape, GameItem[] Members, string[] Keys)> observed = new List<(GameGridInventory, string, GameItem[], string[])>();
		foreach (GameGridInventory grid in from g in grids.Distinct()
			orderby NativeIdentity.Of(g).ToInt64()
			select g)
		{
			string shape = UndoInventory.Geometry(grid.inventoryShape);
			GameItem[] members = ((GameInventory)grid).childItems.ToArray();
			string[] keys = new string[members.Length];
			content.Add(NativeIdentity.Of(grid).ToInt64());
			content.Add(shape);
			content.Add(members.Length);
			for (int i = 0; i < members.Length; i++)
			{
				string text = ItemKey(grid, members[i]);
				if (text == null)
				{
					ready(null, null);
					yield break;
				}
				keys[i] = text;
				content.Add(text);
				yield return 0;
			}
			if (!members.SequenceEqual(((GameInventory)grid).childItems))
			{
				ready(null, null);
				yield break;
			}
			observed.Add((grid, shape, members, keys));
		}
		ready(new InsertFailureKey(route, content.Finish()), StillCurrent);
		bool StillCurrent()
		{
			foreach (var (val, text2, array, array2) in observed)
			{
				if (UndoInventory.Geometry(val.inventoryShape) != text2 || !array.SequenceEqual(((GameInventory)val).childItems))
				{
					return false;
				}
				for (int j = 0; j < array.Length; j++)
				{
					if (ItemKey(val, array[j]) != array2[j])
					{
						return false;
					}
				}
			}
			return true;
		}
	}

	private static string? ItemKey(GameGridInventory grid, GameItem item)
	{
		if (item == null || item.modifiedShape == null || (object)item.parentInventory != grid)
		{
			return null;
		}
		try
		{
			InsertFailureFingerprint insertFailureFingerprint = new InsertFailureFingerprint();
			insertFailureFingerprint.Add(NativeIdentity.Of(item).ToInt64());
			insertFailureFingerprint.Add(item.identifier);
			insertFailureFingerprint.Add(item.uniqueId);
			insertFailureFingerprint.Add(item.unitCount);
			insertFailureFingerprint.Add(NativeRules.IsAnchored(item));
			insertFailureFingerprint.AddStrings(InstanceOrderNative.ReadTypeArray(item).OrderBy<string, string>((string x) => x, StringComparer.Ordinal));
			insertFailureFingerprint.Add(UndoInventory.Geometry(item.modifiedShape));
			insertFailureFingerprint.Add(InstanceOrderNative.CaptureRaw(item).Snapshot.Fingerprint);
			return insertFailureFingerprint.Finish();
		}
		catch (InvalidOperationException)
		{
			return null;
		}
		catch (ArgumentException)
		{
			return null;
		}
	}
}
