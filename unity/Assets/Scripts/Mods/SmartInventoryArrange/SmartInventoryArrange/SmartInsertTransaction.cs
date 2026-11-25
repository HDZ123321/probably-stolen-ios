using System;
using System.Collections.Generic;
using System.Linq;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

internal sealed class SmartInsertTransaction
{
	internal sealed class Move
	{
		internal readonly SmartInsertItem Request;

		internal readonly GridShape OriginalShape;

		internal readonly int OriginalCount;

		internal SlotMarker? Slot;

		internal int Accepted;

		internal GameItem? SplitInstance;

		internal int SplitAmount;

		internal GameItem Actual
		{
			get
			{
				GameItem obj;
				if (Slot?.item == null || Slot.item == Request.Item)
				{
					obj = SplitInstance;
					if (obj == null)
					{
						return Request.Item;
					}
				}
				else
				{
					obj = Slot.item;
				}
				return obj;
			}
		}

		internal Move(SmartInsertItem request)
		{
			Request = request;
			OriginalShape = request.Item.modifiedShape.Clone();
			OriginalCount = request.Item.unitCount;
		}
	}

	private readonly InventoryTransaction? _target;

	private readonly InventoryTransaction.LightInsertPage? _light;

	private readonly SmartInsertRequest _request;

	private readonly InsertInventorySnapshot[] _snapshots;

	internal string RollbackStatus { get; private set; } = "not-started";

	internal int AcceptedItems { get; private set; }

	internal int AcceptedUnits { get; private set; }

	internal SmartInsertTransaction(InventoryTransaction target, SmartInsertRequest request, InsertInventorySnapshot[] snapshots)
	{
		_target = target;
		_request = request;
		_snapshots = snapshots;
	}

	internal SmartInsertTransaction(InventoryTransaction.LightInsertPage target, SmartInsertRequest request, InsertInventorySnapshot[] snapshots)
	{
		_light = target;
		_request = request;
		_snapshots = snapshots;
	}

	internal void AssertOriginal()
	{
		InsertInventorySnapshot[] snapshots = _snapshots;
		for (int i = 0; i < snapshots.Length; i++)
		{
			snapshots[i].AssertOriginal("insert-before-plan", allowTemperatureRebase: true);
		}
		_target?.AssertSnapshotCurrent("insert-before-plan");
		_light?.AssertCurrent();
	}

	internal void Commit(InsertPlan plan, Func<bool> eligible)
	{
		if (!StartupCompatibility.Available(CompatFeature.MakeRoom))
		{
			throw new OperationCanceledException("Room-making compatibility changed before commit.");
		}
		if (!plan.Complete || !Native34Solver.ValidateLayout(plan.Problem, plan.Placements))
		{
			throw new InvalidOperationException("Insertion requires a complete legal union.");
		}
		if (!eligible())
		{
			throw new OperationCanceledException("Insertion target no longer eligible.");
		}
		AssertOriginal();
		HashSet<string> selected = new HashSet<string>(plan.IncomingIds, StringComparer.Ordinal);
		SmartInsertItem[] array = _request.Items.Where((SmartInsertItem i) => selected.Contains(i.Id)).ToArray();
		if (array.Length != selected.Count)
		{
			throw new InvalidOperationException("Insertion plan selected unknown identities.");
		}
		Dictionary<string, Placement> dictionary = plan.Placements.ToDictionary<Placement, string>((Placement p) => p.StableId, StringComparer.Ordinal);
		LayoutItem[] items = plan.Problem.Items.Where((LayoutItem i) => selected.Contains(i.StableId)).ToArray();
		DefaultOrientationPolicy.Validate(_request.DefaultOrientation, plan.Placements.Where((Placement p) => selected.Contains(p.StableId)).ToArray(), items);
		Placement[] array2 = plan.Placements.Where((Placement p) => !selected.Contains(p.StableId)).ToArray();
		if (!plan.Direct && plan.LocalMoves == 0)
		{
			(_target ?? throw new InvalidOperationException("Missing full candidate snapshot.")).ValidateOrientationPolicy(array2);
		}
		List<Move> list = new List<Move>();
		bool staged = false;
		try
		{
			SmartInsertItem[] array3 = array;
			foreach (SmartInsertItem smartInsertItem in array3)
			{
				if ((object)smartInsertItem.Item.parentInventory != smartInsertItem.Source || !smartInsertItem.Item.MayRemove() || smartInsertItem.Item.MaxNumRemove() < smartInsertItem.Amount || !GeneralHelper.MayPlayerInsertInto((GameInventory)(object)_request.Target.Inventory) || !((GameInventory)_request.Target.Inventory).MayHaveValidInventorySlot(smartInsertItem.Item))
				{
					throw new OperationCanceledException("Insertion native transfer rules changed.");
				}
			}
			if (!eligible())
			{
				throw new OperationCanceledException("Insertion cancelled at commit.");
			}
			AssertOriginal();
			if (!plan.Direct)
			{
				staged = true;
				if (plan.LocalMoves > 0)
				{
					if (_light != null)
					{
						_light.ApplyLocal(array2, plan.LocalMoves);
					}
					else
					{
						_target.ApplyLocalInsert(array2, plan.LocalMoves);
					}
				}
				else
				{
					_target.Apply(array2);
				}
			}
			foreach (InsertInventorySnapshot item2 in _snapshots.Where((InsertInventorySnapshot s) => s.Inventory != _request.Target.Inventory))
			{
				item2.AssertOriginal();
			}
			array3 = array;
			foreach (SmartInsertItem smartInsertItem2 in array3)
			{
				if (!eligible())
				{
					throw new OperationCanceledException("Insertion cancelled during commit.");
				}
				GridShape val = InventoryTransaction.InsertTarget(smartInsertItem2.Item, dictionary[smartInsertItem2.Id], _request.Target.Inventory);
				SlotMarker val2 = ((GameInventory)_request.Target.Inventory).TryInventorySlot(smartInsertItem2.Item, smartInsertItem2.Amount, val, smartInsertItem2.Item.modifiedState);
				if (val2 == null || val2.numTransfer < 1 || val2.targetItem != null)
				{
					throw new InvalidOperationException("Native insertion slot rejected reserved destination.");
				}
				Move move = new Move(smartInsertItem2)
				{
					Slot = val2
				};
				list.Add(move);
				int num2;
				try
				{
					SmartInsertSplitJournal.Active = move;
					num2 = val2.TryAcceptOnce(smartInsertItem2.Amount);
				}
				finally
				{
					SmartInsertSplitJournal.Active = null;
				}
				move.Accepted = num2;
				if (num2 < 1 || (object)move.Actual.parentInventory != _request.Target.Inventory || !InventoryTransaction.MatchesInsertTarget(move.Actual, dictionary[smartInsertItem2.Id], _request.Target.Inventory))
				{
					throw new InvalidOperationException("Native insertion did not produce the verified destination.");
				}
			}
			VerifyFinal(plan, list);
			if (!eligible())
			{
				throw new OperationCanceledException("Insertion cancelled after native callbacks.");
			}
			AcceptedItems = list.Count;
			AcceptedUnits = list.Sum((Move m) => m.Accepted);
			RollbackStatus = "not-needed";
		}
		catch (Exception ex)
		{
			Exception ex2 = null;
			try
			{
				Recover(list, staged);
				RollbackStatus = "restored-verified";
			}
			catch (Exception ex3)
			{
				RollbackStatus = "failed";
				ex2 = ex3;
			}
			if (ex2 != null)
			{
				InsertInventorySnapshot[] snapshots = _snapshots;
				for (int num = 0; num < snapshots.Length; num++)
				{
					ArrangeUndo.Discard(snapshots[num].Inventory);
				}
			}
			if (ex2 != null)
			{
				throw new AggregateException("Insertion failed; rollback=" + RollbackStatus, ex, ex2);
			}
			throw new InvalidOperationException("Insertion failed; rollback=" + RollbackStatus, ex);
		}
		try
		{
			GameGridInventory target = _request.Target.Inventory;
			if (!plan.Direct)
			{
				foreach (UndoInventory.Entry entry in _snapshots.Single((InsertInventorySnapshot s) => s.Inventory == target).Entries)
				{
					if (entry.Item.modifiedShape.minX != entry.Shape.minX || entry.Item.modifiedShape.minY != entry.Shape.minY || entry.Item.modifiedShape.orientation != entry.Shape.orientation || entry.Item.modifiedShape.flipped != entry.Shape.flipped)
					{
						_request.Undo.Note(entry.Item, new InsertUndo.Pose(target, entry.Count, entry.Shape, entry.Geometry), InsertUndo.Pose.Read(entry.Item));
					}
				}
			}
			foreach (Move item3 in list)
			{
				GameItem item = item3.Request.Item;
				GameItem actual = item3.Actual;
				_request.Undo.Note(item, InsertUndo.Pose.Original(item3.Request.Source, item3.OriginalCount, item3.OriginalShape), InsertUndo.Pose.Read(item));
				if (item != actual)
				{
					_request.Undo.Note(actual, new InsertUndo.Pose(null, 0, null, ""), InsertUndo.Pose.Read(actual));
				}
			}
		}
		catch (Exception exception)
		{
			_request.Undo.Invalidate();
			SortErrorRecord.External("smart-insert-undo-record", exception);
		}
		_request.Undo.Publish();
	}

	private void VerifyFinal(InsertPlan plan, List<Move> moves)
	{
		GameGridInventory inventory = _request.Target.Inventory;
		new HashSet<string>(plan.IncomingIds, StringComparer.Ordinal);
		((GameInventory)inventory).Validate();
		inventory.ForceRecomputeDynamicBackground();
		InsertInventorySnapshot[] snapshots = _snapshots;
		foreach (InsertInventorySnapshot snapshot in snapshots)
		{
			snapshot.AssertGeometry();
			HashSet<GameItem> hashSet = new HashSet<GameItem>(snapshot.Entries.Select((UndoInventory.Entry entry) => entry.Item));
			foreach (Move item in moves.Where((Move move2) => move2.Request.Source == snapshot.Inventory && move2.Actual == move2.Request.Item))
			{
				hashSet.Remove(item.Request.Item);
			}
			if (snapshot.Inventory == inventory)
			{
				foreach (Move move2 in moves)
				{
					hashSet.Add(move2.Actual);
				}
			}
			if (!hashSet.SetEquals(((GameInventory)snapshot.Inventory).childItems) || ((GameInventory)snapshot.Inventory).childItems.Count != hashSet.Count)
			{
				throw new InvalidOperationException("Insertion final native membership mismatch.");
			}
			foreach (UndoInventory.Entry e in snapshot.Entries)
			{
				Move move = moves.SingleOrDefault((Move move2) => move2.Request.Item == e.Item);
				snapshot.AssertContent(e, (move != null && move.Actual != e.Item) ? (e.Count - move.Accepted) : e.Count);
				if (move == null && snapshot.Inventory != inventory && UndoInventory.Geometry(e.Item.modifiedShape) != e.Geometry)
				{
					throw new InvalidOperationException("Insertion moved an unrelated source item.");
				}
			}
			foreach (GameItem childItem in ((GameInventory)snapshot.Inventory).childItems)
			{
				if ((object)childItem.parentInventory != snapshot.Inventory || (!ExpandedStorageHost.Is(childItem) && !((GameInventory)snapshot.Inventory).CheckInventorySlotStillValid(childItem, childItem.modifiedShape, childItem.modifiedState)))
				{
					throw new InvalidOperationException("Insertion final native slot/state rejected.");
				}
			}
		}
		HashSet<string> residentIds = (_target?.OriginalPlacements ?? _light.Originals).Select((Placement p) => p.StableId).ToHashSet<string>(StringComparer.Ordinal);
		Placement[] array = plan.Placements.Where((Placement p) => residentIds.Contains(p.StableId)).ToArray();
		if (_light != null)
		{
			_light.AssertResidents(array);
		}
		else
		{
			_target.AssertInsertResidents(array, plan.LocalMoves > 0);
		}
		foreach (Move move3 in moves)
		{
			if (move3.Actual.unitCount != ((move3.Actual == move3.Request.Item) ? move3.OriginalCount : move3.Accepted) || move3.Request.Item.unitCount + ((move3.Actual != move3.Request.Item) ? move3.Actual.unitCount : 0) != move3.OriginalCount)
			{
				throw new InvalidOperationException("Insertion source/destination quantity conservation failed.");
			}
		}
		foreach (Move m in moves)
		{
			if (!InventoryTransaction.MatchesInsertTarget(m.Actual, plan.Placements.Single((Placement p) => p.StableId == m.Request.Id), inventory))
			{
				throw new InvalidOperationException("Insertion post-refresh target changed.");
			}
		}
	}

	private void Recover(List<Move> moves, bool staged)
	{
		foreach (Move item2 in moves.AsEnumerable().Reverse())
		{
			GameItem item = item2.Request.Item;
			GameItem actual = item2.Actual;
			if (actual != item)
			{
				if (actual.parentInventory != null && (object)actual.parentInventory != _request.Target.Inventory)
				{
					throw new InvalidOperationException("Split item moved to an unrelated inventory.");
				}
				if (actual.parentInventory != null && !((GameInventory)_request.Target.Inventory).Expel(actual))
				{
					throw new InvalidOperationException("Could not detach inserted split.");
				}
				if ((object)item.parentInventory != item2.Request.Source || item.unitCount + actual.unitCount != item2.OriginalCount)
				{
					throw new InvalidOperationException("Split recovery quantity/identity changed.");
				}
				SlotMarker.StackItemUnchecked(actual, item, actual.unitCount);
				continue;
			}
			if (item.parentInventory != null && (object)item.parentInventory != item2.Request.Source && ((object)item.parentInventory != _request.Target.Inventory || !((GameInventory)_request.Target.Inventory).Expel(item)))
			{
				throw new InvalidOperationException("Could not restore inserted item.");
			}
			item.modifiedShape = item2.OriginalShape.Clone();
			if (item.parentInventory == null && !((GameInventory)item2.Request.Source).UncheckedAccept(item))
			{
				throw new InvalidOperationException("Original source rejected recovery.");
			}
			if (item.unitCount != item2.OriginalCount)
			{
				if (item2.SplitAmount < 1 || item.unitCount != item2.OriginalCount - item2.SplitAmount || (object)item.parentInventory != item2.Request.Source)
				{
					throw new InvalidOperationException("Native split quantity delta cannot be verified.");
				}
				item.unitCount += item2.SplitAmount;
				item.Validate();
				((GameItemFunc)item).onChangeAmountItemFunc?.Invoke(item);
				SlotMarker incompleteItemInventorySlot = ((GameInventory)item2.Request.Source).GetIncompleteItemInventorySlot(item);
				((GameItemFunc)item).onSlotChangeAmountItemFunc?.Invoke(item, (GameInventory)(object)item2.Request.Source, incompleteItemInventorySlot);
				((GameInventoryFunc)item2.Request.Source).onSlotChangeAmountItemFunc?.Invoke(item, (GameInventory)(object)item2.Request.Source, incompleteItemInventorySlot);
			}
		}
		if (staged)
		{
			if (_target != null)
			{
				_target.RestoreCapturedSnapshot();
			}
			else
			{
				foreach (UndoInventory.Entry entry in _snapshots.Single((InsertInventorySnapshot s) => s.Inventory == _request.Target.Inventory).Entries)
				{
					if (UndoInventory.Geometry(entry.Item.modifiedShape) != entry.Geometry)
					{
						entry.Item.modifiedShape = entry.Shape.Clone();
					}
				}
			}
		}
		InsertInventorySnapshot[] snapshots = _snapshots;
		foreach (InsertInventorySnapshot obj in snapshots)
		{
			((GameInventory)obj.Inventory).Validate();
			obj.Inventory.ForceRecomputeDynamicBackground();
			obj.AssertOriginal();
		}
	}
}
