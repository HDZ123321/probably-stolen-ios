using System;
using System.Collections.Generic;
using System.Linq;
using SmartInventoryArrange.Migration.Compatibility;
using SmartInventoryArrange.Serialization;

namespace SmartInventoryArrange.Core;

public sealed class GlobalArrangeController : IDisposable
{
	public sealed record Request(Native34Solver.SearchSession Session, bool Restarted, long Generation, string InputSignature, int NodeBudget, int SolutionBatch);

	private Native34Solver.SearchSession? _session;

	private string? _problem;

	private string? _expectedPose;

	private string? _context;

	private long _generation;

	private bool _pending;

	private bool _defaultVisuals;

	private bool _compactLayout;

	public int InitialNodeBudget { get; init; } = 250000;

	public int ContinueNodeBudget { get; init; } = 25000;

	public int SolutionBatch { get; init; } = 64;

	public Request Begin(LayoutProblem p, IReadOnlyList<Placement> original, string context)
	{
		return Begin(p, original, context, defaultOrientationVisuals: false);
	}

	public Request Begin(LayoutProblem p, IReadOnlyList<Placement> original, string context, bool defaultOrientationVisuals)
	{
		return Begin(p, original, context, defaultOrientationVisuals, compactLayout: true);
	}

	internal Request Begin(LayoutProblem p, IReadOnlyList<Placement> original, string context, bool defaultOrientationVisuals, bool compactLayout)
	{
		compactLayout = compactLayout && defaultOrientationVisuals && p.Fixed.Count == 0;
		if (_pending)
		{
			throw new InvalidOperationException("Previous request still pending.");
		}
		string text = ProblemSignature(p);
		string text2 = Native34Solver.Key(original);
		bool flag = _session == null || text != _problem || text2 != _expectedPose || context != _context || defaultOrientationVisuals != _defaultVisuals || compactLayout != _compactLayout;
		if (flag)
		{
			_session?.Dispose();
			_session = new Native34Solver
			{
				DefaultOrientationVisuals = defaultOrientationVisuals,
				UseCompactDefaultLayout = compactLayout
			}.CreateSession(p, original);
			_defaultVisuals = defaultOrientationVisuals;
			_compactLayout = compactLayout;
			_problem = text;
			_context = context;
			_expectedPose = text2;
			_generation++;
		}
		_session.SetCompactContinuationInput(flag ? null : original);
		_pending = true;
		return new Request(_session, flag, _generation, text, flag ? InitialNodeBudget : ContinueNodeBudget, SolutionBatch);
	}

	public void Complete(Request request, LayoutProblem p, IReadOnlyList<Placement> output)
	{
		if (!_pending || request.Generation != _generation || request.Session != _session || ProblemSignature(p) != _problem)
		{
			throw new InvalidOperationException("Stale search-session completion.");
		}
		if (!Native34Solver.ValidateLayout(p, output))
		{
			throw new InvalidOperationException("Illegal completed output.");
		}
		_expectedPose = Native34Solver.Key(output);
		_pending = false;
	}

	public void Reset()
	{
		_session?.Dispose();
		_session = null;
		_problem = (_expectedPose = (_context = null));
		_pending = false;
		_generation++;
	}

	public void Dispose()
	{
		Reset();
	}

	public static string ProblemSignature(LayoutProblem p)
	{
		List<bool> list = new List<bool>();
		for (int i = 0; i < p.Height; i++)
		{
			for (int j = 0; j < p.Width; j++)
			{
				list.Add(p.Usable[j, i]);
			}
		}
		return FingerprintHashCompat.UpperHex(FingerprintHashCompat.Sha256(GameJson.SerializeToUtf8Bytes(new
		{
			Width = p.Width,
			Height = p.Height,
			usable = list,
			fixedItems = from q in p.Fixed.OrderBy<Placement, string>((Placement q) => q.StableId, StringComparer.Ordinal)
				select new
				{
					StableId = q.StableId,
					X = q.X,
					Y = q.Y,
					GameOrientation = q.GameOrientation,
					Category = q.Category,
					mask = q.Mask.Signature
				},
			items = from layoutItem in p.Items.OrderBy<LayoutItem, string>((LayoutItem layoutItem) => layoutItem.StableId, StringComparer.Ordinal)
				select new
				{
					StableId = layoutItem.StableId,
					ItemId = layoutItem.ItemId,
					PrimaryCategory = layoutItem.PrimaryCategory,
					VisualPriority = layoutItem.VisualPriority,
					categories = layoutItem.Categories.OrderBy<string, string>((string c) => c, StringComparer.Ordinal),
					orientations = from o in layoutItem.Orientations.OrderBy((Orientation o) => o.GameOrientation).ThenBy<Orientation, string>((Orientation o) => o.Mask.Signature, StringComparer.Ordinal)
						select new
						{
							GameOrientation = o.GameOrientation,
							mask = o.Mask.Signature
						}
				},
			categoryOrder = from k in p.CategoryOrder.OrderBy<KeyValuePair<string, int>, string>((KeyValuePair<string, int> k) => k.Key, StringComparer.Ordinal)
				select new { k.Key, k.Value }
		})));
	}
}
