using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SmartInventoryArrange.Core;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class FixedPlacementController
{
	internal sealed record Request(GameGridInventory Source, GameGridInventory Inventory, GameItem Item, GridShape Target, string OriginalGeometry, long Generation, long Epoch, bool VanillaOrientation, bool Preserve, int Amount, HashSet<GameItem> Pressed);

	private static long _epoch;

	private static bool _running;

	private static Task? _worker;

	private static CancellationTokenSource? _requestCancellation;

	internal static bool Busy
	{
		get
		{
			if (!_running)
			{
				Task worker = _worker;
				if (worker != null)
				{
					return !worker.IsCompleted;
				}
				return false;
			}
			return true;
		}
	}

	internal static bool Enabled
	{
		get
		{
			if (SettingsRuntime.FixedPlacement)
			{
				return SmartArrangeMod.Lifecycle.Enabled;
			}
			return false;
		}
	}

	internal static bool CanSchedule => !OpenInventoryBatch.AlreadyRunning;

	internal static void Cancel()
	{
		Interlocked.Increment(ref _epoch);
		_requestCancellation?.Cancel();
	}

	internal static bool EligibleItem(GameItem item)
	{
		if (!ExpandedStorageHost.Is(item) && item.unitCount > 0 && item.MayRemove() && item.MaxNumRemove() >= item.unitCount)
		{
			return !NativeRules.IsAnchored(item);
		}
		return false;
	}

	internal static Request Capture(GameGridInventory inventory, GameItem item, GridShape target, int amount, HashSet<GameItem> pressed)
	{
		GameInventory parentInventory = item.parentInventory;
		return new Request((GameGridInventory)(object)(((parentInventory is GameGridInventory) ? parentInventory : null) ?? throw new OperationCanceledException()), inventory, item, target.Clone(), UndoInventory.Geometry(item.modifiedShape), SmartArrangeMod.Lifecycle.Generation, Volatile.Read(ref _epoch), SettingsRuntime.DefaultOrientation, SettingsRuntime.ShortcutPreserve, amount, pressed);
	}

	private static bool Eligible(Request r)
	{
		if (Enabled && SmartArrangeMod.Lifecycle.IsCurrent(r.Generation) && r.Epoch == Volatile.Read(ref _epoch) && SettingsRuntime.DefaultOrientation == r.VanillaOrientation && Application.isFocused)
		{
			UnifiedSettingsGui? gui = SettingsRuntime.Gui;
			if ((gui == null || !gui.Model.IsOpen) && SettingsRuntime.ShortcutPreserve == r.Preserve && r.Item.unitCount == r.Amount && (object)r.Item.parentInventory == r.Source && UndoInventory.Geometry(r.Item.modifiedShape) == r.OriginalGeometry && Supported(r.Source) && Supported(r.Inventory) && GeneralHelper.MayPlayerInsertInto((GameInventory)(object)r.Inventory) && ((GameInventory)r.Inventory).MayHaveValidInventorySlot(r.Item))
			{
				return EligibleItem(r.Item);
			}
		}
		return false;
	}

	internal static void Start(Request r)
	{
		if (!CanSchedule)
		{
			ArrangeFeedback.PlacementNotice("已有整理任务在执行，物品留在原处。", "An arrangement is already running; items stayed in place.");
			return;
		}
		Task? worker = _worker;
		if (worker != null && worker.IsFaulted)
		{
			_ = _worker.Exception;
		}
		_worker = null;
		if (!Eligible(r) || r.Pressed.Any((GameItem i) => !EligibleItem(i)) || WouldNest(r.Item, r.Inventory))
		{
			NoLayout();
			return;
		}
		PostInsertArrange.PrioritizePlayer(r.Inventory);
		if (r.Source != r.Inventory)
		{
			PostInsertArrange.PrioritizePlayer(r.Source);
		}
		_requestCancellation = new CancellationTokenSource();
		_running = true;
		try
		{
			GameWork.StartCoroutine(Execute(r, _requestCancellation.Token), delegate
			{
				_requestCancellation = null;
				_running = false;
			});
		}
		catch (Exception ex)
		{
			_requestCancellation = null;
			_running = false;
			Failed(ex);
		}
	}

	private static IEnumerator Execute(Request r, CancellationToken requestToken)
	{
		if (r.Source != r.Inventory)
		{
			using (IEnumerator<int> cross = ExecuteCross(r, requestToken))
			{
				while (cross.MoveNext())
				{
					yield return null;
				}
				yield break;
			}
		}
		InventoryTransaction tx = null;
		InventoryTransaction.FixedPlacementTarget target = null;
		CaptureFrameBudget budget = new CaptureFrameBudget();
		using IEnumerator<int> steps = InventoryTransaction.CaptureSteps(r.Inventory, r.Preserve, delegate(InventoryTransaction completed)
		{
			tx = completed;
		}, null, r.Pressed).GetEnumerator();
		try
		{
			bool done = false;
			while (!done)
			{
				Exception ex = null;
				try
				{
					if (!Eligible(r))
					{
						throw new OperationCanceledException();
					}
					if (budget.BeginFrame((double)Time.unscaledDeltaTime * 1000.0, dragging: false, MInput.mouseScrollDelta.y != 0f))
					{
						try
						{
							do
							{
								done = !steps.MoveNext();
							}
							while (!done && steps.Current != 1 && budget.CanContinue());
						}
						finally
						{
							budget.EndFrame();
						}
					}
				}
				catch (Exception ex2)
				{
					ex = ex2;
				}
				if (ex != null)
				{
					Failed(ex);
					yield break;
				}
				if (!done)
				{
					yield return null;
				}
			}
			Task<FixedPlacementPlan?> task = null;
			Exception ex3 = null;
			try
			{
				target = tx.PrepareFixedPlacement(r.Item, r.Target);
				if (target != null)
				{
					FixedPlacementSearch search = target.Search;
					task = (Task<FixedPlacementPlan?>)(_worker = GameWork.Run(delegate(CancellationToken token)
					{
						using CancellationTokenSource cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(token, requestToken);
						return tx.PlanFixedPlacement(search, cancellationTokenSource.Token);
					}));
				}
			}
			catch (Exception ex4)
			{
				ex3 = ex4;
			}
			if (ex3 != null)
			{
				Failed(ex3);
				yield break;
			}
			if (task == null)
			{
				NoLayout();
				yield break;
			}
			while (!task.IsCompleted)
			{
				yield return null;
			}
			try
			{
				FixedPlacementPlan result = task.GetAwaiter().GetResult();
				if (!Eligible(r))
				{
					throw new OperationCanceledException();
				}
				if (result == null)
				{
					NoLayout();
					yield break;
				}
				tx.ApplyFixedPlacement(target, result);
				try
				{
					InsertUndo insertUndo = tx.CreateAltPlacementUndo();
					if (insertUndo.Count == 0 || insertUndo.Count > 8192)
					{
						throw new InvalidOperationException("Exact placement exceeds the undo retention limit.");
					}
					ArrangeUndo.RememberInsertion(insertUndo, throwOnFailure: true);
				}
				catch
				{
					tx.RestoreCapturedSnapshot();
					throw;
				}
				ArrangeFeedback.Notice("已按指定位置摆放。", "Placed at the requested position.");
			}
			catch (Exception ex5)
			{
				Failed(ex5, tx);
			}
		}
		finally
		{
			_requestCancellation = null;
			_running = false;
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

	private static void NoLayout()
	{
		ArrangeFeedback.PlacementNotice("在指定位置找不到可用布局，物品留在原处。", "No valid layout at the requested position; items stayed in place.");
	}

	private static void Failed(Exception ex, InventoryTransaction? tx = null)
	{
		if (ex is OperationCanceledException)
		{
			if (SmartArrangeMod.Lifecycle.Enabled)
			{
				ArrangeFeedback.PlacementNotice("摆放已取消。", "Placement cancelled.");
			}
		}
		else
		{
			SortErrorRecord sortErrorRecord = new SortErrorRecord(preserve: false, 0, 0, "fixed-placement");
			sortErrorRecord.Stage = "fixed-placement";
			sortErrorRecord.Write(ex, tx);
			NoLayout();
		}
	}

	internal static IEnumerable<GameItem> Blockers(GameGridInventory grid, GameItem item, GridShape shape)
	{
		List<(int X, int Y)> cells = new List<(int, int)>();
		for (int i = shape.minY; i < shape.minY + shape.globalHeight; i++)
		{
			for (int j = shape.minX; j < shape.minX + shape.globalWidth; j++)
			{
				if (shape.Get(j, i) != 0)
				{
					cells.Add((j, i));
				}
			}
		}
		return ((GameInventory)grid).childItems.Where((GameItem val) => val != item && cells.Any(((int X, int Y) c) => val.modifiedShape.Get(c.X, c.Y) != 0));
	}

	private static bool Supported(GameGridInventory grid)
	{
		if (OpenInventories.Contains(grid, requireSortable: false))
		{
			return !BatchInventoryPolicy.IsMachineModuleArea(grid);
		}
		return false;
	}

	internal static bool ProtectedResident(GameItem item)
	{
		if (item.contentWindow == null && !(item.identifier == "powerblock"))
		{
			return item.itemTypes?.Any(delegate(string t)
			{
				switch (t)
				{
				case "MACHINE":
				case "MACHINERY":
				case "ENERGY_ARRAY":
					return true;
				default:
					return false;
				}
			}) ?? false;
		}
		return true;
	}

	internal static bool WouldNest(GameItem item, GameGridInventory destination, IReadOnlyDictionary<GameItem, GameGridInventory>? proposed = null)
	{
		HashSet<IntPtr> hashSet = new HashSet<IntPtr> { NativeIdentity.Of(item) };
		GameInventory val = (GameInventory)(object)destination;
		while (true)
		{
			GameItem val2 = ((val != null) ? val.GetParentItem() : null);
			if (val2 == null)
			{
				break;
			}
			if (!hashSet.Add(NativeIdentity.Of(val2)))
			{
				return true;
			}
			val = (GameInventory)((proposed != null && proposed.TryGetValue(val2, out GameGridInventory value)) ? ((object)value) : ((object)val2.parentInventory));
		}
		return false;
	}

	private static IEnumerator<int> ExecuteCross(Request r, CancellationToken requestToken)
	{
		try
		{
			InsertInventorySnapshot source = new InsertInventorySnapshot(r.Source);
			InsertInventorySnapshot target = new InsertInventorySnapshot(r.Inventory);
			InventoryTransaction src = null;
			InventoryTransaction dst = null;
			IEnumerable<int> enumerable = source.Capture().Concat(target.Capture()).Concat(InventoryTransaction.CaptureSteps(r.Source, r.Preserve, delegate(InventoryTransaction t)
			{
				src = t;
			}, null, new HashSet<GameItem>()))
				.Concat(InventoryTransaction.CaptureSteps(r.Inventory, r.Preserve, delegate(InventoryTransaction t)
				{
					dst = t;
				}, null, r.Pressed));
			using IEnumerator<int> capture = enumerable.GetEnumerator();
			CaptureFrameBudget budget = new CaptureFrameBudget();
			bool done = false;
			while (!done)
			{
				Exception ex = null;
				try
				{
					if (!Eligible(r))
					{
						throw new OperationCanceledException();
					}
					if (budget.BeginFrame((double)Time.unscaledDeltaTime * 1000.0, dragging: false, MInput.mouseScrollDelta.y != 0f))
					{
						try
						{
							do
							{
								done = !capture.MoveNext();
							}
							while (!done && capture.Current != 1 && budget.CanContinue());
						}
						finally
						{
							budget.EndFrame();
						}
					}
				}
				catch (Exception ex2)
				{
					ex = ex2;
				}
				if (ex != null)
				{
					Failed(ex);
					yield break;
				}
				if (!done)
				{
					yield return 0;
				}
			}
			Task<AltCrossPlan?> task = null;
			AltCrossTransfer transfer = null;
			Exception ex3 = null;
			try
			{
				source.AssertOriginal();
				target.AssertOriginal();
				transfer = InventoryTransaction.PrepareAltCross(src, dst, r.Item, r.Target, source, target);
				if (transfer != null)
				{
					AltCrossInput input = transfer.Input;
					bool vanilla = r.VanillaOrientation;
					task = (Task<AltCrossPlan?>)(_worker = GameWork.Run(delegate(CancellationToken host)
					{
						using CancellationTokenSource cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(host, requestToken);
						return input.Solve(vanilla, cancellationTokenSource.Token);
					}));
				}
			}
			catch (Exception ex4)
			{
				ex3 = ex4;
			}
			if (ex3 != null)
			{
				Failed(ex3);
				yield break;
			}
			if (task == null)
			{
				NoLayout();
				yield break;
			}
			while (!task.IsCompleted)
			{
				yield return 0;
			}
			try
			{
				AltCrossPlan result = task.GetAwaiter().GetResult();
				if (!Eligible(r))
				{
					throw new OperationCanceledException();
				}
				if (result == null)
				{
					NoLayout();
					yield break;
				}
				transfer.Commit(result, () => Eligible(r));
				ArrangeFeedback.Notice("已按指定位置摆放。", "Placed at the requested position.");
			}
			catch (Exception ex5)
			{
				Failed(ex5);
			}
		}
		finally
		{
			_requestCancellation = null;
			_running = false;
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
}
