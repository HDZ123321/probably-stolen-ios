using SmartInventoryArrange.Serialization;

namespace SmartInventoryArrange;

internal sealed record CapturedFeature(string Category, string? Id, bool Disabled, int Kind, bool UseCondition, bool IsExposable, bool Discovered, bool Exposed, CapturedCondition? Real, CapturedCondition? Fake)
{
	internal string Row()
	{
		return GameJson.Serialize(new
		{
			category = Category,
			id = Id,
			disabled = Disabled,
			kind = Kind,
			useCondition = UseCondition,
			isExposable = IsExposable,
			discovered = Discovered,
			exposed = Exposed,
			real = Real?.Payload(),
			fake = Fake?.Payload()
		});
	}
}
