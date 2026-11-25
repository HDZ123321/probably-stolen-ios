using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SmartInventoryArrange.Core;
using SmartInventoryArrange.Migration.Runtime;

namespace SmartInventoryArrange;

internal static class SmartArrangeMod
{
	private static bool _busy;

	private static bool _orphanedWorker;

	private static Task? _worker;

	internal static ConfigEntry<bool> KeepContainers = null;

	internal static readonly RuntimeEpoch Lifecycle = new RuntimeEpoch();

	private static readonly GlobalArrangeController Search = new GlobalArrangeController();

	private static readonly FinalLayoutCache LayeredFinalResults = new FinalLayoutCache();

	internal static bool Busy
	{
		get
		{
			if (_orphanedWorker && (_worker == null || _worker.IsCompleted))
			{
				Task? worker = _worker;
				if (worker != null && worker.IsFaulted)
				{
					_ = _worker.Exception;
				}
				Search.Reset();
				_worker = null;
				_orphanedWorker = false;
				_busy = false;
			}
			if (!_busy && !SmartInsertController.Busy && !PostInsertArrange.Applying)
			{
				return FixedPlacementController.Busy;
			}
			return true;
		}
		set
		{
			_busy = value;
		}
	}

	internal static bool ShouldKeepContainers(bool preserveMode)
	{
		if (preserveMode)
		{
			return KeepContainers.Value;
		}
		return false;
	}

	internal static void ClearLayeredFinalResults()
	{
		LayeredFinalResults.Clear();
	}

	internal static void Run(GameGridInventory inventory, bool preserveContainers = false, Func<bool>? stillEligible = null, int batchIndex = 0, int batchTotal = 0, ArrangeUndo.Group? undoGroup = null)
	{
		NativeIdentity.AssertMainThread();
		if (!Lifecycle.Enabled)
		{
			return;
		}
		if (!StartupCompatibility.Use(CompatFeature.Scheduling))
		{
			CompatibilityMessages.Show(CompatFeature.Scheduling);
			return;
		}
		try
		{
			if (stillEligible != null && !stillEligible())
			{
				return;
			}
		}
		catch (Exception exception)
		{
			SortErrorRecord.External("target-eligibility", exception);
			ArrangeFeedback.Finish(ArrangeFeedback.Begin(batchIndex, batchTotal), ArrangeOutcome.Failed);
			return;
		}
		if (Busy || ArrangeUndo.Running || ArrangeUndo.NativeSorting || (batchTotal == 0 && OpenInventoryBatch.PendingCount > 0))
		{
			ArrangeFeedback.Notice("已有整理任务正在执行。", "An arrangement is already running.");
			MonoLog.Warning("Smart arrange ignored: an arrangement is already running.");
			return;
		}
		bool defaultOrientation = SettingsRuntime.DefaultOrientation;
		double baselineFrameMs = CaptureFrameClock.Baseline();
		PostInsertArrange.PrioritizePlayer(inventory);
		Busy = true;
		OrientationIntro.Preempt();
		SettingsIntro.Preempt();
		ArrangeNotice notice = ArrangeFeedback.Begin(batchIndex, batchTotal);
		SortErrorRecord sortErrorRecord = new SortErrorRecord(preserveContainers, batchIndex, batchTotal, (batchTotal > 0) ? "shortcut" : "context-menu");
		long generation = Lifecycle.Generation;
		DetailedExport export = MonoDiagnostics.CreateExport();
		bool keepContainers = ShouldKeepContainers(preserveContainers);
		try
		{
			GameWork.StartCoroutine(CaptureAndApply(inventory, keepContainers, preserveContainers, generation, stillEligible, notice, sortErrorRecord, export, defaultOrientation, undoGroup, baselineFrameMs), delegate
			{
				Busy = false;
				Search.Reset();
				ArrangeFeedback.Finish(notice, ArrangeOutcome.Cancelled);
			});
		}
		catch (Exception primary)
		{
			Busy = false;
			Search.Reset();
			sortErrorRecord.Write(primary);
			ArrangeFeedback.Finish(notice, ArrangeOutcome.Failed);
		}
	}

	internal static void RunAfterInsert(PostInsertArrange.Job job, ArrangeUndo.Group undoGroup)
	{
		ArrangeNotice notice = ArrangeFeedback.Begin(0, 0, silent: true);
		try
		{
			if (!PostInsertArrange.Eligible(job))
			{
				job.Finished = true;
				return;
			}
			bool defaultOrientation = SettingsRuntime.DefaultOrientation;
			double baselineFrameMs = CaptureFrameClock.Baseline();
			SortErrorRecord error = new SortErrorRecord(job.Preserve, 0, 0, "post-insert-arrange");
			GameWork.StartCoroutine(CaptureAndApply(job.Grid, job.Keep, job.Preserve, job.Generation, () => PostInsertArrange.Eligible(job), notice, error, null, defaultOrientation, undoGroup, baselineFrameMs, job), delegate
			{
				job.Finished = true;
			});
		}
		catch (Exception exception)
		{
			job.Finished = true;
			SortErrorRecord.External("post-insert-start", exception);
		}
	}

	private static IEnumerator CaptureAndApply(GameGridInventory inventory, bool keepContainers, bool preserveContainers, long generation, Func<bool>? stillEligible, ArrangeNotice notice, SortErrorRecord error, DetailedExport? export, bool defaultOrientation, ArrangeUndo.Group? undoGroup, double baselineFrameMs, PostInsertArrange.Job? automatic = null)
	{
		GlobalArrangeController search = automatic?.Search ?? Search;
		InventoryTransaction tx = null;
		using IEnumerator<int> steps = InventoryTransaction.CaptureSteps(inventory, keepContainers, delegate(InventoryTransaction value)
		{
			tx = value;
		}, export).GetEnumerator();
		CaptureFrameBudget budget = new CaptureFrameBudget(baselineFrameMs);
		bool done = false;
		try
		{
			while (!done)
			{
				Exception ex = null;
				try
				{
					NativeIdentity.AssertMainThread();
					if (!Lifecycle.IsCurrent(generation))
					{
						throw new OperationCanceledException("Mono lifecycle changed during capture.");
					}
					if (defaultOrientation != SettingsRuntime.DefaultOrientation)
					{
						throw new OperationCanceledException("Orientation setting changed during capture.");
					}
					if (stillEligible != null && !stillEligible())
					{
						throw new OperationCanceledException("Capture target closed/rebound or batch disabled.");
					}
					double previousFrameMs = CaptureFrameClock.Delta();
					ItemMouseDragHandler current = ItemMouseDragHandler.current;
					if (budget.BeginFrame(previousFrameMs, current != null && current.IsDraggingItem, scrolling: false))
					{
						done = budget.RunSlice(steps);
						budget.EndFrame();
					}
				}
				catch (Exception ex2)
				{
					ex = ex2;
				}
				if (ex != null)
				{
					search.Reset();
					ArrangeOutcome arrangeOutcome = ((ex is OperationCanceledException) ? ArrangeOutcome.Cancelled : (ex.Message.StartsWith("Game reports this inventory cannot be sorted.", StringComparison.Ordinal) ? ArrangeOutcome.NotSortable : ((ex is InvalidOperationException && ex.Message.StartsWith("Snapshot guard", StringComparison.Ordinal)) ? ArrangeOutcome.InventoryChanged : ArrangeOutcome.Failed)));
					ArrangeFeedback.Finish(notice, arrangeOutcome);
					if (arrangeOutcome == ArrangeOutcome.Failed || arrangeOutcome == ArrangeOutcome.InventoryChanged)
					{
						error.Write(ex, tx, null, arrangeOutcome == ArrangeOutcome.InventoryChanged, (arrangeOutcome == ArrangeOutcome.InventoryChanged) ? "guard-rejection" : "failure");
					}
					else
					{
						MonoLog.Warning("Smart arrange capture stopped: " + ex.Message);
					}
					yield break;
				}
				if (!done)
				{
					yield return null;
				}
			}
			Exception ex3 = null;
			try
			{
				error.Stage = "prepare";
				MonoLog.Msg("Smart arrange direction: defaultOrientation=" + SettingsRuntime.DefaultOrientation);
				MonoLog.Msg(string.Format("Smart arrange mode: requested={0}, keepContainers={1}, preservedContainers={2}", preserveContainers ? "preserve-containers" : "smart", keepContainers, tx.PreservedContainerCount));
				WriteInputs(tx);
				MonoLog.Msg($"Smart arrange snapshot: {tx.Width}x{tx.Height}, occupancy={DeterministicSolver.OccupancyRatio(tx.Problem):P1}, mode={DeterministicSolver.DensityMode(tx.Problem)}, movable={tx.MovableCount}, fixed={tx.FixedCount}, categories={tx.CategoryCount}, multi-category={tx.MultiCategoryCount}, unknown={tx.UnknownCategoryCount}, detailedExport={tx.DetailedEnabled}");
				if (tx.MovableCount == 0)
				{
					WriteResult(tx, tx.OriginalPlacements, "empty");
					MonoLog.Msg("Smart arrange: warehouse is empty or contains only fixed items.");
					ArrangeFeedback.Finish(notice, ArrangeOutcome.Empty);
				}
			}
			catch (Exception ex4)
			{
				ex3 = ex4;
			}
			if (ex3 != null)
			{
				search.Reset();
				error.Write(ex3, tx);
				ArrangeFeedback.Finish(notice, ArrangeOutcome.Failed);
			}
			else
			{
				if (tx.MovableCount == 0)
				{
					yield break;
				}
				IEnumerator routine = SolveAndApply(tx, generation, stillEligible, notice, error, undoGroup, search, automatic);
				using (routine as IDisposable)
				{
					while (routine.MoveNext())
					{
						yield return routine.Current;
					}
				}
			}
		}
		finally
		{
			if (notice.Outcome == ArrangeOutcome.Running)
			{
				ArrangeFeedback.Finish(notice, ArrangeOutcome.Cancelled);
			}
			if (automatic != null)
			{
				Task worker = automatic.Worker;
				if (worker != null && !worker.IsCompleted)
				{
					automatic.Cancel();
				}
				automatic.Outcome = notice.Outcome;
				automatic.Finished = true;
			}
			else
			{
				if (_worker != null && !_worker.IsCompleted)
				{
					_orphanedWorker = true;
					Busy = true;
				}
				else
				{
					_worker = null;
					Busy = false;
					if (!Lifecycle.IsCurrent(generation))
					{
						Search.Reset();
					}
				}
				OrientationIntro.ArrangementFinished(defaultOrientation, notice.Outcome);
				if (Lifecycle.IsCurrent(generation))
				{
					SettingsIntro.ArrangementFinished(notice.Outcome);
					ReleaseNotice.ManualArrangementFinished(notice.Outcome);
				}
			}
		}
	}

	private static Task<T> ArrangeWork<T>(PostInsertArrange.Job? automatic, Func<CancellationToken, T> work)
	{
		if (automatic == null)
		{
			return GameWork.Run(work);
		}
		CancellationToken request = automatic.StopToken;
		return GameWork.Run(delegate(CancellationToken host)
		{
			using CancellationTokenSource cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(host, request);
			cancellationTokenSource.Token.ThrowIfCancellationRequested();
			T result = work(cancellationTokenSource.Token);
			cancellationTokenSource.Token.ThrowIfCancellationRequested();
			return result;
		});
	}

	private static IEnumerator SolveAndApply(InventoryTransaction tx, long generation, Func<bool>? stillEligible, ArrangeNotice notice, SortErrorRecord error, ArrangeUndo.Group? undoGroup, GlobalArrangeController search, PostInsertArrange.Job? automatic)
	{
		bool layered = tx.DefaultOrientation && ((automatic != null) ? (tx.FixedCount == 0 && !GunUnlockBound.HasMovableGun(tx.Problem)) : (tx.FixedCount == 0 || GunUnlockBound.HasMovableGun(tx.Problem)));
		InventoryTransaction.PostInsertSnapshot watch = ((automatic == null) ? null : new InventoryTransaction.PostInsertSnapshot(tx));
		bool applied = false;
		bool applicationStarted = false;
		bool validatingSnapshot = false;
		error.Stage = "prepare";
		bool afterInsert = automatic != null;
		Task<GlobalArrangeController.Request?> preparation;
		try
		{
			preparation = ArrangeWork(automatic, delegate(CancellationToken token)
			{
				if (!afterInsert)
				{
					tx.PrepareManaged();
				}
				else
				{
					tx.PrepareManaged(token);
				}
				token.ThrowIfCancellationRequested();
				return (!layered) ? search.Begin(tx.Problem, tx.OriginalPlacements, tx.SessionContext, tx.DefaultOrientation, compactLayout: false) : null;
			});
		}
		catch (Exception exception)
		{
			preparation = Task.FromException<GlobalArrangeController.Request>(exception);
		}
		Track(preparation);
		while (!preparation.IsCompleted)
		{
			yield return null;
			if (automatic != null)
			{
				StopIfChanged();
			}
		}
		Track(null);
		GlobalArrangeController.Request request = null;
		Task<(LayoutResult result, LayoutScore? baseline, string Diagnostic, Native34Solver.SearchProgress progress)> task;
		try
		{
			if (preparation.IsFaulted)
			{
				throw preparation.Exception;
			}
			if (preparation.IsCanceled)
			{
				throw new OperationCanceledException("Detached preparation cancelled.");
			}
			if (!Lifecycle.IsCurrent(generation))
			{
				throw new OperationCanceledException("Mono lifecycle changed during preparation.");
			}
			if (automatic != null)
			{
				if (stillEligible == null || !stillEligible())
				{
					throw new OperationCanceledException("Post-insert request superseded before search.");
				}
			}
			error.Stage = "search-start";
			request = preparation.Result;
			if (request != null)
			{
				MonoLog.Msg(string.Format("Smart arrange request: action={0}, input={1}, nodeBudget={2}, previousNodes={3}", request.Restarted ? "fresh-global" : "resume-frontier", request.InputSignature, request.NodeBudget, request.Session.TotalNodes));
			}
			error.Stage = "solve";
			task = ArrangeWork(automatic, delegate(CancellationToken token)
			{
				if (layered)
				{
					using (BlockSegmentArrangeController blockSegmentArrangeController = new BlockSegmentArrangeController(LayeredFinalResults))
					{
						BlockSegmentArrangeController.Outcome outcome = blockSegmentArrangeController.Arrange(tx.Problem, tx.OriginalPlacements, tx.SessionContext, defaultOrientation: true, null, token, cache: true, routeGunsToCanonical63: true);
						if (!outcome.Applicable)
						{
							throw new InvalidOperationException("Detached layout rejected: " + outcome.Path + ": " + outcome.Reason);
						}
						LayoutResult layoutResult = tx.OrderLayeredInstances(new LayoutResult(Complete: true, outcome.Placements, default(LayoutScore), UsedFallback: false, TimedOut: false, TimeSpan.Zero, outcome.Counts.E, 0));
						long num3 = outcome.Search?.Work ?? 0;
						return ((LayoutResult result, LayoutScore? baseline, string Diagnostic, Native34Solver.SearchProgress progress))new ValueTuple<LayoutResult, LayoutScore?, string, Native34Solver.SearchProgress>(item4: new Native34Solver.SearchProgress(layoutResult, 1, num3, num3, outcome.CandidateCount, outcome.CandidateCount, outcome.CandidateCount, Improved: true, Exhausted: true, CanContinue: false, outcome.Reason), item1: layoutResult, item2: null, item3: "block-segment/" + outcome.Path);
					}
				}
				Native34Solver.SearchProgress searchProgress = request.Session.Advance(request.NodeBudget, request.SolutionBatch, token, null, afterInsert);
				bool collectsDiagnostics = request.Session.CollectsDiagnostics;
				LayoutScore? item3 = (collectsDiagnostics ? new LayoutScore?(DeterministicSolver.Evaluate(tx.Problem, tx.OriginalPlacements)) : ((LayoutScore?)null));
				return (result: tx.OrderInstances(searchProgress.Result, collectsDiagnostics), baseline: item3, Diagnostic: request.Session.Diagnostic, progress: searchProgress);
			});
		}
		catch (OperationCanceledException)
		{
			task = Task.FromCanceled<(LayoutResult, LayoutScore?, string, Native34Solver.SearchProgress)>(new CancellationToken(canceled: true));
		}
		catch (Exception exception2)
		{
			task = Task.FromException<(LayoutResult, LayoutScore?, string, Native34Solver.SearchProgress)>(exception2);
		}
		Track(task);
		while (!task.IsCompleted)
		{
			yield return null;
			if (automatic != null)
			{
				StopIfChanged();
			}
		}
		Track(null);
		try
		{
			if (task.IsFaulted)
			{
				throw task.Exception.InnerException ?? task.Exception;
			}
			if (task.IsCanceled)
			{
				throw new OperationCanceledException("Background solver was cancelled.");
			}
			error.Stage = "pre-apply-validation";
			if (!Lifecycle.IsCurrent(generation))
			{
				throw new OperationCanceledException("Mono lifecycle changed before application; candidate discarded.");
			}
			if (stillEligible != null && !stillEligible())
			{
				throw new OperationCanceledException("Batch target closed/rebound or batch disabled; candidate discarded.");
			}
			(LayoutResult, LayoutScore?, string, Native34Solver.SearchProgress) result = task.Result;
			LayoutResult item = result.Item1;
			notice.CanContinue = result.Item4.CanContinue;
			validatingSnapshot = true;
			tx.AssertSnapshotCurrent();
			validatingSnapshot = false;
			MonoLog.Msg($"Smart arrange search complete: batch={result.Item4.Batch}, newNodes={result.Item4.NewNodes}, totalNodes={result.Item4.TotalNodes}, newCandidates={result.Item4.NewCandidates}, uniqueCandidates={result.Item4.TotalCandidates}, canContinue={result.Item4.CanContinue}, reason={result.Item4.Reason}");
			if (!item.UsedFallback)
			{
				tx.ValidateOrientationPolicy(item.Placements);
			}
			int num = ((!Native34Solver.SameLayout(item.Placements, tx.OriginalPlacements)) ? 1 : 0);
			if (!Native34Solver.ValidateLayout(tx.Problem, item.Placements))
			{
				throw new InvalidOperationException("Native34 final immutable geometry validation failed.");
			}
			if (!item.Complete || item.UsedFallback || num <= 0)
			{
				if (layered)
				{
					WriteResult(tx, tx.OriginalPlacements, "kept-original");
					ArrangeFeedback.Finish(notice, ArrangeOutcome.Unchanged);
					yield break;
				}
				search.Complete(request, tx.Problem, tx.OriginalPlacements);
				WriteResult(tx, tx.OriginalPlacements, "kept-original");
				string text = (item.UsedFallback ? "no-fresh-complete-candidate-original-preserved" : result.Item4.Reason);
				string text2 = ", diagnostics=not-collected";
				LayoutScore? item2 = result.Item2;
				if (item2.HasValue)
				{
					LayoutScore valueOrDefault = item2.GetValueOrDefault();
					(int, int, int) tuple = DeterministicSolver.EvaluateSpaceMetrics(tx.Problem, tx.OriginalPlacements);
					text2 = $", firstDifference={DeterministicSolver.FirstDifferingMetric(tx.Problem, item.Score, valueOrDefault)}, baselineSpace=holes:{tuple.Item1},narrow:{tuple.Item2},ragged:{tuple.Item3}, candidateVisual={VisualSummary(item.Score)}, baselineVisual={VisualSummary(valueOrDefault)}, diagnostic={result.Item3}";
				}
				MonoLog.Msg($"Smart arrange kept original layout: reason={text}, mode={DeterministicSolver.DensityMode(tx.Problem)}, occupancy={DeterministicSolver.OccupancyRatio(tx.Problem):P1}, candidate complete={item.Complete}, timeout={item.TimedOut}, fallback={item.UsedFallback}, candidateSpace=holes:{item.Holes},narrow:{item.NarrowFragments}{text2}");
				ArrangeFeedback.Finish(notice, item.UsedFallback ? ArrangeOutcome.NoCandidate : ArrangeOutcome.Unchanged);
				yield break;
			}
			applicationStarted = true;
			error.Stage = "commit";
			if (stillEligible != null && !stillEligible())
			{
				throw new OperationCanceledException("Batch target no longer eligible at commit.");
			}
			if (automatic != null)
			{
				PostInsertArrange.Applying = true;
			}
			tx.Apply(item.Placements);
			applied = true;
			error.Stage = "post-commit";
			WriteResult(tx, item.Placements, "applied");
			if (!layered)
			{
				search.Complete(request, tx.Problem, item.Placements);
			}
			int num2 = item.Placements.Count((Placement p) => p.Rotated);
			if (!layered)
			{
				string text3 = (result.Item2.HasValue ? (", visual=" + VisualSummary(item.Score) + ", splitGroups=" + DeterministicSolver.DescribeSplits(item.Placements) + ", native34=" + result.Item3) : ", diagnostics=not-collected");
				MonoLog.Msg($"Smart arrange success: mode={DeterministicSolver.DensityMode(tx.Problem)}, occupancy={DeterministicSolver.OccupancyRatio(tx.Problem):P1}, placed={item.Placements.Count}, horizontalExceptions={num2}, holes={item.Holes}, narrowFragments={item.NarrowFragments}, fallback={item.UsedFallback}{text3}");
			}
			ArrangeFeedback.Finish(notice, ArrangeOutcome.Applied);
			try
			{
				if (!Lifecycle.IsCurrent(generation))
				{
					ArrangeUndo.Discard(tx.UndoTarget);
					yield break;
				}
				InsertUndo insertUndo = automatic?.RouteUndo;
				if (insertUndo != null)
				{
					ArrangeUndo.RememberRoutedArrangement(tx.CreateUndo(), undoGroup, insertUndo);
				}
				else
				{
					ArrangeUndo.Remember(tx.CreateUndo(), undoGroup);
				}
			}
			catch (Exception exception3)
			{
				ArrangeUndo.Discard(tx.UndoTarget);
				SortErrorRecord.External("mod-undo-record", exception3);
			}
		}
		catch (Exception ex2)
		{
			search.Reset();
			Exception ex3 = null;
			try
			{
				if (applied)
				{
					tx.RestoreCapturedSnapshot();
				}
			}
			catch (Exception ex4)
			{
				ex3 = ex4;
			}
			WriteResult(tx, tx.OriginalPlacements, applied ? "cancelled-restored" : (applicationStarted ? "application-failed" : "cancelled-before-apply"));
			bool flag = ex2 is InvalidOperationException && ex2.Message.StartsWith("Snapshot guard", StringComparison.Ordinal);
			ArrangeOutcome arrangeOutcome = ((ex3 != null || tx.RollbackException != null) ? ArrangeOutcome.Failed : ((ex2 is OperationCanceledException) ? ArrangeOutcome.Cancelled : ((validatingSnapshot && flag) ? ArrangeOutcome.InventoryChanged : ArrangeOutcome.Failed)));
			ArrangeFeedback.Finish(notice, arrangeOutcome);
			if (arrangeOutcome == ArrangeOutcome.Cancelled && ex3 == null && tx.RollbackException == null)
			{
				MonoLog.Warning("Smart arrange cancelled: " + ex2.Message);
			}
			else
			{
				error.Write(ex2, tx, ex3, arrangeOutcome != ArrangeOutcome.Failed, (arrangeOutcome == ArrangeOutcome.InventoryChanged) ? "guard-rejection" : "failure");
			}
		}
		finally
		{
			if (!Lifecycle.IsCurrent(generation))
			{
				search.Reset();
			}
			if (automatic == null)
			{
				Busy = false;
			}
			else
			{
				PostInsertArrange.Applying = false;
			}
		}
		void StopIfChanged()
		{
			if (automatic != null && !automatic.Cancelled)
			{
				try
				{
					if (Lifecycle.IsCurrent(generation) && watch.Matches())
					{
						return;
					}
				}
				catch (Exception exception4)
				{
					SortErrorRecord.External("post-insert-watch", exception4, warning: true);
				}
				automatic.Cancel();
			}
		}
		void Track(Task? worker)
		{
			if (automatic == null)
			{
				_worker = worker;
			}
			else
			{
				automatic.Worker = worker;
			}
		}
	}

	private static void WriteInputs(InventoryTransaction tx)
	{
		if (tx.DetailedEnabled)
		{
			WriteInputsCore(tx);
		}
	}

	private static void WriteInputsCore(InventoryTransaction tx)
	{
		MonoDiagnostics.TryExport(delegate
		{
			MonoLog.Msg("Smart arrange detail: " + tx.WriteDiagnosticSnapshot());
		});
		MonoDiagnostics.TryExport(delegate
		{
			MonoLog.Msg("Smart arrange exact input: " + tx.WriteExactInput());
		});
	}

	private static void WriteResult(InventoryTransaction tx, IReadOnlyList<Placement> placements, string outcome)
	{
		if (tx.DetailedEnabled)
		{
			WriteResultCore(tx, placements, outcome);
		}
	}

	private static void WriteResultCore(InventoryTransaction tx, IReadOnlyList<Placement> placements, string outcome)
	{
		MonoDiagnostics.TryExport(delegate
		{
			tx.WriteResultSnapshot(placements, outcome);
		});
	}

	internal static void Invalidate()
	{
		Lifecycle.Invalidate();
		GameWork.CancelPendingAndRunning();
		if (!Busy)
		{
			Search.Reset();
		}
	}

	private static string VisualSummary(LayoutScore score)
	{
		return $"typeSplits={-score.NegativeTypeRuns},typeRows={score.SameTypeRowAlignment},typeEdges={score.SameTypeHorizontalContact},cohortSplits={-score.NegativeCohortRuns},cohortRows={score.CohortRowAlignment},cohortEdges={score.CohortHorizontalContact}";
	}
}
