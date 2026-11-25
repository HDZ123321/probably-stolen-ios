using System;
using System.Collections.Generic;

namespace SmartInventoryArrange.Core;

internal sealed class InsertWork
{
	internal enum Stage
	{
		Direct,
		LocalSetup,
		LocalProbe,
		GlobalSetup,
		Seed,
		Route,
		Node,
		Score,
		Output,
		Template,
		TemplatePacking,
		ShelfProbe,
		RouteChoices,
		Input,
		Feasibility,
		Subsets,
		TemplateOrder,
		InterlockProbe,
		UnitTail,
		ChoiceOrder,
		CandidateKey,
		RankCandidate,
		PagePrelude,
		LandingProbe
	}

	internal sealed class Page
	{
		private readonly InsertWork _owner;

		private readonly long _ceiling;

		private readonly long _cells;

		private readonly long _items;

		internal bool Stopped { get; private set; }

		internal bool Proof => _owner.Proof;

		internal bool FastShelf => _owner.FastShelf;

		internal void NoteEarlyStop()
		{
			_owner.NoteEarlyStop();
		}

		internal Page(InsertWork owner, long cells, long items, long ceiling)
		{
			_owner = owner;
			_ceiling = ceiling;
			_cells = cells;
			_items = items;
		}

		internal bool Try(Stage stage, int units = 0)
		{
			long num = stage switch
			{
				Stage.Direct => 240 + (long)units * 45L, 
				Stage.LocalSetup => 9000 + _cells * 70 + _items * 240, 
				Stage.LocalProbe => 1300 + _cells * 4 + (long)units * 78L, 
				Stage.GlobalSetup => 160000 + _cells * 1350 + _items * 12000 + (long)units * 6000L, 
				Stage.Seed => 82000 + _cells * 480 + _items * 2200, 
				Stage.Route => 108000 + _cells * 1400 + _items * 8500, 
				Stage.Node => 6900 + _cells * 55 + _items * 200, 
				Stage.Score => 55000 + _cells * 400 + _items * 1700, 
				Stage.Output => 130000 + _cells * 1500 + _items * 8000 + units * (24000 + _items * 80), 
				Stage.Template => 2000 + _cells * 3 + (long)units * 740L, 
				Stage.TemplatePacking => 2800 + units * (420 + _cells / 4), 
				Stage.ShelfProbe => 480 + (long)units * 24L, 
				Stage.RouteChoices => 280 + (long)units * 100L, 
				Stage.Input => 21000 + _cells * 190 + _items * 2700 + (long)units * 240L, 
				Stage.Feasibility => 17000 + _cells * 54 + (long)units * 550L, 
				Stage.Subsets => 9000 + _items * 210 + (long)units * 340L, 
				Stage.TemplateOrder => 2600 + (long)units * 1800L, 
				Stage.InterlockProbe => 340 + (long)units * 48L, 
				Stage.UnitTail => 22000 + _cells * 250 + (long)units * 1900L, 
				Stage.ChoiceOrder => 1500 + (long)units * 400L, 
				Stage.CandidateKey => 11000 + _items * 440, 
				Stage.RankCandidate => 140000 + _cells * 2600 + _items * 13000, 
				Stage.PagePrelude => 11000 + _cells * 75 + (long)units * 940L, 
				Stage.LandingProbe => 200 + (long)units * 40L, 
				_ => throw new ArgumentOutOfRangeException("stage"), 
			};
			if (Stopped)
			{
				return false;
			}
			if (num > _ceiling - _owner.Used)
			{
				Stopped = true;
				_owner.BudgetStopped = true;
				_owner.FirstUnpaidNs = Math.Min(_owner.FirstUnpaidNs, _owner.Used + num);
				return false;
			}
			_owner.Used += num;
			_owner._debits[(int)stage] += num;
			return true;
		}
	}

	private readonly long[] _debits = new long[24];

	internal long Limit { get; private set; }

	internal long Used { get; private set; }

	internal bool Proof { get; }

	internal bool FastShelf { get; }

	internal bool BudgetStopped { get; private set; }

	internal long FirstUnpaidNs { get; private set; } = long.MaxValue;

	internal int EarlyStops { get; private set; }

	internal long Remaining => Limit - Used;

	internal IReadOnlyList<long> Debits => _debits;

	internal void NoteEarlyStop()
	{
		EarlyStops++;
	}

	internal InsertWork(int equivalentMs)
		: this(equivalentMs, proof: true)
	{
	}

	internal InsertWork(int equivalentMs, bool proof)
		: this((long)equivalentMs * 1000000L, proof)
	{
	}

	internal InsertWork(long exactNs, bool proof)
		: this(exactNs, proof, fastShelf: true)
	{
	}

	internal InsertWork(long exactNs, bool proof, bool fastShelf)
	{
		Proof = proof;
		FastShelf = fastShelf;
		if (exactNs < 0)
		{
			throw new ArgumentOutOfRangeException("exactNs");
		}
		Limit = exactNs;
	}

	internal void ExtendTo(int equivalentMs)
	{
		long num = (long)equivalentMs * 1000000L;
		if (num < Used)
		{
			throw new ArgumentOutOfRangeException("equivalentMs");
		}
		Limit = num;
	}

	internal Page For(LayoutProblem board, int incoming, long reserveNs = 0L)
	{
		return For((long)board.Width * (long)board.Height, board.Items.Count + board.Fixed.Count + incoming, reserveNs);
	}

	internal Page For(long cells, int items, long reserveNs = 0L)
	{
		return new Page(this, cells, items, Math.Max(Used, Limit - Math.Max(0L, reserveNs)));
	}
}
