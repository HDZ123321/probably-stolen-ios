namespace SmartInventoryArrange.Core;

public static class InstanceIdentity
{
	public static string From(string itemId, int uniqueId, int index, int multiplicity)
	{
		string text = $"{itemId}\u001f{uniqueId:D10}";
		if (uniqueId == 0 || multiplicity != 1)
		{
			return $"{text}\u001f{index:D6}";
		}
		return text;
	}
}
