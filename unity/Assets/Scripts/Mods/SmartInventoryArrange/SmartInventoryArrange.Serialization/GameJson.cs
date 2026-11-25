using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange.Serialization;

public static class GameJson
{
	private sealed class ReadablePropertiesOnly : DefaultContractResolver
	{
		protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
		{
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			JsonProperty val = base.CreateProperty(member, memberSerialization);
			PropertyInfo propertyInfo = member as PropertyInfo;
			MethodInfo methodInfo = propertyInfo?.GetGetMethod(nonPublic: false);
			if (propertyInfo == null || propertyInfo.GetIndexParameters().Length != 0 || methodInfo == null || methodInfo.IsStatic)
			{
				val.Ignored = true;
			}
			return val;
		}
	}

	private sealed class FingerprintWriter : JsonTextWriter
	{
		internal FingerprintWriter(TextWriter output)
			: base(output)
		{
			((JsonWriter)this).CloseOutput = false;
		}

		public override void WriteValue(string? value)
		{
			if (value == null)
			{
				((JsonWriter)this).WriteNull();
			}
			else
			{
				((JsonWriter)this).WriteRawValue(Quote(value));
			}
		}

		public override void WriteValue(char value)
		{
			((JsonWriter)this).WriteValue(value.ToString());
		}

		public override void WritePropertyName(string name)
		{
			((JsonTextWriter)this).WritePropertyName(Escape(name), false);
		}

		public override void WritePropertyName(string name, bool escape)
		{
			((JsonTextWriter)this).WritePropertyName(Escape(name), false);
		}

		public override void WriteValue(double value)
		{
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			if (!double.IsFinite(value))
			{
				throw new JsonSerializationException("Non-finite DTO number.");
			}
			((JsonWriter)this).WriteRawValue(value.ToString("G17", CultureInfo.InvariantCulture));
		}

		public override void WriteValue(float value)
		{
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			if (!float.IsFinite(value))
			{
				throw new JsonSerializationException("Non-finite DTO number.");
			}
			((JsonWriter)this).WriteRawValue(value.ToString("G9", CultureInfo.InvariantCulture));
		}

		public override void WriteValue(double? value)
		{
			if (value.HasValue)
			{
				((JsonWriter)this).WriteValue(value.Value);
			}
			else
			{
				((JsonWriter)this).WriteNull();
			}
		}

		public override void WriteValue(float? value)
		{
			if (value.HasValue)
			{
				((JsonWriter)this).WriteValue(value.Value);
			}
			else
			{
				((JsonWriter)this).WriteNull();
			}
		}
	}

	private static readonly DefaultContractResolver Contracts = (DefaultContractResolver)(object)new ReadablePropertiesOnly();

	private const int StateTagBufferLimit = 16384;

	[ThreadStatic]
	private static StringBuilder? _stateTagBuffer;

	internal static string StateTagRow(StateTag tag)
	{
		StringBuilder stringBuilder = _stateTagBuffer ?? new StringBuilder(256);
		_stateTagBuffer = null;
		try
		{
			stringBuilder.Append("{\"key\":");
			AppendJsonString(stringBuilder, tag.Key);
			if (tag.Missing)
			{
				stringBuilder.Append(",\"missing\":true}");
			}
			else
			{
				stringBuilder.Append(",\"identifier\":");
				AppendJsonString(stringBuilder, tag.Identifier);
				stringBuilder.Append(",\"valueEnabled\":").Append(tag.Enabled ? "true" : "false");
				stringBuilder.Append(",\"valueInt\":").Append(tag.Int.ToString(CultureInfo.InvariantCulture));
				stringBuilder.Append(",\"valueLong\":").Append(tag.Long.ToString(CultureInfo.InvariantCulture));
				stringBuilder.Append(",\"floatBits\":").Append(tag.FloatBits.ToString(CultureInfo.InvariantCulture));
				stringBuilder.Append(",\"doubleBits\":").Append(tag.DoubleBits.ToString(CultureInfo.InvariantCulture));
				stringBuilder.Append(",\"valueBool\":").Append(tag.Bool ? "true" : "false");
				stringBuilder.Append(",\"internalValueString\":");
				AppendJsonString(stringBuilder, tag.Text);
				stringBuilder.Append('}');
			}
			return stringBuilder.ToString();
		}
		finally
		{
			if (stringBuilder.Capacity <= 16384 && _stateTagBuffer == null)
			{
				stringBuilder.Clear();
				_stateTagBuffer = stringBuilder;
			}
		}
	}

	private static void AppendJsonString(StringBuilder output, string? value)
	{
		if (value == null)
		{
			output.Append("null");
			return;
		}
		output.Append('"');
		AppendEscaped(output, value);
		output.Append('"');
	}

	public static string Serialize<T>(T value)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Expected O, but got Unknown
		JsonSerializer val = JsonSerializer.Create(new JsonSerializerSettings
		{
			ContractResolver = (IContractResolver)(object)Contracts,
			Culture = CultureInfo.InvariantCulture,
			NullValueHandling = (NullValueHandling)0,
			DefaultValueHandling = (DefaultValueHandling)0,
			TypeNameHandling = (TypeNameHandling)0,
			ReferenceLoopHandling = (ReferenceLoopHandling)0,
			DateParseHandling = (DateParseHandling)0,
			DateTimeZoneHandling = (DateTimeZoneHandling)3,
			MaxDepth = 64
		});
		using StringWriter stringWriter = new StringWriter(CultureInfo.InvariantCulture);
		FingerprintWriter fingerprintWriter = new FingerprintWriter(stringWriter);
		((JsonWriter)fingerprintWriter).Formatting = (Formatting)0;
		((JsonWriter)fingerprintWriter).Culture = CultureInfo.InvariantCulture;
		FingerprintWriter fingerprintWriter2 = fingerprintWriter;
		try
		{
			val.Serialize((JsonWriter)(object)fingerprintWriter2, (object)value, typeof(T));
			((JsonWriter)fingerprintWriter2).Flush();
			return stringWriter.ToString();
		}
		finally
		{
			((IDisposable)(object)fingerprintWriter2)?.Dispose();
		}
	}

	public static byte[] SerializeToUtf8Bytes<T>(T value)
	{
		return Encoding.UTF8.GetBytes(Serialize(value));
	}

	private static string Quote(string value)
	{
		return "\"" + Escape(value) + "\"";
	}

	private static string Escape(string value)
	{
		StringBuilder stringBuilder = new StringBuilder(value.Length);
		AppendEscaped(stringBuilder, value);
		return stringBuilder.ToString();
	}

	private static void AppendEscaped(StringBuilder result, string value)
	{
		for (int i = 0; i < value.Length; i++)
		{
			char c = value[i];
			switch (c)
			{
			case '\\':
				result.Append("\\\\");
				continue;
			case '\b':
				result.Append("\\b");
				continue;
			case '\t':
				result.Append("\\t");
				continue;
			case '\n':
				result.Append("\\n");
				continue;
			case '\f':
				result.Append("\\f");
				continue;
			case '\r':
				result.Append("\\r");
				continue;
			}
			if (c >= ' ' && c < '\u007f' && c != '"' && c != '&' && c != '\'' && c != '+' && c != '<' && c != '>' && c != '`')
			{
				result.Append(c);
				continue;
			}
			if (char.IsHighSurrogate(c))
			{
				if (i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
				{
					Hex(result, c);
					Hex(result, value[++i]);
					continue;
				}
				c = '\ufffd';
			}
			else if (char.IsLowSurrogate(c))
			{
				c = '\ufffd';
			}
			Hex(result, c);
		}
	}

	private static void Hex(StringBuilder output, char c)
	{
		StringBuilder stringBuilder = output.Append("\\u");
		int num = c;
		stringBuilder.Append(num.ToString("X4", CultureInfo.InvariantCulture));
	}
}
