using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace SmartInventoryArrange.Core;

public sealed class BlockSegmentArrangeController : IDisposable
{
	public sealed record Outcome(Placement[] Placements, BlockSegmentChecks.Counts Counts, string Path, bool Accepted, bool Restarted, bool ResultCacheHit, string Reason, int Layer, int CandidateCount, GunUnlockBound.Proof GunBound, DefaultBlockSegmentGenerator.SearchResult? Search, string RankOnlyKey, double GenerationMs, double Tier1Ms, double Tier2Ms, double ReferenceMs, double TotalMs, Canonical63Bridge.Result? Reference, bool Applicable, BudgetPlan Budget)
	{
		public string SafetyNetVisualIssue { get; init; } = "";

		public GenerationWork.Trace? SharedWork { get; init; }

		public int UsableCells { get; init; }

		public int AttemptedLayer { get; init; }

		public double Legacy63Ms { get; init; }

		public double? Legacy63SeedMs { get; init; }

		public double? Legacy63SolveMs { get; init; }

		public string? Legacy63SeedKind { get; init; }

		public double CacheLookupMs { get; init; }
	}

	public const int Direct63UsableCellLimit = 300;

	private readonly GlobalArrangeController _nonDefault = new GlobalArrangeController();

	private readonly FinalLayoutCache? _sessionResults;

	public static int UsableCells(LayoutProblem p)
	{
		int num = 0;
		bool[,] usable = p.Usable;
		int upperBound = usable.GetUpperBound(0);
		int upperBound2 = usable.GetUpperBound(1);
		for (int i = usable.GetLowerBound(0); i <= upperBound; i++)
		{
			for (int j = usable.GetLowerBound(1); j <= upperBound2; j++)
			{
				if (usable[i, j])
				{
					num++;
				}
			}
		}
		return num;
	}

	public BlockSegmentArrangeController(FinalLayoutCache? sessionResults = null)
	{
		_sessionResults = sessionResults;
	}

	public static int LowerBound(LayoutProblem p)
	{
		int num = p.Items.Sum((LayoutItem i) => i.Orientations.Min((Orientation o) => o.Mask.Area)) + p.Fixed.Sum((Placement a) => a.Mask.Area);
		int num2 = 0;
		int num3;
		for (num3 = 0; num3 < p.Height; num3++)
		{
			if (num2 >= num)
			{
				break;
			}
			for (int num4 = 0; num4 < p.Width; num4++)
			{
				if (p.Usable[num4, num3])
				{
					num2++;
				}
			}
		}
		if (p.Fixed.Count != 0)
		{
			return Math.Max(num3, p.Fixed.Max((Placement a) => a.Y + a.Mask.Height));
		}
		return num3;
	}

	public Outcome Arrange(LayoutProblem input, IReadOnlyList<Placement> original, string context, bool defaultOrientation, BudgetPlan? work = null, CancellationToken cancel = default(CancellationToken), bool cache = true, bool routeGunsToCanonical63 = false)
	{
		bool flag = defaultOrientation && routeGunsToCanonical63 && GunUnlockBound.HasMovableGun(input);
		if (!defaultOrientation || !cache || work.HasValue || _sessionResults == null)
		{
			return ArrangeCore(input, original, context, defaultOrientation, work, cancel, flag);
		}
		cancel.ThrowIfCancellationRequested();
		string key = FinalLayoutCache.Key(input, defaultOrientation, flag ? "block-segment-rc/59fa9a0/fifo32-v1/direct-gun-63" : "block-segment-rc/59fa9a0/fifo32-v1");
		if (_sessionResults.TryGet(key, out long epoch, out FinalLayoutCache.Entry value))
		{
			Placement[] placements = FinalLayoutCache.Detach(value.Placements);
			int usableCells = UsableCells(input);
			return new Outcome(placements, value.Counts, value.Path, value.Accepted, Restarted: false, ResultCacheHit: true, value.Reason, value.Layer, value.Candidates, value.GunBound, null, value.RankOnlyKey, 0.0, 0.0, 0.0, 0.0, 0.0, null, Applicable: true, BudgetPlan.Zero)
			{
				UsableCells = usableCells,
				SafetyNetVisualIssue = value.SafetyNetVisualIssue,
				Legacy63SeedKind = value.SeedKind,
				AttemptedLayer = value.AttemptedLayer,
				CacheLookupMs = 0.0
			};
		}
		Outcome outcome = ArrangeCore(input, original, context, defaultOrientation: true, null, cancel, flag);
		cancel.ThrowIfCancellationRequested();
		_sessionResults.Publish(key, epoch, outcome);
		return outcome;
	}

	private Outcome ArrangeCore(LayoutProblem input, IReadOnlyList<Placement> original, string context, bool defaultOrientation, BudgetPlan? work, CancellationToken cancel, bool directGun)
	{
		BudgetPlan budget = work ?? BudgetPlan.Research(input);
		if (budget.RootSlice < 1 || budget.MaxRootSlice < budget.RootSlice || budget.Slab < 0 || budget.Columns < 0 || budget.Compatibility < 0 || budget.CompatibilityExtension < 0 || budget.CertifiedColumns < 0)
		{
			throw new ArgumentOutOfRangeException("work");
		}
		if (!defaultOrientation)
		{
			GlobalArrangeController.Request request = _nonDefault.Begin(input, original, context, defaultOrientationVisuals: false);
			try
			{
				Native34Solver.SearchProgress searchProgress = request.Session.Advance(request.NodeBudget, request.SolutionBatch, cancel);
				if (!searchProgress.Result.Complete)
				{
					throw new InvalidOperationException("Incomplete non-default result");
				}
				Placement[] array = searchProgress.Result.Placements.ToArray();
				_nonDefault.Complete(request, input, array);
				return new Outcome(array, BlockSegmentChecks.Measure(input, array), "legacy-non-default", Accepted: false, request.Restarted, ResultCacheHit: false, searchProgress.Reason, 0, 0, new GunUnlockBound.Proof(0, 0, 0, "off", Truncated: false), null, "", 0.0, 0.0, 0.0, 0.0, 0.0, null, Applicable: true, budget);
			}
			catch
			{
				_nonDefault.Reset();
				throw;
			}
		}
		cancel.ThrowIfCancellationRequested();
		int cells = UsableCells(input);
		if (directGun || cells <= 300)
		{
			Canonical63Bridge.Result result = Canonical63Bridge.Run(input, cancel);
			string text = BlockSegmentChecks.Validate(input, result.Placements, requireConnected: false);
			BlockSegmentChecks.Counts counts = BlockSegmentChecks.Measure(input, result.Placements);
			return new Outcome(result.Placements, counts, "direct-31763", Accepted: false, result.Restarted, ResultCacheHit: false, (text.Length == 0) ? result.Reason : ("invalid-direct-31763:" + text), 0, 0, new GunUnlockBound.Proof(0, 0, 0, "not-run", Truncated: false), null, "", 0.0, 0.0, 0.0, 0.0, 0.0, null, text.Length == 0, budget)
			{
				UsableCells = cells,
				Legacy63SeedKind = result.SeedKind
			};
		}
		GenerationWork ledger = new GenerationWork(input.Usable.Length);
		LayoutProblem normalized = null;
		GunUnlockBound.Proof gun = new GunUnlockBound.Proof(0, 0, 0, "not-completed", Truncated: true);
		int hmin = 0;
		int heightLimit = input.Height;
		int attemptedLayer = 0;
		Canonical63Bridge.Result reference = null;
		BlockSegmentChecks.Counts oldCounts = null;
		DefaultBlockSegmentGenerator.SearchResult search = null;
		int count = 0;
		try
		{
			long num = 50000 + 60L * (long)input.Usable.Length + 1000L * (long)(input.Items.Count + input.Fixed.Count);
			foreach (LayoutItem item in input.Items)
			{
				foreach (Orientation orientation in item.Orientations)
				{
					num += 220L * (long)orientation.Mask.Area + 800;
				}
			}
			ledger.Debit(WorkStage.Setup, num);
			LayoutProblem layoutProblem = Problem();
			ledger.Debit(WorkStage.Admission, 50000 + 350L * (long)layoutProblem.Usable.Length + 650L * (long)(layoutProblem.Items.Count + layoutProblem.Fixed.Count));
			ledger.Debit(WorkStage.Proof, 250L * (long)layoutProblem.Usable.Length + 250L * (long)layoutProblem.Items.Count);
			hmin = LowerBound(layoutProblem);
			gun = GunUnlockBound.Analyze(layoutProblem, ledger);
			if (budget.MaxHeights > 0 && (budget.Slab > 0 || budget.Columns > 0))
			{
				attemptedLayer = 1;
				using DefaultBlockSegmentGenerator defaultBlockSegmentGenerator = new DefaultBlockSegmentGenerator(layoutProblem, budget, cancel, ledger);
				long num2 = layoutProblem.Items.Where((LayoutItem i) => i.Orientations[0].Mask.Area != i.Orientations[0].Mask.Width * i.Orientations[0].Mask.Height).Sum((Func<LayoutItem, long>)((LayoutItem i) => i.Area));
				long num3 = Math.Max(1L, ((IEnumerable<LayoutItem>)layoutProblem.Items).Sum((Func<LayoutItem, long>)((LayoutItem i) => i.Area)));
				long num4 = Math.Max(8L, 44 - 76 * num2 / num3);
				long num5 = budget.Slab;
				long num6 = budget.Columns;
				long num7 = 0L;
				for (int num8 = hmin; num8 <= heightLimit && num8 - hmin < budget.MaxHeights; num8++)
				{
					cancel.ThrowIfCancellationRequested();
					long used = ledger.Used;
					long num9 = ((num8 < heightLimit && num8 - hmin + 1 < budget.MaxHeights) ? (ledger.Remaining * 88 / 100) : ledger.Remaining);
					long quotaNs = ((num6 <= 0) ? num9 : (num9 * num4 / 100));
					if (num5 > 0)
					{
						attemptedLayer = 1;
						search = defaultBlockSegmentGenerator.Search(num8, num5, columns: false, Certificate, optional: true, quotaNs);
						num5 -= search.Work - num7;
						num7 = search.Work;
						Outcome outcome = Admit(search.Candidates, 1);
						if (outcome != null)
						{
							return outcome;
						}
						if (ledger.Exhausted)
						{
							break;
						}
						defaultBlockSegmentGenerator.Retain((DefaultBlockSegmentGenerator.Candidate _) => false);
					}
					if (num6 > 0 && num8 <= heightLimit)
					{
						attemptedLayer = 2;
						defaultBlockSegmentGenerator.Expand();
						long num10 = ledger.Used - used;
						long quotaNs2 = Math.Max(0L, (num8 >= heightLimit) ? ledger.Remaining : (num9 - num10));
						search = defaultBlockSegmentGenerator.Search(num8, num6, columns: true, Certificate, optional: true, quotaNs2);
						num6 -= search.Work - num7;
						num7 = search.Work;
						Outcome outcome2 = Admit(search.Candidates, 2);
						if (outcome2 != null)
						{
							return outcome2;
						}
						if (ledger.Exhausted)
						{
							break;
						}
						defaultBlockSegmentGenerator.Retain((DefaultBlockSegmentGenerator.Candidate _) => false);
						defaultBlockSegmentGenerator.ReturnToSlabs();
					}
					if (num5 <= 0 && num6 <= 0)
					{
						break;
					}
				}
			}
		}
		catch (GenerationWork.Exhaustion)
		{
		}
		GetReference();
		return Save(reference.Placements.ToArray(), oldCounts, "fallback-31763", accepted: false, ledger.Exhausted ? "shared-work-limit" : ((count > 0) ? "hard-conditions-failed" : ((search == null) ? "zero-generator-allowance" : ((search.BudgetHit || search.WorkLimitHit) ? "search-slice-limit" : "no-complete-witness"))), 0, "");
		Outcome? Admit(DefaultBlockSegmentGenerator.Candidate[] candidates, int layer)
		{
			count += candidates.Length;
			DefaultBlockSegmentGenerator.Candidate[] array2 = candidates.Where(Certificate).ToArray();
			string path = "skip-reference";
			string reason = "all-hard-lower-bounds";
			if (array2.Length == 0)
			{
				if (candidates.Length == 0)
				{
					return null;
				}
				GetReference();
				array2 = candidates.Where(Pass).ToArray();
				if (array2.Length == 0)
				{
					return null;
				}
				path = "compute-reference";
				reason = "passed-canonical-31763";
			}
			else if (reference != null)
			{
				path = "compute-reference";
				reason = "all-hard-lower-bounds-after-reference";
			}
			DefaultBlockSegmentGenerator.Candidate candidate = array2[0];
			DefaultBlockSegmentGenerator.Candidate candidate2 = candidate;
			foreach (DefaultBlockSegmentGenerator.Candidate item2 in array2.Skip(1))
			{
				int num11 = BlockSegmentChecks.Compare(item2.Counts, candidate2.Counts);
				if (num11 < 0 || (num11 == 0 && StringComparer.Ordinal.Compare(item2.Key, candidate2.Key) < 0))
				{
					candidate2 = item2;
				}
			}
			return Save(candidate.Placements, candidate.Counts, path, accepted: true, reason, layer, candidate2.Key);
		}
		bool Certificate(DefaultBlockSegmentGenerator.Candidate c)
		{
			return GunUnlockBound.Certifies(c.Counts, hmin, gun.Value);
		}
		void GetReference()
		{
			if (!(reference != null))
			{
				reference = Canonical63Bridge.Run(input, cancel);
				oldCounts = BlockSegmentChecks.Measure(Problem(), reference.Placements);
				heightLimit = Math.Min(heightLimit, oldCounts.H);
			}
		}
		bool Pass(DefaultBlockSegmentGenerator.Candidate c)
		{
			if ((object)oldCounts != null)
			{
				BlockSegmentChecks.Counts counts2 = oldCounts;
				if (c.Counts.H <= counts2.H && c.Counts.B <= counts2.B && c.Counts.E <= counts2.E)
				{
					return c.Counts.GunUnlock <= counts2.GunUnlock;
				}
			}
			return false;
		}
		LayoutProblem Problem()
		{
			return normalized ?? (normalized = CanonicalLegacy.Normalize(input));
		}
		Outcome Save(Placement[] q, BlockSegmentChecks.Counts c, string path, bool accepted, string reason, int layer, string rankOnlyKey)
		{
			LayoutProblem p = Problem();
			string text2 = (accepted ? "" : BlockSegmentChecks.Validate(p, q, requireConnected: false));
			bool flag = text2 == "";
			string text3 = "";
			if (!accepted && flag)
			{
				text3 = BlockSegmentChecks.Validate(p, q);
				if (!c.AllFreeBottomConnected)
				{
					text3 = text3 + ((text3.Length == 0) ? "" : ";") + "free-space-not-bottom-connected";
				}
			}
			if (!flag)
			{
				reason = reason + ";invalid-safety-net:" + text2;
			}
			GenerationWork.Trace trace = ledger.GetTrace();
			return new Outcome(q, c, path, accepted, Restarted: true, ResultCacheHit: false, reason, layer, count, gun, search, rankOnlyKey, 0.0, 0.0, 0.0, 0.0, 0.0, reference, flag, budget)
			{
				SafetyNetVisualIssue = text3,
				SharedWork = trace,
				UsableCells = cells,
				AttemptedLayer = attemptedLayer,
				Legacy63SeedKind = reference?.SeedKind
			};
		}
	}

	public void Dispose()
	{
		_nonDefault.Dispose();
	}
}
