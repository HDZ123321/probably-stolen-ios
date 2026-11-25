using System.Reflection;
using static RenderHandler;

namespace SmartInventoryArrange;

internal static class MenuAccess
{
	private static readonly FieldInfo WindowField = Field<ItemContextHandler, PixelWindow>("sortWindow");

	private static readonly FieldInfo InventoryField = Field<ItemContextHandler, GameGridInventory>("currentInventory");

	private static readonly FieldInfo ColorField = Field<ItemContextHandler, ColorPalette>("textColor");

	private static readonly FieldInfo SourceField = Field<ItemContextHandler, RichTextElement>("buttonSortSmallEnd");

	private static readonly FieldInfo UndoField = Field<ItemContextHandler, RichTextElement>("buttonSortUndo");

	private static readonly FieldInfo XSpacingField = Field<GridPixelElement, int>("_xSpacing");

	private static readonly FieldInfo YSpacingField = Field<GridPixelElement, int>("_ySpacing");

	private static readonly FieldInfo leftPaddingField = Field<RichTextElement, int>("leftPadding");

	private static readonly FieldInfo rightPaddingField = Field<RichTextElement, int>("rightPadding");

	private static readonly FieldInfo topPaddingField = Field<RichTextElement, int>("topPadding");

	private static readonly FieldInfo bottomPaddingField = Field<RichTextElement, int>("bottomPadding");

	private static FieldInfo Field<T, F>(string name)
	{
		return StartupCompatibility.LookupField<T>(name, typeof(F));
	}

	internal static PixelWindow Window(ItemContextHandler owner)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		return (PixelWindow)WindowField.GetValue(owner);
	}

	internal static GameGridInventory Inventory(ItemContextHandler owner)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		return (GameGridInventory)InventoryField.GetValue(owner);
	}

	internal static ColorPalette Color(ItemContextHandler owner)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		return (ColorPalette)ColorField.GetValue(owner);
	}

	internal static RichTextElement Source(ItemContextHandler owner)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		return (RichTextElement)SourceField.GetValue(owner);
	}

	internal static RichTextElement Undo(ItemContextHandler owner)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		return (RichTextElement)UndoField.GetValue(owner);
	}

	internal static int XSpacing(GridPixelElement owner)
	{
		return (int)XSpacingField.GetValue(owner);
	}

	internal static int YSpacing(GridPixelElement owner)
	{
		return (int)YSpacingField.GetValue(owner);
	}

	internal static int leftPadding(RichTextElement owner)
	{
		return (int)leftPaddingField.GetValue(owner);
	}

	internal static int rightPadding(RichTextElement owner)
	{
		return (int)rightPaddingField.GetValue(owner);
	}

	internal static int topPadding(RichTextElement owner)
	{
		return (int)topPaddingField.GetValue(owner);
	}

	internal static int bottomPadding(RichTextElement owner)
	{
		return (int)bottomPaddingField.GetValue(owner);
	}

	internal static bool Validate()
	{
		if (WindowField != null && SourceField != null)
		{
			return leftPaddingField != null;
		}
		return false;
	}
}
