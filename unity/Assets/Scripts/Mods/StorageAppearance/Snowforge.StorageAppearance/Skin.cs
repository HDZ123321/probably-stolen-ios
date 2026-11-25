namespace Snowforge.StorageAppearance;

internal sealed class Skin
{
	private readonly string fallback;

	internal SkinStyle Style { get; }

	internal string Category { get; }

	internal string Key { get; }

	internal string SourceStem { get; }

	internal string Label
	{
		get
		{
			if (Style != SkinStyle.Smuggler || !(Category == "ammunition"))
			{
				return StorageAppearanceMod.Text("category_" + Category, fallback);
			}
			return StorageAppearanceMod.Text("category_bullets", "Bullets");
		}
	}

	internal Skin(SkinStyle style, string category, string fallback, string sourceStem = null)
	{
		Style = style;
		Category = category;
		SourceStem = sourceStem;
		Key = ((sourceStem == null) ? "" : ("custom:" + sourceStem + ":")) + style.Id + ":" + category;
		this.fallback = fallback;
	}

	internal Skin From(string sourceStem)
	{
		return new Skin(Style, Category, fallback, sourceStem);
	}

	internal string SpriteName(string stem)
	{
		if (Style.IsMachine && stem == "hypertech_bay")
		{
			return "hypertech__machine_bay_" + Category;
		}
		return (Style.IsMachine ? SkinStyle.Machine.Id : Style.Id) + "__" + stem + "_" + Category;
	}
}
