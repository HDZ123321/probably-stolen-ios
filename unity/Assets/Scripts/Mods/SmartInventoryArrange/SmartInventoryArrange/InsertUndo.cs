using System;
using System.Collections.Generic;
using System.Linq;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

internal sealed class InsertUndo
{
	internal readonly record struct Pose(GameGridInventory? Inventory, int Count, GridShape? Shape, string Geometry)
	{
		internal static Pose Read(GameItem item)
		{
			if (item.parentInventory == null)
			{
				return new Pose(null, item.unitCount, null, "");
			}
			GameInventory parentInventory = item.parentInventory;
			return new Pose((GameGridInventory?)(object)(((parentInventory is GameGridInventory) ? parentInventory : null) ?? throw new InvalidOperationException("Undo item left grid inventory.")), item.unitCount, item.modifiedShape.Clone(), UndoInventory.Geometry(item.modifiedShape));
		}

		internal static Pose Original(GameGridInventory inventory, int count, GridShape shape)
		{
			return new Pose(inventory, count, shape, UndoInventory.Geometry(shape));
		}

		internal bool Matches(Pose other)
		{
			if (Inventory == other.Inventory && Count == other.Count)
			{
				return Geometry == other.Geometry;
			}
			return false;
		}

		internal bool Matches(GameItem item)
		{
			if ((object)Inventory == item.parentInventory && Count == item.unitCount)
			{
				if (Inventory != null)
				{
					return UndoInventory.Geometry(item.modifiedShape) == Geometry;
				}
				return true;
			}
			return false;
		}
	}

	private sealed record Change(GameItem Item, Pose Before, Pose After, string Identifier, int Id, bool Anchored, string Types, CapturedNativeState? AfterContent)
	{
		internal bool Identical
		{
			get
			{
				if (Item.identifier == Identifier && Item.uniqueId == Id && NativeRules.IsAnchored(Item) == Anchored)
				{
					return ReadTypes(Item) == Types;
				}
				return false;
			}
		}

		internal bool ChangesPosition
		{
			get
			{
				if (Before.Inventory == After.Inventory)
				{
					return Before.Geometry != After.Geometry;
				}
				return true;
			}
		}

		internal static string ReadTypes(GameItem item)
		{
			return string.Join("\u001f", (item.itemTypes ?? new List<string>()).OrderBy<string, string>((string t) => t, StringComparer.Ordinal));
		}
	}

	private sealed class Rejected : InvalidOperationException
	{
		internal readonly string Chinese;

		internal readonly string English;

		internal Rejected(string cn, string en, string detail = "")
			: base(en + " " + detail)
		{
			Chinese = cn;
			English = en;
		}
	}

	private readonly Dictionary<GameItem, Change> _changes = new Dictionary<GameItem, Change>();

	private readonly Dictionary<GameGridInventory, string> _grids = new Dictionary<GameGridInventory, string>();

	private ClosedInsertScope? _closedScope;

	private InsertInventorySnapshot[] _closedAfter = Array.Empty<InsertInventorySnapshot>();

	internal bool AltPlacement { get; init; }

	internal bool Invalid { get; private set; }

	internal int Count => _changes.Count;

	internal IEnumerable<GameGridInventory> Inventories => _grids.Keys;

	internal void SealClosed(ClosedInsertScope scope, IEnumerable<GameGridInventory> grids)
	{
		foreach (int item in SealClosedSteps(scope, grids))
		{
			_ = item;
		}
	}

	internal IEnumerable<int> SealClosedSteps(ClosedInsertScope scope, IEnumerable<GameGridInventory> grids)
	{
		InsertInventorySnapshot[] guard = (from grid in grids.Concat(Inventories).Distinct()
			select new InsertInventorySnapshot(grid)).ToArray();
		InsertInventorySnapshot[] array = guard;
		foreach (InsertInventorySnapshot insertInventorySnapshot in array)
		{
			foreach (int item in insertInventorySnapshot.Capture())
			{
				yield return item;
			}
		}
		SealVerifiedClosed(scope, guard);
	}

	internal void SealVerifiedClosed(ClosedInsertScope scope, InsertInventorySnapshot[] guard)
	{
		_closedScope = scope;
		_closedAfter = guard;
	}

	internal bool FollowRoutedArrangement(UndoInventory arranged)
	{
		int num = Array.FindIndex(_closedAfter, (InsertInventorySnapshot guard) => guard.Inventory == arranged.Inventory);
		if (!Invalid && num >= 0)
		{
			InsertInventorySnapshot insertInventorySnapshot = _closedAfter[num].AfterArrangement(arranged);
			if (insertInventorySnapshot != null)
			{
				Dictionary<GameItem, UndoInventory.Entry> past = arranged.Before.ToDictionary((UndoInventory.Entry e) => e.Item);
				UndoInventory.Entry[] array = arranged.After.Where((UndoInventory.Entry e) => e.Geometry != past[e.Item].Geometry).ToArray();
				UndoInventory.Entry[] array2 = array;
				foreach (UndoInventory.Entry entry in array2)
				{
					UndoInventory.Entry entry2 = past[entry.Item];
					if (_changes.TryGetValue(entry.Item, out Change value) && (!value.Identical || !value.After.Matches(new Pose(arranged.Inventory, entry2.Count, entry2.Shape, entry2.Geometry))))
					{
						return false;
					}
				}
				array2 = array;
				foreach (UndoInventory.Entry entry3 in array2)
				{
					UndoInventory.Entry entry4 = past[entry3.Item];
					Note(entry3.Item, new Pose(arranged.Inventory, entry4.Count, entry4.Shape, entry4.Geometry), new Pose(arranged.Inventory, entry3.Count, entry3.Shape, entry3.Geometry));
				}
				_closedAfter[num] = insertInventorySnapshot;
				return true;
			}
		}
		return false;
	}

	internal void Invalidate()
	{
		Invalid = true;
	}

	internal void Note(GameItem item, Pose before, Pose after, CapturedNativeState? afterState = null)
	{
		if (before.Matches(after))
		{
			return;
		}
		if (_changes.TryGetValue(item, out Change value) && (!value.After.Matches(before) || !value.Identical))
		{
			throw new InvalidOperationException("Undo journal discontinuity: " + item.identifier);
		}
		Pose before2 = value?.Before ?? before;
		if (before2.Matches(after))
		{
			_changes.Remove(item);
			return;
		}
		GameGridInventory[] array = (GameGridInventory[])(object)new GameGridInventory[2] { before.Inventory, after.Inventory };
		foreach (GameGridInventory val in array)
		{
			if (val != null && !_grids.ContainsKey(val))
			{
				_grids.Add(val, UndoInventory.Geometry(val.inventoryShape));
			}
		}
		_changes[item] = new Change(item, before2, after, item.identifier, item.uniqueId, NativeRules.IsAnchored(item), Change.ReadTypes(item), (before2.Count != after.Count || before2.Inventory != after.Inventory) ? (afterState ?? InstanceOrderNative.CaptureRaw(item)) : null);
	}

	internal bool MatchesNativeRemainder(SmartInsertItem request)
	{
		if (_changes.TryGetValue(request.Item, out Change value))
		{
			if (value.Before.Inventory == request.Source && value.Before.Count == request.ObservedCount && value.Before.Geometry == request.QueuedGeometry)
			{
				return value.After.Matches(request.Item);
			}
			return false;
		}
		if ((object)request.Item.parentInventory == request.Source && request.Item.unitCount == request.ObservedCount)
		{
			return UndoInventory.Geometry(request.Item.modifiedShape) == request.QueuedGeometry;
		}
		return false;
	}

	internal void Publish()
	{
		if (Invalid || Count == 0)
		{
			ArrangeUndo.ForgetLatest();
		}
		else
		{
			ArrangeUndo.RememberInsertion(this);
		}
	}

	internal void Execute(Func<bool> eligible)
	{
		Change[] changes = _changes.Values.ToArray();
		GameGridInventory[] scopes = _grids.Keys.ToArray();
		HashSet<GameItem> touched = changes.Select((Change c) => c.Item).ToHashSet();
		Dictionary<GameItem, CapturedNativeState> states = null;
		(GameGridInventory Inventory, UndoInventory.Entry Entry)[] untouched = Array.Empty<(GameGridInventory, UndoInventory.Entry)>();
		bool flag = false;
		string text = "not-attempted";
		Exception recovery = null;
		try
		{
			if (Invalid || !eligible())
			{
				goto IL_00c0;
			}
			ItemMouseDragHandler current = ItemMouseDragHandler.current;
			if (current != null && current.IsDraggingItem)
			{
				goto IL_00c0;
			}
			ItemMultiSelectHandler current2 = ItemMultiSelectHandler.current;
			if (current2 != null && current2.IsGroupDragging)
			{
				goto IL_00c0;
			}
			InsertInventorySnapshot[] closedAfter = _closedAfter;
			foreach (InsertInventorySnapshot insertInventorySnapshot in closedAfter)
			{
				try
				{
					insertInventorySnapshot.AssertOriginal("undo-closed-page");
				}
				catch (OperationCanceledException)
				{
					throw Changed("page");
				}
			}
			foreach (KeyValuePair<GameGridInventory, string> grid2 in _grids)
			{
				if (!OpenInventories.Contains(grid2.Key, !AltPlacement && !BatchInventoryPolicy.IsShowcase(grid2.Key)))
				{
					ClosedInsertScope? closedScope = _closedScope;
					if (closedScope == null || !closedScope.Owns(grid2.Key))
					{
						goto IL_0185;
					}
				}
				if (!(UndoInventory.Geometry(grid2.Key.inventoryShape) != grid2.Value))
				{
					continue;
				}
				goto IL_0185;
				IL_0185:
				throw new Rejected("撤销未完成：请重新打开相关容器，容器布局必须未改变。", "Undo unavailable: reopen the affected containers; their grids must be unchanged.");
			}
			AssertSide(undo: false);
			if (changes.GroupBy<Change, string>((Change c) => c.Identifier, StringComparer.Ordinal).Any((IGrouping<string, Change> g) => g.Sum((Change c) => (long)c.Before.Count - (long)c.After.Count) != 0))
			{
				throw new InvalidOperationException("Undo journal does not conserve quantities.");
			}
			untouched = scopes.SelectMany((GameGridInventory i) => from e in UndoInventory.Capture(i)
				where !touched.Contains(e.Item)
				select (i: i, e: e)).ToArray();
			Change[] array = changes;
			foreach (Change change in array)
			{
				GameItem item = change.Item;
				if (ExpandedStorageHost.Is(item))
				{
					throw Changed(change.Identifier);
				}
				if (change.AfterContent != null)
				{
					CapturedNativeState capturedNativeState = InstanceOrderNative.CaptureRaw(item);
					if (!change.AfterContent.SameValues(capturedNativeState) && !TemperatureDriftGuard.IsTemperatureOnly(change.AfterContent.Snapshot, capturedNativeState.Snapshot))
					{
						throw Changed(change.Identifier);
					}
				}
				int num2 = (change.ChangesPosition ? change.After.Count : Math.Max(0, change.After.Count - change.Before.Count));
				if (change.After.Inventory != null && num2 > 0 && (NativeRules.IsAnchored(item) || !item.MayRemove() || item.MaxNumRemove() < num2))
				{
					throw Changed(change.Identifier);
				}
			}
			List<GameItem> list = (from c in changes
				where c.ChangesPosition
				select c.Item).ToList();
			if (AltPlacement)
			{
				Dictionary<GameItem, GameGridInventory> dictionary = changes.Where((Change c) => c.Before.Inventory != null && c.Before.Inventory != c.After.Inventory).ToDictionary((Change c) => c.Item, (Change c) => c.Before.Inventory);
				foreach (KeyValuePair<GameItem, GameGridInventory> item5 in dictionary)
				{
					if (FixedPlacementController.WouldNest(item5.Key, item5.Value) || FixedPlacementController.WouldNest(item5.Key, item5.Value, dictionary))
					{
						throw Occupied(item5.Key.identifier);
					}
				}
			}
			HashSet<(GameGridInventory, int, int)> hashSet = new HashSet<(GameGridInventory, int, int)>();
			array = changes;
			foreach (Change change2 in array)
			{
				if (!change2.ChangesPosition)
				{
					continue;
				}
				GameGridInventory inventory = change2.Before.Inventory;
				if (inventory == null)
				{
					continue;
				}
				GridShape shape = change2.Before.Shape;
				if ((inventory != change2.After.Inventory && (!GeneralHelper.MayPlayerInsertInto((GameInventory)(object)inventory) || !((GameInventory)inventory).MayHaveValidInventorySlot(change2.Item))) || !((GameInventory)inventory).CheckShapePlacement(change2.Item, shape, list))
				{
					throw Occupied(change2.Identifier);
				}
				for (int num3 = shape.minY; num3 < shape.minY + shape.globalHeight; num3++)
				{
					for (int num4 = shape.minX; num4 < shape.minX + shape.globalWidth; num4++)
					{
						if (shape.Get(num4, num3) != 0 && !hashSet.Add((inventory, num4, num3)))
						{
							throw Occupied(change2.Identifier);
						}
					}
				}
			}
			states = changes.ToDictionary((Change c) => c.Item, (Change c) => InstanceOrderNative.CaptureRaw(c.Item));
			AssertSide(undo: false);
			if (!eligible())
			{
				throw new InvalidOperationException("Insertion undo expired before commit.");
			}
			flag = true;
			Apply(undo: true);
			Verify(undo: true);
			if (!eligible())
			{
				throw new OperationCanceledException("Insertion undo expired during commit.");
			}
			goto end_IL_008a;
			IL_00c0:
			throw new InvalidOperationException("Insertion undo expired or a drag is active.");
			end_IL_008a:;
		}
		catch (Exception ex2)
		{
			if (flag)
			{
				try
				{
					Apply(undo: false);
					Verify(undo: false);
					text = "restored-verified";
				}
				catch (Exception ex3)
				{
					text = "failed";
					recovery = ex3;
					Invalidate();
				}
			}
			InvalidOperationException primary = new InvalidOperationException("Insertion undo rejected/failed; rollback=" + text, ex2);
			SortErrorRecord sortErrorRecord = new SortErrorRecord(preserve: false, 0, 0, "undo");
			sortErrorRecord.Stage = "undo-smart-insert";
			sortErrorRecord.Write(primary, null, recovery, !flag);
			if (ex2 is Rejected rejected)
			{
				ArrangeFeedback.UndoRejected(rejected.Chinese, rejected.English);
			}
			else
			{
				ArrangeFeedback.UndoRejected("未能撤销自动腾位，请查看日志。", "Could not undo automatic room-making; see the log.");
			}
			return;
		}
		ArrangeUndo.ForgetLatest();
		SmartArrangeMod.Invalidate();
		if (AltPlacement)
		{
			ArrangeFeedback.Notice("已撤销上一次强制放置。", "Last forced placement undone.");
		}
		else
		{
			ArrangeFeedback.Notice("已撤销上一次自动腾位。", "Last automatic room-making undone.");
		}
		void Apply(bool undo)
		{
			Change[] array2 = changes;
			foreach (Change change3 in array2)
			{
				GameItem item2 = change3.Item;
				if (item2.parentInventory != null && (object)item2.parentInventory != Expected(change3).Inventory)
				{
					if ((object)item2.parentInventory != change3.Before.Inventory && (object)item2.parentInventory != change3.After.Inventory)
					{
						throw Changed(change3.Identifier);
					}
					if (!item2.parentInventory.Expel(item2))
					{
						throw new InvalidOperationException("Undo detach rejected: " + change3.Identifier);
					}
				}
			}
			List<GameItem> list2 = new List<GameItem>();
			array2 = changes;
			foreach (Change obj in array2)
			{
				GameItem item3 = obj.Item;
				Pose pose = Expected(obj);
				if (pose.Shape != null && (item3.modifiedShape == null || UndoInventory.Geometry(item3.modifiedShape) != pose.Geometry))
				{
					item3.modifiedShape = pose.Shape.Clone();
				}
				if (item3.unitCount != pose.Count)
				{
					item3.unitCount = pose.Count;
					list2.Add(item3);
				}
			}
			array2 = changes;
			foreach (Change change4 in array2)
			{
				GameItem item4 = change4.Item;
				Pose pose2 = Expected(change4);
				GameGridInventory inventory2 = pose2.Inventory;
				if (inventory2 != null && (object)item4.parentInventory != inventory2)
				{
					if (item4.parentInventory != null || !((GameInventory)inventory2).CheckShapePlacement(item4, pose2.Shape, new List<GameItem>()))
					{
						throw Occupied(change4.Identifier);
					}
					if (undo)
					{
						SlotMarker val = ((GameInventory)inventory2).TryInventorySlot(item4, pose2.Count, pose2.Shape, item4.modifiedState);
						if (val == null || val.targetItem != null || val.numTransfer < pose2.Count)
						{
							throw Occupied(change4.Identifier);
						}
					}
					if (!((GameInventory)inventory2).UncheckedAccept(item4))
					{
						throw new InvalidOperationException("Undo attachment rejected: " + change4.Identifier);
					}
				}
			}
			foreach (GameItem item6 in list2)
			{
				item6.Validate();
				((GameItemFunc)item6).onChangeAmountItemFunc?.Invoke(item6);
				GameInventory parentInventory = item6.parentInventory;
				if (parentInventory != null)
				{
					SlotMarker incompleteItemInventorySlot = parentInventory.GetIncompleteItemInventorySlot(item6);
					((GameItemFunc)item6).onSlotChangeAmountItemFunc?.Invoke(item6, parentInventory, incompleteItemInventorySlot);
					((GameInventoryFunc)parentInventory).onSlotChangeAmountItemFunc?.Invoke(item6, parentInventory, incompleteItemInventorySlot);
				}
			}
			GameGridInventory[] array3 = scopes;
			foreach (GameGridInventory obj2 in array3)
			{
				((GameInventory)obj2).Validate();
				obj2.ForceRecomputeDynamicBackground();
			}
			Pose Expected(Change c)
			{
				if (!undo)
				{
					return c.After;
				}
				return c.Before;
			}
		}
		void AssertSide(bool undo)
		{
			Change[] array2 = changes;
			foreach (Change change3 in array2)
			{
				Pose pose = (undo ? change3.Before : change3.After);
				if (!change3.Identical || !pose.Matches(change3.Item) || (pose.Inventory != null && !((GameInventory)pose.Inventory).childItems.Contains(change3.Item)))
				{
					throw Changed(change3.Identifier);
				}
			}
		}
		static Rejected Changed(string id)
		{
			return new Rejected("撤销未完成：本次腾位涉及的物品已变动。", "Undo unavailable: an item involved in room-making changed.", id);
		}
		static Rejected Occupied(string id)
		{
			return new Rejected("撤销未完成：物品原位已被占用或不可放置。", "Undo unavailable: an original slot is occupied or no longer accepts the item.", id);
		}
		void Verify(bool undo)
		{
			Change[] array2 = changes;
			foreach (Change change3 in array2)
			{
				GameInventory parentInventory = change3.Item.parentInventory;
				GameGridInventory val = (GameGridInventory)(object)((parentInventory is GameGridInventory) ? parentInventory : null);
				if (val != null && !((GameInventory)val).CheckInventorySlotStillValid(change3.Item, change3.Item.modifiedShape, change3.Item.modifiedState))
				{
					throw new InvalidOperationException("Undo native slot/state rejected: " + change3.Identifier);
				}
			}
			AssertSide(undo);
			GameGridInventory[] array3 = scopes;
			foreach (GameGridInventory grid in array3)
			{
				if (UndoInventory.Geometry(grid.inventoryShape) != _grids[grid])
				{
					throw new InvalidOperationException("Undo changed container geometry.");
				}
				int num5 = untouched.Count(((GameGridInventory Inventory, UndoInventory.Entry Entry) p) => p.Inventory == grid) + changes.Count((Change c) => (undo ? c.Before : c.After).Inventory == grid);
				if (((GameInventory)grid).childItems.Count != num5)
				{
					throw new InvalidOperationException("Undo changed unrelated container membership.");
				}
			}
			(GameGridInventory, UndoInventory.Entry)[] array4 = untouched;
			for (int i = 0; i < array4.Length; i++)
			{
				(GameGridInventory, UndoInventory.Entry) tuple = array4[i];
				if ((object)tuple.Item2.Item.parentInventory != tuple.Item1 || !((GameInventory)tuple.Item1).childItems.Contains(tuple.Item2.Item) || tuple.Item2.Item.unitCount != tuple.Item2.Count || UndoInventory.Geometry(tuple.Item2.Item.modifiedShape) != tuple.Item2.Geometry)
				{
					throw new InvalidOperationException("Undo changed unrelated item.");
				}
			}
			array2 = changes;
			for (int i = 0; i < array2.Length; i++)
			{
				GameItem item2 = array2[i].Item;
				CapturedNativeState other = InstanceOrderNative.CaptureRaw(item2);
				if (!states[item2].SameContent(other))
				{
					throw new InvalidOperationException("Undo callback changed item content: " + item2.identifier);
				}
			}
			AssertSide(undo);
		}
	}
}
