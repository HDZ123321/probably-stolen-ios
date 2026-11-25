namespace SmartInventoryArrange;

internal sealed record CapturedCondition(string? Identifier, string? Category, int CustomValue, int CompareValue, string? Display)
{
	internal object Payload()
	{
		return new
		{
			identifier = Identifier,
			category = Category,
			customValue = CustomValue,
			compareValue = CompareValue,
			display = Display
		};
	}
}
