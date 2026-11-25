namespace Snowforge.VanillaMachineAnimations;

internal sealed class MachineDefinition
{
	internal readonly string Id;

	internal readonly string Asset;

	internal readonly string Atlas;

	internal readonly string[] Sprites;

	internal MachineDefinition(string id, string stem, string atlas, params string[] sprites)
		: this(id, atlas, sprites, "vanilla__" + stem + "_running")
	{
	}

	internal MachineDefinition(string id, string atlas, string[] sprites, string asset)
	{
		Id = id;
		Asset = asset;
		Atlas = "Items/items_" + atlas;
		Sprites = sprites;
	}
}
