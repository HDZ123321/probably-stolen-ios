using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class ArrangeUndo
{
	internal sealed class Group
	{
		internal readonly List<UndoInventory> Inventories = new List<UndoInventory>();

		internal InsertUndo? Insertion;

		internal bool Valid = true;

		internal int Count => Insertion?.Count ?? Inventories.Sum((UndoInventory x) => x.Count);

		internal bool Contains(GameGridInventory inventory)
		{
			if (Insertion == null)
			{
				return Inventories.Any((UndoInventory i) => i.Inventory == inventory);
			}
			return Insertion.Inventories.Contains(inventory);
		}
	}

	private static readonly FieldInfo? NativeStore = AccessTools.Field(typeof(InventorySortHelper), "undoSnapshots");

	private static Group? _latest;

	private static long _epoch;

	internal static bool NativeSorting;

	internal static long Epoch => _epoch;

	internal static bool Running { get; private set; }

	internal static int RetainedItems => _latest?.Count ?? 0;

	internal static bool BlocksNewSort
	{
		get
		{
			if (!Running && !NativeSorting)
			{
				return OpenInventoryBatch.PendingCount > 0;
			}
			return true;
		}
	}

	private static void ForgetNative(GameGridInventory inventory)
	{
		((NativeStore?.GetValue(null) as Dictionary<GameGridInventory, List<(GameItem, GridShape)>>) ?? throw new InvalidOperationException("Native undo store type changed.")).Remove(inventory);
	}

	internal static void Clear()
	{
		_epoch++;
		ForgetLatest();
	}

	private static void Remove(Group group)
	{
		group.Valid = false;
		if (_latest == group)
		{
			_latest = null;
		}
		group.Inventories.Clear();
		group.Insertion = null;
	}

	internal static void ForgetLatest()
	{
		Group latest = _latest;
		if (latest != null)
		{
			Remove(latest);
		}
	}

	internal static void Remember(UndoInventory? snapshot, Group? batch = null)
	{
		if (snapshot == null)
		{
			return;
		}
		ForgetNative(snapshot.Inventory);
		if (!StartupCompatibility.Available(CompatFeature.Undo))
		{
			return;
		}
		Group obj = batch ?? new Group();
		if (obj.Valid)
		{
			if (_latest != obj)
			{
				ForgetLatest();
			}
			obj.Inventories.Add(snapshot);
			_latest = obj;
			if (obj.Count > 8192)
			{
				Remove(obj);
			}
		}
	}

	internal static void RememberRoutedArrangement(UndoInventory? snapshot, Group batch, InsertUndo insertion)
	{
		if (snapshot != null && (_latest?.Insertion != insertion || !insertion.FollowRoutedArrangement(snapshot)) && (_latest?.Insertion == null || _latest.Insertion == insertion))
		{
			Remember(snapshot, batch);
		}
	}

	internal static void RememberInsertion(InsertUndo insertion, bool throwOnFailure = false)
	{
		try
		{
			if (!StartupCompatibility.Available(CompatFeature.Undo))
			{
				throw new InvalidOperationException("Undo compatibility is unavailable.");
			}
			foreach (GameGridInventory inventory in insertion.Inventories)
			{
				ForgetNative(inventory);
			}
			if (_latest?.Insertion != insertion)
			{
				ForgetLatest();
				_latest = new Group
				{
					Insertion = insertion
				};
			}
		}
		catch (Exception exception)
		{
			if (throwOnFailure)
			{
				throw;
			}
			ForgetLatest();
			SortErrorRecord.External("smart-insert-undo-publish", exception);
		}
	}

	internal static void Discard(GameGridInventory inventory)
	{
		Group? latest = _latest;
		if (latest != null && latest.Contains(inventory))
		{
			ForgetLatest();
		}
		ForgetNative(inventory);
	}

	internal static bool Route(GameGridInventory inventory, out bool available)
	{
		int num;
		if (SmartArrangeMod.Lifecycle.Enabled)
		{
			Group? latest = _latest;
			if (latest != null && latest.Contains(inventory))
			{
				num = (CanStart(_latest) ? 1 : 0);
				goto IL_002e;
			}
		}
		num = 0;
		goto IL_002e;
		IL_002e:
		available = (byte)num != 0;
		if (SmartArrangeMod.Lifecycle.Enabled)
		{
			return StartupCompatibility.Available(CompatFeature.Undo);
		}
		return false;
	}

	private static bool CanStart(Group? g)
	{
		if (g != null && g.Valid && g.Count > 0)
		{
			InsertUndo? insertion = g.Insertion;
			if ((insertion == null || !insertion.Invalid) && !BlocksNewSort && !SmartArrangeMod.Busy)
			{
				return SmartInsertController.PendingCount == 0;
			}
		}
		return false;
	}

	internal static bool StartLatest()
	{
		if (!StartupCompatibility.Use(CompatFeature.Undo))
		{
			CompatibilityMessages.Show(CompatFeature.Undo);
			return false;
		}
		return StartGroup(_latest);
	}

	internal static bool Start(GameGridInventory inventory)
	{
		Group? latest = _latest;
		if (latest != null && latest.Contains(inventory))
		{
			return StartGroup(_latest);
		}
		return false;
	}

	private static bool StartGroup(Group? group)
	{
		NativeIdentity.AssertMainThread();
		if (!StartupCompatibility.Available(CompatFeature.Undo) || !SmartArrangeMod.Lifecycle.Enabled || group == null || !CanStart(group))
		{
			return false;
		}
		PostInsertArrange.PrioritizePlayer();
		Running = true;
		long epoch = _epoch;
		try
		{
			GameWork.StartCoroutine(Execute(group, epoch), delegate
			{
				Running = false;
			});
			return true;
		}
		catch (Exception exception)
		{
			Running = false;
			SortErrorRecord.External("undo-start", exception);
			return false;
		}
	}

	private static IEnumerator Execute(Group group, long epoch)
	{
		InsertUndo insertion = group.Insertion;
		if (insertion != null)
		{
			try
			{
				insertion.Execute(() => epoch == _epoch && group.Valid && SmartArrangeMod.Lifecycle.Enabled);
				yield break;
			}
			finally
			{
				Running = false;
			}
		}
		bool staged = false;
		string rollback = "not-attempted";
		Exception recovery = null;
		UndoInventory[] inventories = group.Inventories.ToArray();
		try
		{
			CaptureFrameBudget budget = new CaptureFrameBudget();
			using IEnumerator<int> steps = Checks().GetEnumerator();
			bool done = false;
			while (!done)
			{
				Exception ex = null;
				try
				{
					if (epoch != _epoch || !group.Valid || !SmartArrangeMod.Lifecycle.Enabled)
					{
						throw new OperationCanceledException("Undo lifecycle changed.");
					}
					double previousFrameMs = (double)Time.unscaledDeltaTime * 1000.0;
					ItemMouseDragHandler current = ItemMouseDragHandler.current;
					if (budget.BeginFrame(previousFrameMs, current != null && current.IsDraggingItem, MInput.mouseScrollDelta.y != 0f))
					{
						do
						{
							done = !steps.MoveNext();
						}
						while (!done && budget.CanContinue());
						budget.EndFrame();
					}
				}
				catch (Exception ex2)
				{
					ex = ex2;
				}
				if (ex != null)
				{
					Report(ex);
					yield break;
				}
				if (!done)
				{
					yield return null;
				}
			}
			Dictionary<GameItem, CapturedNativeState> dictionary = null;
			try
			{
				if (epoch != _epoch || !group.Valid || !SmartArrangeMod.Lifecycle.Enabled)
				{
					throw new OperationCanceledException("Undo lifecycle changed.");
				}
				UndoInventory[] array = inventories;
				for (int num = 0; num < array.Length; num++)
				{
					array[num].AssertCurrent();
				}
				dictionary = inventories.SelectMany((UndoInventory i) => i.After).ToDictionary((UndoInventory.Entry e) => e.Item, (UndoInventory.Entry e) => InstanceOrderNative.CaptureRaw(e.Item));
				staged = true;
				array = inventories;
				for (int num = 0; num < array.Length; num++)
				{
					array[num].Stage(undo: true);
				}
				array = inventories;
				for (int num = 0; num < array.Length; num++)
				{
					array[num].CheckSlots();
				}
				array = inventories;
				for (int num = 0; num < array.Length; num++)
				{
					array[num].Refresh();
				}
				array = inventories;
				for (int num = 0; num < array.Length; num++)
				{
					array[num].AssertResult(undone: true);
				}
				foreach (KeyValuePair<GameItem, CapturedNativeState> item in dictionary)
				{
					if (!item.Value.SameValues(InstanceOrderNative.CaptureRaw(item.Key)))
					{
						throw new InvalidOperationException("Undo callbacks changed item state: " + item.Key.identifier);
					}
				}
				SmartArrangeMod.Invalidate();
				Remove(group);
				ArrangeFeedback.Notice("已撤销上一次整理。", "Last arrangement undone.");
				MonoLog.Msg($"Smart arrange undo: restoredInventories={inventories.Length}, searchNotRun=True, stateRewound=False.");
			}
			catch (Exception ex3)
			{
				if (staged)
				{
					try
					{
						UndoInventory[] array = inventories;
						for (int num = 0; num < array.Length; num++)
						{
							array[num].Stage(undo: false);
						}
						array = inventories;
						for (int num = 0; num < array.Length; num++)
						{
							array[num].Refresh();
						}
						array = inventories;
						for (int num = 0; num < array.Length; num++)
						{
							array[num].AssertResult(undone: false);
						}
						if (dictionary != null && dictionary.Any((KeyValuePair<GameItem, CapturedNativeState> pair) => !pair.Value.SameValues(InstanceOrderNative.CaptureRaw(pair.Key))))
						{
							throw new InvalidOperationException("Undo recovery restored layout but native callback state differs; no saved item state was written.");
						}
						rollback = "restored-verified";
					}
					catch (Exception ex4)
					{
						rollback = "failed";
						recovery = ex4;
					}
				}
				Report(ex3);
			}
		}
		finally
		{
			Running = false;
		}
		IEnumerable<int> Checks()
		{
			UndoInventory[] array2 = inventories;
			foreach (UndoInventory undoInventory in array2)
			{
				foreach (int item2 in undoInventory.Precheck())
				{
					yield return item2;
				}
			}
		}
		void Report(Exception innerException)
		{
			Remove(group);
			InvalidOperationException primary = new InvalidOperationException("Undo rejected/failed; rollback=" + rollback, innerException);
			SortErrorRecord sortErrorRecord = new SortErrorRecord(preserve: false, 0, 0, "undo");
			sortErrorRecord.Stage = "undo";
			sortErrorRecord.Write(primary, null, recovery);
			ArrangeFeedback.Notice("本次撤销未完成，请查看日志。", "Undo did not complete; see the log.");
		}
	}
}
