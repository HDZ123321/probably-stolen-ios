using SmartInventoryArrange.Serialization;

namespace SmartInventoryArrange.Core;

public sealed record StateTag(string Key, bool Missing, string? Identifier, bool Enabled, int Int, long Long, int FloatBits, long DoubleBits, bool Bool, string? Text)
{
	public string Row()
	{
		return GameJson.StateTagRow(this);
	}
}
