using System;
using System.Linq;
using SmartInventoryArrange.Migration.Compatibility;
using SmartInventoryArrange.Serialization;

namespace SmartInventoryArrange;

internal sealed class CapturedOrder
{
	private readonly InstanceOrderInfo _value;

	private readonly CapturedFeature[] _features;

	private DetachedOnce<InstanceOrderInfo> _materialized;

	internal bool IsMaterialized => _materialized.IsValueCreated;

	internal CapturedOrder(InstanceOrderInfo value, CapturedFeature[] features)
	{
		_value = value;
		_features = features;
	}

	internal InstanceOrderInfo Materialize()
	{
		return _materialized.Get(this, (CapturedOrder self) => self.Build());
	}

	private InstanceOrderInfo Build()
	{
		return _value with
		{
			FeatureIntegrity = FingerprintHashCompat.UpperHex(FingerprintHashCompat.Sha256(GameJson.SerializeToUtf8Bytes(_features.Select((CapturedFeature f) => f.Row()).OrderBy<string, string>((string x) => x, StringComparer.Ordinal))))
		};
	}

	private static long? Bits(double? value)
	{
		if (!value.HasValue)
		{
			return null;
		}
		return BitConverter.DoubleToInt64Bits(value.Value);
	}

	internal bool SameValues(CapturedOrder other)
	{
		if (_value == other._value && Bits(_value.Purity) == Bits(other._value.Purity) && Bits(_value.ChemicalContamination) == Bits(other._value.ChemicalContamination) && Bits(_value.PhysicalContamination) == Bits(other._value.PhysicalContamination))
		{
			return Enumerable.SequenceEqual(_features, other._features);
		}
		return false;
	}
}
