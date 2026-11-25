using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using SmartInventoryArrange.Migration.Compatibility;

namespace SmartInventoryArrange.Core;

internal sealed class InsertFailureFingerprint
{
	internal const string AlgorithmVersion = "3.17.67/make-room-1";

	private readonly StringBuilder _s = new StringBuilder();

	internal void Add(string text)
	{
		Add(text.Length);
		_s.Append(text);
	}

	internal void Add(long value)
	{
		_s.Append(value.ToString(CultureInfo.InvariantCulture)).Append(':');
	}

	internal void Add(bool value)
	{
		Add(value ? 1 : 0);
	}

	internal void AddStrings(IEnumerable<string> values)
	{
		foreach (string value in values)
		{
			_s.Append('+');
			Add(value);
		}
		_s.Append('-');
	}

	internal string Finish()
	{
		return FingerprintHashCompat.UpperHex(FingerprintHashCompat.Sha256(Encoding.UTF8.GetBytes(_s.ToString())));
	}

	internal static string Route(InsertFailureScope scope, bool keep, bool orientation, int rules, Cell? anchor, IEnumerable<string> targets, IReadOnlyList<string> incoming, string version = "3.17.67/make-room-1")
	{
		InsertFailureFingerprint insertFailureFingerprint = new InsertFailureFingerprint();
		insertFailureFingerprint.Add(version);
		insertFailureFingerprint.Add((long)scope);
		insertFailureFingerprint.Add(keep);
		insertFailureFingerprint.Add(orientation);
		insertFailureFingerprint.Add(rules);
		insertFailureFingerprint.Add(anchor.HasValue);
		if (anchor.HasValue)
		{
			insertFailureFingerprint.Add(anchor.Value.X);
			insertFailureFingerprint.Add(anchor.Value.Y);
		}
		insertFailureFingerprint.AddStrings(targets);
		insertFailureFingerprint.AddStrings(incoming.OrderBy<string, string>((string x) => x, StringComparer.Ordinal));
		insertFailureFingerprint.AddStrings(incoming);
		return insertFailureFingerprint.Finish();
	}
}
