using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SmartInventoryArrange.Serialization;

internal sealed class ModelJsonDocument : IDisposable
{
	internal ModelJsonElement RootElement { get; }

	private ModelJsonDocument(JToken root)
	{
		RootElement = new ModelJsonElement(root);
	}

	internal static ModelJsonDocument Parse(Stream stream)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Expected O, but got Unknown
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Expected O, but got Unknown
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		using StreamReader streamReader = new StreamReader(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true), detectEncodingFromByteOrderMarks: true, 1024, leaveOpen: true);
		JsonTextReader val = new JsonTextReader((TextReader)streamReader)
		{
			DateParseHandling = (DateParseHandling)0,
			FloatParseHandling = (FloatParseHandling)0,
			MaxDepth = 64,
			CloseInput = false
		};
		try
		{
			JToken root = JToken.Load((JsonReader)(object)val, new JsonLoadSettings
			{
				DuplicatePropertyNameHandling = (DuplicatePropertyNameHandling)2,
				CommentHandling = (CommentHandling)0
			});
			if (((JsonReader)val).Read())
			{
				throw new JsonReaderException("Trailing model data.");
			}
			return new ModelJsonDocument(root);
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	public void Dispose()
	{
	}
}
