using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SmartInventoryArrange.Serialization;

internal readonly struct ModelJsonElement
{
	private readonly JToken _value;

	internal ModelJsonElement(JToken value)
	{
		_value = value;
	}

	internal ModelJsonElement GetProperty(string name)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		JToken value = _value;
		JObject val = (JObject)(object)((value is JObject) ? value : null);
		JToken value2 = default(JToken);
		if (val == null || !val.TryGetValue(name, StringComparison.Ordinal, out value2))
		{
			throw new JsonReaderException("Missing model property: " + name);
		}
		return new ModelJsonElement(value2);
	}

	internal IEnumerable<ModelJsonElement> EnumerateArray()
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		JToken value = _value;
		return ((IEnumerable<JToken>)(((value is JArray) ? value : null) ?? throw new JsonReaderException("Model array expected."))).Select((JToken value2) => new ModelJsonElement(value2));
	}

	internal string? GetString()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Invalid comparison between Unknown and I4
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Invalid comparison between Unknown and I4
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		if ((int)_value.Type == 10)
		{
			return null;
		}
		if ((int)_value.Type != 8)
		{
			throw new JsonReaderException("Model string expected.");
		}
		return Extensions.Value<string>((IEnumerable<JToken>)_value);
	}

	internal double GetDouble()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Invalid comparison between Unknown and I4
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Invalid comparison between Unknown and I4
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		if ((int)_value.Type != 7 && (int)_value.Type != 6)
		{
			throw new JsonReaderException("Model number expected.");
		}
		return Extensions.Value<double>((IEnumerable<JToken>)_value);
	}
}
