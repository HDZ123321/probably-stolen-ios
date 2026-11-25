using System;
using System.Globalization;
using System.Text;

namespace SmartInventoryArrange;

internal sealed class DetailedExport
{
	internal const int SlotCount = 8;

	internal const int MaxLogChars = 65536;

	internal const int MaxInputBytes = 1048576;

	private readonly string _stem;

	private readonly string _id = Guid.NewGuid().ToString("N");

	private string _text = "";

	internal string SessionId => _id;

	internal string InputPath => _stem + ".json";

	internal string LogPath => _stem + ".log";

	internal DetailedExport(int slot)
	{
		_stem = "Diagnostics/session-" + slot.ToString("D2", CultureInfo.InvariantCulture);
	}

	internal string WriteInput(string json)
	{
		if (Encoding.UTF8.GetByteCount(json) > 1048576)
		{
			MonoDiagnostics.Write(InputPath, "{\"diagnosticInputOmitted\":true,\"reason\":\"input-over-1MiB\",\"sessionId\":\"" + _id + "\"}");
			MonoDiagnostics.Warn("Detailed input exceeds 1 MiB; this slot contains an omission marker.");
			return InputPath;
		}
		MonoDiagnostics.Write(InputPath, json);
		return InputPath;
	}

	internal string WriteSnapshot(string text)
	{
		_text = Bound("DiagnosticSession: " + _id + "\n" + text);
		MonoDiagnostics.Write(LogPath, _text);
		return LogPath;
	}

	internal void WriteResult(string text)
	{
		_text = Bound(_text + text);
		MonoDiagnostics.Write(LogPath, _text);
	}

	internal static string Bound(string text)
	{
		if (text.Length <= 65536)
		{
			return text;
		}
		int num = (65536 - "\n[diagnostic text truncated; head and final result retained]\n".Length) / 3;
		int num2 = text.Length - (65536 - "\n[diagnostic text truncated; head and final result retained]\n".Length - num);
		if (num > 0 && char.IsHighSurrogate(text[num - 1]))
		{
			num--;
		}
		if (num2 < text.Length && char.IsLowSurrogate(text[num2]))
		{
			num2++;
		}
		return text.Substring(0, num) + "\n[diagnostic text truncated; head and final result retained]\n" + text.Substring(num2);
	}
}
