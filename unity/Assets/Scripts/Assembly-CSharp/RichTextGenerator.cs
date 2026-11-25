public class RichTextGenerator
{
	private static RichTextBuilder _builder;

	private static RichTextBuilder builder
	{
		get
		{
			if (_builder == null)
			{
				_builder = new RichTextBuilder(60);
			}
			return _builder;
		}
	}

	private static string Underline(string text)
	{
		return "<u>" + text + "</u>";
	}

	public static RichText InsertItemInOtherItem_Orig(GameItem sourceItem, GameItem targetItem, bool canInsert, RichTextBuilder customBuilder = null)
	{
		if (customBuilder == null)
		{
			customBuilder = builder;
		}
		customBuilder.Clear();
		string displayName = sourceItem.GetDisplayName(preferCustomName: true);
		string displayName2 = targetItem.GetDisplayName(preferCustomName: true);
		if (canInsert)
		{
			customBuilder.Add(LocHelper.GetLocalizedMechanic("mech_drag_insert_into", displayName, Underline(displayName2)), RenderHandler.ColorPalette.LightGreen);
		}
		else
		{
			customBuilder.Add(LocHelper.GetLocalizedMechanic("mech_drag_cant_insert", displayName, displayName2), RenderHandler.ColorPalette.Red);
		}
		return customBuilder.Build();
	}

	public static RichText InsertItemInOtherItem(GameItem sourceItem, GameItem targetItem, bool canInsert, RichTextBuilder customBuilder = null)
	{
		object __state = null;
		object __result = null;
		object[] __args = new object[4];
		__args[0] = sourceItem;
		__args[1] = targetItem;
		__args[2] = canInsert;
		__args[3] = customBuilder;
		System.Reflection.MethodBase __original = HarmonyLib.HarmonyOriginals.Resolve(typeof(RichTextGenerator), "InsertItemInOtherItem", 4, new System.Type[] { typeof(GameItem), typeof(GameItem), typeof(bool), typeof(RichTextBuilder) });
		if (HarmonyLib.HarmonyInvoker.RunPrefixes(__original, null, __args, ref __result, true, ref __state))
		{
			try
			{
				__result = InsertItemInOtherItem_Orig((GameItem)__args[0], (GameItem)__args[1], (bool)__args[2], (RichTextBuilder)__args[3]);
			}
			catch (System.Exception __error)
			{
				HarmonyLib.HarmonyInvoker.RunFinalizers(__original, null, __args, ref __result, true, ref __state, __error);
				throw;
			}
		}
		HarmonyLib.HarmonyInvoker.RunPostfixes(__original, null, __args, ref __result, true, ref __state);
		HarmonyLib.HarmonyInvoker.RunFinalizers(__original, null, __args, ref __result, true, ref __state, null);
		return (RichText)__result;
	}

	public static RichText UseItemOnOtherItem(GameItem sourceItem, GameItem targetItem, SlotMarker targetSlot, bool canInsert, RichTextBuilder customBuilder = null)
	{
		if (customBuilder == null)
		{
			customBuilder = builder;
		}
		customBuilder.Clear();
		string displayName = sourceItem.GetDisplayName(preferCustomName: true);
		string displayName2 = targetItem.GetDisplayName(preferCustomName: true);
		if (canInsert)
		{
			if (TooltipUseHelper.HasUseTooltip(sourceItem, targetItem))
			{
				TooltipUseHelper.HandleUseTooltip(sourceItem, targetItem, customBuilder);
			}
			else
			{
				customBuilder.Add(LocHelper.GetLocalizedMechanic("mech_drag_use_on", displayName, Underline(displayName2)), RenderHandler.ColorPalette.LightGreen);
			}
		}
		else
		{
			customBuilder.Add(LocHelper.GetLocalizedMechanic("mech_drag_cant_use_on", displayName, displayName2), RenderHandler.ColorPalette.Red);
		}
		return customBuilder.Build();
	}
}
