using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartInventoryArrange.Core;

internal sealed class LocalInsertPlanner
{
	private readonly record struct IncomingSlot(Cell Position, Orientation? Orientation);

	private readonly record struct NearestCells(Cell Origin, int Width, int Height, bool Exact)
	{
		public struct Enumerator
		{
			private readonly Cell _origin;

			private readonly int _width;

			private readonly int _height;

			private readonly bool _exact;

			private int _distance;

			private int _row;

			private int _right;

			private bool _pending;

			public Cell Current { get; private set; }

			internal Enumerator(Cell p, int w, int h, bool exact)
			{
				_origin = p;
				_width = w;
				_height = h;
				_exact = exact;
				_distance = 0;
				_row = Math.Max(0, p.Y);
				_pending = false;
				_right = 0;
				Current = default(Cell);
			}

			public bool MoveNext()
			{
				if (_exact)
				{
					if (_distance++ != 0)
					{
						return false;
					}
					Current = _origin;
					return true;
				}
				if (_pending)
				{
					_pending = false;
					Current = new Cell(_right, _row - 1);
					return true;
				}
				while (_distance <= _width + _height - 2)
				{
					int num = Math.Min(_height - 1, _origin.Y + _distance);
					while (_row <= num)
					{
						int num2 = _row++;
						int num3 = _distance - Math.Abs(num2 - _origin.Y);
						int num4 = _origin.X - num3;
						int num5 = _origin.X + num3;
						bool flag = num3 != 0 && num5 >= 0 && num5 < _width;
						if (num4 >= 0 && num4 < _width)
						{
							_right = num5;
							_pending = flag;
							Current = new Cell(num4, num2);
							return true;
						}
						if (flag)
						{
							Current = new Cell(num5, num2);
							return true;
						}
					}
					_distance++;
					_row = Math.Max(0, _origin.Y - _distance);
				}
				return false;
			}
		}

		public Enumerator GetEnumerator()
		{
			return new Enumerator(Origin, Width, Height, Exact);
		}
	}

	internal const int ProbeLimit = 4096;

	private readonly LayoutProblem _board;

	private readonly Placement[] _residents;

	private readonly LayoutItem[] _incoming;

	private readonly int[] _requestOrder;

	private readonly Func<bool> _cancelled;

	private readonly InsertWork.Page? _work;

	private readonly Cell _drop;

	private readonly bool _exactDrop;

	private readonly int[,] _owner;

	private readonly bool[,] _reserved;

	private readonly bool[] _moving;

	private readonly bool _hasStaticBlocks;

	private readonly List<int> _blockers = new List<int>(2);

	private readonly IncomingSlot[] _incomingPoses;

	private readonly Cell[] _residentPositions;

	private readonly Dictionary<(ShapeMask Mask, Cell Position), bool> _fixedFits = new Dictionary<(ShapeMask, Cell), bool>();

	private Placement[]? _best;

	private bool[]? _bestSelection;

	private int _bestCount;

	private int _bestMoves;

	private int _bestDistance;

	private int _maxMoves;

	private int _cap;

	private int _upperCount;

	internal int Probes { get; private set; }

	internal int Moves => _bestMoves;

	internal bool BudgetLimited { get; private set; }

	internal LocalInsertPlanner(LayoutProblem board, IReadOnlyList<Placement> originals, IReadOnlyList<LayoutItem> incoming, Cell? drop, Func<bool> cancelled, bool exactDrop = false, InsertWork.Page? work = null)
	{
		LocalInsertPlanner localInsertPlanner = this;
		_board = board;
		_residents = originals.ToArray();
		_residentPositions = _residents.Select((Placement p) => new Cell(p.X, p.Y)).ToArray();
		_cancelled = cancelled;
		_work = work;
		Cell cell = drop ?? new Cell(0, 0);
		_exactDrop = exactDrop;
		_drop = (exactDrop ? cell : new Cell(Math.Max(0, Math.Min(board.Width - 1, cell.X)), Math.Max(0, Math.Min(board.Height - 1, cell.Y))));
		_owner = new int[board.Width, board.Height];
		_reserved = new bool[board.Width, board.Height];
		_moving = new bool[_residents.Length];
		bool flag = false;
		for (int num = 0; num < board.Height; num++)
		{
			for (int num2 = 0; num2 < board.Width; num2++)
			{
				bool flag2 = board.Usable[num2, num];
				_owner[num2, num] = (flag2 ? (-1) : (-2));
				flag = flag || !flag2;
			}
		}
		_hasStaticBlocks = flag || board.Fixed.Count != 0;
		foreach (Placement item in board.Fixed)
		{
			Occupy(item, -2);
		}
		for (int num3 = 0; num3 < _residents.Length; num3++)
		{
			Occupy(_residents[num3], num3);
		}
		_cap = 512;
		(LayoutItem, int, int)[] array = (from x in incoming.Select((LayoutItem item, int rank) => (item: item, rank: rank, slots: (incoming.Count > 1) ? localInsertPlanner.CountSlots(item) : 0))
			orderby x.slots, x.item.Area descending, x.rank
			select x).ToArray();
		_incoming = array.Select(((LayoutItem item, int rank, int slots) x) => x.item).ToArray();
		_requestOrder = new int[array.Length];
		for (int num4 = 0; num4 < array.Length; num4++)
		{
			_requestOrder[array[num4].Item2] = num4;
		}
		_incomingPoses = new IncomingSlot[_incoming.Length];
	}

	private void Occupy(Placement p, int owner)
	{
		Cell[] rawCells = p.Mask.RawCells;
		for (int i = 0; i < rawCells.Length; i++)
		{
			Cell cell = rawCells[i];
			_owner[p.X + cell.X, p.Y + cell.Y] = owner;
		}
	}

	private int CountSlots(LayoutItem item)
	{
		int num = 0;
		NearestCells.Enumerator enumerator = Nearest(_drop, _board.Width, _board.Height).GetEnumerator();
		while (enumerator.MoveNext())
		{
			Cell current = enumerator.Current;
			foreach (Orientation orientation in item.Orientations)
			{
				if (!Probe(orientation.Mask.Area))
				{
					return int.MaxValue;
				}
				if (!FitsFixed(orientation.Mask, current))
				{
					continue;
				}
				bool flag = true;
				Cell[] rawCells = orientation.Mask.RawCells;
				for (int i = 0; i < rawCells.Length; i++)
				{
					Cell cell = rawCells[i];
					if (_owner[current.X + cell.X, current.Y + cell.Y] >= 0)
					{
						flag = false;
						break;
					}
				}
				if (flag && ++num == 8)
				{
					return num;
				}
			}
		}
		return num;
	}

	internal Placement[]? Find(IReadOnlyList<Placement> directPrefix, int upperCount)
	{
		_upperCount = upperCount;
		if (directPrefix.Count > _residents.Length)
		{
			_best = directPrefix.ToArray();
			_bestCount = _best.Length - _residents.Length;
			HashSet<string> ids = new HashSet<string>(from p in _best.Skip(_residents.Length)
				select p.StableId, StringComparer.Ordinal);
			_bestSelection = _incoming.Select((LayoutItem i) => ids.Contains(i.StableId)).ToArray();
		}
		_maxMoves = ((_incoming.Length <= 1) ? 1 : 0);
		while (_maxMoves <= 2 && _bestCount < _upperCount && (_maxMoves <= 0 || _residents.Length != 0))
		{
			_cap = _maxMoves switch
			{
				0 => 1024, 
				1 => 2048, 
				_ => 4096, 
			};
			if (PlaceIncoming(0, 0))
			{
				break;
			}
			BudgetLimited |= Probes >= _cap;
			_maxMoves++;
		}
		return _best;
	}

	private bool Probe(int area)
	{
		if (Probes < _cap)
		{
			InsertWork.Page? work = _work;
			if (work == null || work.Try(InsertWork.Stage.LocalProbe, area))
			{
				if ((Probes++ & 0x1F) == 0 && _cancelled())
				{
					throw new OperationCanceledException("Insertion request superseded or cancelled.");
				}
				return true;
			}
		}
		return false;
	}

	private bool FitsFixed(ShapeMask mask, Cell pos)
	{
		if (pos.X < 0 || pos.Y < 0 || pos.X + mask.Width > _board.Width || pos.Y + mask.Height > _board.Height)
		{
			return false;
		}
		if (!_hasStaticBlocks)
		{
			return true;
		}
		(ShapeMask, Cell) key = (mask, pos);
		if (_fixedFits.TryGetValue(key, out var value))
		{
			return value;
		}
		bool flag = true;
		Cell[] rawCells = mask.RawCells;
		for (int i = 0; i < rawCells.Length; i++)
		{
			Cell cell = rawCells[i];
			if (_owner[pos.X + cell.X, pos.Y + cell.Y] == -2)
			{
				flag = false;
				break;
			}
		}
		_fixedFits.Add(key, flag);
		return flag;
	}

	private bool PlaceIncoming(int index, int accepted)
	{
		if (accepted + _incoming.Length - index < _bestCount)
		{
			return false;
		}
		if (_blockers.Count == 0 && accepted > _bestCount)
		{
			Record(accepted);
		}
		if (index == _incoming.Length || accepted == _upperCount)
		{
			if (_blockers.Count > 0 && accepted >= _bestCount)
			{
				Relocate(0, accepted);
			}
			else if (_blockers.Count == 0 && accepted >= _bestCount && accepted > 0)
			{
				Record(accepted);
			}
			return _bestCount == _upperCount;
		}
		if (Probes >= _cap)
		{
			return false;
		}
		LayoutItem layoutItem = _incoming[index];
		NearestCells.Enumerator enumerator = Nearest(_drop, _board.Width, _board.Height, _exactDrop).GetEnumerator();
		while (enumerator.MoveNext())
		{
			Cell current = enumerator.Current;
			foreach (Orientation orientation in layoutItem.Orientations)
			{
				if (!Probe(orientation.Mask.Area))
				{
					return false;
				}
				if (!FitsFixed(orientation.Mask, current))
				{
					continue;
				}
				int count = _blockers.Count;
				bool flag = true;
				Cell[] rawCells = orientation.Mask.RawCells;
				for (int i = 0; i < rawCells.Length; i++)
				{
					Cell cell = rawCells[i];
					int num = current.X + cell.X;
					int num2 = current.Y + cell.Y;
					int num3 = _owner[num, num2];
					if (_reserved[num, num2])
					{
						flag = false;
						break;
					}
					if (num3 >= 0 && !_moving[num3])
					{
						if (_blockers.Count == _maxMoves)
						{
							flag = false;
							break;
						}
						_moving[num3] = true;
						_blockers.Add(num3);
					}
				}
				if (flag)
				{
					_incomingPoses[index] = new IncomingSlot(current, orientation);
					Reserve(orientation.Mask, current, value: true);
					bool num4 = PlaceIncoming(index + 1, accepted + 1);
					Reserve(orientation.Mask, current, value: false);
					_incomingPoses[index] = default(IncomingSlot);
					if (num4)
					{
						return true;
					}
				}
				while (_blockers.Count > count)
				{
					int index2 = _blockers.Count - 1;
					_moving[_blockers[index2]] = false;
					_blockers.RemoveAt(index2);
				}
			}
		}
		return PlaceIncoming(index + 1, accepted);
	}

	private void Record(int accepted)
	{
		int count = _blockers.Count;
		int num = 0;
		foreach (int blocker in _blockers)
		{
			num += Math.Abs(_residents[blocker].X - _residentPositions[blocker].X) + Math.Abs(_residents[blocker].Y - _residentPositions[blocker].Y);
		}
		if (accepted < _bestCount || (accepted == _bestCount && (count > _bestMoves || (count == _bestMoves && num > _bestDistance))))
		{
			return;
		}
		if (accepted == _bestCount && count == _bestMoves && num == _bestDistance)
		{
			if (_bestSelection == null)
			{
				return;
			}
			int num2 = -1;
			int[] requestOrder = _requestOrder;
			foreach (int num3 in requestOrder)
			{
				if (_incomingPoses[num3].Orientation != null != _bestSelection[num3])
				{
					num2 = num3;
					break;
				}
			}
			if (num2 < 0 || _incomingPoses[num2].Orientation == null)
			{
				return;
			}
		}
		_bestCount = accepted;
		_bestMoves = count;
		_bestDistance = num;
		if (_bestSelection == null)
		{
			_bestSelection = new bool[_incoming.Length];
		}
		int num4 = _residents.Length + accepted;
		if (_best == null || _best.Length != num4)
		{
			_best = new Placement[num4];
		}
		for (int j = 0; j < _residents.Length; j++)
		{
			Placement placement = _residents[j];
			Cell cell = _residentPositions[j];
			_best[j] = ((placement.X == cell.X && placement.Y == cell.Y) ? placement : placement with
			{
				X = cell.X,
				Y = cell.Y
			});
		}
		int num5 = _residents.Length;
		for (int k = 0; k < _incomingPoses.Length; k++)
		{
			IncomingSlot incomingSlot = _incomingPoses[k];
			Orientation orientation = incomingSlot.Orientation;
			_bestSelection[k] = orientation != null;
			if (!(orientation == null))
			{
				LayoutItem layoutItem = _incoming[k];
				Cell position = incomingSlot.Position;
				_best[num5++] = new Placement(layoutItem.StableId, position.X, position.Y, orientation.GameOrientation, orientation.Mask, layoutItem.PrimaryCategory, orientation.Rotated);
			}
		}
	}

	private bool Relocate(int index, int accepted)
	{
		if (index == _blockers.Count)
		{
			Record(accepted);
			return true;
		}
		int blocker = _blockers[index];
		Placement original = _residents[blocker];
		NearestCells nearestCells = Nearest(new Cell(original.X, original.Y), _board.Width - original.Mask.Width + 1, _board.Height - original.Mask.Height + 1);
		bool flag = false;
		NearestCells.Enumerator enumerator = nearestCells.GetEnumerator();
		while (enumerator.MoveNext())
		{
			Cell current = enumerator.Current;
			if (!Probe(original.Mask.Area))
			{
				return false;
			}
			if (BlockerAt(current) == -1)
			{
				flag = true;
				if (TryLanding(current))
				{
					return true;
				}
			}
		}
		if (flag || index != 0 || _blockers.Count != 1 || _maxMoves != 2)
		{
			return false;
		}
		enumerator = nearestCells.GetEnumerator();
		while (enumerator.MoveNext())
		{
			Cell current2 = enumerator.Current;
			if (!Probe(original.Mask.Area))
			{
				return false;
			}
			int num = BlockerAt(current2);
			if (num >= 0)
			{
				_moving[num] = true;
				_blockers.Add(num);
				bool num2 = TryLanding(current2);
				_blockers.RemoveAt(1);
				_moving[num] = false;
				if (num2)
				{
					return true;
				}
			}
		}
		return false;
		int BlockerAt(Cell pos)
		{
			if (!FitsFixed(original.Mask, pos))
			{
				return -2;
			}
			int num3 = -1;
			Cell[] rawCells = original.Mask.RawCells;
			for (int i = 0; i < rawCells.Length; i++)
			{
				Cell cell = rawCells[i];
				int num4 = pos.X + cell.X;
				int num5 = pos.Y + cell.Y;
				int num6 = _owner[num4, num5];
				if (_reserved[num4, num5])
				{
					return -2;
				}
				if (num6 >= 0 && !_moving[num6])
				{
					if (num3 >= 0 && num3 != num6)
					{
						return -2;
					}
					num3 = num6;
				}
			}
			return num3;
		}
		bool TryLanding(Cell pos)
		{
			Reserve(original.Mask, pos, value: true);
			_residentPositions[blocker] = pos;
			bool result = Relocate(index + 1, accepted);
			_residentPositions[blocker] = new Cell(original.X, original.Y);
			Reserve(original.Mask, pos, value: false);
			return result;
		}
	}

	private void Reserve(ShapeMask mask, Cell pos, bool value)
	{
		Cell[] rawCells = mask.RawCells;
		for (int i = 0; i < rawCells.Length; i++)
		{
			Cell cell = rawCells[i];
			_reserved[pos.X + cell.X, pos.Y + cell.Y] = value;
		}
	}

	private static NearestCells Nearest(Cell origin, int width, int height, bool exact = false)
	{
		return new NearestCells(origin, width, height, exact);
	}
}
