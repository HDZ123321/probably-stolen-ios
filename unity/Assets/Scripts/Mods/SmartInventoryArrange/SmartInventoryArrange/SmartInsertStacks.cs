using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartInventoryArrange;

internal static class SmartInsertStacks
{
	private sealed record Change(SmartInsertItem Request, GameItem Receiver, int SourceBefore, int ReceiverBefore, GridShape SourceShape);

	internal static int Try(SmartInsertRequest request, InsertInventorySnapshot[] snapshots, Func<bool> eligible)
	{
		List<Change> list = new List<Change>();
		Dictionary<GameItem, int> expected = snapshots.SelectMany((InsertInventorySnapshot s) => s.Entries).ToDictionary((UndoInventory.Entry e) => e.Item, (UndoInventory.Entry e) => e.Count);
		int num = 0;
		try
		{
			SmartInsertItem[] items = request.Items;
			foreach (SmartInsertItem smartInsertItem in items)
			{
				int num3 = smartInsertItem.Amount;
				GameItem[] array = ((GameInventory)request.Target.Inventory).childItems.ToArray();
				foreach (GameItem val in array)
				{
					if (num3 <= 0 || smartInsertItem.Item.unitCount <= 0)
					{
						break;
					}
					if (val.identifier != smartInsertItem.Item.identifier || !val.MayStack(smartInsertItem.Item))
					{
						continue;
					}
					SlotMarker stackSlot = val.GetStackSlot(smartInsertItem.Item);
					if (stackSlot != null && stackSlot.targetItem == val && stackSlot.numTransfer >= 1)
					{
						if (!eligible())
						{
							throw new OperationCanceledException("Stacking request expired.");
						}
						Change change = new Change(smartInsertItem, val, smartInsertItem.Item.unitCount, val.unitCount, smartInsertItem.Item.modifiedShape.Clone());
						list.Add(change);
						int num5 = stackSlot.TryAcceptOnce(num3);
						int num6 = change.SourceBefore - smartInsertItem.Item.unitCount;
						if (num5 < 1 || num6 != num5 || val.unitCount - change.ReceiverBefore != num5)
						{
							throw new InvalidOperationException("Native stacking quantity conservation failed.");
						}
						expected[smartInsertItem.Item] -= num5;
						expected[val] += num5;
						num3 -= num5;
						num += num5;
						Verify();
						if (!eligible())
						{
							throw new OperationCanceledException("Stacking cancelled during native callback.");
						}
					}
				}
			}
			if (num > 0)
			{
				try
				{
					Dictionary<GameItem, InsertUndo.Pose> dictionary = new Dictionary<GameItem, InsertUndo.Pose>();
					foreach (Change item in list)
					{
						if (!dictionary.ContainsKey(item.Request.Item))
						{
							dictionary.Add(item.Request.Item, InsertUndo.Pose.Original(item.Request.Source, item.SourceBefore, item.SourceShape));
						}
						if (!dictionary.ContainsKey(item.Receiver))
						{
							dictionary.Add(item.Receiver, InsertUndo.Pose.Read(item.Receiver)with
							{
								Count = item.ReceiverBefore
							});
						}
					}
					foreach (KeyValuePair<GameItem, InsertUndo.Pose> item2 in dictionary)
					{
						request.Undo.Note(item2.Key, item2.Value, InsertUndo.Pose.Read(item2.Key));
					}
				}
				catch (Exception exception)
				{
					request.Undo.Invalidate();
					SortErrorRecord.External("smart-insert-stack-undo-record", exception);
				}
			}
			return num;
		}
		catch (Exception ex)
		{
			Exception ex2 = null;
			try
			{
				foreach (Change item3 in list.AsEnumerable().Reverse())
				{
					int num7 = item3.SourceBefore - item3.Request.Item.unitCount;
					if (num7 == 0 && item3.Receiver.unitCount == item3.ReceiverBefore)
					{
						continue;
					}
					if (num7 < 0 || item3.Receiver.unitCount - item3.ReceiverBefore != num7)
					{
						throw new InvalidOperationException("Native stacking rollback quantity is not journaled.");
					}
					SlotMarker.StackItemUnchecked(item3.Receiver, item3.Request.Item, num7);
					if (item3.Request.Item.parentInventory == null)
					{
						item3.Request.Item.modifiedShape = item3.SourceShape.Clone();
						if (!((GameInventory)item3.Request.Source).UncheckedAccept(item3.Request.Item))
						{
							throw new InvalidOperationException("Native stacking source recovery failed.");
						}
					}
				}
				InsertInventorySnapshot[] array2 = snapshots;
				for (int num4 = 0; num4 < array2.Length; num4++)
				{
					array2[num4].AssertOriginal();
				}
			}
			catch (Exception ex3)
			{
				ex2 = ex3;
			}
			if (ex2 != null)
			{
				InsertInventorySnapshot[] array2 = snapshots;
				for (int num4 = 0; num4 < array2.Length; num4++)
				{
					ArrangeUndo.Discard(array2[num4].Inventory);
				}
			}
			if (ex2 != null)
			{
				throw new AggregateException("Native stacking rollback=failed", ex, ex2);
			}
			throw new InvalidOperationException("Native stacking rollback=restored-verified", ex);
		}
		void Verify()
		{
			InsertInventorySnapshot[] array3 = snapshots;
			foreach (InsertInventorySnapshot insertInventorySnapshot in array3)
			{
				insertInventorySnapshot.AssertGeometry();
				if (!new HashSet<GameItem>(from e in insertInventorySnapshot.Entries
					where expected[e.Item] > 0
					select e.Item).SetEquals(((GameInventory)insertInventorySnapshot.Inventory).childItems))
				{
					throw new InvalidOperationException("Native stacking changed unrelated membership.");
				}
				foreach (UndoInventory.Entry entry in insertInventorySnapshot.Entries)
				{
					insertInventorySnapshot.AssertContent(entry, expected[entry.Item]);
					if (UndoInventory.Geometry(entry.Item.modifiedShape) != entry.Geometry)
					{
						throw new InvalidOperationException("Native stacking changed shape.");
					}
					if (expected[entry.Item] > 0 && ((object)entry.Item.parentInventory != insertInventorySnapshot.Inventory || (!ExpandedStorageHost.Is(entry.Item) && !((GameInventory)insertInventorySnapshot.Inventory).CheckInventorySlotStillValid(entry.Item, entry.Item.modifiedShape, entry.Item.modifiedState))))
					{
						throw new InvalidOperationException("Native stacking final source/destination slot invalid.");
					}
				}
			}
		}
	}
}
