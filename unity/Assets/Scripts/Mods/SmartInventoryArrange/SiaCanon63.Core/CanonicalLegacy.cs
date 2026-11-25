using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using SiaCanon63.Migration.Compatibility;

namespace SiaCanon63.Core;

public static class CanonicalLegacy
{
	public sealed record Output(LayoutProblem Problem, IReadOnlyList<Placement> Placements, string ProblemKey, bool Restarted, long BootstrapNodes, long ReferenceNodes, double BootstrapMs, double ReferenceMs, bool EngineUsedFallback, string Reason)
	{
		public string CanonicalSeedHash { get; init; } = "";

		public string SeedKind { get; init; } = "";
	}

	public const int NodeBudget = 250000;

	public const int SolutionBatch = 64;

	public static LayoutProblem Normalize(LayoutProblem input)
	{
		LayoutItem[] items = input.Items.OrderBy<LayoutItem, string>((LayoutItem i) => i.ItemId, StringComparer.Ordinal).ThenBy<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal).Select(delegate(LayoutItem i)
		{
			Orientation[] array = (from o in i.Orientations.OrderBy((Orientation o) => o.GameOrientation).ThenBy<Orientation, string>((Orientation o) => o.Mask.Signature, StringComparer.Ordinal)
				select new Orientation(o.GameOrientation, Copy(o.Mask), o.Rotated)).ToArray();
			if (array.Length == 0)
			{
				throw new ArgumentException("Missing allowed mask: " + i.StableId);
			}
			if (!i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal) && array.Any((Orientation o) => o.GameOrientation != 0))
			{
				throw new ArgumentException("Canonical default path received non-default ordinary pose: " + i.StableId);
			}
			Orientation orientation = array.FirstOrDefault((Orientation o) => o.GameOrientation == 0) ?? array[0];
			return new LayoutItem
			{
				StableId = i.StableId,
				ItemId = i.ItemId,
				PrimaryCategory = i.PrimaryCategory,
				Categories = i.Categories.OrderBy<string, string>((string c) => c, StringComparer.Ordinal).ToArray(),
				VisualPriority = i.VisualPriority,
				Orientations = array,
				OriginalX = 0,
				OriginalY = 0,
				OriginalOrientation = orientation.GameOrientation,
				OriginalMask = orientation.Mask
			};
		})
			.ToArray();
		return new LayoutProblem
		{
			Width = input.Width,
			Height = input.Height,
			Usable = (bool[,])input.Usable.Clone(),
			Items = items,
			Fixed = (from q in input.Fixed.OrderBy<Placement, string>((Placement q) => q.StableId, StringComparer.Ordinal)
				select q with
				{
					Mask = Copy(q.Mask)
				}).ToArray(),
			CategoryOrder = input.CategoryOrder.OrderBy<KeyValuePair<string, int>, string>((KeyValuePair<string, int> p) => p.Key, StringComparer.Ordinal).ToDictionary<KeyValuePair<string, int>, string, int>((KeyValuePair<string, int> p) => p.Key, (KeyValuePair<string, int> p) => p.Value, StringComparer.Ordinal)
		};
		static ShapeMask Copy(ShapeMask m)
		{
			return new ShapeMask(m.Cells);
		}
	}

	public static string Key(LayoutProblem p)
	{
		return GlobalArrangeController.ProblemSignature(Normalize(p));
	}

	public static Output Cold(LayoutProblem input, IReadOnlyList<Placement>? generated = null, CancellationToken cancel = default(CancellationToken))
	{
		return RunNormalized(Normalize(input), generated, cancel);
	}

	internal static Output RunNormalized(LayoutProblem p, IReadOnlyList<Placement>? generated, CancellationToken cancel)
	{
		using (Native34Solver.RefillResources.Enter(p.Items.Count))
		{
			DeterministicSolver.ValidateProblem(p);
			string problemKey = GlobalArrangeController.ProblemSignature(p);
			cancel.ThrowIfCancellationRequested();
			Stopwatch stopwatch = Stopwatch.StartNew();
			Placement[] array = generated?.OrderBy<Placement, string>((Placement q) => q.StableId, StringComparer.Ordinal).ToArray() ?? CanonicalSeedPacking.TryPack(p);
			if (array == null)
			{
				double totalMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
				stopwatch.Restart();
				using Native34Solver.SearchSession searchSession = new Native34Solver
				{
					DefaultOrientationVisuals = true
				}.CreateFixedPlacementSession(p);
				Native34Solver.SearchProgress searchProgress = searchSession.Advance(250000, 64, cancel);
				if (!searchProgress.Result.Complete || BlockSegmentChecks.Validate(p, searchProgress.Result.Placements, requireConnected: false) != "")
				{
					throw new InvalidOperationException("CANONICAL_58_NO_LEGAL_RESULT: " + searchProgress.Reason);
				}
				return new Output(p, searchProgress.Result.Placements.OrderBy<Placement, string>((Placement q) => q.StableId, StringComparer.Ordinal).ToArray(), problemKey, Restarted: true, 0L, searchProgress.TotalNodes, totalMilliseconds, stopwatch.Elapsed.TotalMilliseconds, searchProgress.Result.UsedFallback, searchProgress.Reason)
				{
					SeedKind = "fresh-only-after-greedy-miss"
				};
			}
			if (BlockSegmentChecks.Validate(p, array, requireConnected: false) != "")
			{
				throw new InvalidOperationException("Invalid canonical 3.17.58 seed");
			}
			double totalMilliseconds2 = stopwatch.Elapsed.TotalMilliseconds;
			stopwatch.Restart();
			using GlobalArrangeController globalArrangeController = new GlobalArrangeController();
			GlobalArrangeController.Request request = globalArrangeController.Begin(p, array, "block-segment-canonical-31758", defaultOrientationVisuals: true);
			if (!request.Restarted)
			{
				throw new InvalidOperationException("Canonical 3.17.58 reused its session");
			}
			try
			{
				Native34Solver.SearchProgress searchProgress2 = request.Session.Advance(request.NodeBudget, request.SolutionBatch, cancel);
				if (!searchProgress2.Result.Complete || BlockSegmentChecks.Validate(p, searchProgress2.Result.Placements, requireConnected: false) != "")
				{
					throw new InvalidOperationException("Canonical 3.17.58 returned illegal result");
				}
				Placement[] array2 = searchProgress2.Result.Placements.OrderBy<Placement, string>((Placement q) => q.StableId, StringComparer.Ordinal).ToArray();
				globalArrangeController.Complete(request, p, array2);
				string canonicalSeedHash = FingerprintHashCompat.UpperHex(FingerprintHashCompat.Sha256(Encoding.UTF8.GetBytes(Native34Solver.Key(array))));
				return new Output(p, array2, problemKey, Restarted: true, 0L, searchProgress2.TotalNodes, totalMilliseconds2, stopwatch.Elapsed.TotalMilliseconds, searchProgress2.Result.UsedFallback, searchProgress2.Reason)
				{
					CanonicalSeedHash = canonicalSeedHash,
					SeedKind = ((generated == null) ? "greedy" : "generated")
				};
			}
			catch
			{
				globalArrangeController.Reset();
				throw;
			}
		}
	}
}
