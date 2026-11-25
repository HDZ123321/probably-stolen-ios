using System;
using System.Collections.Generic;
using System.Linq;

namespace SiaTemplate63.Core;

internal sealed class LocalInsertPlanner
{
	internal const int ProbeLimit = 4096;

	private readonly LayoutProblem _board;

	private readonly Placement[] _residents;

	private readonly LayoutItem[] _incoming;

	private readonly int[] _requestOrder;

	private readonly Func<bool> _cancelled;

	private readonly Cell _drop;

	private readonly bool _exactDrop;

	private readonly int[,] _owner;

	private readonly bool[,] _reserved;

	private readonly bool[] _moving;

	private readonly bool _hasStaticBlocks;

	private readonly List<int> _blockers = new List<int>(2);

	private readonly Placement?[] _incomingPoses;

	private readonly Placement[] _residentPoses;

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

	internal LocalInsertPlanner(LayoutProblem board, IReadOnlyList<Placement> originals, IReadOnlyList<LayoutItem> incoming, Cell? drop, Func<bool> cancelled, bool exactDrop = false)
	{
		LocalInsertPlanner localInsertPlanner = this;
		_board = board;
		_residents = originals.ToArray();
		_residentPoses = originals.ToArray();
		_cancelled = cancelled;
		Cell cell = drop ?? new Cell(0, 0);
		_exactDrop = exactDrop;
		_drop = (exactDrop ? cell : new Cell(Math.Max(0, Math.Min(board.Width - 1, cell.X)), Math.Max(0, Math.Min(board.Height - 1, cell.Y))));
		_owner = new int[board.Width, board.Height];
		_reserved = new bool[board.Width, board.Height];
		_moving = new bool[_residents.Length];
		bool flag = false;
		for (int i = 0; i < board.Height; i++)
		{
			for (int j = 0; j < board.Width; j++)
			{
				bool flag2 = board.Usable[j, i];
				_owner[j, i] = (flag2 ? (-1) : (-2));
				flag = flag || !flag2;
			}
		}
		_hasStaticBlocks = flag || board.Fixed.Count != 0;
		foreach (Placement item in board.Fixed)
		{
			Occupy(item, -2);
		}
		for (int k = 0; k < _residents.Length; k++)
		{
			Occupy(_residents[k], k);
		}
		_cap = 512;
		(LayoutItem, int, int)[] array = (from x in incoming.Select((LayoutItem item, int rank) => (item: item, rank: rank, slots: (incoming.Count > 1) ? localInsertPlanner.CountSlots(item) : 0))
			orderby x.slots, x.item.Area descending, x.rank
			select x).ToArray();
		_incoming = array.Select(((LayoutItem item, int rank, int slots) x) => x.item).ToArray();
		_requestOrder = new int[array.Length];
		for (int num = 0; num < array.Length; num++)
		{
			_requestOrder[array[num].Item2] = num;
		}
		_incomingPoses = new Placement[_incoming.Length];
	}

	private void Occupy(Placement p, int owner)
	{
		foreach (Cell cell in p.Mask.Cells)
		{
			_owner[p.X + cell.X, p.Y + cell.Y] = owner;
		}
	}

	private int CountSlots(LayoutItem item)
	{
		int num = 0;
		foreach (Cell item2 in Nearest(_drop, _board.Width, _board.Height))
		{
			foreach (Orientation orientation in item.Orientations)
			{
				if (!Probe())
				{
					return int.MaxValue;
				}
				if (!FitsFixed(orientation.Mask, item2))
				{
					continue;
				}
				bool flag = true;
				foreach (Cell cell in orientation.Mask.Cells)
				{
					if (_owner[item2.X + cell.X, item2.Y + cell.Y] >= 0)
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

	private bool Probe()
	{
		if (Probes >= _cap)
		{
			return false;
		}
		if ((Probes++ & 0x1F) == 0 && _cancelled())
		{
			throw new OperationCanceledException("Insertion request superseded or cancelled.");
		}
		return true;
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
		foreach (Cell cell in mask.Cells)
		{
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
		IEnumerable<Cell> enumerable;
		if (!_exactDrop)
		{
			enumerable = Nearest(_drop, _board.Width, _board.Height);
		}
		else
		{
			IEnumerable<Cell> enumerable2 = new Cell[1] { _drop };
			enumerable = enumerable2;
		}
		foreach (Cell item in enumerable)
		{
			foreach (Orientation orientation in layoutItem.Orientations)
			{
				if (!Probe())
				{
					return false;
				}
				if (!FitsFixed(orientation.Mask, item))
				{
					continue;
				}
				int count = _blockers.Count;
				bool flag = true;
				foreach (Cell cell in orientation.Mask.Cells)
				{
					int num = item.X + cell.X;
					int num2 = item.Y + cell.Y;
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
					_incomingPoses[index] = new Placement(layoutItem.StableId, item.X, item.Y, orientation.GameOrientation, orientation.Mask, layoutItem.PrimaryCategory, orientation.Rotated);
					Reserve(orientation.Mask, item, value: true);
					bool num4 = PlaceIncoming(index + 1, accepted + 1);
					Reserve(orientation.Mask, item, value: false);
					_incomingPoses[index] = null;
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
			num += Math.Abs(_residents[blocker].X - _residentPoses[blocker].X) + Math.Abs(_residents[blocker].Y - _residentPoses[blocker].Y);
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
			int num2 = Array.FindIndex(_requestOrder, (int i) => _incomingPoses[i] != null != _bestSelection[i]);
			if (num2 < 0 || _incomingPoses[_requestOrder[num2]] == null)
			{
				return;
			}
		}
		_bestCount = accepted;
		_bestMoves = count;
		_bestDistance = num;
		_bestSelection = _incomingPoses.Select((Placement p) => p != null).ToArray();
		_best = _residentPoses.Concat(_incomingPoses.OfType<Placement>()).ToArray();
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
		IEnumerable<Cell> enumerable = Nearest(new Cell(original.X, original.Y), _board.Width - original.Mask.Width + 1, _board.Height - original.Mask.Height + 1);
		bool flag = false;
		foreach (Cell item in enumerable)
		{
			if (!Probe())
			{
				return false;
			}
			if (BlockerAt(item) == -1)
			{
				flag = true;
				if (TryLanding(item))
				{
					return true;
				}
			}
		}
		if (flag || index != 0 || _blockers.Count != 1 || _maxMoves != 2)
		{
			return false;
		}
		foreach (Cell item2 in enumerable)
		{
			if (!Probe())
			{
				return false;
			}
			int num = BlockerAt(item2);
			if (num >= 0)
			{
				_moving[num] = true;
				_blockers.Add(num);
				bool num2 = TryLanding(item2);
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
			foreach (Cell cell in original.Mask.Cells)
			{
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
			_residentPoses[blocker] = original with
			{
				X = pos.X,
				Y = pos.Y
			};
			bool result = Relocate(index + 1, accepted);
			_residentPoses[blocker] = original;
			Reserve(original.Mask, pos, value: false);
			return result;
		}
	}

	private void Reserve(ShapeMask mask, Cell pos, bool value)
	{
		foreach (Cell cell in mask.Cells)
		{
			_reserved[pos.X + cell.X, pos.Y + cell.Y] = value;
		}
	}

	private static IEnumerable<Cell> Nearest(Cell origin, int width, int height)
	{
		for (int d = 0; d <= width + height - 2; d++)
		{
			for (int y = Math.Max(0, origin.Y - d); y <= Math.Min(height - 1, origin.Y + d); y++)
			{
				int dx = d - Math.Abs(y - origin.Y);
				int num = origin.X - dx;
				int right = origin.X + dx;
				if (num >= 0 && num < width)
				{
					yield return new Cell(num, y);
				}
				if (dx != 0 && right >= 0 && right < width)
				{
					yield return new Cell(right, y);
				}
			}
		}
	}
}
