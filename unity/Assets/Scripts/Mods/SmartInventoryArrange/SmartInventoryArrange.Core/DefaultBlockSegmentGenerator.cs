using System;
using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

namespace SmartInventoryArrange.Core;

public sealed class DefaultBlockSegmentGenerator : IDisposable
{
	private sealed class BitsetCoverGraph
	{
		private readonly int[] _cell;

		private readonly List<(Block B, int X, int Y)> _rows = new List<(Block, int, int)>();

		private readonly int[][] _rowColumns;

		private readonly ulong[][] _columnRows;

		private readonly ulong[][] _conflicts;

		private readonly ulong[][] _primaryByRow;

		private readonly ulong[] _initialPrimary;

		private readonly ulong[][] _active;

		private readonly ulong[][] _uncovered;

		private readonly ulong[][] _scratch;

		private readonly int[] _groups;

		private readonly int[] _cellsByRarity;

		private readonly int[] _chosen;

		private readonly int _rowWords;

		private readonly int _columnWords;

		private long _words;

		private static int Low(ulong x)
		{
			int num = 0;
			if ((x & 0xFFFFFFFFu) == 0L)
			{
				num += 32;
				x >>= 32;
			}
			if ((x & 0xFFFF) == 0L)
			{
				num += 16;
				x >>= 16;
			}
			if ((x & 0xFF) == 0L)
			{
				num += 8;
				x >>= 8;
			}
			if ((x & 0xF) == 0L)
			{
				num += 4;
				x >>= 4;
			}
			if ((x & 3) == 0L)
			{
				num += 2;
				x >>= 2;
			}
			return num + (((x & 1) == 0) ? 1 : 0);
		}

		private static int Count(ulong x)
		{
			x -= (x >> 1) & 0x5555555555555555L;
			x = (x & 0x3333333333333333L) + ((x >> 2) & 0x3333333333333333L);
			return (int)(((x + (x >> 4)) & 0xF0F0F0F0F0F0F0FL) * 72340172838076673L >> 56);
		}

		private static void Set(ulong[] bits, int i)
		{
			bits[i >> 6] |= (ulong)(1L << i);
		}

		private static bool Has(ulong[] bits, int i)
		{
			return (bits[i >> 6] & (ulong)(1L << i)) != 0;
		}

		private static bool Empty(ulong[] bits)
		{
			for (int i = 0; i < bits.Length; i++)
			{
				if (bits[i] != 0L)
				{
					return false;
				}
			}
			return true;
		}

		public BitsetCoverGraph(DefaultBlockSegmentGenerator owner, BigInteger usedGroups, BigInteger occupied, BigInteger optional, IReadOnlyList<PreparedRow> prepared)
		{
			int num = owner._p.Width * owner._height;
			owner.Charge(WorkStage.Graph, 2900 + 135L * (long)owner._wide * num + 130L * (long)owner._groups.Length);
			_cell = Enumerable.Repeat(-1, num).ToArray();
			int[] array = Enumerable.Repeat(-1, owner._groups.Length).ToArray();
			List<bool> primary = new List<bool>();
			List<int> list = new List<int>();
			List<int> list2 = new List<int>();
			byte[] array2 = (owner._available & ~occupied).ToByteArray(isUnsigned: true);
			byte[] array3 = optional.ToByteArray(isUnsigned: true);
			for (int i = 0; i < num; i++)
			{
				if (i >> 3 < array2.Length && (array2[i >> 3] & (1 << (i & 7))) != 0)
				{
					_cell[i] = primary.Count;
					list.Add(primary.Count);
					primary.Add(i >> 3 >= array3.Length || (array3[i >> 3] & (1 << (i & 7))) == 0);
				}
			}
			for (int j = 0; j < array.Length; j++)
			{
				if (((usedGroups >> j) & BigInteger.One) == 0L)
				{
					array[j] = primary.Count;
					list2.Add(primary.Count);
					primary.Add(item: true);
				}
			}
			_columnWords = (primary.Count + 63) / 64;
			_initialPrimary = new ulong[_columnWords];
			for (int k = 0; k < primary.Count; k++)
			{
				if (primary[k])
				{
					Set(_initialPrimary, k);
				}
			}
			int num2 = owner._groups.Length + 2;
			int num3 = (prepared.Count + 63) / 64;
			owner.Charge(WorkStage.Graph, 300 + 55L * (long)prepared.Count);
			long num4 = 0L;
			foreach (PreparedRow item in prepared)
			{
				num4 += item.B.Area + item.Domain.Groups.Length;
			}
			owner.Charge(WorkStage.Graph, 1800 + 240L * (long)(primary.Count + prepared.Count + num2) + 10L * (long)primary.Count * num3 + 4L * (long)prepared.Count * _columnWords + num2 * (9L * (long)num3 + 4L * (long)_columnWords) + 22 * num4);
			List<int[]> list3 = new List<int[]>();
			foreach (PreparedRow item2 in prepared)
			{
				Block b = item2.B;
				Anchor a = item2.A;
				BlockDomain domain = item2.Domain;
				int[] array4 = new int[b.Area + domain.Groups.Length];
				int num5 = 0;
				int[] groups = domain.Groups;
				foreach (int num6 in groups)
				{
					array4[num5++] = array[num6];
				}
				groups = domain.Offsets;
				foreach (int num7 in groups)
				{
					array4[num5++] = _cell[a.At + num7];
				}
				_rows.Add((b, a.X, a.Y));
				list3.Add(array4);
			}
			_rowColumns = list3.ToArray();
			_rowWords = (_rows.Count + 63) / 64;
			_columnRows = (from _ in Enumerable.Range(0, primary.Count)
				select new ulong[_rowWords]).ToArray();
			_primaryByRow = (from _ in Enumerable.Range(0, _rows.Count)
				select new ulong[_columnWords]).ToArray();
			int[] rowCounts = new int[primary.Count];
			for (int num8 = 0; num8 < _rows.Count; num8++)
			{
				int[] groups = _rowColumns[num8];
				foreach (int num9 in groups)
				{
					Set(_columnRows[num9], num8);
					rowCounts[num9]++;
					if (primary[num9])
					{
						Set(_primaryByRow[num8], num9);
					}
				}
			}
			bool flag = (long)_rows.Count * (long)_rowWords * 8 <= 67108864;
			_conflicts = (flag ? new ulong[_rows.Count][] : Array.Empty<ulong[]>());
			_groups = list2.ToArray();
			_cellsByRarity = (from c in list
				where primary[c]
				orderby rowCounts[c], c
				select c).ToArray();
			_active = (from _ in Enumerable.Range(0, num2)
				select new ulong[_rowWords]).ToArray();
			_uncovered = (from _ in Enumerable.Range(0, num2)
				select new ulong[_columnWords]).ToArray();
			_scratch = (from _ in Enumerable.Range(0, num2)
				select new ulong[_rowWords]).ToArray();
			_chosen = new int[num2];
		}

		public bool Solve(DefaultBlockSegmentGenerator owner, BigInteger space, bool flexible = false)
		{
			owner.Charge(WorkStage.Cover, 800 + 8L * (long)(_rowWords + _columnWords));
			ulong[] array = _active[0];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = ulong.MaxValue;
			}
			if (_rows.Count % 64 != 0 && array.Length != 0)
			{
				array[^1] = (ulong)((1L << _rows.Count % 64) - 1);
			}
			if (flexible)
			{
				Array.Clear(_uncovered[0], 0, _columnWords);
				int[] groups = _groups;
				foreach (int i2 in groups)
				{
					Set(_uncovered[0], i2);
				}
			}
			else
			{
				Array.Copy(_initialPrimary, _uncovered[0], _columnWords);
			}
			while (space != 0L)
			{
				owner.Charge(WorkStage.Cover, 175L * (long)owner._wide + 5L * (long)_rowWords);
				int num = First(space);
				space &= ~(BigInteger.One << num);
				int num2 = _cell[num];
				if (num2 < 0)
				{
					throw new InvalidOperationException("Bit cover void outside board");
				}
				for (int k = 0; k < _rowWords; k++)
				{
					array[k] &= ~_columnRows[num2][k];
				}
				_uncovered[0][num2 >> 6] &= (ulong)(~(1L << num2));
			}
			long words = _words;
			bool result = Visit(owner, 0, flexible);
			owner._matrixWords += _words - words;
			return result;
		}

		private bool Visit(DefaultBlockSegmentGenerator owner, int depth, bool flexible)
		{
			if (owner._hit)
			{
				return false;
			}
			owner._nodes++;
			owner.Charge(WorkStage.Cover, 320 + 4L * (long)_columnWords);
			ulong[] uncovered = _uncovered[depth];
			ulong[] active = _active[depth];
			if (Empty(uncovered))
			{
				bool captured = false;
				owner.WithPrefix(delegate
				{
					owner.Charge(WorkStage.Witness, 700 + 180L * (long)owner._p.Items.Count);
					int count = owner._placed.Count;
					for (int i = 0; i < depth; i++)
					{
						(Block, int, int) tuple = _rows[_chosen[i]];
						Placement[] slots = tuple.Item1.Slots;
						foreach (Placement placement in slots)
						{
							owner._placed.Add(placement with
							{
								X = placement.X + tuple.Item2,
								Y = placement.Y + tuple.Item3
							});
						}
					}
					bool result = (captured = owner.Capture());
					owner._placed.RemoveRange(count, owner._placed.Count - count);
					return result;
				});
				return captured;
			}
			int best = -1;
			int bestCount = int.MaxValue;
			int[] groups = _groups;
			foreach (int c in groups)
			{
				if (Consider(c))
				{
					break;
				}
			}
			if (!flexible && bestCount > 1)
			{
				for (int num2 = 0; num2 < uncovered.Length; num2++)
				{
					if (uncovered[num2] != 0L)
					{
						Consider(num2 * 64 + Low(uncovered[num2]));
						break;
					}
				}
				int num3 = 0;
				groups = _cellsByRarity;
				foreach (int num4 in groups)
				{
					owner.Charge(WorkStage.Cover, 29L);
					if (Has(uncovered, num4) && (Consider(num4) || ++num3 >= 12))
					{
						break;
					}
				}
			}
			if (best < 0 || bestCount == 0)
			{
				return false;
			}
			bool flag = false;
			for (int num5 = 0; num5 < _rowWords; num5++)
			{
				if ((num5 & 0x1F) == 0)
				{
					owner.Charge(WorkStage.Cover, 6L * (long)Math.Min(32, _rowWords - num5));
				}
				ulong num6 = active[num5] & _columnRows[best][num5];
				while (num6 != 0L)
				{
					int num7 = num5 * 64 + Low(num6);
					num6 &= num6 - 1;
					if (!owner.Spend())
					{
						return flag;
					}
					_chosen[depth] = num7;
					owner.Charge(WorkStage.Cover, 85 + 6L * (long)_rowWords + 5L * (long)_columnWords);
					ulong[] array;
					if (_conflicts.Length != 0 && _conflicts[num7] != null)
					{
						array = _conflicts[num7];
					}
					else
					{
						owner.Charge(WorkStage.Cover, 90 + 5L * (long)_rowWords * _rowColumns[num7].Length);
						array = ((_conflicts.Length != 0) ? new ulong[_rowWords] : _scratch[depth]);
						if (_conflicts.Length == 0)
						{
							Array.Clear(array, 0, array.Length);
						}
						groups = _rowColumns[num7];
						foreach (int num8 in groups)
						{
							for (int num9 = 0; num9 < _rowWords; num9++)
							{
								array[num9] |= _columnRows[num8][num9];
							}
						}
						if (_conflicts.Length != 0)
						{
							_conflicts[num7] = array;
						}
					}
					for (int num10 = 0; num10 < _rowWords; num10++)
					{
						_active[depth + 1][num10] = active[num10] & ~array[num10];
					}
					for (int num11 = 0; num11 < _columnWords; num11++)
					{
						_uncovered[depth + 1][num11] = uncovered[num11] & ~_primaryByRow[num7][num11];
					}
					_words += _rowWords + _columnWords;
					flag |= Visit(owner, depth + 1, flexible);
					if (owner._hit)
					{
						return flag;
					}
				}
			}
			return flag;
			bool Consider(int num12)
			{
				owner.Charge(WorkStage.Cover, 42L);
				if (!Has(uncovered, num12))
				{
					return false;
				}
				int num13 = 0;
				for (int i = 0; i < _rowWords; i++)
				{
					if ((i & 0xF) == 0)
					{
						owner.Charge(WorkStage.Cover, 11L * (long)Math.Min(16, _rowWords - i));
					}
					num13 += Count(active[i] & _columnRows[num12][i]);
					_words++;
					if (num13 >= bestCount)
					{
						break;
					}
				}
				if (num13 < bestCount)
				{
					best = num12;
					bestCount = num13;
				}
				return bestCount <= 1;
			}
		}
	}

	private readonly record struct GraphKey(int Height, int LibraryVersion, BigInteger Groups, BigInteger Occupied, BigInteger Optional);

	private readonly record struct ResidualKey(int Height, int LibraryVersion, BigInteger Groups, BigInteger Occupied, BigInteger Gunbox);

	private sealed record TemplateSet(Placement[][] Patterns, long ChargedNs, long RawNs);

	private readonly record struct ColumnRoot(Block? Gun, int Height);

	public sealed record Candidate(Placement[] Placements, BlockSegmentChecks.Counts Counts, string Key);

	public sealed record SearchResult(Candidate[] Candidates, long Work, long Nodes, bool BudgetHit, bool Exhausted, int Templates, long TemplateNodes)
	{
		public long BandWork { get; init; }

		public long ExactWork { get; init; }

		public double SearchMs { get; init; }

		public double ExactMs { get; init; }

		public double CaptureMs { get; init; }

		public int CaptureCalls { get; init; }

		public int DuplicateWitnesses { get; init; }

		public int RejectedWitnesses { get; init; }

		public int LegacyTemplateCalls { get; init; }

		public int LegacyTemplateBudgetHits { get; init; }

		public int SidebarPlans { get; init; }

		public long BandMemoHits { get; init; }

		public long SubsetAreaRejects { get; init; }

		public bool LibraryCacheHit { get; init; }

		public int GraphCacheHits { get; init; }

		public int GraphBuilds { get; init; }

		public double GraphBuildMs { get; init; }

		public int CoverCalls { get; init; }

		public int ColumnBands { get; init; }

		public string FirstBands { get; init; } = "";

		public long MatrixWords { get; init; }

		public int CoverDeadHits { get; init; }

		public int GunTemplateCacheHits { get; init; }

		public int GunTemplateCacheMisses { get; init; }

		public long FirstSolutionWork { get; init; }

		public long BestSolutionWork { get; init; }

		public bool WorkLimitHit { get; init; }

		public bool WitnessLimitHit => Candidates.Length >= 64;

		public int ScheduledRoots { get; init; }

		public int RootRounds { get; init; }

		public string RootHeights { get; init; } = "";

		public long CompatibilityWork { get; init; }

		public int SlabBands { get; init; }

		public int SlabResiduals { get; init; }

		public int ColumnResidualsCompleted { get; init; }

		public int ColumnResidualWitnessed { get; init; }

		public int Prechecks { get; init; }

		public int NoRowGroup { get; init; }

		public int Uncoverable { get; init; }

		public int ComponentCapacity { get; init; }

		public int NoVoid { get; init; }

		public int DomainsBuilt { get; init; }

		public int DomainHits { get; init; }

		public int RootYields { get; init; }

		public int CompletedRoots { get; init; }
	}

	private sealed record Block(int Id, BigInteger Groups, Placement[] Slots, int Width, int Height, int PivotX, BigInteger Bits, bool Rectangle, int Area, BigInteger GunBits, bool Regular);

	public sealed class CandidateComparer : IComparer<Candidate>
	{
		private readonly bool _readingOrder;

		public CandidateComparer(bool readingOrder = true)
		{
			_readingOrder = readingOrder;
		}

		public int Compare(Candidate? a, Candidate? b)
		{
			if (a == null)
			{
				return (!(b == null)) ? 1 : 0;
			}
			if (b == null)
			{
				return -1;
			}
			int num = a.Counts.H.CompareTo(b.Counts.H);
			if (num == 0)
			{
				num = BlockSegmentChecks.Compare(a.Counts, b.Counts, _readingOrder);
			}
			if (num == 0)
			{
				return StringComparer.Ordinal.Compare(a.Key, b.Key);
			}
			return num;
		}
	}

	private readonly record struct Anchor(int X, int Y, int At);

	private sealed record BlockDomain(int[] Offsets, int[] Groups, int[] GroupOffsets, Anchor[] Anchors);

	private readonly record struct PreparedRow(Block B, Anchor A, BlockDomain Domain);

	private sealed class PendingDomain
	{
		public readonly int[] Offsets;

		public readonly int[] Groups;

		public readonly int[] Starts;

		public readonly List<Anchor> Found = new List<Anchor>();

		public int Next;

		public PendingDomain(int[] offsets, int[] groups, int[] starts)
		{
			Offsets = offsets;
			Groups = groups;
			Starts = starts;
		}
	}

	private sealed class ResidualCursor
	{
		public readonly bool[] Open;

		public readonly bool[] Covered;

		public readonly int[] Components;

		public readonly int[] Capacity;

		public readonly int[] Forced;

		public readonly List<PreparedRow> Rows = new List<PreparedRow>();

		public BigInteger GroupsWithRow;

		public BigInteger MustVoid;

		public int BlockIndex;

		public int AnchorIndex;

		public bool Found;

		public bool Done;

		public ResidualCursor(bool[] open, int[] components, int[] capacity, int[] forced, BigInteger groups)
		{
			Open = open;
			Covered = new bool[open.Length];
			Components = components;
			Capacity = capacity;
			Forced = forced;
			GroupsWithRow = groups;
		}
	}

	private sealed class PooledSlabSet<T> : IDisposable where T : struct
	{
		private static readonly EqualityComparer<T> Equality = EqualityComparer<T>.Default;

		private T[] _keys = Array.Empty<T>();

		private int[] _slots = Array.Empty<int>();

		private int _size;

		internal int Count { get; private set; }

		private static int Start(T key, int mask)
		{
			int num = Equality.GetHashCode(key) * -1640531527;
			return (num ^ (num >>> 16)) & mask;
		}

		internal bool Contains(T key)
		{
			if (Count == 0)
			{
				return false;
			}
			int num = _size - 1;
			int num2 = Start(key, num);
			int num3;
			while ((num3 = _slots[num2]) != 0)
			{
				if (Equality.Equals(key, _keys[num3 - 1]))
				{
					return true;
				}
				num2 = (num2 + 1) & num;
			}
			return false;
		}

		private void Grow()
		{
			int num = ((_size == 0) ? 32 : checked(_size * 2));
			int[] array = ArrayPool<int>.Shared.Rent(num);
			Array.Clear(array, 0, num);
			T[] array2 = ArrayPool<T>.Shared.Rent(num / 2);
			Array.Copy(_keys, 0, array2, 0, Count);
			int num2 = num - 1;
			for (int i = 0; i < Count; i++)
			{
				int num3 = Start(array2[i], num2);
				while (array[num3] != 0)
				{
					num3 = (num3 + 1) & num2;
				}
				array[num3] = i + 1;
			}
			Release();
			_size = num;
			_slots = array;
			_keys = array2;
		}

		internal void Add(T key)
		{
			if (!Contains(key))
			{
				if (Count >= _size / 2)
				{
					Grow();
				}
				int num = _size - 1;
				int num2 = Start(key, num);
				while (_slots[num2] != 0)
				{
					num2 = (num2 + 1) & num;
				}
				_keys[Count] = key;
				_slots[num2] = ++Count;
			}
		}

		private void Release()
		{
			if (_slots.Length != 0)
			{
				ArrayPool<int>.Shared.Return(_slots);
			}
			if (_keys.Length != 0)
			{
				ArrayPool<T>.Shared.Return(_keys, clearArray: true);
			}
		}

		public void Dispose()
		{
			Release();
			_keys = Array.Empty<T>();
			_slots = Array.Empty<int>();
			int size = (Count = 0);
			_size = size;
		}
	}

	private readonly struct Board : IEquatable<Board>
	{
		private readonly ulong a;

		private readonly ulong b;

		private readonly ulong c;

		private readonly ulong d;

		private readonly ulong e;

		private readonly ulong f;

		private readonly ulong g;

		private readonly ulong h;

		private readonly BigInteger wide;

		internal Board(BigInteger x)
		{
			if (x.GetByteCount(isUnsigned: true) > 64)
			{
				wide = x;
				a = (b = (c = (d = (e = (f = (g = (h = 0uL)))))));
				return;
			}
			Span<ulong> span = stackalloc ulong[8];
			span.Clear();
			x.TryWriteBytes(MemoryMarshal.AsBytes(span), out var _, isUnsigned: true);
			a = span[0];
			b = span[1];
			c = span[2];
			d = span[3];
			e = span[4];
			f = span[5];
			g = span[6];
			h = span[7];
			wide = 0;
		}

		private Board(ulong a, ulong b, ulong c, ulong d, ulong e, ulong f, ulong g, ulong h)
		{
			this.a = a;
			this.b = b;
			this.c = c;
			this.d = d;
			this.e = e;
			this.f = f;
			this.g = g;
			this.h = h;
			wide = 0;
		}

		internal BigInteger ToBig()
		{
			if (!wide.IsZero)
			{
				return wide;
			}
			return new BigInteger(MemoryMarshal.AsBytes(stackalloc ulong[8] { a, b, c, d, e, f, g, h }), isUnsigned: true);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal bool Intersects(in Board o)
		{
			if (!wide.IsZero || !o.wide.IsZero)
			{
				return (ToBig() & o.ToBig()) != 0L;
			}
			return ((a & o.a) | (b & o.b) | (c & o.c) | (d & o.d) | (e & o.e) | (f & o.f) | (g & o.g) | (h & o.h)) != 0;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal Board Union(in Board o)
		{
			if (!wide.IsZero || !o.wide.IsZero)
			{
				return new Board(ToBig() | o.ToBig());
			}
			return new Board(a | o.a, b | o.b, c | o.c, d | o.d, e | o.e, f | o.f, g | o.g, h | o.h);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal bool SubsetOf(in Board o)
		{
			if (!wide.IsZero || !o.wide.IsZero)
			{
				return (ToBig() & ~o.ToBig()) == 0L;
			}
			return ((a & ~o.a) | (b & ~o.b) | (c & ~o.c) | (d & ~o.d) | (e & ~o.e) | (f & ~o.f) | (g & ~o.g) | (h & ~o.h)) == 0;
		}

		internal Board Minus(in Board o)
		{
			if (!wide.IsZero || !o.wide.IsZero)
			{
				return new Board(ToBig() & ~o.ToBig());
			}
			return new Board(a & ~o.a, b & ~o.b, c & ~o.c, d & ~o.d, e & ~o.e, f & ~o.f, g & ~o.g, h & ~o.h);
		}

		internal Board ShiftNarrow(int shift)
		{
			int num = shift >> 6;
			int k = shift & 0x3F;
			return new Board(At(this, -num, k), At(this, 1 - num, k), At(this, 2 - num, k), At(this, 3 - num, k), At(this, 4 - num, k), At(this, 5 - num, k), At(this, 6 - num, k), At(this, 7 - num, k));
			static ulong At(in Board b, int s, int num2)
			{
				if (num2 != 0)
				{
					return (Get(in b, s) << num2) | (Get(in b, s - 1) >> 64 - num2);
				}
				return Get(in b, s);
			}
			static ulong Get(in Board b, int s)
			{
				return s switch
				{
					0 => b.a, 
					1 => b.b, 
					2 => b.c, 
					3 => b.d, 
					4 => b.e, 
					5 => b.f, 
					6 => b.g, 
					7 => b.h, 
					_ => 0uL, 
				};
			}
		}

		internal int First()
		{
			if (!wide.IsZero)
			{
				return DefaultBlockSegmentGenerator.First(wide);
			}
			if (a != 0L)
			{
				return Low(a);
			}
			if (b != 0L)
			{
				return 64 + Low(b);
			}
			if (c != 0L)
			{
				return 128 + Low(c);
			}
			if (d != 0L)
			{
				return 192 + Low(d);
			}
			if (e != 0L)
			{
				return 256 + Low(e);
			}
			if (f != 0L)
			{
				return 320 + Low(f);
			}
			if (g != 0L)
			{
				return 384 + Low(g);
			}
			if (h != 0L)
			{
				return 448 + Low(h);
			}
			return -1;
		}

		private static int Low(ulong x)
		{
			int num = 0;
			if ((int)x == 0)
			{
				num += 32;
				x >>= 32;
			}
			if ((ushort)x == 0)
			{
				num += 16;
				x >>= 16;
			}
			if ((byte)x == 0)
			{
				num += 8;
				x >>= 8;
			}
			if ((x & 0xF) == 0L)
			{
				num += 4;
				x >>= 4;
			}
			if ((x & 3) == 0L)
			{
				num += 2;
				x >>= 2;
			}
			return num + (int)((x & 1) ^ 1);
		}

		public bool Equals(Board o)
		{
			if (a == o.a && b == o.b && c == o.c && d == o.d && e == o.e && f == o.f && g == o.g && h == o.h)
			{
				return wide == o.wide;
			}
			return false;
		}

		public override bool Equals(object? o)
		{
			if (o is Board o2)
			{
				return Equals(o2);
			}
			return false;
		}

		public override int GetHashCode()
		{
			ulong num = (a * 31 + b) * 31 + c;
			num = ((num * 31 + d) * 31 + e) * 31 + f;
			num = (num * 31 + g) * 31 + h;
			return ((int)num ^ (int)(num >> 32)) * 31 + wide.GetHashCode();
		}
	}

	private readonly record struct RootStart(Block? Sidebar, int Height);

	private readonly record struct SlabOption(Block Block, int X, int Y, Board Occupied, Board Gun);

	private readonly record struct SlabDead(BigInteger Groups, Board Free, Board Occupied, Board Gun);

	private sealed record Band(Board Target, int Cells);

	private (GraphKey Key, BitsetCoverGraph Graph, BigInteger[] Voids)? _lastGraph;

	private readonly HashSet<ResidualKey> _coverDead = new HashSet<ResidualKey>();

	private int _coverDeadHits;

	private static readonly Dictionary<string, TemplateSet> GunTemplates = new Dictionary<string, TemplateSet>(StringComparer.Ordinal);

	private readonly Dictionary<string, TemplateSet> _templateCache;

	private int _gunTemplateCacheHits;

	private int _gunTemplateCacheMisses;

	private long _firstSolutionWork = -1L;

	private long _bestSolutionWork = -1L;

	private Candidate? _bestSeen;

	private int _graphCacheHits;

	private int _graphBuilds;

	private int _coverCalls;

	private int _columnBands;

	private long _matrixWords;

	private readonly Dictionary<int, (int Area, int Aspect)> _blockPrimary = new Dictionary<int, (int, int)>();

	private Dictionary<string, string>? _primaryDocs;

	private readonly Dictionary<(int Version, int Height, int Width, BigInteger Groups), int[]> _widthOptions = new Dictionary<(int, int, int, BigInteger), int[]>();

	private Dictionary<int, Block[]> _rectanglesByWidth = new Dictionary<int, Block[]>();

	private Block[] _columnRectangles = Array.Empty<Block>();

	private int _rectangleVersion = -1;

	private readonly List<string> _firstBands = new List<string>();

	private readonly List<(Block B, int X, int Y)> _columnPicks = new List<(Block, int, int)>();

	private bool _expanded;

	private int _miniBlockCount = -1;

	private Block[]? _extensions;

	private string[]? _extensionKeys;

	public const long WorkLimit = 2000000L;

	public const int WitnessLimit = 64;

	private readonly LayoutProblem _p;

	private readonly LayoutItem[][] _groups;

	private readonly Dictionary<string, int> _groupIndex;

	private readonly List<Block> _blocks = new List<Block>();

	private readonly HashSet<string> _templateKeys = new HashSet<string>(StringComparer.Ordinal);

	private readonly HashSet<string> _gunIds;

	private Block[] _ordered = Array.Empty<Block>();

	private readonly Dictionary<string, Candidate> _candidates = new Dictionary<string, Candidate>(StringComparer.Ordinal);

	private long _work;

	private long _nodes;

	private long _limit;

	private long _templateNodes;

	private Func<Candidate, bool>? _certificate;

	private long _extraCertified;

	private long _compatExtension;

	private bool _certFound;

	private long _bandWork;

	private long _exactWork;

	private int _captureCalls;

	private int _duplicates;

	private int _rejected;

	private int _legacyTemplateCalls;

	private int _legacyTemplateBudgetHits;

	private int _sidebarPlans;

	private long _bandMemoHits;

	private long _subsetAreaRejects;

	private readonly Dictionary<BigInteger, BigInteger> _areaSubsets = new Dictionary<BigInteger, BigInteger>();

	private bool _hit;

	private int _height;

	private BigInteger _all;

	private BigInteger _blocked;

	private BigInteger _available;

	private BigInteger _allGroups;

	private readonly List<Placement> _placed = new List<Placement>();

	private readonly GenerationWork? _ledger;

	private readonly int _wide;

	private readonly long _occupiedArea;

	private readonly int[] _groupAreas;

	private readonly int[] _minimumAreas;

	private readonly int _itemArea;

	private int _slabBands;

	private int _slabResiduals;

	private int _columnResidualsCompleted;

	private int _columnResidualWitnessed;

	private readonly Dictionary<string, LayoutItem> _docs;

	private int _rootYields;

	private int _completedRoots;

	private readonly Dictionary<Block, BlockDomain> _domains = new Dictionary<Block, BlockDomain>();

	private readonly Dictionary<Block, PendingDomain> _partialDomains = new Dictionary<Block, PendingDomain>();

	private readonly Dictionary<GraphKey, ResidualCursor> _residualFrontiers = new Dictionary<GraphKey, ResidualCursor>();

	private readonly List<GraphKey> _residualFifo = new List<GraphKey>();

	private int _domainHeight = -1;

	private bool[] _open = Array.Empty<bool>();

	private int _precheckCalls;

	private int _precheckNoGroup;

	private int _precheckUncoverable;

	private int _precheckComponents;

	private int _precheckNoVoid;

	private int _domainBuilds;

	private int _domainHits;

	private readonly Dictionary<BigInteger, ulong[]> _areaWordSubsets = new Dictionary<BigInteger, ulong[]>();

	private readonly List<SlabOption> _slabPicks = new List<SlabOption>();

	private PooledSlabSet<SlabDead>? _slabDead;

	private SlabOption[][] _slabOptions = Array.Empty<SlabOption[]>();

	private int _slabOptionCount;

	private int[][] _residualIndices = Array.Empty<int[]>();

	private int[] _regularIndices = Array.Empty<int>();

	private readonly Dictionary<(int Y, int Height), Band?> _bandCache = new Dictionary<(int, int), Band>();

	private Board[] _miniCells = Array.Empty<Board>();

	private Block[] _regular = Array.Empty<Block>();

	private Block[] _byRootHeight = Array.Empty<Block>();

	private (Board Cells, Board Gun)[] _miniShapes = Array.Empty<(Board, Board)>();

	private Board _blockedBoard;

	private int _miniHeight = -1;

	private int _miniVersion = -1;

	private int _area;

	private readonly BudgetPlan _budget;

	private readonly CancellationToken _cancel;

	private int _scheduledRoots;

	private int _rounds;

	private const long _compatWork = 0L;

	private readonly List<int> _rootHeights = new List<int>();

	private (int Area, int Aspect) Primary(Block b)
	{
		if (_blockPrimary.TryGetValue(b.Id, out (int, int) value))
		{
			return value;
		}
		Charge(_expanded ? WorkStage.Columns : WorkStage.Library, 1850 + 570L * (long)b.Slots.Length);
		Dictionary<string, string> docs = _primaryDocs ?? (_primaryDocs = _p.Items.ToDictionary<LayoutItem, string, string>((LayoutItem i) => i.StableId, (LayoutItem i) => i.ItemId, StringComparer.Ordinal));
		value = (from g in b.Slots.GroupBy<Placement, string>((Placement q) => docs[q.StableId], StringComparer.Ordinal).Select(delegate(IGrouping<string, Placement> g)
			{
				int num = g.Max((Placement q) => q.X + q.Mask.Width) - g.Min((Placement q) => q.X);
				int num2 = g.Max((Placement q) => q.Y + q.Mask.Height) - g.Min((Placement q) => q.Y);
				return (Area: g.Sum((Placement q) => q.Mask.Area), Aspect: Math.Abs(num - num2));
			})
			orderby g.Area descending, g.Aspect
			select g).First();
		_blockPrimary.Add(b.Id, value);
		return value;
	}

	private void LoadLibrary()
	{
		Charge(WorkStage.Library, 460L * (long)_p.Items.Count + 150 * _occupiedArea + 180L * (long)_p.Usable.Length);
		BuildL1AndIrregular();
		foreach (Block block in _blocks)
		{
			Primary(block);
		}
	}

	private void TakeExtensions()
	{
		Charge(WorkStage.Library, 850 + 160L * (long)_blocks.Count);
		if (_extensions != null)
		{
			_blocks.AddRange(_extensions);
			_templateKeys.UnionWith(_extensionKeys);
			return;
		}
		HashSet<string> originalKeys = new HashSet<string>(_templateKeys, StringComparer.Ordinal);
		BuildCornerCompletions();
		BuildCombinedGuns();
		_extensions = _blocks.Skip(_miniBlockCount).ToArray();
		_extensionKeys = _templateKeys.Where((string k) => !originalKeys.Contains(k)).ToArray();
	}

	public void ReturnToSlabs()
	{
		if (_expanded)
		{
			Charge(WorkStage.Library, 850 + 180L * (long)(_blocks.Count - _miniBlockCount));
			_blocks.RemoveRange(_miniBlockCount, _blocks.Count - _miniBlockCount);
			_templateKeys.ExceptWith(_extensionKeys);
			_lastGraph = null;
			_coverDead.Clear();
			_residualFrontiers.Clear();
			_residualFifo.Clear();
			_widthOptions.Clear();
			_expanded = false;
		}
	}

	public void Expand()
	{
		if (!_expanded)
		{
			_expanded = true;
			_miniBlockCount = _blocks.Count;
			TakeExtensions();
		}
	}

	private BigInteger Rectangle(int width, int height, int x = 0, int y = 0)
	{
		BigInteger result = 0;
		BigInteger bigInteger = (BigInteger.One << width) - 1;
		for (int i = 0; i < height; i++)
		{
			result |= bigInteger << (y + i) * _p.Width + x;
		}
		return result;
	}

	private void BuildCornerCompletions()
	{
		Charge(WorkStage.Library, 150 + 65L * (long)_blocks.Count);
		Block[] array = _blocks.ToArray();
		foreach (Block b in array.Where((Block block) => block.Regular && !block.Rectangle))
		{
			Charge(WorkStage.Library, 570 + 220L * (long)_wide * b.Height);
			BigInteger bigInteger = Rectangle(b.Width, b.Height) ^ b.Bits;
			if (bigInteger == 0L)
			{
				continue;
			}
			List<int> list = new List<int>();
			for (int num = First(bigInteger); num >= 0; num = First(bigInteger))
			{
				Charge(WorkStage.Library, 200L * (long)_wide);
				list.Add(num);
				bigInteger &= ~(BigInteger.One << num);
			}
			int x = list.Min((int a) => a % _p.Width);
			int y = list.Min((int a) => a / _p.Width);
			int w = list.Max((int a) => a % _p.Width) - x + 1;
			int h = list.Max((int a) => a / _p.Width) - y + 1;
			if (list.Count != w * h)
			{
				continue;
			}
			Charge(WorkStage.Library, 65L * (long)_wide * array.Length);
			foreach (Block item in array.Where((Block c) => c.Regular && c.Rectangle && c.Width == w && c.Height == h && (c.Groups & b.Groups) == 0L))
			{
				Add(b.Slots.Concat(item.Slots.Select((Placement a) => a with
				{
					X = a.X + x,
					Y = a.Y + y
				})));
			}
		}
	}

	private void BuildCombinedGuns()
	{
		Charge(WorkStage.Library, 550 + 170L * (long)_p.Items.Count);
		LayoutItem[] array = _p.Items.Where((LayoutItem i) => _gunIds.Contains(i.StableId)).ToArray();
		if (array.Select((LayoutItem i) => i.ItemId).Distinct<string>(StringComparer.Ordinal).Count() >= 2)
		{
			Placement[][] array2 = IrregularPatterns(array, combined: true);
			foreach (Placement[] placements in array2)
			{
				Add(placements);
			}
		}
	}

	private Placement[][] IrregularPatterns(LayoutItem[] items, bool combined)
	{
		Charge(WorkStage.Template, 1700 + 75L * (long)_p.Usable.Length + 1100L * (long)items.Length);
		bool[,] array = new bool[_p.Width, _p.Height];
		for (int i = 0; i < _p.Height; i++)
		{
			for (int j = 0; j < _p.Width; j++)
			{
				array[j, i] = true;
			}
		}
		LayoutProblem p = new LayoutProblem
		{
			Width = _p.Width,
			Height = _p.Height,
			Usable = array,
			Items = items,
			CategoryOrder = _p.CategoryOrder
		};
		string key = (combined ? "mixed/" : "single/") + GlobalArrangeController.ProblemSignature(p);
		lock (_templateCache)
		{
			if (_ledger != null && _templateCache.TryGetValue(key, out TemplateSet value))
			{
				_ledger.DebitCalibrated(WorkStage.Template, value.ChargedNs, value.RawNs);
				_gunTemplateCacheHits++;
				return value.Patterns;
			}
			long num = _ledger?.Used ?? 0;
			long num2 = _ledger?.RawFor(WorkStage.Template) ?? 0;
			_gunTemplateCacheMisses++;
			int minimum = items.Min((LayoutItem layoutItem) => layoutItem.Orientations.Min((Orientation o) => o.Mask.Width));
			if (combined)
			{
				minimum = Math.Max(items.Max((LayoutItem layoutItem) => layoutItem.Orientations.Min((Orientation o) => o.Mask.Width)), (items.Sum((LayoutItem layoutItem) => layoutItem.Area) + _p.Height - 1) / _p.Height);
			}
			int[] source = ((!combined) ? new int[2]
			{
				_p.Width,
				Math.Max(minimum, items.Max((LayoutItem layoutItem) => layoutItem.Orientations.Min((Orientation o) => o.Mask.Width)))
			} : new int[1] { _p.Width });
			List<Placement[]> list = new List<Placement[]>();
			foreach (int item in from w in source.Distinct()
				where w >= minimum && w <= _p.Width
				select w)
			{
				Charge(WorkStage.Template, 55000 + 130L * (long)item * _p.Height + 1200L * (long)items.Length);
				bool[,] array2 = new bool[item, _p.Height];
				for (int num3 = 0; num3 < _p.Height; num3++)
				{
					for (int num4 = 0; num4 < item; num4++)
					{
						array2[num4, num3] = true;
					}
				}
				LayoutProblem layoutProblem = new LayoutProblem
				{
					Width = item,
					Height = _p.Height,
					Usable = array2,
					Items = items,
					CategoryOrder = _p.CategoryOrder
				};
				_legacyTemplateCalls++;
				TemplateAccounting.Result result = TemplateAccounting.Run(layoutProblem, _ledger, _cancel);
				_templateNodes += result.TotalNodes;
				if (result.TotalNodes >= 4000)
				{
					_legacyTemplateBudgetHits++;
				}
				Charge(WorkStage.Template, 12000 + 180L * (long)layoutProblem.Usable.Length + 1000L * (long)items.Length);
				Placement[][] layouts = result.Layouts;
				foreach (Placement[] array3 in layouts)
				{
					Charge(WorkStage.Template, 1000 + 260L * (long)layoutProblem.Usable.Length + 1100L * (long)items.Length);
					if (BlockSegmentChecks.Validate(layoutProblem, array3) == "")
					{
						list.Add(array3);
						break;
					}
				}
			}
			Placement[][] array4 = list.ToArray();
			if (_ledger != null)
			{
				if (_templateCache.Count >= 128)
				{
					_templateCache.Clear();
				}
				_templateCache.Add(key, new TemplateSet(array4, _ledger.Used - num, _ledger.RawFor(WorkStage.Template) - num2));
			}
			return array4;
		}
	}

	private void SearchColumnsAndCovers(long end, Func<Candidate, bool> good)
	{
		Charge(WorkStage.Columns, 850 + 110L * (long)_p.Items.Count + 75L * (long)_blocks.Count);
		_columnPicks.Clear();
		BigInteger gunGroups = 0;
		for (int i = 0; i < _groups.Length; i++)
		{
			if (_groups[i].Any((LayoutItem g) => _gunIds.Contains(g.StableId)))
			{
				gunGroups |= BigInteger.One << i;
			}
		}
		int[] array = (from b in _ordered
			where b.Regular && b.Rectangle
			orderby Primary(b).Area descending, Primary(b).Aspect, b.Area descending, b.Id
			select b.Height into h
			where h <= _height
			select h).Concat(Enumerable.Range(1, _height)).Distinct().ToArray();
		Block[] array2 = ((gunGroups == 0L) ? Array.Empty<Block>() : (from b in _ordered
			where b.Groups == gunGroups
			orderby b.Height, b.Width descending, b.Id
			select b).ToArray());
		List<ColumnRoot> list = new List<ColumnRoot>();
		for (int num = 0; num < Math.Max(array.Length, array2.Length); num++)
		{
			if (num < array2.Length)
			{
				list.Add(new ColumnRoot(array2[num], 0));
			}
			if (num == 0)
			{
				list.Add(new ColumnRoot(null, 0));
			}
			if (num < array.Length)
			{
				list.Add(new ColumnRoot(null, array[num]));
			}
		}
		Fair(list, end, WorkStage.Columns, good, delegate(ColumnRoot root)
		{
			Block gun = root.Gun;
			if ((object)gun != null)
			{
				for (int j = 0; j + gun.Height <= _height; j++)
				{
					for (int k = 0; k + gun.Width <= _p.Width; k++)
					{
						if (_hit || !Spend(band: true))
						{
							return;
						}
						Charge(WorkStage.Columns, 330L * (long)_wide);
						if (Place(gun, k, j, _blocked, out var bits))
						{
							_columnPicks.Add((gun, k, j));
							TryCover(gun.Groups, bits, GunBox(gun, k, j));
							_columnPicks.Clear();
						}
					}
				}
			}
			else if (root.Height == 0)
			{
				TryCover(0, 0, 0);
			}
			else
			{
				Columns(0, 0, 0, 0, 0, root.Height);
			}
		}, delegate
		{
			_columnPicks.Clear();
			_placed.Clear();
		}, (ColumnRoot root, long q) => (!(root.Gun != null)) ? ((root.Height != 0) ? q : Math.Min(350000000L, q * 4)) : Math.Min(350000000L, Math.Max(24000000L, q * 7)));
	}

	private void Columns(int y, BigInteger groups, BigInteger occupied, BigInteger gunbox, int depth, int rootHeight = 0)
	{
		if (_hit)
		{
			return;
		}
		Charge(WorkStage.Columns, 450L * (long)_wide);
		if (_coverDead.Contains(new ResidualKey(_height, _blocks.Count, groups, occupied, gunbox)))
		{
			_coverDeadHits++;
			return;
		}
		if (groups == _allGroups)
		{
			WithPrefix(() => Capture());
			return;
		}
		while (y < _height && (((_available & ~occupied) >> y * _p.Width) & ((BigInteger.One << _p.Width) - 1)) == 0L)
		{
			Charge(WorkStage.Columns, 115L * (long)_wide);
			y++;
		}
		if (y >= _height)
		{
			return;
		}
		if (depth >= 2)
		{
			TryCover(groups, occupied, gunbox);
			if (_hit || _coverDead.Contains(new ResidualKey(_height, _blocks.Count, groups, occupied, gunbox)))
			{
				return;
			}
		}
		Charge(WorkStage.Columns, 950 + 125L * (long)_wide * _blocks.Count);
		if (_rectangleVersion != _blocks.Count)
		{
			Charge(WorkStage.Columns, 650 + 570L * (long)_blocks.Count);
			_columnRectangles = (from b in _blocks
				where b.Regular && b.Rectangle
				orderby Primary(b).Area descending, Primary(b).Aspect, b.Area descending, b.Id
				select b).ToArray();
			_rectanglesByWidth = (from b in _columnRectangles
				group b by b.Width).ToDictionary((IGrouping<int, Block> g) => g.Key, (IGrouping<int, Block> g) => g.ToArray());
			_rectangleVersion = _blocks.Count;
		}
		int[] array = ((rootHeight == 0) ? (from b in _columnRectangles
			where (b.Groups & groups) == 0L
			select b.Height into h
			where y + h <= _height
			select h).Concat(Enumerable.Range(1, _height - y)).Distinct().ToArray() : new int[1] { rootHeight });
		int height;
		BigInteger profile;
		HashSet<(int, BigInteger)> failed;
		for (int num = 0; num < array.Length; num++)
		{
			height = array[num];
			if (height + y > _height)
			{
				continue;
			}
			Charge(WorkStage.Columns, 260 + 125L * (long)_wide * height);
			profile = (_blocked >> y * _p.Width) & ((BigInteger.One << _p.Width) - 1);
			bool flag = true;
			for (int num2 = 1; num2 < height; num2++)
			{
				if (((_blocked >> (y + num2) * _p.Width) & ((BigInteger.One << _p.Width) - 1)) != profile)
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				failed = new HashSet<(int, BigInteger)>();
				FillAcross(0, groups, occupied, gunbox);
				if (_hit)
				{
					return;
				}
			}
		}
		if (rootHeight == 0 && depth < 2 && !_hit)
		{
			TryCover(groups, occupied, gunbox);
		}
		bool FillAcross(int x, BigInteger gs, BigInteger oc, BigInteger gb)
		{
			Charge(WorkStage.Columns, 270L * (long)_wide);
			while (x < _p.Width && ((profile >> x) & BigInteger.One) != 0L)
			{
				x++;
			}
			if (x == _p.Width)
			{
				_columnBands++;
				if (_firstBands.Count < 24)
				{
					_firstBands.Add($"y={y},h={height},groups={gs}");
				}
				Columns(y + height, gs, oc, gb, depth + 1);
				return true;
			}
			(int, BigInteger) item = (x, gs);
			if (failed.Contains(item))
			{
				_bandMemoHits++;
				return false;
			}
			int i;
			for (i = x; i < _p.Width && ((profile >> i) & BigInteger.One) == 0L; i++)
			{
			}
			bool flag2 = false;
			int[] array2 = WidthOptions(height, i - x, gs);
			foreach (int width in array2)
			{
				flag2 |= Stack(x, 0, width, gs, oc, gb);
			}
			if (!flag2 && !_hit)
			{
				failed.Add(item);
			}
			return flag2;
		}
		bool Stack(int x0, int dy, int width, BigInteger sg, BigInteger so, BigInteger sb)
		{
			if (_hit)
			{
				return false;
			}
			Charge(WorkStage.Columns, 100L * (long)_wide);
			if (dy == height)
			{
				return FillAcross(x0 + width, sg, so, sb);
			}
			bool flag2 = false;
			Charge(WorkStage.Columns, 45L * (long)_wide * _rectanglesByWidth[width].Length);
			Block[] array2 = _rectanglesByWidth[width];
			foreach (Block block in array2)
			{
				if (block.Width == width && block.Height <= height - dy && !((block.Groups & sg) != 0L))
				{
					if (!Spend(band: true))
					{
						return flag2;
					}
					Charge(WorkStage.Columns, 240L * (long)_wide);
					if (Place(block, x0, y + dy, _blocked | so, out var bits))
					{
						_columnPicks.Add((block, x0, y + dy));
						flag2 |= Stack(x0, dy + block.Height, width, sg | block.Groups, so | bits, sb | GunBox(block, x0, y + dy));
						_columnPicks.RemoveAt(_columnPicks.Count - 1);
						if (_hit)
						{
							return flag2;
						}
					}
				}
			}
			return flag2;
		}
	}

	private int[] WidthOptions(int height, int remainingWidth, BigInteger groups)
	{
		Charge(WorkStage.Columns, 130L * (long)_wide);
		(int, int, int, BigInteger) key = (_blocks.Count, height, remainingWidth, groups);
		if (_widthOptions.TryGetValue(key, out int[] value))
		{
			return value;
		}
		List<(int, int, int)> list = new List<(int, int, int)>();
		foreach (KeyValuePair<int, Block[]> item in _rectanglesByWidth)
		{
			Charge(WorkStage.Columns, 60L);
			if (item.Key > remainingWidth)
			{
				continue;
			}
			int num = -1;
			int num2 = int.MaxValue;
			Charge(WorkStage.Columns, 52L * (long)_wide * item.Value.Length);
			ulong num3 = 1uL;
			BigInteger bigInteger = 1;
			Block[] value2 = item.Value;
			foreach (Block block in value2)
			{
				if (block.Height <= height && (block.Groups & groups) == 0L)
				{
					(int, int) tuple = Primary(block);
					num = Math.Max(num, tuple.Item1);
					num2 = Math.Min(num2, tuple.Item2);
					if (height < 64)
					{
						num3 |= num3 << block.Height;
					}
					else
					{
						bigInteger |= bigInteger << block.Height;
					}
				}
			}
			bool flag = ((height < 64) ? (((num3 >> height) & 1) != 0) : (((bigInteger >> height) & BigInteger.One) != 0L));
			if (num >= 0 && flag)
			{
				list.Add((item.Key, num, num2));
			}
		}
		list.Sort(delegate((int Width, int Area, int Aspect) a, (int Width, int Area, int Aspect) b)
		{
			int num4 = b.Area.CompareTo(a.Area);
			if (num4 != 0)
			{
				return num4;
			}
			num4 = a.Aspect.CompareTo(b.Aspect);
			return (num4 == 0) ? b.Width.CompareTo(a.Width) : num4;
		});
		int[] array = list.Select<(int, int, int), int>(((int Width, int Area, int Aspect) z) => z.Width).ToArray();
		if (_widthOptions.Count < 200000)
		{
			_widthOptions.Add(key, array);
		}
		return array;
	}

	private void WithPrefix(Func<bool> action)
	{
		Charge(WorkStage.Witness, 350 + 160L * (long)_columnPicks.Sum<(Block, int, int)>(((Block B, int X, int Y) p) => p.B.Slots.Length));
		int count = _placed.Count;
		foreach (var columnPick in _columnPicks)
		{
			Placement[] slots = columnPick.B.Slots;
			foreach (Placement placement in slots)
			{
				_placed.Add(placement with
				{
					X = placement.X + columnPick.X,
					Y = placement.Y + columnPick.Y
				});
			}
		}
		action();
		_placed.RemoveRange(count, _placed.Count - count);
	}

	private void TryCover(BigInteger groups, BigInteger occupied, BigInteger gunbox)
	{
		if (_hit)
		{
			return;
		}
		Charge(WorkStage.CoverPrep, 550 + 90L * (long)_p.Items.Count + 5L * (long)_height * _p.Width);
		ResidualKey item = new ResidualKey(_height, _blocks.Count, groups, occupied, gunbox);
		if (_coverDead.Contains(item))
		{
			_coverDeadHits++;
			return;
		}
		_coverCalls++;
		int num = _itemArea - _columnPicks.Sum<(Block, int, int)>(((Block B, int X, int Y) b) => b.B.Area);
		BigInteger bigInteger = _available & ~occupied;
		int num2 = Pop(bigInteger) - num;
		if (num2 < 0)
		{
			return;
		}
		BigInteger bigInteger2 = bigInteger & gunbox;
		int num3 = Pop(bigInteger2);
		GraphKey graphKey = new GraphKey(_height, _blocks.Count, groups, occupied, bigInteger2);
		(GraphKey, BitsetCoverGraph, BigInteger[])? lastGraph = _lastGraph;
		BitsetCoverGraph bitsetCoverGraph;
		BigInteger[] array;
		if (lastGraph.HasValue)
		{
			(GraphKey, BitsetCoverGraph, BigInteger[]) valueOrDefault = lastGraph.GetValueOrDefault();
			if (valueOrDefault.Item1 == graphKey)
			{
				bitsetCoverGraph = valueOrDefault.Item2;
				array = valueOrDefault.Item3;
				_graphCacheHits++;
				goto IL_038f;
			}
		}
		_lastGraph = null;
		HashSet<BigInteger> hashSet = new HashSet<BigInteger>();
		for (int num4 = num2; num4 >= Math.Max(0, num2 - num3); num4--)
		{
			Charge(WorkStage.CoverPrep, 95L);
			if (num4 == 0)
			{
				hashSet.Add(0);
			}
			else
			{
				for (int num5 = 1; num5 <= _p.Width; num5++)
				{
					Charge(WorkStage.CoverPrep, 70L);
					int num6 = (num4 + num5 - 1) / num5;
					if (num6 > _height)
					{
						continue;
					}
					for (int num7 = 0; num7 < 2; num7++)
					{
						Charge(WorkStage.CoverPrep, 185L * (long)_wide * num6);
						BigInteger bigInteger3 = 0;
						int num8 = num4;
						int num9 = _height - 1;
						while (num8 > 0)
						{
							int num10 = Math.Min(num8, num5);
							num8 -= num10;
							int num11 = ((num7 == 0) ? (_p.Width - num10) : 0);
							bigInteger3 |= (BigInteger.One << num10) - 1 << num9 * _p.Width + num11;
							num9--;
						}
						if ((bigInteger3 & (_blocked | occupied)) == 0L)
						{
							hashSet.Add(bigInteger3);
						}
					}
				}
			}
		}
		if (hashSet.Count == 0)
		{
			_precheckNoVoid++;
		}
		List<BigInteger> list = hashSet.ToList();
		List<PreparedRow> list2 = PrepareResidual(graphKey, groups, bigInteger, bigInteger2, list, num2);
		if (list2 == null)
		{
			_columnResidualsCompleted++;
			_coverDead.Add(item);
			return;
		}
		array = (from b in list
			orderby VoidPerimeter(b), b
			select b).ToArray();
		bitsetCoverGraph = new BitsetCoverGraph(this, groups, occupied, bigInteger2, list2);
		Forget(graphKey);
		_graphBuilds++;
		_lastGraph = (graphKey, bitsetCoverGraph, array);
		goto IL_038f;
		IL_038f:
		bool flag = false;
		BigInteger[] array2 = array;
		foreach (BigInteger space in array2)
		{
			if (_hit)
			{
				break;
			}
			flag |= bitsetCoverGraph.Solve(this, space);
		}
		if (!_hit && num2 > 0 && !flag)
		{
			flag = bitsetCoverGraph.Solve(this, 0, flexible: true);
		}
		if (!_hit)
		{
			_columnResidualsCompleted++;
		}
		if (flag)
		{
			_columnResidualWitnessed++;
		}
		if (!flag && !_hit)
		{
			_coverDead.Add(item);
			_lastGraph = null;
		}
	}

	private int VoidPerimeter(BigInteger b)
	{
		if (b == 0L)
		{
			return 0;
		}
		int num = _p.Width;
		int num2 = _height;
		int num3 = 0;
		int num4 = 0;
		Charge(WorkStage.CoverPrep, 140 + 4L * (long)b.GetByteCount(isUnsigned: true));
		byte[] array = b.ToByteArray(isUnsigned: true);
		for (int i = 0; i < array.Length; i++)
		{
			uint num5 = array[i];
			if (num5 == 0)
			{
				continue;
			}
			Charge(WorkStage.CoverPrep, 170L);
			int num6 = 0;
			while (num6 < 8 && num5 != 0)
			{
				if ((num5 & 1) != 0)
				{
					int num7 = i * 8 + num6;
					int val = num7 % _p.Width;
					int val2 = num7 / _p.Width;
					num = Math.Min(num, val);
					num3 = Math.Max(num3, val);
					num2 = Math.Min(num2, val2);
					num4 = Math.Max(num4, val2);
				}
				num6++;
				num5 >>= 1;
			}
		}
		return 2 * (num3 - num + num4 - num2 + 2);
	}

	private static int Pop(BigInteger value)
	{
		int byteCount = value.GetByteCount(isUnsigned: true);
		// stackalloc cannot be assigned to a Span in a separate statement; keep it inline.
		Span<byte> span = ((byteCount <= 128) ? stackalloc byte[byteCount] : new byte[byteCount]);
		int bytesWritten = byteCount;
		Span<byte> span2 = span;
		value.TryWriteBytes(span2, out bytesWritten, isUnsigned: true);
		int num = 0;
		span = span2;
		for (bytesWritten = 0; bytesWritten < span.Length; bytesWritten++)
		{
			byte num2 = span[bytesWritten];
			uint num3 = (uint)(num2 - ((num2 >>> 1) & 0x55));
			num3 = (num3 & 0x33) + ((num3 >> 2) & 0x33);
			num += (int)((num3 + (num3 >> 4)) & 0xF);
		}
		return num;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private void Charge(WorkStage stage, long ns)
	{
		_ledger?.Debit(stage, ns);
	}

	public DefaultBlockSegmentGenerator(LayoutProblem input, BudgetPlan budget, CancellationToken cancel = default(CancellationToken))
		: this(input, budget, cancel, null)
	{
	}

	internal DefaultBlockSegmentGenerator(LayoutProblem input, BudgetPlan budget, CancellationToken cancel, GenerationWork? ledger, bool isolateTemplates = false)
	{
		_templateCache = (isolateTemplates ? new Dictionary<string, TemplateSet>(StringComparer.Ordinal) : GunTemplates);
		_p = input;
		_budget = budget;
		_cancel = cancel;
		_ledger = ledger;
		_wide = ((input.Usable.Length <= 512) ? 1 : Math.Max(2, (input.Usable.Length + 255) / 256));
		Charge(WorkStage.Library, 50000 + 1400L * (long)input.Items.Count + 200L * (long)input.Usable.Length);
		_occupiedArea = ((IEnumerable<LayoutItem>)input.Items).Sum((Func<LayoutItem, long>)((LayoutItem i) => i.Area)) + ((IEnumerable<Placement>)input.Fixed).Sum((Func<Placement, long>)((Placement z) => z.Mask.Area));
		_docs = _p.Items.ToDictionary<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal);
		_gunIds = (from i in _p.Items
			where i.Categories.Contains<string>("FIREARM", StringComparer.Ordinal)
			select i.StableId).ToHashSet<string>(StringComparer.Ordinal);
		_groups = (from g in _p.Items.GroupBy<LayoutItem, string>((LayoutItem i) => i.ItemId, StringComparer.Ordinal).OrderBy<IGrouping<string, LayoutItem>, string>((IGrouping<string, LayoutItem> g) => g.Key, StringComparer.Ordinal)
			select g.OrderBy<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal).ToArray()).ToArray();
		_groupIndex = _groups.Select((LayoutItem[] g, int i) => (ItemId: g[0].ItemId, i: i)).ToDictionary<(string, int), string, int>(((string ItemId, int i) a) => a.ItemId, ((string ItemId, int i) a) => a.i, StringComparer.Ordinal);
		_groupAreas = _groups.Select((LayoutItem[] g) => g.Sum((LayoutItem i) => i.Area)).ToArray();
		_minimumAreas = _groups.Select((LayoutItem[] g) => g.Sum((LayoutItem i) => i.Orientations.Min((Orientation o) => o.Mask.Area))).ToArray();
		_itemArea = _groupAreas.Sum();
		_allGroups = (BigInteger.One << _groups.Length) - 1;
		LoadLibrary();
	}

	private void Add(IEnumerable<Placement> placements)
	{
		Placement[] array = placements.ToArray();
		if (array.Length == 0)
		{
			return;
		}
		Charge(WorkStage.Library, 4300 + 1050L * (long)array.Length);
		int x0 = array.Min((Placement a) => a.X);
		int y0 = array.Min((Placement a) => a.Y);
		array = array.Select((Placement a) => a with
		{
			X = a.X - x0,
			Y = a.Y - y0
		}).OrderBy<Placement, string>((Placement a) => a.StableId, StringComparer.Ordinal).ToArray();
		int num = array.Max((Placement a) => a.X + a.Mask.Width);
		int num2 = array.Max((Placement a) => a.Y + a.Mask.Height);
		if (num > _p.Width || num2 > _p.Height)
		{
			return;
		}
		string item = Native34Solver.Key(array);
		if (!_templateKeys.Add(item))
		{
			return;
		}
		Charge(WorkStage.Library, 420L * (long)_wide * ((IEnumerable<Placement>)array).Sum((Func<Placement, long>)((Placement a) => a.Mask.Area)) + 1500L * (long)array.Length);
		BigInteger groups = 0;
		BigInteger bigInteger = 0;
		IGrouping<string, Placement>[] array2 = array.GroupBy<Placement, string>((Placement a) => _docs[a.StableId].ItemId, StringComparer.Ordinal).ToArray();
		IGrouping<string, Placement>[] array3 = array2;
		foreach (IGrouping<string, Placement> grouping in array3)
		{
			int num4 = _groupIndex[grouping.Key];
			if (grouping.Count() != _groups[num4].Length)
			{
				return;
			}
			groups |= BigInteger.One << num4;
		}
		Placement[] array4 = array;
		foreach (Placement placement in array4)
		{
			foreach (Cell cell in placement.Mask.Cells)
			{
				BigInteger bigInteger2 = BigInteger.One << (placement.Y + cell.Y) * _p.Width + placement.X + cell.X;
				if ((bigInteger & bigInteger2) != 0L)
				{
					return;
				}
				bigInteger |= bigInteger2;
			}
		}
		array3 = array2;
		for (int num3 = 0; num3 < array3.Length; num3++)
		{
			if (BlockSegmentChecks.Parts(array3[num3].SelectMany((Placement a) => a.Mask.Cells.Select((Cell c) => new Cell(a.X + c.X, a.Y + c.Y))).ToHashSet()).Count != 1)
			{
				return;
			}
		}
		int pivotX = (from c in array.SelectMany((Placement a) => a.Mask.Cells.Select((Cell c) => new Cell(a.X + c.X, a.Y + c.Y)))
			where c.Y == 0
			select c).Min((Cell c) => c.X);
		int num5 = array.Sum((Placement a) => a.Mask.Area);
		BigInteger gunBits = 0;
		array4 = array;
		foreach (Placement placement2 in array4)
		{
			if (_gunIds.Contains(placement2.StableId))
			{
				for (int num6 = 0; num6 < placement2.Mask.Height; num6++)
				{
					gunBits |= (BigInteger.One << placement2.Mask.Width) - 1 << (placement2.Y + num6) * _p.Width + placement2.X;
				}
			}
		}
		bool regular = array.All((Placement a) => a.GameOrientation == 0 && a.Mask.Area == a.Mask.Width * a.Mask.Height);
		_blocks.Add(new Block(_blocks.Count, groups, array, num, num2, pivotX, bigInteger, num5 == num * num2, num5, gunBits, regular));
	}

	private Placement At(LayoutItem i, int x, int y, Orientation o)
	{
		return new Placement(i.StableId, x, y, o.GameOrientation, o.Mask, i.PrimaryCategory, o.Rotated);
	}

	private void AddRegular(LayoutItem[] g, Orientation o, Placement[] q, int w, int h)
	{
		Charge(WorkStage.Library, 2800 + 650L * (long)q.Length + 70L * (long)_wide * o.Mask.Height * q.Length);
		if (!_templateKeys.Add(Native34Solver.Key(q)))
		{
			return;
		}
		BigInteger bits = 0;
		BigInteger gunBits = 0;
		foreach (Placement placement in q)
		{
			BigInteger bigInteger = Rectangle(o.Mask.Width, o.Mask.Height, placement.X, placement.Y);
			bits |= bigInteger;
			if (_gunIds.Contains(placement.StableId))
			{
				gunBits |= bigInteger;
			}
		}
		int num = q.Length * o.Mask.Area;
		_blocks.Add(new Block(_blocks.Count, BigInteger.One << _groupIndex[g[0].ItemId], q, w, h, 0, bits, num == w * h, num, gunBits, o.GameOrientation == 0));
	}

	private void BuildL1AndIrregular()
	{
		LayoutItem[][] groups = _groups;
		foreach (LayoutItem[] array in groups)
		{
			Charge(WorkStage.Library, 1000 + 90L * (long)array.Length);
			Orientation o = array[0].Orientations.FirstOrDefault((Orientation a) => a.GameOrientation == 0) ?? array[0].Orientations[0];
			int num = array.Length;
			int w = o.Mask.Width;
			int h = o.Mask.Height;
			bool flag = o.Mask.Area == w * h;
			int c;
			for (c = 1; c <= num && c * w <= _p.Width; c++)
			{
				Charge(WorkStage.Library, 100 + 120L * (long)num);
				int num2 = (num + c - 1) / c;
				if (num2 * h <= _p.Height)
				{
					Placement[] array2 = array.Select((LayoutItem i2, int k) => At(i2, k % c * w, k / c * h, o)).ToArray();
					if (flag)
					{
						AddRegular(array, o, array2, c * w, num2 * h);
					}
					else
					{
						Add(array2);
					}
				}
			}
			for (int r = 1; r <= num && r * h <= _p.Height; r++)
			{
				Charge(WorkStage.Library, 100 + 250L * (long)num);
				int num3 = (num + r - 1) / r;
				if (num3 * w <= _p.Width)
				{
					(int x, int y)[] slots = (from k in Enumerable.Range(0, num)
						select (x: k / r * w, y: k % r * h) into a
						orderby a.y, a.x
						select a).ToArray();
					Placement[] array3 = array.Select((LayoutItem i2, int k) => At(i2, slots[k].x, slots[k].y, o)).ToArray();
					if (flag)
					{
						AddRegular(array, o, array3, num3 * w, ((num <= r) ? num : r) * h);
					}
					else
					{
						Add(array3);
					}
				}
			}
			if (o.Mask.Area != w * h)
			{
				Placement[][] array4 = IrregularPatterns(array, combined: false);
				foreach (Placement[] placements in array4)
				{
					Add(placements);
				}
			}
		}
	}

	public void AddReferencePatterns(IReadOnlyList<Placement> reference)
	{
		Dictionary<string, LayoutItem> docs = _p.Items.ToDictionary<LayoutItem, string>((LayoutItem i) => i.StableId, StringComparer.Ordinal);
		Placement[] array = reference.Where((Placement a) => docs[a.StableId].Categories.Contains<string>("FIREARM", StringComparer.Ordinal)).ToArray();
		if (array.Select((Placement a) => docs[a.StableId].ItemId).Distinct<string>(StringComparer.Ordinal).Count() > 1)
		{
			Add(array);
		}
	}

	public void Retain(Func<Candidate, bool> predicate)
	{
		Charge(WorkStage.Admission, 300 + 450L * (long)_candidates.Count);
		string[] array = (from p in _candidates
			where !predicate(p.Value)
			select p.Key).ToArray();
		foreach (string key in array)
		{
			_candidates.Remove(key);
		}
	}

	private bool Spend(bool band = false)
	{
		if (_candidates.Count >= 64)
		{
			_hit = true;
			return false;
		}
		if (_work >= _limit && _compatExtension > 0)
		{
			if (!_certFound)
			{
				_limit += _compatExtension;
			}
			_compatExtension = 0L;
		}
		if (_work >= _limit)
		{
			_hit = true;
			return false;
		}
		if ((_work & 0x3FF) == 0L)
		{
			_cancel.ThrowIfCancellationRequested();
		}
		_work++;
		if (band)
		{
			_bandWork++;
		}
		else
		{
			_exactWork++;
		}
		return true;
	}

	private static int First(BigInteger bits)
	{
		byte[] array = bits.ToByteArray();
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] == 0)
			{
				continue;
			}
			for (int j = 0; j < 8; j++)
			{
				if ((array[i] & (1 << j)) != 0)
				{
					return i * 8 + j;
				}
			}
		}
		return -1;
	}

	private bool Place(Block b, int x, int y, BigInteger used, out BigInteger bits)
	{
		bits = 0;
		if (x < 0 || y < 0 || x + b.Width > _p.Width || y + b.Height > _height)
		{
			return false;
		}
		bits = b.Bits << y * _p.Width + x;
		return (bits & used) == 0L;
	}

	private BigInteger GunBox(Block b, int x, int y)
	{
		return b.GunBits << y * _p.Width + x;
	}

	private bool AreaPossible(BigInteger groups, int left)
	{
		Charge(WorkStage.Slab, 110 * _wide);
		if (_groups.Length <= 64 && _area <= 4096)
		{
			return AreaPossibleWords(groups, left);
		}
		if (!_areaSubsets.TryGetValue(groups, out var value))
		{
			Charge(WorkStage.Slab, 250 + 150L * (long)_wide * _groups.Length);
			value = BigInteger.One;
			for (int i = 0; i < _groups.Length; i++)
			{
				if ((groups & (BigInteger.One << i)) == 0L)
				{
					value |= value << _groupAreas[i];
				}
			}
			if (_areaSubsets.Count < 200000)
			{
				_areaSubsets.Add(groups, value);
			}
		}
		int num;
		if (left >= 0)
		{
			num = ((((value >> left) & BigInteger.One) != 0L) ? 1 : 0);
			if (num != 0)
			{
				goto IL_0104;
			}
		}
		else
		{
			num = 0;
		}
		_subsetAreaRejects++;
		goto IL_0104;
		IL_0104:
		return (byte)num != 0;
	}

	private bool Capture()
	{
		_captureCalls++;
		Charge(WorkStage.Witness, 3400 + 500L * (long)_placed.Count);
		Placement[] array = _placed.OrderBy<Placement, string>((Placement a) => a.StableId, StringComparer.Ordinal).ToArray();
		string key = Native34Solver.Key(array);
		if (_candidates.ContainsKey(key))
		{
			_duplicates++;
			return true;
		}
		Charge(WorkStage.Witness, 28000 + 1400L * (long)_placed.Count + 280L * (long)_p.Usable.Length + 100 * _occupiedArea + 20L * (long)_gunIds.Count * _gunIds.Count);
		if (BlockSegmentChecks.Validate(_p, array) != "")
		{
			_rejected++;
			return false;
		}
		BlockSegmentChecks.Counts counts = BlockSegmentChecks.Measure(_p, array);
		if (!counts.AllFreeBottomConnected)
		{
			_rejected++;
			return false;
		}
		Charge(WorkStage.Admission, 5500L);
		Candidate candidate = new Candidate(array, counts, key);
		_candidates.Add(key, candidate);
		if (!_certFound && (_extraCertified > 0 || _compatExtension > 0) && _certificate(candidate))
		{
			_certFound = true;
			_limit += _extraCertified;
			_extraCertified = 0L;
		}
		if (_firstSolutionWork < 0)
		{
			_firstSolutionWork = _work;
		}
		if (_bestSeen == null || new CandidateComparer().Compare(candidate, _bestSeen) < 0)
		{
			_bestSeen = candidate;
			_bestSolutionWork = _work;
		}
		return true;
	}

	public SearchResult Search(int height, long additionalWork, bool columns, Func<Candidate, bool> alreadyGood, bool optional = true, long quotaNs = long.MaxValue)
	{
		_height = Math.Min(height, _p.Height);
		_limit = _work + additionalWork;
		_hit = false;
		_placed.Clear();
		long limit = _limit;
		_certificate = alreadyGood;
		_compatExtension = 0L;
		_certFound = false;
		_extraCertified = ((columns && optional) ? _budget.CertifiedColumns : 0);
		long previous = ((_ledger != null && quotaNs < _ledger.SliceRemaining) ? _ledger.SetSlice(quotaNs) : 350000000);
		try
		{
			Charge(columns ? WorkStage.Columns : WorkStage.Slab, 3500 + 500L * (long)_blocks.Count + 180L * (long)_wide * _p.Usable.Length);
			_ordered = (from b in _blocks
				orderby b.Area descending, Math.Abs(b.Width - b.Height), b.Width descending, b.Id
				select b).ToArray();
			_all = (BigInteger.One << checked(_p.Width * _p.Height)) - 1;
			_blocked = 0;
			for (int num = 0; num < _p.Height; num++)
			{
				for (int num2 = 0; num2 < _p.Width; num2++)
				{
					if (num >= _height || !_p.Usable[num2, num])
					{
						_blocked |= BigInteger.One << num * _p.Width + num2;
					}
				}
			}
			foreach (Placement item in _p.Fixed)
			{
				foreach (Cell cell in item.Mask.Cells)
				{
					_blocked |= BigInteger.One << (item.Y + cell.Y) * _p.Width + item.X + cell.X;
				}
			}
			_available = _all & ~_blocked;
			if (additionalWork > 0)
			{
				if (columns)
				{
					SearchColumnsAndCovers(limit, alreadyGood);
				}
				else
				{
					SearchMini(limit, alreadyGood);
				}
			}
		}
		catch (GenerationWork.Exhaustion)
		{
			_hit = true;
		}
		catch (GenerationWork.SliceYield)
		{
			_hit = true;
		}
		finally
		{
			_ledger?.RestoreSlice(previous);
			_placed.Clear();
			_columnPicks.Clear();
			_slabPicks.Clear();
		}
		return new SearchResult(_candidates.Values.OrderBy((Candidate c) => c, new CandidateComparer()).ToArray(), _work, _nodes, _hit, !_hit, _blocks.Count, _templateNodes)
		{
			BandWork = _bandWork,
			ExactWork = _exactWork,
			CaptureCalls = _captureCalls,
			DuplicateWitnesses = _duplicates,
			RejectedWitnesses = _rejected,
			LegacyTemplateCalls = _legacyTemplateCalls,
			LegacyTemplateBudgetHits = _legacyTemplateBudgetHits,
			SidebarPlans = _sidebarPlans,
			BandMemoHits = _bandMemoHits,
			SubsetAreaRejects = _subsetAreaRejects,
			GraphCacheHits = _graphCacheHits,
			GraphBuilds = _graphBuilds,
			MatrixWords = _matrixWords,
			CoverCalls = _coverCalls,
			CoverDeadHits = _coverDeadHits,
			ColumnBands = _columnBands,
			FirstBands = string.Join(";", _firstBands),
			GunTemplateCacheHits = _gunTemplateCacheHits,
			GunTemplateCacheMisses = _gunTemplateCacheMisses,
			FirstSolutionWork = _firstSolutionWork,
			BestSolutionWork = _bestSolutionWork,
			ScheduledRoots = _scheduledRoots,
			RootRounds = _rounds,
			RootHeights = string.Join(",", _rootHeights),
			CompatibilityWork = 0L,
			WorkLimitHit = (_work >= Math.Max(limit, _limit)),
			SlabBands = _slabBands,
			SlabResiduals = _slabResiduals,
			ColumnResidualsCompleted = _columnResidualsCompleted,
			ColumnResidualWitnessed = _columnResidualWitnessed,
			Prechecks = _precheckCalls,
			NoRowGroup = _precheckNoGroup,
			Uncoverable = _precheckUncoverable,
			ComponentCapacity = _precheckComponents,
			NoVoid = _precheckNoVoid,
			DomainsBuilt = _domainBuilds,
			DomainHits = _domainHits,
			RootYields = _rootYields,
			CompletedRoots = _completedRoots
		};
	}

	private void Fair<T>(List<T> roots, long end, WorkStage stage, Func<Candidate, bool> good, Action<T> visit, Action clear, Func<T, long, long>? turn = null)
	{
		_scheduledRoots += roots.Count;
		long num = _ledger?.SliceRemaining ?? 12000000;
		long num2 = Math.Max(400000L, Math.Min(3000000L, num / Math.Max(1L, (long)roots.Count * 2L)));
		long num3 = Math.Max(64L, _budget.RootSlice);
		while (roots.Count > 0 && _work < end && (_ledger == null || _ledger.SliceRemaining >= 1000))
		{
			_rounds++;
			Charge(stage, 200 + 25L * (long)roots.Count);
			bool flag = false;
			long num4 = _ledger?.Used ?? _work;
			int num5 = 0;
			while (num5 < roots.Count && _work < end && (_ledger == null || _ledger.SliceRemaining >= 1000))
			{
				_limit = Math.Min(end, _work + num3);
				long previous = _ledger?.SetSlice(turn?.Invoke(roots[num5], num2) ?? num2) ?? 0;
				_hit = false;
				try
				{
					visit(roots[num5]);
				}
				catch (GenerationWork.SliceYield)
				{
					_hit = true;
				}
				finally
				{
					clear();
					_ledger?.RestoreSlice(previous);
				}
				if (_candidates.Count >= 64)
				{
					return;
				}
				if (_hit)
				{
					_rootYields++;
					flag = true;
					num5++;
				}
				else
				{
					_completedRoots++;
					roots.RemoveAt(num5);
				}
			}
			if (_candidates.Values.Any(good))
			{
				_hit = false;
				return;
			}
			long num6 = _ledger?.SliceRemaining ?? 0;
			if (!flag || _work >= end || (_ledger != null && num6 < 1000) || (_ledger != null && num2 >= num6 && _ledger.Used == num4))
			{
				break;
			}
			num2 = Math.Min(350000000L, num2 * 4);
			num3 = Math.Min(2000000L, num3 * 4);
		}
		_hit = roots.Count > 0;
	}

	private void Forget(GraphKey key)
	{
		_residualFrontiers.Remove(key);
		_residualFifo.Remove(key);
	}

	private bool[] Open(BigInteger bits)
	{
		bool[] array = new bool[_p.Width * _height];
		byte[] array2 = bits.ToByteArray(isUnsigned: true);
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = i >> 3 < array2.Length && (array2[i >> 3] & (1 << (i & 7))) != 0;
		}
		return array;
	}

	private BlockDomain Domain(Block b)
	{
		if (_domainHeight != _height)
		{
			Charge(WorkStage.CoverPrep, 1300 + 24L * (long)_p.Width * _height + 300L * (long)_domains.Count);
			_open = Open(_available);
			_domainHeight = _height;
			_domains.Clear();
			_partialDomains.Clear();
		}
		if (_domains.TryGetValue(b, out BlockDomain value))
		{
			_domainHits++;
			return value;
		}
		if (!_partialDomains.TryGetValue(b, out PendingDomain value2))
		{
			Charge(WorkStage.CoverPrep, 670 + 200L * (long)b.Slots.Length + 16L * (long)b.Area);
			List<int> list = new List<int>(b.Area);
			Dictionary<int, int> groupStarts = new Dictionary<int, int>();
			Placement[] slots = b.Slots;
			foreach (Placement placement in slots)
			{
				int key = _groupIndex[_docs[placement.StableId].ItemId];
				foreach (Cell cell in placement.Mask.Cells)
				{
					int num = (placement.Y + cell.Y) * _p.Width + placement.X + cell.X;
					if (!groupStarts.ContainsKey(key))
					{
						groupStarts.Add(key, num);
					}
					list.Add(num);
				}
			}
			int[] array = groupStarts.Keys.OrderBy((int g) => g).ToArray();
			value2 = new PendingDomain(list.ToArray(), array, array.Select((int g) => groupStarts[g]).ToArray());
			_partialDomains.Add(b, value2);
		}
		int[] offsets = value2.Offsets;
		int num2 = _p.Width - b.Width + 1;
		int num3 = num2 * Math.Max(0, _height - b.Height + 1);
		while (value2.Next < num3)
		{
			Charge(WorkStage.CoverPrep, 52 + 5L * (long)Math.Min(32, offsets.Length));
			int num4 = value2.Next % num2;
			int num5 = value2.Next / num2;
			int at = num5 * _p.Width + num4;
			if (FitsMask(_open, at, offsets, 5))
			{
				value2.Found.Add(new Anchor(num4, num5, at));
			}
			value2.Next++;
		}
		BlockDomain blockDomain = new BlockDomain(offsets, value2.Groups, value2.Starts, value2.Found.ToArray());
		_partialDomains.Remove(b);
		_domains.Add(b, blockDomain);
		_domainBuilds++;
		return blockDomain;
	}

	private bool FitsMask(bool[] allowed, int at, int[] offsets, int unit)
	{
		for (int i = 0; i < offsets.Length; i++)
		{
			if (i != 0 && (i & 0x1F) == 0)
			{
				Charge(WorkStage.CoverPrep, (long)unit * (long)Math.Min(32, offsets.Length - i));
			}
			if (!allowed[at + offsets[i]])
			{
				return false;
			}
		}
		return true;
	}

	private int[] Components(bool[] open, out int[] area)
	{
		int width = _p.Width;
		int[] component = Enumerable.Repeat(-1, open.Length).ToArray();
		int[] q = new int[open.Length];
		List<int> sizes = new List<int>();
		for (int i = 0; i < open.Length; i++)
		{
			if (!open[i] || component[i] >= 0)
			{
				continue;
			}
			int num = 0;
			int tail = 1;
			q[0] = i;
			component[i] = sizes.Count;
			while (num < tail)
			{
				int num2 = q[num++];
				int num3 = num2 % width;
				if (num3 > 0)
				{
					Push(num2 - 1);
				}
				if (num3 + 1 < width)
				{
					Push(num2 + 1);
				}
				if (num2 >= width)
				{
					Push(num2 - width);
				}
				if (num2 + width < open.Length)
				{
					Push(num2 + width);
				}
			}
			sizes.Add(tail);
			void Push(int k)
			{
				if (open[k] && component[k] < 0)
				{
					component[k] = sizes.Count;
					q[tail++] = k;
				}
			}
		}
		area = sizes.ToArray();
		return component;
	}

	private List<PreparedRow>? PrepareResidual(GraphKey key, BigInteger groups, BigInteger free, BigInteger optional, List<BigInteger> voids, int air)
	{
		if (!_residualFrontiers.TryGetValue(key, out ResidualCursor c))
		{
			Charge(WorkStage.CoverPrep, 3100 + 105L * (long)_p.Width * _height + 110L * (long)_groups.Length);
			bool[] open = Open(free);
			int[] area;
			int[] components = Components(open, out area);
			c = new ResidualCursor(open, components, area, Enumerable.Repeat(-1, _groups.Length).ToArray(), groups);
			if (_residualFifo.Count >= 12)
			{
				Forget(_residualFifo[0]);
			}
			_residualFrontiers.Add(key, c);
			_residualFifo.Add(key);
			_precheckCalls++;
		}
		bool flag = free == _available;
		while (c.BlockIndex < _ordered.Length)
		{
			Block block = _ordered[c.BlockIndex];
			if (c.AnchorIndex == 0)
			{
				Charge(WorkStage.CoverPrep, 80L * (long)_wide);
			}
			if ((block.Groups & groups) != 0L)
			{
				c.BlockIndex++;
				continue;
			}
			BlockDomain blockDomain = Domain(block);
			while (c.AnchorIndex < blockDomain.Anchors.Length)
			{
				Anchor a = blockDomain.Anchors[c.AnchorIndex];
				Charge(WorkStage.CoverPrep, 40 + 5L * (long)Math.Min(32, blockDomain.Offsets.Length));
				if (!flag && !FitsMask(c.Open, a.At, blockDomain.Offsets, 5))
				{
					c.AnchorIndex++;
					continue;
				}
				Charge(WorkStage.CoverPrep, 65 + 10L * (long)blockDomain.Offsets.Length + 25L * (long)blockDomain.Groups.Length);
				c.Rows.Add(new PreparedRow(block, a, blockDomain));
				c.Found = true;
				c.AnchorIndex++;
				int[] offsets = blockDomain.Offsets;
				foreach (int num in offsets)
				{
					c.Covered[a.At + num] = true;
				}
				if (c.Capacity.Length <= 1)
				{
					continue;
				}
				for (int j = 0; j < blockDomain.Groups.Length; j++)
				{
					int num2 = blockDomain.Groups[j];
					int num3 = c.Components[a.At + blockDomain.GroupOffsets[j]];
					if (c.Forced[num2] == -1)
					{
						c.Forced[num2] = num3;
					}
					else if (c.Forced[num2] != num3)
					{
						c.Forced[num2] = -2;
					}
				}
			}
			if (c.Found)
			{
				c.GroupsWithRow |= block.Groups;
			}
			c.BlockIndex++;
			c.AnchorIndex = 0;
			c.Found = false;
		}
		if (!c.Done)
		{
			Charge(WorkStage.CoverPrep, 450 + 60L * (long)c.Open.Length + 80L * (long)_groups.Length);
			if (c.GroupsWithRow != _allGroups)
			{
				_precheckNoGroup++;
				Forget(key);
				return null;
			}
			if (c.Capacity.Length > 1)
			{
				for (int k = 0; k < c.Forced.Length; k++)
				{
					if (c.Forced[k] >= 0 && (c.Capacity[c.Forced[k]] -= _minimumAreas[k]) < 0)
					{
						_precheckComponents++;
						Forget(key);
						return null;
					}
				}
			}
			for (int l = 0; l < c.Open.Length; l++)
			{
				if (c.Open[l] && !c.Covered[l])
				{
					c.MustVoid |= BigInteger.One << l;
				}
			}
			if (Pop(c.MustVoid) > air)
			{
				_precheckUncoverable++;
				Forget(key);
				return null;
			}
			c.MustVoid &= ~optional;
			c.Done = true;
		}
		if (c.MustVoid != 0L)
		{
			voids.RemoveAll((BigInteger v) => (v & c.MustVoid) != c.MustVoid);
		}
		if (air == 0 && voids.Count == 0)
		{
			_precheckUncoverable++;
			Forget(key);
			return null;
		}
		return c.Rows;
	}

	private bool AreaPossibleWords(BigInteger groups, int left)
	{
		if (!_areaWordSubsets.TryGetValue(groups, out ulong[] value))
		{
			Charge(WorkStage.Slab, 250 + 150L * (long)_wide * _groups.Length);
			value = new ulong[(_area >> 6) + 1];
			value[0] = 1uL;
			ulong num = (ulong)groups;
			for (int i = 0; i < _groups.Length; i++)
			{
				if ((num & (ulong)(1L << i)) != 0L)
				{
					continue;
				}
				int num2 = _groupAreas[i];
				int num3 = num2 >> 6;
				int num4 = num2 & 0x3F;
				for (int num5 = value.Length - 1; num5 >= num3; num5--)
				{
					int num6 = num5 - num3;
					ulong num7 = value[num6] << num4;
					if (num4 != 0 && num6 > 0)
					{
						num7 |= value[num6 - 1] >> 64 - num4;
					}
					value[num5] |= num7;
				}
			}
			if (_areaWordSubsets.Count < 200000)
			{
				_areaWordSubsets.Add(groups, value);
			}
		}
		int num8;
		if (left >= 0 && left <= _area)
		{
			num8 = (((value[left >> 6] & (ulong)(1L << left)) != 0) ? 1 : 0);
			if (num8 != 0)
			{
				goto IL_012a;
			}
		}
		else
		{
			num8 = 0;
		}
		_subsetAreaRejects++;
		goto IL_012a;
		IL_012a:
		return (byte)num8 != 0;
	}

	private void SetupSlabBoard()
	{
		if (_miniHeight == _height && _miniVersion == _blocks.Count)
		{
			return;
		}
		Charge(WorkStage.Slab, 900 + 420L * (long)_wide * _p.Width * _height + 230L * (long)_blocks.Count);
		_miniHeight = _height;
		_miniVersion = _blocks.Count;
		ReleaseOptionRows();
		_slabOptions = new SlabOption[_p.Width * _height][];
		_slabOptionCount = _ordered.Length;
		_residualIndices = new int[_slabOptions.Length][];
		_regularIndices = (from i in Enumerable.Range(0, _ordered.Length)
			where _ordered[i].Regular
			select i).ToArray();
		_miniShapes = ((_p.Width * _p.Height <= 512) ? _ordered.Select((Block b) => (new Board(b.Bits), new Board(b.GunBits))).ToArray() : Array.Empty<(Board, Board)>());
		_blockedBoard = new Board(_blocked);
		_bandCache.Clear();
		if (_miniCells.Length < _slabOptions.Length)
		{
			_miniCells = (from i in Enumerable.Range(0, _slabOptions.Length)
				select new Board(BigInteger.One << i)).ToArray();
		}
		_area = _p.Items.Sum((LayoutItem i) => i.Area);
		_regular = _ordered.Where((Block b) => b.Regular).ToArray();
		_byRootHeight = (from b in _regular
			orderby b.Area descending, b.Width descending
			select b).ToArray();
	}

	private void ReleaseOptionRows()
	{
		SlabOption[][] slabOptions = _slabOptions;
		foreach (SlabOption[] array in slabOptions)
		{
			if (array != null)
			{
				ArrayPool<SlabOption>.Shared.Return(array, clearArray: true);
			}
		}
		_slabOptions = Array.Empty<SlabOption[]>();
	}

	public void Dispose()
	{
		ReleaseOptionRows();
	}

	private SlabOption[] OptionsAt(int at, WorkStage stage)
	{
		if (_slabOptions[at] != null)
		{
			return _slabOptions[at];
		}
		Charge(stage, 360 + 230L * (long)_wide * _ordered.Length);
		int num = at % _p.Width;
		int num2 = at / _p.Width;
		SlabOption[] array = ArrayPool<SlabOption>.Shared.Rent(_ordered.Length);
		for (int i = 0; i < _ordered.Length; i++)
		{
			Block block = _ordered[i];
			int num3 = num - block.PivotX;
			SlabOption slabOption = new SlabOption(block, num3, num2, default(Board), default(Board));
			if (_miniShapes.Length == 0)
			{
				slabOption = ((!Place(block, num3, num2, _blocked, out var bits)) ? slabOption with
				{
					X = -1
				} : new SlabOption(block, num3, num2, new Board(bits), new Board(GunBox(block, num3, num2))));
			}
			else
			{
				if (num3 >= 0 && num3 + block.Width <= _p.Width && num2 + block.Height <= _height)
				{
					int shift = num2 * _p.Width + num3;
					Board occupied = _miniShapes[i].Cells.ShiftNarrow(shift);
					if (!occupied.Intersects(in _blockedBoard))
					{
						array[i] = new SlabOption(block, num3, num2, occupied, _miniShapes[i].Gun.ShiftNarrow(shift));
						continue;
					}
				}
				slabOption = slabOption with
				{
					X = -1
				};
			}
			array[i] = slabOption;
		}
		return _slabOptions[at] = array;
	}

	private bool MiniCapture()
	{
		Charge(WorkStage.Witness, 1100 + 230L * (long)_p.Items.Count);
		foreach (SlabOption slabPick in _slabPicks)
		{
			Placement[] slots = slabPick.Block.Slots;
			foreach (Placement placement in slots)
			{
				_placed.Add(placement with
				{
					X = placement.X + slabPick.X,
					Y = placement.Y + slabPick.Y
				});
			}
		}
		try
		{
			return Capture();
		}
		finally
		{
			_placed.Clear();
		}
	}

	private int StartRow(int y, BigInteger used)
	{
		int num = First((_available & ~used) >> y * _p.Width);
		if (num >= 0)
		{
			return y + num / _p.Width;
		}
		return _height;
	}

	private int[] Heights(int y, BigInteger gs)
	{
		Charge(WorkStage.Slab, 450 + 90L * (long)_wide * _byRootHeight.Length);
		return (from b in _byRootHeight
			where (b.Groups & gs) == 0L && b.Height + y <= _height
			select b.Height).Distinct().ToArray();
	}

	private Band? BandAt(int y, int height)
	{
		if (_bandCache.TryGetValue((y, height), out Band value))
		{
			return value;
		}
		Charge(WorkStage.Slab, 310L * (long)_wide * height + 130L * (long)_wide * _p.Width * height);
		BigInteger bigInteger = (BigInteger.One << _p.Width) - 1;
		BigInteger bigInteger2 = (_blocked >> y * _p.Width) & bigInteger;
		for (int i = 1; i < height; i++)
		{
			if (((_blocked >> (y + i) * _p.Width) & bigInteger) != bigInteger2)
			{
				_bandCache[(y, height)] = null;
				return null;
			}
		}
		BigInteger bigInteger3 = ((BigInteger.One << height * _p.Width) - 1 << y * _p.Width) & ~_blocked;
		value = ((bigInteger3 == 0L) ? null : new Band(new Board(bigInteger3), Pop(bigInteger3)));
		_bandCache[(y, height)] = value;
		return value;
	}

	private void MiniSlabs(int start, BigInteger groups, BigInteger used, int area, int depth, int rootHeight = -1)
	{
		if (_hit)
		{
			return;
		}
		Charge(WorkStage.Slab, 580L * (long)_wide);
		if (groups == _allGroups)
		{
			MiniCapture();
			return;
		}
		int y = StartRow(start, used);
		if (y >= _height)
		{
			return;
		}
		Board usedBoard = new Board(used);
		int[] array = Heights(y, groups);
		foreach (int height in array)
		{
			Charge(WorkStage.Slab, 95L);
			if (rootHeight == 0 || (rootHeight > 0 && height != rootHeight))
			{
				continue;
			}
			Band band = BandAt(y, height);
			if (band == null)
			{
				continue;
			}
			if (depth == 0 && _rootHeights.Count < 128)
			{
				_rootHeights.Add(height);
			}
			Board leftBits = band.Target.Minus(in usedBoard);
			if (used != _blocked)
			{
				Charge(WorkStage.Slab, 105L * (long)_wide * band.Cells);
			}
			int areaHere = ((used == _blocked || !band.Target.Intersects(new Board(used & ~_blocked))) ? band.Cells : Pop(leftBits.ToBig()));
			PooledSlabSet<(BigInteger, Board)> failed = new PooledSlabSet<(BigInteger, Board)>();
			try
			{
				Fill(groups, in leftBits, areaHere);
				if (_hit)
				{
					return;
				}
			}
			finally
			{
				if (failed != null)
				{
					((IDisposable)failed).Dispose();
				}
			}
			bool Fill(BigInteger gs, in Board reference, int left)
			{
				if (_hit)
				{
					return false;
				}
				Charge(WorkStage.Slab, 260L * (long)_wide);
				int num7 = reference.First();
				if (num7 < 0)
				{
					_slabBands++;
					MiniSlabs(y + height, gs, usedBoard.Union(band.Target).ToBig(), area + areaHere, depth + 1);
					return true;
				}
				(BigInteger, Board) key = (gs, reference);
				if (failed.Contains(key))
				{
					_bandMemoHits++;
					return false;
				}
				if (!AreaPossible(gs, left))
				{
					return false;
				}
				bool flag = false;
				int num8 = num7 / _p.Width;
				SlabOption[] array2 = OptionsAt(num7, WorkStage.Slab);
				Charge(WorkStage.Slab, 39L * (long)_wide * _regularIndices.Length);
				int[] regularIndices = _regularIndices;
				foreach (int num9 in regularIndices)
				{
					ref SlabOption reference2 = ref array2[num9];
					Block block = reference2.Block;
					if (!((block.Groups & gs) != 0L) && num8 + block.Height <= y + height)
					{
						if (!Spend(band: true))
						{
							return flag;
						}
						Charge(WorkStage.Slab, 75L * (long)_wide);
						if (block.Area <= left)
						{
							SlabOption item = reference2;
							if (block.PivotX != 0)
							{
								int x = num7 % _p.Width;
								if (!Place(block, x, num8, _blocked, out var bits))
								{
									continue;
								}
								item = new SlabOption(block, x, num8, new Board(bits), new Board(GunBox(block, x, num8)));
							}
							if (item.X >= 0 && item.Occupied.SubsetOf(in reference))
							{
								_slabPicks.Add(item);
								flag |= Fill(gs | block.Groups, reference.Minus(item.Occupied), left - block.Area);
								_slabPicks.RemoveAt(_slabPicks.Count - 1);
								if (_hit)
								{
									return flag;
								}
							}
						}
					}
				}
				if (!flag && !_hit && failed.Count < 200000)
				{
					failed.Add(key);
				}
				return flag;
			}
		}
		if (rootHeight > 0)
		{
			return;
		}
		_slabResiduals++;
		Charge(WorkStage.SlabResidual, 600 + 105L * (long)_wide * _p.Width * (_height - y) + 200L * (long)_wide * _slabPicks.Count);
		int num = Pop(_available & ~used) - (_area - area);
		if (num < 0)
		{
			return;
		}
		Board occupied = new Board(used & ~_blocked);
		Board gun = default(Board);
		foreach (SlabOption slabPick in _slabPicks)
		{
			gun = gun.Union(new Board(GunBox(slabPick.Block, slabPick.X, slabPick.Y)));
		}
		Board free = new Board(_available & ~used);
		List<(BigInteger Perimeter, int Width, int Y)> list = new List<(BigInteger Perimeter, int Width, int Y)>();
		if (num == 0)
		{
			list.Add((0, 0, 0));
		}
		else
		{
			for (int j = 1; j <= _p.Width; j++)
			{
				Charge(WorkStage.SlabResidual, 70L);
				int num2 = (num + j - 1) / j;
				if (num2 > _height - y)
				{
					continue;
				}
				for (int k = 0; k < 2; k++)
				{
					Charge(WorkStage.SlabResidual, 130L * (long)_wide * num2);
					BigInteger bigInteger = 0;
					int num3 = num;
					for (int num4 = _height - 1; num4 >= _height - num2; num4--)
					{
						int num5 = Math.Min(num3, j);
						num3 -= num5;
						int num6 = ((k == 0) ? (_p.Width - num5) : 0);
						bigInteger |= (BigInteger.One << num5) - 1 << num4 * _p.Width + num6;
					}
					if ((bigInteger & used) == 0L)
					{
						list.Add((bigInteger, 2 * (j + num2), j));
					}
				}
			}
		}
		foreach (var item2 in from a in list
			orderby a.Perimeter, a.Width
			select a)
		{
			if (_hit)
			{
				break;
			}
			Charge(WorkStage.SlabResidual, 180L * (long)_wide);
			MiniExact(groups, free.Minus(new Board(item2.Item1)), in occupied, in gun, 0);
		}
		if (!_hit)
		{
			MiniExact(groups, in free, in occupied, in gun, num);
		}
	}

	private bool MiniExact(BigInteger groups, in Board free, in Board occupied, in Board gun, int air)
	{
		if (_hit)
		{
			return false;
		}
		_nodes++;
		Charge(WorkStage.SlabResidual, 290L * (long)_wide);
		if (groups == _allGroups)
		{
			return MiniCapture();
		}
		int num = free.First();
		if (num < 0)
		{
			return false;
		}
		SlabDead key = new SlabDead(groups, free, occupied, gun);
		if (_slabDead.Contains(key))
		{
			return false;
		}
		bool flag = false;
		SlabOption[] array = OptionsAt(num, WorkStage.SlabResidual);
		if (_residualIndices[num] == null)
		{
			Charge(WorkStage.SlabResidual, 75 + 20L * (long)_slabOptionCount);
			List<int> list = new List<int>();
			for (int i = 0; i < _slabOptionCount; i++)
			{
				if (array[i].X >= 0)
				{
					list.Add(i);
				}
			}
			_residualIndices[num] = list.ToArray();
		}
		int[] array2 = _residualIndices[num];
		Charge(WorkStage.SlabResidual, 32L * (long)_wide * array2.Length);
		int[] array3 = array2;
		foreach (int num2 in array3)
		{
			ref SlabOption reference = ref array[num2];
			if ((reference.Block.Groups & groups) != 0L)
			{
				continue;
			}
			if (!Spend())
			{
				return flag;
			}
			Charge(WorkStage.SlabResidual, 65L * (long)_wide);
			if (reference.Occupied.SubsetOf(in free))
			{
				_slabPicks.Add(reference);
				flag |= MiniExact(groups | reference.Block.Groups, free.Minus(reference.Occupied), occupied.Union(reference.Occupied), gun.Union(reference.Gun), air);
				_slabPicks.RemoveAt(_slabPicks.Count - 1);
				if (_hit)
				{
					return flag;
				}
			}
		}
		if (air > 0 && Spend())
		{
			flag |= MiniExact(groups, free.Minus(in _miniCells[num]), in occupied, in gun, air - 1);
		}
		if (!flag && !_hit && _slabDead.Count < 200000)
		{
			_slabDead.Add(key);
		}
		return flag;
	}

	private Block[] Sidebars()
	{
		Charge(WorkStage.Slab, 1200 + 320L * (long)_groups.Length + 90L * (long)_blocks.Count);
		int num = (from w in (from g in _groups
				select g[0].Orientations.FirstOrDefault((Orientation o) => o.GameOrientation == 0) into o
				where o != null && o.Mask.Area == o.Mask.Width * o.Mask.Height && o.Mask.Width > 1
				select o.Mask.Width).Distinct()
			orderby _groups.Where((LayoutItem[] g) => g[0].Orientations.Any((Orientation o) => o.GameOrientation == 0 && o.Mask.Width == w)).Sum((LayoutItem[] g) => g.Sum((LayoutItem i) => i.Area)) descending, w descending
			select w).FirstOrDefault();
		if (num == 0 || _p.Width % num == 0)
		{
			return Array.Empty<Block>();
		}
		int strip = _p.Width % num;
		return (from b in _ordered
			where b.Regular && b.Width == strip
			orderby b.Height descending, b.Area descending, b.Id
			select b).ToArray();
	}

	private void Sidebar(Block b, int rootHeight)
	{
		if (Spend(band: true))
		{
			Charge(WorkStage.Slab, 550L * (long)_wide);
			int x = _p.Width - b.Width;
			_sidebarPlans++;
			if (Place(b, x, 0, _blocked, out var bits))
			{
				_slabPicks.Add(new SlabOption(b, x, 0, default(Board), default(Board)));
				MiniSlabs(0, b.Groups, _blocked | bits, b.Area, 0, rootHeight);
				_slabPicks.Clear();
			}
		}
	}

	private void SearchMini(long end, Func<Candidate, bool> alreadyGood)
	{
		SetupSlabBoard();
		using PooledSlabSet<SlabDead> slabDead = new PooledSlabSet<SlabDead>();
		_slabDead = slabDead;
		_slabPicks.Clear();
		Block[] second = Sidebars();
		List<RootStart> list = new List<RootStart>();
		foreach (Block side in new Block[1].Concat(second))
		{
			Charge(WorkStage.Slab, 360L * (long)_wide);
			BigInteger bigInteger = 0;
			BigInteger blocked = _blocked;
			if (side != null)
			{
				if (!Place(side, _p.Width - side.Width, 0, _blocked, out var bits))
				{
					continue;
				}
				bigInteger = side.Groups;
				blocked |= bits;
			}
			int num = StartRow(0, blocked);
			if (num < _height || !(bigInteger != _allGroups))
			{
				list.Add(new RootStart(side, 0));
				list.AddRange(from h in Heights(num, bigInteger)
					select new RootStart(side, h));
			}
		}
		Fair(list, end, WorkStage.Slab, alreadyGood, delegate(RootStart root)
		{
			Block sidebar = root.Sidebar;
			if ((object)sidebar != null)
			{
				Sidebar(sidebar, root.Height);
			}
			else
			{
				MiniSlabs(0, 0, _blocked, 0, 0, root.Height);
			}
		}, delegate
		{
			_slabPicks.Clear();
			_placed.Clear();
		});
	}
}
