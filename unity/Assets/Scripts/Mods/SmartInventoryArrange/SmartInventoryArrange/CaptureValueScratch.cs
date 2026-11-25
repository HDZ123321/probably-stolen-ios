using System;
using System.Collections.Generic;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

internal sealed class CaptureValueScratch
{
	internal readonly struct Lifetime : IDisposable
	{
		internal readonly CaptureValueScratch Values = _idle ?? new CaptureValueScratch();

		internal Lifetime(int itemCount)
		{
			if (itemCount >= 100)
			{
				Values._tags.EnsureCapacity(383);
			}
		}

		public void Dispose()
		{
			CaptureValueScratch values = Values;
			values._masks.Clear();
			values._orientations.Clear();
			values._conditions.Clear();
			values._features.Clear();
			values._tags.Clear();
			values._featureRows.Clear();
			values._tagRows.Clear();
			values._shapeRows.Clear();
			if (_idle == null)
			{
				_idle = values;
			}
		}
	}

	internal readonly struct Activation : IDisposable
	{
		private readonly CaptureValueScratch? _previous;

		internal Activation(CaptureValueScratch next)
		{
			_previous = _active;
			_active = next;
		}

		public void Dispose()
		{
			_active = _previous;
		}
	}

	internal readonly record struct FeatureFields(string Category, string? Id, bool Disabled, int Kind, bool UseCondition, bool IsExposable, bool Discovered, bool Exposed, CapturedCondition? Real, CapturedCondition? Fake)
	{
		internal bool Same(CapturedFeature x)
		{
			if (x.Category == Category && x.Id == Id && x.Disabled == Disabled && x.Kind == Kind && x.UseCondition == UseCondition && x.IsExposable == IsExposable && x.Discovered == Discovered && x.Exposed == Exposed && x.Real == Real)
			{
				return x.Fake == Fake;
			}
			return false;
		}

		internal CapturedFeature Freeze()
		{
			return new CapturedFeature(Category, Id, Disabled, Kind, UseCondition, IsExposable, Discovered, Exposed, Real, Fake);
		}
	}

	internal readonly record struct TagFields(string Key, bool Missing, string? Identifier, bool Enabled, int Int, long Long, int FloatBits, long DoubleBits, bool Bool, string? Text)
	{
		internal bool Same(StateTag x)
		{
			if (x.Key == Key && x.Missing == Missing && x.Identifier == Identifier && x.Enabled == Enabled && x.Int == Int && x.Long == Long && x.FloatBits == FloatBits && x.DoubleBits == DoubleBits && x.Bool == Bool)
			{
				return x.Text == Text;
			}
			return false;
		}

		internal StateTag Freeze()
		{
			return new StateTag(Key, Missing, Identifier, Enabled, Int, Long, FloatBits, DoubleBits, Bool, Text);
		}
	}

	private sealed class SequenceIntern<T> where T : class
	{
		private readonly Dictionary<int, T[]> _rows = new Dictionary<int, T[]>();

		private static readonly EqualityComparer<T> Equality = EqualityComparer<T>.Default;

		internal void Clear()
		{
			_rows.Clear();
		}

		internal T[] Freeze(List<T> values)
		{
			if (values.Count == 0)
			{
				return Array.Empty<T>();
			}
			int num = values.Count;
			for (int i = 0; i < values.Count; i++)
			{
				num = num * 31 + Equality.GetHashCode(values[i]);
			}
			if (_rows.TryGetValue(num, out T[] value))
			{
				if (value.Length == values.Count)
				{
					int j;
					for (j = 0; j < value.Length && (value[j] == values[j] || Equality.Equals(value[j], values[j])); j++)
					{
					}
					if (j == value.Length)
					{
						return value;
					}
				}
				return values.ToArray();
			}
			T[] array = values.ToArray();
			if (_rows.Count < 512)
			{
				_rows.Add(num, array);
			}
			return array;
		}
	}

	[ThreadStatic]
	private static CaptureValueScratch? _active;

	[ThreadStatic]
	private static CaptureValueScratch? _idle;

	private const int MaxEntries = 512;

	private readonly Dictionary<ulong, ShapeMask> _masks = new Dictionary<ulong, ShapeMask>();

	private readonly Dictionary<(int, ShapeMask), Orientation> _orientations = new Dictionary<(int, ShapeMask), Orientation>();

	private readonly Dictionary<int, CapturedCondition> _conditions = new Dictionary<int, CapturedCondition>();

	private readonly Dictionary<int, CapturedFeature> _features = new Dictionary<int, CapturedFeature>();

	private readonly Dictionary<int, StateTag> _tags = new Dictionary<int, StateTag>();

	private readonly SequenceIntern<CapturedFeature> _featureRows = new SequenceIntern<CapturedFeature>();

	private readonly SequenceIntern<StateTag> _tagRows = new SequenceIntern<StateTag>();

	private readonly SequenceIntern<Orientation> _shapeRows = new SequenceIntern<Orientation>();

	internal static CaptureValueScratch? Active => _active;

	internal static Lifetime Take(int itemCount)
	{
		return new Lifetime(itemCount);
	}

	internal Activation Enter()
	{
		return new Activation(this);
	}

	internal ShapeMask Mask(List<Cell> rows, int ox, int oy)
	{
		ulong num = 14695981039346656037uL;
		for (int i = 0; i < rows.Count; i++)
		{
			Cell cell = rows[i];
			num = (num ^ (uint)(cell.X - ox)) * 1099511628211L;
			num = (num ^ (uint)(cell.Y - oy)) * 1099511628211L;
		}
		if (_masks.TryGetValue(num, out ShapeMask value))
		{
			Cell[] rawCells = value.RawCells;
			if (rawCells.Length == rows.Count)
			{
				int j;
				for (j = 0; j < rawCells.Length; j++)
				{
					Cell cell2 = rows[j];
					if (rawCells[j].X != cell2.X - ox || rawCells[j].Y != cell2.Y - oy)
					{
						break;
					}
				}
				if (j == rawCells.Length)
				{
					return value;
				}
			}
			return ShapeMask.FromScannedRows(rows, ox, oy);
		}
		ShapeMask shapeMask = ShapeMask.FromScannedRows(rows, ox, oy);
		if (_masks.Count < 512)
		{
			_masks.Add(num, shapeMask);
		}
		return shapeMask;
	}

	internal Orientation Orientation(int number, ShapeMask shape)
	{
		(int, ShapeMask) key = (number, shape);
		if (_orientations.TryGetValue(key, out Orientation value))
		{
			return value;
		}
		value = new Orientation(number, shape, shape.Width > shape.Height);
		if (_orientations.Count < 512)
		{
			_orientations.Add(key, value);
		}
		return value;
	}

	internal CapturedCondition Condition(string? id, string? category, int custom, int compare, string? display)
	{
		int key = HashCode.Combine(id, category, custom, compare, display);
		CapturedCondition value;
		bool flag = _conditions.TryGetValue(key, out value);
		if (flag && value.Identifier == id && value.Category == category && value.CustomValue == custom && value.CompareValue == compare && value.Display == display)
		{
			return value;
		}
		value = new CapturedCondition(id, category, custom, compare, display);
		if (!flag && _conditions.Count < 512)
		{
			_conditions.Add(key, value);
		}
		return value;
	}

	internal CapturedFeature Feature(FeatureFields key)
	{
		int hashCode = key.GetHashCode();
		CapturedFeature value;
		bool flag = _features.TryGetValue(hashCode, out value);
		if (flag && key.Same(value))
		{
			return value;
		}
		value = key.Freeze();
		if (!flag && _features.Count < 512)
		{
			_features.Add(hashCode, value);
		}
		return value;
	}

	internal StateTag Tag(TagFields key)
	{
		int hashCode = key.GetHashCode();
		StateTag value;
		bool flag = _tags.TryGetValue(hashCode, out value);
		if (flag && key.Same(value))
		{
			return value;
		}
		value = key.Freeze();
		if (!flag && _tags.Count < 512)
		{
			_tags.Add(hashCode, value);
		}
		return value;
	}

	internal CapturedFeature[] Features(List<CapturedFeature> values)
	{
		return _featureRows.Freeze(values);
	}

	internal StateTag[] Tags(List<StateTag> values)
	{
		return _tagRows.Freeze(values);
	}

	internal Orientation[] Orientations(List<Orientation> values)
	{
		return _shapeRows.Freeze(values);
	}
}
