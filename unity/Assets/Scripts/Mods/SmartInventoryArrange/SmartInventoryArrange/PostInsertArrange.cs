using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SmartInventoryArrange.Core;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class PostInsertArrange
{
	private sealed record Pending(GameGridInventory Grid, GameItem? Owner, long Generation, double Ready, double Expires, bool WaitingForClose = false, InsertUndo? RouteUndo = null);

	internal sealed class Gesture
	{
		internal readonly HashSet<IntPtr> Items = new HashSet<IntPtr>();

		internal readonly Dictionary<IntPtr, GameGridInventory> Accepted = new Dictionary<IntPtr, GameGridInventory>();

		internal readonly long Generation = SmartArrangeMod.Lifecycle.Generation;

		internal bool RoomMaking;
	}

	internal sealed class Job
	{
		internal readonly GameGridInventory Grid;

		internal readonly GameItem? Owner;

		internal readonly long Generation;

		internal readonly InsertUndo? RouteUndo;

		internal readonly bool Preserve = SettingsRuntime.ShortcutPreserve;

		internal readonly bool Keep = SmartArrangeMod.ShouldKeepContainers(SettingsRuntime.ShortcutPreserve);

		internal readonly GlobalArrangeController Search = new GlobalArrangeController();

		private readonly CancellationTokenSource _superseded = new CancellationTokenSource();

		internal Task? Worker;

		internal bool Cancelled;

		internal bool Finished;

		internal bool WaitRequested;

		internal bool ResumeAfterRouting;

		internal ArrangeOutcome Outcome;

		internal CancellationToken StopToken => _superseded.Token;

		internal Job(GameGridInventory grid, GameItem? owner, long generation, InsertUndo? routeUndo = null)
		{
			Grid = grid;
			Owner = owner;
			Generation = generation;
			RouteUndo = routeUndo;
		}

		internal void Cancel()
		{
			if (!Cancelled)
			{
				Cancelled = true;
				_superseded.Cancel();
			}
		}

		internal void DisposeCompleted()
		{
			Search.Dispose();
			_superseded.Dispose();
		}
	}

	internal sealed record Acceptance(Gesture Gesture, GameItem Item, GameInventory? Source, int Before, GameGridInventory Grid, GameItem? Receiver, int ReceiverBefore);

	private const double QuietSeconds = 0.4;

	private const double MaxWaitSeconds = 15.0;

	private const int MaxPending = 32;

	private static readonly Dictionary<IntPtr, Pending> Queue = new Dictionary<IntPtr, Pending>();

	[ThreadStatic]
	private static Gesture? _gesture;

	private static Job? _active;

	private static double _lastDeposit;

	private static int _applied;

	private static ArrangeUndo.Group? _undoGroup;

	internal static bool Applying { get; set; }

	internal static int PendingCount => Queue.Count;

	internal static bool Active => _active != null;

	private static bool HasScope => PostInsertScopes.Any;

	internal static bool Observing
	{
		get
		{
			if (SettingsRuntime.ArrangeAfterInsert && HasScope && SmartArrangeMod.Lifecycle.Enabled)
			{
				UnifiedSettingsGui? gui = SettingsRuntime.Gui;
				if (gui == null)
				{
					return true;
				}
				return !gui.Model.IsOpen;
			}
			return false;
		}
	}

	private static bool Idle
	{
		get
		{
			if (Application.isFocused)
			{
				UnifiedSettingsGui? gui = SettingsRuntime.Gui;
				if (gui == null || !gui.Model.IsOpen)
				{
					ItemMouseDragHandler current = ItemMouseDragHandler.current;
					if (current == null || !current.IsDraggingItem)
					{
						ItemMultiSelectHandler current2 = ItemMultiSelectHandler.current;
						if ((current2 == null || !current2.IsGroupDragging) && !SmartArrangeMod.Busy && !ArrangeUndo.Running && !ArrangeUndo.NativeSorting && SmartInsertController.PendingCount == 0)
						{
							return OpenInventoryBatch.PendingCount == 0;
						}
					}
				}
			}
			return false;
		}
	}

	private static bool AllowsScope(GameGridInventory grid)
	{
		return PostInsertScopes.Allows(grid);
	}

	internal static Gesture? Begin(GameItem? item)
	{
		if (!Observing || _gesture != null || item == null)
		{
			return null;
		}
		try
		{
			Gesture obj = new Gesture
			{
				Items = { NativeIdentity.Of(item) }
			};
			_gesture = obj;
			return obj;
		}
		catch (Exception exception)
		{
			SortErrorRecord.External("post-insert-gesture-start", exception, warning: true);
			return null;
		}
	}

	internal static Gesture? BeginGroup(IEnumerable items)
	{
		if (!Observing || _gesture != null)
		{
			return null;
		}
		try
		{
			Gesture gesture = new Gesture();
			foreach (object item in items)
			{
				GameItem val = (GameItem)((item is GameItem) ? item : null);
				if (val != null)
				{
					gesture.Items.Add(NativeIdentity.Of(val));
				}
			}
			return (gesture.Items.Count == 0) ? null : (_gesture = gesture);
		}
		catch (Exception exception)
		{
			SortErrorRecord.External("post-insert-group-start", exception, warning: true);
			return null;
		}
	}

	internal static void Finish(Gesture? gesture, bool success)
	{
		if (gesture != null && gesture == _gesture)
		{
			_gesture = null;
			if (success && !gesture.RoomMaking && Observing && SmartArrangeMod.Lifecycle.IsCurrent(gesture.Generation))
			{
				EnqueueReceived(gesture.Accepted, gesture.Generation);
			}
		}
	}

	internal static void RoutedReceipt(GameGridInventory grid, long generation, InsertUndo? undo = null)
	{
		if (Observing && SmartArrangeMod.Lifecycle.IsCurrent(generation))
		{
			if (_active?.Grid == grid)
			{
				_active.Cancel();
			}
			EnqueueReceived(new KeyValuePair<IntPtr, GameGridInventory>[1]
			{
				new KeyValuePair<IntPtr, GameGridInventory>(NativeIdentity.Of(grid), grid)
			}, generation, undo);
		}
	}

	private static void EnqueueReceived(IEnumerable<KeyValuePair<IntPtr, GameGridInventory>> accepted, long generation, InsertUndo? undo = null)
	{
		double now = SmartInsertFeedback.Now;
		foreach (KeyValuePair<IntPtr, GameGridInventory> item in accepted)
		{
			GameGridInventory value = item.Value;
			if (AllowsScope(value))
			{
				if (Queue.Count >= 32 && !Queue.ContainsKey(item.Key))
				{
					break;
				}
				Queue[item.Key] = new Pending(value, ((GameInventory)value).GetParentItem(), generation, now + 0.4, now + 15.0, PostInsertScopes.ShouldWait(value), undo);
				_lastDeposit = now;
			}
		}
	}

	internal static void SuspendForRouting()
	{
		Job active = _active;
		if (active != null && !active.Finished && !active.Cancelled)
		{
			active.ResumeAfterRouting = true;
			active.Cancel();
		}
	}

	internal static void RoomMakingClaimed()
	{
		if (_gesture != null)
		{
			_gesture.RoomMaking = true;
		}
	}

	internal static void RoomMakingQueued(GameGridInventory grid)
	{
		if (_gesture != null)
		{
			_gesture.RoomMaking = true;
		}
		if (Queue.Count > 0)
		{
			Queue.Remove(NativeIdentity.Of(grid));
		}
		if (_active?.Grid == grid)
		{
			_active.ResumeAfterRouting = false;
			_active.Cancel();
		}
	}

	internal static Acceptance? BeforeAccept(SlotMarker slot)
	{
		Gesture gesture = _gesture;
		if (gesture == null)
		{
			return null;
		}
		GameItem item = slot.item;
		if (item == null || !gesture.Items.Contains(NativeIdentity.Of(item)))
		{
			return null;
		}
		GameItem targetItem = slot.targetItem;
		GameInventory obj = ((targetItem == null) ? slot.inventory : targetItem.parentInventory);
		GameGridInventory val = (GameGridInventory)(object)((obj is GameGridInventory) ? obj : null);
		if (val == null || (object)val == item.parentInventory)
		{
			return null;
		}
		if (((object)val).GetType() != typeof(GameGridInventory))
		{
			return null;
		}
		return new Acceptance(gesture, item, item.parentInventory, item.unitCount, val, targetItem, (targetItem != null) ? targetItem.unitCount : 0);
	}

	internal static void AfterAccept(SlotMarker slot, int accepted, Acceptance? before)
	{
		if (before == null || accepted <= 0 || _gesture != before.Gesture)
		{
			return;
		}
		GameItem val = before.Receiver ?? slot.item;
		if (val == null || (object)val.parentInventory != before.Grid)
		{
			return;
		}
		if (val == before.Item)
		{
			if (before.Receiver != null || accepted != before.Before || val.unitCount != accepted)
			{
				return;
			}
		}
		else if (before.Before - before.Item.unitCount != accepted || val.unitCount - before.ReceiverBefore != accepted || (before.Item.unitCount > 0 && before.Item.parentInventory != before.Source))
		{
			return;
		}
		if (_active?.Grid == before.Grid)
		{
			_active.Cancel();
		}
		before.Gesture.Accepted[NativeIdentity.Of(before.Grid)] = before.Grid;
	}

	private static bool Ready(GameGridInventory grid)
	{
		if ((Object)(object)grid.handler != (Object)null)
		{
			return (object)grid.handler.element == grid;
		}
		return false;
	}

	internal static bool Eligible(Job job)
	{
		bool flag = SettingsRuntime.ArrangeAfterInsert && !job.Cancelled && AllowsScope(job.Grid) && SmartArrangeMod.Lifecycle.IsCurrent(job.Generation) && Idle && Ready(job.Grid) && ((GameInventory)job.Grid).GetParentItem() == job.Owner && job.Preserve == SettingsRuntime.ShortcutPreserve && job.Keep == SmartArrangeMod.ShouldKeepContainers(job.Preserve);
		if (flag && PostInsertScopes.ShouldWait(job.Grid))
		{
			job.WaitRequested = true;
			return false;
		}
		return flag;
	}

	internal static void PrioritizePlayer(GameGridInventory? target = null)
	{
		Job active = _active;
		if (active != null)
		{
			active.ResumeAfterRouting = false;
			active.Cancel();
		}
		if (Queue.Count > 0)
		{
			if (target == null)
			{
				Queue.Clear();
			}
			else
			{
				Queue.Remove(NativeIdentity.Of(target));
			}
		}
		_undoGroup = null;
		_applied = 0;
	}

	internal static void Clear()
	{
		PrioritizePlayer();
		_gesture = null;
	}

	internal static void Tick(double now)
	{
		Job active = _active;
		if (active != null)
		{
			if (!active.Finished && SmartArrangeMod.Lifecycle.IsCurrent(active.Generation))
			{
				return;
			}
			Task worker = active.Worker;
			if (worker != null && !worker.IsCompleted)
			{
				return;
			}
			Task? worker2 = active.Worker;
			if (worker2 != null && worker2.IsFaulted)
			{
				_ = active.Worker.Exception;
			}
			active.DisposeCompleted();
			_active = null;
			if (((active.WaitRequested && !active.Cancelled) || active.ResumeAfterRouting) && SettingsRuntime.ArrangeAfterInsert && AllowsScope(active.Grid) && SmartArrangeMod.Lifecycle.IsCurrent(active.Generation) && ((GameInventory)active.Grid).GetParentItem() == active.Owner)
			{
				Queue.TryAdd(NativeIdentity.Of(active.Grid), new Pending(active.Grid, active.Owner, active.Generation, now + 0.4, now + 15.0, PostInsertScopes.ShouldWait(active.Grid), active.RouteUndo));
			}
			if (active.Outcome == ArrangeOutcome.Applied && !active.Cancelled && SmartArrangeMod.Lifecycle.IsCurrent(active.Generation))
			{
				_applied++;
			}
		}
		if (!SettingsRuntime.ArrangeAfterInsert)
		{
			if (Queue.Count > 0)
			{
				Clear();
			}
		}
		else if (Queue.Count == 0 && _applied == 0)
		{
			_undoGroup = null;
		}
		else
		{
			if (_gesture != null || !Idle || now < _lastDeposit + 0.4)
			{
				return;
			}
			if (Queue.Count > 0)
			{
				KeyValuePair<IntPtr, Pending>[] array = Queue.ToArray();
				for (int i = 0; i < array.Length; i++)
				{
					KeyValuePair<IntPtr, Pending> keyValuePair = array[i];
					Pending pending = keyValuePair.Value;
					if (!AllowsScope(pending.Grid) || !SmartArrangeMod.Lifecycle.IsCurrent(pending.Generation) || ((GameInventory)pending.Grid).GetParentItem() != pending.Owner)
					{
						Queue.Remove(keyValuePair.Key);
						continue;
					}
					if (PostInsertScopes.ShouldWait(pending.Grid))
					{
						if (!pending.WaitingForClose)
						{
							Queue[keyValuePair.Key] = pending with
							{
								WaitingForClose = true
							};
						}
						continue;
					}
					if (pending.WaitingForClose)
					{
						pending = pending with
						{
							WaitingForClose = false,
							Ready = now + 0.4,
							Expires = now + 15.0
						};
						Queue[keyValuePair.Key] = pending;
					}
					if (now >= pending.Expires)
					{
						Queue.Remove(keyValuePair.Key);
					}
					else
					{
						if (now < pending.Ready)
						{
							continue;
						}
						if (!Ready(pending.Grid))
						{
							Queue[keyValuePair.Key] = pending with
							{
								Ready = now + 0.5
							};
							continue;
						}
						Queue.Remove(keyValuePair.Key);
						if (AllowsScope(pending.Grid))
						{
							ArrangeUndo.Group? undoGroup = _undoGroup;
							if (undoGroup != null && undoGroup.Contains(pending.Grid))
							{
								_undoGroup = null;
							}
							SmartArrangeMod.RunAfterInsert(_active = new Job(pending.Grid, pending.Owner, pending.Generation, pending.RouteUndo), _undoGroup ?? (_undoGroup = new ArrangeUndo.Group()));
							return;
						}
					}
				}
			}
			if (Queue.Count == 0)
			{
				if (_applied > 0 && SettingsRuntime.ShowArrangeNotifications)
				{
					ArrangeFeedback.Notice($"放入后自动整理：已整理 {_applied} 个容器。", (_applied == 1) ? "Auto-arranged 1 container." : $"Auto-arranged {_applied} containers.");
				}
				_applied = 0;
				_undoGroup = null;
			}
		}
	}
}
