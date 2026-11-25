using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SmartInventoryArrange.Core;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class SmartInsertController
{
	private const int MaxQueuedRoutes = 8;

	private static SmartInsertRequest? _pending;

	private static readonly Queue<SmartInsertRequest> Routes = new Queue<SmartInsertRequest>();

	private static PageRouteGesture? _activeRoute;

	private static Task<InsertPlan>? _worker;

	private static bool _running;

	private static bool _runningRoute;

	private static long _epoch;

	private static string _cancelReason = "explicit-cancel";

	internal static bool Busy
	{
		get
		{
			if (!_running)
			{
				if (_worker != null)
				{
					return !_worker.IsCompleted;
				}
				return false;
			}
			return true;
		}
	}

	internal static long Epoch => Volatile.Read(ref _epoch);

	internal static int PendingCount => ((!(_pending == null)) ? 1 : 0) + Routes.Count;

	internal static bool HasRoutingWork
	{
		get
		{
			if (!_runningRoute)
			{
				return Routes.Count > 0;
			}
			return true;
		}
	}

	internal static bool CanQueueRoute => Routes.Count < 8;

	private static bool DragInProgress
	{
		get
		{
			ItemMouseDragHandler current = ItemMouseDragHandler.current;
			if (current == null || !current.IsDraggingItem)
			{
				ItemMultiSelectHandler current2 = ItemMultiSelectHandler.current;
				if (current2 == null)
				{
					return false;
				}
				return current2.IsGroupDragging;
			}
			return true;
		}
	}

	internal static string LastOutcome { get; private set; } = "";

	internal static bool RequestCurrent(long epoch)
	{
		return epoch == Volatile.Read(ref _epoch);
	}

	internal static SmartInsertRequest PrepareContent(SmartInsertRequest request)
	{
		if (!(_pending != null) && (!Busy || _runningRoute))
		{
			PageRouteGesture activeRoute = _activeRoute;
			if ((activeRoute == null || !Overlaps(activeRoute.Request)) && !Routes.Any(Overlaps))
			{
				goto IL_0062;
			}
		}
		Cancel("replaced-overlapping-content-drop");
		goto IL_0062;
		IL_0062:
		return request with
		{
			Epoch = Epoch
		};
		bool Overlaps(SmartInsertRequest earlier)
		{
			return earlier.Items.Any((SmartInsertItem a) => request.Items.Any((SmartInsertItem b) => a.Item == b.Item));
		}
	}

	internal static void Cancel(string reason = "explicit-cancel", bool keepFeedback = false)
	{
		if (PendingCount != 0 || Busy)
		{
			SmartInsertRequest pending = _pending;
			_cancelReason = reason;
			Interlocked.Increment(ref _epoch);
			_pending = null;
			if (!keepFeedback)
			{
				SmartInsertFeedback.Cancel();
			}
			if (pending != null)
			{
				LogQueuedCancellation(pending, reason);
			}
			while (Routes.Count != 0)
			{
				LogQueuedCancellation(Routes.Dequeue(), reason);
			}
		}
	}

	private static void LogQueuedCancellation(SmartInsertRequest request, string reason)
	{
		PageRouteGesture contentRoute = request.ContentRoute;
		if (contentRoute != null)
		{
			contentRoute.Timing.CancelReason = reason;
			contentRoute.Timing.Done("cancelled", request.Work);
		}
		LastOutcome = "cancelled";
		SortErrorRecord sortErrorRecord = new SortErrorRecord(preserve: false, 0, 0, "smart-insert")
		{
			Stage = "smart-insert-queued"
		};
		SmartInsertFeedback.Cancel(request.Feedback);
		sortErrorRecord.Write(new OperationCanceledException(reason), null, null, warning: true, "cancelled");
		MonoLog.Msg($"SIA_INSERT_CANCEL id={sortErrorRecord.Id}, stage=queued, requested={request.Items.Length}, inventory={NativeIdentity.Of(request.Target.Inventory)}, reason={OneLine(reason)}");
	}

	internal static SmartInsertRequest? Capture(GameGridInventory target, IReadOnlyList<(GameItem Item, int Amount)> items, ClosedInsertScope? closed = null, bool selectPage = false)
	{
		NativeIdentity.AssertMainThread();
		if ((selectPage ? SettingsRuntime.RouteByContents : SettingsRuntime.AutoInsert) && SmartArrangeMod.Lifecycle.Enabled && items.Count != 0 && items.Count <= 256)
		{
			UnifiedSettingsGui? gui = SettingsRuntime.Gui;
			if ((gui == null || !gui.Model.IsOpen) && !BatchInventoryPolicy.IsMachineModuleArea(target) && GeneralHelper.MayPlayerInsertInto((GameInventory)(object)target))
			{
				IReadOnlyList<OpenInventories.Target> source = OpenInventories.Snapshot(null, requireSortable: false);
				OpenInventories.Target target2 = source.FirstOrDefault((OpenInventories.Target t) => t.Inventory == target);
				if (closed == null && (target2 == null || !InventorySortHelper.MaySort(target) || !InventorySortHelper.CanSort(target)))
				{
					return null;
				}
				if (closed != null && ((!selectPage && !SettingsRuntime.IncludeHiddenPages) || !closed.Current()))
				{
					return null;
				}
				if ((object)target2 == null)
				{
					target2 = new OpenInventories.Target(target, "", closed?.Window, (closed != null) ? closed.Window.childElement : null);
				}
				HashSet<GameItem> hashSet = new HashSet<GameItem>();
				List<SmartInsertItem> list = new List<SmartInsertItem>();
				Dictionary<IntPtr, OpenInventories.Target> dictionary = new Dictionary<IntPtr, OpenInventories.Target>();
				foreach (var item3 in items)
				{
					GameItem item = item3.Item;
					int item2 = item3.Amount;
					if (item == null || !hashSet.Add(item))
					{
						continue;
					}
					GameInventory parentInventory = item.parentInventory;
					GameGridInventory source2 = (GameGridInventory)(object)((parentInventory is GameGridInventory) ? parentInventory : null);
					if (source2 == null || source2 == target || (closed != null && closed.Pages.Any((ClosedInsertScope.Page p) => p.Grid == source2)) || ExpandedStorageHost.Is(item) || !item.MayRemove() || !(closed?.NativeOrder.Any((ClosedInsertScope.Page p) => ((GameInventory)p.Grid).MayHaveValidInventorySlot(item)) ?? ((GameInventory)target).MayHaveValidInventorySlot(item)))
					{
						continue;
					}
					IntPtr key = NativeIdentity.Of(source2);
					if (!dictionary.TryGetValue(key, out var value))
					{
						value = source.FirstOrDefault((OpenInventories.Target t) => t.Inventory == source2);
						if (value != null && (BatchInventoryPolicy.IsMachineModuleArea(source2) || (!BatchInventoryPolicy.IsShowcase(source2) && (!InventorySortHelper.MaySort(source2) || !InventorySortHelper.CanSort(source2)))))
						{
							value = null;
						}
						dictionary.Add(key, value);
					}
					if (!(value == null))
					{
						int num = Math.Min(item2, Math.Min(item.unitCount, item.MaxNumRemove()));
						if (num >= 1)
						{
							list.Add(new SmartInsertItem(item, source2, num, item.unitCount, UndoInventory.Geometry(item.modifiedShape), "\u0001insert:" + item.identifier + "\u001f" + item.uniqueId.ToString("D10") + ":" + list.Count.ToString("D4"), value));
						}
					}
				}
				if (list.Count == 0)
				{
					return null;
				}
				return new SmartInsertRequest(target2, list.ToArray(), Volatile.Read(ref _epoch), SmartArrangeMod.Lifecycle.Generation, SettingsRuntime.DefaultOrientation, SmartArrangeMod.ShouldKeepContainers(SettingsRuntime.ShortcutPreserve), new InsertUndo())
				{
					ClosedScope = closed
				};
			}
		}
		return null;
	}

	internal static void Queue(SmartInsertRequest request)
	{
		if (!SettingsRuntime.AutoInsert)
		{
			request.FacilityNotice?.ShowFailure();
			return;
		}
		SmartInsertItem[] array = (from i in request.Items
			where (object)i.Item.parentInventory == i.Source && i.Item.unitCount > 0
			select i with
			{
				Amount = Math.Min(i.Item.unitCount, Math.Max(0, i.Amount - Math.Max(0, i.ObservedCount - i.Item.unitCount)))
			} into i
			where i.Amount > 0
			select i with
			{
				ObservedCount = i.Item.unitCount,
				QueuedGeometry = UndoInventory.Geometry(i.Item.modifiedShape)
			}).ToArray();
		if (array.Length == 0)
		{
			return;
		}
		if (request.Undo.Invalid || request.Items.Any((SmartInsertItem i) => !request.Undo.MatchesNativeRemainder(i)))
		{
			request.FacilityNotice?.ShowFailure();
			LogQueuedCancellation(request, "native-drop-undo-untracked");
			return;
		}
		FacilityDropNotice facilityDropNotice = request.FacilityNotice;
		if (facilityDropNotice != null && !facilityDropNotice.Matches(array[0].Item, request.ClosedScope.Owner))
		{
			facilityDropNotice = FacilityDropNotice.For(array[0].Item, request.ClosedScope.Owner);
		}
		_pending = request with
		{
			Items = array,
			Epoch = Volatile.Read(ref _epoch),
			FacilityNotice = facilityDropNotice,
			Feedback = SmartInsertFeedback.Queue(request.Target, request.Lifecycle, ((IEnumerable<SmartInsertItem>)array).Sum((Func<SmartInsertItem, long>)((SmartInsertItem i) => i.Amount)), request.ClosedScope, facilityDropNotice)
		};
		if (request.ClosedScope != null)
		{
			PostInsertArrange.RoomMakingClaimed();
		}
		else
		{
			PostInsertArrange.RoomMakingQueued(request.Target.Inventory);
		}
	}

	internal static void QueueContent(SmartInsertRequest request)
	{
		string text = EligibilityFailure(request, committing: false, checkDrag: false);
		if (text != null)
		{
			LogQueuedCancellation(request, text);
			return;
		}
		Routes.Enqueue(request);
		PostInsertArrange.SuspendForRouting();
	}

	internal static void Tick()
	{
		Task<InsertPlan>? worker = _worker;
		if (worker != null && worker.IsCompleted && !_running)
		{
			if (_worker.IsFaulted)
			{
				_ = _worker.Exception;
			}
			_worker = null;
		}
		if (!SmartArrangeMod.Lifecycle.Enabled || (!SettingsRuntime.AutoInsert && !HasRoutingWork))
		{
			Cancel("option-or-lifecycle-disabled");
		}
		else
		{
			if (Busy || PendingCount == 0 || SmartArrangeMod.Busy || ArrangeUndo.Running || ArrangeUndo.NativeSorting || OpenInventoryBatch.PendingCount > 0 || (Routes.Count != 0 && DragInProgress))
			{
				return;
			}
			SmartInsertRequest request = ((Routes.Count != 0) ? Routes.Dequeue() : _pending);
			if (request.ContentRoute == null)
			{
				_pending = null;
			}
			string text = EligibilityFailure(request);
			if (text == null)
			{
				_running = true;
				_activeRoute = request.ContentRoute;
				_runningRoute = _activeRoute != null;
				if (_runningRoute)
				{
					request = request with
					{
						Feedback = SmartInsertFeedback.Queue(request.Target, request.Lifecycle, ((IEnumerable<SmartInsertItem>)request.Items).Sum((Func<SmartInsertItem, long>)((SmartInsertItem i) => i.Amount)), request.ClosedScope, null, routing: true)
					};
				}
				SmartInsertFeedback.Advance(request.Feedback, InsertPhase.Capture);
				try
				{
					GameWork.StartCoroutine(Execute(request), delegate
					{
						_running = false;
						_runningRoute = false;
						_activeRoute = null;
						request.ContentRoute?.Stop();
						SmartInsertFeedback.Cancelled(request.Feedback);
					});
					return;
				}
				catch (Exception exception)
				{
					_running = false;
					_runningRoute = false;
					_activeRoute = null;
					request.ContentRoute?.Timing.Done("start-failed", request.Work);
					SmartInsertFeedback.Failed(request.Feedback, restored: false);
					SortErrorRecord.External("smart-insert-start", exception);
					return;
				}
			}
			LogQueuedCancellation(request, text);
		}
	}

	private static bool Eligible(SmartInsertRequest r, bool committing = false)
	{
		return EligibilityFailure(r, committing) == null;
	}

	private static string? EligibilityFailure(SmartInsertRequest r, bool committing = false, bool checkDrag = true)
	{
		if (!StartupCompatibility.Available(CompatFeature.MakeRoom))
		{
			return "compatibility-disabled";
		}
		if (r.Epoch != Volatile.Read(ref _epoch))
		{
			return "request-invalidated: " + _cancelReason;
		}
		if (!SmartArrangeMod.Lifecycle.IsCurrent(r.Lifecycle))
		{
			return "lifecycle-changed";
		}
		PageRouteGesture contentRoute = r.ContentRoute;
		if (contentRoute != null)
		{
			if (!SettingsRuntime.RouteByContents || contentRoute.MakeRoom != (SettingsRuntime.AutoInsert && SettingsRuntime.IncludeHiddenPages))
			{
				return "page-routing-option-changed";
			}
		}
		else if (!SettingsRuntime.AutoInsert)
		{
			return "option-disabled";
		}
		if (r.DefaultOrientation != SettingsRuntime.DefaultOrientation)
		{
			return "orientation-setting-changed";
		}
		if (r.KeepContainers != SmartArrangeMod.ShouldKeepContainers(SettingsRuntime.ShortcutPreserve))
		{
			return "arrange-mode-changed";
		}
		if (!Application.isFocused)
		{
			return "application-unfocused";
		}
		UnifiedSettingsGui? gui = SettingsRuntime.Gui;
		if (gui != null && gui.Model.IsOpen)
		{
			return "settings-window-open";
		}
		if (checkDrag)
		{
			ItemMouseDragHandler current = ItemMouseDragHandler.current;
			if (current != null && current.IsDraggingItem)
			{
				return "single-drag-active";
			}
		}
		if (checkDrag)
		{
			ItemMultiSelectHandler current2 = ItemMultiSelectHandler.current;
			if (current2 != null && current2.IsGroupDragging)
			{
				return "group-drag-active";
			}
		}
		ClosedInsertScope closedScope = r.ClosedScope;
		if (closedScope != null)
		{
			if ((r.ContentRoute == null && !SettingsRuntime.IncludeHiddenPages) || !closedScope.Current())
			{
				return "closed-page-visibility-or-owner-changed";
			}
		}
		else if (!OpenInventories.Contains(r.Target))
		{
			return "target-closed-or-rebound inventory=" + NativeIdentity.Of(r.Target.Inventory);
		}
		HashSet<GameGridInventory> hashSet = ((r.ContentRoute != null && r.Items.Length > 1) ? new HashSet<GameGridInventory>() : null);
		SmartInsertItem[] items = r.Items;
		foreach (SmartInsertItem smartInsertItem in items)
		{
			string text = (((hashSet == null || hashSet.Add(smartInsertItem.Source)) && !OpenInventories.Contains(smartInsertItem.SourceWindow, !committing && !BatchInventoryPolicy.IsShowcase(smartInsertItem.Source))) ? "source-closed-or-rebound" : (committing ? null : ((r.ContentRoute != null && smartInsertItem.Item.uniqueId != smartInsertItem.QueuedUniqueId) ? $"source-uniqueId expected={smartInsertItem.QueuedUniqueId} actual={smartInsertItem.Item.uniqueId}" : ((r.ContentRoute != null && smartInsertItem.Item.identifier != smartInsertItem.QueuedIdentifier) ? ("source-identifier expected=" + smartInsertItem.QueuedIdentifier + " actual=" + smartInsertItem.Item.identifier) : (((object)smartInsertItem.Item.parentInventory != smartInsertItem.Source) ? $"source-parent expected={NativeIdentity.Of(smartInsertItem.Source)} actual={NativeIdentity.Of(smartInsertItem.Item.parentInventory)}" : ((smartInsertItem.Item.unitCount != smartInsertItem.ObservedCount) ? $"source-count expected={smartInsertItem.ObservedCount} actual={smartInsertItem.Item.unitCount}" : SourcePoseChanged(smartInsertItem)))))));
			if (text != null)
			{
				return text + " inventory=" + NativeIdentity.Of(smartInsertItem.Source) + " item=" + smartInsertItem.Item.identifier + ":" + smartInsertItem.Item.uniqueId;
			}
		}
		return null;
		static string? SourcePoseChanged(SmartInsertItem item)
		{
			string text2 = UndoInventory.Geometry(item.Item.modifiedShape);
			if (!(text2 == item.QueuedGeometry))
			{
				return "source-pose expected=" + item.QueuedGeometry + " actual=" + text2;
			}
			return null;
		}
	}

	private static string OneLine(string value)
	{
		return value.Replace('\r', ' ').Replace('\n', ' ').Replace('\u001f', '/');
	}

	private static IEnumerator Execute(SmartInsertRequest request)
	{
		InventoryTransaction tx = null;
		InventoryTransaction.LightInsertPage light = null;
		SmartInsertTransaction transfer = null;
		LayoutItem[] models = null;
		InsertPlan result = null;
		InsertPlan solved = null;
		string stage = "capture";
		SortErrorRecord error = new SortErrorRecord(preserve: false, 0, 0, "smart-insert");
		CaptureFrameBudget budget = new CaptureFrameBudget(CaptureFrameClock.Baseline());
		InsertInventorySnapshot[] snapshots = Array.Empty<InsertInventorySnapshot>();
		string cancellation = null;
		bool reported = false;
		PageRouteGesture content = request.ContentRoute;
		using (IEnumerator<int> flow = Flow().GetEnumerator())
		{
			try
			{
				while (true)
				{
					if (content != null && DragInProgress && RequestCurrent(request.Epoch) && SmartArrangeMod.Lifecycle.IsCurrent(request.Lifecycle))
					{
						yield return null;
						continue;
					}
					Exception ex = null;
					bool flag = false;
					try
					{
						flag = flow.MoveNext();
					}
					catch (Exception ex2)
					{
						ex = ex2;
					}
					if (ex != null)
					{
						Fail(ex);
						break;
					}
					if (!flag)
					{
						break;
					}
					yield return null;
				}
			}
			finally
			{
				_running = false;
				_runningRoute = false;
				_activeRoute = null;
				content?.Stop();
				if (!reported)
				{
					Fail(new OperationCanceledException((request.Epoch != Volatile.Read(ref _epoch)) ? ("request-invalidated: " + _cancelReason) : "host-coroutine-disposed"));
				}
				if (_worker?.IsCompleted ?? false)
				{
					if (_worker.IsFaulted)
					{
						_ = _worker.Exception;
					}
					_worker = null;
				}
			}
		}
		IEnumerable<int> Capture(IEnumerable<int> actions)
		{
			using IEnumerator<int> steps = actions.GetEnumerator();
			bool done = false;
			while (!done)
			{
				Check();
				if (budget.BeginFrame(CaptureFrameClock.Delta(), dragging: false, MInput.mouseScrollDelta.y != 0f))
				{
					long start = ((content == null) ? 0 : PageRouteTiming.Start());
					try
					{
						done = budget.RunSlice(steps);
					}
					finally
					{
						budget.EndFrame();
						content?.Timing.Slice(start);
					}
				}
				if (!done)
				{
					yield return 0;
				}
			}
		}
		IEnumerable<int> CaptureSafety()
		{
			GameGridInventory target = request.Target.Inventory;
			snapshots = (from i in request.Items.Select((SmartInsertItem i) => i.Source).Append(target).Distinct()
				select new InsertInventorySnapshot(i)).ToArray();
			InsertInventorySnapshot[] array = snapshots;
			foreach (InsertInventorySnapshot insertInventorySnapshot in array)
			{
				stage = ((insertInventorySnapshot.Inventory == target) ? "capture-target-safety" : "capture-source");
				foreach (int item in insertInventorySnapshot.Capture())
				{
					yield return item;
				}
			}
		}
		void Check()
		{
			string text = EligibilityFailure(request);
			if (text == null)
			{
				return;
			}
			if (cancellation == null)
			{
				cancellation = text;
			}
			if (content != null)
			{
				content.Stop();
			}
			else if (request.Epoch == Volatile.Read(ref _epoch))
			{
				Cancel(text);
			}
			throw new OperationCanceledException(text);
		}
		bool CommitEligible()
		{
			string text = EligibilityFailure(request, committing: true);
			if (text == null)
			{
				return true;
			}
			throw new OperationCanceledException(text);
		}
		void Fail(Exception ex3)
		{
			LastOutcome = ((ex3 is OperationCanceledException) ? "cancelled" : "failed");
			if (ex3 is OperationCanceledException && cancellation == null)
			{
				cancellation = EligibilityFailure(request);
			}
			if (cancellation != null && ex3 is OperationCanceledException)
			{
				ex3 = new OperationCanceledException(cancellation, ex3);
			}
			error.Stage = "smart-insert-" + stage + " rollback=" + (transfer?.RollbackStatus ?? "not-started");
			error.Write(ex3, null, null, LastOutcome == "cancelled", LastOutcome);
			if (LastOutcome == "cancelled")
			{
				MonoLog.Msg("SIA_INSERT_CANCEL id=" + error.Id + ", stage=" + stage + ", reason=" + OneLine(ex3.Message));
			}
			if (LastOutcome == "cancelled")
			{
				SmartInsertFeedback.Attempt? feedback = request.Feedback;
				PageRouteGesture pageRouteGesture = content;
				SmartInsertFeedback.Cancelled(feedback, pageRouteGesture != null && pageRouteGesture.AcceptedUnits > 0);
				if (content != null)
				{
					content.Timing.CancelReason = ex3.Message;
					if (request.Feedback != null && SmartInsertFeedback.Completed == request.Feedback)
					{
						content.Timing.Prompt = "routing-cancelled";
					}
				}
			}
			else
			{
				SmartInsertFeedback.Failed(request.Feedback, transfer?.RollbackStatus == "restored-verified");
			}
			if (content != null)
			{
				try
				{
					ClosedInsertOperation.CompleteRouting(content, request, completed: false);
				}
				catch (Exception exception)
				{
					SortErrorRecord.External("storage-routing-undo", exception, warning: true);
				}
			}
			Log(LastOutcome, result);
		}
		IEnumerable<int> Flow()
		{
			LayoutItem[] geometryModels;
			if (content != null)
			{
				stage = "page-routing";
				SmartInsertRequest seed = request;
				bool retried = false;
				ClosedInsertOperation routed;
				while (true)
				{
					routed = new ClosedInsertOperation(request);
					bool retry = false;
					using (IEnumerator<int> attempt = routed.RunByContents(Capture, Check, CommitEligible, delegate(Task<InsertPlan>? worker)
					{
						_worker = worker;
					}, delegate(SmartInsertRequest active)
					{
						request = active;
					}).GetEnumerator())
					{
						while (true)
						{
							bool flag2;
							try
							{
								flag2 = attempt.MoveNext();
							}
							catch (OperationCanceledException ex3) when (!retried && !content.NativeChanged && content.AcceptedUnits == 0L && (ex3 is PageRouteGesture.Conflict || ex3.Message.StartsWith("Insert snapshot rejected:", StringComparison.Ordinal) || ex3.Message.StartsWith("Closed-page fingerprint", StringComparison.Ordinal)) && EligibilityFailure(seed) == null)
							{
								retry = true;
								content.Timing.Retrying(ex3.Message);
								break;
							}
							if (!flag2)
							{
								break;
							}
							yield return attempt.Current;
						}
						if (retry)
						{
							retried = true;
							request = seed;
							yield return 0;
							continue;
						}
					}
					break;
				}
				LastOutcome = ((content.AcceptedUnits > 0) ? "inserted" : "no-layout");
				Log(LastOutcome, routed.Plan);
			}
			else if (request.ClosedScope != null)
			{
				ClosedInsertOperation routed = new ClosedInsertOperation(request);
				foreach (int item2 in routed.Run(Capture, Check, CommitEligible, delegate(Task<InsertPlan>? planWorker)
				{
					_worker = planWorker;
				}))
				{
					yield return item2;
				}
				LastOutcome = (routed.Success ? "inserted" : "no-layout");
				Log(LastOutcome, routed.Plan);
			}
			else
			{
				GameGridInventory target = request.Target.Inventory;
				Check();
				foreach (int item3 in Capture(CaptureSafety()))
				{
					yield return item3;
				}
				MonoLog.Msg("Smart insert transfer snapshots captured.");
				List<GameItem> receivers = ((GameInventory)target).childItems;
				if (request.Items.Any((SmartInsertItem i) => receivers.Any(delegate(GameItem o)
				{
					if (o.identifier == i.Item.identifier && o.MayStack(i.Item))
					{
						SlotMarker stackSlot = o.GetStackSlot(i.Item);
						if (stackSlot != null)
						{
							return stackSlot.numTransfer > 0;
						}
						return false;
					}
					return false;
				})))
				{
					stage = "native-stack";
					SmartInsertFeedback.Advance(request.Feedback, InsertPhase.Commit);
					int num = SmartInsertStacks.Try(request, snapshots, () => Eligible(request, committing: true));
					if (num > 0)
					{
						SmartInsertItem[] array = (from i in request.Items
							select i with
							{
								Amount = Math.Min(i.Item.unitCount, Math.Max(0, i.Amount - (i.ObservedCount - i.Item.unitCount))),
								ObservedCount = i.Item.unitCount,
								QueuedGeometry = UndoInventory.Geometry(i.Item.modifiedShape)
							} into i
							where i.Amount > 0 && (object)i.Item.parentInventory == i.Source
							select i).ToArray();
						request.Undo.Publish();
						SmartInsertFeedback.Stacked(request.Feedback, num);
						if (array.Length != 0)
						{
							_pending = request with
							{
								Items = array
							};
							SmartInsertFeedback.Advance(request.Feedback, InsertPhase.Queued);
						}
						else
						{
							SmartInsertFeedback.Success(request.Feedback, partial: false);
						}
						LastOutcome = "stacked";
						MonoLog.Msg($"Smart insert: outcome=stacked, acceptedUnits={num}, remainingItems={array.Length}, nodes=0, rollback=not-needed.");
						reported = true;
						yield break;
					}
				}
				stage = "capture-light";
				foreach (int item4 in Capture(InventoryTransaction.LightInsertPage.Steps(target, request.KeepContainers, delegate(InventoryTransaction.LightInsertPage v)
				{
					light = v;
				})))
				{
					yield return item4;
				}
				models = request.Items.Select((SmartInsertItem i) => InventoryTransaction.CaptureInsertGeometryModel(i.Item, i.Id, request.DefaultOrientation)).ToArray();
				light.AssertCurrent();
				request.SelectBudget(InsertBudgetTable.Usable(light.Problem.Usable), 1);
				geometryModels = models;
				bool memoizable = InsertFailureMemo.Applicable(request);
				string failureRoute = ((memoizable && InsertFailureMemo.Cache.Count != 0) ? MakeFailureRoute() : null);
				if (failureRoute != null && InsertFailureMemo.Cache.HasRoute(failureRoute))
				{
					InsertFailureKey? insertFailureKey = InsertFailureMemo.Captured(failureRoute, snapshots);
					if (insertFailureKey.HasValue)
					{
						InsertFailureKey valueOrDefault = insertFailureKey.GetValueOrDefault();
						if (InsertFailureMemo.Cache.Contains(valueOrDefault) && StillExact())
						{
							Check();
							LastOutcome = "no-layout";
							SmartInsertFeedback.NoLayout(request.Feedback);
							Log("no-layout", null);
							yield break;
						}
					}
				}
				stage = "solve";
				SmartInsertFeedback.Advance(request.Feedback, InsertPhase.Solve);
				foreach (int item5 in Search(light.Problem, light.Originals, InsertPlanner.Pass.LocalOnly, 0))
				{
					yield return item5;
				}
				result = solved;
				bool flag3 = result.IncomingIds.Length < result.MaxByArea && request.Work.Remaining > 0;
				if (flag3)
				{
					InsertWork.Page work = request.Work.For(light.Problem, models.Length, 0L);
					flag3 = InsertPlanner.MightImproveCore(light.Problem, light.Originals, models, result.IncomingIds.Length, work);
				}
				if (flag3)
				{
					stage = "capture-target-model";
					foreach (int item6 in Capture(InventoryTransaction.CaptureSteps(target, request.KeepContainers, delegate(InventoryTransaction value)
					{
						tx = value;
					})))
					{
						yield return item6;
					}
					light.AssertCurrent();
					models = request.Items.Select((SmartInsertItem i) => InventoryTransaction.CaptureInsertModel(i.Item, i.Id, request.DefaultOrientation)).ToArray();
					stage = "solve";
					foreach (int item7 in Search(tx.Problem, tx.OriginalPlacements, InsertPlanner.Pass.GlobalOnly, result.IncomingIds.Length))
					{
						yield return item7;
					}
					if (solved.Complete)
					{
						result = tx.OrderInsertPlan(solved, request.Items.Select((SmartInsertItem i) => InstanceOrderNative.ReadRaw(i.Item, i.Id).Materialize()).ToArray());
					}
					else
					{
						result = result with
						{
							Nodes = solved.Nodes,
							Attempts = solved.Attempts,
							SearchStop = (result.Complete ? result.SearchStop : solved.SearchStop)
						};
						tx = null;
					}
				}
				if (!result.Complete)
				{
					if (memoizable && StillExact())
					{
						InsertFailureKey? insertFailureKey = InsertFailureMemo.Captured(failureRoute ?? MakeFailureRoute(), snapshots);
						if (insertFailureKey.HasValue)
						{
							InsertFailureKey valueOrDefault2 = insertFailureKey.GetValueOrDefault();
							InsertFailureMemo.Cache.RememberNoLayout(valueOrDefault2);
						}
					}
					LastOutcome = "no-layout";
					SmartInsertFeedback.NoLayout(request.Feedback);
					Log("no-layout", result);
				}
				else
				{
					InsertInventorySnapshot[] array2 = snapshots;
					for (int num2 = 0; num2 < array2.Length; num2++)
					{
						array2[num2].AssertOriginal("insert-capture-complete", allowTemperatureRebase: true);
					}
					MonoLog.Msg("Smart insert transfer snapshots before commit.");
					stage = "commit";
					SmartInsertFeedback.Advance(request.Feedback, InsertPhase.Commit);
					if (SettingsRuntime.ShowSmartInsertStatus || SettingsRuntime.ShowArrangeNotifications)
					{
						yield return 0;
					}
					Check();
					light.AssertCurrent();
					transfer = ((tx != null) ? new SmartInsertTransaction(tx, request, snapshots) : new SmartInsertTransaction(light, request, snapshots));
					transfer.Commit(result, CommitEligible);
					LastOutcome = "inserted";
					SmartInsertFeedback.Stacked(request.Feedback, transfer.AcceptedUnits);
					SmartInsertFeedback.Success(request.Feedback, transfer.AcceptedItems < request.Items.Length || transfer.AcceptedUnits < ((IEnumerable<SmartInsertItem>)request.Items).Sum((Func<SmartInsertItem, long>)((SmartInsertItem i) => i.Amount)));
					Log("inserted", result);
				}
			}
			string MakeFailureRoute()
			{
				return InsertFailureMemo.Route(request, geometryModels, new string[1] { InsertGeometryKey.Of(light.Problem, light.Originals) });
			}
		}
		void Log(string outcome, InsertPlan? plan)
		{
			reported = true;
			content?.Timing.Done(outcome, request.Work);
			string text = plan?.Nodes.ToString();
			if (text == null)
			{
				string text2 = stage;
				bool flag2 = ((text2 == "solve" || text2 == "commit") ? true : false);
				text = (flag2 ? "unknown" : "0");
			}
			string text3 = text;
			text = plan?.Attempts.ToString();
			if (text == null)
			{
				string text2 = stage;
				bool flag2 = ((text2 == "solve" || text2 == "commit") ? true : false);
				text = (flag2 ? "unknown" : "0");
			}
			string text4 = text;
			string text5 = ((outcome == "no-layout" && models != null) ? string.Join("|", from i in models.Take(4)
				select string.Join("/", i.Orientations.Select((Orientation o) => $"{o.Mask.Width}x{o.Mask.Height}@{o.GameOrientation}"))) : "-");
			object[] obj = new object[21]
			{
				outcome,
				request.Items.Length,
				transfer?.AcceptedItems ?? 0,
				transfer?.AcceptedUnits ?? 0,
				plan?.Direct ?? false,
				text3,
				text4,
				transfer?.RollbackStatus ?? "not-started",
				error.Id,
				stage,
				null,
				null,
				null,
				null,
				null,
				null,
				null,
				null,
				null,
				null,
				null
			};
			InventoryTransaction inventoryTransaction = tx;
			obj[10] = ((inventoryTransaction != null) ? new int?(inventoryTransaction.Width) : light?.Problem.Width)?.ToString() ?? "unknown";
			InventoryTransaction inventoryTransaction2 = tx;
			obj[11] = ((inventoryTransaction2 != null) ? new int?(inventoryTransaction2.Height) : light?.Problem.Height)?.ToString() ?? "unknown";
			InventoryTransaction inventoryTransaction3 = tx;
			obj[12] = ((inventoryTransaction3 != null) ? new int?(inventoryTransaction3.MovableCount) : light?.Problem.Items.Count)?.ToString() ?? "unknown";
			InventoryTransaction inventoryTransaction4 = tx;
			obj[13] = ((inventoryTransaction4 != null) ? new int?(inventoryTransaction4.FixedCount) : light?.Problem.Fixed.Count)?.ToString() ?? "unknown";
			obj[14] = plan?.LocalMoves ?? 0;
			obj[15] = plan?.LocalProbes ?? 0;
			obj[16] = plan?.LocalBudgetLimited ?? false;
			obj[17] = plan?.SearchStop ?? "-";
			obj[18] = request.DefaultOrientation;
			obj[19] = request.KeepContainers;
			obj[20] = text5;
			MonoLog.Msg(string.Format("Smart insert: outcome={0}, requested={1}, acceptedItems={2}, acceptedUnits={3}, direct={4}, nodes={5}, attempts={6}, rollback={7}, id={8}, stage={9}, grid={10}x{11}, residentItems={12}, fixed={13}, localMoves={14}, localProbes={15}, localBudget={16}, stop={17}, defaultOrientation={18}, preserve={19}, incomingPoses={20}.", obj));
		}
		IEnumerable<int> Search(LayoutProblem problem, IReadOnlyList<Placement> originals, InsertPlanner.Pass pass, int betterThan)
		{
			Check();
			long epoch = request.Epoch;
			LayoutItem[] detached = models;
			InsertWork.Page work = request.Work.For(problem, detached.Length, 0L);
			_worker = GameWork.Run((CancellationToken token) => InsertPlanner.Plan(problem, originals, detached, () => token.IsCancellationRequested || epoch != Volatile.Read(ref _epoch), 250000, request.DropAnchor, pass, work, betterThan));
			while (!_worker.IsCompleted)
			{
				string text = EligibilityFailure(request);
				if (text != null && cancellation == null)
				{
					cancellation = text;
					if (RequestCurrent(request.Epoch))
					{
						Cancel(text);
					}
				}
				yield return 0;
			}
			if (cancellation != null)
			{
				throw new OperationCanceledException(cancellation);
			}
			solved = _worker.GetAwaiter().GetResult();
			_worker = null;
			Check();
		}
		bool StillExact()
		{
			try
			{
				light.AssertCurrent();
				InsertInventorySnapshot[] array = snapshots;
				for (int i = 0; i < array.Length; i++)
				{
					array[i].AssertOriginal("insert-memo");
				}
				return true;
			}
			catch (OperationCanceledException)
			{
				return false;
			}
		}
	}
}
