using System.Collections.Generic;

namespace AppraisalAssistant;

internal sealed class AuthenticityReadings
{
	internal readonly Dictionary<string, int?> Numbers = new Dictionary<string, int?>();

	internal readonly Dictionary<string, string> Text = new Dictionary<string, string>();

	internal int? Number(string key)
	{
		if (!Numbers.TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}

	internal string String(string key)
	{
		if (!Text.TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}
}
