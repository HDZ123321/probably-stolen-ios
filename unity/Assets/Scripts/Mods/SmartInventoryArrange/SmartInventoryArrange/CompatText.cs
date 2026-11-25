namespace SmartInventoryArrange;

internal readonly record struct CompatText(string Zh, string En, string Ru)
{
	internal string Current
	{
		get
		{
			if (!GameLanguage.Russian)
			{
				if (!GameLanguage.Chinese)
				{
					return En;
				}
				return Zh;
			}
			return Ru;
		}
	}
}
