using System;
using System.Collections.Generic;
using System.Linq;
using SmartInventoryArrange.Core;
using SmartInventoryArrange.Serialization;

namespace SmartInventoryArrange;

internal sealed class CapturedInputContext
{
	private readonly string[] _categories;

	private readonly bool _mayRemove;

	private readonly (int Orientation, string Mask)[]? _orientations;

	private readonly IReadOnlyList<Orientation>? _scanned;

	private int PoseCount
	{
		get
		{
			(int Orientation, string Mask)[]? orientations = _orientations;
			if (orientations == null)
			{
				return _scanned.Count;
			}
			return orientations.Length;
		}
	}

	internal CapturedInputContext(IEnumerable<string> categories, bool mayRemove, IEnumerable<(int, string)> orientations)
	{
		_categories = categories.ToArray();
		_mayRemove = mayRemove;
		_orientations = orientations.ToArray();
	}

	private CapturedInputContext(string[] categories, bool mayRemove, IReadOnlyList<Orientation> scanned)
	{
		_categories = categories;
		_mayRemove = mayRemove;
		_scanned = scanned;
	}

	internal static CapturedInputContext FromOwned(string[] categories, bool mayRemove, IReadOnlyList<Orientation> scanned)
	{
		return new CapturedInputContext(categories, mayRemove, scanned);
	}

	private (int Orientation, string Mask) Pose(int index)
	{
		if (_orientations != null)
		{
			return _orientations[index];
		}
		Orientation orientation = _scanned[index];
		return (Orientation: orientation.GameOrientation, Mask: orientation.Mask.Signature);
	}

	internal bool SameValues(CapturedInputContext other)
	{
		if (_mayRemove != other._mayRemove || !Enumerable.SequenceEqual<string>(_categories, other._categories, StringComparer.Ordinal) || PoseCount != other.PoseCount)
		{
			return false;
		}
		if (_scanned != null && _scanned == other._scanned)
		{
			return true;
		}
		for (int i = 0; i < PoseCount; i++)
		{
			(int, string) tuple = Pose(i);
			(int, string) tuple2 = other.Pose(i);
			if (tuple.Item1 != tuple2.Item1 || tuple.Item2 != tuple2.Item2)
			{
				return false;
			}
		}
		return true;
	}

	internal string LegacyJson()
	{
		return GameJson.Serialize(new
		{
			categories = _categories,
			mayRemove = _mayRemove,
			orientations = Enumerable.Select(from i in Enumerable.Range(0, PoseCount)
				select Pose(i), ((int Orientation, string Mask) x) => new
			{
				GameOrientation = x.Orientation,
				mask = x.Mask
			})
		});
	}
}
