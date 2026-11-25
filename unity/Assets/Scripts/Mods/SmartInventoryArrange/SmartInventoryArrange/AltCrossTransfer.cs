using System;
using System.Collections.Generic;
using System.Linq;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

internal sealed class AltCrossTransfer
{
	private sealed record Destination(GameGridInventory Grid, GridShape Shape);

	private readonly InsertInventorySnapshot[] _snapshots;

	private readonly Dictionary<string, GameItem> _sourceItems;

	private readonly Dictionary<string, GameItem> _targetItems;

	private readonly GameItem _dragged;

	private readonly GridShape _anchor;

	internal AltCrossInput Input { get; }

	internal AltCrossTransfer(AltCrossInput input, InsertInventorySnapshot source, InsertInventorySnapshot target, Dictionary<string, GameItem> sourceItems, Dictionary<string, GameItem> targetItems, GameItem dragged, GridShape anchor)
	{
		Input = input;
		_snapshots = new InsertInventorySnapshot[2] { source, target };
		_sourceItems = sourceItems;
		_targetItems = targetItems;
		_dragged = dragged;
		_anchor = anchor;
	}

	internal void Commit(AltCrossPlan plan, Func<bool> eligible)
	{
		Dictionary<GameItem, Destination> before = new Dictionary<GameItem, Destination>();
		InsertInventorySnapshot[] snapshots = _snapshots;
		foreach (InsertInventorySnapshot insertInventorySnapshot in snapshots)
		{
			foreach (UndoInventory.Entry entry in insertInventorySnapshot.Entries)
			{
				before.Add(entry.Item, new Destination(insertInventorySnapshot.Inventory, entry.Shape));
			}
		}
		Dictionary<GameItem, Destination> after = new Dictionary<GameItem, Destination>(before);
		GameGridInventory source = _snapshots[0].Inventory;
		GameGridInventory target = _snapshots[1].Inventory;
		after[_dragged] = new Destination(target, _anchor);
		foreach (Placement item in plan.Source)
		{
			GameItem val = _sourceItems[item.StableId];
			after[val] = new Destination(source, InventoryTransaction.InsertTarget(val, item, source));
		}
		foreach (Placement item2 in plan.Target)
		{
			GameItem val2 = _targetItems[item2.StableId];
			after[val2] = new Destination(target, InventoryTransaction.InsertTarget(val2, item2, target));
		}
		List<GameItem> changed = after.Keys.Where((GameItem key) => before[key].Grid != after[key].Grid || UndoInventory.Geometry(before[key].Shape) != UndoInventory.Geometry(after[key].Shape)).ToList();
		if (changed.Count == 0 || changed.Count > 8192 || !eligible())
		{
			throw new OperationCanceledException();
		}
		GameItem[] moving = changed.Where((GameItem key) => before[key].Grid != after[key].Grid).ToArray();
		Dictionary<GameItem, GameGridInventory> proposed = moving.ToDictionary((GameItem result) => result, (GameItem key) => after[key].Grid);
		GameItem[] array = moving;
		foreach (GameItem val3 in array)
		{
			if (FixedPlacementController.WouldNest(val3, after[val3].Grid) || FixedPlacementController.WouldNest(val3, after[val3].Grid, proposed))
			{
				throw new InvalidOperationException("Alt placement would create a container ownership cycle.");
			}
		}
		foreach (GameItem item3 in changed)
		{
			Destination destination = after[item3];
			if (NativeRules.IsAnchored(item3) || !item3.MayRemove() || item3.MaxNumRemove() < item3.unitCount || !GeneralHelper.MayPlayerInsertInto((GameInventory)(object)destination.Grid) || !((GameInventory)destination.Grid).MayHaveValidInventorySlot(item3) || !((GameInventory)destination.Grid).CheckShapePlacement(item3, destination.Shape, changed))
			{
				throw new InvalidOperationException("Native exact placement precheck rejected.");
			}
		}
		snapshots = _snapshots;
		for (int i = 0; i < snapshots.Length; i++)
		{
			snapshots[i].AssertOriginal("alt-before-commit");
		}
		if (!eligible())
		{
			throw new OperationCanceledException();
		}
		try
		{
			Apply(after, validateSlots: true);
			Validate(after);
			InsertUndo insertUndo = new InsertUndo
			{
				AltPlacement = true
			};
			foreach (GameItem item4 in changed)
			{
				insertUndo.Note(item4, InsertUndo.Pose.Original(before[item4].Grid, item4.unitCount, before[item4].Shape), InsertUndo.Pose.Read(item4));
			}
			ArrangeUndo.RememberInsertion(insertUndo, throwOnFailure: true);
		}
		catch (Exception ex)
		{
			try
			{
				Apply(before, validateSlots: false);
				Validate(before);
				snapshots = _snapshots;
				for (int i = 0; i < snapshots.Length; i++)
				{
					snapshots[i].AssertOriginal("alt-rollback");
				}
			}
			catch (Exception ex2)
			{
				throw new AggregateException("Alt placement rollback failed.", ex, ex2);
			}
			throw new InvalidOperationException("Alt placement failed; rollback=restored-verified.", ex);
		}
		void Apply(Dictionary<GameItem, Destination> poses, bool validateSlots)
		{
			GameItem[] array2 = moving;
			foreach (GameItem val4 in array2)
			{
				if (val4.parentInventory != null && (object)val4.parentInventory != poses[val4].Grid && (((object)val4.parentInventory != source && (object)val4.parentInventory != target) || !val4.parentInventory.Expel(val4)))
				{
					throw new InvalidOperationException("Alt placement detach rejected.");
				}
			}
			foreach (GameItem item5 in changed)
			{
				item5.modifiedShape = poses[item5].Shape.Clone();
			}
			array2 = moving;
			foreach (GameItem val5 in array2)
			{
				Destination destination2 = poses[val5];
				if ((object)val5.parentInventory != destination2.Grid)
				{
					if (val5.parentInventory != null)
					{
						throw new InvalidOperationException("Unexpected Alt placement parent.");
					}
					if (validateSlots)
					{
						SlotMarker val6 = ((GameInventory)destination2.Grid).TryInventorySlot(val5, val5.unitCount, destination2.Shape, val5.modifiedState);
						if (val6 == null || val6.targetItem != null || val6.numTransfer < val5.unitCount || FixedPlacementController.WouldNest(val5, destination2.Grid))
						{
							throw new InvalidOperationException("Native Alt placement slot rejected.");
						}
					}
					if (!((GameInventory)destination2.Grid).UncheckedAccept(val5))
					{
						throw new InvalidOperationException("Alt placement attach rejected.");
					}
				}
			}
			InsertInventorySnapshot[] snapshots2 = _snapshots;
			foreach (InsertInventorySnapshot obj in snapshots2)
			{
				((GameInventory)obj.Inventory).Validate();
				obj.Inventory.ForceRecomputeDynamicBackground();
			}
		}
		void Validate(Dictionary<GameItem, Destination> poses)
		{
			InsertInventorySnapshot[] snapshots2 = _snapshots;
			foreach (InsertInventorySnapshot insertInventorySnapshot2 in snapshots2)
			{
				insertInventorySnapshot2.AssertGeometry();
				GameGridInventory grid = insertInventorySnapshot2.Inventory;
				HashSet<GameItem> hashSet = (from p in poses
					where p.Value.Grid == grid
					select p.Key).ToHashSet();
				if (((GameInventory)grid).childItems.Count != hashSet.Count || !hashSet.SetEquals(((GameInventory)grid).childItems))
				{
					throw new InvalidOperationException("Alt placement membership changed.");
				}
				foreach (GameItem childItem in ((GameInventory)grid).childItems)
				{
					if ((object)childItem.parentInventory != grid || UndoInventory.Geometry(childItem.modifiedShape) != UndoInventory.Geometry(poses[childItem].Shape) || (!ExpandedStorageHost.Is(childItem) && !((GameInventory)grid).CheckInventorySlotStillValid(childItem, childItem.modifiedShape, childItem.modifiedState)))
					{
						throw new InvalidOperationException("Alt placement final slot or pose rejected.");
					}
				}
			}
			snapshots2 = _snapshots;
			foreach (InsertInventorySnapshot insertInventorySnapshot3 in snapshots2)
			{
				foreach (UndoInventory.Entry entry2 in insertInventorySnapshot3.Entries)
				{
					insertInventorySnapshot3.AssertContent(entry2, entry2.Count);
					if ((object)entry2.Item.parentInventory != poses[entry2.Item].Grid || UndoInventory.Geometry(entry2.Item.modifiedShape) != UndoInventory.Geometry(poses[entry2.Item].Shape))
					{
						throw new InvalidOperationException("Alt placement was changed by a native callback.");
					}
				}
			}
		}
	}
}
