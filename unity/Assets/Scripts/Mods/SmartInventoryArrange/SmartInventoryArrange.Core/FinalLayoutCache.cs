using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;

namespace SmartInventoryArrange.Core;

public sealed class FinalLayoutCache
{
	internal sealed record Entry(Placement[] Placements, BlockSegmentChecks.Counts Counts, string Path, string Reason, bool Accepted, int Layer, int Candidates, GunUnlockBound.Proof GunBound, string SafetyNetVisualIssue, string RankOnlyKey, string? SeedKind, int AttemptedLayer);

	public const int Capacity = 32;

	public const string AlgorithmVersion = "block-segment-rc/59fa9a0/fifo32-v1";

	private readonly object _gate = new object();

	private readonly Dictionary<string, Entry> _values = new Dictionary<string, Entry>(StringComparer.Ordinal);

	private readonly Queue<string> _insertionOrder = new Queue<string>();

	private long _epoch;

	public void Clear()
	{
		lock (_gate)
		{
			_values.Clear();
			_insertionOrder.Clear();
			_epoch++;
		}
	}

	internal bool TryGet(string key, out long epoch, out Entry value)
	{
		lock (_gate)
		{
			epoch = _epoch;
			return _values.TryGetValue(key, out value);
		}
	}

	internal static Placement[] Detach(IReadOnlyList<Placement> placements)
	{
		Dictionary<ShapeMask, ShapeMask> dictionary = new Dictionary<ShapeMask, ShapeMask>();
		Placement[] array = new Placement[placements.Count];
		for (int i = 0; i < array.Length; i++)
		{
			Placement placement = placements[i];
			if (!dictionary.TryGetValue(placement.Mask, out var value))
			{
				dictionary.Add(placement.Mask, value = new ShapeMask(placement.Mask.Cells));
			}
			array[i] = placement with
			{
				Mask = value
			};
		}
		return array;
	}

	internal void Publish(string key, long epoch, BlockSegmentArrangeController.Outcome value)
	{
		if (!value.Applicable)
		{
			return;
		}
		BlockSegmentChecks.Counts counts = value.Counts with
		{
			GroupFill = new ReadOnlyDictionary<string, double>(value.Counts.GroupFill.ToDictionary<KeyValuePair<string, double>, string, double>((KeyValuePair<string, double> pair) => pair.Key, (KeyValuePair<string, double> pair) => pair.Value, StringComparer.Ordinal))
		};
		Entry value2 = new Entry(Detach(value.Placements), counts, value.Path, value.Reason, value.Accepted, value.Layer, value.CandidateCount, value.GunBound, value.SafetyNetVisualIssue, value.RankOnlyKey, value.Legacy63SeedKind, value.AttemptedLayer);
		lock (_gate)
		{
			if (_epoch == epoch && !_values.ContainsKey(key))
			{
				if (_values.Count == 32)
				{
					_values.Remove(_insertionOrder.Dequeue());
				}
				_values.Add(key, value2);
				_insertionOrder.Enqueue(key);
			}
		}
	}

	internal static string Key(LayoutProblem p, bool defaultOrientation, string version = "block-segment-rc/59fa9a0/fifo32-v1")
	{
		StringBuilder b = new StringBuilder(256 + p.Items.Count * 112 + p.Usable.Length);
		S(version);
		N(defaultOrientation ? 1 : 0);
		N(p.Width);
		N(p.Height);
		for (int i = 0; i < p.Height; i++)
		{
			for (int j = 0; j < p.Width; j++)
			{
				b.Append(p.Usable[j, i] ? '1' : '0');
			}
		}
		N(p.Fixed.Count);
		foreach (Placement item in p.Fixed.OrderBy<Placement, string>((Placement z) => z.StableId, StringComparer.Ordinal))
		{
			S(item.StableId);
			N(item.X);
			N(item.Y);
			N(item.GameOrientation);
			S(item.Mask.Signature);
			S(item.Category);
			N(item.Rotated ? 1 : 0);
		}
		N(p.Items.Count);
		foreach (LayoutItem item2 in p.Items.OrderBy<LayoutItem, string>((LayoutItem z) => z.ItemId, StringComparer.Ordinal).ThenBy<LayoutItem, string>((LayoutItem z) => z.StableId, StringComparer.Ordinal))
		{
			S(item2.ItemId);
			S(item2.StableId);
			S(item2.PrimaryCategory);
			N(item2.VisualPriority);
			N(item2.Categories.Count);
			foreach (string item3 in item2.Categories.OrderBy<string, string>((string c) => c, StringComparer.Ordinal))
			{
				S(item3);
			}
			N(item2.Orientations.Count);
			foreach (Orientation item4 in item2.Orientations.OrderBy((Orientation o) => o.GameOrientation).ThenBy<Orientation, string>((Orientation o) => o.Mask.Signature, StringComparer.Ordinal))
			{
				N(item4.GameOrientation);
				S(item4.Mask.Signature);
				N(item4.Rotated ? 1 : 0);
			}
		}
		N(p.CategoryOrder.Count);
		foreach (KeyValuePair<string, int> item5 in p.CategoryOrder.OrderBy<KeyValuePair<string, int>, string>((KeyValuePair<string, int> z) => z.Key, StringComparer.Ordinal))
		{
			S(item5.Key);
			N(item5.Value);
		}
		return b.ToString();
		void N(int n)
		{
			b.Append(n.ToString(CultureInfo.InvariantCulture)).Append(';');
		}
		void S(string s)
		{
			N(s.Length);
			b.Append(s);
		}
	}
}
