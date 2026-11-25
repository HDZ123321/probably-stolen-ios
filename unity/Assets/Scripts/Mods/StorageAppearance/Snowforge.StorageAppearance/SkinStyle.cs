namespace Snowforge.StorageAppearance;

internal sealed class SkinStyle
{
	internal static readonly SkinStyle Original = new SkinStyle("original", "Original style");

	internal static readonly SkinStyle Specialized = new SkinStyle("specialized", "Specialized designs");

	internal static readonly SkinStyle Smuggler = new SkinStyle("smuggler", "Smuggler bay outlines");

	internal static readonly SkinStyle Machine = new SkinStyle("machine", "Animated style");

	internal static readonly SkinStyle MachineStatic = new SkinStyle("machine_static", "Static style");

	private readonly string fallback;

	internal string Id { get; }

	internal string Label => StorageAppearanceMod.Text("style_" + Id, fallback);

	internal bool IsMachine
	{
		get
		{
			if (this != Machine)
			{
				return this == MachineStatic;
			}
			return true;
		}
	}

	private SkinStyle(string id, string fallback)
	{
		Id = id;
		this.fallback = fallback;
	}
}
