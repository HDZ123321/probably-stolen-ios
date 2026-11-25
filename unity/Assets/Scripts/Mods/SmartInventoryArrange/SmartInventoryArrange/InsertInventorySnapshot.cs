using System;
using System.Collections.Generic;
using System.Linq;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

internal sealed class InsertInventorySnapshot
{
	internal readonly GameGridInventory Inventory;

	internal readonly List<UndoInventory.Entry> Entries = new List<UndoInventory.Entry>();

	private Dictionary<GameItem, CapturedNativeState> _states = new Dictionary<GameItem, CapturedNativeState>();

	private readonly string _geometry;

	private readonly GameItem[] _members;

	internal InsertInventorySnapshot(GameGridInventory inventory)
	{
		Inventory = inventory;
		_geometry = UndoInventory.Geometry(inventory.inventoryShape);
		_members = ((GameInventory)inventory).childItems.ToArray();
	}

	internal IEnumerable<int> Capture(bool confirm = true)
	{
		GameItem[] members = _members;
		foreach (GameItem val in members)
		{
			Entries.Add(ReadEntry(val));
			_states.Add(val, InstanceOrderNative.CaptureRaw(val));
			yield return 0;
		}
		if (confirm)
		{
			AssertOriginal("capture-inventory", allowTemperatureRebase: true);
		}
	}

	private static UndoInventory.Entry ReadEntry(GameItem item)
	{
		return new UndoInventory.Entry(item, item.identifier, item.uniqueId, item.unitCount, NativeRules.IsAnchored(item), string.Join("\u001f", (item.itemTypes ?? new List<string>()).OrderBy<string, string>((string t) => t, StringComparer.Ordinal)), item.modifiedShape.Clone(), UndoInventory.Geometry(item.modifiedShape));
	}

	private InsertInventorySnapshot(GameGridInventory inventory, string geometry, List<GameItem> members, IReadOnlyDictionary<GameItem, UndoInventory.Entry> oldEntries, Dictionary<GameItem, CapturedNativeState> exactStates)
	{
		Inventory = inventory;
		_geometry = geometry;
		_members = Array.Empty<GameItem>();
		foreach (GameItem member in members)
		{
			string text = UndoInventory.Geometry(member.modifiedShape);
			Entries.Add((oldEntries.TryGetValue(member, out UndoInventory.Entry value) && value.Geometry == text) ? value with
			{
				Count = member.unitCount
			} : ReadEntry(member));
			_states.Add(member, exactStates.TryGetValue(member, out CapturedNativeState value2) ? value2 : InstanceOrderNative.CaptureRaw(member));
		}
	}

	internal InsertInventorySnapshot VerifiedAfter(List<GameItem> members, IReadOnlyDictionary<GameItem, UndoInventory.Entry> old, Dictionary<GameItem, CapturedNativeState> exactStates)
	{
		return new InsertInventorySnapshot(Inventory, _geometry, members, old, exactStates);
	}

	internal InsertInventorySnapshot? AfterArrangement(UndoInventory arranged)
	{
		Dictionary<GameItem, UndoInventory.Entry> before = arranged.Before.ToDictionary((UndoInventory.Entry e) => e.Item);
		if (before.Count != Entries.Count || Entries.Any((UndoInventory.Entry e) => !before.TryGetValue(e.Item, out var value) || e.Geometry != value.Geometry || e.Count != value.Count || e.Identifier != value.Identifier || e.UniqueId != value.UniqueId || e.Anchored != value.Anchored || e.Types != value.Types) || UndoInventory.Geometry(Inventory.inventoryShape) != _geometry)
		{
			return null;
		}
		InsertInventorySnapshot after = new InsertInventorySnapshot(Inventory);
		foreach (int item in after.Capture(confirm: false))
		{
			_ = item;
		}
		if (after.Entries.Count != before.Count || after.Entries.Any((UndoInventory.Entry e) => !_states.TryGetValue(e.Item, out CapturedNativeState value) || (!value.SameValues(after._states[e.Item]) && !TemperatureDriftGuard.IsTemperatureOnly(value.Snapshot, after._states[e.Item].Snapshot))))
		{
			return null;
		}
		return after;
	}

	internal void AppendFailureFingerprint(InsertFailureFingerprint content)
	{
		content.Add(NativeIdentity.Of(Inventory).ToInt64());
		content.Add(_geometry);
		content.Add(Entries.Count);
		foreach (UndoInventory.Entry entry in Entries)
		{
			content.Add(NativeIdentity.Of(entry.Item).ToInt64());
			content.Add(entry.Identifier);
			content.Add(entry.UniqueId);
			content.Add(entry.Count);
			content.Add(entry.Anchored);
			content.Add(entry.Types);
			content.Add(entry.Geometry);
			content.Add(_states[entry.Item].Snapshot.Fingerprint);
		}
	}

	internal void AssertOriginal(string stage = "original", bool allowTemperatureRebase = false)
	{
		Dictionary<GameItem, CapturedNativeState> dictionary = ReadCurrent(stage);
		KeyValuePair<GameItem, CapturedNativeState>[] array = dictionary.Where((KeyValuePair<GameItem, CapturedNativeState> p) => !_states[p.Key].SameValues(p.Value)).ToArray();
		if (array.Length == 0)
		{
			return;
		}
		if (!allowTemperatureRebase || array.Any((KeyValuePair<GameItem, CapturedNativeState> p) => !TemperatureDriftGuard.IsTemperatureOnly(_states[p.Key].Snapshot, p.Value.Snapshot)))
		{
			throw StateChanged(stage, _states, dictionary);
		}
		foreach (UndoInventory.Entry entry in Entries)
		{
			if (!ExpandedStorageHost.Is(entry.Item) && !((GameInventory)Inventory).CheckInventorySlotStillValid(entry.Item, entry.Item.modifiedShape, entry.Item.modifiedState))
			{
				throw Changed(stage, entry, "native-slot", "valid", "rejected");
			}
		}
		Dictionary<GameItem, CapturedNativeState> confirmed = ReadCurrent(stage + "-confirm");
		if (dictionary.Any((KeyValuePair<GameItem, CapturedNativeState> p) => !p.Value.SameValues(confirmed[p.Key])))
		{
			throw StateChanged(stage + "-confirm", dictionary, confirmed);
		}
		string text = string.Join(" || ", array.Select((KeyValuePair<GameItem, CapturedNativeState> p) => "item=" + p.Key.identifier + ":" + p.Key.uniqueId + " " + string.Join(" | ", TemperatureDriftGuard.Differences(_states[p.Key].Snapshot, p.Value.Snapshot))));
		_states = confirmed;
		MonoLog.Msg($"Smart insert state delta: stage={stage}, inventory={NativeIdentity.Of(Inventory)}, decision=temperature-only-rebase, changedItems={array.Length}, {text}");
	}

	private Dictionary<GameItem, CapturedNativeState> ReadCurrent(string stage)
	{
		if (UndoInventory.Geometry(Inventory.inventoryShape) != _geometry)
		{
			throw Changed(stage, null, "container-geometry", _geometry, UndoInventory.Geometry(Inventory.inventoryShape));
		}
		if (((GameInventory)Inventory).childItems.Count != Entries.Count)
		{
			throw Changed(stage, null, "membership-count", Entries.Count, ((GameInventory)Inventory).childItems.Count);
		}
		HashSet<GameItem> hashSet = new HashSet<GameItem>(((GameInventory)Inventory).childItems);
		Dictionary<GameItem, CapturedNativeState> dictionary = new Dictionary<GameItem, CapturedNativeState>();
		foreach (UndoInventory.Entry entry in Entries)
		{
			if (!hashSet.Remove(entry.Item))
			{
				throw Changed(stage, entry, "membership", "present once", "missing or duplicated");
			}
			if ((object)entry.Item.parentInventory != Inventory)
			{
				throw Changed(stage, entry, "parent", NativeIdentity.Of(Inventory), NativeIdentity.Of(entry.Item.parentInventory));
			}
			if (entry.Item.identifier != entry.Identifier)
			{
				throw Changed(stage, entry, "identifier", entry.Identifier, entry.Item.identifier);
			}
			if (entry.Item.uniqueId != entry.UniqueId)
			{
				throw Changed(stage, entry, "uniqueId", entry.UniqueId, entry.Item.uniqueId);
			}
			if (entry.Item.unitCount != entry.Count)
			{
				throw Changed(stage, entry, "count", entry.Count, entry.Item.unitCount);
			}
			if (NativeRules.IsAnchored(entry.Item) != entry.Anchored)
			{
				throw Changed(stage, entry, "anchored", entry.Anchored, NativeRules.IsAnchored(entry.Item));
			}
			string text = string.Join("\u001f", (entry.Item.itemTypes ?? new List<string>()).OrderBy<string, string>((string t) => t, StringComparer.Ordinal));
			if (text != entry.Types)
			{
				throw Changed(stage, entry, "categories", entry.Types, text);
			}
			string text2 = UndoInventory.Geometry(entry.Item.modifiedShape);
			if (text2 != entry.Geometry)
			{
				throw Changed(stage, entry, "pose", entry.Geometry, text2);
			}
			dictionary.Add(entry.Item, InstanceOrderNative.CaptureRaw(entry.Item));
		}
		return dictionary;
	}

	private OperationCanceledException Changed(string stage, UndoInventory.Entry? entry, string field, object expected, object actual)
	{
		return new OperationCanceledException(string.Format("Insert snapshot rejected: stage={0}, inventory={1}, item={2}:{3}, field={4}, expected={5}, actual={6}.", stage, NativeIdentity.Of(Inventory), entry?.Identifier ?? "<container>", entry?.UniqueId, field, expected, actual));
	}

	private OperationCanceledException StateChanged(string stage, IReadOnlyDictionary<GameItem, CapturedNativeState> before, IReadOnlyDictionary<GameItem, CapturedNativeState> after)
	{
		return new OperationCanceledException($"Insert snapshot rejected: stage={stage}, inventory={NativeIdentity.Of(Inventory)}, field=state; " + string.Join(" || ", from p in after
			where !before[p.Key].SameValues(p.Value)
			select "item=" + p.Key.identifier + ":" + p.Key.uniqueId + " " + string.Join(" | ", TemperatureDriftGuard.Differences(before[p.Key].Snapshot, p.Value.Snapshot))));
	}

	internal CapturedNativeState AssertContent(UndoInventory.Entry entry, int count)
	{
		if (entry.Item.identifier == entry.Identifier && entry.Item.uniqueId == entry.UniqueId && entry.Item.unitCount == count && NativeRules.IsAnchored(entry.Item) == entry.Anchored && string.Join("\u001f", (entry.Item.itemTypes ?? new List<string>()).OrderBy<string, string>((string t) => t, StringComparer.Ordinal)) == entry.Types)
		{
			CapturedNativeState capturedNativeState = InstanceOrderNative.CaptureRaw(entry.Item);
			if (_states[entry.Item].SameContent(capturedNativeState))
			{
				return capturedNativeState;
			}
		}
		throw new InvalidOperationException("Insertion changed native identity/count/content: " + entry.Identifier);
	}

	internal void AssertGeometry()
	{
		if (UndoInventory.Geometry(Inventory.inventoryShape) != _geometry)
		{
			throw new InvalidOperationException("Insertion changed container shape.");
		}
	}
}
