using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartInventoryArrange.Core;

public static class TemperatureDriftGuard
{
	public const string TemperatureTag = "CONTAINER_TEMP_TAG";

	public static bool Thermal(StateTag t)
	{
		if (t.Key == "CONTAINER_TEMP_TAG" && !t.Missing && t.Identifier == "CONTAINER_TEMP_TAG")
		{
			return double.IsFinite(BitConverter.Int64BitsToDouble(t.DoubleBits));
		}
		return false;
	}

	public static IReadOnlyList<string> Differences(ItemStateSnapshot before, ItemStateSnapshot after)
	{
		List<string> output = new List<string>();
		D("<item>", "identity/stack/state-string", before.Prefix, after.Prefix);
		D("<item>", "ordering/feature-integrity", before.OrderJson, after.OrderJson);
		Dictionary<string, StateTag> dictionary = before.Tags.ToDictionary<StateTag, string>((StateTag t) => t.Key, StringComparer.Ordinal);
		Dictionary<string, StateTag> dictionary2 = after.Tags.ToDictionary<StateTag, string>((StateTag t) => t.Key, StringComparer.Ordinal);
		foreach (string item in dictionary.Keys.Union<string>(dictionary2.Keys, StringComparer.Ordinal).OrderBy<string, string>((string x) => x, StringComparer.Ordinal))
		{
			if (!dictionary.TryGetValue(item, out var value) || !dictionary2.TryGetValue(item, out var value2))
			{
				output.Add($"tag={item} field=membership old={dictionary.ContainsKey(item)} new={dictionary2.ContainsKey(item)}");
				continue;
			}
			D(item, "missing", value.Missing, value2.Missing);
			D(item, "identifier", value.Identifier, value2.Identifier);
			D(item, "valueEnabled", value.Enabled, value2.Enabled);
			D(item, "valueInt", value.Int, value2.Int);
			D(item, "valueLong", value.Long, value2.Long);
			D(item, "valueFloatBits", value.FloatBits, value2.FloatBits);
			D(item, "valueDoubleBits", value.DoubleBits, value2.DoubleBits);
			D(item, "valueBool", value.Bool, value2.Bool);
			D(item, "internalValueString", value.Text, value2.Text);
		}
		return output.AsReadOnly();
		void D(string key, string field, object? a, object? b)
		{
			if (!object.Equals(a, b))
			{
				output.Add(string.Format("tag={0} field={1} old={2} new={3}", key, field, a ?? "null", b ?? "null"));
			}
		}
	}

	public static bool IsTemperatureOnly(ItemStateSnapshot before, ItemStateSnapshot after)
	{
		if (before.Prefix != after.Prefix || before.OrderJson != after.OrderJson || before.Tags.Count != after.Tags.Count)
		{
			return false;
		}
		Dictionary<string, StateTag> dictionary = after.Tags.ToDictionary<StateTag, string>((StateTag t) => t.Key, StringComparer.Ordinal);
		bool result = false;
		foreach (StateTag tag in before.Tags)
		{
			if (!dictionary.TryGetValue(tag.Key, out var value))
			{
				return false;
			}
			if (!(tag == value))
			{
				if (!Thermal(tag) || !Thermal(value) || tag with
				{
					DoubleBits = value.DoubleBits
				} != value)
				{
					return false;
				}
				result = true;
			}
		}
		return result;
	}
}
