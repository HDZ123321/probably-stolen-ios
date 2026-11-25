using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartInventoryArrange.Core;

internal static class ClosedInsertSelection
{
	internal sealed record Trial(int Rank, InsertPlanner.Pass Pass, int Nodes);

	internal sealed record Candidate(int Rank, InsertPlan Plan, int Units, int Moved);

	internal sealed class Decision
	{
		private readonly Trial[] _trials;

		private readonly int _required;

		private int _next;

		private Trial? _pending;

		internal Candidate? Best { get; private set; }

		internal bool Complete => Best?.Plan.IncomingIds.Length == _required;

		internal Decision(int rankedCount, int required)
		{
			if (required < 1)
			{
				throw new ArgumentOutOfRangeException("required");
			}
			_trials = Trials(rankedCount).ToArray();
			_required = required;
		}

		internal Trial? Take()
		{
			if (_pending != null)
			{
				throw new InvalidOperationException("Closed insertion ticket is already pending.");
			}
			if (!Complete && _next != _trials.Length)
			{
				return _pending = _trials[_next++];
			}
			return null;
		}

		internal void Offer(Trial trial, Candidate? candidate)
		{
			if ((object)_pending != trial || (candidate != null && (candidate.Rank != trial.Rank || candidate.Plan.IncomingIds.Length > _required || candidate.Plan.Nodes > trial.Nodes || (trial.Pass == InsertPlanner.Pass.LocalOnly && candidate.Plan.LocalProbes > 4096))))
			{
				throw new InvalidOperationException("Closed insertion result did not match its budgeted ticket.");
			}
			_pending = null;
			Best = Choose(Best, candidate);
		}
	}

	internal const int LocalPages = 5;

	internal const int PrimaryGlobalNodes = 250000;

	internal const int SecondaryGlobalNodes = 125000;

	internal static IEnumerable<int> NativeTabOrder(int count, int selected)
	{
		if (selected >= 0 && selected < count)
		{
			yield return selected;
		}
		for (int i = count - 1; i >= 0; i--)
		{
			if (i != selected)
			{
				yield return i;
			}
		}
	}

	internal static IEnumerable<Trial> Trials(int rankedCount)
	{
		for (int i = 0; i < Math.Min(rankedCount, 5); i++)
		{
			yield return new Trial(i, InsertPlanner.Pass.LocalOnly, 0);
		}
		if (rankedCount > 0)
		{
			yield return new Trial(0, InsertPlanner.Pass.GlobalOnly, 250000);
		}
		if (rankedCount > 1)
		{
			yield return new Trial(1, InsertPlanner.Pass.GlobalOnly, 125000);
		}
	}

	internal static Candidate? Choose(Candidate? previous, Candidate? next)
	{
		if (next == null || next.Plan.IncomingIds.Length == 0)
		{
			return previous;
		}
		if (previous == null)
		{
			return next;
		}
		int num = next.Plan.IncomingIds.Length.CompareTo(previous.Plan.IncomingIds.Length);
		if (num == 0)
		{
			num = next.Units.CompareTo(previous.Units);
		}
		if (num == 0)
		{
			num = previous.Moved.CompareTo(next.Moved);
		}
		if (num == 0)
		{
			num = previous.Rank.CompareTo(next.Rank);
		}
		if (num <= 0)
		{
			return previous;
		}
		return next;
	}

	internal static Candidate? Run(Trial trial, LayoutProblem problem, Placement[] original, LayoutItem[] incoming, IReadOnlyDictionary<string, int> units, Func<bool> cancelled)
	{
		InsertPlan insertPlan = InsertPlanner.Plan(problem, original, incoming, cancelled, Math.Max(1, trial.Nodes), null, trial.Pass);
		if (!insertPlan.Complete)
		{
			return null;
		}
		Dictionary<string, Placement> positions = original.ToDictionary<Placement, string>((Placement p) => p.StableId, StringComparer.Ordinal);
		int moved = insertPlan.Placements.Count((Placement p) => positions.TryGetValue(p.StableId, out var value) && (p.X != value.X || p.Y != value.Y || p.GameOrientation != value.GameOrientation || p.Mask.Signature != value.Mask.Signature));
		return new Candidate(trial.Rank, insertPlan, insertPlan.IncomingIds.Sum((string id) => units[id]), moved);
	}
}
