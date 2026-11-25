using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using SmartInventoryArrange.Core.RowBandPacking;
using SmartInventoryArrange.Migration.Compatibility;

namespace SmartInventoryArrange.Core;

public sealed class Native34Solver
{
	private sealed class CandidateValidationWorkspace
	{
		private readonly LayoutProblem _problem;

		private readonly Dictionary<string, int> _indices = new Dictionary<string, int>(StringComparer.Ordinal);

		private readonly int _width;

		private readonly int _height;

		private readonly string?[] _categories = Array.Empty<string>();

		private readonly (int Code, string Mask)[][] _legal = Array.Empty<(int, string)[]>();

		private readonly int[] _itemEpoch = Array.Empty<int>();

		private readonly int[] _cellEpoch = Array.Empty<int>();

		private readonly bool _fixedValid;

		private readonly bool _fallback;

		private int _epoch;

		internal CandidateValidationWorkspace(LayoutProblem problem)
		{
			_problem = problem;
			try
			{
				_width = problem.Width;
				_height = problem.Height;
				if (_width <= 0 || _height <= 0 || (long)_width * (long)_height > int.MaxValue || problem.Usable.GetLength(0) != _width || problem.Usable.GetLength(1) != _height)
				{
					_fallback = true;
					return;
				}
				_categories = new string[problem.Items.Count];
				_legal = new(int, string)[problem.Items.Count][];
				_itemEpoch = new int[problem.Items.Count];
				_cellEpoch = new int[_width * _height];
				IReadOnlyList<LayoutItem> readOnlyList = problem.Items;
				bool flag = true;
				for (int i = 1; i < readOnlyList.Count; i++)
				{
					if (StringComparer.Ordinal.Compare(readOnlyList[i - 1].StableId, readOnlyList[i].StableId) > 0)
					{
						flag = false;
						break;
					}
				}
				if (!flag)
				{
					readOnlyList = readOnlyList.OrderBy<LayoutItem, string>((LayoutItem layoutItem2) => layoutItem2.StableId, StringComparer.Ordinal).ToArray();
				}
				for (int num = 0; num < readOnlyList.Count; num++)
				{
					LayoutItem layoutItem = readOnlyList[num];
					_indices.Add(layoutItem.StableId, num);
					_categories[num] = layoutItem.PrimaryCategory;
					List<(int, string)> list = new List<(int, string)>();
					foreach (Orientation orientation in layoutItem.Orientations)
					{
						list.Add((orientation.GameOrientation, orientation.Mask.Signature));
					}
					if (layoutItem.OriginalMask != null)
					{
						list.Add((layoutItem.OriginalOrientation, layoutItem.OriginalMask.Signature));
					}
					_legal[num] = list.ToArray();
				}
				HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
				foreach (Placement item in problem.Fixed)
				{
					if (_indices.ContainsKey(item.StableId) || !hashSet.Add(item.StableId))
					{
						return;
					}
				}
				foreach (Placement item2 in problem.Fixed)
				{
					Cell[] rawCells = item2.Mask.RawCells;
					for (int num2 = 0; num2 < rawCells.Length; num2++)
					{
						Cell cell = rawCells[num2];
						int num3 = item2.X + cell.X;
						int num4 = item2.Y + cell.Y;
						if ((uint)num3 >= _width || (uint)num4 >= _height || !problem.Usable[num3, num4])
						{
							return;
						}
						int num5 = num4 * _width + num3;
						if (_cellEpoch[num5] == -1)
						{
							return;
						}
						_cellEpoch[num5] = -1;
					}
				}
				_fixedValid = true;
			}
			catch (Exception ex) when (((ex is ArgumentException || ex is IndexOutOfRangeException || ex is NullReferenceException) ? 1 : 0) != 0)
			{
				_fallback = true;
			}
		}

		internal Placement[]? OrderValidated(IReadOnlyList<Placement> q)
		{
			for (int i = 0; i < q.Count; i++)
			{
				if (q[i] == null)
				{
					Placement[] array = OrderedCandidate(q);
					if (!ValidateLayout(_problem, array))
					{
						return null;
					}
					return array;
				}
			}
			if (_fallback)
			{
				Placement[] array2 = OrderedCandidate(q);
				if (!ValidateLayout(_problem, array2))
				{
					return null;
				}
				return array2;
			}
			if (q.Count != _itemEpoch.Length)
			{
				return null;
			}
			Placement[] array3 = new Placement[q.Count];
			if (!ValidateCore(q, array3))
			{
				return null;
			}
			return array3;
		}

		internal bool Validate(IReadOnlyList<Placement> q)
		{
			return ValidateCore(q, null);
		}

		private bool ValidateCore(IReadOnlyList<Placement> q, Placement[]? ordered)
		{
			if (_fallback)
			{
				return ValidateLayout(_problem, q);
			}
			try
			{
				if (q.Count != _itemEpoch.Length || !_fixedValid)
				{
					return false;
				}
				if (_epoch == int.MaxValue)
				{
					Array.Clear(_itemEpoch, 0, _itemEpoch.Length);
					for (int i = 0; i < _cellEpoch.Length; i++)
					{
						if (_cellEpoch[i] != -1)
						{
							_cellEpoch[i] = 0;
						}
					}
					_epoch = 0;
				}
				int num = ++_epoch;
				for (int j = 0; j < q.Count; j++)
				{
					Placement placement = q[j];
					if (!_indices.TryGetValue(placement.StableId, out var value) || _itemEpoch[value] == num)
					{
						return false;
					}
					_itemEpoch[value] = num;
					if (ordered != null)
					{
						ordered[value] = placement;
					}
					bool flag = false;
					string signature = placement.Mask.Signature;
					(int, string)[] array = _legal[value];
					for (int k = 0; k < array.Length; k++)
					{
						(int, string) tuple = array[k];
						if (tuple.Item1 == placement.GameOrientation && tuple.Item2 == signature)
						{
							flag = true;
							break;
						}
					}
					if (!flag || placement.Category != _categories[value])
					{
						return false;
					}
					Cell[] rawCells = placement.Mask.RawCells;
					for (int k = 0; k < rawCells.Length; k++)
					{
						Cell cell = rawCells[k];
						int num2 = placement.X + cell.X;
						int num3 = placement.Y + cell.Y;
						if ((uint)num2 >= _width || (uint)num3 >= _height || !_problem.Usable[num2, num3])
						{
							return false;
						}
						int num4 = num3 * _width + num2;
						if (_cellEpoch[num4] == -1 || _cellEpoch[num4] == num)
						{
							return false;
						}
						_cellEpoch[num4] = num;
					}
				}
				return true;
			}
			catch (Exception ex) when (((ex is ArgumentException || ex is IndexOutOfRangeException || ex is NullReferenceException) ? 1 : 0) != 0)
			{
				return false;
			}
		}
	}

	private sealed record CompactPick(Placement[] Q, int H, int Min, int C, double Value, int Rank, int Ordinal, SpaceGateCounts Counts, LayoutPoolKey? GeometryKey = null, int LocalRefs = 0)
	{
		internal (int, int, double, int, int) Key => (C, Counts.A + Counts.B, Value, Rank, Ordinal);
	}

	private sealed record EnclosedPlan(string Kind, Placement[] Relative);

	private readonly record struct VirtualKey(int Height, int Unlock, int NodeBudget);

	private readonly record struct ColumnKey(string ItemId, string UsableOverlay, int NodeBudget);

	private sealed record ColumnOutcome(Placement[]? Q);

	private sealed class CompactMemo
	{
		internal readonly LayoutProblem Problem;

		internal readonly Dictionary<(int Height, int Unlock), RowLayout?> Rows = new Dictionary<(int, int), RowLayout>();

		internal readonly Dictionary<string, (Placement[] Q, SpaceGateCounts? Counts)> WholeColumns = new Dictionary<string, (Placement[], SpaceGateCounts)>(StringComparer.Ordinal);

		internal readonly Dictionary<VirtualKey, Placement[]?> Virtual = new Dictionary<VirtualKey, Placement[]>();

		internal readonly Dictionary<ColumnKey, ColumnOutcome> Columns = new Dictionary<ColumnKey, ColumnOutcome>();

		private readonly Queue<VirtualKey> _virtualFifo = new Queue<VirtualKey>();

		private readonly Queue<ColumnKey> _columnFifo = new Queue<ColumnKey>();

		internal HeightFeasibility? Heights;

		internal CompactMemo(LayoutProblem problem)
		{
			Problem = problem;
		}

		internal void SaveVirtual(VirtualKey key, Placement[]? q)
		{
			if (!Virtual.ContainsKey(key))
			{
				if (Virtual.Count >= 32)
				{
					Virtual.Remove(_virtualFifo.Dequeue());
				}
				Virtual.Add(key, q);
				_virtualFifo.Enqueue(key);
			}
		}

		internal void SaveColumn(ColumnKey key, ColumnOutcome q)
		{
			if (!Columns.ContainsKey(key))
			{
				if (Columns.Count == 64)
				{
					Columns.Remove(_columnFifo.Dequeue());
				}
				Columns.Add(key, q);
				_columnFifo.Enqueue(key);
			}
		}

		internal void Clear()
		{
			Rows.Clear();
			WholeColumns.Clear();
			Virtual.Clear();
			Columns.Clear();
			_virtualFifo.Clear();
			_columnFifo.Clear();
			Heights = null;
		}
	}

	private sealed class CompactClick
	{
		internal readonly CompactMemo Memo;

		internal readonly Dictionary<(Placement[] Candidate, bool Detailed), SpaceGateCounts> Counts = new Dictionary<(Placement[], bool), SpaceGateCounts>();

		internal int ColumnCold;

		internal int ColumnDenied;

		internal CompactClick(CompactMemo memo)
		{
			Memo = memo;
		}
	}

	private sealed record RegularPath(RegularPath? Previous, Template T, int X, int Y);

	private sealed record RegularPrefix(List<(BigInteger Bits, RegularPath? Path, int Count, double Cost)> Beam, int Probes);

	private sealed record RowCounts(int H, int F, int Big, int Enclosed, int Unlock, int Floating);

	private sealed record RowLayout(Placement[] Q, RowCounts Counts, bool WholeGroups);

	private sealed class DefaultScoreBoard
	{
		internal readonly LayoutProblem Problem;

		private readonly int[] _owners;

		private readonly int[] _heights;

		private readonly int[] _histogram;

		private readonly int[] _squares;

		private Placement[]? _prepared;

		private readonly bool[] _ignored;

		private readonly Dictionary<string, int> _ids;

		internal DefaultScoreBoard(LayoutProblem problem)
		{
			Problem = problem;
			_owners = new int[problem.Width * problem.Height];
			_heights = new int[problem.Width];
			_histogram = new int[problem.Width + 1];
			_squares = new int[problem.Width + 1];
			_ignored = new bool[problem.Items.Count + 1];
			_ids = problem.Items.Select((LayoutItem item, int index) => (item: item, index: index)).ToDictionary<(LayoutItem, int), string, int>(((LayoutItem item, int index) x) => x.item.StableId, ((LayoutItem item, int index) x) => x.index + 1, StringComparer.Ordinal);
		}

		internal void Prepare(Placement[] q)
		{
			if (_prepared == q)
			{
				return;
			}
			_prepared = q;
			Array.Clear(_owners, 0, _owners.Length);
			Array.Clear(_ignored, 0, _ignored.Length);
			foreach (Placement item in Problem.Fixed)
			{
				Cell[] rawCells = item.Mask.RawCells;
				for (int i = 0; i < rawCells.Length; i++)
				{
					Cell cell = rawCells[i];
					_owners[(item.Y + cell.Y) * Problem.Width + item.X + cell.X] = -1;
				}
			}
			foreach (Placement placement in q)
			{
				int num = _ids[placement.StableId];
				Cell[] rawCells = placement.Mask.RawCells;
				for (int j = 0; j < rawCells.Length; j++)
				{
					Cell cell2 = rawCells[j];
					_owners[(placement.Y + cell2.Y) * Problem.Width + placement.X + cell2.X] = num;
				}
			}
		}

		internal (int Free, int Square, int Wide) FreeGeometry()
		{
			int width = Problem.Width;
			int height = Problem.Height;
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			Array.Clear(_heights, 0, _heights.Length);
			Array.Clear(_squares, 0, _squares.Length);
			for (int i = 0; i < height; i++)
			{
				int val = 0;
				for (int j = 0; j < width; j++)
				{
					bool flag = Problem.Usable[j, i] && _owners[i * width + j] == 0;
					int num4 = _squares[j + 1];
					_squares[j + 1] = (flag ? (1 + Math.Min(val, Math.Min(_squares[j], num4))) : 0);
					val = num4;
					num2 = Math.Max(num2, _squares[j + 1]);
					_heights[j] = (flag ? (_heights[j] + 1) : 0);
					if (flag)
					{
						num++;
					}
				}
				int num5 = 0;
				for (int k = 0; k <= width; k++)
				{
					int num6 = ((k != width) ? _heights[k] : 0);
					while (num5 > 0 && _heights[_histogram[num5 - 1]] > num6)
					{
						int num7 = _histogram[--num5];
						int num8 = ((num5 == 0) ? k : (k - _histogram[num5 - 1] - 1));
						if (num8 >= 2 && _heights[num7] >= 2)
						{
							num3 = Math.Max(num3, num8 * _heights[num7]);
						}
					}
					_histogram[num5++] = k;
				}
			}
			return (Free: num, Square: num2, Wide: num3);
		}

		internal int LeadingSegmentGaps()
		{
			int num = 0;
			int width = Problem.Width;
			for (int i = 0; i < Problem.Height; i++)
			{
				int num2 = 0;
				bool flag = false;
				for (int j = 0; j < width; j++)
				{
					int num3 = _owners[i * width + j];
					if (num3 < 0 || !Problem.Usable[j, i])
					{
						num2 = 0;
						flag = false;
					}
					else if (!flag)
					{
						if (num3 == 0)
						{
							num2++;
							continue;
						}
						num += num2;
						flag = true;
					}
				}
			}
			return num;
		}

		internal void Ignore(IReadOnlyList<Placement> items, bool value)
		{
			for (int i = 0; i < items.Count; i++)
			{
				_ignored[_ids[items[i].StableId]] = value;
			}
		}

		internal bool Fits(IReadOnlyList<Placement> items, int dx, int dy)
		{
			for (int i = 0; i < items.Count; i++)
			{
				Placement placement = items[i];
				Cell[] rawCells = placement.Mask.RawCells;
				for (int j = 0; j < rawCells.Length; j++)
				{
					Cell cell = rawCells[j];
					int num = dx + placement.X + cell.X;
					int num2 = dy + placement.Y + cell.Y;
					if (num < 0 || num2 < 0 || num >= Problem.Width || num2 >= Problem.Height || !Problem.Usable[num, num2])
					{
						return false;
					}
					int num3 = _owners[num2 * Problem.Width + num];
					if (num3 < 0 || (num3 > 0 && !_ignored[num3]))
					{
						return false;
					}
				}
			}
			return true;
		}
	}

	internal sealed record SpaceGateCounts(int A, int B, int Edge, int Enclosed, int Height, int Unlock, int LeftEdge, int Floating, int[] Components, int[] Largest);

	private sealed class SpaceGateBoard
	{
		private readonly int _w;

		private readonly int _h;

		private readonly bool[] _usable;

		private readonly bool[] _gunBox;

		private readonly bool[] _seen;

		private readonly bool[] _inner;

		private readonly bool[] _isGun;

		private readonly bool[] _closed;

		private readonly int[] _owner;

		private readonly int[] _queue;

		private readonly int[] _kind;

		private readonly int[] _parent;

		private readonly int[] _size;

		private readonly Dictionary<string, int> _index;

		private readonly int[] _ordinal;

		private readonly int[] _rows;

		private readonly int[] _cols;

		private readonly bool[] _visitScratch;

		internal LayoutProblem Problem { get; }

		internal string[] Types { get; }

		internal SpaceGateBoard(LayoutProblem p)
		{
			Problem = p;
			_w = p.Width;
			_h = p.Height;
			int num = checked(_w * _h);
			_ordinal = new int[p.Items.Count];
			_rows = new int[num];
			_cols = new int[num];
			_visitScratch = new bool[num];
			for (int i = 0; i < num; i++)
			{
				_rows[i] = i / _w;
				_cols[i] = i % _w;
			}
			_usable = new bool[num];
			_gunBox = new bool[num];
			_seen = new bool[num];
			_inner = new bool[num];
			_owner = new int[num];
			_queue = new int[num];
			_closed = new bool[num];
			for (int j = 0; j < _h; j++)
			{
				for (int k = 0; k < _w; k++)
				{
					_usable[j * _w + k] = p.Usable[k, j];
				}
			}
			Types = p.Items.Select(Type).Distinct<string>(StringComparer.Ordinal).OrderBy<string, string>((string t) => t, StringComparer.Ordinal)
				.ToArray();
			Dictionary<string, int> kinds = Types.Select((string type, int item) => (type: type, i: item)).ToDictionary<(string, int), string, int>(((string type, int i) x) => x.type, ((string type, int i) x) => x.i, StringComparer.Ordinal);
			_index = p.Items.Select((LayoutItem item, int item2) => (StableId: item.StableId, i: item2)).ToDictionary<(string, int), string, int>(((string StableId, int i) x) => x.StableId, ((string StableId, int i) x) => x.i, StringComparer.Ordinal);
			_kind = p.Items.Select((LayoutItem i2) => kinds[Type(i2)]).ToArray();
			_isGun = p.Items.Select((LayoutItem layoutItem) => layoutItem.Categories.Contains<string>("FIREARM", StringComparer.Ordinal)).ToArray();
			_parent = new int[p.Items.Count];
			_size = new int[p.Items.Count];
		}

		private void RightStrips(Action<int, int> visit)
		{
			if (_w < 2)
			{
				return;
			}
			int arg = 0;
			int num = 0;
			for (int i = 0; i <= _h; i++)
			{
				int num2 = i * _w + _w - 1;
				if (i < _h && _usable[num2] && _owner[num2] == 0 && _owner[num2 - 1] != 0)
				{
					if (num == 0)
					{
						arg = i;
					}
					num++;
				}
				else
				{
					if (num > 0)
					{
						visit(arg, num);
					}
					num = 0;
				}
			}
		}

		internal List<(int Start, int Length)> StrictRightStrips(Placement[] q)
		{
			Array.Clear(_owner, 0, _owner.Length);
			foreach (Placement placement in q)
			{
				Cell[] rawCells = placement.Mask.RawCells;
				for (int j = 0; j < rawCells.Length; j++)
				{
					Cell cell = rawCells[j];
					_owner[(placement.Y + cell.Y) * _w + placement.X + cell.X] = 1;
				}
			}
			List<(int Start, int Length)> strips = new List<(int Start, int Length)>();
			RightStrips(delegate(int start, int len)
			{
				if (len >= 3)
				{
					strips.Add((start, len));
				}
			});
			return strips;
		}

		internal SpaceGateCounts Measure(Placement[] q, int unlock, bool detailed = true)
		{
			Array.Clear(_owner, 0, _owner.Length);
			Array.Clear(_gunBox, 0, _gunBox.Length);
			Array.Clear(_closed, 0, _closed.Length);
			Array.Clear(_seen, 0, _seen.Length);
			Array.Clear(_inner, 0, _inner.Length);
			for (int i = 0; i < _parent.Length; i++)
			{
				_parent[i] = i;
				_size[i] = 1;
			}
			int num = _h;
			int num2 = -1;
			bool flag = q.Length <= _ordinal.Length;
			for (int j = 0; j < q.Length; j++)
			{
				Placement placement = q[j];
				int num3 = _index[placement.StableId];
				if (flag)
				{
					_ordinal[j] = num3;
				}
				Cell[] rawCells = placement.Mask.RawCells;
				for (int k = 0; k < rawCells.Length; k++)
				{
					Cell cell = rawCells[k];
					int num4 = placement.Y + cell.Y;
					_owner[num4 * _w + placement.X + cell.X] = num3 + 1;
					num = Math.Min(num, num4);
					num2 = Math.Max(num2, num4);
				}
				if (!_isGun[num3])
				{
					continue;
				}
				for (int l = placement.Y; l < placement.Y + placement.Mask.Height; l++)
				{
					for (int m = placement.X; m < placement.X + placement.Mask.Width; m++)
					{
						_gunBox[l * _w + m] = true;
					}
				}
			}
			int num5 = 0;
			for (int n = 0; n < q.Length; n++)
			{
				Placement placement2 = q[n];
				int num6 = (flag ? _ordinal[n] : _index[placement2.StableId]) + 1;
				bool flag2 = true;
				Cell[] rawCells = placement2.Mask.RawCells;
				for (int k = 0; k < rawCells.Length; k++)
				{
					Cell cell2 = rawCells[k];
					int num7 = placement2.X + cell2.X;
					int num8 = (placement2.Y + cell2.Y) * _w + num7;
					if (num7 == 0 || (_owner[num8 - 1] != 0 && _owner[num8 - 1] != num6))
					{
						flag2 = false;
						break;
					}
				}
				if (flag2)
				{
					num5++;
				}
			}
			int num9 = 0;
			int num10 = 0;
			int num11 = 0;
			if (_w >= 2)
			{
				for (int num12 = 0; num12 < _h; num12++)
				{
					int num13 = num12 * _w;
					if (Free(num13) && _owner[num13 + 1] != 0)
					{
						num9++;
					}
				}
			}
			if (_w >= 2)
			{
				int num14 = 0;
				for (int num15 = 0; num15 <= _h; num15++)
				{
					int num16 = num15 * _w + _w - 1;
					if (num15 < _h && _usable[num16] && _owner[num16] == 0 && _owner[num16 - 1] != 0)
					{
						num14++;
						continue;
					}
					num10 += num14;
					if (num14 >= 3)
					{
						num11 += num14;
					}
					num14 = 0;
				}
			}
			int num17 = 0;
			int num18 = 0;
			int num19 = 0;
			while (detailed && num19 < _owner.Length)
			{
				if (!_seen[num19] && Free(num19))
				{
					int num20 = Flood(num19, inner: false);
					bool flag3 = false;
					for (int num21 = 0; num21 < num20; num21++)
					{
						int num22 = _rows[_queue[num21]];
						if (num22 > num2 || num22 == _h - 1)
						{
							flag3 = true;
							break;
						}
					}
					if (!flag3)
					{
						for (int num23 = 0; num23 < num20; num23++)
						{
							int num24 = _queue[num23];
							if (!_gunBox[num24])
							{
								num17++;
								_closed[num24] = true;
								int num25 = _rows[num24];
								if (num25 >= num && num25 <= num2)
								{
									_inner[num24] = true;
								}
							}
						}
					}
				}
				num19++;
			}
			if (detailed)
			{
				Array.Clear(_seen, 0, _seen.Length);
			}
			int num26 = 0;
			while (detailed && num26 < _inner.Length)
			{
				if (_inner[num26] && !_seen[num26])
				{
					int num27 = Flood(num26, inner: true);
					if (num27 >= 4 && num27 <= 12)
					{
						num18 += num27;
					}
				}
				num26++;
			}
			for (int num28 = 0; num28 < _owner.Length; num28++)
			{
				int num29 = _owner[num28] - 1;
				if (num29 >= 0)
				{
					if (_cols[num28] + 1 < _w)
					{
						Join(num29, _owner[num28 + 1] - 1);
					}
					if (num28 + _w < _owner.Length)
					{
						Join(num29, _owner[num28 + _w] - 1);
					}
				}
			}
			int[] array = new int[Types.Length];
			int[] array2 = new int[Types.Length];
			for (int num30 = 0; num30 < _parent.Length; num30++)
			{
				if (_parent[num30] == num30)
				{
					int num31 = _kind[num30];
					array[num31]++;
					array2[num31] = Math.Max(array2[num31], _size[num30]);
				}
			}
			return new SpaceGateCounts(num11, num18, num10, num17, num2 + 1, unlock, num9, num5, array, array2);
			int Find(int num32)
			{
				while (_parent[num32] != num32)
				{
					_parent[num32] = _parent[_parent[num32]];
					num32 = _parent[num32];
				}
				return num32;
			}
			int Flood(int seed, bool inner)
			{
				int n2 = 1;
				_queue[0] = seed;
				_seen[seed] = true;
				for (int num32 = 0; num32 < n2; num32++)
				{
					int num33 = _queue[num32];
					int num34 = _cols[num33];
					if (num34 > 0)
					{
						Push(num33 - 1);
					}
					if (num34 + 1 < _w)
					{
						Push(num33 + 1);
					}
					if (num33 >= _w)
					{
						Push(num33 - _w);
					}
					if (num33 + _w < _owner.Length)
					{
						Push(num33 + _w);
					}
				}
				return n2;
				void Push(int at)
				{
					if (!_seen[at] && (inner ? _inner[at] : Free(at)))
					{
						_seen[at] = true;
						_queue[n2++] = at;
					}
				}
			}
			bool Free(int num32)
			{
				if (_usable[num32])
				{
					return _owner[num32] == 0;
				}
				return false;
			}
			void Join(int num33, int num32)
			{
				if (num32 >= 0 && _kind[num33] == _kind[num32])
				{
					int num34 = Find(num33);
					int num35 = Find(num32);
					if (num34 != num35)
					{
						_parent[num35] = num34;
						_size[num34] += _size[num35];
					}
				}
			}
		}

		internal List<Cell[]> EnclosedComponents()
		{
			bool[] seen = _visitScratch;
			Array.Clear(seen, 0, seen.Length);
			List<Cell[]> list = new List<Cell[]>();
			for (int i = 0; i < _closed.Length; i++)
			{
				if (!_closed[i] || seen[i])
				{
					continue;
				}
				int num = 0;
				int tail = 1;
				_queue[0] = i;
				seen[i] = true;
				while (num < tail)
				{
					int num2 = _queue[num++];
					int num3 = _cols[num2];
					if (num3 > 0)
					{
						Push(num2 - 1);
					}
					if (num3 + 1 < _w)
					{
						Push(num2 + 1);
					}
					if (num2 >= _w)
					{
						Push(num2 - _w);
					}
					if (num2 + _w < _closed.Length)
					{
						Push(num2 + _w);
					}
				}
				Cell[] array = new Cell[tail];
				for (int j = 0; j < tail; j++)
				{
					int num4 = _queue[j];
					array[j] = new Cell(_cols[num4], _rows[num4]);
				}
				list.Add(array);
				void Push(int at)
				{
					if (_closed[at] && !seen[at])
					{
						seen[at] = true;
						_queue[tail++] = at;
					}
				}
			}
			return list;
		}

		internal static bool Passes(SpaceGateCounts a, SpaceGateCounts b, bool enclosedGain = false)
		{
			if (b.A > a.A || b.B > a.B || (b.A == a.A && b.B == a.B && (!enclosedGain || b.Enclosed == a.Enclosed)) || b.Edge > a.Edge || b.Enclosed > a.Enclosed || b.Height > a.Height || b.Unlock > a.Unlock || b.LeftEdge > a.LeftEdge || b.Floating > a.Floating)
			{
				return false;
			}
			for (int i = 0; i < a.Components.Length; i++)
			{
				if (b.Components[i] > a.Components[i] || b.Largest[i] < a.Largest[i])
				{
					return false;
				}
			}
			return true;
		}
	}

	private sealed class DefaultVisualGroup
	{
		internal readonly string Type;

		internal readonly List<Placement> Members = new List<Placement>();

		internal readonly List<Placement>?[] RowBuffers;

		internal readonly List<int> RowYs = new List<int>();

		internal ShapeMask Mask;

		internal bool SameMask;

		internal bool HasGun;

		internal bool TallSolid;

		internal int Left;

		internal int Right;

		internal int Top;

		internal int Bottom;

		internal int PerRow;

		internal bool Rectangle
		{
			get
			{
				if (SameMask)
				{
					return Mask.Area == Mask.Width * Mask.Height;
				}
				return false;
			}
		}

		internal DefaultVisualGroup(string type, int height)
		{
			Type = type;
			RowBuffers = new List<Placement>[height];
			Clear();
		}

		internal void Clear()
		{
			Members.Clear();
			foreach (int rowY in RowYs)
			{
				RowBuffers[rowY].Clear();
			}
			RowYs.Clear();
			SameMask = (TallSolid = true);
			HasGun = false;
			Left = (Top = int.MaxValue);
			Right = (Bottom = (PerRow = 0));
		}

		internal void Add(Placement q, bool gun)
		{
			if (Members.Count == 0)
			{
				Mask = q.Mask;
			}
			SameMask &= q.Mask.Signature == Mask.Signature;
			HasGun |= gun;
			TallSolid &= q.Mask.Area >= 6 && q.Mask.Height >= 3 && q.Mask.Area == q.Mask.Width * q.Mask.Height;
			Members.Add(q);
			Left = Math.Min(Left, q.X);
			Right = Math.Max(Right, q.X + q.Mask.Width);
			Top = Math.Min(Top, q.Y);
			Bottom = Math.Max(Bottom, q.Y + q.Mask.Height);
			List<Placement>[] rowBuffers = RowBuffers;
			int y = q.Y;
			List<Placement> list = rowBuffers[y] ?? (rowBuffers[y] = new List<Placement>());
			if (list.Count == 0)
			{
				RowYs.Add(q.Y);
			}
			int num = list.Count;
			while (num > 0 && list[num - 1].X > q.X)
			{
				num--;
			}
			list.Insert(num, q);
			PerRow = Math.Max(PerRow, list.Count);
		}
	}

	private sealed class DefaultVisualWorkspace
	{
		private readonly Native34Solver _solver;

		private readonly Dictionary<string, (DefaultVisualGroup Group, bool Gun)> _items = new Dictionary<string, (DefaultVisualGroup, bool)>(StringComparer.Ordinal);

		private readonly int[] _cross;

		private readonly int[] _area;

		private readonly int[] _prefix;

		private readonly int[] _mixedRows;

		private Placement[]? _prepared;

		private int _bottom;

		internal readonly List<DefaultVisualGroup> Groups = new List<DefaultVisualGroup>();

		internal DefaultVisualWorkspace(Native34Solver solver)
		{
			_solver = solver;
			int height = solver._p.Height;
			_cross = new int[height + 1];
			_area = new int[height];
			_prefix = new int[height + 1];
			_mixedRows = new int[height];
			Dictionary<string, DefaultVisualGroup> dictionary = new Dictionary<string, DefaultVisualGroup>(StringComparer.Ordinal);
			foreach (LayoutItem item in solver._p.Items)
			{
				string text = Type(item);
				if (!dictionary.TryGetValue(text, out var value))
				{
					dictionary.Add(text, value = new DefaultVisualGroup(text, height));
				}
				_items.Add(item.StableId, (value, item.Categories.Contains<string>("FIREARM", StringComparer.Ordinal)));
			}
		}

		internal void Prepare(Placement[] q)
		{
			if (_prepared == q)
			{
				return;
			}
			_prepared = q;
			foreach (DefaultVisualGroup group in Groups)
			{
				group.Clear();
			}
			Groups.Clear();
			_bottom = 0;
			Array.Clear(_cross, 0, _cross.Length);
			Array.Clear(_area, 0, _area.Length);
			foreach (Placement placement in q)
			{
				(DefaultVisualGroup, bool) tuple = _items[placement.StableId];
				if (tuple.Item1.Members.Count == 0)
				{
					Groups.Add(tuple.Item1);
				}
				tuple.Item1.Add(placement, tuple.Item2);
				_bottom = Math.Max(_bottom, placement.Y + placement.Mask.Height);
				_cross[placement.Y + 1]++;
				_cross[placement.Y + placement.Mask.Height]--;
				_area[placement.Y] = checked(_area[placement.Y] + placement.Mask.Area);
			}
			foreach (DefaultVisualGroup group2 in Groups)
			{
				group2.RowYs.Sort();
			}
			_prefix[0] = 0;
			for (int j = 0; j < _area.Length; j++)
			{
				_prefix[j + 1] = checked(_prefix[j] + _area[j]);
			}
		}

		internal double UniformMixDebt()
		{
			ShapeMask mask = _prepared[0].Mask;
			if (mask.Area != mask.Width * mask.Height)
			{
				return 0.0;
			}
			foreach (DefaultVisualGroup group in Groups)
			{
				if (!group.SameMask || group.Mask.Signature != mask.Signature)
				{
					return 0.0;
				}
			}
			int num = _solver._p.Width / mask.Width;
			int num2 = 0;
			foreach (DefaultVisualGroup group2 in Groups)
			{
				int num3 = (group2.Members.Count + num - 1) / num * mask.Height;
				num2 = checked(num2 + num3);
			}
			if (num2 > _solver._p.Height)
			{
				return 0.0;
			}
			Array.Clear(_mixedRows, 0, _mixedRows.Length);
			foreach (DefaultVisualGroup group3 in Groups)
			{
				foreach (int rowY in group3.RowYs)
				{
					_mixedRows[rowY]++;
				}
			}
			int num4 = 0;
			int[] mixedRows = _mixedRows;
			foreach (int num5 in mixedRows)
			{
				num4 = checked(num4 + Math.Max(0, num5 - 1));
			}
			return 5.0 * (double)num4;
		}

		internal bool SidePocket(DefaultVisualGroup group)
		{
			if (group.Mask.Area > 2 || !group.Rectangle)
			{
				return false;
			}
			foreach (DefaultVisualGroup group2 in Groups)
			{
				if (group2 != group && group2.Members.Count > 1 && group2.TallSolid && group2.Top <= group.Top && group2.Bottom >= group.Bottom && (group2.Right <= group.Left || group2.Left >= group.Right))
				{
					return true;
				}
			}
			return false;
		}

		internal bool CrossesOtherBand(DefaultVisualGroup group)
		{
			foreach (DefaultVisualGroup group2 in Groups)
			{
				if (group2 == group || group2.Members.Count <= 1)
				{
					continue;
				}
				foreach (Placement member in group2.Members)
				{
					if (member.Y < group.Top && member.Y + member.Mask.Height > group.Top)
					{
						return true;
					}
				}
			}
			return false;
		}

		internal double AddDensityDebt(double debt)
		{
			if (_prepared.Length == 0 || _solver._p.Fixed.Count != 0)
			{
				return debt;
			}
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			double num4 = 0.0;
			for (int i = 1; i < _bottom; i++)
			{
				num += _cross[i];
				if (num == 0)
				{
					double num5 = (double)(_prefix[i] - _prefix[num2]) / (double)(i - num2);
					if (num3 > 0 && num5 > num4)
					{
						debt += 4.0 * (num5 - num4) / (double)_solver._p.Width;
					}
					num4 = num5;
					num2 = i;
					num3++;
				}
			}
			double num6 = (double)(_prefix[_bottom] - _prefix[num2]) / (double)(_bottom - num2);
			if (num3 > 0 && num6 > num4)
			{
				debt += 4.0 * (num6 - num4) / (double)_solver._p.Width;
			}
			return debt;
		}
	}

	private sealed record WholeColumnPlan(string ItemId, int Start, int Height, int StripLength, Placement[] Pins);

	private sealed record WholeColumnPick(Placement[] Q, SpaceGateCounts Counts, double Value, int Ordinal)
	{
		internal (int, int, int, double, int) Key => (Counts.A, Counts.Enclosed, Counts.B, Value, Ordinal);
	}

	private struct DeferredShelfChoice
	{
		internal readonly Template T;

		internal readonly int X;

		internal readonly int Y;

		internal Placement[]? Q;

		internal string? Key;

		internal DeferredShelfChoice(Template template, int x, int y)
		{
			T = template;
			X = x;
			Y = y;
			Q = null;
			Key = null;
		}
	}

	private sealed class DeferredShelfKey : IEquatable<DeferredShelfKey>
	{
		private readonly int _pass;

		private readonly int _hash;

		private readonly string _layout;

		private readonly string _style;

		private readonly Family[] _groups;

		internal DeferredShelfKey(int pass, string layout, string style, Family[] groups)
		{
			_pass = pass;
			_layout = layout;
			_style = style;
			_groups = groups;
			int num = (pass * 31 + StringComparer.Ordinal.GetHashCode(layout)) * 31 + StringComparer.Ordinal.GetHashCode(style);
			foreach (Family o in groups)
			{
				num = (num * 16777619) ^ RuntimeHelpers.GetHashCode(o);
			}
			_hash = num;
		}

		public bool Equals(DeferredShelfKey? other)
		{
			if (this == other)
			{
				return true;
			}
			if (other == null || _hash != other._hash || _pass != other._pass || _layout != other._layout || _style != other._style || _groups.Length != other._groups.Length)
			{
				return false;
			}
			for (int i = 0; i < _groups.Length; i++)
			{
				if ((object)_groups[i] != other._groups[i])
				{
					return false;
				}
			}
			return true;
		}

		public override bool Equals(object? o)
		{
			if (o is DeferredShelfKey other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return _hash;
		}
	}

	private sealed class FastMetricShape
	{
		internal readonly HashSet<string> Masks = new HashSet<string>(StringComparer.Ordinal);

		internal LayoutItem First;
	}

	private sealed class FastMetricGroup
	{
		internal readonly string Name;

		internal readonly int Index;

		internal readonly List<Placement> Items;

		internal readonly HashSet<int> Rows = new HashSet<int>();

		internal readonly Dictionary<string, FastMetricShape> Shapes = new Dictionary<string, FastMetricShape>(StringComparer.Ordinal);

		internal int Left;

		internal int Top;

		internal int Bottom;

		internal int MaxArea;

		internal int Area;

		internal int Portrait;

		internal int MinimumWidth;

		internal LayoutItem First;

		internal FastMetricGroup(string name, int index, int capacity)
		{
			Name = name;
			Index = index;
			Items = new List<Placement>(capacity);
		}

		internal void Clear()
		{
			Items.Clear();
			Rows.Clear();
			foreach (FastMetricShape value in Shapes.Values)
			{
				value.Masks.Clear();
			}
			Left = (Top = int.MaxValue);
			Bottom = int.MinValue;
			MaxArea = (Area = (Portrait = 0));
		}
	}

	private sealed record FastMetricItem(LayoutItem Doc, FastMetricGroup Group, FastMetricShape Shape, bool Anchor, bool InterlockAnchor, int MinimumWidth);

	private sealed class FastMetricCohort
	{
		internal readonly HashSet<int> Types = new HashSet<int>();

		internal readonly HashSet<int> Rows = new HashSet<int>();

		internal bool Active;
	}

	private sealed class FastMetricWorkspace
	{
		private readonly Native34Solver _solver;

		private readonly FastMetricGroup[] _groups;

		private readonly Dictionary<string, FastMetricItem> _items = new Dictionary<string, FastMetricItem>(StringComparer.Ordinal);

		private readonly Dictionary<(string Category, string Mask), FastMetricCohort> _cohorts = new Dictionary<(string, string), FastMetricCohort>();

		private readonly List<FastMetricCohort> _activeCohorts = new List<FastMetricCohort>();

		private readonly List<GroupMetric> _bands = new List<GroupMetric>();

		private readonly Placement[] _all;

		private readonly int _fixedHeight;

		internal FastMetricWorkspace(Native34Solver solver)
		{
			_solver = solver;
			_groups = solver._p.Items.GroupBy<LayoutItem, string>(Type, StringComparer.Ordinal).OrderBy<IGrouping<string, LayoutItem>, string>((IGrouping<string, LayoutItem> g) => g.Key, StringComparer.Ordinal).Select((IGrouping<string, LayoutItem> g, int k) => new FastMetricGroup(g.Key, k, g.Count()))
				.ToArray();
			Dictionary<string, FastMetricGroup> dictionary = _groups.ToDictionary<FastMetricGroup, string>((FastMetricGroup g) => g.Name, StringComparer.Ordinal);
			foreach (LayoutItem item in solver._p.Items)
			{
				FastMetricGroup fastMetricGroup = dictionary[Type(item)];
				string key = solver.ShapeKey(item);
				if (!fastMetricGroup.Shapes.TryGetValue(key, out FastMetricShape value))
				{
					fastMetricGroup.Shapes.Add(key, value = new FastMetricShape());
				}
				_items.Add(item.StableId, new FastMetricItem(item, fastMetricGroup, value, solver.Anchor(item), solver._interlockAnchors.Contains(item.StableId), solver._minimumWidths[item]));
			}
			_all = new Placement[solver._p.Fixed.Count + solver._p.Items.Count];
			for (int num = 0; num < solver._p.Fixed.Count; num++)
			{
				_all[num] = solver._p.Fixed[num];
			}
			_fixedHeight = ((!solver._obstacleVisualActive) ? solver._p.Fixed.Select((Placement q) => q.Y + q.Mask.Height).DefaultIfEmpty().Max() : 0);
		}

		internal Metrics Measure(IReadOnlyList<Placement> movable)
		{
			FastMetricGroup[] groups = _groups;
			for (int i = 0; i < groups.Length; i++)
			{
				groups[i].Clear();
			}
			foreach (FastMetricCohort activeCohort in _activeCohorts)
			{
				activeCohort.Types.Clear();
				activeCohort.Rows.Clear();
				activeCohort.Active = false;
			}
			_activeCohorts.Clear();
			_bands.Clear();
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			int num4 = _fixedHeight;
			double num5 = 0.0;
			double num6 = 0.0;
			for (int j = 0; j < movable.Count; j++)
			{
				Placement placement = movable[j];
				FastMetricItem fastMetricItem = _items[placement.StableId];
				FastMetricGroup fastMetricGroup = fastMetricItem.Group;
				if (fastMetricGroup.Items.Count == 0)
				{
					fastMetricGroup.First = fastMetricItem.Doc;
					fastMetricGroup.MinimumWidth = fastMetricItem.MinimumWidth;
				}
				fastMetricGroup.Items.Add(placement);
				fastMetricGroup.Rows.Add(placement.Y);
				fastMetricGroup.Left = Math.Min(fastMetricGroup.Left, placement.X);
				fastMetricGroup.Top = Math.Min(fastMetricGroup.Top, placement.Y);
				fastMetricGroup.Bottom = Math.Max(fastMetricGroup.Bottom, placement.Y + placement.Mask.Height);
				checked
				{
					fastMetricGroup.Area += placement.Mask.Area;
					fastMetricGroup.MaxArea = Math.Max(fastMetricGroup.MaxArea, placement.Mask.Area);
				}
				if (placement.Mask.Width <= placement.Mask.Height)
				{
					fastMetricGroup.Portrait++;
				}
				else
				{
					num++;
				}
				if (fastMetricItem.Shape.Masks.Count == 0)
				{
					fastMetricItem.Shape.First = fastMetricItem.Doc;
				}
				fastMetricItem.Shape.Masks.Add(placement.Mask.Signature);
				_all[_solver._p.Fixed.Count + j] = placement;
				num4 = Math.Max(num4, placement.Y + placement.Mask.Height);
				num6 += (double)placement.Mask.Area * (double)(placement.Y * _solver._p.Width + placement.X);
				if (fastMetricItem.Anchor)
				{
					num2 = checked(num2 + placement.Mask.Area);
					num5 += (double)placement.Mask.Area * (double)placement.Y;
					if (fastMetricItem.InterlockAnchor)
					{
						num3 = Math.Max(num3, placement.Y + placement.Mask.Height);
					}
				}
				if (placement.Mask.Area >= 4)
				{
					(string, string) key = (placement.Category, placement.Mask.Signature);
					if (!_cohorts.TryGetValue(key, out FastMetricCohort value))
					{
						_cohorts.Add(key, value = new FastMetricCohort());
					}
					if (!value.Active)
					{
						value.Active = true;
						_activeCohorts.Add(value);
					}
					value.Types.Add(fastMetricGroup.Index);
					value.Rows.Add(placement.Y);
				}
			}
			int num7 = 0;
			int num8 = 0;
			int num9 = 0;
			int num10 = 0;
			int num11 = 0;
			int num12 = 0;
			double num13 = 0.0;
			groups = _groups;
			foreach (FastMetricGroup fastMetricGroup2 in groups)
			{
				if (fastMetricGroup2.Items.Count == 0)
				{
					continue;
				}
				(int, int) tuple = _solver._metrics.Components(fastMetricGroup2.Items);
				int num14 = 0;
				foreach (FastMetricShape value2 in fastMetricGroup2.Shapes.Values)
				{
					if (value2.Masks.Count > 0 && !_solver.Interlocking(value2.First))
					{
						num14 += Math.Max(0, value2.Masks.Count - 1);
					}
				}
				bool flag = fastMetricGroup2.Items.Count > 1 && _solver.Interlocking(fastMetricGroup2.First);
				GroupMetric groupMetric = new GroupMetric(fastMetricGroup2.Name, fastMetricGroup2.Items.Count, tuple.Item1, fastMetricGroup2.Area - tuple.Item2, fastMetricGroup2.Rows.Count, num14, fastMetricGroup2.Portrait, flag, fastMetricGroup2.Left, fastMetricGroup2.Top, fastMetricGroup2.Bottom, fastMetricGroup2.MaxArea);
				_bands.Add(groupMetric);
				num7 += Math.Max(0, groupMetric.Regions - 1);
				num8 += groupMetric.DetachedArea;
				num9 += Math.Max(0, groupMetric.Rows - 1);
				num10 += groupMetric.Mixed;
				num12 += groupMetric.Left;
				if (flag)
				{
					num11 += groupMetric.Portrait;
				}
				num13 += (double)Math.Max(0, groupMetric.Rows - (int)Math.Ceiling((double)(groupMetric.Count * fastMetricGroup2.MinimumWidth) / (double)_solver._p.Width)) / (double)groupMetric.Count;
			}
			if (_solver._obstacleVisualActive)
			{
				_solver._metrics.MeasureObstacleSpace(_solver._p, movable);
			}
			else
			{
				_solver._metrics.MeasureSpace(_solver._p, _all);
			}
			int num15 = 0;
			int num16 = 0;
			for (int k = 0; k < _bands.Count; k++)
			{
				for (int l = k + 1; l < _bands.Count; l++)
				{
					GroupMetric groupMetric2 = _bands[k];
					GroupMetric groupMetric3 = _bands[l];
					if (Math.Min(groupMetric2.Bottom, groupMetric3.Bottom) > Math.Max(groupMetric2.Top, groupMetric3.Top))
					{
						int top = groupMetric2.Top;
						int i = groupMetric2.Bottom;
						int top2 = groupMetric3.Top;
						int bottom = groupMetric3.Bottom;
						if (top != top2 || i != bottom)
						{
							num15++;
						}
					}
					if ((groupMetric2.ItemArea > groupMetric3.ItemArea && groupMetric2.Top > groupMetric3.Top) || (groupMetric3.ItemArea > groupMetric2.ItemArea && groupMetric3.Top > groupMetric2.Top))
					{
						num16++;
					}
				}
			}
			int num17 = 0;
			foreach (FastMetricCohort activeCohort2 in _activeCohorts)
			{
				if (activeCohort2.Types.Count > 1)
				{
					num17 += Math.Max(0, activeCohort2.Rows.Count - 1);
				}
			}
			int num18 = 0;
			for (int m = 0; m < movable.Count; m++)
			{
				Placement placement2 = movable[m];
				if (_items[placement2.StableId].Anchor)
				{
					continue;
				}
				Cell[] rawCells = placement2.Mask.RawCells;
				foreach (Cell cell in rawCells)
				{
					if (placement2.Y + cell.Y < num3)
					{
						num18++;
					}
				}
			}
			return new Metrics(_bands.ToArray(), num7, num8, num9, num10, num, num11, num15, num12, num16, _solver._metrics.MiddleCount, _solver._metrics.LargestMiddle, num4, num5, num2, num6, num17, num13, num18);
		}
	}

	private sealed class Ranked
	{
		public LayoutPoolKey Key;

		public Placement[] Q = Array.Empty<Placement>();

		public Metrics M;

		public double Value;

		public double? Preference;

		public string? Signature;
	}

	public sealed record SearchProgress(LayoutResult Result, int Batch, long NewNodes, long TotalNodes, int NewCandidates, int TotalCandidates, int RawSolutions, bool Improved, bool Exhausted, bool CanContinue, string Reason);

	private sealed record SearchTick(Placement[]? Solution);

	private sealed class Route
	{
		public string Id = "";

		public IEnumerator<SearchTick> Iterator;

		public bool Done;

		public bool Started;

		public long Nodes;
	}

	public sealed class SearchSession : IDisposable
	{
		private readonly object _gate = new object();

		private readonly Native34Solver _owner;

		private readonly Placement[] _rollback;

		private CompactMemo? _compactMemo;

		private readonly bool _requireFresh;

		private readonly HashSet<LayoutPoolKey> _seen = new HashSet<LayoutPoolKey>();

		private readonly List<Route> _routes = new List<Route>();

		private bool _seeded;

		private bool _disposed;

		private bool _candidateCap;

		private int _route;

		private int _batch;

		private int _raw;

		private int _quantumUsed;

		private int _unfinishedRoutes;

		private LayoutPoolKey? _bestKey;

		private Placement[]? _compactContinuationInput;

		internal bool FreshOnly => _requireFresh;

		public long TotalNodes { get; private set; }

		public int UniqueCandidates => _seen.Count;

		public string Diagnostic => _owner.Diagnostic;

		public bool CollectsDiagnostics => !_owner._gameTelemetryOff;

		public bool Exhausted
		{
			get
			{
				if (_seeded)
				{
					return _routes.All((Route r) => r.Done);
				}
				return false;
			}
		}

		public bool CanContinue
		{
			get
			{
				if (!_disposed && !_candidateCap)
				{
					return !Exhausted;
				}
				return false;
			}
		}

		internal void SetCompactContinuationInput(IReadOnlyList<Placement>? previous)
		{
			_compactContinuationInput = ((!_owner._runtimeTarget || _requireFresh) ? null : previous?.ToArray());
		}

		internal SearchSession(Native34Solver owner, Placement[] rollback, bool requireFresh)
		{
			_owner = owner;
			_rollback = rollback;
			_requireFresh = requireFresh;
		}

		private void Seeds(CancellationToken cancellation, InsertWork.Page? work)
		{
			if (_seeded)
			{
				return;
			}
			string[] array;
			try
			{
				array = new string[3] { "shelf", "compact", "unit-tail" };
				foreach (string layout in array)
				{
					string[] array2 = new string[8] { "item-area", "family-area", "height", "width", "cohort", "category", "constrained", "small" };
					foreach (string order in array2)
					{
						cancellation.ThrowIfCancellationRequested();
						if (work != null && !work.Try(InsertWork.Stage.Seed))
						{
							throw new InsertWorkExhausted();
						}
						_owner.RunStage("fresh:" + layout + ":" + order, delegate
						{
							_owner.Shelf(order, "portrait", layout);
						});
					}
				}
			}
			catch (InsertWorkExhausted) when (work != null)
			{
			}
			if (_owner._defaultVisualActive)
			{
				_owner.RunStage("default-visual-seeds", _owner.DefaultVisualSeeds);
			}
			if (_owner._p.Items.Count == 0)
			{
				_owner.Add(Array.Empty<Placement>(), "fresh:empty");
			}
			foreach (LayoutPoolKey key in _owner._pool.Keys)
			{
				_seen.Add(key);
			}
			array = new string[4] { "item-area", "height", "constrained", "small" };
			foreach (string text in array)
			{
				bool[] array3 = new bool[2] { true, false };
				foreach (bool flag in array3)
				{
					string id = "resume:" + text + ":" + (flag ? "whole" : "flexible");
					_routes.Add(new Route
					{
						Id = id,
						Iterator = ((_owner._wordRefill || _owner._defaultVisualActive) ? _owner.EnumerateWordRefill(text, flag) : _owner.EnumerateFresh(text, flag)).GetEnumerator()
					});
				}
			}
			_unfinishedRoutes = _routes.Count;
			_seeded = true;
		}

		public SearchProgress Advance(int nodeBudget = 25000, int solutionBatch = 64)
		{
			return Advance(nodeBudget, solutionBatch, CancellationToken.None);
		}

		internal SearchProgress Advance(int nodeBudget, int solutionBatch, CancellationToken cancellation, InsertWork.Page? insertionWork = null, bool cancelDetachedRefills = false)
		{
			lock (_gate)
			{
				_owner._insertionWork = insertionWork;
				try
				{
					return AdvanceCore(nodeBudget, solutionBatch, cancellation, insertionWork, cancelDetachedRefills);
				}
				finally
				{
					_owner._insertionWork = null;
				}
			}
		}

		private SearchProgress AdvanceCore(int nodeBudget, int solutionBatch, CancellationToken cancellation, InsertWork.Page? insertionWork, bool cancelDetachedRefills)
		{
			if (nodeBudget < 1 || solutionBatch < 1)
			{
				throw new ArgumentException("Positive work and solution batches required.");
			}
			if (_disposed)
			{
				throw new ObjectDisposedException("SearchSession");
			}
			long totalNodes = TotalNodes;
			int count = _seen.Count;
			int raw = _raw;
			cancellation.ThrowIfCancellationRequested();
			if (insertionWork != null)
			{
				if (!_requireFresh)
				{
					throw new InvalidOperationException("Insertion work is not a manual-sort budget.");
				}
				if (!insertionWork.Try(InsertWork.Stage.Output, _owner._pool.Count))
				{
					return new SearchProgress(new LayoutResult(Complete: false, Array.Empty<Placement>(), default(LayoutScore), UsedFallback: false, TimedOut: false, TimeSpan.Zero, 0, 0), _batch++, 0L, TotalNodes, 0, _seen.Count, 0, Improved: false, Exhausted, CanContinue: false, "insert-work");
				}
			}
			Seeds(cancellation, insertionWork);
			while (TotalNodes - totalNodes < nodeBudget && _raw - raw < solutionBatch && !_candidateCap && _unfinishedRoutes > 0)
			{
				if (_quantumUsed == 0)
				{
					cancellation.ThrowIfCancellationRequested();
				}
				Route route = _routes[_route];
				if (route.Done)
				{
					_route = (_route + 1) % _routes.Count;
					_quantumUsed = 0;
					continue;
				}
				if (insertionWork != null)
				{
					if (!route.Started && !insertionWork.Try(InsertWork.Stage.Route))
					{
						break;
					}
					route.Started = true;
					if (!insertionWork.Try(InsertWork.Stage.Node))
					{
						break;
					}
				}
				try
				{
					if (!route.Iterator.MoveNext())
					{
						route.Done = true;
						_unfinishedRoutes--;
						route.Iterator.Dispose();
						_route = (_route + 1) % _routes.Count;
						_quantumUsed = 0;
						continue;
					}
					_quantumUsed++;
					SearchTick current = route.Iterator.Current;
					if (current.Solution == null)
					{
						TotalNodes++;
						route.Nodes++;
					}
					else
					{
						_raw++;
						_owner.ChargeInsert(InsertWork.Stage.CandidateKey, current.Solution.Length);
						LayoutPoolKey layoutPoolKey = _owner.MakeLayoutKey(current.Solution);
						if (_seen.Add(layoutPoolKey))
						{
							_owner.Add(current.Solution, route.Id, layoutPoolKey);
						}
						else if (_owner._pool.ContainsKey(layoutPoolKey))
						{
							_owner.Add(current.Solution, route.Id, layoutPoolKey);
						}
						if (_seen.Count >= 4096)
						{
							_candidateCap = true;
						}
					}
				}
				catch (InsertWorkExhausted) when (insertionWork != null)
				{
					break;
				}
				if (_quantumUsed == 128)
				{
					_route = (_route + 1) % _routes.Count;
					_quantumUsed = 0;
				}
			}
			if (_owner._defaultVisualActive && !_candidateCap)
			{
				cancellation.ThrowIfCancellationRequested();
				if (cancelDetachedRefills)
				{
					_owner.RunStage("default-rectangle-recovery", delegate
					{
						_owner.DefaultRectangularRecovery(cancellation);
					});
				}
				else
				{
					_owner.RunStage("default-rectangle-recovery", _owner.DefaultRectangularRecovery);
				}
				_owner.RunStage("default-uniform-rows", _owner.DefaultUniformRows);
				_owner.RunStage("default-regular-groups", _owner.DefaultRegularGroupSeeds);
				cancellation.ThrowIfCancellationRequested();
				if (cancelDetachedRefills)
				{
					_owner.RunStage("default-gun-repair", delegate
					{
						_owner.DefaultGunRepairSeeds(cancellation);
					});
				}
				else
				{
					_owner.RunStage("default-gun-repair", _owner.DefaultGunRepairSeeds);
				}
				cancellation.ThrowIfCancellationRequested();
				_owner.RunStage("default-interlock-refine", _owner.RefineDefaultInterlocks);
				_owner.RunStage("default-band-order-refine", _owner.RefineDefaultBandOrder);
				_owner.RunStage("default-tail-refine", _owner.RefineDefaultTail);
				_owner.RunStage("default-left-group-refine", _owner.RefineDefaultLeftGroups);
				_owner.RunStage("default-upper-pocket-refine", _owner.RefineDefaultUpperPockets);
				_owner.RunStage("default-left-row-refine", _owner.RefineDefaultLeftRows);
				foreach (LayoutPoolKey key in _owner._pool.Keys)
				{
					_seen.Add(key);
				}
				if (_seen.Count >= 4096)
				{
					_candidateCap = true;
				}
			}
			cancellation.ThrowIfCancellationRequested();
			if (insertionWork != null)
			{
				_owner._insertionWork = null;
			}
			List<Ranked> list = _owner.RankAndRetain();
			Ranked ranked = list.FirstOrDefault();
			if (_owner._obstacleVisualActive && _owner._p.Fixed.Count >= 2 && ranked != null)
			{
				ranked = _owner.ChooseObstacleRoom(list, ranked);
			}
			Placement[] compactContinuationInput = _compactContinuationInput;
			_compactContinuationInput = null;
			Placement[] array = ranked?.Q;
			bool heldReference = false;
			bool flag = false;
			if (_owner._runtimeTarget && !_requireFresh && ranked != null)
			{
				Ranked first = ranked;
				_owner._compactClick = new CompactClick(_compactMemo ?? (_compactMemo = new CompactMemo(_owner._p)));
				try
				{
					ranked = _owner.SelectSpaceCandidate(list, first, cancellation, out SpaceGateCounts after);
					array = ranked.Q;
					if (after.A > 0)
					{
						array = _owner.SelectMemoizedWholeColumn(array, after, cancellation, out SpaceGateCounts selectedCounts);
						after = selectedCounts ?? after;
					}
					if (after.Enclosed > 0)
					{
						SpaceGateBoard spaceGateBoard = _owner._spaceGateBoard;
						after = _owner.MeasureSpaceGate(spaceGateBoard, array, detailed: true, restoreBoard: true);
						array = _owner.MoveEnclosedWholeGroups(array, after, cancellation);
					}
					Placement[] firstReference = array;
					if (compactContinuationInput != null && ValidateLayout(_owner._p, compactContinuationInput))
					{
						SpaceGateBoard spaceGateBoard2 = _owner._spaceGateBoard;
						if (!SpaceGateBoard.Passes(_owner.MeasureSpaceGate(spaceGateBoard2, compactContinuationInput), _owner.MeasureSpaceGate(spaceGateBoard2, array), enclosedGain: true) || LayoutHeight(array) >= LayoutHeight(compactContinuationInput))
						{
							array = compactContinuationInput;
						}
					}
					array = _owner.SelectFinalCompact(list, first, array, compactContinuationInput, firstReference, cancellation, out heldReference);
					Placement[] array2 = array;
					array = _owner.ChooseFinalRows(array, cancellation);
					flag = array2 != array;
				}
				finally
				{
					_owner._compactClick = null;
				}
			}
			if (_owner._obstacleVisualActive && _owner._p.Fixed.Count > 0 && ranked != null)
			{
				array = _owner.PolishObstacleLayout(ranked.Q);
				array = _owner.SelectLessFragmented(list, ranked, array);
				array = _owner.PolishObstacleLayout(array, 2);
				array = _owner.TranslateObstacleBands(array);
			}
			cancellation.ThrowIfCancellationRequested();
			LayoutPoolKey layoutPoolKey2 = ((array != ranked?.Q) ? _owner.MakeLayoutKey(array) : ranked?.Key);
			bool flag2 = layoutPoolKey2 != null && !layoutPoolKey2.Equals(_bestKey);
			_bestKey = layoutPoolKey2;
			if (ranked == null && _requireFresh)
			{
				return new SearchProgress(new LayoutResult(Complete: false, Array.Empty<Placement>(), default(LayoutScore), UsedFallback: false, TimedOut: false, TimeSpan.Zero, 0, 0), _batch++, TotalNodes - totalNodes, TotalNodes, _seen.Count - count, _seen.Count, _raw - raw, Improved: false, Exhausted, CanContinue, _owner._obstacleVisualActive ? "no-complete-fixed-placement-layout" : "no-complete-insertion-layout");
			}
			Placement[] array3 = (array ?? _rollback).ToArray();
			if (!ValidateLayout(_owner._p, array3))
			{
				throw new InvalidOperationException("Final immutable geometry validation failed.");
			}
			if (insertionWork == null && !_owner._childSummaryOnly && !_owner._gameTelemetryOff)
			{
				_owner.TraceRetained(list, ranked);
			}
			Metrics m = ((array != ranked?.Q) ? _owner.Measure(array3) : (ranked?.M ?? _owner.Measure(array3)));
			LayoutScore score = ((_owner._childSummaryOnly || _owner._gameTelemetryOff) ? ValidatePrivateChildProblem(_owner._p) : DeterministicSolver.Evaluate(_owner._p, array3));
			(int, int, int) tuple = DeterministicSolver.EvaluateSpaceMetrics(_owner._p, array3);
			bool flag3 = heldReference && !flag;
			string text = (flag3 ? "n7-held-reference" : (flag ? "n7-row-bands-selected" : ((ranked == null) ? "no-fresh-complete-layout" : (_candidateCap ? "candidate-memory-cap" : (Exhausted ? "generated-search-space-exhausted" : (flag2 ? "fresh-best-selected" : "no-better-candidate-this-batch"))))));
			if (insertionWork == null && !_owner._childSummaryOnly && !_owner._gameTelemetryOff)
			{
				_owner.Diagnostic = $"engine=global313-session, batch={_batch}, newNodes={TotalNodes - totalNodes}, totalNodes={TotalNodes}, unique={_seen.Count}, retained={_owner._pool.Count}, rawSolutions={_raw}, source=fresh-only, reason={text}, after=[{Summary(m)}], routes=[{string.Join(';', _routes.Select((Route r) => $"{r.Id}:nodes={r.Nodes}:done={r.Done}"))}]";
			}
			return new SearchProgress(new LayoutResult(Complete: true, array3, score, ranked == null || flag3, TimedOut: false, TimeSpan.Zero, tuple.Item1, tuple.Item2), _batch++, TotalNodes - totalNodes, TotalNodes, _seen.Count - count, _seen.Count, _raw - raw, flag2, Exhausted, CanContinue, text);
		}

		public void Dispose()
		{
			lock (_gate)
			{
				if (_disposed)
				{
					return;
				}
				foreach (Route route in _routes)
				{
					route.Iterator.Dispose();
				}
				_routes.Clear();
				_compactMemo?.Clear();
				_owner._compactClick = null;
				_disposed = true;
			}
		}
	}

	private sealed class HeightFeasibility
	{
		private sealed class Shape
		{
			internal readonly ShapeMask Mask;

			internal readonly int[] Rows;

			internal readonly int[] Columns;

			internal readonly int FirstHeight;

			internal readonly int MinColor;

			internal Shape(ShapeMask m, LayoutProblem p)
			{
				Mask = m;
				Rows = new int[m.Height];
				Columns = new int[m.Width];
				int num = 0;
				Cell[] rawCells = m.RawCells;
				for (int i = 0; i < rawCells.Length; i++)
				{
					Cell cell = rawCells[i];
					Rows[cell.Y]++;
					Columns[cell.X]++;
					num += (cell.X + cell.Y) & 1;
				}
				MinColor = Math.Min(num, m.Area - num);
				FirstHeight = int.MaxValue;
				for (int j = 0; j <= p.Height - m.Height; j++)
				{
					for (int k = 0; k <= p.Width - m.Width; k++)
					{
						bool flag = true;
						rawCells = m.RawCells;
						for (int i = 0; i < rawCells.Length; i++)
						{
							Cell cell2 = rawCells[i];
							if (!p.Usable[k + cell2.X, j + cell2.Y])
							{
								flag = false;
								break;
							}
						}
						if (flag)
						{
							FirstHeight = j + m.Height;
							return;
						}
					}
				}
			}
		}

		private readonly LayoutProblem _p;

		private readonly Shape[][] _items;

		private readonly Dictionary<int, bool> _tested = new Dictionary<int, bool>();

		internal HeightFeasibility(LayoutProblem p)
		{
			if (p.Fixed.Count != 0)
			{
				throw new ArgumentException("Height proofs exclude fixed inventory.");
			}
			_p = p;
			Dictionary<string, Shape> catalog = new Dictionary<string, Shape>(StringComparer.Ordinal);
			_items = p.Items.Select((LayoutItem i) => i.Orientations.Select((Orientation o) => Get(o.Mask)).Distinct().ToArray()).ToArray();
			Shape Get(ShapeMask m)
			{
				if (!catalog.TryGetValue(m.Signature, out Shape value))
				{
					catalog.Add(m.Signature, value = new Shape(m, p));
				}
				return value;
			}
		}

		internal bool CannotFit(int h)
		{
			if (h < 0 || h > _p.Height)
			{
				throw new ArgumentOutOfRangeException("h");
			}
			if (_tested.TryGetValue(h, out var value))
			{
				return value;
			}
			bool flag = Prove(h);
			_tested.Add(h, flag);
			return flag;
		}

		private bool Prove(int h)
		{
			int width = _p.Width;
			Shape[][] choices = new Shape[_items.Length][];
			int area = 0;
			int num = 0;
			for (int i = 0; i < _items.Length; i++)
			{
				Shape[] array = _items[i].Where((Shape m) => m.FirstHeight <= h).ToArray();
				if (array.Length == 0)
				{
					return true;
				}
				choices[i] = array;
				area += array.Min((Shape g) => g.Mask.Area);
				num += array.Min((Shape g) => g.MinColor);
			}
			int[] array2 = new int[h];
			int[] array3 = new int[width];
			int num2 = 0;
			int num3 = 0;
			for (int num4 = 0; num4 < h; num4++)
			{
				for (int num5 = 0; num5 < width; num5++)
				{
					if (_p.Usable[num5, num4])
					{
						array2[num4]++;
						array3[num5]++;
						num2++;
						num3 += (num5 + num4) & 1;
					}
				}
			}
			if (area > num2)
			{
				return true;
			}
			int num6 = Math.Min(num3, num2 - num3);
			if (num > num6)
			{
				return true;
			}
			if (!Axis(row: true, array2, h, width))
			{
				return Axis(row: false, array3, width, h);
			}
			return true;
			bool Axis(bool row, int[] capacities, int span, int cross)
			{
				if (cross > 63)
				{
					return false;
				}
				int num7 = 0;
				for (int j = 0; j < span; j++)
				{
					int num8 = capacities[j];
					ulong num9 = ulong.MaxValue >> 63 - num8;
					ulong num10 = 1uL;
					Shape[][] array4 = choices;
					foreach (Shape[] obj in array4)
					{
						ulong num11 = 0uL;
						Shape[] array5 = obj;
						foreach (Shape shape in array5)
						{
							int[] array6 = (row ? shape.Rows : shape.Columns);
							int num12 = array6.Length;
							int num13 = span - num12;
							if (j >= num12 || j < num13)
							{
								num11 |= 1;
							}
							int num14 = Math.Max(0, j - num13);
							int num15 = Math.Min(j, num12 - 1);
							for (int m = num14; m <= num15; m++)
							{
								num11 |= (ulong)(1L << array6[m]);
							}
						}
						ulong num16 = 0uL;
						while (num11 != 0L)
						{
							num16 |= num10 << DefaultBitOperations.TrailingZeroCount(num11);
							num11 &= num11 - 1;
						}
						num10 = num16 & num9;
						if (num10 == 0L)
						{
							return true;
						}
					}
					num7 += DefaultBitOperations.Log2(num10);
				}
				return area > num7;
			}
		}
	}

	private sealed class InsertCounts
	{
		private readonly int[] _offsets;

		private readonly ulong[] _masks;

		internal readonly ulong[] Words;

		internal InsertCounts(int[] initial)
		{
			_offsets = new int[initial.Length];
			_masks = new ulong[initial.Length];
			int num = 0;
			for (int i = 0; i < initial.Length; i++)
			{
				int num2 = 1;
				for (int num3 = initial[i] >> 1; num3 != 0; num3 >>= 1)
				{
					num2++;
				}
				_offsets[i] = num;
				_masks[i] = (ulong)((1L << num2) - 1);
				num = checked(num + num2);
			}
			Words = new ulong[(num + 63) / 64];
			for (int j = 0; j < initial.Length; j++)
			{
				Set(j, initial[j]);
			}
		}

		internal void Set(int i, int value)
		{
			int num = _offsets[i];
			int num2 = num >> 6;
			int num3 = num & 0x3F;
			ulong num4 = _masks[i];
			ulong num5 = (uint)value;
			Words[num2] = (Words[num2] & ~(num4 << num3)) | (num5 << num3);
			if (num3 != 0)
			{
				ulong num6 = num4 >> 64 - num3;
				if (num6 != 0L)
				{
					Words[num2 + 1] = (Words[num2 + 1] & ~num6) | (num5 >> 64 - num3);
				}
			}
		}

		internal int StateHash(ulong[] board)
		{
			int num = 17;
			ulong[] words = Words;
			foreach (ulong num2 in words)
			{
				num = (num * 16777619) ^ (int)num2;
				num = (num * 16777619) ^ (int)(num2 >> 32);
			}
			words = board;
			foreach (ulong num3 in words)
			{
				num = (num * 16777619) ^ (int)num3;
				num = (num * 16777619) ^ (int)(num3 >> 32);
			}
			return num;
		}
	}

	private sealed class InsertDead : IDisposable
	{
		private const int Limit = 60000;

		private const int SlabBits = 8;

		private const int SlabSize = 256;

		private readonly int _width;

		private readonly int _countWords;

		private readonly int _stride;

		private int _bucketSize;

		private int _capacity;

		private readonly List<ulong[]> _rows = new List<ulong[]>();

		private int[] _buckets = Array.Empty<int>();

		private int[] _hashes = Array.Empty<int>();

		internal int Count { get; private set; }

		internal InsertDead(int width, int countWords)
		{
			_width = width;
			_countWords = countWords;
			_stride = checked(width + countWords);
		}

		private static int Bucket(int hash, int mask)
		{
			int num = hash * -1640531527;
			return (num ^ (num >>> 16)) & mask;
		}

		private bool Matches(int index, ulong[] board, ulong[] counts, int hash)
		{
			if (_hashes[index] != hash)
			{
				return false;
			}
			ulong[] array = _rows[index >> 8];
			int num = (index & 0xFF) * _stride;
			if (array.AsSpan(num, _width).SequenceEqual(board))
			{
				return array.AsSpan(num + _width, _countWords).SequenceEqual(counts);
			}
			return false;
		}

		internal bool Contains(ulong[] board, ulong[] counts, int hash)
		{
			if (Count == 0)
			{
				return false;
			}
			int num = _bucketSize - 1;
			int num2 = Bucket(hash, num);
			while (_buckets[num2] != 0)
			{
				if (Matches(_buckets[num2] - 1, board, counts, hash))
				{
					return true;
				}
				num2 = (num2 + 1) & num;
			}
			return false;
		}

		private void Grow()
		{
			int num = ((_bucketSize == 0) ? 128 : (_bucketSize * 2));
			int[] array = ArrayPool<int>.Shared.Rent(num);
			Array.Clear(array, 0, num);
			int num2 = num - 1;
			for (int i = 0; i < Count; i++)
			{
				int num3 = Bucket(_hashes[i], num2);
				while (array[num3] != 0)
				{
					num3 = (num3 + 1) & num2;
				}
				array[num3] = i + 1;
			}
			Release(ref _buckets);
			_buckets = array;
			_bucketSize = num;
			int num4 = num / 2;
			if (_capacity < num4)
			{
				int[] array2 = ArrayPool<int>.Shared.Rent(num4);
				Array.Copy(_hashes, 0, array2, 0, Count);
				Release(ref _hashes);
				_hashes = array2;
				_capacity = num4;
			}
		}

		private static void Release(ref int[] a)
		{
			if (a.Length != 0)
			{
				ArrayPool<int>.Shared.Return(a);
				a = Array.Empty<int>();
			}
		}

		public void Dispose()
		{
			Release(ref _buckets);
			Release(ref _hashes);
			foreach (ulong[] row in _rows)
			{
				ArrayPool<ulong>.Shared.Return(row);
			}
			_rows.Clear();
			Count = (_capacity = (_bucketSize = 0));
		}

		internal void Add(ulong[] board, ulong[] counts, int hash)
		{
			if (Count >= 60000)
			{
				return;
			}
			if (_bucketSize == 0)
			{
				Grow();
			}
			int num = _bucketSize - 1;
			int num2 = Bucket(hash, num);
			while (_buckets[num2] != 0)
			{
				if (Matches(_buckets[num2] - 1, board, counts, hash))
				{
					return;
				}
				num2 = (num2 + 1) & num;
			}
			if (Count == _capacity)
			{
				Grow();
				num = _bucketSize - 1;
				num2 = Bucket(hash, num);
				while (_buckets[num2] != 0)
				{
					num2 = (num2 + 1) & num;
				}
			}
			int count = Count;
			int num3 = count >> 8;
			int num4 = (count & 0xFF) * _stride;
			if (num3 == _rows.Count)
			{
				int minimumLength = checked(256 * _stride);
				_rows.Add(ArrayPool<ulong>.Shared.Rent(minimumLength));
			}
			Array.Copy(board, 0, _rows[num3], num4, _width);
			Array.Copy(counts, 0, _rows[num3], num4 + _width, _countWords);
			_hashes[count] = hash;
			_buckets[num2] = count + 1;
			Count++;
		}
	}

	private sealed class InsertFrame
	{
		internal int Phase;

		internal int Area;

		internal int Holes;

		internal int Last;

		internal int Hash;

		internal int First;

		internal int Next;

		internal int HoleCell;

		internal long Prior;

		internal bool HoleVisited;

		internal SearchChoice? Undo;

		internal readonly List<SearchChoice> Choices = new List<SearchChoice>();

		internal readonly List<SearchChoice> Pool = new List<SearchChoice>();
	}

	private readonly record struct KeyAtom(string Id, int X, int Y, int Orientation, string Mask);

	private sealed class LayoutPoolKey : IEquatable<LayoutPoolKey>
	{
		private readonly KeyAtom[]? _atoms;

		private readonly int _hash;

		private readonly int _length;

		private string? _text;

		internal static readonly IComparer<LayoutPoolKey> Ordinal = Comparer<LayoutPoolKey>.Create((LayoutPoolKey a, LayoutPoolKey b) => StringComparer.Ordinal.Compare(a.Text, b.Text));

		internal string Text => _text ?? (_text = string.Create(_length, _atoms, delegate(Span<char> span, KeyAtom[] atoms)
		{
			int num = 0;
			for (int i = 0; i < atoms.Length; i++)
			{
				if (i != 0)
				{
					span[num++] = '|';
				}
				KeyAtom keyAtom = atoms[i];
				ReadOnlySpan<char> readOnlySpan = keyAtom.Id.AsSpan();
				ref Span<char> reference = ref span;
				int num2 = num;
				readOnlySpan.CopyTo(reference.Slice(num2, reference.Length - num2));
				num += keyAtom.Id.Length;
				span[num++] = '@';
				PutNumber(span, ref num, keyAtom.X);
				span[num++] = ',';
				PutNumber(span, ref num, keyAtom.Y);
				span[num++] = ',';
				PutNumber(span, ref num, keyAtom.Orientation);
				span[num++] = ':';
				readOnlySpan = keyAtom.Mask.AsSpan();
				reference = ref span;
				num2 = num;
				readOnlySpan.CopyTo(reference.Slice(num2, reference.Length - num2));
				num += keyAtom.Mask.Length;
			}
		}));

		internal LayoutPoolKey(string text)
		{
			_text = text;
			_hash = HashText(text);
		}

		internal LayoutPoolKey(KeyAtom[] atoms)
		{
			_atoms = atoms;
			int num = 17;
			int num2 = Math.Max(0, atoms.Length - 1);
			for (int i = 0; i < atoms.Length; i++)
			{
				KeyAtom keyAtom = atoms[i];
				num = Mix(num, keyAtom.Id.Length, keyAtom.X, keyAtom.Y, keyAtom.Orientation, keyAtom.Mask.Length);
				num2 = checked(num2 + keyAtom.Id.Length + keyAtom.Mask.Length + 4 + Digits(keyAtom.X) + Digits(keyAtom.Y) + Digits(keyAtom.Orientation));
			}
			_length = num2;
			_hash = num;
		}

		private static int Digits(int x)
		{
			int num = 1;
			while (x >= 10)
			{
				x /= 10;
				num++;
			}
			return num;
		}

		private static int Mix(int h, int idLength, int x, int y, int o, int maskLength)
		{
			h = (h * 16777619) ^ idLength;
			h = (h * 16777619) ^ x;
			h = (h * 16777619) ^ y;
			h = (h * 16777619) ^ o;
			return (h * 16777619) ^ maskLength;
		}

		private static int HashText(string text)
		{
			ReadOnlySpan<char> readOnlySpan = text.AsSpan();
			int num = 17;
			while (!readOnlySpan.IsEmpty)
			{
				int num2 = readOnlySpan.IndexOf('|');
				ReadOnlySpan<char> span = ((num2 < 0) ? readOnlySpan : readOnlySpan.Slice(0, num2));
				int num3 = span.IndexOf('@');
				if (num3 < 0)
				{
					return StringComparer.Ordinal.GetHashCode(text);
				}
				ref ReadOnlySpan<char> reference = ref span;
				int num4 = num3 + 1;
				ReadOnlySpan<char> span2 = reference.Slice(num4, reference.Length - num4);
				int num5 = span2.IndexOf(',');
				if (num5 < 0 || !Number(span2.Slice(0, num5), out var value))
				{
					return StringComparer.Ordinal.GetHashCode(text);
				}
				reference = ref span2;
				num4 = num5 + 1;
				span2 = reference.Slice(num4, reference.Length - num4);
				num5 = span2.IndexOf(',');
				if (num5 < 0 || !Number(span2.Slice(0, num5), out var value2))
				{
					return StringComparer.Ordinal.GetHashCode(text);
				}
				reference = ref span2;
				num4 = num5 + 1;
				span2 = reference.Slice(num4, reference.Length - num4);
				num5 = span2.IndexOf(':');
				if (num5 < 0 || !Number(span2.Slice(0, num5), out var value3))
				{
					return StringComparer.Ordinal.GetHashCode(text);
				}
				num = Mix(num, num3, value, value2, value3, span2.Length - num5 - 1);
				if (num2 < 0)
				{
					break;
				}
				reference = ref readOnlySpan;
				num4 = num2 + 1;
				readOnlySpan = reference.Slice(num4, reference.Length - num4);
			}
			return num;
		}

		private static bool Number(ReadOnlySpan<char> s, out int value)
		{
			value = 0;
			if (s.IsEmpty)
			{
				return false;
			}
			ReadOnlySpan<char> readOnlySpan = s;
			for (int i = 0; i < readOnlySpan.Length; i++)
			{
				int num = readOnlySpan[i] - 48;
				if ((uint)num > 9u || value > (int.MaxValue - num) / 10)
				{
					return false;
				}
				value = value * 10 + num;
			}
			return true;
		}

		private static void PutNumber(Span<char> span, ref int at, int value)
		{
			int num = Digits(value);
			int num2 = at + num;
			do
			{
				span[--num2] = (char)(48 + value % 10);
				value /= 10;
			}
			while (num2 > at);
			at += num;
		}

		public bool Equals(LayoutPoolKey? other)
		{
			if (this == other)
			{
				return true;
			}
			if (other == null || _hash != other._hash)
			{
				return false;
			}
			if (_atoms == null || other._atoms == null)
			{
				return StringComparer.Ordinal.Equals(Text, other.Text);
			}
			if (_atoms.Length != other._atoms.Length)
			{
				return false;
			}
			for (int i = 0; i < _atoms.Length; i++)
			{
				if (_atoms[i] != other._atoms[i])
				{
					return false;
				}
			}
			return true;
		}

		public override bool Equals(object? o)
		{
			if (o is LayoutPoolKey other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return _hash;
		}
	}

	private sealed class MetricWorkspace
	{
		private readonly int _width;

		private readonly int _height;

		private readonly int[] _member;

		private readonly int[] _visited;

		private readonly int[] _stack;

		private readonly int[] _rowMin;

		private readonly int[] _rowMax;

		private readonly int[] _colMin;

		private readonly int[] _colMax;

		private readonly int[] _heights;

		private readonly int[] _histogram;

		private readonly bool[] _occupied;

		private bool[]? _obstacles;

		private bool[]? _segmentGaps;

		private int _stamp;

		public int MiddleCount { get; private set; }

		public int LargestMiddle { get; private set; }

		public MetricWorkspace(int width, int height)
		{
			_width = width;
			_height = height;
			int num = checked(width * height);
			_member = new int[num];
			_visited = new int[num];
			_stack = new int[num];
			_occupied = new bool[num];
			_rowMin = new int[height];
			_rowMax = new int[height];
			_colMin = new int[width];
			_colMax = new int[width];
			_heights = new int[width];
			_histogram = new int[width + 1];
		}

		public (int Count, int MaxArea) Components(IReadOnlyList<Placement> items)
		{
			if (_stamp == int.MaxValue)
			{
				Array.Clear(_member, 0, _member.Length);
				Array.Clear(_visited, 0, _visited.Length);
				_stamp = 0;
			}
			int num = ++_stamp;
			for (int i = 0; i < items.Count; i++)
			{
				Placement placement = items[i];
				Cell[] rawCells = placement.Mask.RawCells;
				for (int j = 0; j < rawCells.Length; j++)
				{
					Cell cell = rawCells[j];
					_member[(placement.Y + cell.Y) * _width + placement.X + cell.X] = num;
				}
			}
			int num2 = 0;
			int num3 = 0;
			for (int k = 0; k < items.Count; k++)
			{
				Placement placement2 = items[k];
				Cell[] rawCells = placement2.Mask.RawCells;
				for (int j = 0; j < rawCells.Length; j++)
				{
					Cell cell2 = rawCells[j];
					int num4 = (placement2.Y + cell2.Y) * _width + placement2.X + cell2.X;
					if (_visited[num4] == num)
					{
						continue;
					}
					num2++;
					int top = 0;
					int num5 = 0;
					_stack[top++] = num4;
					_visited[num4] = num;
					while (top > 0)
					{
						int num6 = _stack[--top];
						num5++;
						int num7 = num6 % _width;
						int num8 = num6 / _width;
						if (num7 > 0)
						{
							Push(num6 - 1, num, ref top);
						}
						if (num7 + 1 < _width)
						{
							Push(num6 + 1, num, ref top);
						}
						if (num8 > 0)
						{
							Push(num6 - _width, num, ref top);
						}
						if (num8 + 1 < _height)
						{
							Push(num6 + _width, num, ref top);
						}
					}
					if (num5 > num3)
					{
						num3 = num5;
					}
				}
			}
			return (Count: num2, MaxArea: num3);
		}

		private void Push(int at, int stamp, ref int top)
		{
			if (_member[at] == stamp && _visited[at] != stamp)
			{
				_visited[at] = stamp;
				_stack[top++] = at;
			}
		}

		public void MeasureObstacleSpace(LayoutProblem problem, IReadOnlyList<Placement> movable)
		{
			if (_obstacles == null)
			{
				_obstacles = new bool[_occupied.Length];
				_segmentGaps = new bool[_occupied.Length];
				for (int i = 0; i < _height; i++)
				{
					for (int j = 0; j < _width; j++)
					{
						_obstacles[i * _width + j] = !problem.Usable[j, i];
					}
				}
				foreach (Placement item in problem.Fixed)
				{
					Cell[] rawCells = item.Mask.RawCells;
					for (int k = 0; k < rawCells.Length; k++)
					{
						Cell cell = rawCells[k];
						_obstacles[(item.Y + cell.Y) * _width + item.X + cell.X] = true;
					}
				}
			}
			bool[] gaps = _segmentGaps;
			Array.Clear(_occupied, 0, _occupied.Length);
			Array.Clear(gaps, 0, gaps.Length);
			Array.Clear(_heights, 0, _heights.Length);
			foreach (Placement item2 in movable)
			{
				Cell[] rawCells = item2.Mask.RawCells;
				for (int k = 0; k < rawCells.Length; k++)
				{
					Cell cell2 = rawCells[k];
					_occupied[(item2.Y + cell2.Y) * _width + item2.X + cell2.X] = true;
				}
			}
			for (int l = 0; l < _height; l++)
			{
				Mark(l * _width, _width, 1);
			}
			for (int m = 0; m < _width; m++)
			{
				Mark(m, _height, _width);
			}
			MiddleCount = 0;
			LargestMiddle = 0;
			for (int n = 0; n < _height; n++)
			{
				for (int num = 0; num < _width; num++)
				{
					bool flag = gaps[n * _width + num] && !_occupied[n * _width + num];
					if (flag)
					{
						MiddleCount++;
					}
					_heights[num] = (flag ? (_heights[num] + 1) : 0);
				}
				int num2 = 0;
				for (int num3 = 0; num3 <= _width; num3++)
				{
					int num4 = ((num3 != _width) ? _heights[num3] : 0);
					while (num2 > 0 && _heights[_histogram[num2 - 1]] > num4)
					{
						int num5 = _histogram[--num2];
						int num6 = ((num2 > 0) ? (num3 - _histogram[num2 - 1] - 1) : num3);
						LargestMiddle = Math.Max(LargestMiddle, _heights[num5] * num6);
					}
					_histogram[num2++] = num3;
				}
			}
			void Mark(int start, int count, int stride)
			{
				int num7 = -1;
				int num8 = 0;
				int num9 = start;
				while (num8 < count)
				{
					if (_obstacles[num9])
					{
						num7 = -1;
					}
					else if (_occupied[num9])
					{
						if (num7 >= 0)
						{
							for (int num10 = num7 + stride; num10 < num9; num10 += stride)
							{
								gaps[num10] = true;
							}
						}
						num7 = num9;
					}
					num8++;
					num9 += stride;
				}
			}
		}

		public void MeasureSpace(LayoutProblem problem, Placement[] all)
		{
			Array.Clear(_occupied, 0, _occupied.Length);
			Array.Clear(_heights, 0, _heights.Length);
			for (int i = 0; i < _height; i++)
			{
				_rowMin[i] = _width;
				_rowMax[i] = -1;
			}
			for (int j = 0; j < _width; j++)
			{
				_colMin[j] = _height;
				_colMax[j] = -1;
			}
			foreach (Placement placement in all)
			{
				Cell[] rawCells = placement.Mask.RawCells;
				for (int l = 0; l < rawCells.Length; l++)
				{
					Cell cell = rawCells[l];
					int num = placement.X + cell.X;
					int num2 = placement.Y + cell.Y;
					_occupied[num2 * _width + num] = true;
					if (num < _rowMin[num2])
					{
						_rowMin[num2] = num;
					}
					if (num > _rowMax[num2])
					{
						_rowMax[num2] = num;
					}
					if (num2 < _colMin[num])
					{
						_colMin[num] = num2;
					}
					if (num2 > _colMax[num])
					{
						_colMax[num] = num2;
					}
				}
			}
			MiddleCount = 0;
			LargestMiddle = 0;
			for (int m = 0; m < _height; m++)
			{
				for (int n = 0; n < _width; n++)
				{
					int num3 = m * _width + n;
					bool flag = problem.Usable[n, m] && !_occupied[num3] && ((_rowMin[m] < n && n < _rowMax[m]) || (_colMin[n] < m && m < _colMax[n]));
					if (flag)
					{
						MiddleCount++;
					}
					_heights[n] = (flag ? (_heights[n] + 1) : 0);
				}
				int num4 = 0;
				for (int num5 = 0; num5 <= _width; num5++)
				{
					int num6 = ((num5 != _width) ? _heights[num5] : 0);
					while (num4 > 0 && _heights[_histogram[num4 - 1]] > num6)
					{
						int num7 = _histogram[--num4];
						int num8 = ((num4 > 0) ? (num5 - _histogram[num4 - 1] - 1) : num5);
						LargestMiddle = Math.Max(LargestMiddle, _heights[num7] * num8);
					}
					_histogram[num4++] = num5;
				}
			}
		}
	}

	private sealed class InsertWorkExhausted : Exception
	{
	}

	public sealed record StageTiming(int Pass, string Stage, double Milliseconds, long AllocatedBytes, int Nodes);

	private sealed record PackedTemplate(Template T, BigInteger Bits, Cell First);

	private readonly record struct SearchState(BigInteger Occupied, BigInteger Remaining);

	private sealed class SearchChoice
	{
		public int Gi;

		public int Count;

		public int X;

		public int Y;

		public int Offset;

		public int Anchor;

		public int Continuation;

		public int Sequence;

		public PackedTemplate Pattern;

		public BigInteger Bits;

		public string? TieKey;
	}

	private sealed record Family(string Key, LayoutItem[] Items);

	private sealed record Template(Placement[] Items, int Width, int Height, int Rows, int Landscape);

	private sealed record GroupMetric(string Id, int Count, int Regions, int DetachedArea, int Rows, int Mixed, int Portrait, bool Interlock, int Left, int Top, int Bottom, int ItemArea);

	private sealed record Metrics(GroupMetric[] Groups, int Regions, int Detached, int ExtraRows, int Mixed, int Landscape, int PortraitInterlock, int Overlaps, int Left, int Inversions, int Middle, int LargestMiddle, int Height, double AnchorY, int AnchorArea, double Priority, int CohortRows, double RowDebt, int AnchorIntrusion);

	public sealed record CandidateTrace(string Signature, string[] Generators, bool Valid, string RejectedReason, string Metrics, bool Selected);

	private sealed record ReusedShelf(Placement[] Q, int Placed, string? Failed);

	private sealed class InsertShelfOccupancy
	{
		private readonly bool[,] _available;

		internal InsertShelfOccupancy(LayoutProblem p)
		{
			_available = (bool[,])p.Usable.Clone();
			Mark(p.Fixed);
		}

		internal void Mark(IEnumerable<Placement> placed)
		{
			foreach (Placement item in placed)
			{
				Cell[] rawCells = item.Mask.RawCells;
				for (int i = 0; i < rawCells.Length; i++)
				{
					Cell cell = rawCells[i];
					_available[item.X + cell.X, item.Y + cell.Y] = false;
				}
			}
		}

		internal bool Fits(Template t, int x, int y)
		{
			Placement[] items = t.Items;
			foreach (Placement placement in items)
			{
				Cell[] rawCells = placement.Mask.RawCells;
				for (int j = 0; j < rawCells.Length; j++)
				{
					Cell cell = rawCells[j];
					if (!_available[x + placement.X + cell.X, y + placement.Y + cell.Y])
					{
						return false;
					}
				}
			}
			return true;
		}
	}

	private sealed class StartupLimits
	{
		internal readonly CancellationToken Cancellation;

		private int _guns = 384;

		private int _rect = 256;

		internal long MainNodes;

		internal long ChildNodes;

		internal bool Gun;

		internal bool Rect;

		internal bool Word;

		internal StartupLimits(CancellationToken cancellation)
		{
			Cancellation = cancellation;
		}

		internal int Nodes(bool rect)
		{
			return Math.Min(96, rect ? _rect : _guns);
		}

		internal void Observe(bool rect, long nodes)
		{
			if (rect)
			{
				_rect -= checked((int)nodes);
				Rect = true;
			}
			else
			{
				_guns -= checked((int)nodes);
				Gun = true;
			}
			ChildNodes += nodes;
		}
	}

	private readonly record struct ObstacleQuality(int Square, int Narrow, int Isolated, int Leading, int Internal)
	{
		internal bool Dominates(ObstacleQuality other)
		{
			if (Square >= other.Square && Narrow <= other.Narrow && Isolated <= other.Isolated && Leading <= other.Leading && Internal <= other.Internal)
			{
				if (Square <= other.Square && Narrow >= other.Narrow && Isolated >= other.Isolated && Leading >= other.Leading)
				{
					return Internal < other.Internal;
				}
				return true;
			}
			return false;
		}
	}

	private sealed class ObstaclePolishBoard
	{
		internal readonly LayoutProblem Problem;

		private readonly int _w;

		private readonly int _h;

		private readonly byte[] _cells;

		private readonly byte[] _terrain;

		private readonly byte[] _useful;

		private readonly int[] _dp;

		internal ObstaclePolishBoard(LayoutProblem p)
		{
			Problem = p;
			_w = p.Width;
			_h = p.Height;
			_cells = new byte[_w * _h];
			_useful = new byte[_cells.Length];
			_dp = new int[_w + 1];
			for (int i = 0; i < _h; i++)
			{
				for (int j = 0; j < _w; j++)
				{
					if (!p.Usable[j, i])
					{
						_cells[i * _w + j] = 2;
					}
				}
			}
			foreach (Placement item in p.Fixed)
			{
				Stamp(item, 2);
			}
			_terrain = (byte[])_cells.Clone();
		}

		internal void Prepare(Placement[] layout)
		{
			Array.Copy(_terrain, _cells, _cells.Length);
			foreach (Placement q in layout)
			{
				Stamp(q, 1);
			}
		}

		internal void Stamp(Placement q, byte marker, int dx = 0, int dy = 0)
		{
			int num = (q.Y + dy) * _w + q.X + dx;
			Cell[] rawCells = q.Mask.RawCells;
			for (int i = 0; i < rawCells.Length; i++)
			{
				Cell cell = rawCells[i];
				_cells[num + cell.Y * _w + cell.X] = marker;
			}
		}

		internal bool Fits(Placement q, int dx, int dy)
		{
			int num = q.X + dx;
			int num2 = q.Y + dy;
			if (num < 0 || num2 < 0 || num + q.Mask.Width > _w || num2 + q.Mask.Height > _h)
			{
				return false;
			}
			int num3 = num2 * _w + num;
			Cell[] rawCells = q.Mask.RawCells;
			for (int i = 0; i < rawCells.Length; i++)
			{
				Cell cell = rawCells[i];
				if (_cells[num3 + cell.Y * _w + cell.X] != 0)
				{
					return false;
				}
			}
			return true;
		}

		internal ObstacleQuality Quality(ObstacleQuality? incumbent = null)
		{
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			int num4 = 0;
			int num5 = 0;
			int num6 = incumbent?.Leading ?? int.MaxValue;
			int num7 = incumbent?.Internal ?? int.MaxValue;
			int num8 = incumbent?.Narrow ?? int.MaxValue;
			int num9 = incumbent?.Isolated ?? int.MaxValue;
			ObstacleQuality result = new ObstacleQuality(0, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue);
			Array.Clear(_useful, 0, _useful.Length);
			Array.Clear(_dp, 0, _dp.Length);
			for (int i = 0; i < _h; i++)
			{
				int val = 0;
				int num10 = 0;
				bool flag = false;
				for (int j = 0; j < _w; j++)
				{
					int num11 = i * _w + j;
					int num12 = _dp[j + 1];
					switch (_cells[num11])
					{
					case 0:
					{
						int num13 = 1 + Math.Min(val, Math.Min(_dp[j], num12));
						_dp[j + 1] = num13;
						num = Math.Max(num, num13);
						if (num13 >= 2)
						{
							_useful[num11] = (_useful[num11 - 1] = (_useful[num11 - _w] = (_useful[num11 - _w - 1] = 1)));
						}
						num10++;
						break;
					}
					case 1:
						if (flag)
						{
							num5 += num10;
						}
						else
						{
							num4 += num10;
						}
						if (num5 > num7 || num4 > num6)
						{
							return result;
						}
						flag = true;
						num10 = 0;
						_dp[j + 1] = 0;
						break;
					default:
						num10 = 0;
						flag = false;
						_dp[j + 1] = 0;
						break;
					}
					val = num12;
				}
			}
			for (int k = 0; k < _w; k++)
			{
				int num14 = 0;
				bool flag2 = false;
				for (int l = 0; l < _h; l++)
				{
					int num15 = l * _w + k;
					if (_cells[num15] == 2)
					{
						num14 = 0;
						flag2 = false;
						continue;
					}
					if (_cells[num15] == 1)
					{
						if (flag2)
						{
							num5 += num14;
						}
						if (num5 > num7)
						{
							return result;
						}
						num14 = 0;
						flag2 = true;
						continue;
					}
					num14++;
					if (_useful[num15] == 0)
					{
						if (++num2 > num8)
						{
							return result;
						}
						int neighbor;
						int num16 = Degree(num15, out neighbor);
						if ((num16 == 0 || (num16 == 1 && Degree(neighbor, out var _) == 1)) && ++num3 > num9)
						{
							return result;
						}
					}
				}
			}
			return new ObstacleQuality(num, num2, num3, num4, num5);
		}

		private int Degree(int i, out int neighbor)
		{
			int num = 0;
			int num2 = i % _w;
			neighbor = -1;
			if (num2 > 0 && _cells[i - 1] == 0)
			{
				num++;
				neighbor = i - 1;
			}
			if (num2 + 1 < _w && _cells[i + 1] == 0)
			{
				num++;
				neighbor = i + 1;
			}
			if (i >= _w && _cells[i - _w] == 0)
			{
				num++;
				neighbor = i - _w;
			}
			if (i + _w < _cells.Length && _cells[i + _w] == 0)
			{
				num++;
				neighbor = i + _w;
			}
			return num;
		}
	}

	private sealed class RankFeatureBoard
	{
		public struct Enumerator
		{
			private readonly RankFeatureBoard _board;

			private int _at;

			public KeyValuePair<Cell, Placement> Current => new KeyValuePair<Cell, Placement>(new Cell(_at % _board.Problem.Width, _at / _board.Problem.Width), _board._all[_board._owners[_at] - 1]);

			internal Enumerator(RankFeatureBoard board)
			{
				_board = board;
				_at = -1;
			}

			public bool MoveNext()
			{
				while (++_at < _board._owners.Length)
				{
					if (_board._owners[_at] != 0)
					{
						return true;
					}
				}
				return false;
			}
		}

		internal readonly LayoutProblem Problem;

		private readonly int[] _owners;

		private readonly int[] _member;

		private readonly int[] _memberStamp;

		private readonly int[] _parents;

		private readonly int[] _stack;

		private readonly int[] _heights;

		private readonly int[] _histogram;

		private readonly int[] _startMin;

		private readonly int[] _startMax;

		private readonly bool[] _free;

		private readonly bool[] _seen;

		private readonly Dictionary<string, string> _types;

		private readonly Dictionary<string, int> _typeCodes;

		private readonly int[] _codes;

		private readonly int[] _runCounts;

		private readonly int[] _touched;

		private Placement[] _all = Array.Empty<Placement>();

		private int _stamp;

		internal int RowRunBreaks { get; private set; }

		internal int RowGaps { get; private set; }

		internal double UpperGaps { get; private set; }

		internal double Contour { get; private set; }

		internal int StartRowCount { get; private set; }

		internal int StartRowDrift { get; private set; }

		internal RankFeatureBoard(Native34Solver solver, LayoutProblem p)
		{
			Problem = p;
			int num = checked(p.Width * p.Height);
			_owners = new int[num];
			_member = new int[num];
			_memberStamp = new int[num];
			_parents = new int[p.Items.Count + p.Fixed.Count];
			_stack = new int[num];
			_free = new bool[num];
			_seen = new bool[num];
			_heights = new int[p.Width];
			_histogram = new int[p.Width + 1];
			_startMin = new int[p.Height];
			_startMax = new int[p.Height];
			_types = p.Items.ToDictionary<LayoutItem, string, string>((LayoutItem i) => i.StableId, (LayoutItem i) => Type(i), StringComparer.Ordinal);
			foreach (Placement item in p.Fixed)
			{
				_types.Add(item.StableId, solver.Type(item));
			}
			Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.Ordinal) { { "~empty", 0 } };
			_typeCodes = new Dictionary<string, int>(StringComparer.Ordinal);
			foreach (KeyValuePair<string, string> type in _types)
			{
				if (!dictionary.TryGetValue(type.Value, out var value))
				{
					dictionary.Add(type.Value, value = dictionary.Count);
				}
				_typeCodes.Add(type.Key, value);
			}
			_codes = new int[p.Items.Count + p.Fixed.Count + 1];
			_runCounts = new int[dictionary.Count];
			_touched = new int[p.Width + 1];
		}

		internal string TypeOf(Placement q)
		{
			return _types[q.StableId];
		}

		internal void Prepare(Placement[] all)
		{
			_all = all;
			Array.Clear(_owners, 0, _owners.Length);
			Array.Clear(_seen, 0, _seen.Length);
			for (int i = 0; i < Problem.Height; i++)
			{
				_startMin[i] = Problem.Width;
				_startMax[i] = 0;
			}
			int k;
			for (int j = 0; j < all.Length; j++)
			{
				Placement placement = all[j];
				_codes[j + 1] = _typeCodes[placement.StableId];
				Cell[] rawCells = placement.Mask.RawCells;
				for (k = 0; k < rawCells.Length; k++)
				{
					Cell cell = rawCells[k];
					_owners[(placement.Y + cell.Y) * Problem.Width + placement.X + cell.X] = j + 1;
				}
				_startMin[placement.Y] = Math.Min(_startMin[placement.Y], placement.X);
				_startMax[placement.Y] = Math.Max(_startMax[placement.Y], placement.X + placement.Mask.Width);
			}
			k = (StartRowDrift = 0);
			StartRowCount = k;
			int num2 = 0;
			int num3 = 0;
			for (int l = 0; l < Problem.Height; l++)
			{
				if (_startMax[l] > 0)
				{
					if (StartRowCount++ > 0)
					{
						StartRowDrift += Math.Abs(_startMin[l] - num2) + Math.Abs(_startMax[l] - num3);
					}
					num2 = _startMin[l];
					num3 = _startMax[l];
				}
			}
			for (int m = 0; m < Problem.Height; m++)
			{
				for (int n = 0; n < Problem.Width; n++)
				{
					int num4 = m * Problem.Width + n;
					_free[num4] = Problem.Usable[n, m] && _owners[num4] == 0;
				}
			}
			MeasureRows();
		}

		private void MeasureRows()
		{
			int rowRunBreaks = (RowGaps = 0);
			RowRunBreaks = rowRunBreaks;
			double upperGaps = (Contour = 0.0);
			UpperGaps = upperGaps;
			int num3 = 0;
			int num4 = 0;
			bool flag = false;
			for (int i = 0; i < Problem.Height; i++)
			{
				int num5 = 0;
				int num6 = -1;
				int num7 = -1;
				int num8 = -1;
				int num9 = i * Problem.Width;
				for (int j = 0; j < Problem.Width; j++)
				{
					int num10 = _owners[num9 + j];
					int num11 = _codes[num10];
					if (num11 != num6)
					{
						if (_runCounts[num11]++ == 0)
						{
							_touched[num5++] = num11;
						}
						num6 = num11;
					}
					if (num10 != 0)
					{
						if (num7 < 0)
						{
							num7 = j;
						}
						num8 = j;
					}
				}
				for (int k = 0; k < num5; k++)
				{
					int num12 = _touched[k];
					if (num12 != 0)
					{
						RowRunBreaks += Math.Max(0, _runCounts[num12] - 1);
					}
					_runCounts[num12] = 0;
				}
				if (num7 < 0)
				{
					continue;
				}
				int num13 = 0;
				for (int l = num7; l <= num8; l++)
				{
					if (Problem.Usable[l, i] && _owners[num9 + l] == 0)
					{
						num13++;
					}
				}
				RowGaps += num13;
				UpperGaps += (double)(num13 * (Problem.Height - i)) / (double)Problem.Height;
				if (flag)
				{
					Contour += Math.Abs(num7 - num3) + Math.Abs(num8 - num4);
				}
				num3 = num7;
				num4 = num8;
				flag = true;
			}
		}

		internal (int Type, int Category, int Interleaved, int Cohort) ContactMetrics()
		{
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			int num4 = 0;
			for (int i = 0; i < _owners.Length; i++)
			{
				int num5 = _owners[i];
				if (num5 == 0)
				{
					continue;
				}
				int num6 = i % Problem.Width;
				int num7 = i / Problem.Width;
				for (int j = 0; j < 2; j++)
				{
					if ((j == 0) ? (num6 + 1 >= Problem.Width) : (num7 + 1 >= Problem.Height))
					{
						continue;
					}
					int num8 = _owners[(j == 0) ? (i + 1) : (i + Problem.Width)];
					if (num8 == 0)
					{
						continue;
					}
					Placement placement = _all[num5 - 1];
					Placement placement2 = _all[num8 - 1];
					if (!(placement.StableId == placement2.StableId))
					{
						if (_codes[num5] == _codes[num8])
						{
							num++;
						}
						if (placement.Category == placement2.Category)
						{
							num2++;
						}
						else
						{
							num3++;
						}
						if (_codes[num5] != _codes[num8] && !placement.Category.StartsWith('~') && placement.Category == placement2.Category && placement.Y == placement2.Y && placement.Mask.Signature == placement2.Mask.Signature)
						{
							num4++;
						}
					}
				}
			}
			return (Type: num, Category: num2, Interleaved: num3, Cohort: num4);
		}

		public bool TryGetValue(Cell cell, out Placement value)
		{
			if (cell.X >= 0 && cell.Y >= 0 && cell.X < Problem.Width && cell.Y < Problem.Height)
			{
				int num = _owners[cell.Y * Problem.Width + cell.X];
				if (num != 0)
				{
					value = _all[num - 1];
					return true;
				}
			}
			value = null;
			return false;
		}

		public bool ContainsKey(Cell cell)
		{
			if (cell.X >= 0 && cell.Y >= 0 && cell.X < Problem.Width && cell.Y < Problem.Height)
			{
				return _owners[cell.Y * Problem.Width + cell.X] != 0;
			}
			return false;
		}

		public Enumerator GetEnumerator()
		{
			return new Enumerator(this);
		}

		internal int Components(Placement[] items)
		{
			if (items.Length == 0)
			{
				return 0;
			}
			if (_stamp == int.MaxValue)
			{
				Array.Clear(_memberStamp, 0, _memberStamp.Length);
				_stamp = 0;
			}
			int stamp = ++_stamp;
			for (int i = 0; i < items.Length; i++)
			{
				_parents[i] = i;
				Cell[] rawCells = items[i].Mask.RawCells;
				for (int j = 0; j < rawCells.Length; j++)
				{
					Cell cell = rawCells[j];
					int num = (items[i].Y + cell.Y) * Problem.Width + items[i].X + cell.X;
					_memberStamp[num] = stamp;
					_member[num] = i;
				}
			}
			for (int k = 0; k < items.Length; k++)
			{
				Cell[] rawCells = items[k].Mask.RawCells;
				for (int j = 0; j < rawCells.Length; j++)
				{
					Cell cell2 = rawCells[j];
					int num2 = items[k].X + cell2.X;
					int num3 = items[k].Y + cell2.Y;
					int num4 = num3 * Problem.Width + num2;
					if (num2 > 0)
					{
						Join(k, num4 - 1);
					}
					if (num2 + 1 < Problem.Width)
					{
						Join(k, num4 + 1);
					}
					if (num3 > 0)
					{
						Join(k, num4 - Problem.Width);
					}
					if (num3 + 1 < Problem.Height)
					{
						Join(k, num4 + Problem.Width);
					}
				}
			}
			int num5 = 0;
			for (int l = 0; l < items.Length; l++)
			{
				if (Find(l) == l)
				{
					num5++;
				}
			}
			return num5;
			int Find(int num6)
			{
				while (_parents[num6] != num6)
				{
					_parents[num6] = _parents[_parents[num6]];
					num6 = _parents[num6];
				}
				return num6;
			}
			void Join(int a, int at)
			{
				if (_memberStamp[at] == stamp)
				{
					int num6 = Find(a);
					int num7 = Find(_member[at]);
					if (num6 != num7)
					{
						_parents[num7] = num6;
					}
				}
			}
		}

		internal int ComponentsList(List<Placement> items)
		{
			if (items.Count == 0)
			{
				return 0;
			}
			if (_stamp == int.MaxValue)
			{
				Array.Clear(_memberStamp, 0, _memberStamp.Length);
				_stamp = 0;
			}
			int stamp = ++_stamp;
			for (int i = 0; i < items.Count; i++)
			{
				_parents[i] = i;
				Cell[] rawCells = items[i].Mask.RawCells;
				for (int j = 0; j < rawCells.Length; j++)
				{
					Cell cell = rawCells[j];
					int num = (items[i].Y + cell.Y) * Problem.Width + items[i].X + cell.X;
					_memberStamp[num] = stamp;
					_member[num] = i;
				}
			}
			for (int k = 0; k < items.Count; k++)
			{
				Cell[] rawCells = items[k].Mask.RawCells;
				for (int j = 0; j < rawCells.Length; j++)
				{
					Cell cell2 = rawCells[j];
					int num2 = items[k].X + cell2.X;
					int num3 = items[k].Y + cell2.Y;
					int num4 = num3 * Problem.Width + num2;
					if (num2 > 0)
					{
						Join(k, num4 - 1);
					}
					if (num2 + 1 < Problem.Width)
					{
						Join(k, num4 + 1);
					}
					if (num3 > 0)
					{
						Join(k, num4 - Problem.Width);
					}
					if (num3 + 1 < Problem.Height)
					{
						Join(k, num4 + Problem.Width);
					}
				}
			}
			int num5 = 0;
			for (int l = 0; l < items.Count; l++)
			{
				if (Find(l) == l)
				{
					num5++;
				}
			}
			return num5;
			int Find(int num6)
			{
				while (_parents[num6] != num6)
				{
					_parents[num6] = _parents[_parents[num6]];
					num6 = _parents[num6];
				}
				return num6;
			}
			void Join(int a, int at)
			{
				if (_memberStamp[at] == stamp)
				{
					int num6 = Find(a);
					int num7 = Find(_member[at]);
					if (num6 != num7)
					{
						_parents[num7] = num6;
					}
				}
			}
		}

		internal int EnclosedFree()
		{
			int num = 0;
			for (int i = 0; i < _free.Length; i++)
			{
				if (!_free[i] || _seen[i])
				{
					continue;
				}
				int top = 0;
				int num2 = 0;
				bool flag = false;
				_stack[top++] = i;
				_seen[i] = true;
				while (top > 0)
				{
					int num3 = _stack[--top];
					int num4 = num3 % Problem.Width;
					int num5 = num3 / Problem.Width;
					num2++;
					if (num4 == 0 || num5 == 0 || num4 + 1 == Problem.Width || num5 + 1 == Problem.Height)
					{
						flag = true;
					}
					if (num4 > 0)
					{
						Push(num3 - 1);
					}
					if (num4 + 1 < Problem.Width)
					{
						Push(num3 + 1);
					}
					if (num5 > 0)
					{
						Push(num3 - Problem.Width);
					}
					if (num5 + 1 < Problem.Height)
					{
						Push(num3 + Problem.Width);
					}
				}
				if (!flag)
				{
					num += num2;
				}
				void Push(int at)
				{
					if (_free[at] && !_seen[at])
					{
						_seen[at] = true;
						_stack[top++] = at;
					}
				}
			}
			return num;
		}

		internal int BottomBlank()
		{
			int num = 0;
			for (int num2 = Problem.Height - 1; num2 >= 0; num2--)
			{
				bool flag = true;
				for (int i = 0; i < Problem.Width; i++)
				{
					if (!_free[num2 * Problem.Width + i])
					{
						flag = false;
						break;
					}
				}
				if (!flag)
				{
					break;
				}
				num += Problem.Width;
			}
			return num;
		}

		internal int BottomRectangle()
		{
			for (int i = 0; i < Problem.Width; i++)
			{
				int num = 0;
				int num2 = Problem.Height - 1;
				while (num2 >= 0 && _free[num2 * Problem.Width + i])
				{
					num++;
					num2--;
				}
				_heights[i] = num;
			}
			int num3 = 0;
			int num4 = 0;
			for (int j = 0; j <= Problem.Width; j++)
			{
				int num5 = ((j != Problem.Width) ? _heights[j] : 0);
				while (num3 > 0 && _heights[_histogram[num3 - 1]] > num5)
				{
					int num6 = _histogram[--num3];
					int num7 = ((num3 == 0) ? j : (j - _histogram[num3 - 1] - 1));
					num4 = Math.Max(num4, num7 * _heights[num6]);
				}
				_histogram[num3++] = j;
			}
			return num4;
		}
	}

	private class RankGroup
	{
		internal readonly List<Placement> Items = new List<Placement>();

		internal int Area;

		internal int Left;

		internal int Right;

		internal int Top;

		internal int Bottom;

		internal RankGroup()
		{
			Clear();
		}

		internal void Clear()
		{
			Items.Clear();
			Area = 0;
			Left = (Top = int.MaxValue);
			Right = (Bottom = int.MinValue);
		}

		internal void Add(Placement q)
		{
			Items.Add(q);
			checked
			{
				Area += q.Mask.Area;
				Left = Math.Min(Left, q.X);
			}
			Right = Math.Max(Right, q.X + q.Mask.Width);
			Top = Math.Min(Top, q.Y);
			Bottom = Math.Max(Bottom, q.Y + q.Mask.Height);
		}
	}

	private sealed class RankTypeGroup : RankGroup
	{
		internal sealed class Row
		{
			internal readonly int Y;

			internal int Count;

			internal int Bottom;

			internal Row(int y)
			{
				Y = y;
			}
		}

		private readonly Dictionary<int, Row> _rows = new Dictionary<int, Row>();

		private readonly Dictionary<int, List<(Placement Q, int Order)>> _columns = new Dictionary<int, List<(Placement, int)>>();

		internal readonly List<Row> Rows = new List<Row>();

		internal readonly List<List<(Placement Q, int Order)>> Columns = new List<List<(Placement, int)>>();

		internal int Landscape;

		internal int Portrait;

		internal int Square;

		internal void Reset()
		{
			Clear();
			foreach (Row row in Rows)
			{
				row.Count = 0;
			}
			Rows.Clear();
			foreach (List<(Placement, int)> column in Columns)
			{
				column.Clear();
			}
			Columns.Clear();
			Landscape = (Portrait = (Square = 0));
		}

		internal void Add(Placement q, int order)
		{
			Add(q);
			if (q.Mask.Width > q.Mask.Height)
			{
				Landscape++;
			}
			else if (q.Mask.Width < q.Mask.Height)
			{
				Portrait++;
			}
			else
			{
				Square++;
			}
			if (!_rows.TryGetValue(q.Y, out Row value))
			{
				_rows.Add(q.Y, value = new Row(q.Y));
			}
			if (value.Count++ == 0)
			{
				value.Bottom = q.Y + q.Mask.Height;
				Rows.Add(value);
			}
			else
			{
				value.Bottom = Math.Max(value.Bottom, q.Y + q.Mask.Height);
			}
			if (q.Mask.Area >= 4 || !(q.Category != "MODULE"))
			{
				if (!_columns.TryGetValue(q.X, out List<(Placement, int)> value2))
				{
					_columns.Add(q.X, value2 = new List<(Placement, int)>());
				}
				if (value2.Count == 0)
				{
					Columns.Add(value2);
				}
				value2.Add((q, order));
			}
		}
	}

	private sealed class RankGroupingWorkspace
	{
		private readonly Native34Solver _solver;

		private readonly Dictionary<string, (RankTypeGroup Group, bool Anchor)> _items = new Dictionary<string, (RankTypeGroup, bool)>(StringComparer.Ordinal);

		private readonly Dictionary<string, RankGroup> _categories = new Dictionary<string, RankGroup>(StringComparer.Ordinal);

		private RankGroup? _nullCategory;

		private readonly Dictionary<(int Y, int Width), List<Placement>> _seams = new Dictionary<(int, int), List<Placement>>();

		private readonly List<List<Placement>> _activeSeams = new List<List<Placement>>();

		private readonly List<Placement> _eligible = new List<Placement>();

		private static readonly IComparer<RankTypeGroup.Row> RowOrder = Comparer<RankTypeGroup.Row>.Create((RankTypeGroup.Row a, RankTypeGroup.Row b) => a.Y.CompareTo(b.Y));

		private static readonly IComparer<(Placement Q, int Order)> ColumnOrder = Comparer<(Placement, int)>.Create(delegate((Placement Q, int Order) a, (Placement Q, int Order) b)
		{
			int num = a.Q.Y.CompareTo(b.Q.Y);
			if (num != 0)
			{
				return num;
			}
			num = StringComparer.Ordinal.Compare(a.Q.StableId, b.Q.StableId);
			return (num == 0) ? a.Order.CompareTo(b.Order) : num;
		});

		internal Placement[] All = Array.Empty<Placement>();

		internal readonly List<RankTypeGroup> Types = new List<RankTypeGroup>();

		internal readonly List<RankGroup> Categories = new List<RankGroup>();

		internal int ExtraRows;

		internal int Wraps;

		internal int ColumnBreaks;

		internal int Seams;

		internal int Uniform;

		internal int Landscape;

		internal int TotalArea;

		internal int AnchorArea;

		internal double Compactness;

		internal double TotalPriority;

		internal double AnchorPriority;

		internal RankGroupingWorkspace(Native34Solver solver)
		{
			_solver = solver;
			Dictionary<string, RankTypeGroup> dictionary = new Dictionary<string, RankTypeGroup>(StringComparer.Ordinal);
			foreach (LayoutItem item in solver._p.Items)
			{
				string key = Type(item);
				if (!dictionary.TryGetValue(key, out var value))
				{
					dictionary.Add(key, value = new RankTypeGroup());
				}
				_items.Add(item.StableId, (value, item.VisualPriority < 100));
			}
			foreach (Placement item2 in solver._p.Fixed)
			{
				string key2 = solver.Type(item2);
				if (!dictionary.TryGetValue(key2, out var value2))
				{
					dictionary.Add(key2, value2 = new RankTypeGroup());
				}
				_items.Add(item2.StableId, (value2, false));
			}
		}

		private void Add(Placement q, bool moving, int at)
		{
			All[at] = q;
			(RankTypeGroup, bool) tuple = _items[q.StableId];
			if (tuple.Item1.Items.Count == 0)
			{
				Types.Add(tuple.Item1);
			}
			tuple.Item1.Add(q, at);
			RankGroup value;
			if (q.Category == null)
			{
				value = _nullCategory ?? (_nullCategory = new RankGroup());
			}
			else if (!_categories.TryGetValue(q.Category, out value))
			{
				_categories.Add(q.Category, value = new RankGroup());
			}
			if (value.Items.Count == 0)
			{
				Categories.Add(value);
			}
			value.Add(q);
			checked
			{
				TotalArea += q.Mask.Area;
			}
			TotalPriority += (double)q.Mask.Area * (double)(q.Y * _solver._p.Width + q.X);
			if (q.Mask.Width > q.Mask.Height)
			{
				Landscape++;
			}
			if (moving && tuple.Item2)
			{
				checked
				{
					AnchorArea += q.Mask.Area;
				}
				AnchorPriority += (double)q.Mask.Area * (double)(q.Y * _solver._p.Width + q.X);
			}
			if (q.Mask.Area >= 4 || !(q.Category != "MODULE"))
			{
				_eligible.Add(q);
				(int, int) key = (q.Y, q.Mask.Width);
				if (!_seams.TryGetValue(key, out List<Placement> value2))
				{
					_seams.Add(key, value2 = new List<Placement>());
				}
				if (value2.Count == 0)
				{
					_activeSeams.Add(value2);
				}
				value2.Add(q);
			}
		}

		internal void Prepare(IReadOnlyList<Placement> movable)
		{
			foreach (RankTypeGroup type in Types)
			{
				type.Reset();
			}
			Types.Clear();
			foreach (RankGroup category in Categories)
			{
				category.Clear();
			}
			Categories.Clear();
			foreach (List<Placement> activeSeam in _activeSeams)
			{
				activeSeam.Clear();
			}
			_activeSeams.Clear();
			_eligible.Clear();
			ExtraRows = (Wraps = (ColumnBreaks = (Seams = (Uniform = (Landscape = (TotalArea = (AnchorArea = 0)))))));
			Compactness = (TotalPriority = (AnchorPriority = 0.0));
			int count = _solver._p.Fixed.Count;
			int num = count + movable.Count;
			if (All.Length != num)
			{
				All = new Placement[num];
			}
			for (int i = 0; i < count; i++)
			{
				Add(_solver._p.Fixed[i], moving: false, i);
			}
			for (int j = 0; j < movable.Count; j++)
			{
				Add(movable[j], moving: true, count + j);
			}
			foreach (RankTypeGroup type2 in Types)
			{
				type2.Rows.Sort(RowOrder);
				if (type2.Items.Count > 1)
				{
					ExtraRows += type2.Rows.Count - 1;
				}
				for (int k = 1; k < type2.Rows.Count; k++)
				{
					if (type2.Rows[k].Y != type2.Rows[k - 1].Bottom)
					{
						Wraps++;
					}
				}
				foreach (List<(Placement, int)> column in type2.Columns)
				{
					column.Sort(ColumnOrder);
					for (int l = 1; l < column.Count; l++)
					{
						Placement item = column[l - 1].Item1;
						Placement item2 = column[l].Item1;
						ColumnBreaks += ((item.Mask.Width != item2.Mask.Width) ? 1 : 0) + ((item2.Y != item.Y + item.Mask.Height) ? 1 : 0);
					}
				}
				checked
				{
					Uniform += Math.Max(type2.Landscape, Math.Max(type2.Portrait, type2.Square));
				}
			}
			foreach (Placement item3 in _eligible)
			{
				if (!_seams.TryGetValue((item3.Y + item3.Mask.Height, item3.Mask.Width), out List<Placement> value))
				{
					continue;
				}
				int num2 = int.MaxValue;
				foreach (Placement item4 in value)
				{
					if (Math.Max(item3.X, item4.X) < Math.Min(item3.X + item3.Mask.Width, item4.X + item4.Mask.Width))
					{
						num2 = Math.Min(num2, Math.Abs(item3.X - item4.X));
					}
				}
				if (num2 != int.MaxValue)
				{
					Seams += num2;
				}
			}
			double num3 = 0.0;
			long num4 = 0L;
			foreach (RankGroup category2 in Categories)
			{
				num3 += (double)category2.Area / (double)Math.Max(1, (category2.Right - category2.Left) * (category2.Bottom - category2.Top));
				num4++;
			}
			Compactness = ((num4 == 0L) ? 0.0 : (num3 / (double)num4));
		}
	}

	private sealed record RefillProposal(LayoutPoolKey Key, Placement[] Q, string[] Generators, Metrics M, double Value, string? Signature);

	private sealed record RefillPrefix(RefillProposal[] Proposals, int References);

	private sealed class RegularRowProbe
	{
		private readonly int _width;

		private readonly int _height;

		private readonly int _levels;

		private readonly int[] _log;

		private readonly ulong[] _table;

		private readonly ulong _rowMask;

		private RegularRowProbe(int width, int height, int levels)
		{
			_width = width;
			_height = height;
			_levels = levels;
			_table = new ulong[(width + 1) * levels * height];
			_log = new int[height + 1];
			for (int i = 2; i <= height; i++)
			{
				_log[i] = _log[i >> 1] + 1;
			}
			_rowMask = (ulong)((width == 64) ? (-1) : ((1L << width) - 1));
		}

		internal static RegularRowProbe? Create(int width, int height)
		{
			int num = 0;
			for (int num2 = height; num2 > 0; num2 >>= 1)
			{
				num++;
			}
			if (width > 64 || (long)(width + 1) * (long)num * height > 65536)
			{
				return null;
			}
			return new RegularRowProbe(width, height, num);
		}

		internal void Prepare(ulong[] occupied, int itemWidth, int maxPer)
		{
			for (int i = 0; i < _height; i++)
			{
				int num = i * _width;
				int num2 = num >> 6;
				int num3 = num & 0x3F;
				ulong num4 = occupied[num2] >> num3;
				if (num3 != 0 && num3 + _width > 64)
				{
					num4 |= occupied[num2 + 1] << 64 - num3;
				}
				ulong num5 = ~num4 & _rowMask;
				ulong num6 = ulong.MaxValue;
				int num7 = itemWidth;
				for (int j = 1; j <= itemWidth * maxPer; j++)
				{
					num6 &= num5 >> j - 1;
					if (j == num7)
					{
						_table[j * _levels * _height + i] = num6;
						num7 += itemWidth;
					}
				}
			}
			for (int k = 1; k <= maxPer; k++)
			{
				for (int l = 1; l < _levels; l++)
				{
					int num8 = 1 << l;
					int num9 = num8 >> 1;
					int num10 = (k * itemWidth * _levels + l) * _height;
					int num11 = num10 - _height;
					for (int m = 0; m + num8 <= _height; m++)
					{
						_table[num10 + m] = _table[num11 + m] & _table[num11 + m + num9];
					}
				}
			}
		}

		private ulong Range(int width, int y, int length)
		{
			if (length == 0)
			{
				return ulong.MaxValue;
			}
			int num = _log[length];
			int num2 = (width * _levels + num) * _height;
			return _table[num2 + y] & _table[num2 + y + length - (1 << num)];
		}

		internal bool Find(Template template, int itemWidth, int itemHeight, int itemCount, out int x, out int y, out int probes)
		{
			int num = template.Width / itemWidth;
			int num2 = itemCount / num * itemHeight;
			int num3 = itemCount % num * itemWidth;
			int num4 = _width - template.Width + 1;
			int num5 = _height - template.Height + 1;
			ulong num6 = (ulong)((num4 == 64) ? (-1) : ((1L << num4) - 1));
			for (int i = 0; i < num5; i++)
			{
				ulong num7 = Range(template.Width, i, num2) & (ulong)((num3 == 0) ? (-1L) : ((long)Range(num3, i + num2, itemHeight))) & num6;
				if (num7 != 0L)
				{
					uint num8 = (uint)num7;
					x = ((num8 != 0) ? BitsCompat.TrailingZeroCount(num8) : (32 + BitsCompat.TrailingZeroCount((uint)(num7 >> 32))));
					y = i;
					probes = i * num4 + x + 1;
					return true;
				}
			}
			x = (y = 0);
			probes = num5 * num4;
			return false;
		}
	}

	private readonly struct TemplateLookupKey : IEquatable<TemplateLookupKey>
	{
		internal readonly int[] Codes;

		internal readonly int Count;

		internal readonly int Hash;

		internal readonly string Style;

		internal TemplateLookupKey(int[] codes, int count, string style, int hash)
		{
			Codes = codes;
			Count = count;
			Style = style;
			Hash = hash;
		}

		public bool Equals(TemplateLookupKey other)
		{
			if (Count != other.Count || !StringComparer.Ordinal.Equals(Style, other.Style))
			{
				return false;
			}
			for (int i = 0; i < Count; i++)
			{
				if (Codes[i] != other.Codes[i])
				{
					return false;
				}
			}
			return true;
		}

		public override bool Equals(object? other)
		{
			if (other is TemplateLookupKey other2)
			{
				return Equals(other2);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return Hash;
		}
	}

	private sealed class TemplateLookupWorkspace
	{
		private readonly Dictionary<LayoutItem, int> _items = new Dictionary<LayoutItem, int>(ManagedReferenceComparer<LayoutItem>.Instance);

		private readonly int[] _scratch;

		internal readonly Dictionary<TemplateLookupKey, List<Template>> Cache = new Dictionary<TemplateLookupKey, List<Template>>();

		internal TemplateLookupWorkspace(IReadOnlyList<LayoutItem> items)
		{
			_scratch = new int[items.Count];
			for (int i = 0; i < items.Count; i++)
			{
				_items.Add(items[i], i);
			}
		}

		internal bool TryKey(LayoutItem[] members, string style, out TemplateLookupKey key)
		{
			key = default(TemplateLookupKey);
			if (style == null || members.Length > _scratch.Length)
			{
				return false;
			}
			int num = StringComparer.Ordinal.GetHashCode(style);
			for (int i = 0; i < members.Length; i++)
			{
				if (!_items.TryGetValue(members[i], out var value))
				{
					return false;
				}
				_scratch[i] = value;
				num = (num * 16777619) ^ value;
			}
			key = new TemplateLookupKey(_scratch, members.Length, style, num);
			return true;
		}

		internal void Remember(TemplateLookupKey borrowed, List<Template> templates)
		{
			int[] array = new int[borrowed.Count];
			Array.Copy(borrowed.Codes, array, array.Length);
			Cache.Add(new TemplateLookupKey(array, array.Length, borrowed.Style, borrowed.Hash), templates);
		}
	}

	private sealed class WordRefillMemo : IDisposable
	{
		private const int Limit = 60000;

		private const int SlabBits = 5;

		private const int SlabSize = 32;

		private readonly int _words;

		private readonly bool _small;

		private readonly bool _rent;

		private int _bucketSize;

		private int _capacity;

		private readonly List<ulong[]> _boards = new List<ulong[]>();

		private int[] _buckets = Array.Empty<int>();

		private int[] _hashes = Array.Empty<int>();

		private ulong[] _smallCounts = Array.Empty<ulong>();

		private BigInteger[] _bigCounts = Array.Empty<BigInteger>();

		internal int Count { get; private set; }

		internal WordRefillMemo(int words, bool small, bool rent = false)
		{
			_words = words;
			_small = small;
			_rent = rent;
		}

		private static int Bucket(int hash, int mask)
		{
			int num = hash * -1640531527;
			return (num ^ (num >>> 16)) & mask;
		}

		private bool Matches(int index, ulong[] board, ulong smallCount, BigInteger bigCount, int hash)
		{
			if (_hashes[index] != hash || (_small ? (_smallCounts[index] != smallCount) : (_bigCounts[index] != bigCount)))
			{
				return false;
			}
			ulong[] array = _boards[index >> 5];
			int num = (index & 0x1F) * _words;
			for (int i = 0; i < _words; i++)
			{
				if (array[num + i] != board[i])
				{
					return false;
				}
			}
			return true;
		}

		internal bool Contains(ulong[] board, ulong smallCount, BigInteger bigCount, int hash)
		{
			if (Count == 0)
			{
				return false;
			}
			int num = _bucketSize - 1;
			int num2 = Bucket(hash, num);
			while (_buckets[num2] != 0)
			{
				if (Matches(_buckets[num2] - 1, board, smallCount, bigCount, hash))
				{
					return true;
				}
				num2 = (num2 + 1) & num;
			}
			return false;
		}

		private void Grow()
		{
			int num = ((_bucketSize == 0) ? 128 : (_bucketSize * 2));
			int[] array = (_rent ? ArrayPool<int>.Shared.Rent(num) : new int[num]);
			if (_rent)
			{
				Array.Clear(array, 0, num);
			}
			int num2 = num - 1;
			for (int i = 0; i < Count; i++)
			{
				int num3 = Bucket(_hashes[i], num2);
				while (array[num3] != 0)
				{
					num3 = (num3 + 1) & num2;
				}
				array[num3] = i + 1;
			}
			Release(ref _buckets);
			_buckets = array;
			_bucketSize = num;
			int num4 = num / 2;
			if (_capacity < num4)
			{
				GrowEntries(ref _hashes, num4);
				if (_small)
				{
					GrowEntries(ref _smallCounts, num4);
				}
				else
				{
					GrowEntries(ref _bigCounts, num4, references: true);
				}
				_capacity = num4;
			}
		}

		private void GrowEntries<T>(ref T[] previous, int capacity, bool references = false)
		{
			if (!_rent)
			{
				Array.Resize(ref previous, capacity);
				return;
			}
			T[] array = ArrayPool<T>.Shared.Rent(capacity);
			Array.Copy(previous, 0, array, 0, Count);
			Release(ref previous, references);
			previous = array;
		}

		private void Release<T>(ref T[] array, bool clear = false)
		{
			if (_rent && array.Length != 0)
			{
				ArrayPool<T>.Shared.Return(array, clear);
				array = Array.Empty<T>();
			}
		}

		public void Dispose()
		{
			if (!_rent)
			{
				return;
			}
			Release(ref _buckets);
			Release(ref _hashes);
			Release(ref _smallCounts);
			Release(ref _bigCounts, clear: true);
			foreach (ulong[] board in _boards)
			{
				ArrayPool<ulong>.Shared.Return(board);
			}
			_boards.Clear();
			Count = (_capacity = (_bucketSize = 0));
		}

		internal void Add(ulong[] board, ulong smallCount, BigInteger bigCount, int hash)
		{
			if (Count >= 60000)
			{
				return;
			}
			if (_bucketSize == 0)
			{
				Grow();
			}
			int num = _bucketSize - 1;
			int num2 = Bucket(hash, num);
			while (_buckets[num2] != 0)
			{
				if (Matches(_buckets[num2] - 1, board, smallCount, bigCount, hash))
				{
					return;
				}
				num2 = (num2 + 1) & num;
			}
			if (Count == _capacity)
			{
				Grow();
				num = _bucketSize - 1;
				num2 = Bucket(hash, num);
				while (_buckets[num2] != 0)
				{
					num2 = (num2 + 1) & num;
				}
			}
			int count = Count;
			int num3 = count >> 5;
			int destinationIndex = (count & 0x1F) * _words;
			if (num3 == _boards.Count)
			{
				int num4 = checked(32 * _words);
				_boards.Add(_rent ? ArrayPool<ulong>.Shared.Rent(num4) : new ulong[num4]);
			}
			Array.Copy(board, 0, _boards[num3], destinationIndex, _words);
			_hashes[count] = hash;
			if (_small)
			{
				_smallCounts[count] = smallCount;
			}
			else
			{
				_bigCounts[count] = bigCount;
			}
			_buckets[num2] = count + 1;
			Count++;
		}
	}

	private readonly struct WordRefillState : IEquatable<WordRefillState>
	{
		private readonly ulong[] _words;

		private readonly BigInteger _remaining;

		private readonly int _hash;

		internal WordRefillState(ulong[] words, BigInteger remaining, int hash)
		{
			_words = words;
			_remaining = remaining;
			_hash = hash;
		}

		public bool Equals(WordRefillState other)
		{
			if (_remaining != other._remaining || _words.Length != other._words.Length)
			{
				return false;
			}
			for (int i = 0; i < _words.Length; i++)
			{
				if (_words[i] != other._words[i])
				{
					return false;
				}
			}
			return true;
		}

		public override bool Equals(object? other)
		{
			if (other is WordRefillState other2)
			{
				return Equals(other2);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return _hash;
		}
	}

	private readonly struct WordSmallState : IEquatable<WordSmallState>
	{
		private readonly ulong[] _words;

		private readonly ulong _remaining;

		private readonly int _hash;

		internal WordSmallState(ulong[] words, ulong remaining, int hash)
		{
			_words = words;
			_remaining = remaining;
			_hash = hash;
		}

		public bool Equals(WordSmallState other)
		{
			if (_remaining != other._remaining || _words.Length != other._words.Length)
			{
				return false;
			}
			for (int i = 0; i < _words.Length; i++)
			{
				if (_words[i] != other._words[i])
				{
					return false;
				}
			}
			return true;
		}

		public override bool Equals(object? other)
		{
			if (other is WordSmallState other2)
			{
				return Equals(other2);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return _hash;
		}
	}

	private sealed class RefillWordMask
	{
		internal readonly ulong[] Words;

		internal ulong[]?[]? Shifted;

		internal RefillWordMask(ulong[] words)
		{
			Words = words;
		}
	}

	private sealed class WordRefillFrame
	{
		internal int Phase;

		internal int Area;

		internal int Holes;

		internal int Last;

		internal int Hash;

		internal int First;

		internal int Next;

		internal int HoleCell;

		internal BigInteger Remaining;

		internal ulong SmallRemaining;

		internal long PriorSolutions;

		internal bool HoleVisited;

		internal SearchChoice? Undo;

		internal readonly List<SearchChoice> Choices = new List<SearchChoice>();

		internal readonly List<SearchChoice> ChoicePool = new List<SearchChoice>();
	}

	private CandidateValidationWorkspace? _candidateValidation;

	private static readonly IComparer<Placement> CandidateIdOrder = Comparer<Placement>.Create((Placement a, Placement b) => StringComparer.Ordinal.Compare(a.StableId, b.StableId));

	private const int CompactChildNodes = 250000;

	private CompactClick? _compactClick;

	private bool _incrementalBestEnabled = true;

	private List<LayoutPoolKey>? _bestValuePending;

	private int _bestValueCursor;

	private Ranked? _bestValueCached;

	private bool _bestValuePruned;

	private bool? _uniformMixEligible;

	private const int RowExpansionLimit = 127000;

	private bool _runtimeTarget;

	private bool _gameTelemetryOff;

	private HashSet<string>? _monoGunIds;

	private DefaultScoreBoard? _defaultScoreBoard;

	private SpaceGateBoard? _spaceGateBoard;

	private DefaultVisualWorkspace? _defaultVisualWorkspace;

	private const int WholeColumnTrialLimit = 4;

	private bool _deferMaterializationEnabled = true;

	private Dictionary<DeferredShelfKey, ReusedShelf>? _deferredShelfCache;

	private FastMetricWorkspace? _fastMetricWorkspace;

	private SearchSession? _activeSession;

	private bool _borrowOwnedSnapshot;

	private bool _reuseOwnedChildSnapshots = true;

	private readonly HashSet<string> _interlockAnchors = new HashSet<string>(StringComparer.Ordinal);

	private readonly Dictionary<LayoutPoolKey, Ranked> _rankCache = new Dictionary<LayoutPoolKey, Ranked>();

	private bool _budgetedInsertWords;

	private StringBuilder? _keyText;

	private bool _defaultVisualActive;

	private bool _obstacleVisualActive;

	private InsertWork.Page? _insertionWork;

	private bool _wordRefill;

	private LayoutProblem _p;

	private FrozenPreferenceModel _model;

	private Dictionary<string, LayoutItem> _docs;

	private List<Family> _families;

	private Dictionary<string, int> _currentOrientations = new Dictionary<string, int>(StringComparer.Ordinal);

	private Dictionary<string, List<Template>> _templates = new Dictionary<string, List<Template>>(StringComparer.Ordinal);

	private readonly List<string> _runs = new List<string>();

	private readonly Dictionary<LayoutPoolKey, Metrics> _metricCache = new Dictionary<LayoutPoolKey, Metrics>();

	private readonly Dictionary<string, bool> _interlockCache = new Dictionary<string, bool>(StringComparer.Ordinal);

	private readonly Dictionary<(string Id, string Style), Orientation[]> _optionCache = new Dictionary<(string, string), Orientation[]>();

	private readonly Dictionary<Template, PackedTemplate> _packed = new Dictionary<Template, PackedTemplate>(ManagedReferenceComparer<Template>.Instance);

	private readonly Dictionary<string, Dictionary<string, Orientation>> _legalOrientations = new Dictionary<string, Dictionary<string, Orientation>>(StringComparer.Ordinal);

	private readonly List<StageTiming> _performance = new List<StageTiming>();

	private int _pass;

	private int _lastNodes;

	private readonly Dictionary<LayoutPoolKey, (Placement[] Q, SortedSet<string> Generators)> _pool = new Dictionary<LayoutPoolKey, (Placement[], SortedSet<string>)>();

	private readonly Dictionary<LayoutItem, bool> _anchors = new Dictionary<LayoutItem, bool>();

	private readonly Dictionary<LayoutItem, string> _shapeKeys = new Dictionary<LayoutItem, string>();

	private readonly Dictionary<LayoutItem, int> _minimumWidths = new Dictionary<LayoutItem, int>();

	private MetricWorkspace _metrics;

	private int _totalArea;

	private int _usableCount;

	private int _fixedArea;

	private Dictionary<string, ReusedShelf>? _v7ShelfCache;

	private StartupLimits? _startupLimits;

	private ObstaclePolishBoard? _obstaclePolishBoard;

	private LayoutProblem? _obstacleRegionProblem;

	private int[]? _obstacleRegionMap;

	private bool _resultOnlyRefillsEnabled = true;

	private bool _resultOnlyChild;

	private bool _childSummaryOnly;

	private RankFeatureBoard? _rankBoard;

	private RankGroupingWorkspace? _rankGroups;

	private RegularRowProbe? _regularRowProbe;

	private TemplateLookupWorkspace? _templateLookup;

	private bool _reuseWordComparer = true;

	private Dictionary<PackedTemplate, RefillWordMask>? _wordMaskCache;

	private int _wordShiftWords;

	private int _wordVisited;

	private bool UseMonoFastPaths
	{
		get
		{
			if (_runtimeTarget && _defaultVisualActive)
			{
				return _p.Fixed.Count == 0;
			}
			return false;
		}
	}

	private bool UseBoundedCopyFastPaths
	{
		get
		{
			if (_runtimeTarget)
			{
				if (!_defaultVisualActive)
				{
					return _wordRefill;
				}
				return true;
			}
			return false;
		}
	}

	internal bool UseCompactDefaultLayout { get; init; } = true;

	private bool UsePackedLayoutKeys
	{
		get
		{
			if (!_wordRefill)
			{
				return _defaultVisualActive;
			}
			return true;
		}
	}

	public bool DefaultOrientationVisuals { get; init; }

	public int NodeLimit { get; init; } = 250000;

	public int MaxPasses { get; init; } = 8;

	public string Diagnostic { get; private set; } = "";

	public IReadOnlyList<StageTiming> Performance => _performance;

	public IReadOnlyList<CandidateTrace> CandidateRecords { get; private set; } = Array.Empty<CandidateTrace>();

	private static Placement[] OrderedCandidate(IEnumerable<Placement> q)
	{
		Placement[] array = q.ToArray();
		bool flag = true;
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] == null)
			{
				return array.OrderBy<Placement, string>((Placement a) => a.StableId, StringComparer.Ordinal).ToArray();
			}
			if (i > 0 && StringComparer.Ordinal.Compare(array[i - 1].StableId, array[i].StableId) > 0)
			{
				flag = false;
			}
		}
		if (!flag)
		{
			Array.Sort(array, CandidateIdOrder);
		}
		return array;
	}

	private (int Height, int Minimum) CompactDimensions(Placement[] q)
	{
		int num = 0;
		int num2 = 0;
		foreach (Placement placement in q)
		{
			Cell[] rawCells = placement.Mask.RawCells;
			for (int j = 0; j < rawCells.Length; j++)
			{
				Cell cell = rawCells[j];
				int num3 = placement.X + cell.X;
				int num4 = placement.Y + cell.Y;
				if ((uint)num3 >= (uint)_p.Width || (uint)num4 >= (uint)_p.Height)
				{
					throw new InvalidOperationException("Compact candidate outside the board.");
				}
				num = Math.Max(num, num4 + 1);
				num2++;
			}
		}
		int k = 0;
		int num5 = 0;
		for (; k < _p.Height; k++)
		{
			if (num5 >= num2)
			{
				break;
			}
			for (int l = 0; l < _p.Width; l++)
			{
				if (_p.Usable[l, k])
				{
					num5++;
				}
			}
		}
		return (Height: num, Minimum: k);
	}

	private static bool CompactHardPass(SpaceGateCounts a, SpaceGateCounts b)
	{
		if (b.Unlock > a.Unlock || b.Floating > a.Floating)
		{
			return false;
		}
		for (int i = 0; i < a.Components.Length; i++)
		{
			if (b.Components[i] > a.Components[i] || b.Largest[i] < a.Largest[i])
			{
				return false;
			}
		}
		return true;
	}

	private Placement[] SelectFinalCompact(List<Ranked> ranks, Ranked first, Placement[] finished, Placement[]? previous, Placement[] firstReference, CancellationToken token, out bool heldReference)
	{
		SpaceGateBoard board = _spaceGateBoard;
		int w = 0;
		for (int i = 0; i < _p.Height; i++)
		{
			int num = 0;
			for (int j = 0; j < _p.Width; j++)
			{
				if (_p.Usable[j, i])
				{
					num++;
				}
			}
			w = Math.Max(w, num);
		}
		bool exactPoolText = UseMonoFastPaths && UnsignedRankText(_p);
		SpaceGateCounts anchor = MeasureSpaceGate(board, first.Q);
		Dictionary<LayoutPoolKey, CompactPick?> cache = new Dictionary<LayoutPoolKey, CompactPick>();
		Dictionary<string, Placement[]?> columns = new Dictionary<string, Placement[]>(StringComparer.Ordinal);
		CompactPick best = null;
		CompactPick eligibleBest = null;
		int ordinal = 0;
		int rank = ExistingRankText(finished, ranks, exactPoolText);
		CompactPick compactPick = PickUnrestricted(finished, rank);
		CompactPick basis = ((previous != null && ValidateLayout(_p, previous)) ? PickUnrestricted(previous, 0) : compactPick);
		int lowestH = basis.H;
		SpaceGateCounts firstCounts = ((finished == firstReference) ? compactPick.Counts : MeasureSpaceGate(board, firstReference));
		LayoutPoolKey firstKey = MakeLayoutKey(firstReference);
		LayoutPoolKey priorKey = ((previous != null) ? MakeLayoutKey(previous) : null);
		Add(finished, rank);
		bool flag = UseBoundedCopyFastPaths && UnsignedRankText(_p);
		for (int k = 0; k < ranks.Count; k++)
		{
			Add(ranks[k].Q, k + 1, ranks[k].Value, 0, flag ? ranks[k].Key : null);
		}
		if (best == null)
		{
			throw new InvalidOperationException("No admissible raw compact candidate.");
		}
		Placement[] q = best.Q;
		Postprocess(finished, fromVirtual: false);
		if (!SameLayout(finished, q))
		{
			Postprocess(q, fromVirtual: false);
		}
		int num2 = lowestH - 1;
		int unlock = ((previous == null) ? anchor.Unlock : Math.Min(anchor.Unlock, basis.Counts.Unlock));
		int num3 = Math.Max(0, Math.Min(4, lowestH - compactPick.Min));
		for (int l = 0; l < num3; l++)
		{
			Placement[] array = SolveVirtualHeight(compactPick.Min + l, unlock, token);
			if (array != null)
			{
				MeasureSpaceGate(board, array);
				Measure(array);
				Add(array, int.MaxValue);
				Postprocess(array, fromVirtual: true);
			}
		}
		List<RowLayout> list = new List<RowLayout>();
		for (int m = compactPick.Min; m <= num2; m++)
		{
			token.ThrowIfCancellationRequested();
			list.Add(GetRowLayout(board, m, unlock, token));
		}
		foreach (RowLayout item3 in list)
		{
			Placement[] array2 = item3?.Q;
			if (array2 != null)
			{
				MeasureSpaceGate(board, array2, detailed: false);
				Add(array2, int.MaxValue);
				Postprocess(array2, fromVirtual: true);
			}
		}
		CompactPick compactPick2 = eligibleBest ?? basis;
		if (compactPick2.GeometryKey == null)
		{
			compactPick2 = compactPick2 with
			{
				GeometryKey = MakeLayoutKey(compactPick2.Q)
			};
		}
		heldReference = eligibleBest == null && previous != null && !PassesReferences(compactPick2).First;
		return compactPick2.Q;
		CompactPick? Add(Placement[] array3, int rank2, double? knownValue = null, int localRefs = 0, LayoutPoolKey? knownKey = null)
		{
			token.ThrowIfCancellationRequested();
			int ordinal2 = ++ordinal;
			int val = LayoutHeight(array3);
			LayoutPoolKey layoutPoolKey = knownKey ?? MakeLayoutKey(array3);
			if (cache.TryGetValue(layoutPoolKey, out CompactPick value))
			{
				if (value == null)
				{
					return null;
				}
				CompactPick compactPick3 = value with
				{
					Rank = rank2,
					Ordinal = ordinal2,
					LocalRefs = localRefs
				};
				if (previous == null || CompactHardPass(basis.Counts, compactPick3.Counts))
				{
					lowestH = Math.Min(lowestH, compactPick3.H);
				}
				Consider(compactPick3);
				return compactPick3;
			}
			if (!CompactLayoutValid(array3))
			{
				throw new InvalidOperationException("Invalid compact candidate.");
			}
			SpaceGateCounts b = MeasureSpaceGate(board, array3, detailed: false);
			if (!CompactHardPass(anchor, b))
			{
				cache[layoutPoolKey] = null;
				return null;
			}
			if (previous == null || CompactHardPass(basis.Counts, b))
			{
				lowestH = Math.Min(lowestH, val);
			}
			b = MeasureSpaceGate(board, array3);
			(int Height, int Minimum) tuple = CompactDimensions(array3);
			int item = tuple.Height;
			int item2 = tuple.Minimum;
			double value2 = knownValue ?? DefaultVisualValue(array3, Measure(array3));
			CompactPick compactPick4 = new CompactPick(array3, item, item2, checked(w * item + b.Enclosed + b.Edge), value2, rank2, ordinal2, b, layoutPoolKey, localRefs);
			cache[layoutPoolKey] = compactPick4;
			Consider(compactPick4);
			return compactPick4;
		}
		void Consider(CompactPick p)
		{
			if (best == null || p.Key.CompareTo(best.Key) < 0)
			{
				best = p;
			}
			if (previous == null || CompactHardPass(basis.Counts, p.Counts))
			{
				(bool, bool) tuple = PassesReferences(p);
				if (Qualifies(p))
				{
					(bool, bool) tuple2 = tuple;
					if (tuple2.Item1 && tuple2.Item2 && (eligibleBest == null || p.Key.CompareTo(eligibleBest.Key) < 0))
					{
						eligibleBest = p;
					}
				}
			}
		}
		(bool First, bool Prior) PassesReferences(CompactPick p)
		{
			bool item = firstKey.Equals(p.GeometryKey) || CompactReferencePass(firstCounts, p.Counts, w, (p.LocalRefs & 1) != 0);
			int num4;
			if (previous != null)
			{
				LayoutPoolKey? geometryKey = p.GeometryKey;
				if (geometryKey == null || !geometryKey.Equals(priorKey))
				{
					num4 = (CompactReferencePass(basis.Counts, p.Counts, w, (p.LocalRefs & 2) != 0) ? 1 : 0);
					goto IL_0084;
				}
			}
			num4 = 1;
			goto IL_0084;
			IL_0084:
			bool item2 = (byte)num4 != 0;
			return (First: item, Prior: item2);
		}
		CompactPick PickUnrestricted(Placement[] array3, int rank2)
		{
			SpaceGateCounts spaceGateCounts = MeasureSpaceGate(board, array3);
			(int Height, int Minimum) tuple = CompactDimensions(array3);
			int item = tuple.Height;
			int item2 = tuple.Minimum;
			double value = DefaultVisualValue(array3, Measure(array3));
			return new CompactPick(array3, item, item2, checked(w * item + spaceGateCounts.Enclosed + spaceGateCounts.Edge), value, rank2, 0, spaceGateCounts);
		}
		void Postprocess(Placement[] seed, bool fromVirtual)
		{
			int num4 = ((!fromVirtual) ? Provenance(seed) : 0);
			CompactPick compactPick3 = PickUnrestricted(seed, int.MaxValue);
			bool flag2 = CompactHardPass(anchor, compactPick3.Counts);
			MeasureSpaceGate(board, seed);
			foreach (WholeColumnPlan plan in PlanWholeColumns(board, seed, token).Take(4))
			{
				token.ThrowIfCancellationRequested();
				string text = ColumnOverlay(plan.Pins);
				string key = plan.ItemId + "@" + text;
				if (!columns.TryGetValue(key, out Placement[] value))
				{
					LayoutItem[] array3 = _p.Items.Where((LayoutItem i2) => Type(i2) != plan.ItemId).ToArray();
					value = Array.Empty<Placement>();
					if (array3.Length != 0)
					{
						ColumnOutcome columnOutcome = SolveColumnRemainder(plan, text, array3, token);
						if (columnOutcome == null)
						{
							continue;
						}
						value = columnOutcome.Q;
					}
					columns[key] = value;
				}
				if (value != null)
				{
					Placement[] q2 = value.Concat(plan.Pins).OrderBy<Placement, string>((Placement z) => z.StableId, StringComparer.Ordinal).ToArray();
					int localRefs = num4;
					CompactPick compactPick4 = Add(q2, int.MaxValue, null, localRefs);
					if (compactPick4 != null && (!flag2 || compactPick4.Key.CompareTo(compactPick3.Key) < 0))
					{
						compactPick3 = compactPick4;
						flag2 = true;
					}
				}
			}
			MeasureSpaceGate(board, compactPick3.Q, detailed: true, restoreBoard: true);
			foreach (Cell[] item4 in board.EnclosedComponents())
			{
				Placement[] q3 = compactPick3.Q;
				MeasureSpaceGate(board, q3, detailed: true, restoreBoard: true);
				HashSet<Cell> hashSet = board.EnclosedComponents().SelectMany((Cell[] h) => h).ToHashSet();
				HashSet<Cell> available = item4.Where(hashSet.Contains).ToHashSet();
				if (available.Count != 0)
				{
					Dictionary<string, Placement> current2 = q3.ToDictionary<Placement, string>((Placement z) => z.StableId, StringComparer.Ordinal);
					foreach (EnclosedPlan item5 in EnclosedPlans(q3, current2))
					{
						if (item5.Relative.Sum((Placement z) => z.Mask.Area) <= available.Count)
						{
							int num5 = item4.Max((Cell c) => c.X) - item5.Relative.Max((Placement z) => z.X + z.Mask.Width - 1);
							int num6 = item4.Max((Cell c) => c.Y) - item5.Relative.Max((Placement z) => z.Y + z.Mask.Height - 1);
							for (int y = item4.Min((Cell c) => c.Y); y <= num6; y++)
							{
								for (int x = item4.Min((Cell c) => c.X); x <= num5; x++)
								{
									if (!item5.Relative.Any((Placement z) => z.Mask.RawCells.Any((Cell c) => !available.Contains(new Cell(x + z.X + c.X, y + z.Y + c.Y)))))
									{
										Dictionary<string, Placement> moved = item5.Relative.ToDictionary<Placement, string, Placement>((Placement z) => z.StableId, (Placement z) => z with
										{
											X = z.X + x,
											Y = z.Y + y
										}, StringComparer.Ordinal);
										Placement[] q4 = q3.Select((Placement z) => (!moved.TryGetValue(z.StableId, out var value2)) ? z : value2).ToArray();
										int localRefs = num4;
										CompactPick compactPick5 = Add(q4, int.MaxValue, null, localRefs);
										if (compactPick5 != null && (!flag2 || compactPick5.Key.CompareTo(compactPick3.Key) < 0))
										{
											compactPick3 = compactPick5;
											flag2 = true;
										}
									}
								}
							}
						}
					}
				}
			}
		}
		int Provenance(Placement[] seed)
		{
			LayoutPoolKey layoutPoolKey = MakeLayoutKey(seed);
			return (layoutPoolKey.Equals(firstKey) ? 1 : 0) | (layoutPoolKey.Equals(priorKey) ? 2 : 0);
		}
		bool Qualifies(CompactPick p)
		{
			if (p.H < basis.H && p.C < basis.C)
			{
				return true;
			}
			if (p.H == basis.H && (p.LocalRefs & ((previous == null) ? 1 : 2)) != 0)
			{
				if (p.Counts.B >= basis.Counts.B)
				{
					return p.Counts.Enclosed < basis.Counts.Enclosed;
				}
				return true;
			}
			return false;
		}
	}

	private Placement[] MoveEnclosedWholeGroups(Placement[] original, SpaceGateCounts initial, CancellationToken cancellation)
	{
		SpaceGateBoard spaceGateBoard = _spaceGateBoard;
		List<Cell[]> list = spaceGateBoard.EnclosedComponents();
		Placement[] array = original;
		SpaceGateCounts spaceGateCounts = initial;
		foreach (Cell[] item in list)
		{
			cancellation.ThrowIfCancellationRequested();
			HashSet<Cell> hashSet = spaceGateBoard.EnclosedComponents().SelectMany((Cell[] s) => s).ToHashSet();
			HashSet<Cell> available = item.Where(hashSet.Contains).ToHashSet();
			if (available.Count == 0)
			{
				continue;
			}
			Dictionary<string, Placement> current2 = array.ToDictionary<Placement, string>((Placement p) => p.StableId, StringComparer.Ordinal);
			Placement[] array2 = null;
			SpaceGateCounts spaceGateCounts2 = null;
			(int, int, int, int) other = default((int, int, int, int));
			string y = null;
			foreach (EnclosedPlan item2 in EnclosedPlans(original, current2))
			{
				int num = item2.Relative.Sum((Placement p) => p.Mask.Area);
				if (num > available.Count)
				{
					continue;
				}
				int num2 = item.Min((Cell p) => p.X);
				int num3 = item.Min((Cell p) => p.Y);
				int num4 = item.Max((Cell p) => p.X) - item2.Relative.Max((Placement p) => p.X + p.Mask.Width - 1);
				int num5 = item.Max((Cell p) => p.Y) - item2.Relative.Max((Placement p) => p.Y + p.Mask.Height - 1);
				for (int y2 = num3; y2 <= num5; y2++)
				{
					for (int x = num2; x <= num4; x++)
					{
						cancellation.ThrowIfCancellationRequested();
						if (item2.Relative.Any((Placement p) => p.Mask.RawCells.Any((Cell c) => !available.Contains(new Cell(x + p.X + c.X, y2 + p.Y + c.Y)))))
						{
							continue;
						}
						Dictionary<string, Placement> moved = item2.Relative.ToDictionary<Placement, string, Placement>((Placement p) => p.StableId, (Placement p) => p with
						{
							X = p.X + x,
							Y = p.Y + y2
						}, StringComparer.Ordinal);
						Placement[] array3 = array.Select((Placement p) => (!moved.TryGetValue(p.StableId, out var value)) ? p : value).ToArray();
						if (!ValidateLayout(_p, array3))
						{
							throw new InvalidOperationException("Illegal direct enclosed-hole move.");
						}
						SpaceGateCounts spaceGateCounts3 = MeasureSpaceGate(spaceGateBoard, array3);
						if (spaceGateCounts3.Enclosed < spaceGateCounts.Enclosed && SpaceGateBoard.Passes(spaceGateCounts, spaceGateCounts3, enclosedGain: true))
						{
							(int, int, int, int) tuple = (spaceGateCounts3.Enclosed, spaceGateCounts3.B, spaceGateCounts3.A, available.Count - num);
							int num6 = ((array2 == null) ? (-1) : tuple.CompareTo(other));
							if (num6 <= 0 && (num6 != 0 || StringComparer.Ordinal.Compare(item2.Kind, y) < 0))
							{
								array2 = array3;
								spaceGateCounts2 = spaceGateCounts3;
								other = tuple;
								y = item2.Kind;
							}
						}
					}
				}
			}
			if (array2 != null)
			{
				array = array2;
				spaceGateCounts = spaceGateCounts2;
			}
			MeasureSpaceGate(spaceGateBoard, array, detailed: true, restoreBoard: true);
		}
		return array;
	}

	private IEnumerable<EnclosedPlan> EnclosedPlans(Placement[] original, Dictionary<string, Placement> current)
	{
		foreach (IGrouping<string, Placement> group in original.GroupBy<Placement, string>((Placement p) => Type(_docs[p.StableId]), StringComparer.Ordinal).OrderBy<IGrouping<string, Placement>, string>((IGrouping<string, Placement> g) => g.Key, StringComparer.Ordinal))
		{
			LayoutItem[] members = (from p in (from p in @group
					orderby p.Y, p.X
					select p).ThenBy<Placement, string>((Placement p) => p.StableId, StringComparer.Ordinal)
				select _docs[current[p.StableId].StableId]).ToArray();
			if (members.Any((LayoutItem i) => i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal) || !i.Orientations.Any((Orientation o) => o.GameOrientation == 0)))
			{
				continue;
			}
			string[] array = ((members.Length != 1) ? new string[2] { "row", "column" } : new string[1] { "single" });
			foreach (string text in array)
			{
				int num2 = 0;
				int num3 = 0;
				List<Placement> list = new List<Placement>();
				LayoutItem[] array2 = members;
				foreach (LayoutItem layoutItem in array2)
				{
					Orientation orientation = layoutItem.Orientations.First((Orientation o) => o.GameOrientation == 0);
					list.Add(At(layoutItem, num2, num3, orientation));
					if (text == "row")
					{
						num2 += orientation.Mask.Width;
					}
					if (text == "column")
					{
						num3 += orientation.Mask.Height;
					}
				}
				yield return new EnclosedPlan(group.Key, list.ToArray());
			}
		}
	}

	private Placement[] SelectMemoizedWholeColumn(Placement[] trigger, SpaceGateCounts counts, CancellationToken token, out SpaceGateCounts? selectedCounts)
	{
		token.ThrowIfCancellationRequested();
		CompactClick compactClick = _compactClick;
		Dictionary<string, (Placement[], SpaceGateCounts)> wholeColumns = compactClick.Memo.WholeColumns;
		string key = ((UseBoundedCopyFastPaths && UnsignedRankText(_p)) ? PoolKey(trigger) : Key(trigger));
		if (wholeColumns.TryGetValue(key, out var value))
		{
			selectedCounts = value.Item2;
			return value.Item1;
		}
		int columnDenied = compactClick.ColumnDenied;
		Placement[] array = SelectWholeColumn(trigger, counts, token, out selectedCounts);
		if (compactClick.ColumnDenied == columnDenied)
		{
			wholeColumns.Add(key, (array, selectedCounts));
		}
		return array;
	}

	private static string ColumnOverlay(Placement[] pins)
	{
		return string.Join(";", from c in CellsOriginal(pins)
			orderby c.Y, c.X
			select $"{c.X},{c.Y}");
	}

	private ColumnOutcome? SolveColumnRemainder(WholeColumnPlan plan, string? overlay, LayoutItem[] remaining, CancellationToken token)
	{
		token.ThrowIfCancellationRequested();
		CompactClick compactClick = _compactClick;
		CompactMemo memo = compactClick.Memo;
		if (_p != memo.Problem)
		{
			throw new InvalidOperationException("Column memo scope.");
		}
		ColumnKey key = new ColumnKey(plan.ItemId, overlay ?? ColumnOverlay(plan.Pins), 250000);
		if (memo.Columns.TryGetValue(key, out ColumnOutcome value))
		{
			return value;
		}
		if (compactClick.ColumnCold >= 1)
		{
			compactClick.ColumnDenied++;
			return null;
		}
		bool[,] array = (bool[,])_p.Usable.Clone();
		foreach (Cell item in Cells(plan.Pins))
		{
			array[item.X, item.Y] = false;
		}
		HashSet<string> used = remaining.SelectMany((LayoutItem i) => i.Categories).ToHashSet<string>(StringComparer.Ordinal);
		Dictionary<string, int> dictionary = (from k in _p.CategoryOrder
			where k.Key != "~unknown" && used.Contains(k.Key)
			orderby k.Value
			select k).ThenBy<KeyValuePair<string, int>, string>((KeyValuePair<string, int> k) => k.Key, StringComparer.Ordinal).Select((KeyValuePair<string, int> k, int j) => (Key: k.Key, j: j)).ToDictionary<(string, int), string, int>(((string Key, int j) k) => k.Key, ((string Key, int j) k) => k.j, StringComparer.Ordinal);
		if (used.Contains("~unknown") && _p.CategoryOrder.ContainsKey("~unknown"))
		{
			dictionary = (from k in _p.CategoryOrder
				where used.Contains(k.Key)
				orderby k.Value
				select k).ThenBy<KeyValuePair<string, int>, string>((KeyValuePair<string, int> k) => k.Key, StringComparer.Ordinal).Select((KeyValuePair<string, int> k, int j) => (Key: k.Key, j: j)).ToDictionary<(string, int), string, int>(((string Key, int j) k) => k.Key, ((string Key, int j) k) => k.j, StringComparer.Ordinal);
		}
		if (!dictionary.ContainsKey("~unknown"))
		{
			dictionary["~unknown"] = dictionary.Count;
		}
		LayoutProblem p = new LayoutProblem
		{
			Width = _p.Width,
			Height = _p.Height,
			Usable = array,
			Items = remaining,
			CategoryOrder = dictionary
		};
		using SearchSession searchSession = new Native34Solver
		{
			DefaultOrientationVisuals = true,
			_runtimeTarget = _runtimeTarget
		}.CreateFixedPlacementSession(p);
		SearchProgress searchProgress = searchSession.Advance(250000, 64, token);
		ColumnOutcome columnOutcome = new ColumnOutcome((searchProgress.Result.Complete && !searchProgress.Result.UsedFallback) ? searchProgress.Result.Placements.ToArray() : null);
		compactClick.ColumnCold++;
		memo.SaveColumn(key, columnOutcome);
		return columnOutcome;
	}

	private Placement[]? SolveVirtualHeight(int height, int unlock, CancellationToken token)
	{
		token.ThrowIfCancellationRequested();
		CompactMemo memo = _compactClick.Memo;
		if (_p != memo.Problem)
		{
			throw new InvalidOperationException("Virtual memo scope.");
		}
		VirtualKey key = new VirtualKey(height, unlock, 250000);
		Placement[] value;
		bool num = memo.Virtual.TryGetValue(key, out value);
		CompactMemo compactMemo = memo;
		bool flag = (compactMemo.Heights ?? (compactMemo.Heights = new HeightFeasibility(_p))).CannotFit(height);
		if (!num)
		{
			if (!flag)
			{
				bool[,] array = (bool[,])_p.Usable.Clone();
				for (int i = height; i < _p.Height; i++)
				{
					for (int j = 0; j < _p.Width; j++)
					{
						array[j, i] = false;
					}
				}
				LayoutProblem p = new LayoutProblem
				{
					Width = _p.Width,
					Height = _p.Height,
					Usable = array,
					Items = _p.Items,
					CategoryOrder = _p.CategoryOrder
				};
				using SearchSession searchSession = new Native34Solver
				{
					DefaultOrientationVisuals = true,
					_runtimeTarget = _runtimeTarget
				}.CreateFixedPlacementSession(p);
				SearchProgress searchProgress = searchSession.Advance(250000, 64, token);
				value = ((searchProgress.Result.Complete && !searchProgress.Result.UsedFallback) ? searchProgress.Result.Placements.ToArray() : null);
				if (value != null && (!ValidateLayout(p, value) || !ValidateLayout(_p, value)))
				{
					throw new InvalidOperationException("Invalid virtual candidate.");
				}
			}
			memo.SaveVirtual(key, value);
		}
		if (flag && value != null)
		{
			throw new InvalidOperationException("Height proof conflicted with a live memo witness.");
		}
		if (value != null && (LayoutHeight(value) > height || !ValidateLayout(_p, value)))
		{
			throw new InvalidOperationException("Invalid memo/virtual candidate.");
		}
		return value;
	}

	private Ranked BestValueThenKey()
	{
		if (!_incrementalBestEnabled || !_defaultVisualActive || _bestValuePruned)
		{
			return BestValueThenKeyOriginal();
		}
		if (_bestValuePending == null)
		{
			_bestValuePending = _pool.Keys.ToList();
		}
		while (_bestValueCursor < _bestValuePending.Count)
		{
			Ranked ranked = Rank(_bestValuePending[_bestValueCursor]);
			_bestValueCursor++;
			int num = ((_bestValueCached == null) ? (-1) : ranked.Value.CompareTo(_bestValueCached.Value));
			if (_bestValueCached == null || num < 0 || (num == 0 && LayoutPoolKey.Ordinal.Compare(ranked.Key, _bestValueCached.Key) < 0))
			{
				_bestValueCached = ranked;
			}
		}
		return _bestValueCached ?? throw new InvalidOperationException("Sequence contains no elements");
	}

	private void InvalidateBestAfterPrune()
	{
		_bestValuePending = null;
		_bestValueCursor = 0;
		_bestValueCached = null;
		_bestValuePruned = true;
	}

	private Ranked BestValueThenKeyOriginal()
	{
		Ranked ranked = null;
		foreach (LayoutPoolKey key in _pool.Keys)
		{
			Ranked ranked2 = Rank(key);
			int num = ((ranked == null) ? (-1) : ranked2.Value.CompareTo(ranked.Value));
			if (ranked == null || num < 0 || (num == 0 && LayoutPoolKey.Ordinal.Compare(ranked2.Key, ranked.Key) < 0))
			{
				ranked = ranked2;
			}
		}
		return ranked ?? throw new InvalidOperationException("Sequence contains no elements");
	}

	private double DefaultVisualValue(Placement[] q, Metrics m)
	{
		int H = _p.Height;
		DefaultScoreBoard defaultScoreBoard = ScoreBoard(q);
		(int, int, int) free = defaultScoreBoard.FreeGeometry();
		double num = (_obstacleVisualActive ? ObstaclePreference(defaultScoreBoard, free, m.Middle) : 0.0);
		int item = free.Item1;
		int item2 = free.Item2;
		int item3 = free.Item3;
		Placement[] array = FilterKnownGuns(q);
		int num2 = CountDefaultInterlocked(array);
		int num3 = Math.Max(1, q.Length);
		int num4 = Math.Max(1, m.Groups.Length);
		double num5 = ((item == 0) ? 0.0 : ((double)item3 / (double)item));
		double num6 = ((item2 >= 2) ? 1 : 0) + ((item2 >= 3) ? 1 : 0) + ((item2 >= 4) ? 1 : 0);
		double num7 = Value(m) - 42.0 * m.RowDebt / (double)num4 - 2.4 * (double)m.CohortRows / (double)num3 - 1.5 * (double)m.Height / (double)H - ((array.Length == 0) ? 0.2 : 4.0) * num5 - ((array.Length == 0) ? 0.1 : 1.2) * num6 + DefaultTailDebt(q) + DefaultUniformMixDebt(q) + ((array.Length == 0) ? DefaultGroupShapeDebt(q) : 0.0) + ((array.Length == 0) ? 0.0 : (6.0 * (double)(array.Length - num2) / (double)array.Length + 2.0 * array.Average((Placement a) => (double)a.Y / (double)H)));
		if (!_obstacleVisualActive)
		{
			return num7;
		}
		return num7 + num;
	}

	private double DefaultGroupShapeDebt(Placement[] q)
	{
		double num = 0.0;
		DefaultScoreBoard defaultScoreBoard = ScoreBoard(q);
		DefaultVisualWorkspace defaultVisualWorkspace = _defaultVisualWorkspace ?? (_defaultVisualWorkspace = new DefaultVisualWorkspace(this));
		defaultVisualWorkspace.Prepare(q);
		foreach (DefaultVisualGroup group in defaultVisualWorkspace.Groups)
		{
			int count = group.Members.Count;
			if (count < 2 || group.HasGun || !group.Rectangle)
			{
				continue;
			}
			ShapeMask mask = group.Mask;
			int num2 = 0;
			for (int i = 0; i < group.RowYs.Count; i++)
			{
				List<Placement> list = group.RowBuffers[group.RowYs[i]];
				if (i + 1 < group.RowYs.Count && list.Count != group.PerRow)
				{
					num2 += group.PerRow - list.Count;
				}
				for (int j = 0; j < list.Count; j++)
				{
					if (list[j].X != list[0].X + j * mask.Width)
					{
						num2++;
					}
				}
				defaultScoreBoard.Ignore(list, value: true);
				int num3 = 0;
				while (list.Count >= 2 && num3 < list[0].X)
				{
					if (defaultScoreBoard.Fits(list, num3 - list[0].X, 0))
					{
						num += 6.0 * (double)(list[0].X - num3) / (double)_p.Width;
						break;
					}
					num3++;
				}
				defaultScoreBoard.Ignore(list, value: false);
				if (i > 0 && group.RowYs[i] != group.RowYs[i - 1] + mask.Height)
				{
					num2++;
				}
			}
			num += 12.0 * (double)num2 / (double)count;
			int num4 = (count + _p.Width / mask.Width - 1) / (_p.Width / mask.Width);
			num += 12.0 * (double)Math.Max(0, group.RowYs.Count - num4) * (double)mask.Height / (double)_p.Height;
		}
		foreach (DefaultVisualGroup group2 in defaultVisualWorkspace.Groups)
		{
			defaultScoreBoard.Ignore(group2.Members, value: true);
			for (int k = 0; k < group2.Left; k++)
			{
				if (defaultScoreBoard.Fits(group2.Members, k - group2.Left, 0))
				{
					num += 6.0 * (double)(group2.Left - k) / (double)_p.Width;
					break;
				}
			}
			defaultScoreBoard.Ignore(group2.Members, value: false);
			if (group2.Members.Count != 1 && !defaultVisualWorkspace.SidePocket(group2) && defaultVisualWorkspace.CrossesOtherBand(group2))
			{
				num += 3.0;
			}
		}
		return defaultVisualWorkspace.AddDensityDebt(num);
	}

	private static Placement[] MaterializeRegular(RegularPath? path, int count)
	{
		Placement[] array = new Placement[count];
		int num = count;
		RegularPath regularPath = path;
		while (regularPath != null)
		{
			Placement[] items = regularPath.T.Items;
			num -= items.Length;
			for (int i = 0; i < items.Length; i++)
			{
				array[num + i] = items[i]with
				{
					X = items[i].X + regularPath.X,
					Y = items[i].Y + regularPath.Y
				};
			}
			regularPath = regularPath.Previous;
		}
		return array;
	}

	private void DefaultRegularGroupSeeds()
	{
		if (_p.Items.Count == 0 || _p.Items.Any((LayoutItem i) => i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal) || i.Orientations.Count != 1))
		{
			return;
		}
		LayoutItem[][] array = (from g in _p.Items.GroupBy<LayoutItem, string>(Type, StringComparer.Ordinal)
			select g.OrderBy<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal).ToArray()).ToArray();
		if (array.Length > 8 || array.Any((LayoutItem[] g) => g.Any((LayoutItem i) => i.Orientations[0].Mask.Area != i.Orientations[0].Mask.Width * i.Orientations[0].Mask.Height || i.Orientations[0].Mask.Signature != g[0].Orientations[0].Mask.Signature)))
		{
			return;
		}
		BigInteger item = 0;
		foreach (Cell item4 in Cells(_p.Fixed))
		{
			item |= BigInteger.One << item4.Y * _p.Width + item4.X;
		}
		for (int num = 0; num < _p.Height; num++)
		{
			for (int num2 = 0; num2 < _p.Width; num2++)
			{
				if (!_p.Usable[num2, num])
				{
					item |= BigInteger.One << num * _p.Width + num2;
				}
			}
		}
		LayoutItem[][][] array2 = new LayoutItem[3][][]
		{
			array.OrderByDescending((LayoutItem[] g) => g.Sum((LayoutItem i) => i.Area)).ThenBy<LayoutItem[], string>((LayoutItem[] g) => g[0].ItemId, StringComparer.Ordinal).ToArray(),
			array.OrderByDescending((LayoutItem[] g) => g.Sum((LayoutItem i) => i.Area)).ThenBy<LayoutItem[], string>((LayoutItem[] g) => g[0].ItemId, StringComparer.Ordinal).ToArray(),
			(from g in array
				orderby g[0].Area descending, g.Length descending
				select g).ThenBy<LayoutItem[], string>((LayoutItem[] g) => g[0].ItemId, StringComparer.Ordinal).ToArray()
		};
		List<LayoutItem[][]> list = new List<LayoutItem[][]>
		{
			array2[0],
			array2[2]
		};
		for (int num3 = 0; num3 + 1 < array.Length; num3++)
		{
			LayoutItem[][] array3 = (LayoutItem[][])array2[1].Clone();
			LayoutItem[][] array4 = array3;
			int num4 = num3;
			int num5 = num3 + 1;
			LayoutItem[] array5 = array3[num3 + 1];
			LayoutItem[] array6 = array3[num3];
			array4[num4] = array5;
			array3[num5] = array6;
			list.Add(array3);
		}
		RegularRowProbe regularRowProbe = _regularRowProbe ?? (_regularRowProbe = RegularRowProbe.Create(_p.Width, _p.Height));
		Dictionary<string, RegularPrefix> dictionary = new Dictionary<string, RegularPrefix>(StringComparer.Ordinal);
		int num6 = 0;
		foreach (LayoutItem[][] item5 in list)
		{
			string text = "";
			List<(BigInteger Bits, RegularPath Path, int Count, double Cost)> list2 = new List<(BigInteger Bits, RegularPath Path, int Count, double Cost)> { (item, null, 0, 0.0) };
			LayoutItem[][] array4 = item5;
			foreach (LayoutItem[] array7 in array4)
			{
				text = text + Array.IndexOf(array, array7) + ",";
				if (dictionary.TryGetValue(text, out var value))
				{
					list2 = value.Beam;
					_lastNodes += value.Probes;
					if (list2.Count == 0)
					{
						break;
					}
					continue;
				}
				int lastNodes = _lastNodes;
				List<(BigInteger Bits, RegularPath Path, int Count, double Cost)> list3 = new List<(BigInteger Bits, RegularPath Path, int Count, double Cost)>();
				List<Template> list4 = Templates(array7, "portrait");
				ShapeMask mask = array7[0].Orientations[0].Mask;
				bool flag = regularRowProbe != null && list2.Count >= 8 && list4.Count >= 3;
				foreach (var item6 in list2)
				{
					ulong[] array8 = RefillWords(item6.Item1, (_p.Width * _p.Height + 63) / 64);
					if (flag)
					{
						regularRowProbe.Prepare(array8, mask.Width, Math.Min(array7.Length, _p.Width / mask.Width));
					}
					foreach (Template item7 in list4)
					{
						PackedTemplate packedTemplate = Pack(item7);
						if (flag)
						{
							int x;
							int y;
							int probes;
							bool num7 = regularRowProbe.Find(item7, mask.Width, mask.Height, array7.Length, out x, out y, out probes);
							_lastNodes += probes;
							if (num7)
							{
								BigInteger bigInteger = packedTemplate.Bits << y * _p.Width + x;
								RegularPath item2 = new RegularPath(item6.Item2, item7, x, y);
								list3.Add((item6.Item1 | bigInteger, item2, item6.Item3 + item7.Items.Length, item6.Item4 + (double)item7.Height + 0.03 * (double)y + 0.1 * (double)x));
							}
							continue;
						}
						RefillWordMask mask2 = PlacementProbeMask(item7);
						bool flag2 = false;
						for (int num8 = 0; num8 + item7.Height <= _p.Height; num8++)
						{
							if (flag2)
							{
								break;
							}
							for (int num9 = 0; num9 + item7.Width <= _p.Width; num9++)
							{
								_lastNodes++;
								if (PlacementProbeFits(array8, mask2, num9, num8))
								{
									BigInteger bigInteger2 = packedTemplate.Bits << num8 * _p.Width + num9;
									RegularPath item3 = new RegularPath(item6.Item2, item7, num9, num8);
									list3.Add((item6.Item1 | bigInteger2, item3, item6.Item3 + item7.Items.Length, item6.Item4 + (double)item7.Height + 0.03 * (double)num8 + 0.1 * (double)num9));
									flag2 = true;
									break;
								}
							}
						}
					}
				}
				list2 = (from a in list3
					orderby a.Cost, a.Bits
					select a).Take(96).ToList();
				int num10 = 0;
				bool flag3 = true;
				foreach (var item8 in list2)
				{
					if (item8.Item3 > 16384 - num6 - num10)
					{
						flag3 = false;
						break;
					}
					num10 += item8.Item3;
				}
				if (flag3)
				{
					dictionary.Add(text, new RegularPrefix(list2, _lastNodes - lastNodes));
					num6 += num10;
				}
				if (list2.Count == 0)
				{
					break;
				}
			}
			foreach (var item9 in list2)
			{
				if (item9.Item3 == _p.Items.Count)
				{
					Add(MaterializeRegular(item9.Item2, item9.Item3), "default:whole-type-regular-grid");
				}
			}
		}
	}

	private bool DefaultSidePocket(Placement[] all, Placement[] group)
	{
		return DefaultSidePocketGrouped(all, group, null);
	}

	private bool DefaultSidePocketGrouped(Placement[] all, Placement[] group, IGrouping<string, Placement>[]? families)
	{
		ShapeMask mask = group[0].Mask;
		if (mask.Area > 2 || mask.Area != mask.Width * mask.Height || group.Any((Placement i) => i.Mask.Signature != mask.Signature))
		{
			return false;
		}
		int left = group.Min((Placement i) => i.X);
		int right = group.Max((Placement i) => i.X + i.Mask.Width);
		int top = group.Min((Placement i) => i.Y);
		int bottom = group.Max((Placement i) => i.Y + i.Mask.Height);
		return (families ?? all.GroupBy<Placement, string>(Type, StringComparer.Ordinal).ToArray()).Where((IGrouping<string, Placement> g) => g.Key != Type(group[0])).Any((IGrouping<string, Placement> g) => g.Count() > 1 && g.All((Placement i) => i.Mask.Area >= 6 && i.Mask.Height >= 3 && i.Mask.Area == i.Mask.Width * i.Mask.Height) && g.Min((Placement i) => i.Y) <= top && g.Max((Placement i) => i.Y + i.Mask.Height) >= bottom && (g.Max((Placement i) => i.X + i.Mask.Width) <= left || g.Min((Placement i) => i.X) >= right));
	}

	private void RefineDefaultUpperPockets()
	{
		if (_pool.Count == 0 || _p.Items.Any((LayoutItem i) => i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal)))
		{
			return;
		}
		Ranked ranked = BestValueThenKey();
		int num = 0;
		int num2 = 0;
		string[] array = (from g in (from g in ranked.Q.GroupBy<Placement, string>(Type, StringComparer.Ordinal)
				orderby g.Sum((Placement i) => i.Mask.Area) descending
				select g).ThenBy<IGrouping<string, Placement>, string>((IGrouping<string, Placement> g) => g.Key, StringComparer.Ordinal)
			select g.Key).ToArray();
		foreach (string type in array)
		{
			Placement[] array2 = ranked.Q.Where((Placement i) => Type(i) == type).ToArray();
			ShapeMask mask = array2[0].Mask;
			int num4 = array2.Min((Placement i) => i.Y);
			if (array2.Length < 2 || mask.Area > 2 || mask.Area != mask.Width * mask.Height || num4 < mask.Height || array2.Any((Placement i) => i.Mask.Signature != mask.Signature))
			{
				continue;
			}
			Placement[] array3 = ranked.Q.Where((Placement i) => Type(i) != type).ToArray();
			HashSet<Cell> used = CellsIncludingFixed(array3);
			int num5 = array2.Min((Placement i) => i.X);
			int num6 = array2.Max((Placement i) => i.X + i.Mask.Width);
			Ranked ranked2 = ranked;
			for (int num7 = 0; num7 < num4; num7++)
			{
				for (int num8 = 0; num8 + num6 - num5 <= _p.Width; num8++)
				{
					if (++num2 > 4096 || num >= 64)
					{
						goto end_IL_0338;
					}
					if (!DefaultFits(array2, num8 - num5, num7 - num4, used))
					{
						continue;
					}
					Placement[] array4 = Move(array2, num8 - num5, num7 - num4);
					Placement[] array5 = array3.Concat(array4).ToArray();
					if (DefaultSidePocket(array5, array4))
					{
						LayoutPoolKey layoutPoolKey = MakeLayoutKey(array5);
						Metrics m = Measure(array5, layoutPoolKey);
						num++;
						Ranked ranked3 = new Ranked
						{
							Key = layoutPoolKey,
							Q = array5,
							M = m,
							Value = DefaultVisualValue(array5, m)
						};
						if (CompareRank(ranked3, ranked2) < 0)
						{
							ranked2 = ranked3;
						}
					}
				}
				continue;
				end_IL_0338:
				break;
			}
			if (ranked2 != ranked)
			{
				Add(ranked2.Q, "default:complete-group-upper-pocket", ranked2.Key);
				ranked = ranked2;
			}
			if (num2 > 4096 || num >= 64)
			{
				break;
			}
		}
	}

	private void RefineDefaultLeftRows()
	{
		if (_pool.Count == 0 || _p.Items.Any((LayoutItem i) => i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal)))
		{
			return;
		}
		Ranked ranked = BestValueThenKey();
		(string, int)[] array = (from g in (from i in ranked.Q
				group i by (Type(i), Y: i.Y) into g
				orderby g.Key.Y
				select g).ThenBy<IGrouping<(string, int), Placement>, string>((IGrouping<(string, int Y), Placement> g) => g.Key.Item1, StringComparer.Ordinal)
			select g.Key).ToArray();
		for (int num = 0; num < array.Length; num++)
		{
			(string, int Y) row = array[num];
			Placement[] a = (from i in ranked.Q
				where Type(i) == row.Item1 && i.Y == row.Y
				orderby i.X
				select i).ToArray();
			ShapeMask mask = a[0].Mask;
			if (a.Length < 2 || mask.Area != mask.Width * mask.Height || a.Any((Placement i) => i.Mask.Signature != mask.Signature) || a.Where((Placement i, int k) => i.X != a[0].X + k * mask.Width).Any())
			{
				continue;
			}
			HashSet<string> ids = a.Select((Placement i) => i.StableId).ToHashSet<string>(StringComparer.Ordinal);
			Placement[] array2 = ranked.Q.Where((Placement i) => !ids.Contains(i.StableId)).ToArray();
			HashSet<Cell> used = CellsIncludingFixed(array2);
			int num2 = InstanceComponents(ranked.Q.Where((Placement i) => Type(i) == row.Item1).ToArray());
			for (int num3 = 0; num3 < a[0].X; num3++)
			{
				if (!DefaultFits(a, num3 - a[0].X, 0, used))
				{
					continue;
				}
				Placement[] second = Move(a, num3 - a[0].X, 0);
				if (InstanceComponents(array2.Where((Placement i) => Type(i) == row.Item1).Concat(second).ToArray()) <= num2)
				{
					Placement[] array3 = array2.Concat(second).ToArray();
					LayoutPoolKey layoutPoolKey = MakeLayoutKey(array3);
					Metrics m = Measure(array3, layoutPoolKey);
					Ranked ranked2 = new Ranked
					{
						Key = layoutPoolKey,
						Q = array3,
						M = m,
						Value = DefaultVisualValue(array3, m)
					};
					if (CompareRank(ranked2, ranked) < 0)
					{
						Add(array3, "default:type-row-left-settle", ranked2.Key);
						ranked = ranked2;
					}
					break;
				}
			}
		}
	}

	private static int CountDefaultInterlocked(Placement[] guns)
	{
		bool[] array = new bool[guns.Length];
		for (int i = 0; i < guns.Length; i++)
		{
			for (int j = i + 1; j < guns.Length; j++)
			{
				Placement placement = guns[i];
				Placement placement2 = guns[j];
				if (placement.Mask.Width <= placement.Mask.Height && placement2.Mask.Width <= placement2.Mask.Height && Math.Min(placement.X + placement.Mask.Width, placement2.X + placement2.Mask.Width) > Math.Max(placement.X, placement2.X) && placement.Y == placement2.Y && placement.Mask.Height == placement2.Mask.Height)
				{
					array[i] = (array[j] = true);
				}
			}
		}
		return array.Count((bool v) => v);
	}

	private bool DefaultFits(Placement[] items, int x, int y, HashSet<Cell> used)
	{
		foreach (Placement placement in items)
		{
			IReadOnlyList<Cell> cells = placement.Mask.Cells;
			for (int j = 0; j < cells.Count; j++)
			{
				int num = x + placement.X + cells[j].X;
				int num2 = y + placement.Y + cells[j].Y;
				if (num < 0 || num2 < 0 || num >= _p.Width || num2 >= _p.Height || !_p.Usable[num, num2] || used.Contains(new Cell(num, num2)))
				{
					return false;
				}
			}
		}
		return true;
	}

	private void DefaultVisualSeeds()
	{
		int num = _usableCount - _fixedArea - _totalArea;
		bool[] array = new bool[2] { false, true };
		foreach (bool flag in array)
		{
			Family[] array2 = (flag ? (from g in _p.Items.GroupBy<LayoutItem, string>((LayoutItem layoutItem) => (!layoutItem.Categories.Contains<string>("FIREARM", StringComparer.Ordinal)) ? ("type:" + Type(layoutItem) + "\u001e" + ShapeKey(layoutItem)) : ("gun:" + ShapeKey(layoutItem)), StringComparer.Ordinal)
				select new Family(g.Key, g.OrderBy<LayoutItem, string>((LayoutItem layoutItem) => layoutItem.ItemId, StringComparer.Ordinal).ThenBy<LayoutItem, string>((LayoutItem layoutItem) => layoutItem.StableId, StringComparer.Ordinal).ToArray())).ToArray() : _families.ToArray());
			if (flag && array2.Length == _families.Count)
			{
				continue;
			}
			int[] array3 = new int[4] { 0, 2, 3, 4 };
			foreach (int num3 in array3)
			{
				if (num3 <= _p.Width && num3 <= _p.Height && num3 * num3 <= num)
				{
					DefaultVisualShelf(array2, flag, num3, _p.Width, denseFirst: false);
					DefaultVisualShelf(array2, flag, num3, _p.Width, denseFirst: true);
				}
			}
			array3 = new int[2]
			{
				Math.Max(1, _p.Width / 2),
				Math.Max(1, _p.Width - 3)
			};
			foreach (int widthCap in array3)
			{
				DefaultVisualShelf(array2, flag, 0, widthCap, denseFirst: false);
			}
		}
	}

	private void DefaultVisualShelf(Family[] families, bool merge, int reserve, int widthCap, bool denseFirst)
	{
		ulong[] array = PlacementProbeBoard(_p.Fixed);
		List<Placement> list = new List<Placement>();
		for (int i = _p.Height - reserve; i < _p.Height; i++)
		{
			for (int j = _p.Width - reserve; j < _p.Width; j++)
			{
				int num = i * _p.Width + j;
				if ((array[num >> 6] & (ulong)(1L << num)) != 0L)
				{
					return;
				}
				array[num >> 6] |= (ulong)(1L << num);
			}
		}
		foreach (Family item in (from g in families
			orderby !Gun(g), !g.Items.Any(Anchor), (!denseFirst) ? g.Items.Max((LayoutItem layoutItem) => layoutItem.Area) : g.Items.Sum((LayoutItem layoutItem) => layoutItem.Area) descending
			select g).ThenBy<Family, string>((Family g) => g.Key, StringComparer.Ordinal))
		{
			Template template = null;
			int x = 0;
			int y = 0;
			double num2 = double.PositiveInfinity;
			foreach (Template item2 in Templates(item.Items, "portrait"))
			{
				if (item2.Width > widthCap && item2.Items.Length > 1)
				{
					continue;
				}
				RefillWordMask mask = PlacementProbeMask(item2);
				bool flag = false;
				for (int num3 = 0; num3 + item2.Height <= _p.Height; num3++)
				{
					if (flag)
					{
						break;
					}
					for (int num4 = 0; num4 + item2.Width <= _p.Width; num4++)
					{
						if (PlacementProbeFits(array, mask, num4, num3))
						{
							double num5 = (double)num3 + 0.4 * (double)item2.Rows + 0.05 * (double)num4 + 0.03 * (double)item2.Height;
							if (num5 < num2)
							{
								template = item2;
								x = num4;
								y = num3;
								num2 = num5;
							}
							flag = true;
							break;
						}
					}
				}
			}
			if (template == null)
			{
				return;
			}
			Placement[] array2 = Move(template.Items, x, y);
			list.AddRange(array2);
			MarkProbeItems(array, array2);
		}
		Add(list, $"default:merge={merge}:reserve={reserve}:width={widthCap}:dense={denseFirst}");
		static bool Gun(Family g)
		{
			return g.Items[0].Categories.Contains<string>("FIREARM", StringComparer.Ordinal);
		}
	}

	private void RefineDefaultInterlocks()
	{
		if (_pool.Count == 0)
		{
			return;
		}
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < 2; i++)
		{
			Ranked ranked = BestValueThenKey();
			Ranked ranked2 = ranked;
			Placement[] array = ranked.Q.Where((Placement q) => _docs[q.StableId].Categories.Contains<string>("FIREARM", StringComparer.Ordinal)).ToArray();
			int num3 = CountDefaultInterlocked(array);
			if (num3 == array.Length)
			{
				break;
			}
			foreach (IGrouping<string, LayoutItem> item in _p.Items.Where((LayoutItem layoutItem) => layoutItem.Categories.Contains<string>("FIREARM", StringComparer.Ordinal)).GroupBy<LayoutItem, string>((LayoutItem i2) => ShapeKey(i2), StringComparer.Ordinal).OrderBy<IGrouping<string, LayoutItem>, string>((IGrouping<string, LayoutItem> g) => g.Key, StringComparer.Ordinal))
			{
				LayoutItem[] array2 = item.OrderBy<LayoutItem, string>((LayoutItem layoutItem) => layoutItem.ItemId, StringComparer.Ordinal).ThenBy<LayoutItem, string>((LayoutItem layoutItem) => layoutItem.StableId, StringComparer.Ordinal).ToArray();
				if (array2.Length < 2 || array2.Length > 12)
				{
					continue;
				}
				HashSet<string> ids = array2.Select((LayoutItem layoutItem) => layoutItem.StableId).ToHashSet<string>(StringComparer.Ordinal);
				Placement[] array3 = ranked.Q.Where((Placement q) => !ids.Contains(q.StableId)).ToArray();
				HashSet<Cell> used = CellsIncludingFixed(array3);
				foreach (Template item2 in Templates(array2, "portrait"))
				{
					int num4 = 0;
					while (num4 + item2.Height <= _p.Height)
					{
						int num5 = 0;
						while (true)
						{
							if (num5 + item2.Width <= _p.Width)
							{
								if (++num > 6000 || num2 >= 64)
								{
									goto end_IL_032a;
								}
								if (DefaultFits(item2.Items, num5, num4, used))
								{
									Placement[] array4 = array3.Concat(Move(item2.Items, num5, num4)).ToArray();
									LayoutPoolKey layoutPoolKey = MakeLayoutKey(array4);
									if (!_pool.ContainsKey(layoutPoolKey) && CountDefaultInterlocked(array4.Where((Placement q) => _docs[q.StableId].Categories.Contains<string>("FIREARM", StringComparer.Ordinal)).ToArray()) > num3)
									{
										if (!ValidateLayout(_p, array4))
										{
											throw new InvalidOperationException("Default interlock refinement produced invalid geometry.");
										}
										num2++;
										Metrics m = Measure(array4, layoutPoolKey);
										Ranked ranked3 = new Ranked
										{
											Key = layoutPoolKey,
											Q = array4,
											M = m,
											Value = DefaultVisualValue(array4, m)
										};
										if (CompareRank(ranked3, ranked2) < 0)
										{
											ranked2 = ranked3;
										}
									}
								}
								num5++;
								continue;
							}
							num4++;
							break;
						}
					}
				}
				continue;
				end_IL_032a:
				break;
			}
			if (ranked2 == ranked)
			{
				break;
			}
			Add(ranked2.Q, "default:bounded-interlock-refine", ranked2.Key);
			if (num > 6000 || num2 >= 64)
			{
				break;
			}
		}
	}

	private double DefaultTailDebt(Placement[] placements)
	{
		if (placements.Length == 0)
		{
			return 0.0;
		}
		int last = placements.Max((Placement q) => q.Y);
		Placement[] array = placements.Where((Placement q) => q.Y == last).ToArray();
		if (array.Any((Placement q) => _docs[q.StableId].Categories.Contains<string>("FIREARM", StringComparer.Ordinal)))
		{
			return 0.0;
		}
		double num = ((array.Max((Placement q) => q.X + q.Mask.Width) - array.Min((Placement q) => q.X) <= _p.Width / 2) ? (4.0 * (double)array.Min((Placement q) => q.X) / (double)_p.Width) : 0.0);
		DefaultScoreBoard defaultScoreBoard = ScoreBoard(placements);
		defaultScoreBoard.Ignore(array, value: true);
		int num2;
		for (num2 = 0; defaultScoreBoard.Fits(array, 0, -num2 - 1); num2++)
		{
		}
		defaultScoreBoard.Ignore(array, value: false);
		return num + 0.25 * (double)num2;
	}

	private void RefineDefaultTail()
	{
		if (_pool.Count == 0)
		{
			return;
		}
		Ranked ranked = BestValueThenKey();
		if (ranked.Q.Length == 0)
		{
			return;
		}
		int last = ranked.Q.Max((Placement q) => q.Y);
		Placement[] array = ranked.Q.Where((Placement q) => q.Y == last).ToArray();
		if (array.Any((Placement q) => _docs[q.StableId].Categories.Contains<string>("FIREARM", StringComparer.Ordinal)))
		{
			return;
		}
		int num = array.Min((Placement q) => q.X);
		HashSet<string> ids = array.Select((Placement q) => q.StableId).ToHashSet<string>(StringComparer.Ordinal);
		Placement[] array2 = ranked.Q.Where((Placement q) => !ids.Contains(q.StableId)).ToArray();
		HashSet<Cell> used = CellsIncludingFixed(array2);
		for (int num2 = 0; num2 <= num; num2++)
		{
			if (DefaultFits(array, num2 - num, 0, used))
			{
				int num3 = 0;
				while (DefaultFits(array, num2 - num, num3 - 1, used))
				{
					num3--;
				}
				Placement[] array3 = array2.Concat(Move(array, num2 - num, num3)).ToArray();
				LayoutPoolKey layoutPoolKey = MakeLayoutKey(array3);
				Metrics m = Measure(array3, layoutPoolKey);
				Ranked ranked2 = new Ranked
				{
					Key = layoutPoolKey,
					Q = array3,
					M = m,
					Value = DefaultVisualValue(array3, m)
				};
				if (CompareRank(ranked2, ranked) < 0)
				{
					Add(array3, "default:left-aligned-settled-terminal-band", ranked2.Key);
				}
				break;
			}
		}
	}

	private void RefineDefaultLeftGroups()
	{
		if (_pool.Count == 0 || _p.Items.Any((LayoutItem i) => i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal)))
		{
			return;
		}
		Ranked ranked = BestValueThenKey();
		foreach (string type in ranked.Q.Select(Type).Distinct<string>(StringComparer.Ordinal).OrderBy<string, string>((string t) => t, StringComparer.Ordinal))
		{
			Placement[] array = ranked.Q.Where((Placement i) => Type(i) == type).ToArray();
			Placement[] array2 = ranked.Q.Where((Placement i) => Type(i) != type).ToArray();
			HashSet<Cell> used = CellsIncludingFixed(array2);
			int num = array.Min((Placement i) => i.X);
			for (int num2 = 0; num2 < num; num2++)
			{
				if (DefaultFits(array, num2 - num, 0, used))
				{
					Placement[] array3 = array2.Concat(Move(array, num2 - num, 0)).ToArray();
					LayoutPoolKey layoutPoolKey = MakeLayoutKey(array3);
					Metrics m = Measure(array3, layoutPoolKey);
					Ranked ranked2 = new Ranked
					{
						Key = layoutPoolKey,
						Q = array3,
						M = m,
						Value = DefaultVisualValue(array3, m)
					};
					if (CompareRank(ranked2, ranked) < 0)
					{
						Add(array3, "default:whole-type-left-settle", ranked2.Key);
						ranked = ranked2;
					}
					break;
				}
			}
		}
	}

	private void RefineDefaultBandOrder()
	{
		if (_pool.Count == 0 || _p.Fixed.Count != 0 || _p.Items.Any((LayoutItem i) => i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal)))
		{
			return;
		}
		Ranked ranked = BestValueThenKey();
		if (ranked.Q.Length < 2)
		{
			return;
		}
		int num = ranked.Q.Max((Placement q) => q.Y + q.Mask.Height);
		List<int> list = new List<int> { 0 };
		int y;
		for (y = 1; y < num; y++)
		{
			if (!ranked.Q.Any((Placement q) => q.Y < y && q.Y + q.Mask.Height > y) && !ranked.Q.GroupBy<Placement, string>(Type, StringComparer.Ordinal).Any((IGrouping<string, Placement> g) => g.Any((Placement q) => q.Y < y) && g.Any((Placement q) => q.Y >= y)))
			{
				list.Add(y);
			}
		}
		list.Add(num);
		for (int num2 = 0; num2 + 2 < list.Count; num2++)
		{
			int top = list[num2];
			int middle = list[num2 + 1];
			int end = list[num2 + 2];
			Placement[] array = ranked.Q.Where((Placement q) => q.Y >= top && q.Y < middle).ToArray();
			Placement[] array2 = ranked.Q.Where((Placement q) => q.Y >= middle && q.Y < end).ToArray();
			if (array.Length == 0 || array2.Length == 0)
			{
				continue;
			}
			double num3 = (double)array.Sum((Placement q) => q.Mask.Area) / (double)(middle - top);
			if (!((double)array2.Sum((Placement q) => q.Mask.Area) / (double)(end - middle) <= num3))
			{
				Placement[] array3 = Move(array, 0, end - middle).Concat(Move(array2, 0, top - middle)).ToArray();
				Placement[] array4 = ranked.Q.Where((Placement q) => q.Y < top || q.Y >= end).ToArray();
				if (DefaultFits(array3, 0, 0, Cells(array4)))
				{
					Add(array4.Concat(array3), "default:complete-dense-band-first");
				}
			}
		}
	}

	private void DefaultGunRepairSeeds()
	{
		DefaultGunRepairSeeds(default(CancellationToken));
	}

	private void DefaultGunRepairSeeds(CancellationToken cancellation)
	{
		if (_pool.Count == 0)
		{
			return;
		}
		Ranked ranked = BestValueThenKey();
		LayoutItem[] guns = _p.Items.Where((LayoutItem i) => i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal)).ToArray();
		if (guns.Length < 2)
		{
			return;
		}
		Placement[] guns2 = ranked.Q.Where((Placement q) => _docs[q.StableId].Categories.Contains<string>("FIREARM", StringComparer.Ordinal)).ToArray();
		if (CountDefaultInterlocked(guns2) == guns.Length)
		{
			return;
		}
		LayoutItem[] array = _p.Items.Where((LayoutItem i) => !i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal)).ToArray();
		List<Template> list = new List<Template>();
		bool flag = false;
		foreach (IGrouping<string, LayoutItem> item in guns.GroupBy<LayoutItem, string>(ShapeKey, StringComparer.Ordinal).OrderBy<IGrouping<string, LayoutItem>, string>((IGrouping<string, LayoutItem> g) => g.Key, StringComparer.Ordinal))
		{
			List<LayoutItem[]> list2 = new List<LayoutItem[]>();
			List<LayoutItem> list3 = new List<LayoutItem>();
			foreach (IGrouping<string, LayoutItem> item2 in item.GroupBy<LayoutItem, string>((LayoutItem i) => i.ItemId, StringComparer.Ordinal).OrderBy<IGrouping<string, LayoutItem>, string>((IGrouping<string, LayoutItem> g) => g.Key, StringComparer.Ordinal))
			{
				LayoutItem[] array2 = item2.OrderBy<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal).ToArray();
				int num = array2.Length - array2.Length % 2;
				for (int num2 = 0; num2 < num; num2 += 2)
				{
					list2.Add(array2.Skip(num2).Take(2).ToArray());
				}
				if (num < array2.Length)
				{
					list3.Add(array2[^1]);
				}
			}
			for (int num3 = 0; num3 < list3.Count; num3 += 2)
			{
				list2.Add(list3.Skip(num3).Take(2).ToArray());
			}
			foreach (LayoutItem[] item3 in list2)
			{
				cancellation.ThrowIfCancellationRequested();
				List<Template> list4 = InterlockRows(item3);
				if (list4.Count == 0)
				{
					flag = true;
					break;
				}
				Template template = null;
				string text = null;
				foreach (Template item4 in list4)
				{
					int num4 = ((template == null) ? (-1) : (item4.Width * item4.Height).CompareTo(template.Width * template.Height));
					string text2 = null;
					if (num4 == 0)
					{
						num4 = item4.Width.CompareTo(template.Width);
					}
					if (num4 == 0)
					{
						num4 = StringComparer.Ordinal.Compare(text2 = PoolKey(item4.Items), text ?? (text = PoolKey(template.Items)));
					}
					if (num4 < 0)
					{
						template = item4;
						text = text2;
					}
				}
				list.Add(template);
			}
			if (flag)
			{
				break;
			}
		}
		if (flag)
		{
			return;
		}
		string[] incomingIds = array.Select((LayoutItem i) => i.StableId).ToArray();
		Dictionary<string, LayoutResult> dictionary = new Dictionary<string, LayoutResult>(StringComparer.Ordinal);
		Dictionary<BigInteger, RefillPrefix> dictionary2 = new Dictionary<BigInteger, RefillPrefix>();
		int num5 = 0;
		Native34Solver previous = null;
		Dictionary<Template, Lazy<string>> orderKeys = new Dictionary<Template, Lazy<string>>(ManagedReferenceComparer<Template>.Instance);
		Comparer<Lazy<string>> comparer = Comparer<Lazy<string>>.Create((Lazy<string> a, Lazy<string> b) => StringComparer.Ordinal.Compare(a.Value, b.Value));
		int num6 = 0;
		bool[] array3 = new bool[2] { false, true };
		foreach (bool shortFirst in array3)
		{
			bool[] array4 = new bool[2] { false, true };
			foreach (bool singlesLast in array4)
			{
				bool[] array5 = new bool[2] { false, true };
				foreach (bool typeCountFirst in array5)
				{
					int[] array6 = new int[3] { 0, 1, 3 };
					foreach (int num11 in array6)
					{
						cancellation.ThrowIfCancellationRequested();
						StartupLimits startupLimits = _startupLimits;
						if (startupLimits != null && startupLimits.Nodes(rect: false) == 0)
						{
							return;
						}
						num6++;
						flag = false;
						List<Placement> list5 = new List<Placement>();
						ulong[] board = PlacementProbeBoard(_p.Fixed);
						foreach (Template item5 in (from t in list
							orderby singlesLast && t.Items.Length == 1, (!shortFirst) ? (-t.Height) : t.Height, typeCountFirst ? guns.Count((LayoutItem i) => i.ItemId == Type(t.Items[0])) : 0 descending
							select t).ThenBy<Template, string>((Template t) => Type(t.Items[0]), StringComparer.Ordinal).ThenBy<Template, Lazy<string>>(BlockKey, comparer))
						{
							RefillWordMask mask = PlacementProbeMask(item5);
							bool flag2 = false;
							for (int num12 = 0; num12 + item5.Height <= _p.Height; num12++)
							{
								if (flag2)
								{
									break;
								}
								for (int num13 = 0; num13 + item5.Width <= _p.Width - num11; num13++)
								{
									if (PlacementProbeFits(board, mask, num13, num12))
									{
										Placement[] array7 = Move(item5.Items, num13, num12);
										list5.AddRange(array7);
										MarkProbeItems(board, array7);
										flag2 = true;
										break;
									}
								}
							}
							if (!flag2)
							{
								flag = true;
								break;
							}
						}
						if (flag || CountDefaultInterlocked(list5.ToArray()) < CountDefaultInterlocked(guns2))
						{
							continue;
						}
						if (array.Length == 0)
						{
							Add(list5, "default:gun-blocks:" + num6);
							continue;
						}
						string key = PoolKey(list5) + "\u001e" + string.Join("\u001f", list5.Select((Placement q) => q.StableId));
						if (!dictionary.TryGetValue(key, out var value))
						{
							LayoutProblem union = new LayoutProblem
							{
								Width = _p.Width,
								Height = _p.Height,
								Usable = _p.Usable,
								Fixed = _p.Fixed.Concat(list5).ToArray(),
								Items = array,
								CategoryOrder = _p.CategoryOrder
							};
							Native34Solver native34Solver = new Native34Solver
							{
								_runtimeTarget = _runtimeTarget,
								_wordRefill = true,
								_startupLimits = _startupLimits,
								_borrowOwnedSnapshot = _reuseOwnedChildSnapshots,
								_deferMaterializationEnabled = _deferMaterializationEnabled,
								_resultOnlyChild = _resultOnlyRefillsEnabled,
								_reuseWordComparer = _reuseWordComparer
							};
							using SearchSession session = native34Solver.CreateInsertionSession(union, Array.Empty<Placement>(), incomingIds);
							native34Solver.ReuseRefillTemplates(previous);
							byte[] array8 = new byte[(_p.Width * _p.Height + 7) / 8];
							foreach (Placement item6 in list5)
							{
								foreach (Cell cell in item6.Mask.Cells)
								{
									int num14 = (item6.Y + cell.Y) * _p.Width + item6.X + cell.X;
									array8[num14 >> 3] |= (byte)(1 << (num14 & 7));
								}
							}
							BigInteger key2 = new BigInteger(array8, isUnsigned: true);
							if (dictionary2.TryGetValue(key2, out var value2))
							{
								value = native34Solver.ReplayRefillPrefix(value2);
							}
							else
							{
								SearchProgress searchProgress = AdvanceRefill(session, 200000, rectangular: false, cancellation);
								_lastNodes += (int)searchProgress.NewNodes;
								value = searchProgress.Result;
								RefillPrefix refillPrefix = native34Solver.CaptureRefillPrefix(searchProgress, 32768 - num5);
								if (refillPrefix != null)
								{
									dictionary2.Add(key2, refillPrefix);
									num5 += refillPrefix.References;
								}
							}
							previous = native34Solver;
							dictionary.Add(key, value);
						}
						if (value.Complete)
						{
							Add(list5.Concat(value.Placements), "default:gun-blocks-refill:" + num6);
						}
					}
				}
			}
		}
		Lazy<string> BlockKey(Template t)
		{
			if (!orderKeys.TryGetValue(t, out Lazy<string> value3))
			{
				value3 = (orderKeys[t] = new Lazy<string>(() => PoolKey(t.Items)));
			}
			return value3;
		}
	}

	private void DefaultRectangularRecovery()
	{
		DefaultRectangularRecovery(default(CancellationToken));
	}

	private void DefaultRectangularRecovery(CancellationToken cancellation)
	{
		if (_pool.Count != 0)
		{
			return;
		}
		foreach (IGrouping<string, LayoutItem> item in (from g in (from i in _p.Items
				where !i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal) && Anchor(i) && i.Orientations.Count == 1
				where i.Orientations[0].Mask.Area == i.Orientations[0].Mask.Width * i.Orientations[0].Mask.Height && i.Orientations[0].Mask.Height % 2 == 1
				select i).GroupBy<LayoutItem, string>((LayoutItem i) => i.Orientations[0].Mask.Signature, StringComparer.Ordinal)
			where g.Count() > 1 && g.Count() <= 8
			select g).OrderBy<IGrouping<string, LayoutItem>, string>((IGrouping<string, LayoutItem> g) => g.Key, StringComparer.Ordinal).Take(2))
		{
			LayoutItem[] array = item.OrderBy<LayoutItem, string>((LayoutItem i) => i.ItemId, StringComparer.Ordinal).ThenBy<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal).ToArray();
			HashSet<string> ids = array.Select((LayoutItem i) => i.StableId).ToHashSet<string>(StringComparer.Ordinal);
			LayoutItem[] array2 = _p.Items.Where((LayoutItem i) => !ids.Contains(i.StableId)).ToArray();
			foreach (int per in Enumerable.Range(1, array.Length))
			{
				ShapeMask mask = array[0].Orientations[0].Mask;
				foreach (int left in new int[2]
				{
					0,
					_p.Width - Math.Min(per, array.Length) * mask.Width
				}.Distinct())
				{
					cancellation.ThrowIfCancellationRequested();
					StartupLimits startupLimits = _startupLimits;
					if (startupLimits != null && startupLimits.Nodes(rect: true) == 0)
					{
						return;
					}
					Placement[] array3 = array.Select((LayoutItem i, int k) => At(i, left + k % per * mask.Width, k / per * mask.Height, i.Orientations[0])).ToArray();
					if (!DefaultFits(array3, 0, 0, Cells(_p.Fixed)))
					{
						continue;
					}
					if (array2.Length == 0)
					{
						Add(array3, "default:vertical-anchors");
						continue;
					}
					LayoutProblem union = new LayoutProblem
					{
						Width = _p.Width,
						Height = _p.Height,
						Usable = _p.Usable,
						Fixed = _p.Fixed.Concat(array3).ToArray(),
						Items = array2,
						CategoryOrder = _p.CategoryOrder
					};
					using SearchSession session = new Native34Solver
					{
						_runtimeTarget = _runtimeTarget,
						_wordRefill = true,
						_startupLimits = _startupLimits,
						_borrowOwnedSnapshot = _reuseOwnedChildSnapshots,
						_deferMaterializationEnabled = _deferMaterializationEnabled,
						_resultOnlyChild = _resultOnlyRefillsEnabled,
						_reuseWordComparer = _reuseWordComparer
					}.CreateInsertionSession(union, Array.Empty<Placement>(), array2.Select((LayoutItem i) => i.StableId).ToArray());
					SearchProgress searchProgress = AdvanceRefill(session, 250000, rectangular: true, cancellation);
					_lastNodes += (int)searchProgress.NewNodes;
					LayoutResult result = searchProgress.Result;
					if (result.Complete)
					{
						Add(array3.Concat(result.Placements), "default:vertical-anchors-refill:" + per + ":" + left);
					}
				}
			}
		}
	}

	private void DefaultUniformRows()
	{
		if (_p.Fixed.Count != 0 || _usableCount != _p.Width * _p.Height || _p.Items.Count == 0 || _p.Items.Any((LayoutItem i) => i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal) || i.Orientations.Count != 1))
		{
			return;
		}
		ShapeMask shape = _p.Items[0].Orientations[0].Mask;
		if (shape.Area != shape.Width * shape.Height || _p.Items.Any((LayoutItem i) => i.Orientations[0].Mask.Signature != shape.Signature))
		{
			return;
		}
		IGrouping<string, LayoutItem>[] array = (from g in _p.Items.GroupBy<LayoutItem, string>(Type, StringComparer.Ordinal)
			orderby g.Count() descending
			select g).ThenBy<IGrouping<string, LayoutItem>, string>((IGrouping<string, LayoutItem> g) => g.Key, StringComparer.Ordinal).ToArray();
		int per = _p.Width / shape.Width;
		if (per == 0 || array.Sum((IGrouping<string, LayoutItem> g) => (g.Count() + per - 1) / per) * shape.Height > _p.Height)
		{
			return;
		}
		int num = 0;
		List<Placement> list = new List<Placement>();
		IGrouping<string, LayoutItem>[] array2 = array;
		for (int num2 = 0; num2 < array2.Length; num2++)
		{
			LayoutItem[] array3 = array2[num2].OrderBy<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal).ToArray();
			for (int num3 = 0; num3 < array3.Length; num3++)
			{
				list.Add(At(array3[num3], num3 % per * shape.Width, num + num3 / per * shape.Height, array3[num3].Orientations[0]));
			}
			num += (array3.Length + per - 1) / per * shape.Height;
		}
		if (DefaultFits(list.ToArray(), 0, 0, new HashSet<Cell>()))
		{
			Add(list, "default:separate-uniform-type-rows");
		}
	}

	private double DefaultUniformMixDebt(Placement[] q)
	{
		if (_p.Fixed.Count != 0 || _usableCount != _p.Width * _p.Height || q.Length == 0)
		{
			return 0.0;
		}
		bool valueOrDefault = _uniformMixEligible == true;
		if (!_uniformMixEligible.HasValue)
		{
			valueOrDefault = !_p.Items.Any((LayoutItem i) => i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal) || i.Orientations.Count != 1);
			_uniformMixEligible = valueOrDefault;
		}
		if (!_uniformMixEligible.Value)
		{
			return 0.0;
		}
		if (q.Length != _p.Items.Count)
		{
			return DefaultUniformMixDebtOriginal(q);
		}
		DefaultVisualWorkspace? obj = _defaultVisualWorkspace ?? (_defaultVisualWorkspace = new DefaultVisualWorkspace(this));
		obj.Prepare(q);
		return obj.UniformMixDebt();
	}

	private double DefaultUniformMixDebtOriginal(Placement[] q)
	{
		if (_p.Fixed.Count != 0 || _usableCount != _p.Width * _p.Height || q.Length == 0 || _p.Items.Any((LayoutItem i) => i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal) || i.Orientations.Count != 1))
		{
			return 0.0;
		}
		ShapeMask shape = q[0].Mask;
		if (shape.Area != shape.Width * shape.Height || q.Any((Placement i) => i.Mask.Signature != shape.Signature))
		{
			return 0.0;
		}
		int per = _p.Width / shape.Width;
		if (q.GroupBy<Placement, string>(Type, StringComparer.Ordinal).Sum((IGrouping<string, Placement> g) => (g.Count() + per - 1) / per) * shape.Height > _p.Height)
		{
			return 0.0;
		}
		return 5.0 * (double)(from a in q
			group a by a.Y).Sum((IGrouping<int, Placement> g) => Math.Max(0, g.Select(Type).Distinct<string>(StringComparer.Ordinal).Count() - 1));
	}

	private static int LayoutHeight(IReadOnlyList<Placement> q)
	{
		if (q.Count != 0)
		{
			return q.Max((Placement p) => p.Y + p.Mask.Height);
		}
		return 0;
	}

	private static bool CompactReferencePass(SpaceGateCounts old, SpaceGateCounts next, int width, bool local)
	{
		int num = old.Height - next.Height;
		int num2 = next.B - old.B;
		int num3 = next.Enclosed - old.Enclosed;
		if (num < 0)
		{
			return false;
		}
		if (num > 0)
		{
			long num4 = (long)width * (long)num;
			if (2L * (long)num2 <= num4)
			{
				return 2L * (long)num3 <= num4;
			}
			return false;
		}
		if (local && num2 <= 0 && num3 <= 0)
		{
			if (num2 >= 0)
			{
				return num3 < 0;
			}
			return true;
		}
		return false;
	}

	private static int RowTailSpace(LayoutProblem p, IReadOnlyList<Placement> q)
	{
		int[] array = new int[p.Height];
		Array.Fill(array, -1);
		int num = 0;
		int num2 = 0;
		foreach (Placement item in q)
		{
			int num3 = item.Y + item.Mask.Height;
			if (num3 > num)
			{
				num = num3;
				num2 = item.Y;
			}
			else if (num3 == num)
			{
				num2 = Math.Min(num2, item.Y);
			}
			Cell[] rawCells = item.Mask.RawCells;
			for (int i = 0; i < rawCells.Length; i++)
			{
				Cell cell = rawCells[i];
				array[item.Y + cell.Y] = Math.Max(array[item.Y + cell.Y], item.X + cell.X);
			}
		}
		int num4 = 0;
		for (int j = 0; j < num2; j++)
		{
			for (int k = array[j] + 1; k < p.Width; k++)
			{
				if (p.Usable[k, j])
				{
					num4++;
				}
			}
		}
		return num4;
	}

	private RowCounts BandCounts(Placement[] q, SpaceGateCounts m)
	{
		return new RowCounts(m.Height, RowTailSpace(_p, q), m.B, m.Enclosed, m.Unlock, m.Floating);
	}

	private RowLayout? GetRowLayout(SpaceGateBoard board, int cap, int unlock, CancellationToken token)
	{
		Dictionary<(int, int), RowLayout> rows = _compactClick.Memo.Rows;
		(int, int) key = (cap, unlock);
		if (rows.TryGetValue(key, out var value))
		{
			return value;
		}
		RowLayout rowLayout = SolveRows(board, cap, unlock, token);
		rows.Add(key, rowLayout);
		return rowLayout;
	}

	private RowLayout? SolveRows(SpaceGateBoard board, int cap, int unlock, CancellationToken token)
	{
		if (_p.Items.Count == 0 || _p.Width > 63 || _p.Height > 63 || board.Types.Length > 63)
		{
			return null;
		}
		Item[] items = _p.Items.Select((LayoutItem i) => new Item(i.StableId, Type(i), i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal), i.Orientations.Select((Orientation o) => new Pose(o.GameOrientation, o.Mask.RawCells.Select((Cell c) => new int[2] { c.X, c.Y }).ToArray())).ToArray())).ToArray();
		List<int[]> list = new List<int[]>();
		for (int num = 0; num < _p.Height; num++)
		{
			for (int num2 = 0; num2 < _p.Width; num2++)
			{
				if (!_p.Usable[num2, num])
				{
					list.Add(new int[2] { num2, num });
				}
			}
		}
		Winner winner = new Search(new Input(_p.Width, _p.Height, cap, unlock, list.ToArray(), items), 127000, token).Run();
		if (winner == null)
		{
			return null;
		}
		Placement[] q = winner.Pins.Select((Pin z) => At(_p.Items[z.Id], z.X, z.Y, _p.Items[z.Id].Orientations[z.Pose])).OrderBy<Placement, string>((Placement p) => p.StableId, StringComparer.Ordinal).ToArray();
		if (!ValidateLayout(_p, q))
		{
			throw new InvalidOperationException("Invalid row-band witness.");
		}
		SpaceGateCounts spaceGateCounts = MeasureSpaceGate(board, q);
		RowCounts rowCounts = BandCounts(q, spaceGateCounts);
		if (rowCounts.H <= cap)
		{
			int h = rowCounts.H;
			int f = rowCounts.F;
			int enclosed = rowCounts.Enclosed;
			int unlock2 = rowCounts.Unlock;
			int h2 = winner.H;
			int f2 = winner.F;
			int enclosed2 = winner.Enclosed;
			int unlock3 = winner.Unlock;
			if (h == h2 && f == f2 && enclosed == enclosed2 && unlock2 == unlock3)
			{
				return new RowLayout(q, rowCounts, spaceGateCounts.Components.All((int n) => n == 1));
			}
		}
		throw new InvalidOperationException("Row-band metrics differ from engine verification.");
	}

	private Placement[] ChooseFinalRows(Placement[] r, CancellationToken token)
	{
		SpaceGateBoard spaceGateBoard = _spaceGateBoard;
		RowCounts rowCounts = BandCounts(r, MeasureSpaceGate(spaceGateBoard, r));
		token.ThrowIfCancellationRequested();
		RowLayout rowLayout = GetRowLayout(spaceGateBoard, rowCounts.H, rowCounts.Unlock, token);
		if (rowLayout == null)
		{
			return r;
		}
		RowCounts counts = rowLayout.Counts;
		if (counts.H > rowCounts.H || counts.F >= rowCounts.F || counts.Enclosed > rowCounts.Enclosed || counts.Big > rowCounts.Big || !rowLayout.WholeGroups || counts.Unlock > rowCounts.Unlock || counts.Floating != 0)
		{
			return r;
		}
		return rowLayout.Q;
	}

	private bool CompactLayoutValid(Placement[] q)
	{
		if (!_runtimeTarget || _p.Fixed.Count != 0)
		{
			return ValidateLayout(_p, q);
		}
		return (_candidateValidation ?? (_candidateValidation = new CandidateValidationWorkspace(_p))).Validate(q);
	}

	private static bool UnsignedRankText(LayoutProblem p)
	{
		foreach (LayoutItem item in p.Items)
		{
			if (item.OriginalMask != null && item.OriginalOrientation < 0)
			{
				return false;
			}
			foreach (Orientation orientation in item.Orientations)
			{
				if (orientation.GameOrientation < 0)
				{
					return false;
				}
			}
		}
		return true;
	}

	private static int ExistingRankText(Placement[] q, List<Ranked> ranks, bool exactPoolText)
	{
		if (exactPoolText && ranks.Count != 0)
		{
			string x = Key(q);
			for (int i = 0; i < ranks.Count; i++)
			{
				if (StringComparer.Ordinal.Equals(x, ranks[i].Key))
				{
					return i + 1;
				}
			}
		}
		else
		{
			for (int j = 0; j < ranks.Count; j++)
			{
				if (SameLayout(q, ranks[j].Q))
				{
					return j + 1;
				}
			}
		}
		return int.MaxValue;
	}

	private Placement[] FilterKnownGuns(Placement[] q)
	{
		if (!UseMonoFastPaths || q.Length != _p.Items.Count)
		{
			return Original();
		}
		HashSet<string> hashSet = _monoGunIds;
		if (hashSet == null)
		{
			hashSet = new HashSet<string>(StringComparer.Ordinal);
			foreach (LayoutItem item in _p.Items)
			{
				if (item.Categories.Contains<string>("FIREARM", StringComparer.Ordinal))
				{
					hashSet.Add(item.StableId);
				}
			}
			_monoGunIds = hashSet;
		}
		if (hashSet.Count == 0)
		{
			return Array.Empty<Placement>();
		}
		Placement[] array = new Placement[hashSet.Count];
		int num = 0;
		for (int i = 0; i < q.Length; i++)
		{
			if (hashSet.Contains(q[i].StableId))
			{
				if (num == array.Length)
				{
					return Original();
				}
				array[num++] = q[i];
			}
		}
		if (num != array.Length)
		{
			return Original();
		}
		return array;
		Placement[] Original()
		{
			return q.Where((Placement a) => _docs[a.StableId].Categories.Contains<string>("FIREARM", StringComparer.Ordinal)).ToArray();
		}
	}

	private static IEnumerable<Cell> OrderedCells(IReadOnlyList<Placement> q)
	{
		for (int i = 0; i < q.Count; i++)
		{
			Placement a = q[i];
			Cell[] raw = a.Mask.RawCells;
			for (int j = 0; j < raw.Length; j++)
			{
				yield return new Cell(a.X + raw[j].X, a.Y + raw[j].Y);
			}
		}
	}

	private HashSet<Cell> Cells(IEnumerable<Placement> q)
	{
		if (UseMonoFastPaths && (q is Placement[] || (q is List<Placement> list && list.GetType() == typeof(List<Placement>))))
		{
			return OrderedCells((IReadOnlyList<Placement>)q).ToHashSet();
		}
		return CellsOriginal(q);
	}

	private HashSet<Cell> CellsIncludingFixed(Placement[] q)
	{
		if (!UseMonoFastPaths)
		{
			return CellsOriginal(_p.Fixed.Concat(q));
		}
		return Cells(q);
	}

	private static bool TryExactArrayKey(Placement[] q, out string key)
	{
		key = "";
		if (q.Length == 0)
		{
			return true;
		}
		if (q.Length > 2048)
		{
			return false;
		}
		long num = (long)q.Length - 1L;
		string text = null;
		foreach (Placement placement in q)
		{
			if (placement.StableId == null || placement.Mask == null || (uint)placement.X >= 100u || (uint)placement.Y >= 100u || (uint)placement.GameOrientation >= 100u || (text != null && StringComparer.Ordinal.Compare(text, placement.StableId) > 0))
			{
				return false;
			}
			text = placement.StableId;
			num += (long)placement.StableId.Length + (long)placement.Mask.Signature.Length + 7 + ((placement.X >= 10) ? 1 : 0) + ((placement.Y >= 10) ? 1 : 0) + ((placement.GameOrientation >= 10) ? 1 : 0);
			if (num > 131072)
			{
				return false;
			}
		}
		key = string.Create((int)num, q, delegate(Span<char> chars, Placement[] items)
		{
			int num2 = 0;
			for (int j = 0; j < items.Length; j++)
			{
				Placement placement2 = items[j];
				if (j != 0)
				{
					chars[num2++] = '|';
				}
				ReadOnlySpan<char> readOnlySpan = placement2.StableId.AsSpan();
				ref Span<char> reference = ref chars;
				int num3 = num2;
				readOnlySpan.CopyTo(reference.Slice(num3, reference.Length - num3));
				num2 += placement2.StableId.Length;
				chars[num2++] = '@';
				WriteSmallNumber(chars, ref num2, placement2.X);
				chars[num2++] = ',';
				WriteSmallNumber(chars, ref num2, placement2.Y);
				chars[num2++] = ',';
				WriteSmallNumber(chars, ref num2, placement2.GameOrientation);
				chars[num2++] = ':';
				string signature = placement2.Mask.Signature;
				readOnlySpan = signature.AsSpan();
				reference = ref chars;
				num3 = num2;
				readOnlySpan.CopyTo(reference.Slice(num3, reference.Length - num3));
				num2 += signature.Length;
			}
		});
		return true;
	}

	private static void WriteSmallNumber(Span<char> chars, ref int offset, int n)
	{
		if (n >= 10)
		{
			chars[offset++] = (char)(48 + n / 10);
		}
		chars[offset++] = (char)(48 + n % 10);
	}

	private static bool TryBoundedPack(Placement[] q, int width, int height, out BigInteger bits, out Cell first)
	{
		bits = default(BigInteger);
		first = default(Cell);
		if (width < 1 || height < 1 || (long)width * (long)height > 1024)
		{
			return false;
		}
		Span<byte> span = stackalloc byte[(width * height + 7) / 8];
		span.Clear();
		int num = int.MaxValue;
		int num2 = 0;
		foreach (Placement placement in q)
		{
			Cell[] rawCells = placement.Mask.RawCells;
			for (int j = 0; j < rawCells.Length; j++)
			{
				Cell cell = rawCells[j];
				int num3 = placement.X + cell.X;
				int num4 = placement.Y + cell.Y;
				if ((uint)num3 >= (uint)width || (uint)num4 >= (uint)height)
				{
					return false;
				}
				int num5 = num4 * width + num3;
				span[num5 >> 3] |= (byte)(1 << (num5 & 7));
				if (num5 < num)
				{
					num = num5;
					first = new Cell(num3, num4);
				}
				if (num5 > num2)
				{
					num2 = num5;
				}
			}
		}
		if (num == int.MaxValue)
		{
			return false;
		}
		bits = new BigInteger(span.Slice(0, (num2 >> 3) + 1), isUnsigned: true);
		return true;
	}

	private DefaultScoreBoard ScoreBoard(Placement[] q)
	{
		DefaultScoreBoard defaultScoreBoard = _defaultScoreBoard;
		if (defaultScoreBoard == null || defaultScoreBoard.Problem != _p)
		{
			defaultScoreBoard = (_defaultScoreBoard = new DefaultScoreBoard(_p));
		}
		defaultScoreBoard.Prepare(q);
		return defaultScoreBoard;
	}

	private double ObstaclePreference(DefaultScoreBoard board, (int Free, int Square, int Wide) free, int middle)
	{
		return 9.0 * (double)(board.LeadingSegmentGaps() + middle) / (double)Math.Max(1, _usableCount - _fixedArea) - 0.55 * (double)Math.Clamp(free.Square - 1, 0, 5) - 0.45 * (double)free.Wide / (double)Math.Max(1, free.Free);
	}

	private Ranked SelectSpaceCandidate(List<Ranked> ranks, Ranked first, CancellationToken cancellation, out SpaceGateCounts after)
	{
		if (_spaceGateBoard == null || _spaceGateBoard.Problem != _p)
		{
			_spaceGateBoard = new SpaceGateBoard(_p);
		}
		SpaceGateBoard spaceGateBoard = _spaceGateBoard;
		SpaceGateCounts spaceGateCounts = (after = MeasureSpaceGate(spaceGateBoard, first.Q));
		if (spaceGateCounts.A != 0 || spaceGateCounts.B != 0 || spaceGateCounts.Enclosed != 0)
		{
			for (int i = 1; i < ranks.Count; i++)
			{
				cancellation.ThrowIfCancellationRequested();
				SpaceGateCounts spaceGateCounts2 = MeasureSpaceGate(spaceGateBoard, ranks[i].Q);
				if ((spaceGateCounts2.A != spaceGateCounts.A || spaceGateCounts2.B != spaceGateCounts.B || (i < 5 && SufficientEnclosedGain(spaceGateCounts, spaceGateCounts2))) && SpaceGateBoard.Passes(spaceGateCounts, spaceGateCounts2, enclosedGain: true))
				{
					after = spaceGateCounts2;
					return ranks[i];
				}
			}
		}
		return first;
	}

	private static bool SufficientEnclosedGain(SpaceGateCounts a, SpaceGateCounts b)
	{
		if (a.Enclosed - b.Enclosed < 2)
		{
			return a.Height - b.Height >= 1;
		}
		return true;
	}

	private SpaceGateCounts MeasureSpaceGate(SpaceGateBoard board, Placement[] q, bool detailed = true, bool restoreBoard = false)
	{
		Dictionary<(Placement[], bool), SpaceGateCounts> dictionary = _compactClick?.Counts;
		if (dictionary != null && !restoreBoard)
		{
			if (dictionary.TryGetValue((q, detailed), out var value))
			{
				return value;
			}
			if (!detailed && dictionary.TryGetValue((q, true), out value))
			{
				SpaceGateCounts spaceGateCounts = value with
				{
					B = 0,
					Enclosed = 0
				};
				if (dictionary.Count < 1024)
				{
					dictionary[(q, false)] = spaceGateCounts;
				}
				return spaceGateCounts;
			}
		}
		Placement[] array = FilterKnownGuns(q);
		SpaceGateCounts spaceGateCounts2 = board.Measure(q, array.Length - CountDefaultInterlocked(array), detailed);
		if (dictionary != null && (dictionary.Count < 1024 || dictionary.ContainsKey((q, detailed))))
		{
			dictionary[(q, detailed)] = spaceGateCounts2;
		}
		return spaceGateCounts2;
	}

	private Placement[] SelectWholeColumn(Placement[] original, SpaceGateCounts baseline, CancellationToken cancellation, out SpaceGateCounts? selectedCounts)
	{
		SpaceGateBoard spaceGateBoard = _spaceGateBoard;
		WholeColumnPlan[] source = PlanWholeColumns(spaceGateBoard, original, cancellation);
		int num = 0;
		WholeColumnPick wholeColumnPick = null;
		foreach (WholeColumnPlan plan in source.Take(4))
		{
			cancellation.ThrowIfCancellationRequested();
			int ordinal = num++;
			LayoutItem[] array = _p.Items.Where((LayoutItem i) => Type(i) != plan.ItemId).ToArray();
			IReadOnlyList<Placement> first = Array.Empty<Placement>();
			if (array.Length != 0)
			{
				Placement[] array2 = SolveColumnRemainder(plan, null, array, cancellation)?.Q;
				if (array2 == null)
				{
					continue;
				}
				first = array2;
			}
			Placement[] array3 = first.Concat(plan.Pins).OrderBy<Placement, string>((Placement p) => p.StableId, StringComparer.Ordinal).ToArray();
			if (!ValidateLayout(_p, array3))
			{
				throw new InvalidOperationException("Invalid whole-column candidate.");
			}
			SpaceGateCounts spaceGateCounts = MeasureSpaceGate(spaceGateBoard, array3);
			if (SpaceGateBoard.Passes(baseline, spaceGateCounts) && spaceGateCounts.Edge < baseline.Edge)
			{
				WholeColumnPick wholeColumnPick2 = new WholeColumnPick(array3, spaceGateCounts, DefaultVisualValue(array3, Measure(array3)), ordinal);
				if (spaceGateCounts.A == 0 && spaceGateCounts.B == 0)
				{
					wholeColumnPick = wholeColumnPick2;
					break;
				}
				if (wholeColumnPick == null || wholeColumnPick2.Key.CompareTo(wholeColumnPick.Key) < 0)
				{
					wholeColumnPick = wholeColumnPick2;
				}
			}
		}
		selectedCounts = wholeColumnPick?.Counts;
		return wholeColumnPick?.Q ?? original;
	}

	private WholeColumnPlan[] PlanWholeColumns(SpaceGateBoard board, Placement[] original, CancellationToken cancellation)
	{
		int x = _p.Width - 1;
		List<(int Start, int Length)> source = board.StrictRightStrips(original);
		Dictionary<string, Placement> positions = original.ToDictionary<Placement, string>((Placement q) => q.StableId, StringComparer.Ordinal);
		List<WholeColumnPlan> list = new List<WholeColumnPlan>();
		foreach (IGrouping<string, LayoutItem> item2 in _p.Items.GroupBy<LayoutItem, string>(Type, StringComparer.Ordinal))
		{
			cancellation.ThrowIfCancellationRequested();
			(LayoutItem, Orientation)[] array = (from i in (from i in item2
					orderby positions[i.StableId].Y, positions[i.StableId].X
					select i).ThenBy<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal)
				select (Item: i, Direction: i.Orientations.FirstOrDefault((Orientation o) => o.GameOrientation == 0))).ToArray();
			if (array.Any(delegate((LayoutItem Item, Orientation Direction) m)
			{
				Orientation item = m.Direction;
				return (object)item == null || item.Mask.Width != 1 || m.Item.Categories.Contains<string>("FIREARM", StringComparer.Ordinal);
			}))
			{
				continue;
			}
			long height = ((IEnumerable<(LayoutItem, Orientation)>)array).Sum((Func<(LayoutItem, Orientation), long>)(((LayoutItem Item, Orientation Direction) m) => m.Direction.Mask.Height));
			foreach (var item3 in from s in source
				orderby Math.Abs(height - s.Length), s.Start
				select s)
			{
				if (height <= _p.Height - item3.Item1)
				{
					List<Placement> list2 = new List<Placement>();
					int num = item3.Item1;
					(LayoutItem, Orientation)[] array2 = array;
					for (int num2 = 0; num2 < array2.Length; num2++)
					{
						(LayoutItem, Orientation) tuple = array2[num2];
						list2.Add(At(tuple.Item1, x, num, tuple.Item2));
						num += tuple.Item2.Mask.Height;
					}
					if (!Cells(list2).Any((Cell c) => !_p.Usable[c.X, c.Y]))
					{
						list.Add(new WholeColumnPlan(item2.Key, item3.Item1, (int)height, item3.Item2, list2.ToArray()));
						break;
					}
				}
			}
		}
		return list.OrderBy((WholeColumnPlan t) => Math.Abs(t.Height - t.StripLength)).ThenBy<WholeColumnPlan, string>((WholeColumnPlan t) => t.ItemId, StringComparer.Ordinal).ToArray();
	}

	private int CompareDeferredShelf(ref DeferredShelfChoice a, ref DeferredShelfChoice b)
	{
		int num = a.T.Rows.CompareTo(b.T.Rows);
		if (num != 0)
		{
			return num;
		}
		num = a.T.Landscape.CompareTo(b.T.Landscape);
		if (num != 0)
		{
			return num;
		}
		num = a.Y.CompareTo(b.Y);
		if (num != 0)
		{
			return num;
		}
		num = a.X.CompareTo(b.X);
		if (num != 0)
		{
			return num;
		}
		num = a.T.Height.CompareTo(b.T.Height);
		if (num != 0)
		{
			return num;
		}
		num = a.T.Width.CompareTo(b.T.Width);
		if (num != 0)
		{
			return num;
		}
		ref string key = ref a.Key;
		if (key == null)
		{
			ref string reference = ref key;
			ref Placement[] q = ref a.Q;
			reference = PoolKey(q ?? (q = Move(a.T.Items, a.X, a.Y)));
		}
		key = ref b.Key;
		if (key == null)
		{
			ref string reference2 = ref key;
			ref Placement[] q = ref b.Q;
			reference2 = PoolKey(q ?? (q = Move(b.T.Items, b.X, b.Y)));
		}
		return StringComparer.Ordinal.Compare(a.Key, b.Key);
	}

	private List<Template> TakeInterlockRowsDeferred(List<Template> next, int beam)
	{
		if (beam <= 0)
		{
			return new List<Template>();
		}
		int[] array = Enumerable.Range(0, next.Count).ToArray();
		string?[] keys = new string[next.Count];
		Array.Sort(array, delegate(int a, int b)
		{
			int num = next[a].Width.CompareTo(next[b].Width);
			if (num != 0)
			{
				return num;
			}
			num = next[a].Height.CompareTo(next[b].Height);
			if (num != 0)
			{
				return num;
			}
			StringComparer ordinal = StringComparer.Ordinal;
			ref string reference = ref keys[a];
			string x = reference ?? (reference = PoolKey(next[a].Items));
			reference = ref keys[b];
			num = ordinal.Compare(x, reference ?? (reference = PoolKey(next[b].Items)));
			return (num == 0) ? a.CompareTo(b) : num;
		});
		return (from i in array.Take(beam)
			select next[i]).ToList();
	}

	private void ShelfDeferred(string order, string style, string layout)
	{
		Family[] array = OrderedFamilies(order, layout == "unit-tail");
		DeferredShelfKey deferredShelfKey = null;
		if (_wordRefill || _defaultVisualActive)
		{
			string layout2 = ((layout == "unit-tail" && !_families.Any((Family g) => g.Items[0].Area == 1)) ? "compact" : layout);
			deferredShelfKey = new DeferredShelfKey(_pass, layout2, style, array);
			if (_deferredShelfCache == null)
			{
				_deferredShelfCache = new Dictionary<DeferredShelfKey, ReusedShelf>();
			}
			if (_deferredShelfCache.TryGetValue(deferredShelfKey, out ReusedShelf value))
			{
				string text = "global:" + layout + ":" + order + ":" + style;
				if (!_gameTelemetryOff)
				{
					_runs.Add(string.Format("{0}:complete={1}:placed={2}:failed={3}", text, value.Failed == null, value.Placed, value.Failed ?? "none"));
				}
				if (value.Failed == null)
				{
					Add(value.Q, text);
				}
				return;
			}
		}
		List<Placement> list = _p.Fixed.ToList();
		int num = 0;
		int num2 = -1;
		int num3 = 0;
		string text2 = null;
		ulong[] array2 = ((_wordRefill || _defaultVisualActive) ? PlacementProbeBoard(_p.Fixed) : null);
		Family[] array3 = array;
		foreach (Family family in array3)
		{
			LayoutItem[] items = family.Items;
			bool flag = items.Any(Anchor);
			if (layout == "unit-tail" && items[0].Area == 1 && _families.Count((Family g) => g.Items[0].Area == 1) == 1)
			{
				if (!UnitTail(items, list))
				{
					text2 = family.Key;
					break;
				}
				if (array2 != null)
				{
					MarkProbeItems(array2, list);
				}
				continue;
			}
			DeferredShelfChoice b = default(DeferredShelfChoice);
			bool flag2 = false;
			HashSet<Cell> used = ((array2 == null) ? Cells(list) : null);
			foreach (Template item in Templates(items, style))
			{
				RefillWordMask mask = ((array2 == null) ? null : PlacementProbeMask(item));
				int num5 = ((!flag && !(layout != "shelf")) ? ((num2 >= 0 && item.Height == num3 && item.Rows == 1) ? num2 : num) : 0);
				bool flag3 = false;
				for (int num6 = num5; num6 + item.Height <= _p.Height; num6++)
				{
					if (flag3)
					{
						break;
					}
					for (int num7 = 0; num7 + item.Width <= _p.Width; num7++)
					{
						if (!((array2 == null) ? (!Fits(item.Items, num7, num6, used)) : (!PlacementProbeFits(array2, mask, num7, num6))))
						{
							DeferredShelfChoice a = new DeferredShelfChoice(item, num7, num6);
							if (!flag2 || CompareDeferredShelf(ref a, ref b) < 0)
							{
								b = a;
								flag2 = true;
							}
							flag3 = true;
							break;
						}
					}
				}
			}
			if (!flag2)
			{
				text2 = family.Key;
				break;
			}
			Template t = b.T;
			ref Placement[] q = ref b.Q;
			Placement[] array4 = q ?? (q = Move(t.Items, b.X, b.Y));
			list.AddRange(array4);
			if (array2 != null)
			{
				MarkProbeItems(array2, array4);
			}
			num = Math.Max(num, b.Y + t.Height);
			if (!flag)
			{
				num2 = b.Y;
				num3 = t.Height;
			}
		}
		if (deferredShelfKey != null)
		{
			_deferredShelfCache[deferredShelfKey] = new ReusedShelf(list.Where((Placement placement) => _docs.ContainsKey(placement.StableId)).ToArray(), list.Count - _p.Fixed.Count, text2);
		}
		string text3 = "global:" + layout + ":" + order + ":" + style;
		if (!_gameTelemetryOff)
		{
			_runs.Add(string.Format("{0}:complete={1}:placed={2}:failed={3}", text3, text2 == null, list.Count - _p.Fixed.Count, text2 ?? "none"));
		}
		if (text2 == null)
		{
			Add(list.Where((Placement placement) => _docs.ContainsKey(placement.StableId)), text3);
		}
	}

	private Ranked Rank(LayoutPoolKey key)
	{
		if (_rankCache.TryGetValue(key, out Ranked value))
		{
			return value;
		}
		Placement[] item = _pool[key].Q;
		Metrics metrics = Measure(item, key);
		double num = (_defaultVisualActive ? DefaultVisualValue(item, metrics) : Value(metrics));
		if (_obstacleVisualActive && !_defaultVisualActive)
		{
			DefaultScoreBoard defaultScoreBoard = ScoreBoard(item);
			num += ObstaclePreference(defaultScoreBoard, defaultScoreBoard.FreeGeometry(), metrics.Middle);
		}
		value = new Ranked
		{
			Key = key,
			Q = item,
			M = metrics,
			Value = num
		};
		_rankCache[key] = value;
		return value;
	}

	private int CompareRank(Ranked a, Ranked b)
	{
		int num = a.Value.CompareTo(b.Value);
		if (num != 0)
		{
			return num;
		}
		Ranked ranked = a;
		double valueOrDefault = ranked.Preference.GetValueOrDefault();
		if (!ranked.Preference.HasValue)
		{
			valueOrDefault = _model.Value((_wordRefill || _defaultVisualActive) ? RankFeaturesKnown(a.Q, a.M) : FeatureVector(a.Q));
			ranked.Preference = valueOrDefault;
		}
		ranked = b;
		valueOrDefault = ranked.Preference.GetValueOrDefault();
		if (!ranked.Preference.HasValue)
		{
			valueOrDefault = _model.Value((_wordRefill || _defaultVisualActive) ? RankFeaturesKnown(b.Q, b.M) : FeatureVector(b.Q));
			ranked.Preference = valueOrDefault;
		}
		num = b.Preference.Value.CompareTo(a.Preference.Value);
		if (num != 0)
		{
			return num;
		}
		num = a.M.Priority.CompareTo(b.M.Priority);
		if (num == 0)
		{
			return LayoutPoolKey.Ordinal.Compare(a.Key, b.Key);
		}
		return num;
	}

	private Family[] OrderedFamilies(string order, bool unitTail = false)
	{
		IOrderedEnumerable<Family> source = from g in _families
			orderby unitTail && g.Items[0].Area == 1, !g.Items.Any(Anchor)
			select g;
		return (order switch
		{
			"height" => source.ThenByDescending(Height).ThenByDescending((Family g) => g.Items.Sum((LayoutItem i) => i.Area)), 
			"width" => source.ThenByDescending(Width).ThenByDescending(Height), 
			"cohort" => source.ThenBy<Family, string>((Family g) => g.Items[0].PrimaryCategory, StringComparer.Ordinal).ThenByDescending(Height).ThenByDescending(Width), 
			"category" => source.ThenBy<Family, string>((Family g) => g.Items[0].PrimaryCategory, StringComparer.Ordinal).ThenByDescending((Family g) => g.Items.Sum((LayoutItem i) => i.Area)), 
			"constrained" => source.ThenBy((Family g) => g.Items[0].Orientations.Count).ThenByDescending((Family g) => g.Items.Sum((LayoutItem i) => i.Area)), 
			"small" => source.ThenBy((Family g) => g.Items.Max((LayoutItem i) => i.Area)).ThenByDescending(Height), 
			"family-area" => source.ThenByDescending((Family g) => g.Items.Sum((LayoutItem i) => i.Area)), 
			_ => source.ThenByDescending((Family g) => g.Items.Max((LayoutItem i) => i.Area)).ThenByDescending((Family g) => g.Items.Sum((LayoutItem i) => i.Area)), 
		}).ThenBy<Family, string>((Family g) => g.Key, StringComparer.Ordinal).ToArray();
		int Height(Family g)
		{
			return Options(g.Items[0], "portrait")[0].Mask.Height;
		}
		int Width(Family g)
		{
			return Options(g.Items[0], "portrait")[0].Mask.Width;
		}
	}

	public SearchSession CreateSession(LayoutProblem p, IReadOnlyList<Placement>? original = null)
	{
		return CreateSessionCore(p, original, insertion: false);
	}

	internal SearchSession CreateFixedPlacementSession(LayoutProblem p)
	{
		return CreateSessionCore(p, Array.Empty<Placement>(), insertion: false, requireFresh: true);
	}

	private SearchSession CreateSessionCore(LayoutProblem p, IReadOnlyList<Placement>? original, bool insertion, bool requireFresh = false)
	{
		DeterministicSolver.ValidateProblem(p);
		_defaultVisualActive = DefaultOrientationVisuals && !insertion;
		if (!insertion && !requireFresh)
		{
			_runtimeTarget = UseCompactDefaultLayout && _defaultVisualActive && p.Fixed.Count == 0;
		}
		if (_defaultVisualActive && p.Items.Any((LayoutItem i) => !i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal) && i.Orientations.Any((Orientation o) => o.GameOrientation != 0)))
		{
			throw new ArgumentException("Default visual policy requires captured default-only ordinary item poses.");
		}
		if (NodeLimit < 1 || MaxPasses < 1)
		{
			throw new ArgumentException("Positive deterministic budgets required.");
		}
		_activeSession?.Dispose();
		LayoutItem[] array = (from i in p.Items.OrderBy<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal)
			select (!_borrowOwnedSnapshot) ? new LayoutItem
			{
				StableId = i.StableId,
				ItemId = i.ItemId,
				PrimaryCategory = i.PrimaryCategory,
				Categories = i.Categories.ToArray(),
				VisualPriority = i.VisualPriority,
				OriginalX = i.OriginalX,
				OriginalY = i.OriginalY,
				OriginalOrientation = i.OriginalOrientation,
				OriginalMask = ((i.OriginalMask == null) ? null : Mask(i.OriginalMask)),
				Orientations = i.Orientations.Select((Orientation o) => new Orientation(o.GameOrientation, Mask(o.Mask), o.Rotated)).ToArray()
			} : i).ToArray();
		_p = new LayoutProblem
		{
			Width = p.Width,
			Height = p.Height,
			Usable = (bool[,])p.Usable.Clone(),
			Items = array,
			Fixed = p.Fixed.Select((Placement q) => q with
			{
				Mask = Mask(q.Mask)
			}).ToArray(),
			CategoryOrder = new Dictionary<string, int>(p.CategoryOrder, StringComparer.Ordinal)
		};
		_gameTelemetryOff = _runtimeTarget && CanOmitPrivateChildScore(_p);
		if (_gameTelemetryOff)
		{
			Diagnostic = "";
		}
		_childSummaryOnly = _resultOnlyChild && _wordRefill && insertion && CanOmitPrivateChildScore(_p);
		_model = FrozenPreferenceModel.LoadEmbedded();
		_docs = array.ToDictionary<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal);
		_templates.Clear();
		_templateLookup = null;
		_runs.Clear();
		_metricCache.Clear();
		_interlockCache.Clear();
		_optionCache.Clear();
		_packed.Clear();
		_performance.Clear();
		_legalOrientations.Clear();
		_rankCache.Clear();
		_pool.Clear();
		_pass = 0;
		_keyText = null;
		_monoGunIds = null;
		_uniformMixEligible = null;
		_candidateValidation = null;
		_currentOrientations.Clear();
		_defaultScoreBoard = null;
		_fastMetricWorkspace = null;
		_defaultVisualWorkspace = null;
		_regularRowProbe = null;
		_rankGroups = null;
		_rankBoard = null;
		_v7ShelfCache = null;
		_deferredShelfCache = null;
		_wordMaskCache = null;
		_wordShiftWords = (_wordVisited = 0);
		_anchors.Clear();
		_shapeKeys.Clear();
		_minimumWidths.Clear();
		_bestValuePending = null;
		_bestValueCursor = 0;
		_bestValueCached = null;
		_bestValuePruned = false;
		_metrics = new MetricWorkspace(_p.Width, _p.Height);
		_totalArea = array.Sum((LayoutItem i) => i.Area);
		_fixedArea = _p.Fixed.Sum((Placement q) => q.Mask.Area);
		_usableCount = 0;
		bool[,] usable = _p.Usable;
		int upperBound = usable.GetUpperBound(0);
		int upperBound2 = usable.GetUpperBound(1);
		for (int num = usable.GetLowerBound(0); num <= upperBound; num++)
		{
			for (int num2 = usable.GetLowerBound(1); num2 <= upperBound2; num2++)
			{
				if (usable[num, num2])
				{
					_usableCount++;
				}
			}
		}
		_obstacleVisualActive = !insertion && (_p.Fixed.Count != 0 || _usableCount != (long)_p.Width * (long)_p.Height);
		LayoutItem[] array2 = array;
		foreach (LayoutItem layoutItem in array2)
		{
			_minimumWidths.Add(layoutItem, layoutItem.Orientations.Min((Orientation o) => o.Mask.Width));
		}
		array2 = array;
		foreach (LayoutItem layoutItem2 in array2)
		{
			_legalOrientations[layoutItem2.StableId] = layoutItem2.Orientations.GroupBy<Orientation, string>((Orientation o) => o.Mask.Signature, StringComparer.Ordinal).ToDictionary<IGrouping<string, Orientation>, string, Orientation>((IGrouping<string, Orientation> g) => g.Key, (IGrouping<string, Orientation> g) => g.OrderBy((Orientation o) => o.GameOrientation).First(), StringComparer.Ordinal);
		}
		_families = (from g in array.GroupBy<LayoutItem, string>((LayoutItem i) => Type(i) + "\u001e" + ShapeKey(i), StringComparer.Ordinal).OrderBy<IGrouping<string, LayoutItem>, string>((IGrouping<string, LayoutItem> g) => g.Key, StringComparer.Ordinal)
			select new Family(g.Key, g.ToArray())).ToList();
		_interlockAnchors.Clear();
		foreach (Family family in _families)
		{
			if (family.Items.Length > 1 && family.Items.Any(Anchor) && Interlocking(family.Items[0]))
			{
				array2 = family.Items;
				foreach (LayoutItem layoutItem3 in array2)
				{
					_interlockAnchors.Add(layoutItem3.StableId);
				}
			}
		}
		Placement[] array3 = (original ?? array.Select((LayoutItem i) => At(i, i.OriginalX, i.OriginalY, (i.OriginalMask != null) ? new Orientation(i.OriginalOrientation, i.OriginalMask, Rotated: false) : i.Orientations.First((Orientation o) => o.GameOrientation == i.OriginalOrientation))).ToArray()).Select((Placement q) => q with
		{
			Mask = Mask(q.Mask)
		}).OrderBy<Placement, string>((Placement q) => q.StableId, StringComparer.Ordinal).ToArray();
		if (!insertion && !requireFresh && !ValidateLayout(_p, array3))
		{
			throw new ArgumentException("Complete valid original snapshot required for rollback only.");
		}
		_activeSession = new SearchSession(this, array3, insertion || requireFresh);
		return _activeSession;
		ShapeMask Mask(ShapeMask m)
		{
			if (!_borrowOwnedSnapshot)
			{
				return new ShapeMask(m.Cells);
			}
			return m;
		}
	}

	private IEnumerable<SearchTick> EnumerateFresh(string order, bool whole)
	{
		if (_budgetedInsertWords)
		{
			foreach (SearchTick item2 in EnumerateInsertWords(order, whole))
			{
				yield return item2;
			}
			yield break;
		}
		if (_wordRefill || _defaultVisualActive)
		{
			foreach (SearchTick item3 in EnumerateWordRefill(order, whole))
			{
				yield return item3;
			}
			yield break;
		}
		int W = _p.Width;
		int H = _p.Height;
		BigInteger full = (BigInteger.One << checked(W * H)) - 1;
		BigInteger bigInteger = 0;
		for (int i = 0; i < H; i++)
		{
			for (int j = 0; j < W; j++)
			{
				if (!_p.Usable[j, i])
				{
					bigInteger |= BigInteger.One << i * W + j;
				}
			}
		}
		foreach (Cell item4 in Cells(_p.Fixed))
		{
			bigInteger |= BigInteger.One << item4.Y * W + item4.X;
		}
		Family[] groups = OrderedFamilies(order);
		int[] counts = groups.Select((Family g) => g.Items.Length).ToArray();
		List<(int Count, PackedTemplate P)>[] patterns = new List<(int Count, PackedTemplate P)>[groups.Length];
		BigInteger[] radix = new BigInteger[groups.Length];
		BigInteger bigInteger2 = 1;
		BigInteger remainingCode = 0;
		for (int num = 0; num < groups.Length; num++)
		{
			radix[num] = bigInteger2;
			remainingCode += bigInteger2 * counts[num];
			bigInteger2 *= (BigInteger)(counts[num] + 1);
			patterns[num] = new List<(int Count, PackedTemplate P)>();
			IEnumerable<int> enumerable;
			if (!whole)
			{
				enumerable = Enumerable.Range(1, counts[num]).Reverse();
			}
			else
			{
				IEnumerable<int> enumerable2 = new int[1] { counts[num] };
				enumerable = enumerable2;
			}
			foreach (int item5 in enumerable)
			{
				foreach (Template item6 in Templates(groups[num].Items.Take(item5).ToArray(), "portrait"))
				{
					if (_insertionWork != null)
					{
						ChargeInsert(InsertWork.Stage.TemplatePacking, item6.Items.Sum((Placement x) => x.Mask.Area));
					}
					patterns[num].Add((item5, Pack(item6)));
				}
			}
			ChargeInsert(InsertWork.Stage.TemplateOrder, patterns[num].Count);
			patterns[num] = (from t in patterns[num]
				orderby t.Count descending, t.P.T.Rows, t.P.T.Landscape, t.P.T.Height, t.P.T.Width
				select t).ToList();
		}
		int[] anchors = groups.Select((Family g) => (!g.Items.Any(Anchor)) ? 1 : 0).ToArray();
		List<SearchChoice> path = new List<SearchChoice>();
		HashSet<SearchState> dead = new HashSet<SearchState>();
		long solutions = 0L;
		int num2 = groups.Sum((Family g) => g.Items.Sum((LayoutItem layoutItem) => layoutItem.Area));
		int num3 = W * H - CountBits(bigInteger) - num2;
		if (num3 < 0)
		{
			yield break;
		}
		foreach (SearchTick item7 in Dfs(bigInteger, remainingCode, num2, num3, -1))
		{
			yield return item7;
		}
		string ChoiceKey(SearchChoice choice)
		{
			StringBuilder stringBuilder = new StringBuilder();
			Placement[] items = choice.Pattern.T.Items;
			for (int k = 0; k < items.Length; k++)
			{
				if (k != 0)
				{
					stringBuilder.Append('|');
				}
				LayoutItem layoutItem = groups[choice.Gi].Items[choice.Offset + k];
				Orientation orientation = _legalOrientations[layoutItem.StableId][items[k].Mask.Signature];
				AppendKey(stringBuilder, layoutItem.StableId, items[k].X + choice.X, items[k].Y + choice.Y, orientation.GameOrientation, orientation.Mask.Signature);
			}
			return stringBuilder.ToString();
		}
		int Compare(SearchChoice a, SearchChoice b)
		{
			int num4 = a.Continuation.CompareTo(b.Continuation);
			if (num4 != 0)
			{
				return num4;
			}
			num4 = a.Anchor.CompareTo(b.Anchor);
			if (num4 != 0)
			{
				return num4;
			}
			num4 = b.Count.CompareTo(a.Count);
			if (num4 != 0)
			{
				return num4;
			}
			num4 = a.Pattern.T.Rows.CompareTo(b.Pattern.T.Rows);
			if (num4 != 0)
			{
				return num4;
			}
			num4 = a.Pattern.T.Landscape.CompareTo(b.Pattern.T.Landscape);
			if (num4 != 0)
			{
				return num4;
			}
			num4 = a.Gi.CompareTo(b.Gi);
			if (num4 != 0)
			{
				return num4;
			}
			StringComparer ordinal = StringComparer.Ordinal;
			SearchChoice searchChoice = a;
			string? x = searchChoice.TieKey ?? (searchChoice.TieKey = ChoiceKey(a));
			searchChoice = b;
			num4 = ordinal.Compare(x, searchChoice.TieKey ?? (searchChoice.TieKey = ChoiceKey(b)));
			if (num4 == 0)
			{
				return a.Sequence.CompareTo(b.Sequence);
			}
			return num4;
		}
		IEnumerable<SearchTick> Dfs(BigInteger occupied, BigInteger bigInteger3, int area, int holes, int last)
		{
			yield return new SearchTick(null);
			if (area == 0)
			{
				ChargeInsert(InsertWork.Stage.CandidateKey, _p.Items.Count);
				solutions++;
				yield return new SearchTick(path.SelectMany(Materialize).ToArray());
			}
			else
			{
				SearchState state = new SearchState(occupied, bigInteger3);
				if (!dead.Contains(state))
				{
					BigInteger value = full ^ occupied;
					if (!value.IsZero)
					{
						int first = LowestBit(value);
						int num4 = first % W;
						int num5 = first / W;
						long priorSolutions = solutions;
						List<SearchChoice> list = new List<SearchChoice>();
						for (int k = 0; k < groups.Length; k++)
						{
							if (counts[k] > 0)
							{
								if (_insertionWork != null)
								{
									ChargeInsert(InsertWork.Stage.RouteChoices, patterns[k].Count);
								}
								foreach (var item8 in patterns[k])
								{
									if (item8.Count <= counts[k])
									{
										PackedTemplate item = item8.P;
										Template t = item.T;
										int num6 = num4 - item.First.X;
										int num7 = num5 - item.First.Y;
										if (num6 >= 0 && num7 >= 0 && num6 + t.Width <= W && num7 + t.Height <= H)
										{
											BigInteger bigInteger4 = item.Bits << num7 * W + num6;
											if (!((bigInteger4 & occupied) != 0L))
											{
												list.Add(new SearchChoice
												{
													Gi = k,
													Count = item8.Count,
													X = num6,
													Y = num7,
													Offset = groups[k].Items.Length - counts[k],
													Pattern = item,
													Bits = bigInteger4,
													Anchor = anchors[k],
													Continuation = ((k != last) ? 1 : 0),
													Sequence = list.Count
												});
											}
										}
									}
								}
							}
						}
						ChargeInsert(InsertWork.Stage.ChoiceOrder, list.Count);
						list.Sort(Compare);
						foreach (SearchChoice c in list)
						{
							counts[c.Gi] -= c.Count;
							path.Add(c);
							foreach (SearchTick item9 in Dfs(occupied | c.Bits, bigInteger3 - radix[c.Gi] * c.Count, area - groups[c.Gi].Items[0].Area * c.Count, holes, c.Gi))
							{
								yield return item9;
							}
							path.RemoveAt(path.Count - 1);
							counts[c.Gi] += c.Count;
						}
						if (holes > 0)
						{
							foreach (SearchTick item10 in Dfs(occupied | (BigInteger.One << first), bigInteger3, area, holes - 1, last))
							{
								yield return item10;
							}
						}
						if (priorSolutions == solutions && dead.Count < 60000)
						{
							dead.Add(state);
						}
					}
				}
			}
		}
		Placement[] Materialize(SearchChoice c)
		{
			Placement[] items = c.Pattern.T.Items;
			Placement[] array = new Placement[items.Length];
			for (int k = 0; k < items.Length; k++)
			{
				LayoutItem layoutItem = groups[c.Gi].Items[c.Offset + k];
				array[k] = At(layoutItem, items[k].X + c.X, items[k].Y + c.Y, _legalOrientations[layoutItem.StableId][items[k].Mask.Signature]);
			}
			return array;
		}
	}

	public SearchSession CreateInsertionSession(LayoutProblem union, IReadOnlyList<Placement> residentOriginals, IReadOnlyCollection<string> incomingIds)
	{
		HashSet<string> ids = new HashSet<string>(incomingIds, StringComparer.Ordinal);
		HashSet<string> members = (_borrowOwnedSnapshot ? union.Items.Select((LayoutItem i) => i.StableId).ToHashSet<string>(StringComparer.Ordinal) : null);
		if (ids.Count == 0 || ids.Count != incomingIds.Count || ids.Any((string id) => (members == null) ? (!union.Items.Any((LayoutItem i) => i.StableId == id)) : (!members.Contains(id))))
		{
			throw new ArgumentException("Insertion identities must be unique members of the union.");
		}
		if (!ValidateLayout(new LayoutProblem
		{
			Width = union.Width,
			Height = union.Height,
			Usable = union.Usable,
			Fixed = union.Fixed,
			Items = union.Items.Where((LayoutItem i) => !ids.Contains(i.StableId)).ToArray(),
			CategoryOrder = union.CategoryOrder
		}, residentOriginals))
		{
			throw new ArgumentException("Valid complete resident snapshot required for insertion.");
		}
		return CreateSessionCore(union, residentOriginals, insertion: true);
	}

	internal SearchSession? StartBudgetedInsert(LayoutProblem p, IReadOnlyList<Placement> originals, string[] incoming, InsertWork.Page? work)
	{
		_insertionWork = work;
		_budgetedInsertWords = true;
		try
		{
			return CreateInsertionSession(p, originals, incoming);
		}
		catch (InsertWorkExhausted) when (work != null)
		{
			return null;
		}
		finally
		{
			_insertionWork = null;
		}
	}

	private IEnumerable<SearchTick> EnumerateInsertWords(string order, bool whole)
	{
		int W = _p.Width;
		int H = _p.Height;
		int num = checked(W * H);
		ulong[] occupied = PlacementProbeBoard(_p.Fixed);
		int num2 = 0;
		ulong[] array = occupied;
		foreach (ulong num3 in array)
		{
			num2 += BitsCompat.PopCount((uint)num3) + BitsCompat.PopCount((uint)(num3 >> 32));
		}
		if ((num & 0x3F) != 0)
		{
			occupied[occupied.Length - 1] |= (ulong)(-1L << num);
		}
		Family[] groups = OrderedFamilies(order);
		int[] counts = groups.Select((Family g) => g.Items.Length).ToArray();
		(int Count, PackedTemplate P, ulong[] Mask)[][] patterns = new(int, PackedTemplate, ulong[])[groups.Length][];
		Dictionary<PackedTemplate, ulong[]> masks = new Dictionary<PackedTemplate, ulong[]>(ManagedReferenceComparer<PackedTemplate>.Instance);
		for (int num4 = 0; num4 < groups.Length; num4++)
		{
			List<(int Count, PackedTemplate P)> list = new List<(int Count, PackedTemplate P)>();
			for (int num5 = counts[num4]; num5 >= ((!whole) ? 1 : counts[num4]); num5--)
			{
				foreach (Template item2 in Templates(groups[num4].Items.Take(num5).ToArray(), "portrait"))
				{
					if (_insertionWork != null)
					{
						ChargeInsert(InsertWork.Stage.TemplatePacking, item2.Items.Sum((Placement x) => x.Mask.Area));
					}
					list.Add((num5, Pack(item2)));
				}
			}
			ChargeInsert(InsertWork.Stage.TemplateOrder, list.Count);
			list = (from e in list
				orderby e.Count descending, e.P.T.Rows, e.P.T.Landscape, e.P.T.Height, e.P.T.Width
				select e).ToList();
			(int, PackedTemplate, ulong[])[] array2 = new(int, PackedTemplate, ulong[])[list.Count];
			for (int num6 = 0; num6 < list.Count; num6++)
			{
				(int, PackedTemplate) tuple = list[num6];
				if (!masks.TryGetValue(tuple.Item2, out ulong[] value))
				{
					masks.Add(tuple.Item2, value = RefillWords(tuple.Item2.Bits));
				}
				array2[num6] = (tuple.Item1, tuple.Item2, value);
			}
			patterns[num4] = array2;
		}
		int[] anchors = groups.Select((Family g) => (!g.Items.Any(Anchor)) ? 1 : 0).ToArray();
		InsertCounts countKey = new InsertCounts(counts);
		List<SearchChoice> path;
		List<InsertFrame> frames;
		int depth;
		using (InsertDead dead = new InsertDead(occupied.Length, countKey.Words.Length))
		{
			path = new List<SearchChoice>();
			frames = new List<InsertFrame>();
			depth = 0;
			int retained = 0;
			long solutions = 0L;
			SearchTick node = new SearchTick(null);
			Comparer<SearchChoice> comparison = Comparer<SearchChoice>.Create(Compare);
			int num7 = groups.Sum((Family g) => g.Items.Sum((LayoutItem layoutItem) => layoutItem.Area));
			int num8 = num - num2 - num7;
			if (num8 < 0)
			{
				yield break;
			}
			Push(num7, num8, -1, null, -1);
			while (depth > 0)
			{
				InsertFrame insertFrame = frames[depth - 1];
				if (insertFrame.Phase == 0)
				{
					insertFrame.Phase = 1;
					yield return node;
					continue;
				}
				if (insertFrame.Phase == 1)
				{
					if (insertFrame.Area == 0)
					{
						ChargeInsert(InsertWork.Stage.CandidateKey, _p.Items.Count);
						solutions++;
						insertFrame.Phase = 3;
						yield return new SearchTick(Materialize());
						continue;
					}
					insertFrame.Hash = countKey.StateHash(occupied);
					if (dead.Contains(occupied, countKey.Words, insertFrame.Hash))
					{
						Pop(insertFrame);
						continue;
					}
					int num9 = WordFirstFree(occupied);
					if (num9 < 0)
					{
						Pop(insertFrame);
						continue;
					}
					insertFrame.First = num9;
					insertFrame.Prior = solutions;
					int num10 = num9 % W;
					int num11 = num9 / W;
					List<SearchChoice> choices = insertFrame.Choices;
					for (int num12 = 0; num12 < groups.Length; num12++)
					{
						if (counts[num12] <= 0)
						{
							continue;
						}
						if (_insertionWork != null)
						{
							ChargeInsert(InsertWork.Stage.RouteChoices, patterns[num12].Length);
						}
						(int, PackedTemplate, ulong[])[] array3 = patterns[num12];
						for (int i = 0; i < array3.Length; i++)
						{
							(int, PackedTemplate, ulong[]) tuple2 = array3[i];
							if (tuple2.Item1 > counts[num12])
							{
								continue;
							}
							PackedTemplate item = tuple2.Item2;
							Template t = item.T;
							int num13 = num10 - item.First.X;
							int num14 = num11 - item.First.Y;
							if (num13 < 0 || num14 < 0 || num13 + t.Width > W || num14 + t.Height > H || WordCollides(occupied, tuple2.Item3, num14 * W + num13))
							{
								continue;
							}
							int count = choices.Count;
							SearchChoice searchChoice;
							if (count < insertFrame.Pool.Count)
							{
								searchChoice = insertFrame.Pool[count];
							}
							else
							{
								searchChoice = new SearchChoice();
								if (retained < 8192)
								{
									insertFrame.Pool.Add(searchChoice);
									retained++;
								}
							}
							searchChoice.Gi = num12;
							searchChoice.Count = tuple2.Item1;
							searchChoice.X = num13;
							searchChoice.Y = num14;
							searchChoice.Offset = groups[num12].Items.Length - counts[num12];
							searchChoice.Pattern = item;
							searchChoice.Anchor = anchors[num12];
							searchChoice.Continuation = ((num12 != insertFrame.Last) ? 1 : 0);
							searchChoice.Sequence = count;
							searchChoice.TieKey = null;
							choices.Add(searchChoice);
						}
					}
					ChargeInsert(InsertWork.Stage.ChoiceOrder, choices.Count);
					if (choices.Count > 1)
					{
						choices.Sort(comparison);
					}
					insertFrame.Phase = 2;
					continue;
				}
				if (insertFrame.Phase == 2)
				{
					if (insertFrame.Next < insertFrame.Choices.Count)
					{
						SearchChoice searchChoice2 = insertFrame.Choices[insertFrame.Next++];
						counts[searchChoice2.Gi] -= searchChoice2.Count;
						countKey.Set(searchChoice2.Gi, counts[searchChoice2.Gi]);
						path.Add(searchChoice2);
						WordToggle(occupied, masks[searchChoice2.Pattern], searchChoice2.Y * W + searchChoice2.X);
						Push(insertFrame.Area - groups[searchChoice2.Gi].Items[0].Area * searchChoice2.Count, insertFrame.Holes, searchChoice2.Gi, searchChoice2, -1);
						continue;
					}
					if (insertFrame.Holes > 0 && !insertFrame.HoleVisited)
					{
						insertFrame.HoleVisited = true;
						int first = insertFrame.First;
						occupied[first >> 6] ^= (ulong)(1L << first);
						Push(insertFrame.Area, insertFrame.Holes - 1, insertFrame.Last, null, first);
						continue;
					}
					if (insertFrame.Prior == solutions)
					{
						dead.Add(occupied, countKey.Words, insertFrame.Hash);
					}
				}
				Pop(insertFrame);
			}
		}
		int Compare(SearchChoice a, SearchChoice b)
		{
			int num15 = a.Continuation.CompareTo(b.Continuation);
			if (num15 != 0)
			{
				return num15;
			}
			num15 = a.Anchor.CompareTo(b.Anchor);
			if (num15 != 0)
			{
				return num15;
			}
			num15 = b.Count.CompareTo(a.Count);
			if (num15 != 0)
			{
				return num15;
			}
			num15 = a.Pattern.T.Rows.CompareTo(b.Pattern.T.Rows);
			if (num15 != 0)
			{
				return num15;
			}
			num15 = a.Pattern.T.Landscape.CompareTo(b.Pattern.T.Landscape);
			if (num15 != 0)
			{
				return num15;
			}
			num15 = a.Gi.CompareTo(b.Gi);
			if (num15 != 0)
			{
				return num15;
			}
			num15 = CompareWordChoiceKeys(a, b, groups);
			if (num15 == 0)
			{
				return a.Sequence.CompareTo(b.Sequence);
			}
			return num15;
		}
		Placement[] Materialize()
		{
			int num15 = 0;
			for (int j = 0; j < path.Count; j++)
			{
				num15 += path[j].Pattern.T.Items.Length;
			}
			Placement[] array4 = new Placement[num15];
			int num16 = 0;
			foreach (SearchChoice item3 in path)
			{
				Placement[] items = item3.Pattern.T.Items;
				for (int k = 0; k < items.Length; k++)
				{
					LayoutItem layoutItem = groups[item3.Gi].Items[item3.Offset + k];
					array4[num16++] = At(layoutItem, items[k].X + item3.X, items[k].Y + item3.Y, _legalOrientations[layoutItem.StableId][items[k].Mask.Signature]);
				}
			}
			return array4;
		}
		void Pop(InsertFrame f)
		{
			SearchChoice undo = f.Undo;
			if (undo != null)
			{
				WordToggle(occupied, masks[undo.Pattern], undo.Y * W + undo.X);
				path.RemoveAt(path.Count - 1);
				counts[undo.Gi] += undo.Count;
				countKey.Set(undo.Gi, counts[undo.Gi]);
			}
			else if (f.HoleCell >= 0)
			{
				occupied[f.HoleCell >> 6] ^= (ulong)(1L << f.HoleCell);
			}
			f.Undo = null;
			f.Choices.Clear();
			depth--;
		}
		void Push(int area, int holes, int last, SearchChoice? undo, int hole)
		{
			if (depth == frames.Count)
			{
				frames.Add(new InsertFrame());
			}
			InsertFrame insertFrame2 = frames[depth++];
			insertFrame2.Phase = 0;
			insertFrame2.Area = area;
			insertFrame2.Holes = holes;
			insertFrame2.Last = last;
			insertFrame2.HoleCell = hole;
			insertFrame2.Undo = undo;
			insertFrame2.HoleVisited = false;
			insertFrame2.Next = 0;
		}
	}

	private string PoolKey(IEnumerable<Placement> q)
	{
		if (!_wordRefill && !_defaultVisualActive)
		{
			return Key(q);
		}
		if (UseBoundedCopyFastPaths && q is Placement[] q2 && TryExactArrayKey(q2, out string key))
		{
			return key;
		}
		StringBuilder stringBuilder = _keyText ?? new StringBuilder();
		_keyText = null;
		try
		{
			IEnumerable<Placement> enumerable = q;
			if (q is IReadOnlyList<Placement> readOnlyList)
			{
				bool flag = true;
				for (int i = 1; i < readOnlyList.Count; i++)
				{
					if (StringComparer.Ordinal.Compare(readOnlyList[i - 1].StableId, readOnlyList[i].StableId) > 0)
					{
						flag = false;
						break;
					}
				}
				if (!flag)
				{
					enumerable = q.OrderBy<Placement, string>((Placement a) => a.StableId, StringComparer.Ordinal);
				}
			}
			else
			{
				enumerable = q.OrderBy<Placement, string>((Placement a) => a.StableId, StringComparer.Ordinal);
			}
			bool flag2 = true;
			foreach (Placement item in enumerable)
			{
				if (!flag2)
				{
					stringBuilder.Append('|');
				}
				flag2 = false;
				AppendPoolKey(stringBuilder, item.StableId, item.X, item.Y, item.GameOrientation, item.Mask.Signature);
			}
			return stringBuilder.ToString();
		}
		finally
		{
			if (stringBuilder.Capacity <= 32768 && _keyText == null)
			{
				stringBuilder.Clear();
				_keyText = stringBuilder;
			}
		}
	}

	private static void AppendPoolNumber(StringBuilder text, int number)
	{
		switch (number)
		{
		case 0:
		case 1:
		case 2:
		case 3:
		case 4:
		case 5:
		case 6:
		case 7:
		case 8:
		case 9:
			text.Append((char)(48 + number));
			break;
		case 10:
		case 11:
		case 12:
		case 13:
		case 14:
		case 15:
		case 16:
		case 17:
		case 18:
		case 19:
		case 20:
		case 21:
		case 22:
		case 23:
		case 24:
		case 25:
		case 26:
		case 27:
		case 28:
		case 29:
		case 30:
		case 31:
		case 32:
		case 33:
		case 34:
		case 35:
		case 36:
		case 37:
		case 38:
		case 39:
		case 40:
		case 41:
		case 42:
		case 43:
		case 44:
		case 45:
		case 46:
		case 47:
		case 48:
		case 49:
		case 50:
		case 51:
		case 52:
		case 53:
		case 54:
		case 55:
		case 56:
		case 57:
		case 58:
		case 59:
		case 60:
		case 61:
		case 62:
		case 63:
		case 64:
		case 65:
		case 66:
		case 67:
		case 68:
		case 69:
		case 70:
		case 71:
		case 72:
		case 73:
		case 74:
		case 75:
		case 76:
		case 77:
		case 78:
		case 79:
		case 80:
		case 81:
		case 82:
		case 83:
		case 84:
		case 85:
		case 86:
		case 87:
		case 88:
		case 89:
		case 90:
		case 91:
		case 92:
		case 93:
		case 94:
		case 95:
		case 96:
		case 97:
		case 98:
		case 99:
			text.Append((char)(48 + number / 10)).Append((char)(48 + number % 10));
			break;
		default:
			text.Append(number);
			break;
		}
	}

	private static void AppendPoolKey(StringBuilder text, string id, int x, int y, int orientation, string mask)
	{
		text.Append(id).Append('@');
		AppendPoolNumber(text, x);
		text.Append(',');
		AppendPoolNumber(text, y);
		text.Append(',');
		AppendPoolNumber(text, orientation);
		text.Append(':').Append(mask);
	}

	private LayoutPoolKey MakeLayoutKey(IEnumerable<Placement> q)
	{
		if (!UsePackedLayoutKeys)
		{
			return new LayoutPoolKey(PoolKey(q));
		}
		IReadOnlyList<Placement> readOnlyList = (q as IReadOnlyList<Placement>) ?? q.ToArray();
		bool flag = true;
		for (int i = 0; i < readOnlyList.Count; i++)
		{
			Placement placement = readOnlyList[i];
			if (placement.X < 0 || placement.Y < 0 || placement.GameOrientation < 0 || placement.StableId.IndexOf('|') >= 0 || placement.StableId.IndexOf('@') >= 0 || placement.Mask.Signature.IndexOf('|') >= 0)
			{
				return new LayoutPoolKey(PoolKey(readOnlyList));
			}
			if (i != 0 && StringComparer.Ordinal.Compare(readOnlyList[i - 1].StableId, placement.StableId) > 0)
			{
				flag = false;
			}
		}
		if (!flag)
		{
			readOnlyList = readOnlyList.OrderBy<Placement, string>((Placement a) => a.StableId, StringComparer.Ordinal).ToArray();
		}
		KeyAtom[] array = new KeyAtom[readOnlyList.Count];
		for (int num = 0; num < array.Length; num++)
		{
			Placement placement2 = readOnlyList[num];
			array[num] = new KeyAtom(placement2.StableId, placement2.X, placement2.Y, placement2.GameOrientation, placement2.Mask.Signature);
		}
		return new LayoutPoolKey(array);
	}

	private void ChargeInsert(InsertWork.Stage stage, int units = 0)
	{
		InsertWork.Page? insertionWork = _insertionWork;
		if (insertionWork != null && !insertionWork.Try(stage, units))
		{
			throw new InsertWorkExhausted();
		}
	}

	private void RunStage(string name, Action action)
	{
		_lastNodes = 0;
		action();
	}

	public static string Type(LayoutItem i)
	{
		if (i.ItemId.Length <= 0)
		{
			return i.StableId.Split('\u001f')[0];
		}
		return i.ItemId;
	}

	private string Type(Placement q)
	{
		if (!_docs.TryGetValue(q.StableId, out LayoutItem value))
		{
			return "~fixed:" + q.StableId;
		}
		return Type(value);
	}

	private bool Anchor(LayoutItem i)
	{
		if (_anchors.TryGetValue(i, out var value))
		{
			return value;
		}
		value = AnchorCore(i);
		_anchors.Add(i, value);
		return value;
	}

	private static bool AnchorCore(LayoutItem i)
	{
		if (i.Area < 12)
		{
			return i.Categories.Append(i.PrimaryCategory).Any((string c) => new string[7] { "container", "storage", "backpack", "bag", "machine", "device", "appliance" }.Any((string s) => c.Contains(s, StringComparison.OrdinalIgnoreCase)));
		}
		return true;
	}

	private string ShapeKey(LayoutItem i)
	{
		if (_shapeKeys.TryGetValue(i, out string value))
		{
			return value;
		}
		value = ShapeKeyCore(i);
		_shapeKeys.Add(i, value);
		return value;
	}

	private static string ShapeKeyCore(LayoutItem i)
	{
		return string.Join("/", i.Orientations.Select((Orientation o) => o.Mask.Signature).Distinct().OrderBy<string, string>((string s) => s, StringComparer.Ordinal));
	}

	public static string Key(IEnumerable<Placement> q)
	{
		IEnumerable<Placement> enumerable = q;
		if (q is IReadOnlyList<Placement> readOnlyList)
		{
			bool flag = true;
			for (int i = 1; i < readOnlyList.Count; i++)
			{
				if (StringComparer.Ordinal.Compare(readOnlyList[i - 1].StableId, readOnlyList[i].StableId) > 0)
				{
					flag = false;
					break;
				}
			}
			if (!flag)
			{
				enumerable = q.OrderBy<Placement, string>((Placement a) => a.StableId, StringComparer.Ordinal);
			}
		}
		else
		{
			enumerable = q.OrderBy<Placement, string>((Placement a) => a.StableId, StringComparer.Ordinal);
		}
		StringBuilder stringBuilder = new StringBuilder();
		bool flag2 = true;
		foreach (Placement item in enumerable)
		{
			if (!flag2)
			{
				stringBuilder.Append('|');
			}
			flag2 = false;
			AppendKey(stringBuilder, item.StableId, item.X, item.Y, item.GameOrientation, item.Mask.Signature);
		}
		return stringBuilder.ToString();
	}

	private static void AppendKey(StringBuilder text, string id, int x, int y, int orientation, string mask)
	{
		text.Append(id).Append('@').Append(x)
			.Append(',')
			.Append(y)
			.Append(',')
			.Append(orientation)
			.Append(':')
			.Append(mask);
	}

	public static bool SameLayout(IEnumerable<Placement> a, IEnumerable<Placement> b)
	{
		return StringComparer.Ordinal.Equals(Key(a), Key(b));
	}

	private static string Hash(string s)
	{
		return FingerprintHashCompat.UpperHex(FingerprintHashCompat.Sha256(Encoding.UTF8.GetBytes(s)));
	}

	public static bool ValidateLayout(LayoutProblem p, IReadOnlyList<Placement> q)
	{
		try
		{
			if (q.Count != p.Items.Count || q.Select((Placement x) => x.StableId).Distinct<string>(StringComparer.Ordinal).Count() != q.Count)
			{
				return false;
			}
			Dictionary<string, LayoutItem> docs = p.Items.ToDictionary<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal);
			if (p.Fixed.Any((Placement f) => docs.ContainsKey(f.StableId)) || p.Fixed.Select((Placement f) => f.StableId).Distinct().Count() != p.Fixed.Count)
			{
				return false;
			}
			bool[,] array = new bool[p.Width, p.Height];
			foreach (Placement a in p.Fixed.Concat(q))
			{
				if (docs.TryGetValue(a.StableId, out var value))
				{
					if (!value.Orientations.Any((Orientation o) => o.GameOrientation == a.GameOrientation && o.Mask.Signature == a.Mask.Signature) && (a.GameOrientation != value.OriginalOrientation || value.OriginalMask == null || !(value.OriginalMask.Signature == a.Mask.Signature)))
					{
						return false;
					}
					if (a.Category != value.PrimaryCategory)
					{
						return false;
					}
				}
				else if (!p.Fixed.Any((Placement f) => f == a))
				{
					return false;
				}
				foreach (Cell cell in a.Mask.Cells)
				{
					int num = a.X + cell.X;
					int num2 = a.Y + cell.Y;
					if (num < 0 || num2 < 0 || num >= p.Width || num2 >= p.Height || !p.Usable[num, num2] || array[num, num2])
					{
						return false;
					}
					array[num, num2] = true;
				}
			}
			return q.All((Placement placement) => docs.ContainsKey(placement.StableId));
		}
		catch (Exception ex) when (((ex is ArgumentException || ex is IndexOutOfRangeException || ex is NullReferenceException) ? 1 : 0) != 0)
		{
			return false;
		}
	}

	private static Placement At(LayoutItem i, int x, int y, Orientation o)
	{
		return new Placement(i.StableId, x, y, o.GameOrientation, o.Mask, i.PrimaryCategory, o.Mask.Width > o.Mask.Height);
	}

	private static HashSet<Cell> CellsOriginal(IEnumerable<Placement> q)
	{
		return q.SelectMany((Placement a) => a.Mask.Cells.Select((Cell c) => new Cell(a.X + c.X, a.Y + c.Y))).ToHashSet();
	}

	private bool Fits(IEnumerable<Placement> q, int x, int y, HashSet<Cell> used)
	{
		return q.All((Placement a) => a.Mask.Cells.All(delegate(Cell c)
		{
			int num = x + a.X + c.X;
			int num2 = y + a.Y + c.Y;
			return num >= 0 && num2 >= 0 && num < _p.Width && num2 < _p.Height && _p.Usable[num, num2] && !used.Contains(new Cell(num, num2));
		}));
	}

	private static Placement[] Move(IEnumerable<Placement> q, int x, int y)
	{
		return q.Select((Placement a) => a with
		{
			X = a.X + x,
			Y = a.Y + y
		}).ToArray();
	}

	private Orientation[] Options(LayoutItem i, string style)
	{
		if (_optionCache.TryGetValue((i.StableId, style), out Orientation[] value))
		{
			return value;
		}
		Orientation[] array = (from g in i.Orientations.GroupBy<Orientation, string>((Orientation o) => o.Mask.Signature, StringComparer.Ordinal)
			select g.OrderBy((Orientation o) => o.GameOrientation).First() into o
			orderby o.Mask.Width > o.Mask.Height, o.GameOrientation
			select o).ThenBy<Orientation, string>((Orientation o) => o.Mask.Signature, StringComparer.Ordinal).ToArray();
		_optionCache[(i.StableId, style)] = array;
		return array;
	}

	private bool Interlocking(LayoutItem i)
	{
		if (_interlockCache.TryGetValue(i.StableId, out var value))
		{
			return value;
		}
		bool flag = InterlockingCore(i);
		_interlockCache[i.StableId] = flag;
		return flag;
	}

	private bool InterlockingCore(LayoutItem i)
	{
		Orientation[] array = Options(i, "portrait");
		Orientation[] array2 = array.Where((Orientation o) => o.Mask.Width <= o.Mask.Height).ToArray();
		if (array2.Length != 0)
		{
			array = array2;
		}
		Orientation[] array3 = array;
		foreach (Orientation orientation in array3)
		{
			Orientation[] array4 = array;
			foreach (Orientation orientation2 in array4)
			{
				ChargeInsert(InsertWork.Stage.InterlockProbe, orientation.Mask.Area);
				HashSet<Cell> ac = orientation.Mask.Cells.ToHashSet();
				int dx;
				for (dx = 0; dx < orientation.Mask.Width; dx++)
				{
					ChargeInsert(InsertWork.Stage.InterlockProbe, orientation2.Mask.Area);
					if (!orientation2.Mask.Cells.Any((Cell c) => ac.Contains(new Cell(c.X + dx, c.Y))) && Math.Max(orientation.Mask.Width, dx + orientation2.Mask.Width) < orientation.Mask.Width + orientation2.Mask.Width)
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	private List<Template> InterlockRows(LayoutItem[] items, int beam = 6)
	{
		List<Template> list = new List<Template>
		{
			new Template(Array.Empty<Placement>(), 0, 0, 1, 0)
		};
		foreach (LayoutItem i2 in items)
		{
			Orientation[] array = Options(i2, "portrait");
			Orientation[] array2 = array.Where((Orientation o) => o.Mask.Width <= o.Mask.Height).ToArray();
			if (array2.Length != 0)
			{
				array = array2;
			}
			List<Template> list2 = new List<Template>();
			foreach (Template item in list)
			{
				Orientation[] array3 = array;
				foreach (Orientation orientation in array3)
				{
					if (orientation.Mask.Height > _p.Height || orientation.Mask.Width > _p.Width)
					{
						continue;
					}
					ChargeInsert(InsertWork.Stage.Template, 1 + item.Items.Length * orientation.Mask.Area);
					HashSet<Cell> used = Cells(item.Items);
					int num2 = ((item.Items.Length != 0) ? item.Items[^1].X : 0);
					int x;
					for (x = num2; x <= item.Width && x + orientation.Mask.Width <= _p.Width; x++)
					{
						if (_insertionWork != null)
						{
							ChargeInsert(InsertWork.Stage.Template, orientation.Mask.Area);
						}
						Placement placement = At(i2, x, 0, orientation);
						if (!placement.Mask.Cells.Any((Cell c) => used.Contains(new Cell(c.X + x, c.Y))))
						{
							list2.Add(new Template(item.Items.Append(placement).ToArray(), Math.Max(item.Width, x + orientation.Mask.Width), Math.Max(item.Height, orientation.Mask.Height), 1, item.Landscape + ((orientation.Mask.Width > orientation.Mask.Height) ? 1 : 0)));
							break;
						}
					}
				}
			}
			if (_insertionWork != null)
			{
				ChargeInsert(InsertWork.Stage.TemplateOrder, list2.Sum((Template t) => t.Items.Length));
			}
			list = ((_deferMaterializationEnabled && (_wordRefill || _defaultVisualActive)) ? TakeInterlockRowsDeferred(list2, beam) : (from t in list2
				orderby t.Width, t.Height
				select t).ThenBy<Template, string>((Template t) => PoolKey(t.Items), StringComparer.Ordinal).Take(beam).ToList());
			if (list.Count == 0)
			{
				break;
			}
		}
		return list;
	}

	private List<Template> TemplatesOriginal(LayoutItem[] members, string style)
	{
		ChargeInsert(InsertWork.Stage.Template, members.Length);
		string key = string.Join("/", members.Select((LayoutItem i) => i.StableId)) + ":" + style;
		if (_templates.TryGetValue(key, out List<Template> value))
		{
			return value;
		}
		List<Template> list = new List<Template>();
		if (members.Length > 1 && Interlocking(members[0]))
		{
			list.AddRange(InterlockRows(members));
			for (int num = members.Length - 1; num >= 1; num--)
			{
				List<Placement> list2 = new List<Placement>();
				int num2 = 0;
				int num3 = 0;
				bool flag = true;
				for (int num4 = 0; num4 < members.Length; num4 += num)
				{
					List<Template> list3 = InterlockRows(members.Skip(num4).Take(num).ToArray(), 1);
					if (list3.Count == 0)
					{
						flag = false;
						break;
					}
					Template template = list3[0];
					list2.AddRange(Move(template.Items, 0, num2));
					num2 += template.Height;
					num3 = Math.Max(num3, template.Width);
				}
				if (flag && num2 <= _p.Height)
				{
					list.Add(new Template(list2.ToArray(), num3, num2, list2.Select((Placement a) => a.Y).Distinct().Count(), list2.Count((Placement a) => a.Mask.Width > a.Mask.Height)));
				}
			}
		}
		else
		{
			HashSet<string> hashSet = members[0].Orientations.Select((Orientation o) => o.Mask.Signature).ToHashSet<string>(StringComparer.Ordinal);
			foreach (LayoutItem layoutItem in members)
			{
				hashSet.IntersectWith(layoutItem.Orientations.Select((Orientation o) => o.Mask.Signature));
			}
			foreach (string mask in hashSet.OrderBy<string, string>((string x) => x, StringComparer.Ordinal))
			{
				Orientation[] os = members.Select((LayoutItem i) => Options(i, style).First((Orientation o) => o.Mask.Signature == mask)).ToArray();
				int w = os[0].Mask.Width;
				int h = os[0].Mask.Height;
				int per;
				for (per = Math.Min(_p.Width / w, members.Length); per >= 1; per--)
				{
					int num6 = (members.Length + per - 1) / per;
					if (num6 * h <= _p.Height)
					{
						ChargeInsert(InsertWork.Stage.Template, members.Length * (1 + w * h));
						Placement[] array = members.Select((LayoutItem i, int k) => At(i, k % per * w, k / per * h, os[k])).ToArray();
						list.Add(new Template(array, Math.Min(per, members.Length) * w, num6 * h, num6, array.Count((Placement q) => q.Mask.Width > q.Mask.Height)));
					}
				}
			}
		}
		if (_insertionWork != null)
		{
			ChargeInsert(InsertWork.Stage.TemplateOrder, list.Sum((Template t) => t.Items.Length));
		}
		list = ((!UsePackedLayoutKeys) ? (from t in (from g in list.Select((Template t) => (Template: t, Key: PoolKey(t.Items))).GroupBy<(Template Template, string Key), string>(((Template Template, string Key) t) => t.Key, StringComparer.Ordinal)
				select g.First() into t
				orderby t.Template.Rows, t.Template.Landscape, t.Template.Height, -t.Template.Width
				select t).ThenBy<(Template Template, string Key), string>(((Template Template, string Key) t) => t.Key, StringComparer.Ordinal)
			select t.Template).ToList() : (from t in (from t in list
				select (Template: t, Key: MakeLayoutKey(t.Items)) into t
				group t by t.Key into g
				select g.First() into t
				orderby t.Template.Rows, t.Template.Landscape, t.Template.Height, -t.Template.Width
				select t).ThenBy(((Template Template, LayoutPoolKey Key) t) => t.Key, LayoutPoolKey.Ordinal)
			select t.Template).ToList());
		_templates[key] = list;
		return list;
	}

	private void Add(IEnumerable<Placement> q, string generator, LayoutPoolKey? knownKey = null)
	{
		ChargeInsert(InsertWork.Stage.Score);
		Placement[] array;
		if (_wordRefill || _defaultVisualActive)
		{
			IReadOnlyList<Placement> q2 = (q as IReadOnlyList<Placement>) ?? q.ToArray();
			array = (_candidateValidation ?? (_candidateValidation = new CandidateValidationWorkspace(_p))).OrderValidated(q2);
		}
		else
		{
			array = q.OrderBy<Placement, string>((Placement a) => a.StableId, StringComparer.Ordinal).ToArray();
			if (!ValidateLayout(_p, array))
			{
				array = null;
			}
		}
		if (array == null)
		{
			throw new InvalidOperationException("Generated candidate violated immutable geometry: " + generator);
		}
		LayoutPoolKey layoutPoolKey = knownKey ?? MakeLayoutKey(array);
		if (!_pool.TryGetValue(layoutPoolKey, out (Placement[], SortedSet<string>) value))
		{
			ChargeInsert(InsertWork.Stage.RankCandidate);
			value = (array, new SortedSet<string>(StringComparer.Ordinal));
			if (_defaultVisualActive && _incrementalBestEnabled && !_bestValuePruned && _bestValuePending != null)
			{
				_bestValuePending.Add(layoutPoolKey);
			}
		}
		value.Item2.Add(generator);
		_pool[layoutPoolKey] = value;
	}

	private bool UnitTail(LayoutItem[] ms, List<Placement> placed)
	{
		HashSet<Cell> hashSet = Cells(placed);
		HashSet<Cell> hashSet2 = new HashSet<Cell>();
		for (int i = 0; i < _p.Height; i++)
		{
			for (int j = 0; j < _p.Width; j++)
			{
				if (_p.Usable[j, i] && !hashSet.Contains(new Cell(j, i)))
				{
					hashSet2.Add(new Cell(j, i));
				}
			}
		}
		HashSet<Cell> hashSet3 = (from c in Components(hashSet2)
			where c.Count >= ms.Length
			orderby c.Count descending, c.Min((Cell z) => z.Y * _p.Width + z.X)
			select c).FirstOrDefault();
		if (hashSet3 == null)
		{
			return false;
		}
		HashSet<Cell> hashSet4 = new HashSet<Cell> { (from c in hashSet3
			orderby c.Y, c.X
			select c).First() };
		HashSet<Cell> hashSet5 = new HashSet<Cell>();
		LayoutItem[] array = ms;
		foreach (LayoutItem layoutItem in array)
		{
			Cell cell = (from c in hashSet4
				orderby c.Y, c.X
				select c).First();
			hashSet4.Remove(cell);
			hashSet5.Add(cell);
			placed.Add(At(layoutItem, cell.X, cell.Y, layoutItem.Orientations.OrderBy((Orientation o) => o.GameOrientation).First()));
			Cell[] array2 = Neighbours(cell);
			foreach (Cell item in array2)
			{
				if (hashSet3.Contains(item) && !hashSet5.Contains(item))
				{
					hashSet4.Add(item);
				}
			}
		}
		return true;
	}

	private void Shelf(string order, string style, string layout)
	{
		if (_deferMaterializationEnabled && (_wordRefill || _defaultVisualActive))
		{
			ShelfDeferred(order, style, layout);
			return;
		}
		Family[] array = OrderedFamilies(order, layout == "unit-tail");
		string text = null;
		if (_wordRefill || _defaultVisualActive)
		{
			text = _pass + ":" + layout + ":" + style + ":" + string.Join(",", array.Select((Family g) => _families.IndexOf(g)));
			if (_v7ShelfCache == null)
			{
				_v7ShelfCache = new Dictionary<string, ReusedShelf>(StringComparer.Ordinal);
			}
			if (_v7ShelfCache.TryGetValue(text, out ReusedShelf value))
			{
				string text2 = "global:" + layout + ":" + order + ":" + style;
				if (!_gameTelemetryOff)
				{
					_runs.Add(string.Format("{0}:complete={1}:placed={2}:failed={3}", text2, value.Failed == null, value.Placed, value.Failed ?? "none"));
				}
				if (value.Failed == null)
				{
					Add(value.Q, text2);
				}
				return;
			}
		}
		List<Placement> list = _p.Fixed.ToList();
		int num = 0;
		int num2 = -1;
		int num3 = 0;
		string text3 = null;
		ulong[] array2 = ((_wordRefill || _defaultVisualActive) ? PlacementProbeBoard(_p.Fixed) : null);
		object obj;
		if (array2 == null)
		{
			InsertWork.Page? insertionWork = _insertionWork;
			if (insertionWork != null && insertionWork.FastShelf)
			{
				obj = new InsertShelfOccupancy(_p);
				goto IL_01dd;
			}
		}
		obj = null;
		goto IL_01dd;
		IL_01dd:
		InsertShelfOccupancy insertShelfOccupancy = (InsertShelfOccupancy)obj;
		Family[] array3 = array;
		foreach (Family family in array3)
		{
			LayoutItem[] items = family.Items;
			ChargeInsert(InsertWork.Stage.Template, items.Length);
			bool flag = items.Any(Anchor);
			if (layout == "unit-tail" && items[0].Area == 1 && _families.Count((Family g) => g.Items[0].Area == 1) == 1)
			{
				ChargeInsert(InsertWork.Stage.UnitTail, items.Length);
				if (!UnitTail(items, list))
				{
					text3 = family.Key;
					break;
				}
				if (array2 != null)
				{
					MarkProbeItems(array2, list);
				}
				insertShelfOccupancy?.Mark(list);
				continue;
			}
			List<(int Rows, int Penalty, int Y, int X, int H, int W, Placement[] Q)> list2 = new List<(int Rows, int Penalty, int Y, int X, int H, int W, Placement[] Q)>();
			HashSet<Cell> used = ((array2 == null && insertShelfOccupancy == null) ? Cells(list) : null);
			foreach (Template item in Templates(items, style))
			{
				int landscape = item.Landscape;
				RefillWordMask mask = ((array2 == null) ? null : PlacementProbeMask(item));
				int units = ((_insertionWork != null) ? item.Items.Sum((Placement q) => q.Mask.Area) : 0);
				int num5 = ((!flag && !(layout != "shelf")) ? ((num2 >= 0 && item.Height == num3 && item.Rows == 1) ? num2 : num) : 0);
				bool flag2 = false;
				for (int num6 = num5; num6 + item.Height <= _p.Height; num6++)
				{
					if (flag2)
					{
						break;
					}
					for (int num7 = 0; num7 + item.Width <= _p.Width; num7++)
					{
						if (_insertionWork != null)
						{
							ChargeInsert(InsertWork.Stage.ShelfProbe, units);
						}
						if (!((array2 != null) ? (!PlacementProbeFits(array2, mask, num7, num6)) : ((insertShelfOccupancy != null) ? (!insertShelfOccupancy.Fits(item, num7, num6)) : (!Fits(item.Items, num7, num6, used)))))
						{
							ChargeInsert(InsertWork.Stage.ChoiceOrder, item.Items.Length);
							list2.Add((item.Rows, landscape, num6, num7, item.Height, item.Width, Move(item.Items, num7, num6)));
							flag2 = true;
							break;
						}
					}
				}
			}
			if (list2.Count == 0)
			{
				text3 = family.Key;
				break;
			}
			if (_insertionWork != null)
			{
				ChargeInsert(InsertWork.Stage.ChoiceOrder, list2.Sum<(int Rows, int Penalty, int Y, int X, int H, int W, Placement[] Q)>(((int Rows, int Penalty, int Y, int X, int H, int W, Placement[] Q) t) => t.Q.Length));
			}
			(int, int, int, int, int, int, Placement[]) tuple = (from t in list2
				orderby t.Rows, t.Penalty, t.Y, t.X, t.H, t.W
				select t).ThenBy<(int Rows, int Penalty, int Y, int X, int H, int W, Placement[] Q), string>(((int Rows, int Penalty, int Y, int X, int H, int W, Placement[] Q) t) => PoolKey(t.Q), StringComparer.Ordinal).First();
			list.AddRange(tuple.Item7);
			if (array2 != null)
			{
				MarkProbeItems(array2, tuple.Item7);
			}
			insertShelfOccupancy?.Mark(tuple.Item7);
			num = Math.Max(num, tuple.Item3 + tuple.Item5);
			if (!flag)
			{
				num2 = tuple.Item3;
				num3 = tuple.Item5;
			}
		}
		if (text != null)
		{
			_v7ShelfCache[text] = new ReusedShelf(list.Where((Placement q) => _docs.ContainsKey(q.StableId)).ToArray(), list.Count - _p.Fixed.Count, text3);
		}
		string text4 = "global:" + layout + ":" + order + ":" + style;
		if (!_gameTelemetryOff)
		{
			_runs.Add(string.Format("{0}:complete={1}:placed={2}:failed={3}", text4, text3 == null, list.Count - _p.Fixed.Count, text3 ?? "none"));
		}
		if (text3 == null)
		{
			Add(list.Where((Placement q) => _docs.ContainsKey(q.StableId)), text4);
		}
	}

	private static Cell[] Neighbours(Cell c)
	{
		return new Cell[4]
		{
			new Cell(c.X - 1, c.Y),
			new Cell(c.X + 1, c.Y),
			new Cell(c.X, c.Y - 1),
			new Cell(c.X, c.Y + 1)
		};
	}

	private static List<HashSet<Cell>> Components(HashSet<Cell> input)
	{
		HashSet<Cell> hashSet = new HashSet<Cell>(input);
		List<HashSet<Cell>> list = new List<HashSet<Cell>>();
		while (hashSet.Count > 0)
		{
			Cell item = (from c in hashSet
				orderby c.Y, c.X
				select c).First();
			hashSet.Remove(item);
			HashSet<Cell> hashSet2 = new HashSet<Cell> { item };
			Stack<Cell> stack = new Stack<Cell>();
			stack.Push(item);
			while (stack.Count > 0)
			{
				Cell[] array = Neighbours(stack.Pop());
				foreach (Cell item2 in array)
				{
					if (hashSet.Remove(item2))
					{
						hashSet2.Add(item2);
						stack.Push(item2);
					}
				}
			}
			list.Add(hashSet2);
		}
		return list;
	}

	private Metrics Measure(IReadOnlyList<Placement> movable, LayoutPoolKey? knownKey = null)
	{
		LayoutPoolKey key = knownKey ?? MakeLayoutKey(movable);
		if (_metricCache.TryGetValue(key, out Metrics value))
		{
			return value;
		}
		Metrics metrics = MeasureCore(movable);
		_metricCache[key] = metrics;
		return metrics;
	}

	private Metrics MeasureCore(IReadOnlyList<Placement> movable)
	{
		if ((_wordRefill || _defaultVisualActive) && movable.Count == _p.Items.Count)
		{
			return (_fastMetricWorkspace ?? (_fastMetricWorkspace = new FastMetricWorkspace(this))).Measure(movable);
		}
		Placement[] array = (_obstacleVisualActive ? null : _p.Fixed.Concat(movable).ToArray());
		List<GroupMetric> list = new List<GroupMetric>();
		foreach (IGrouping<string, Placement> item2 in movable.GroupBy<Placement, string>(Type, StringComparer.Ordinal).OrderBy<IGrouping<string, Placement>, string>((IGrouping<string, Placement> g) => g.Key, StringComparer.Ordinal))
		{
			Placement[] array2 = item2.ToArray();
			(int, int) tuple = _metrics.Components(array2);
			int item = tuple.Item2;
			bool interlock = array2.Length > 1 && Interlocking(_docs[array2[0].StableId]);
			int mixed = array2.GroupBy<Placement, string>((Placement q) => ShapeKey(_docs[q.StableId]), StringComparer.Ordinal).Sum((IGrouping<string, Placement> g) => (!Interlocking(_docs[g.First().StableId])) ? Math.Max(0, g.Select((Placement q) => q.Mask.Signature).Distinct<string>(StringComparer.Ordinal).Count() - 1) : 0);
			list.Add(new GroupMetric(item2.Key, array2.Length, tuple.Item1, array2.Sum((Placement q) => q.Mask.Area) - item, array2.Select((Placement q) => q.Y).Distinct().Count(), mixed, array2.Count((Placement q) => q.Mask.Width <= q.Mask.Height), interlock, array2.Min((Placement q) => q.X), array2.Min((Placement q) => q.Y), array2.Max((Placement q) => q.Y + q.Mask.Height), array2.Max((Placement q) => q.Mask.Area)));
		}
		if (_obstacleVisualActive)
		{
			_metrics.MeasureObstacleSpace(_p, movable);
		}
		else
		{
			_metrics.MeasureSpace(_p, array);
		}
		int num = 0;
		int num2 = 0;
		for (int num3 = 0; num3 < list.Count; num3++)
		{
			for (int num4 = num3 + 1; num4 < list.Count; num4++)
			{
				GroupMetric groupMetric = list[num3];
				GroupMetric groupMetric2 = list[num4];
				if (Math.Min(groupMetric.Bottom, groupMetric2.Bottom) > Math.Max(groupMetric.Top, groupMetric2.Top))
				{
					int top = groupMetric.Top;
					int bottom = groupMetric.Bottom;
					int top2 = groupMetric2.Top;
					int bottom2 = groupMetric2.Bottom;
					if (top != top2 || bottom != bottom2)
					{
						num++;
					}
				}
				if ((groupMetric.ItemArea > groupMetric2.ItemArea && groupMetric.Top > groupMetric2.Top) || (groupMetric2.ItemArea > groupMetric.ItemArea && groupMetric2.Top > groupMetric.Top))
				{
					num2++;
				}
			}
		}
		int cohortRows = (from q in movable
			where q.Mask.Area >= 4
			group q by (Category: q.Category, Signature: q.Mask.Signature) into g
			where g.Select(Type).Distinct<string>(StringComparer.Ordinal).Count() > 1
			select g).Sum((IGrouping<(string Category, string Signature), Placement> g) => Math.Max(0, g.Select((Placement q) => q.Y).Distinct().Count() - 1));
		double rowDebt = list.Sum((GroupMetric g) => (double)Math.Max(0, g.Rows - (int)Math.Ceiling((double)(g.Count * _minimumWidths[_docs[movable.First((Placement q) => Type(q) == g.Id).StableId]]) / (double)_p.Width)) / (double)g.Count);
		Placement[] source = movable.Where((Placement q) => Anchor(_docs[q.StableId])).ToArray();
		int anchorArea = source.Sum((Placement q) => q.Mask.Area);
		int anchorBottom = (from q in source
			where _interlockAnchors.Contains(q.StableId)
			select q.Y + q.Mask.Height).DefaultIfEmpty().Max();
		int anchorIntrusion = movable.Where((Placement q) => !Anchor(_docs[q.StableId])).Sum((Placement q) => q.Mask.Cells.Count((Cell c) => q.Y + c.Y < anchorBottom));
		int height = ((!_obstacleVisualActive) ? ((array.Length != 0) ? array.Max((Placement q) => q.Y + q.Mask.Height) : 0) : ((movable.Count > 0) ? movable.Max((Placement q) => q.Y + q.Mask.Height) : 0));
		return new Metrics(list.ToArray(), list.Sum((GroupMetric g) => Math.Max(0, g.Regions - 1)), list.Sum((GroupMetric g) => g.DetachedArea), list.Sum((GroupMetric g) => Math.Max(0, g.Rows - 1)), list.Sum((GroupMetric g) => g.Mixed), movable.Count((Placement q) => q.Mask.Width > q.Mask.Height), list.Where((GroupMetric g) => g.Interlock).Sum((GroupMetric g) => g.Portrait), num, list.Sum((GroupMetric g) => g.Left), num2, _metrics.MiddleCount, _metrics.LargestMiddle, height, source.Sum((Placement q) => (double)q.Mask.Area * (double)q.Y), anchorArea, movable.Sum((Placement q) => (double)q.Mask.Area * (double)(q.Y * _p.Width + q.X)), cohortRows, rowDebt, anchorIntrusion);
	}

	private int LargestRectangle(HashSet<Cell> cells)
	{
		int[] array = new int[_p.Width];
		int num = 0;
		for (int i = 0; i < _p.Height; i++)
		{
			for (int j = 0; j < _p.Width; j++)
			{
				array[j] = (cells.Contains(new Cell(j, i)) ? (array[j] + 1) : 0);
			}
			Stack<int> stack = new Stack<int>();
			for (int k = 0; k <= _p.Width; k++)
			{
				int num2 = ((k != _p.Width) ? array[k] : 0);
				while (stack.Count > 0 && array[stack.Peek()] > num2)
				{
					int num3 = stack.Pop();
					int num4 = ((stack.Count > 0) ? (k - stack.Peek() - 1) : k);
					num = Math.Max(num, array[num3] * num4);
				}
				stack.Push(k);
			}
		}
		return num;
	}

	private string Guard(Placement[] candidate)
	{
		if (!ValidateLayout(_p, candidate))
		{
			return "hard-validation";
		}
		return "";
	}

	private double Value(Metrics m)
	{
		int num = Math.Max(1, _p.Items.Count);
		int num2 = Math.Max(1, m.Groups.Length);
		int num3 = _p.Width * _p.Height;
		double num4 = Math.Max(1.0, (double)(num2 * (num2 - 1)) / 2.0);
		int totalArea = _totalArea;
		int usableCount = _usableCount;
		double num5 = (double)(totalArea + _fixedArea) / (double)Math.Max(1, usableCount);
		return 1000.0 * (double)m.Regions / (double)num + 200.0 * (double)m.Detached / (double)Math.Max(1, _totalArea) + 50.0 * m.RowDebt / (double)num2 + 30.0 * (double)m.Mixed / (double)num + 8.0 * (double)m.Landscape / (double)num + 6.0 * m.AnchorY / (double)Math.Max(1, m.AnchorArea) / (double)_p.Height + 2.0 * (double)m.Height / (double)_p.Height + 3.0 * (double)m.Middle / (double)num3 + 2.0 * (double)m.LargestMiddle / (double)num3 + 3.0 * (double)m.CohortRows / (double)num + 4.0 * (1.0 - num5) * (double)m.AnchorIntrusion / (double)Math.Max(1, totalArea - m.AnchorArea) + 0.1 * (double)m.Overlaps / num4 + 0.1 * (double)m.Inversions / num4 + 0.1 * (double)m.Left / (double)(_p.Width * num2) + 0.1 * m.Priority / (double)Math.Max(1, _totalArea) / (double)num3 + 0.5 * (double)(num - m.PortraitInterlock) / (double)num;
	}

	private static string Summary(Metrics m)
	{
		return $"regions={m.Regions},detached={m.Detached},extraRows={m.ExtraRows},mixed={m.Mixed},portraitInterlock={m.PortraitInterlock},anchorY={m.AnchorY},bandOverlaps={m.Overlaps},familyLeft={m.Left},largeInversions={m.Inversions},middle={m.Middle},middleRect={m.LargestMiddle},height={m.Height},cohortRows={m.CohortRows},rowDebt={m.RowDebt:F5},anchorIntrusion={m.AnchorIntrusion}";
	}

	public LayoutResult Solve(LayoutProblem p, IReadOnlyList<Placement>? original = null)
	{
		return CreateSession(p, original).Advance(NodeLimit).Result;
	}

	private PackedTemplate Pack(Template t)
	{
		if (_packed.TryGetValue(t, out PackedTemplate value))
		{
			return value;
		}
		if ((UseBoundedCopyFastPaths || _budgetedInsertWords) && TryBoundedPack(t.Items, _p.Width, _p.Height, out var bits, out var first))
		{
			PackedTemplate packedTemplate = new PackedTemplate(t, bits, first);
			_packed[t] = packedTemplate;
			return packedTemplate;
		}
		HashSet<Cell> hashSet = Cells(t.Items);
		Cell first2 = (from c in hashSet
			orderby c.Y, c.X
			select c).First();
		BigInteger bits2 = 0;
		foreach (Cell item in hashSet)
		{
			bits2 |= BigInteger.One << item.Y * _p.Width + item.X;
		}
		PackedTemplate packedTemplate2 = new PackedTemplate(t, bits2, first2);
		_packed[t] = packedTemplate2;
		return packedTemplate2;
	}

	private static int LowestBit(BigInteger value)
	{
		Span<byte> destination = stackalloc byte[128];
		int bytesWritten;
		ReadOnlySpan<byte> readOnlySpan = (value.TryWriteBytes(destination, out bytesWritten, isUnsigned: true) ? destination.Slice(0, bytesWritten) : ((Span<byte>)value.ToByteArray(isUnsigned: true)));
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			if (readOnlySpan[i] != 0)
			{
				return i * 8 + BitsCompat.TrailingZeroCount(readOnlySpan[i]);
			}
		}
		return -1;
	}

	private static int CountBits(BigInteger value)
	{
		int num = 0;
		byte[] array = value.ToByteArray(isUnsigned: true);
		foreach (byte value2 in array)
		{
			num += BitsCompat.PopCount(value2);
		}
		return num;
	}

	public IReadOnlyDictionary<string, double> FeatureVector(IReadOnlyList<Placement> movable)
	{
		Placement[] array = _p.Fixed.Concat(movable).ToArray();
		int W = _p.Width;
		int H = _p.Height;
		int num = W * H;
		int num2 = Math.Max(1, array.Length);
		int num3 = 0;
		bool[,] usable = _p.Usable;
		int upperBound = usable.GetUpperBound(0);
		int upperBound2 = usable.GetUpperBound(1);
		for (int i = usable.GetLowerBound(0); i <= upperBound; i++)
		{
			for (int j = usable.GetLowerBound(1); j <= upperBound2; j++)
			{
				if (usable[i, j])
				{
					num3++;
				}
			}
		}
		num3 = Math.Max(1, num3);
		Metrics metrics = Measure(movable);
		Dictionary<Cell, Placement> byCell = new Dictionary<Cell, Placement>();
		Placement[] array2 = array;
		foreach (Placement placement in array2)
		{
			foreach (Cell cell in placement.Mask.Cells)
			{
				byCell[new Cell(placement.X + cell.X, placement.Y + cell.Y)] = placement;
			}
		}
		int num4 = 0;
		int num5 = 0;
		int num6 = 0;
		int num7 = 0;
		int num8 = 0;
		int num9 = 0;
		int num10 = 0;
		int num11 = 0;
		int num12 = 0;
		int num13 = 0;
		int num14 = 0;
		double num15 = 0.0;
		List<int> list = new List<int>();
		List<int> list2 = new List<int>();
		SortedDictionary<int, HashSet<int>> sortedDictionary = new SortedDictionary<int, HashSet<int>>();
		IGrouping<string, Placement>[] array3 = array.GroupBy<Placement, string>(Type, StringComparer.Ordinal).ToArray();
		array2 = array;
		foreach (Placement placement2 in array2)
		{
			if (!sortedDictionary.TryGetValue(placement2.Y, out var value))
			{
				value = (sortedDictionary[placement2.Y] = new HashSet<int>());
			}
			foreach (Cell cell2 in placement2.Mask.Cells)
			{
				value.Add(placement2.X + cell2.X);
			}
		}
		(int, int, int)[] array4 = sortedDictionary.Select((KeyValuePair<int, HashSet<int>> kv) => (Y: kv.Key, Left: kv.Value.Min(), Right: kv.Value.Max() + 1)).ToArray();
		for (int num16 = 1; num16 < array4.Length; num16++)
		{
			num14 += Math.Abs(array4[num16].Item2 - array4[num16 - 1].Item2) + Math.Abs(array4[num16].Item3 - array4[num16 - 1].Item3);
		}
		foreach (KeyValuePair<Cell, Placement> item in byCell)
		{
			Cell[] array5 = new Cell[2]
			{
				new Cell(item.Key.X + 1, item.Key.Y),
				new Cell(item.Key.X, item.Key.Y + 1)
			};
			foreach (Cell key in array5)
			{
				if (byCell.TryGetValue(key, out Placement value2) && !(value2.StableId == item.Value.StableId))
				{
					Placement value3 = item.Value;
					if (Type(value3) == Type(value2))
					{
						num4++;
					}
					if (value3.Category == value2.Category)
					{
						num5++;
					}
					else
					{
						num6++;
					}
					if (Type(value3) != Type(value2) && !value3.Category.StartsWith('~') && value3.Category == value2.Category && value3.Y == value2.Y && value3.Mask.Signature == value2.Mask.Signature)
					{
						num7++;
					}
				}
			}
		}
		int y;
		for (y = 0; y < H; y++)
		{
			Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.Ordinal);
			string text = null;
			List<int> list3 = new List<int>();
			for (int num17 = 0; num17 < W; num17++)
			{
				Placement value4;
				string text2 = (byCell.TryGetValue(new Cell(num17, y), out value4) ? Type(value4) : "~empty");
				if (text2 != text)
				{
					dictionary[text2] = dictionary.GetValueOrDefault(text2) + 1;
					text = text2;
				}
				if (value4 != null)
				{
					list3.Add(num17);
				}
			}
			num8 += dictionary.Where((KeyValuePair<string, int> kv) => kv.Key != "~empty").Sum((KeyValuePair<string, int> kv) => Math.Max(0, kv.Value - 1));
			if (list3.Count > 0)
			{
				list.Add(list3[0]);
				list2.Add(list3[list3.Count - 1]);
				int num18 = Enumerable.Range(list3[0], list3[list3.Count - 1] - list3[0] + 1).Count((int x) => _p.Usable[x, y] && !byCell.ContainsKey(new Cell(x, y)));
				num9 += num18;
				num15 += (double)(num18 * (H - y)) / (double)H;
			}
		}
		IGrouping<string, Placement>[] array6 = array3;
		foreach (IGrouping<string, Placement> source in array6)
		{
			IGrouping<int, Placement>[] array7 = (from q in source
				group q by q.Y into g
				orderby g.Key
				select g).ToArray();
			if (source.Count() > 1)
			{
				num10 += array7.Length - 1;
			}
			for (int num19 = 1; num19 < array7.Length; num19++)
			{
				if (array7[num19].Key != array7[num19 - 1].Max((Placement q) => q.Y + q.Mask.Height))
				{
					num11++;
				}
			}
			foreach (IGrouping<int, Placement> item2 in from q in source
				where q.Mask.Area >= 4 || q.Category == "MODULE"
				group q by q.X)
			{
				Placement[] array8 = item2.OrderBy((Placement q) => q.Y).ThenBy<Placement, string>((Placement q) => q.StableId, StringComparer.Ordinal).ToArray();
				for (int num20 = 1; num20 < array8.Length; num20++)
				{
					num12 += ((array8[num20 - 1].Mask.Width != array8[num20].Mask.Width) ? 1 : 0) + ((array8[num20].Y != array8[num20 - 1].Y + array8[num20 - 1].Mask.Height) ? 1 : 0);
				}
			}
		}
		Placement[] array9 = array.Where((Placement q) => q.Mask.Area >= 4 || q.Category == "MODULE").ToArray();
		array2 = array9;
		foreach (Placement a in array2)
		{
			Placement[] array10 = array9.Where((Placement b) => b.Y == a.Y + a.Mask.Height && b.Mask.Width == a.Mask.Width && Math.Max(a.X, b.X) < Math.Min(a.X + a.Mask.Width, b.X + b.Mask.Width)).ToArray();
			if (array10.Length != 0)
			{
				num13 += array10.Min((Placement b) => Math.Abs(a.X - b.X));
			}
		}
		int num21 = array3.Sum((IGrouping<string, Placement> g) => Math.Max(0, InstanceComponents(g.ToArray()) - 1));
		int num22 = array.GroupBy<Placement, string>((Placement q) => q.Category, StringComparer.Ordinal).Sum((IGrouping<string, Placement> g) => Math.Max(0, InstanceComponents(g.ToArray()) - 1));
		double value5 = (from g in array.GroupBy<Placement, string>((Placement q) => q.Category, StringComparer.Ordinal)
			select (double)g.Sum((Placement q) => q.Mask.Area) / (double)Math.Max(1, (g.Max((Placement q) => q.X + q.Mask.Width) - g.Min((Placement q) => q.X)) * (g.Max((Placement q) => q.Y + q.Mask.Height) - g.Min((Placement q) => q.Y)))).DefaultIfEmpty().Average();
		int num23 = array3.Sum((IGrouping<string, Placement> g) => (from q in g
			group q by (q.Mask.Width <= q.Mask.Height) ? ((q.Mask.Width >= q.Mask.Height) ? "square" : "portrait") : "landscape").Max((IGrouping<string, Placement> source3) => source3.Count()));
		HashSet<Cell> free = new HashSet<Cell>();
		for (int num24 = 0; num24 < H; num24++)
		{
			for (int num25 = 0; num25 < W; num25++)
			{
				if (_p.Usable[num25, num24] && !byCell.ContainsKey(new Cell(num25, num24)))
				{
					free.Add(new Cell(num25, num24));
				}
			}
		}
		int num26 = (from c in Components(free)
			where !c.Any((Cell z) => z.X == 0 || z.Y == 0 || z.X == W - 1 || z.Y == H - 1)
			select c).Sum((HashSet<Cell> c) => c.Count);
		int num27 = 0;
		int y2;
		for (y2 = H - 1; y2 >= 0 && Enumerable.Range(0, W).All((int x) => free.Contains(new Cell(x, y2))); y2--)
		{
			num27 += W;
		}
		HashSet<Cell> hashSet2 = new HashSet<Cell>();
		for (int num28 = 0; num28 < W; num28++)
		{
			int num29 = H - 1;
			while (num29 >= 0 && free.Contains(new Cell(num28, num29)))
			{
				hashSet2.Add(new Cell(num28, num29));
				num29--;
			}
		}
		int num30 = LargestRectangle(hashSet2);
		double num31 = 0.0;
		for (int num32 = 1; num32 < list.Count; num32++)
		{
			num31 += (double)(Math.Abs(list[num32] - list[num32 - 1]) + Math.Abs(list2[num32] - list2[num32 - 1]));
		}
		int num33 = Math.Max(1, array.Sum((Placement q) => q.Mask.Area));
		Placement[] source2 = movable.Where((Placement q) => _docs[q.StableId].VisualPriority < 100).ToArray();
		int num34 = Math.Max(1, source2.Sum((Placement q) => q.Mask.Area));
		return new Dictionary<string, double>(StringComparer.Ordinal)
		{
			["typeConnectivity"] = (double)(-num21) / (double)num2,
			["typeRowContinuity"] = (double)(-num10) / (double)num2,
			["adjacentWrapContinuity"] = (double)(-num11) / (double)num2,
			["middleSpace"] = (double)(-metrics.Middle) / (double)num3,
			["largestMiddleSpace"] = (double)(-metrics.LargestMiddle) / (double)num3,
			["columnSeamAlignment"] = (double)(-num13) / (double)(W * num2),
			["rowBoundaryAlignment"] = (double)(-num14) / (double)(2 * W * Math.Max(1, sortedDictionary.Count - 1)),
			["columnContinuity"] = (double)(-num12) / (double)num2,
			["categoryConnectivity"] = (double)(-num22) / (double)num2,
			["categoryCompactness"] = value5,
			["categorySeparation"] = (double)(-num6) / (double)num,
			["typeContact"] = (double)num4 / (double)num,
			["categoryContact"] = (double)num5 / (double)num,
			["sameShapeCohortRowContact"] = (double)num7 / (double)num3,
			["rowRunContinuity"] = (double)(-num8) / (double)num2,
			["directionUniformity"] = (double)num23 / (double)num2,
			["uprightPreference"] = (double)(-array.Count((Placement q) => q.Mask.Width > q.Mask.Height)) / (double)num2,
			["enclosedSpace"] = (double)(-num26) / (double)num,
			["bottomBlank"] = (double)num27 / (double)num,
			["bottomEmptyRectangle"] = (double)num30 / (double)num,
			["interiorRowContinuity"] = (double)(-num9) / (double)num,
			["upperRowContinuity"] = (0.0 - num15) / (double)num,
			["contourAlignment"] = (0.0 - num31) / (double)num,
			["areaTopPriority"] = (0.0 - array.Sum((Placement q) => (double)q.Mask.Area * (double)(q.Y * W + q.X))) / (double)num / (double)num33,
			["anchorTopPriority"] = (0.0 - source2.Sum((Placement q) => (double)q.Mask.Area * (double)(q.Y * W + q.X))) / (double)num / (double)num34
		};
	}

	internal static int InstanceComponents(Placement[] items)
	{
		if (items.Length == 0)
		{
			return 0;
		}
		int[] parent = Enumerable.Range(0, items.Length).ToArray();
		Dictionary<Cell, int> dictionary = new Dictionary<Cell, int>();
		for (int i = 0; i < items.Length; i++)
		{
			foreach (Cell cell in items[i].Mask.Cells)
			{
				dictionary[new Cell(items[i].X + cell.X, items[i].Y + cell.Y)] = i;
			}
		}
		foreach (KeyValuePair<Cell, int> item in dictionary)
		{
			Cell[] array = Neighbours(item.Key);
			foreach (Cell key in array)
			{
				if (dictionary.TryGetValue(key, out var value))
				{
					int num = Find(item.Value);
					int num2 = Find(value);
					if (num != num2)
					{
						parent[num2] = num;
					}
				}
			}
		}
		return Enumerable.Range(0, items.Length).Select(Find).Distinct()
			.Count();
		int Find(int num3)
		{
			while (parent[num3] != num3)
			{
				parent[num3] = parent[parent[num3]];
				num3 = parent[num3];
			}
			return num3;
		}
	}

	private SearchProgress AdvanceRefill(SearchSession session, int nodes, bool rectangular, CancellationToken cancellation)
	{
		StartupLimits startupLimits = _startupLimits;
		if (startupLimits == null)
		{
			if (!cancellation.CanBeCanceled)
			{
				return session.Advance(nodes);
			}
			return session.Advance(nodes, 64, cancellation);
		}
		SearchProgress searchProgress = session.Advance(startupLimits.Nodes(rectangular), 4, startupLimits.Cancellation);
		startupLimits.Observe(rectangular, searchProgress.NewNodes);
		return searchProgress;
	}

	internal static NativeStartupPrewarm.Report WarmNativePaths(CancellationToken token)
	{
		StartupLimits startupLimits = new StartupLimits(token);
		LayoutProblem p = WarmGunFixture();
		Native34Solver native34Solver = new Native34Solver
		{
			UseCompactDefaultLayout = false,
			DefaultOrientationVisuals = true,
			_startupLimits = startupLimits
		};
		using (SearchSession searchSession = native34Solver.CreateSession(p))
		{
			token.ThrowIfCancellationRequested();
			native34Solver.Add(native34Solver._p.Items.Select((LayoutItem i) => At(i, i.OriginalX, i.OriginalY, i.Orientations.First((Orientation o) => o.GameOrientation == 0))), "startup-fixture-only");
			native34Solver.DefaultGunRepairSeeds();
			startupLimits.MainNodes += searchSession.Advance(128, 4, token).NewNodes;
		}
		LayoutProblem p2 = WarmRectFixture();
		Native34Solver native34Solver2 = new Native34Solver
		{
			UseCompactDefaultLayout = false,
			DefaultOrientationVisuals = true,
			_startupLimits = startupLimits
		};
		using (native34Solver2.CreateSession(p2))
		{
			token.ThrowIfCancellationRequested();
			native34Solver2.DefaultRectangularRecovery();
		}
		return new NativeStartupPrewarm.Report(startupLimits.MainNodes, startupLimits.ChildNodes, startupLimits.Gun, startupLimits.Rect, startupLimits.Word);
	}

	private static LayoutProblem WarmGunFixture()
	{
		ShapeMask shapeMask = new ShapeMask(new Cell[10]
		{
			new Cell(0, 0),
			new Cell(1, 0),
			new Cell(0, 1),
			new Cell(1, 1),
			new Cell(0, 2),
			new Cell(1, 2),
			new Cell(2, 2),
			new Cell(0, 3),
			new Cell(1, 3),
			new Cell(2, 3)
		});
		ShapeMask mask = new ShapeMask(shapeMask.RawCells.Select((Cell c) => new Cell(2 - c.X, 3 - c.Y)));
		ShapeMask mask2 = new ShapeMask(shapeMask.RawCells.Select((Cell c) => new Cell(c.Y, 2 - c.X)));
		Orientation[] poses = new Orientation[3]
		{
			new Orientation(0, mask2, Rotated: true),
			new Orientation(1, shapeMask, Rotated: false),
			new Orientation(3, mask, Rotated: false)
		};
		ShapeMask mask3 = WarmMask(2, 2);
		ShapeMask mask4 = WarmMask(1, 1);
		return WarmBoard(8, 7, WarmItem("warm-a1", "warm-a", "FIREARM", 0, 0, poses), WarmItem("warm-a2", "warm-a", "FIREARM", 4, 0, poses), WarmItem("warm-b1", "warm-b", "MATERIAL", 0, 3, mask3), WarmItem("warm-b2", "warm-b", "MATERIAL", 2, 3, mask3), WarmItem("warm-c1", "warm-c", "MATERIAL", 0, 5, mask4), WarmItem("warm-c2", "warm-c", "MATERIAL", 1, 5, mask4), WarmItem("warm-c3", "warm-c", "MATERIAL", 2, 5, mask4));
	}

	private static LayoutProblem WarmRectFixture()
	{
		ShapeMask mask = WarmMask(2, 3);
		ShapeMask mask2 = WarmMask(2, 1);
		return WarmBoard(8, 7, WarmItem("warm-d1", "warm-d", "CONTAINER", 0, 0, mask), WarmItem("warm-d2", "warm-d", "CONTAINER", 2, 0, mask), WarmItem("warm-e1", "warm-e", "MATERIAL", 4, 0, mask2), WarmItem("warm-e2", "warm-e", "MATERIAL", 4, 1, mask2), WarmItem("warm-e3", "warm-e", "MATERIAL", 4, 2, mask2));
	}

	private static ShapeMask WarmMask(int w, int h)
	{
		return new ShapeMask(from j in Enumerable.Range(0, w * h)
			select new Cell(j % w, j / w));
	}

	private static LayoutItem WarmItem(string stable, string id, string cat, int x, int y, ShapeMask mask)
	{
		return WarmItem(stable, id, cat, x, y, new Orientation[1]
		{
			new Orientation(0, mask, mask.Width > mask.Height)
		});
	}

	private static LayoutItem WarmItem(string stable, string id, string cat, int x, int y, Orientation[] poses)
	{
		return new LayoutItem
		{
			StableId = stable,
			ItemId = id,
			PrimaryCategory = cat,
			Categories = new string[1] { cat },
			OriginalX = x,
			OriginalY = y,
			OriginalMask = poses[0].Mask,
			OriginalOrientation = 0,
			Orientations = poses
		};
	}

	private static LayoutProblem WarmBoard(int w, int h, params LayoutItem[] items)
	{
		bool[,] array = new bool[w, h];
		for (int i = 0; i < h; i++)
		{
			for (int j = 0; j < w; j++)
			{
				array[j, i] = true;
			}
		}
		return new LayoutProblem
		{
			Width = w,
			Height = h,
			Usable = array,
			Items = items,
			CategoryOrder = new Dictionary<string, int>(StringComparer.Ordinal)
			{
				["FIREARM"] = 0,
				["CONTAINER"] = 1,
				["MATERIAL"] = 2,
				["~unknown"] = 3
			}
		};
	}

	private Placement[] TranslateObstacleBands(Placement[] original)
	{
		if (original.Length == 0)
		{
			return original;
		}
		ObstaclePolishBoard board = PrepareObstaclePolishBoard(original);
		ObstacleQuality bestQuality = board.Quality();
		if (bestQuality.Narrow == 0 && bestQuality.Internal == 0 && bestQuality.Leading == 0)
		{
			return original;
		}
		Placement[] best = null;
		int[] regions = null;
		int width = _p.Width;
		int remaining = 48;
		(Placement q, int i)[] items;
		foreach (IGrouping<string, (Placement, int)> item6 in original.Select((Placement q, int i) => (q: q, i: i)).GroupBy<(Placement, int), string>(((Placement q, int i) p) => Type(p.q), StringComparer.Ordinal))
		{
			items = item6.ToArray();
			if (items.Any(((Placement q, int i) p) => Anchor(_docs[p.q.StableId]) || p.q.Category == "FIREARM"))
			{
				continue;
			}
			(Placement, int)[] array = items;
			for (int num = 0; num < array.Length; num++)
			{
				Placement item = array[num].Item1;
				board.Stamp(item, 0);
			}
			for (int num2 = 1; num2 <= 3; num2++)
			{
				for (int num3 = -num2; num3 <= num2; num3++)
				{
					int num4 = num2 - Math.Abs(num3);
					Probe(num3, -num4);
					if (num4 != 0)
					{
						Probe(num3, num4);
					}
				}
			}
			array = items;
			for (int num = 0; num < array.Length; num++)
			{
				Placement item2 = array[num].Item1;
				board.Stamp(item2, 1);
			}
			if (remaining == 0)
			{
				break;
			}
		}
		return best ?? original;
		void Probe(int dx, int dy)
		{
			if (remaining != 0 && !items.Any(((Placement q, int i) p) => !board.Fits(p.q, dx, dy)))
			{
				if (regions == null)
				{
					regions = ObstacleRegions();
				}
				(Placement, int)[] array2 = items;
				for (int num5 = 0; num5 < array2.Length; num5++)
				{
					Placement item3 = array2[num5].Item1;
					Cell[] rawCells = item3.Mask.RawCells;
					for (int num6 = 0; num6 < rawCells.Length; num6++)
					{
						Cell cell = rawCells[num6];
						int num7 = (item3.Y + cell.Y) * width + item3.X + cell.X;
						if (regions[num7] != regions[num7 + dy * width + dx])
						{
							return;
						}
					}
				}
				remaining--;
				array2 = items;
				for (int num5 = 0; num5 < array2.Length; num5++)
				{
					Placement item4 = array2[num5].Item1;
					board.Stamp(item4, 1, dx, dy);
				}
				ObstacleQuality obstacleQuality = board.Quality(bestQuality);
				array2 = items;
				for (int num5 = 0; num5 < array2.Length; num5++)
				{
					Placement item5 = array2[num5].Item1;
					board.Stamp(item5, 0, dx, dy);
				}
				if (obstacleQuality.Dominates(bestQuality))
				{
					if (best == null)
					{
						best = new Placement[original.Length];
					}
					Array.Copy(original, best, original.Length);
					array2 = items;
					for (int num5 = 0; num5 < array2.Length; num5++)
					{
						var (placement, num8) = array2[num5];
						best[num8] = placement with
						{
							X = placement.X + dx,
							Y = placement.Y + dy
						};
					}
					bestQuality = obstacleQuality;
				}
			}
		}
	}

	private ObstaclePolishBoard PrepareObstaclePolishBoard(Placement[] layout)
	{
		if (_obstaclePolishBoard == null || _obstaclePolishBoard.Problem != _p)
		{
			_obstaclePolishBoard = new ObstaclePolishBoard(_p);
		}
		_obstaclePolishBoard.Prepare(layout);
		return _obstaclePolishBoard;
	}

	private Placement[] PolishObstacleLayout(Placement[] original, int area = 1)
	{
		if (original.Length == 0)
		{
			return original;
		}
		IEnumerable<IGrouping<string, (Placement, int)>> enumerable = original.Select((Placement item, int i) => (q: item, i: i)).GroupBy<(Placement, int), string>(((Placement q, int i) p) => Type(p.q), StringComparer.Ordinal);
		ObstaclePolishBoard board = PrepareObstaclePolishBoard(original);
		ObstacleQuality reference = board.Quality();
		if (reference.Narrow == 0 && reference.Internal == 0 && reference.Leading == 0)
		{
			return original;
		}
		Placement[] best = null;
		ObstacleQuality bestQuality = reference;
		int[] regions = null;
		int remaining = ((area == 1) ? 96 : 48);
		int w = _p.Width;
		foreach (IGrouping<string, (Placement, int)> item2 in enumerable)
		{
			(Placement q, int i)[] group = item2.ToArray();
			if (group.Any(((Placement q, int i) p) => p.q.Mask.Area != area || Anchor(_docs[p.q.StableId]) || p.q.Category == "FIREARM"))
			{
				continue;
			}
			HashSet<Cell> familyCells = new HashSet<Cell>(group.SelectMany(((Placement q, int i) p) => p.q.Mask.RawCells.Select((Cell c) => new Cell(p.q.X + c.X, p.q.Y + c.Y))));
			int initialPieces = Pieces(familyCells);
			int oldRows = group.Select(((Placement q, int i) p) => p.q.Y).Distinct().Count();
			(Placement, int)[] array = group;
			for (int num = 0; num < array.Length; num++)
			{
				(Placement, int) tuple = array[num];
				Placement q = tuple.Item1;
				int index = tuple.Item2;
				Cell[] rawCells = q.Mask.RawCells;
				for (int num2 = 0; num2 < rawCells.Length; num2++)
				{
					Cell cell = rawCells[num2];
					familyCells.Remove(new Cell(q.X + cell.X, q.Y + cell.Y));
				}
				board.Stamp(q, 0);
				for (int num3 = 1; num3 <= 2; num3++)
				{
					for (int num4 = -num3; num4 <= num3; num4++)
					{
						int num5 = num3 - Math.Abs(num4);
						Probe(num4, -num5);
						if (num5 != 0)
						{
							Probe(num4, num5);
						}
					}
				}
				board.Stamp(q, 1);
				rawCells = q.Mask.RawCells;
				for (int num2 = 0; num2 < rawCells.Length; num2++)
				{
					Cell cell2 = rawCells[num2];
					familyCells.Add(new Cell(q.X + cell2.X, q.Y + cell2.Y));
				}
				if (remaining == 0)
				{
					break;
				}
				void Probe(int dx, int dy)
				{
					if (remaining != 0 && board.Fits(q, dx, dy))
					{
						Cell to = new Cell(q.X + dx, q.Y + dy);
						if (group.Length <= 1 || q.Mask.RawCells.Any((Cell c) => Touches(to.X + c.X, to.Y + c.Y)))
						{
							if (regions == null)
							{
								regions = ObstacleRegions();
							}
							Cell[] rawCells2 = q.Mask.RawCells;
							int num6;
							for (num6 = 0; num6 < rawCells2.Length; num6++)
							{
								Cell cell3 = rawCells2[num6];
								if (regions[(q.Y + cell3.Y) * w + q.X + cell3.X] != regions[(to.Y + cell3.Y) * w + to.X + cell3.X])
								{
									return;
								}
							}
							num6 = remaining;
							remaining = num6 - 1;
							board.Stamp(q, 1, dx, dy);
							ObstacleQuality obstacleQuality = board.Quality(bestQuality);
							board.Stamp(q, 0, dx, dy);
							if (obstacleQuality.Dominates(bestQuality))
							{
								rawCells2 = q.Mask.RawCells;
								for (num6 = 0; num6 < rawCells2.Length; num6++)
								{
									Cell cell4 = rawCells2[num6];
									familyCells.Add(new Cell(to.X + cell4.X, to.Y + cell4.Y));
								}
								int num7 = ((to.Y == q.Y) ? oldRows : (oldRows - ((group.Count(((Placement q, int i) p) => p.q.Y == q.Y) == 1) ? 1 : 0) + (group.All(((Placement q, int i) p) => p.q.Y != to.Y) ? 1 : 0)));
								bool flag = Pieces(familyCells) <= initialPieces && (num7 <= oldRows || obstacleQuality.Square > reference.Square);
								rawCells2 = q.Mask.RawCells;
								for (num6 = 0; num6 < rawCells2.Length; num6++)
								{
									Cell cell5 = rawCells2[num6];
									familyCells.Remove(new Cell(to.X + cell5.X, to.Y + cell5.Y));
								}
								if (flag)
								{
									if (best == null)
									{
										best = new Placement[original.Length];
									}
									Array.Copy(original, best, original.Length);
									best[index] = q with
									{
										X = to.X,
										Y = to.Y
									};
									bestQuality = obstacleQuality;
								}
							}
						}
					}
				}
			}
			if (remaining == 0)
			{
				break;
			}
			bool Touches(int x, int y)
			{
				if (!familyCells.Contains(new Cell(x - 1, y)) && !familyCells.Contains(new Cell(x + 1, y)) && !familyCells.Contains(new Cell(x, y - 1)))
				{
					return familyCells.Contains(new Cell(x, y + 1));
				}
				return true;
			}
		}
		return best ?? original;
		static IEnumerable<Cell> Neighbors(Cell c)
		{
			yield return new Cell(c.X - 1, c.Y);
			yield return new Cell(c.X + 1, c.Y);
			yield return new Cell(c.X, c.Y - 1);
			yield return new Cell(c.X, c.Y + 1);
		}
		static int Pieces(HashSet<Cell> cells)
		{
			HashSet<Cell> hashSet = new HashSet<Cell>(cells);
			Queue<Cell> queue = new Queue<Cell>();
			int num6 = 0;
			while (hashSet.Count > 0)
			{
				Cell item = hashSet.First();
				hashSet.Remove(item);
				queue.Enqueue(item);
				num6++;
				while (queue.Count > 0)
				{
					foreach (Cell item3 in Neighbors(queue.Dequeue()))
					{
						if (hashSet.Remove(item3))
						{
							queue.Enqueue(item3);
						}
					}
				}
			}
			return num6;
		}
	}

	private Placement[] SelectLessFragmented(IReadOnlyList<Ranked> ranked, Ranked selected, Placement[] original)
	{
		if (original.Length == 0 || ranked.Count < 2)
		{
			return original;
		}
		ObstaclePolishBoard obstaclePolishBoard = PrepareObstaclePolishBoard(original);
		ObstacleQuality obstacleQuality = obstaclePolishBoard.Quality();
		if (obstacleQuality.Narrow == 0 && obstacleQuality.Internal == 0 && obstacleQuality.Leading == 0)
		{
			return original;
		}
		Placement[] array = original;
		ObstacleQuality obstacleQuality2 = obstacleQuality;
		int[] regions = null;
		Dictionary<string, (int Pieces, int Rows)> groups = null;
		int originalExtraRows = 0;
		int w = _p.Width;
		foreach (Ranked item in ranked.Take(24))
		{
			Placement[] q = item.Q;
			if (item == selected || q.Length != original.Length || item.M.Regions > selected.M.Regions || item.M.Mixed > selected.M.Mixed || item.M.Detached > selected.M.Detached || !SameShapesAndAnchors(q))
			{
				continue;
			}
			Placement[] array2 = array;
			foreach (Placement q2 in array2)
			{
				obstaclePolishBoard.Stamp(q2, 0);
			}
			array2 = q;
			foreach (Placement q3 in array2)
			{
				obstaclePolishBoard.Stamp(q3, 1);
			}
			ObstacleQuality obstacleQuality3 = obstaclePolishBoard.Quality(obstacleQuality2);
			if (!obstacleQuality3.Dominates(obstacleQuality2) || !WithinRegions(q) || !GroupsRemainTogether(q, obstacleQuality3.Square > obstacleQuality.Square))
			{
				array2 = q;
				foreach (Placement q4 in array2)
				{
					obstaclePolishBoard.Stamp(q4, 0);
				}
				array2 = array;
				foreach (Placement q5 in array2)
				{
					obstaclePolishBoard.Stamp(q5, 1);
				}
			}
			else
			{
				array = q;
				obstacleQuality2 = obstacleQuality3;
			}
		}
		return array;
		bool GroupsRemainTogether(Placement[] candidate, bool largerSquare)
		{
			if (groups == null)
			{
				groups = ObstacleTypePieces(original);
				originalExtraRows = groups.Values.Sum(((int Pieces, int Rows) x) => x.Rows - 1);
			}
			Dictionary<string, (int, int)> dictionary = ObstacleTypePieces(candidate);
			foreach (KeyValuePair<string, (int, int)> item2 in dictionary)
			{
				(int, int) tuple = groups[item2.Key];
				if (item2.Value.Item1 > tuple.Item1 || (!largerSquare && item2.Value.Item2 > tuple.Item2))
				{
					return false;
				}
			}
			return dictionary.Values.Sum<(int, int)>(((int Pieces, int Rows) x) => x.Rows - 1) <= originalExtraRows + (largerSquare ? 1 : 0);
		}
		bool SameShapesAndAnchors(Placement[] candidate)
		{
			for (int j = 0; j < candidate.Length; j++)
			{
				Placement placement = original[j];
				Placement placement2 = candidate[j];
				if (placement.StableId != placement2.StableId || placement.GameOrientation != placement2.GameOrientation || placement.Mask.Signature != placement2.Mask.Signature)
				{
					return false;
				}
				if ((placement.X != placement2.X || placement.Y != placement2.Y) && (placement.Category == "FIREARM" || Anchor(_docs[placement.StableId])))
				{
					return false;
				}
			}
			return true;
		}
		bool WithinRegions(Placement[] candidate)
		{
			if (regions == null)
			{
				regions = ObstacleRegions();
			}
			for (int j = 0; j < candidate.Length; j++)
			{
				Placement placement = original[j];
				Placement placement2 = candidate[j];
				Cell[] rawCells = placement.Mask.RawCells;
				for (int k = 0; k < rawCells.Length; k++)
				{
					Cell cell = rawCells[k];
					if (regions[(placement.Y + cell.Y) * w + placement.X + cell.X] != regions[(placement2.Y + cell.Y) * w + placement2.X + cell.X])
					{
						return false;
					}
				}
			}
			return true;
		}
	}

	private Dictionary<string, (int Pieces, int Rows)> ObstacleTypePieces(Placement[] q)
	{
		Dictionary<string, (int, int)> dictionary = new Dictionary<string, (int, int)>(StringComparer.Ordinal);
		int width = _p.Width;
		Stack<int> stack = new Stack<int>();
		foreach (IGrouping<string, Placement> item2 in q.GroupBy<Placement, string>(Type, StringComparer.Ordinal))
		{
			HashSet<int> hashSet = new HashSet<int>();
			HashSet<int> hashSet2 = new HashSet<int>();
			foreach (Placement item3 in item2)
			{
				hashSet2.Add(item3.Y);
				Cell[] rawCells = item3.Mask.RawCells;
				for (int i = 0; i < rawCells.Length; i++)
				{
					Cell cell = rawCells[i];
					hashSet.Add((item3.Y + cell.Y) * width + item3.X + cell.X);
				}
			}
			int num = 0;
			while (hashSet.Count > 0)
			{
				int item = hashSet.First();
				hashSet.Remove(item);
				stack.Push(item);
				num++;
				while (stack.Count > 0)
				{
					int num2 = stack.Pop();
					int num3 = num2 % width;
					if (num3 > 0 && hashSet.Remove(num2 - 1))
					{
						stack.Push(num2 - 1);
					}
					if (num3 + 1 < width && hashSet.Remove(num2 + 1))
					{
						stack.Push(num2 + 1);
					}
					if (hashSet.Remove(num2 - width))
					{
						stack.Push(num2 - width);
					}
					if (hashSet.Remove(num2 + width))
					{
						stack.Push(num2 + width);
					}
				}
			}
			dictionary.Add(item2.Key, (num, hashSet2.Count));
		}
		return dictionary;
	}

	private Ranked ChooseObstacleRoom(IReadOnlyList<Ranked> ranked, Ranked original)
	{
		DefaultScoreBoard defaultScoreBoard = ScoreBoard(original.Q);
		(int, int, int) tuple = defaultScoreBoard.FreeGeometry();
		int num = original.M.Middle + defaultScoreBoard.LeadingSegmentGaps();
		if (tuple.Item2 >= 4 && num == 0)
		{
			return original;
		}
		int[] regions = null;
		int w = _p.Width;
		Ranked ranked2 = original;
		int item = tuple.Item2;
		int num2 = num;
		int item2 = tuple.Item3;
		foreach (Ranked item3 in ranked.Take(96))
		{
			if (item3.Key == original.Key || item3.M.Regions > original.M.Regions || item3.M.Detached > original.M.Detached || item3.M.Mixed > original.M.Mixed || item3.M.ExtraRows > original.M.ExtraRows + 1 || item3.M.Landscape > original.M.Landscape)
			{
				continue;
			}
			DefaultScoreBoard defaultScoreBoard2 = ScoreBoard(item3.Q);
			(int, int, int) tuple2 = defaultScoreBoard2.FreeGeometry();
			if (tuple2.Item2 >= tuple.Item2 && tuple2.Item3 >= tuple.Item3)
			{
				int num3 = item3.M.Middle + defaultScoreBoard2.LeadingSegmentGaps();
				bool num4 = Math.Min(4, tuple2.Item2) > Math.Min(4, tuple.Item2) && num3 <= num + 1;
				bool flag = num3 + 2 <= num && item3.M.ExtraRows <= original.M.ExtraRows;
				if ((num4 || flag) && SameStaticRegions(item3.Q) && (ranked2 == original || tuple2.Item2 > item || (tuple2.Item2 == item && (num3 < num2 || (num3 == num2 && tuple2.Item3 > item2)))))
				{
					ranked2 = item3;
					item = tuple2.Item2;
					num2 = num3;
					item2 = tuple2.Item3;
				}
			}
		}
		return ranked2;
		bool SameStaticRegions(Placement[] candidate)
		{
			if (regions == null)
			{
				regions = ObstacleRegions();
			}
			for (int i = 0; i < candidate.Length; i++)
			{
				Placement placement = original.Q[i];
				Placement placement2 = candidate[i];
				if (placement.StableId != placement2.StableId)
				{
					return false;
				}
				int num5 = regions[(placement.Y + placement.Mask.RawCells[0].Y) * w + placement.X + placement.Mask.RawCells[0].X];
				Cell[] rawCells = placement.Mask.RawCells;
				for (int j = 0; j < rawCells.Length; j++)
				{
					Cell cell = rawCells[j];
					if (regions[(placement.Y + cell.Y) * w + placement.X + cell.X] != num5)
					{
						return false;
					}
				}
				rawCells = placement2.Mask.RawCells;
				for (int j = 0; j < rawCells.Length; j++)
				{
					Cell cell2 = rawCells[j];
					if (regions[(placement2.Y + cell2.Y) * w + placement2.X + cell2.X] != num5)
					{
						return false;
					}
				}
			}
			return true;
		}
	}

	private int[] ObstacleRegions()
	{
		if (_obstacleRegionMap != null && _obstacleRegionProblem == _p)
		{
			return _obstacleRegionMap;
		}
		int width = _p.Width;
		int height = _p.Height;
		int[] cells = new int[width * height];
		int[] queue = new int[cells.Length];
		for (int i = 0; i < height; i++)
		{
			for (int j = 0; j < width; j++)
			{
				if (!_p.Usable[j, i])
				{
					cells[i * width + j] = -1;
				}
			}
		}
		foreach (Placement item in _p.Fixed)
		{
			Cell[] rawCells = item.Mask.RawCells;
			for (int k = 0; k < rawCells.Length; k++)
			{
				Cell cell = rawCells[k];
				cells[(item.Y + cell.Y) * width + item.X + cell.X] = -1;
			}
		}
		int id = 0;
		for (int l = 0; l < cells.Length; l++)
		{
			if (cells[l] != 0)
			{
				continue;
			}
			int num = 0;
			int tail = 0;
			id++;
			Mark(l);
			while (num < tail)
			{
				int num2 = queue[num++];
				int num3 = num2 % width;
				int num4 = num2 / width;
				if (num3 > 0)
				{
					Mark(num2 - 1);
				}
				if (num3 + 1 < width)
				{
					Mark(num2 + 1);
				}
				if (num4 > 0)
				{
					Mark(num2 - width);
				}
				if (num4 + 1 < height)
				{
					Mark(num2 + width);
				}
			}
			void Mark(int at)
			{
				if (cells[at] == 0)
				{
					cells[at] = id;
					queue[tail++] = at;
				}
			}
		}
		_obstacleRegionProblem = _p;
		return _obstacleRegionMap = cells;
	}

	private static bool CanOmitPrivateChildScore(LayoutProblem p)
	{
		long num = (long)p.Width * (long)p.Height;
		long num2 = (long)p.Items.Count + (long)p.Fixed.Count;
		if (num <= 32768 && num2 <= 32768 && num * num2 <= int.MaxValue && num2 * num2 <= int.MaxValue && p.Items.All((LayoutItem i) => i.PrimaryCategory != null))
		{
			return p.Fixed.All((Placement q) => q.Category != null);
		}
		return false;
	}

	private static LayoutScore ValidatePrivateChildProblem(LayoutProblem p)
	{
		DeterministicSolver.ValidateProblem(p);
		return default(LayoutScore);
	}

	private IReadOnlyDictionary<string, double> RankFeatures(IReadOnlyList<Placement> movable)
	{
		return RankFeaturesKnown(movable, Measure(movable));
	}

	private IReadOnlyDictionary<string, double> RankFeaturesKnown(IReadOnlyList<Placement> movable, Metrics m)
	{
		RankGroupingWorkspace rankGroupingWorkspace = _rankGroups ?? (_rankGroups = new RankGroupingWorkspace(this));
		rankGroupingWorkspace.Prepare(movable);
		Placement[] all = rankGroupingWorkspace.All;
		int width = _p.Width;
		int height = _p.Height;
		int num = width * height;
		int num2 = Math.Max(1, all.Length);
		int num3 = Math.Max(1, _usableCount);
		RankFeatureBoard rankFeatureBoard = _rankBoard;
		if (rankFeatureBoard == null || rankFeatureBoard.Problem != _p)
		{
			rankFeatureBoard = (_rankBoard = new RankFeatureBoard(this, _p));
		}
		rankFeatureBoard.Prepare(all);
		(int Type, int Category, int Interleaved, int Cohort) tuple = rankFeatureBoard.ContactMetrics();
		int item = tuple.Type;
		int item2 = tuple.Category;
		int item3 = tuple.Interleaved;
		int item4 = tuple.Cohort;
		int rowRunBreaks = rankFeatureBoard.RowRunBreaks;
		int rowGaps = rankFeatureBoard.RowGaps;
		int extraRows = rankGroupingWorkspace.ExtraRows;
		int wraps = rankGroupingWorkspace.Wraps;
		int columnBreaks = rankGroupingWorkspace.ColumnBreaks;
		int seams = rankGroupingWorkspace.Seams;
		int startRowDrift = rankFeatureBoard.StartRowDrift;
		double upperGaps = rankFeatureBoard.UpperGaps;
		double compactness = rankGroupingWorkspace.Compactness;
		double contour = rankFeatureBoard.Contour;
		int num4 = 0;
		int num5 = 0;
		int uniform;
		int num6;
		int num7;
		int num8;
		int num9;
		int num10;
		checked
		{
			foreach (RankTypeGroup type in rankGroupingWorkspace.Types)
			{
				num4 += Math.Max(0, rankFeatureBoard.ComponentsList(type.Items) - 1);
			}
			foreach (RankGroup category in rankGroupingWorkspace.Categories)
			{
				num5 += Math.Max(0, rankFeatureBoard.ComponentsList(category.Items) - 1);
			}
			uniform = rankGroupingWorkspace.Uniform;
			num6 = rankFeatureBoard.EnclosedFree();
			num7 = rankFeatureBoard.BottomBlank();
			num8 = rankFeatureBoard.BottomRectangle();
			num9 = Math.Max(1, rankGroupingWorkspace.TotalArea);
			num10 = Math.Max(1, rankGroupingWorkspace.AnchorArea);
		}
		return new Dictionary<string, double>(StringComparer.Ordinal)
		{
			["typeConnectivity"] = (double)(-num4) / (double)num2,
			["typeRowContinuity"] = (double)(-extraRows) / (double)num2,
			["adjacentWrapContinuity"] = (double)(-wraps) / (double)num2,
			["middleSpace"] = (double)(-m.Middle) / (double)num3,
			["largestMiddleSpace"] = (double)(-m.LargestMiddle) / (double)num3,
			["columnSeamAlignment"] = (double)(-seams) / (double)(width * num2),
			["rowBoundaryAlignment"] = (double)(-startRowDrift) / (double)(2 * width * Math.Max(1, rankFeatureBoard.StartRowCount - 1)),
			["columnContinuity"] = (double)(-columnBreaks) / (double)num2,
			["categoryConnectivity"] = (double)(-num5) / (double)num2,
			["categoryCompactness"] = compactness,
			["categorySeparation"] = (double)(-item3) / (double)num,
			["typeContact"] = (double)item / (double)num,
			["categoryContact"] = (double)item2 / (double)num,
			["sameShapeCohortRowContact"] = (double)item4 / (double)num3,
			["rowRunContinuity"] = (double)(-rowRunBreaks) / (double)num2,
			["directionUniformity"] = (double)uniform / (double)num2,
			["uprightPreference"] = (double)(-rankGroupingWorkspace.Landscape) / (double)num2,
			["enclosedSpace"] = (double)(-num6) / (double)num,
			["bottomBlank"] = (double)num7 / (double)num,
			["bottomEmptyRectangle"] = (double)num8 / (double)num,
			["interiorRowContinuity"] = (double)(-rowGaps) / (double)num,
			["upperRowContinuity"] = (0.0 - upperGaps) / (double)num,
			["contourAlignment"] = (0.0 - contour) / (double)num,
			["areaTopPriority"] = (0.0 - rankGroupingWorkspace.TotalPriority) / (double)num / (double)num9,
			["anchorTopPriority"] = (0.0 - rankGroupingWorkspace.AnchorPriority) / (double)num / (double)num10
		};
	}

	private IReadOnlyDictionary<string, double> RankFeaturesKnownOriginal(IReadOnlyList<Placement> movable, Metrics m)
	{
		Placement[] array = _p.Fixed.Concat(movable).ToArray();
		int W = _p.Width;
		int height = _p.Height;
		int num = W * height;
		int num2 = Math.Max(1, array.Length);
		int num3 = 0;
		bool[,] usable = _p.Usable;
		int upperBound = usable.GetUpperBound(0);
		int upperBound2 = usable.GetUpperBound(1);
		for (int i = usable.GetLowerBound(0); i <= upperBound; i++)
		{
			for (int j = usable.GetLowerBound(1); j <= upperBound2; j++)
			{
				if (usable[i, j])
				{
					num3++;
				}
			}
		}
		num3 = Math.Max(1, num3);
		RankFeatureBoard byCell = _rankBoard;
		if (byCell == null || byCell.Problem != _p)
		{
			_rankBoard = (byCell = new RankFeatureBoard(this, _p));
		}
		byCell.Prepare(array);
		int num4 = 0;
		int num5 = 0;
		int num6 = 0;
		int num7 = 0;
		int num8 = 0;
		int num9 = 0;
		int num10 = 0;
		int num11 = 0;
		int num12 = 0;
		int num13 = 0;
		int num14 = 0;
		double num15 = 0.0;
		IGrouping<string, Placement>[] array2 = array.GroupBy<Placement, string>(Type, StringComparer.Ordinal).ToArray();
		IGrouping<string, Placement>[] source = array.GroupBy<Placement, string>((Placement q) => q.Category, StringComparer.Ordinal).ToArray();
		num14 = byCell.StartRowDrift;
		(int Type, int Category, int Interleaved, int Cohort) tuple = byCell.ContactMetrics();
		num4 = tuple.Type;
		num5 = tuple.Category;
		num6 = tuple.Interleaved;
		num7 = tuple.Cohort;
		num8 = byCell.RowRunBreaks;
		num9 = byCell.RowGaps;
		num15 = byCell.UpperGaps;
		IGrouping<string, Placement>[] array3 = array2;
		foreach (IGrouping<string, Placement> source2 in array3)
		{
			IGrouping<int, Placement>[] array4 = (from q in source2
				group q by q.Y into g
				orderby g.Key
				select g).ToArray();
			if (source2.Count() > 1)
			{
				num10 += array4.Length - 1;
			}
			for (int num16 = 1; num16 < array4.Length; num16++)
			{
				if (array4[num16].Key != array4[num16 - 1].Max((Placement q) => q.Y + q.Mask.Height))
				{
					num11++;
				}
			}
			foreach (IGrouping<int, Placement> item in from q in source2
				where q.Mask.Area >= 4 || q.Category == "MODULE"
				group q by q.X)
			{
				Placement[] array5 = item.OrderBy((Placement q) => q.Y).ThenBy<Placement, string>((Placement q) => q.StableId, StringComparer.Ordinal).ToArray();
				for (int num17 = 1; num17 < array5.Length; num17++)
				{
					num12 += ((array5[num17 - 1].Mask.Width != array5[num17].Mask.Width) ? 1 : 0) + ((array5[num17].Y != array5[num17 - 1].Y + array5[num17 - 1].Mask.Height) ? 1 : 0);
				}
			}
		}
		Placement[] array6 = array.Where((Placement q) => q.Mask.Area >= 4 || q.Category == "MODULE").ToArray();
		Dictionary<(int, int), List<Placement>> dictionary = new Dictionary<(int, int), List<Placement>>();
		Placement[] array7 = array6;
		foreach (Placement placement in array7)
		{
			(int, int) key = (placement.Y, placement.Mask.Width);
			if (!dictionary.TryGetValue(key, out var value))
			{
				dictionary.Add(key, value = new List<Placement>());
			}
			value.Add(placement);
		}
		array7 = array6;
		foreach (Placement placement2 in array7)
		{
			if (!dictionary.TryGetValue((placement2.Y + placement2.Mask.Height, placement2.Mask.Width), out var value2))
			{
				continue;
			}
			int num18 = int.MaxValue;
			foreach (Placement item2 in value2)
			{
				if (Math.Max(placement2.X, item2.X) < Math.Min(placement2.X + placement2.Mask.Width, item2.X + item2.Mask.Width))
				{
					num18 = Math.Min(num18, Math.Abs(placement2.X - item2.X));
				}
			}
			if (num18 != int.MaxValue)
			{
				num13 += num18;
			}
		}
		int num19 = array2.Sum((IGrouping<string, Placement> g) => Math.Max(0, byCell.Components(g.ToArray()) - 1));
		int num20 = source.Sum((IGrouping<string, Placement> g) => Math.Max(0, byCell.Components(g.ToArray()) - 1));
		double value3 = source.Select((IGrouping<string, Placement> g) => (double)g.Sum((Placement q) => q.Mask.Area) / (double)Math.Max(1, (g.Max((Placement q) => q.X + q.Mask.Width) - g.Min((Placement q) => q.X)) * (g.Max((Placement q) => q.Y + q.Mask.Height) - g.Min((Placement q) => q.Y)))).DefaultIfEmpty().Average();
		int num21 = array2.Sum((IGrouping<string, Placement> g) => (from q in g
			group q by (q.Mask.Width <= q.Mask.Height) ? ((q.Mask.Width >= q.Mask.Height) ? "square" : "portrait") : "landscape").Max((IGrouping<string, Placement> source4) => source4.Count()));
		int num22 = byCell.EnclosedFree();
		int num23 = byCell.BottomBlank();
		int num24 = byCell.BottomRectangle();
		double contour = byCell.Contour;
		int num25 = Math.Max(1, array.Sum((Placement q) => q.Mask.Area));
		Placement[] source3 = movable.Where((Placement q) => _docs[q.StableId].VisualPriority < 100).ToArray();
		int num26 = Math.Max(1, source3.Sum((Placement q) => q.Mask.Area));
		return new Dictionary<string, double>(StringComparer.Ordinal)
		{
			["typeConnectivity"] = (double)(-num19) / (double)num2,
			["typeRowContinuity"] = (double)(-num10) / (double)num2,
			["adjacentWrapContinuity"] = (double)(-num11) / (double)num2,
			["middleSpace"] = (double)(-m.Middle) / (double)num3,
			["largestMiddleSpace"] = (double)(-m.LargestMiddle) / (double)num3,
			["columnSeamAlignment"] = (double)(-num13) / (double)(W * num2),
			["rowBoundaryAlignment"] = (double)(-num14) / (double)(2 * W * Math.Max(1, byCell.StartRowCount - 1)),
			["columnContinuity"] = (double)(-num12) / (double)num2,
			["categoryConnectivity"] = (double)(-num20) / (double)num2,
			["categoryCompactness"] = value3,
			["categorySeparation"] = (double)(-num6) / (double)num,
			["typeContact"] = (double)num4 / (double)num,
			["categoryContact"] = (double)num5 / (double)num,
			["sameShapeCohortRowContact"] = (double)num7 / (double)num3,
			["rowRunContinuity"] = (double)(-num8) / (double)num2,
			["directionUniformity"] = (double)num21 / (double)num2,
			["uprightPreference"] = (double)(-array.Count((Placement q) => q.Mask.Width > q.Mask.Height)) / (double)num2,
			["enclosedSpace"] = (double)(-num22) / (double)num,
			["bottomBlank"] = (double)num23 / (double)num,
			["bottomEmptyRectangle"] = (double)num24 / (double)num,
			["interiorRowContinuity"] = (double)(-num9) / (double)num,
			["upperRowContinuity"] = (0.0 - num15) / (double)num,
			["contourAlignment"] = (0.0 - contour) / (double)num,
			["areaTopPriority"] = (0.0 - array.Sum((Placement q) => (double)q.Mask.Area * (double)(q.Y * W + q.X))) / (double)num / (double)num25,
			["anchorTopPriority"] = (0.0 - source3.Sum((Placement q) => (double)q.Mask.Area * (double)(q.Y * W + q.X))) / (double)num / (double)num26
		};
		string Type(Placement item)
		{
			return byCell.TypeOf(item);
		}
	}

	private List<Ranked> RankAndRetain()
	{
		SearchSession? activeSession = _activeSession;
		if (((activeSession == null || !activeSession.FreshOnly) && _defaultVisualActive && _p.Fixed.Count == 0) || !CanRankPrefix())
		{
			return RankAndRetainFull();
		}
		List<Ranked> list = _pool.Keys.Select(Rank).ToList();
		list.Sort((Ranked a, Ranked b) => a.Value.CompareTo(b.Value));
		Comparer<Ranked> comparer = Comparer<Ranked>.Create(CompareRank);
		int num = 0;
		while (num < Math.Min(256, list.Count))
		{
			int num2;
			for (num2 = num + 1; num2 < list.Count && list[num2].Value.CompareTo(list[num].Value) == 0; num2++)
			{
			}
			if (num2 - num > 1)
			{
				list.Sort(num, num2 - num, comparer);
			}
			num = num2;
		}
		if (_defaultVisualActive && list.Count > 256)
		{
			InvalidateBestAfterPrune();
		}
		foreach (Ranked item in list.Skip(256))
		{
			_pool.Remove(item.Key);
		}
		return list;
	}

	private bool CanRankPrefix()
	{
		long num = Math.Max(1L, (long)_p.Items.Count + (long)_p.Fixed.Count);
		if (_defaultVisualActive && _pool.Count > 256 && _p.Width * num <= int.MaxValue && 2L * (long)_p.Width * _p.Height <= int.MaxValue && _p.Items.All((LayoutItem i) => i.PrimaryCategory != null))
		{
			return _p.Fixed.All((Placement q) => q.Category != null);
		}
		return false;
	}

	private List<Ranked> RankAndRetainFull()
	{
		List<Ranked> list = _pool.Keys.Select(Rank).ToList();
		list.Sort(CompareRank);
		if (_defaultVisualActive && list.Count > 256)
		{
			InvalidateBestAfterPrune();
		}
		foreach (Ranked item in list.Skip(256))
		{
			_pool.Remove(item.Key);
		}
		return list;
	}

	private void TraceRetained(List<Ranked> ranks, Ranked? best)
	{
		if (!_wordRefill && !_defaultVisualActive)
		{
			CandidateRecords = (from r in ranks.Take(256)
				select new CandidateTrace(Hash(r.Key.Text), _pool[r.Key].Generators.ToArray(), Valid: true, (r == best) ? "" : "ranked-lower", Summary(r.M), r == best)).ToArray();
			return;
		}
		SHA256 hasher = SHA256.Create();
		try
		{
			CandidateRecords = (from r in ranks.Take(256)
				select new CandidateTrace(r.Signature ?? (r.Signature = FingerprintHashCompat.UpperHex(hasher.ComputeHash(Encoding.UTF8.GetBytes(r.Key.Text)))), _pool[r.Key].Generators.ToArray(), Valid: true, (r == best) ? "" : "ranked-lower", Summary(r.M), r == best)).ToArray();
		}
		finally
		{
			if (hasher != null)
			{
				((IDisposable)hasher).Dispose();
			}
		}
	}

	private void ReuseRefillTemplates(Native34Solver? previous)
	{
		if (previous == null)
		{
			return;
		}
		_templateLookup = null;
		foreach (KeyValuePair<string, List<Template>> template in previous._templates)
		{
			_templates[template.Key] = template.Value;
		}
		foreach (KeyValuePair<Template, PackedTemplate> item in previous._packed)
		{
			_packed[item.Key] = item.Value;
		}
		foreach (KeyValuePair<string, bool> item2 in previous._interlockCache)
		{
			_interlockCache[item2.Key] = item2.Value;
		}
		foreach (KeyValuePair<(string, string), Orientation[]> item3 in previous._optionCache)
		{
			_optionCache[item3.Key] = item3.Value;
		}
		if (!_deferMaterializationEnabled || previous._p.Width != _p.Width || previous._wordMaskCache == null)
		{
			return;
		}
		_wordMaskCache = new Dictionary<PackedTemplate, RefillWordMask>(ManagedReferenceComparer<PackedTemplate>.Instance);
		foreach (KeyValuePair<PackedTemplate, RefillWordMask> item4 in previous._wordMaskCache)
		{
			_wordMaskCache.Add(item4.Key, new RefillWordMask(item4.Value.Words));
		}
	}

	private RefillPrefix? CaptureRefillPrefix(SearchProgress progress, int remaining)
	{
		if (progress.TotalCandidates != _pool.Count || _pool.Count > 256)
		{
			return null;
		}
		int num = 0;
		foreach (var value in _pool.Values)
		{
			num += value.Q.Length;
			if (num > remaining)
			{
				return null;
			}
		}
		return new RefillPrefix(_pool.Select<KeyValuePair<LayoutPoolKey, (Placement[], SortedSet<string>)>, RefillProposal>((KeyValuePair<LayoutPoolKey, (Placement[] Q, SortedSet<string> Generators)> r) => new RefillProposal(r.Key, r.Value.Q, r.Value.Generators.ToArray(), _rankCache[r.Key].M, _rankCache[r.Key].Value, _rankCache[r.Key].Signature)).ToArray(), num);
	}

	private LayoutResult ReplayRefillPrefix(RefillPrefix prefix)
	{
		RefillProposal[] proposals = prefix.Proposals;
		foreach (RefillProposal refillProposal in proposals)
		{
			string[] generators = refillProposal.Generators;
			foreach (string generator in generators)
			{
				Add(refillProposal.Q, generator, refillProposal.Key);
			}
			_metricCache[refillProposal.Key] = refillProposal.M;
			_rankCache[refillProposal.Key] = new Ranked
			{
				Key = refillProposal.Key,
				Q = _pool[refillProposal.Key].Q,
				M = refillProposal.M,
				Value = refillProposal.Value,
				Signature = refillProposal.Signature
			};
		}
		List<Ranked> list = RankAndRetain();
		Ranked ranked = list.FirstOrDefault();
		if (ranked == null)
		{
			return new LayoutResult(Complete: false, Array.Empty<Placement>(), default(LayoutScore), UsedFallback: false, TimedOut: false, TimeSpan.Zero, 0, 0);
		}
		Placement[] array = ranked.Q.ToArray();
		if (!ValidateLayout(_p, array))
		{
			throw new InvalidOperationException("Final immutable geometry validation failed.");
		}
		if (!_childSummaryOnly && !_gameTelemetryOff)
		{
			TraceRetained(list, ranked);
		}
		LayoutScore score = ((_childSummaryOnly || _gameTelemetryOff) ? ValidatePrivateChildProblem(_p) : DeterministicSolver.Evaluate(_p, array));
		(int, int, int) tuple = DeterministicSolver.EvaluateSpaceMetrics(_p, array);
		return new LayoutResult(Complete: true, array, score, UsedFallback: false, TimedOut: false, TimeSpan.Zero, tuple.Item1, tuple.Item2);
	}

	private List<Template> Templates(LayoutItem[] members, string style)
	{
		if (!_wordRefill && !_defaultVisualActive)
		{
			return TemplatesOriginal(members, style);
		}
		TemplateLookupWorkspace templateLookupWorkspace = _templateLookup ?? (_templateLookup = new TemplateLookupWorkspace(_p.Items));
		if (!templateLookupWorkspace.TryKey(members, style, out var key))
		{
			return TemplatesOriginal(members, style);
		}
		if (templateLookupWorkspace.Cache.TryGetValue(key, out List<Template> value))
		{
			return value;
		}
		List<Template> list = TemplatesOriginal(members, style);
		templateLookupWorkspace.Remember(key, list);
		return list;
	}

	private string WordChoiceKey(SearchChoice choice, Family[] groups)
	{
		StringBuilder stringBuilder = new StringBuilder();
		Placement[] items = choice.Pattern.T.Items;
		for (int i = 0; i < items.Length; i++)
		{
			if (i != 0)
			{
				stringBuilder.Append('|');
			}
			LayoutItem layoutItem = groups[choice.Gi].Items[choice.Offset + i];
			Orientation orientation = _legalOrientations[layoutItem.StableId][items[i].Mask.Signature];
			if (UseBoundedCopyFastPaths)
			{
				AppendPoolKey(stringBuilder, layoutItem.StableId, items[i].X + choice.X, items[i].Y + choice.Y, orientation.GameOrientation, orientation.Mask.Signature);
			}
			else
			{
				AppendKey(stringBuilder, layoutItem.StableId, items[i].X + choice.X, items[i].Y + choice.Y, orientation.GameOrientation, orientation.Mask.Signature);
			}
		}
		return stringBuilder.ToString();
	}

	private static bool TryOrdinalPart(ReadOnlySpan<char> a, ReadOnlySpan<char> b, char delimiter, bool terminated, out int comparison)
	{
		int num = Math.Min(a.Length, b.Length);
		for (int i = 0; i < num; i++)
		{
			if (a[i] != b[i])
			{
				comparison = a[i] - b[i];
				return true;
			}
		}
		if (a.Length == b.Length)
		{
			comparison = 0;
			return true;
		}
		if (!terminated)
		{
			comparison = ((a.Length >= b.Length) ? 1 : (-1));
			return true;
		}
		comparison = ((a.Length < b.Length) ? (delimiter - b[num]) : (a[num] - delimiter));
		return comparison != 0;
	}

	private static bool TryOrdinalNumber(int a, int b, char delimiter, out int comparison)
	{
		if (a == b)
		{
			comparison = 0;
			return true;
		}
		Span<char> span = stackalloc char[32];
		Span<char> span2 = stackalloc char[32];
		CultureInfo currentCulture = CultureInfo.CurrentCulture;
		Span<char> destination = span;
		IFormatProvider provider = currentCulture;
		if (a.TryFormat(destination, out var charsWritten, default(ReadOnlySpan<char>), provider))
		{
			Span<char> destination2 = span2;
			provider = currentCulture;
			if (b.TryFormat(destination2, out var charsWritten2, default(ReadOnlySpan<char>), provider))
			{
				return TryOrdinalPart(span.Slice(0, charsWritten), span2.Slice(0, charsWritten2), delimiter, terminated: true, out comparison);
			}
		}
		return TryOrdinalPart(a.ToString(currentCulture).AsSpan(), b.ToString(currentCulture).AsSpan(), delimiter, terminated: true, out comparison);
	}

	private int CompareWordChoiceKeys(SearchChoice a, SearchChoice b, Family[] groups)
	{
		Placement[] items = a.Pattern.T.Items;
		Placement[] items2 = b.Pattern.T.Items;
		if (a.Gi == b.Gi && a.Count == b.Count && a.Offset == b.Offset && items.Length == items2.Length)
		{
			int num = 0;
			while (true)
			{
				if (num < items.Length)
				{
					if (!TryOrdinalNumber(items[num].X + a.X, items2[num].X + b.X, ',', out var comparison))
					{
						break;
					}
					if (comparison != 0)
					{
						return comparison;
					}
					if (!TryOrdinalNumber(items[num].Y + a.Y, items2[num].Y + b.Y, ',', out comparison))
					{
						break;
					}
					if (comparison != 0)
					{
						return comparison;
					}
					string signature = items[num].Mask.Signature;
					string signature2 = items2[num].Mask.Signature;
					if (!(signature == signature2))
					{
						LayoutItem layoutItem = groups[a.Gi].Items[a.Offset + num];
						Dictionary<string, Orientation> dictionary = _legalOrientations[layoutItem.StableId];
						if (!TryOrdinalNumber(dictionary[signature].GameOrientation, dictionary[signature2].GameOrientation, ':', out comparison))
						{
							break;
						}
						if (comparison != 0)
						{
							return comparison;
						}
						if (!TryOrdinalPart(signature.AsSpan(), signature2.AsSpan(), '|', num + 1 < items.Length, out comparison))
						{
							break;
						}
						if (comparison != 0)
						{
							return comparison;
						}
					}
					num++;
					continue;
				}
				return 0;
			}
		}
		StringComparer ordinal = StringComparer.Ordinal;
		SearchChoice searchChoice = a;
		string? x = searchChoice.TieKey ?? (searchChoice.TieKey = WordChoiceKey(a, groups));
		searchChoice = b;
		return ordinal.Compare(x, searchChoice.TieKey ?? (searchChoice.TieKey = WordChoiceKey(b, groups)));
	}

	private ulong[] PlacementProbeBoard(IEnumerable<Placement> items)
	{
		ulong[] array = new ulong[(_p.Width * _p.Height + 63) / 64];
		for (int i = 0; i < _p.Height; i++)
		{
			for (int j = 0; j < _p.Width; j++)
			{
				if (!_p.Usable[j, i])
				{
					int num = i * _p.Width + j;
					array[num >> 6] |= (ulong)(1L << num);
				}
			}
		}
		MarkProbeItems(array, items);
		return array;
	}

	private void MarkProbeItems(ulong[] board, IEnumerable<Placement> items)
	{
		foreach (Placement item in items)
		{
			Cell[] rawCells = item.Mask.RawCells;
			for (int i = 0; i < rawCells.Length; i++)
			{
				Cell cell = rawCells[i];
				int num = (item.Y + cell.Y) * _p.Width + item.X + cell.X;
				board[num >> 6] |= (ulong)(1L << num);
			}
		}
	}

	private RefillWordMask PlacementProbeMask(Template template)
	{
		PackedTemplate packedTemplate = Pack(template);
		Dictionary<PackedTemplate, RefillWordMask> dictionary = _wordMaskCache ?? (_wordMaskCache = new Dictionary<PackedTemplate, RefillWordMask>(ManagedReferenceComparer<PackedTemplate>.Instance));
		if (!dictionary.TryGetValue(packedTemplate, out var value))
		{
			dictionary.Add(packedTemplate, value = new RefillWordMask(RefillWords(packedTemplate.Bits)));
		}
		return value;
	}

	private bool PlacementProbeFits(ulong[] board, RefillWordMask mask, int x, int y)
	{
		if (_wordVisited < 128)
		{
			_wordVisited++;
		}
		int num = y * _p.Width + x;
		ulong[] array = AlignedRefillMask(mask, num);
		if (array == null)
		{
			return !WordCollides(board, mask.Words, num);
		}
		return !AlignedWordCollision(board, array, num >> 6);
	}

	private ulong[]? AlignedRefillMask(RefillWordMask mask, int shift)
	{
		int num = shift & 0x3F;
		if (num == 0)
		{
			return mask.Words;
		}
		ulong[]?[]? shifted = mask.Shifted;
		ulong[] array = ((shifted != null) ? shifted[num] : null);
		if (array != null)
		{
			return array;
		}
		if (_wordVisited < 128)
		{
			return null;
		}
		ulong[] words = mask.Words;
		int num2 = words.Length + ((words[^1] >> 64 - num != 0) ? 1 : 0);
		if (_wordShiftWords + num2 > 32768)
		{
			return null;
		}
		ulong[] array2 = new ulong[num2];
		for (int i = 0; i < words.Length; i++)
		{
			array2[i] |= words[i] << num;
			ulong num3 = words[i] >> 64 - num;
			if (num3 != 0L)
			{
				array2[i + 1] |= num3;
			}
		}
		if (mask.Shifted == null)
		{
			mask.Shifted = new ulong[64][];
		}
		mask.Shifted[num] = array2;
		_wordShiftWords += num2;
		return array2;
	}

	private static bool AlignedWordCollision(ulong[] board, ulong[] mask, int offset)
	{
		for (int i = 0; i < mask.Length; i++)
		{
			if ((board[offset + i] & mask[i]) != 0L)
			{
				return true;
			}
		}
		return false;
	}

	private static void AlignedWordToggle(ulong[] board, ulong[] mask, int offset)
	{
		for (int i = 0; i < mask.Length; i++)
		{
			board[offset + i] ^= mask[i];
		}
	}

	private static void WordPush(List<WordRefillFrame> frames, ref int depth, BigInteger remaining, ulong smallRemaining, int area, int holes, int last, SearchChoice? undo, int holeCell)
	{
		if (depth == frames.Count)
		{
			frames.Add(new WordRefillFrame());
		}
		WordRefillFrame wordRefillFrame = frames[depth++];
		wordRefillFrame.Phase = 0;
		wordRefillFrame.Remaining = remaining;
		wordRefillFrame.SmallRemaining = smallRemaining;
		wordRefillFrame.Area = area;
		wordRefillFrame.Holes = holes;
		wordRefillFrame.Last = last;
		wordRefillFrame.Undo = undo;
		wordRefillFrame.HoleCell = holeCell;
		wordRefillFrame.HoleVisited = false;
		wordRefillFrame.Next = 0;
	}

	private static ulong[] RefillWords(BigInteger bits, int count = 0)
	{
		byte[] array = bits.ToByteArray(isUnsigned: true);
		ulong[] array2 = new ulong[(count == 0) ? ((array.Length + 7) / 8) : count];
		for (int i = 0; i < array.Length; i++)
		{
			array2[i >> 3] |= (ulong)array[i] << (i & 7) * 8;
		}
		return array2;
	}

	private static bool WordCollides(ulong[] occupied, ulong[] mask, int shift)
	{
		int num = shift >> 6;
		int num2 = shift & 0x3F;
		for (int i = 0; i < mask.Length; i++)
		{
			ulong num3 = mask[i];
			if ((occupied[num + i] & (num3 << num2)) != 0L)
			{
				return true;
			}
			if (num2 != 0)
			{
				ulong num4 = num3 >> 64 - num2;
				if (num4 != 0L && (occupied[num + i + 1] & num4) != 0L)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static void WordToggle(ulong[] occupied, ulong[] mask, int shift)
	{
		int num = shift >> 6;
		int num2 = shift & 0x3F;
		for (int i = 0; i < mask.Length; i++)
		{
			ulong num3 = mask[i];
			occupied[num + i] ^= num3 << num2;
			if (num2 != 0)
			{
				ulong num4 = num3 >> 64 - num2;
				if (num4 != 0L)
				{
					occupied[num + i + 1] ^= num4;
				}
			}
		}
	}

	private static int WordFirstFree(ulong[] occupied)
	{
		for (int i = 0; i < occupied.Length; i++)
		{
			ulong num = ~occupied[i];
			if (num != 0L)
			{
				uint num2 = (uint)num;
				return i * 64 + ((num2 != 0) ? BitsCompat.TrailingZeroCount(num2) : (32 + BitsCompat.TrailingZeroCount((uint)(num >> 32))));
			}
		}
		return -1;
	}

	private static int WordStateHash(ulong[] occupied, BigInteger remaining)
	{
		int num = remaining.GetHashCode();
		foreach (ulong num2 in occupied)
		{
			num = (num * 16777619) ^ (int)num2;
			num = (num * 16777619) ^ (int)(num2 >> 32);
		}
		return num;
	}

	private static int WordSmallHash(ulong[] occupied, ulong remaining)
	{
		int num = (int)remaining ^ (int)(remaining >> 32);
		foreach (ulong num2 in occupied)
		{
			num = (num * 16777619) ^ (int)num2;
			num = (num * 16777619) ^ (int)(num2 >> 32);
		}
		return num;
	}

	private IEnumerable<SearchTick> EnumerateWordRefill(string order, bool whole)
	{
		StartupLimits startupLimits = _startupLimits;
		if (startupLimits != null)
		{
			startupLimits.Word = true;
		}
		int W = _p.Width;
		int H = _p.Height;
		_ = (BigInteger.One << checked(W * H)) - 1;
		BigInteger bigInteger = 0;
		for (int i = 0; i < H; i++)
		{
			for (int j = 0; j < W; j++)
			{
				if (!_p.Usable[j, i])
				{
					bigInteger |= BigInteger.One << i * W + j;
				}
			}
		}
		foreach (Cell item2 in Cells(_p.Fixed))
		{
			bigInteger |= BigInteger.One << item2.Y * W + item2.X;
		}
		Family[] groups = OrderedFamilies(order);
		int[] counts = groups.Select((Family g) => g.Items.Length).ToArray();
		List<(int Count, PackedTemplate P)>[] array = new List<(int Count, PackedTemplate P)>[groups.Length];
		BigInteger[] radix = new BigInteger[groups.Length];
		BigInteger bigInteger2 = 1;
		BigInteger bigInteger3 = 0;
		for (int num = 0; num < groups.Length; num++)
		{
			radix[num] = bigInteger2;
			bigInteger3 += bigInteger2 * counts[num];
			bigInteger2 *= (BigInteger)(counts[num] + 1);
			array[num] = new List<(int Count, PackedTemplate P)>();
			IEnumerable<int> enumerable;
			if (!whole)
			{
				enumerable = Enumerable.Range(1, counts[num]).Reverse();
			}
			else
			{
				IEnumerable<int> enumerable2 = new int[1] { counts[num] };
				enumerable = enumerable2;
			}
			foreach (int item3 in enumerable)
			{
				foreach (Template item4 in Templates(groups[num].Items.Take(item3).ToArray(), "portrait"))
				{
					array[num].Add((item3, Pack(item4)));
				}
			}
			array[num] = (from tuple3 in array[num]
				orderby tuple3.Count descending, tuple3.P.T.Rows, tuple3.P.T.Landscape, tuple3.P.T.Height, tuple3.P.T.Width
				select tuple3).ToList();
		}
		int[] anchors = groups.Select((Family g) => (!g.Items.Any(Anchor)) ? 1 : 0).ToArray();
		List<SearchChoice> path = new List<SearchChoice>();
		bool small = bigInteger3 <= ulong.MaxValue;
		ulong[] smallRadix = (small ? radix.Select((BigInteger n) => (ulong)n).ToArray() : Array.Empty<ulong>());
		ulong[] occupied;
		Dictionary<PackedTemplate, RefillWordMask> maskWords;
		int depth;
		using (WordRefillMemo memo = new WordRefillMemo((W * H + 63) / 64, small, UseBoundedCopyFastPaths))
		{
			long solutions = 0L;
			occupied = RefillWords(bigInteger, (W * H + 63) / 64);
			if (((W * H) & 0x3F) != 0)
			{
				occupied[occupied.Length - 1] |= (ulong)(-1L << W * H);
			}
			maskWords = _wordMaskCache ?? (_wordMaskCache = new Dictionary<PackedTemplate, RefillWordMask>(ManagedReferenceComparer<PackedTemplate>.Instance));
			(int Count, PackedTemplate P, RefillWordMask Mask)[][] wordPatterns = new(int, PackedTemplate, RefillWordMask)[array.Length][];
			for (int num2 = 0; num2 < array.Length; num2++)
			{
				wordPatterns[num2] = new(int, PackedTemplate, RefillWordMask)[array[num2].Count];
				for (int num3 = 0; num3 < array[num2].Count; num3++)
				{
					(int, PackedTemplate) tuple = array[num2][num3];
					if (!maskWords.TryGetValue(tuple.Item2, out RefillWordMask value))
					{
						maskWords.Add(tuple.Item2, value = new RefillWordMask(RefillWords(tuple.Item2.Bits)));
					}
					wordPatterns[num2][num3] = (Count: tuple.Item1, P: tuple.Item2, Mask: value);
				}
			}
			int[][] firstPattern = new int[groups.Length][];
			for (int num4 = 0; num4 < groups.Length; num4++)
			{
				(int, PackedTemplate, RefillWordMask)[] array2 = wordPatterns[num4];
				int[] array3 = new int[counts[num4] + 1];
				int num5 = 0;
				for (int num6 = counts[num4]; num6 >= 0; num6--)
				{
					for (; num5 < array2.Length && array2[num5].Item1 > num6; num5++)
					{
					}
					array3[num6] = num5;
				}
				firstPattern[num4] = array3;
			}
			SearchTick working = new SearchTick(null);
			bool singleArray = _runtimeTarget;
			Comparison<SearchChoice> reusedComparison = (_reuseWordComparer ? new Comparison<SearchChoice>(Compare) : null);
			List<WordRefillFrame> frames = new List<WordRefillFrame>();
			depth = 0;
			int retainedChoices = 0;
			int num7 = groups.Sum((Family g) => g.Items.Sum((LayoutItem layoutItem) => layoutItem.Area));
			int num8 = W * H - CountBits(bigInteger) - num7;
			if (num8 < 0)
			{
				yield break;
			}
			WordPush(frames, ref depth, small ? default(BigInteger) : bigInteger3, small ? ((ulong)bigInteger3) : 0, num7, num8, -1, null, -1);
			while (depth > 0)
			{
				WordRefillFrame wordRefillFrame = frames[depth - 1];
				if (wordRefillFrame.Phase == 0)
				{
					wordRefillFrame.Phase = 1;
					if (_wordVisited < 128)
					{
						_wordVisited++;
					}
					yield return working;
					continue;
				}
				if (wordRefillFrame.Phase == 1)
				{
					if (wordRefillFrame.Area == 0)
					{
						solutions++;
						wordRefillFrame.Phase = 3;
						Placement[] solution = (singleArray ? MaterializePath() : path.SelectMany(Materialize).ToArray());
						yield return new SearchTick(solution);
						continue;
					}
					wordRefillFrame.Hash = (small ? WordSmallHash(occupied, wordRefillFrame.SmallRemaining) : WordStateHash(occupied, wordRefillFrame.Remaining));
					if (memo.Contains(occupied, wordRefillFrame.SmallRemaining, wordRefillFrame.Remaining, wordRefillFrame.Hash))
					{
						Pop(wordRefillFrame);
						continue;
					}
					int num9 = WordFirstFree(occupied);
					if (num9 < 0)
					{
						Pop(wordRefillFrame);
						continue;
					}
					wordRefillFrame.First = num9;
					int num10 = num9 % W;
					int num11 = num9 / W;
					wordRefillFrame.PriorSolutions = solutions;
					List<SearchChoice> choices = wordRefillFrame.Choices;
					choices.Clear();
					for (int num12 = 0; num12 < groups.Length; num12++)
					{
						if (counts[num12] <= 0)
						{
							continue;
						}
						(int, PackedTemplate, RefillWordMask)[] array4 = wordPatterns[num12];
						for (int num13 = firstPattern[num12][counts[num12]]; num13 < array4.Length; num13++)
						{
							(int, PackedTemplate, RefillWordMask) tuple2 = array4[num13];
							PackedTemplate item = tuple2.Item2;
							Template t = item.T;
							int num14 = num10 - item.First.X;
							int num15 = num11 - item.First.Y;
							if (num14 < 0 || num15 < 0 || num14 + t.Width > W || num15 + t.Height > H)
							{
								continue;
							}
							int num16 = num15 * W + num14;
							ulong[] array5 = AlignedRefillMask(tuple2.Item3, num16);
							if ((array5 != null) ? AlignedWordCollision(occupied, array5, num16 >> 6) : WordCollides(occupied, tuple2.Item3.Words, num16))
							{
								continue;
							}
							int count = choices.Count;
							SearchChoice searchChoice;
							if (count < wordRefillFrame.ChoicePool.Count)
							{
								searchChoice = wordRefillFrame.ChoicePool[count];
							}
							else
							{
								searchChoice = new SearchChoice();
								if (retainedChoices < 8192)
								{
									wordRefillFrame.ChoicePool.Add(searchChoice);
									retainedChoices++;
								}
							}
							searchChoice.Gi = num12;
							searchChoice.Count = tuple2.Item1;
							searchChoice.X = num14;
							searchChoice.Y = num15;
							searchChoice.Offset = groups[num12].Items.Length - counts[num12];
							searchChoice.Pattern = item;
							searchChoice.Anchor = anchors[num12];
							searchChoice.Continuation = ((num12 != wordRefillFrame.Last) ? 1 : 0);
							searchChoice.Sequence = count;
							searchChoice.TieKey = null;
							choices.Add(searchChoice);
						}
					}
					if (reusedComparison != null)
					{
						if (choices.Count > 1)
						{
							choices.Sort(reusedComparison);
						}
					}
					else
					{
						choices.Sort(Compare);
					}
					wordRefillFrame.Phase = 2;
					continue;
				}
				if (wordRefillFrame.Phase == 2)
				{
					if (wordRefillFrame.Next < wordRefillFrame.Choices.Count)
					{
						SearchChoice searchChoice2 = wordRefillFrame.Choices[wordRefillFrame.Next++];
						counts[searchChoice2.Gi] -= searchChoice2.Count;
						path.Add(searchChoice2);
						ToggleCached(searchChoice2.Pattern, searchChoice2.Y * W + searchChoice2.X);
						WordPush(frames, ref depth, small ? default(BigInteger) : (wordRefillFrame.Remaining - radix[searchChoice2.Gi] * searchChoice2.Count), small ? (wordRefillFrame.SmallRemaining - (ulong)((long)smallRadix[searchChoice2.Gi] * (long)searchChoice2.Count)) : 0, wordRefillFrame.Area - groups[searchChoice2.Gi].Items[0].Area * searchChoice2.Count, wordRefillFrame.Holes, searchChoice2.Gi, searchChoice2, -1);
						continue;
					}
					if (wordRefillFrame.Holes > 0 && !wordRefillFrame.HoleVisited)
					{
						wordRefillFrame.HoleVisited = true;
						int first = wordRefillFrame.First;
						occupied[first >> 6] ^= (ulong)(1L << first);
						WordPush(frames, ref depth, wordRefillFrame.Remaining, wordRefillFrame.SmallRemaining, wordRefillFrame.Area, wordRefillFrame.Holes - 1, wordRefillFrame.Last, null, first);
						continue;
					}
					if (wordRefillFrame.PriorSolutions == solutions)
					{
						memo.Add(occupied, wordRefillFrame.SmallRemaining, wordRefillFrame.Remaining, wordRefillFrame.Hash);
					}
				}
				Pop(wordRefillFrame);
			}
		}
		int Compare(SearchChoice a, SearchChoice b)
		{
			int num17 = a.Continuation.CompareTo(b.Continuation);
			if (num17 != 0)
			{
				return num17;
			}
			num17 = a.Anchor.CompareTo(b.Anchor);
			if (num17 != 0)
			{
				return num17;
			}
			num17 = b.Count.CompareTo(a.Count);
			if (num17 != 0)
			{
				return num17;
			}
			num17 = a.Pattern.T.Rows.CompareTo(b.Pattern.T.Rows);
			if (num17 != 0)
			{
				return num17;
			}
			num17 = a.Pattern.T.Landscape.CompareTo(b.Pattern.T.Landscape);
			if (num17 != 0)
			{
				return num17;
			}
			num17 = a.Gi.CompareTo(b.Gi);
			if (num17 != 0)
			{
				return num17;
			}
			num17 = CompareWordChoiceKeys(a, b, groups);
			if (num17 == 0)
			{
				return a.Sequence.CompareTo(b.Sequence);
			}
			return num17;
		}
		Placement[] Materialize(SearchChoice c)
		{
			Placement[] items = c.Pattern.T.Items;
			Placement[] array6 = new Placement[items.Length];
			for (int k = 0; k < items.Length; k++)
			{
				LayoutItem layoutItem = groups[c.Gi].Items[c.Offset + k];
				array6[k] = At(layoutItem, items[k].X + c.X, items[k].Y + c.Y, _legalOrientations[layoutItem.StableId][items[k].Mask.Signature]);
			}
			return array6;
		}
		Placement[] MaterializePath()
		{
			int num17 = 0;
			foreach (SearchChoice item5 in path)
			{
				num17 += item5.Pattern.T.Items.Length;
			}
			Placement[] array6 = new Placement[num17];
			int num18 = 0;
			foreach (SearchChoice item6 in path)
			{
				Placement[] items = item6.Pattern.T.Items;
				for (int k = 0; k < items.Length; k++)
				{
					LayoutItem layoutItem = groups[item6.Gi].Items[item6.Offset + k];
					Placement placement = items[k];
					array6[num18++] = At(layoutItem, placement.X + item6.X, placement.Y + item6.Y, _legalOrientations[layoutItem.StableId][placement.Mask.Signature]);
				}
			}
			return array6;
		}
		void Pop(WordRefillFrame frame)
		{
			SearchChoice undo = frame.Undo;
			if (undo != null)
			{
				ToggleCached(undo.Pattern, undo.Y * W + undo.X);
				path.RemoveAt(path.Count - 1);
				counts[undo.Gi] += undo.Count;
			}
			else if (frame.HoleCell >= 0)
			{
				occupied[frame.HoleCell >> 6] ^= (ulong)(1L << frame.HoleCell);
			}
			frame.Undo = null;
			frame.Choices.Clear();
			depth--;
		}
		void ToggleCached(PackedTemplate pattern, int shift)
		{
			RefillWordMask refillWordMask = maskWords[pattern];
			ulong[] array6 = AlignedRefillMask(refillWordMask, shift);
			if (array6 != null)
			{
				AlignedWordToggle(occupied, array6, shift >> 6);
			}
			else
			{
				WordToggle(occupied, refillWordMask.Words, shift);
			}
		}
	}
}
