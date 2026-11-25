using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SmartInventoryArrange;

internal sealed class UndoInventory
{
	internal sealed record Entry(GameItem Item, string Identifier, int UniqueId, int Count, bool Anchored, string Types, GridShape Shape, string Geometry);

	private readonly string _container;

	private readonly Dictionary<GameItem, Entry> _before;

	private readonly Dictionary<GameItem, Entry> _after;

	internal GameGridInventory Inventory { get; }

	internal Entry[] Before { get; }

	internal Entry[] After { get; }

	internal int Count => After.Length;

	private UndoInventory(GameGridInventory inventory, Entry[] before, Entry[] after, string container)
	{
		Inventory = inventory;
		Before = before;
		After = after;
		_container = container;
		_before = before.ToDictionary((Entry e) => e.Item);
		_after = after.ToDictionary((Entry e) => e.Item);
	}

	internal static string Geometry(GridShape shape)
	{
		StringBuilder stringBuilder = new StringBuilder().Append(shape.minX).Append(',').Append(shape.minY)
			.Append(',')
			.Append(shape.orientation)
			.Append(',')
			.Append(shape.flipped)
			.Append(',')
			.Append(shape.width)
			.Append(',')
			.Append(shape.height)
			.Append(':');
		for (int i = 0; i < shape.globalHeight; i++)
		{
			for (int j = 0; j < shape.globalWidth; j++)
			{
				stringBuilder.Append((int)shape.Get(shape.minX + j, shape.minY + i)).Append(',');
			}
		}
		return stringBuilder.ToString();
	}

	private static string Types(GameItem item)
	{
		return string.Join("\u001f", (item.itemTypes ?? new List<string>()).OrderBy<string, string>((string x) => x, StringComparer.Ordinal));
	}

	internal static Entry[] Capture(GameGridInventory inventory)
	{
		NativeIdentity.AssertMainThread();
		return ((GameInventory)inventory).childItems.Select(delegate(GameItem item)
		{
			if (item == null || item.modifiedShape == null)
			{
				throw new InvalidOperationException("Undo snapshot: missing item/shape.");
			}
			return new Entry(item, item.identifier, item.uniqueId, item.unitCount, NativeRules.IsAnchored(item), Types(item), item.modifiedShape.Clone(), Geometry(item.modifiedShape));
		}).ToArray();
	}

	internal static UndoInventory? Finish(GameGridInventory inventory, Entry[] before)
	{
		Entry[] array = Capture(inventory);
		Dictionary<GameItem, Entry> map = array.ToDictionary((Entry e) => e.Item);
		if (before.Length != array.Length || before.Any((Entry a) => !map.ContainsKey(a.Item)))
		{
			throw new InvalidOperationException("Undo snapshot membership changed during arrangement.");
		}
		if (before.Any(delegate(Entry a)
		{
			Entry entry = map[a.Item];
			return a.Identifier != entry.Identifier || a.UniqueId != entry.UniqueId || a.Count != entry.Count || a.Anchored != entry.Anchored || a.Types != entry.Types;
		}))
		{
			throw new InvalidOperationException("Undo snapshot identity/count/lock/type changed during arrangement.");
		}
		if (before.All((Entry a) => map[a.Item].Geometry == a.Geometry))
		{
			return null;
		}
		return new UndoInventory(inventory, before, array, Geometry(inventory.inventoryShape));
	}

	internal static UndoInventory? FromTransaction(GameGridInventory inventory, IReadOnlyList<(GameItem item, GridShape shape)> originals)
	{
		Entry[] before = originals.Select<(GameItem, GridShape), Entry>(((GameItem item, GridShape shape) o) => new Entry(o.item, o.item.identifier, o.item.uniqueId, o.item.unitCount, NativeRules.IsAnchored(o.item), Types(o.item), o.shape, Geometry(o.shape))).ToArray();
		return Finish(inventory, before);
	}

	internal void AssertCurrent()
	{
		if (Geometry(Inventory.inventoryShape) != _container || ((GameInventory)Inventory).childItems.Count != After.Length)
		{
			throw new InvalidOperationException("Undo rejected: container geometry or membership changed.");
		}
		HashSet<GameItem> hashSet = new HashSet<GameItem>(((GameInventory)Inventory).childItems);
		Entry[] after = After;
		foreach (Entry entry in after)
		{
			if (!hashSet.Remove(entry.Item) || (object)entry.Item.parentInventory != Inventory || entry.Item.identifier != entry.Identifier || entry.Item.uniqueId != entry.UniqueId || entry.Item.unitCount != entry.Count || entry.Item.modifiedShape == null || Geometry(entry.Item.modifiedShape) != entry.Geometry || NativeRules.IsAnchored(entry.Item) != entry.Anchored || Types(entry.Item) != entry.Types)
			{
				throw new InvalidOperationException("Undo rejected: item membership, pose, count, lock or type changed: " + entry.Identifier);
			}
		}
		if (!InventorySortHelper.CanSort(Inventory))
		{
			throw new InvalidOperationException("Undo rejected: native inventory eligibility changed.");
		}
	}

	internal IEnumerable<int> Precheck()
	{
		AssertCurrent();
		Entry[] array = Before.Where((Entry b) => _after[b.Item].Geometry != b.Geometry).ToArray();
		List<GameItem> ignored = array.Select((Entry x) => x.Item).ToList();
		Entry[] array2 = array;
		foreach (Entry entry in array2)
		{
			if (ExpandedStorageHost.Is(entry.Item) || NativeRules.IsAnchored(entry.Item) || !entry.Item.MayRemove() || entry.Item.MaxNumRemove() < entry.Item.unitCount || !((GameInventory)Inventory).CheckShapePlacement(entry.Item, entry.Shape, ignored))
			{
				throw new InvalidOperationException("Undo rejected by native target/movement validation: " + entry.Identifier);
			}
			yield return 0;
		}
	}

	internal void Stage(bool undo)
	{
		Entry[] array = (undo ? Before : After);
		foreach (Entry entry in array)
		{
			Entry entry2 = (undo ? _after : _before)[entry.Item];
			if (entry.Geometry != entry2.Geometry)
			{
				entry.Item.modifiedShape = entry.Shape.Clone();
			}
		}
	}

	internal void CheckSlots()
	{
		Entry[] after = After;
		foreach (Entry entry in after)
		{
			if (!ExpandedStorageHost.Is(entry.Item) && !((GameInventory)Inventory).CheckInventorySlotStillValid(entry.Item, entry.Item.modifiedShape, entry.Item.state))
			{
				throw new InvalidOperationException("Undo native slot/state validation rejected " + entry.Identifier);
			}
		}
	}

	internal void Refresh()
	{
		((GameInventory)Inventory).Validate();
		Inventory.ForceRecomputeDynamicBackground();
	}

	internal void AssertResult(bool undone)
	{
		if (Geometry(Inventory.inventoryShape) != _container || ((GameInventory)Inventory).childItems.Count != After.Length)
		{
			throw new InvalidOperationException("Undo verification: container changed.");
		}
		HashSet<GameItem> hashSet = new HashSet<GameItem>(((GameInventory)Inventory).childItems);
		Entry[] array = (undone ? Before : After);
		foreach (Entry entry in array)
		{
			if (!hashSet.Remove(entry.Item) || (object)entry.Item.parentInventory != Inventory || entry.Item.identifier != entry.Identifier || entry.Item.uniqueId != entry.UniqueId || entry.Item.unitCount != entry.Count || Geometry(entry.Item.modifiedShape) != entry.Geometry || NativeRules.IsAnchored(entry.Item) != entry.Anchored || Types(entry.Item) != entry.Types)
			{
				throw new InvalidOperationException("Undo verification: item changed: " + entry.Identifier);
			}
		}
	}
}
