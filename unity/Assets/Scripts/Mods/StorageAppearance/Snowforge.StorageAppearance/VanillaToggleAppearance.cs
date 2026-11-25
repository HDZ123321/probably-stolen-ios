using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Snowforge.StorageAppearance;

internal static class VanillaToggleAppearance
{
	internal static void Patch(Harmony harmony)
	{
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Expected O, but got Unknown
		//IL_0098: Expected O, but got Unknown
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Expected O, but got Unknown
		try
		{
			MethodInfo methodInfo = AccessTools.DeclaredMethod(typeof(ItemContextHandler), "TriggerButton", new Type[1] { typeof(RichTextElement) }, (Type[])null);
			if (!(methodInfo == null))
			{
				MethodInfo methodInfo2 = AccessTools.DeclaredMethod(typeof(VanillaToggleAppearance), "BeforeTriggerButton", (Type[])null, (Type[])null);
				MethodInfo methodInfo3 = AccessTools.DeclaredMethod(typeof(VanillaToggleAppearance), "AfterTriggerButton", (Type[])null, (Type[])null);
				harmony.Patch((MethodBase)methodInfo, new HarmonyMethod(methodInfo2, 800, (string[])null, (string[])null, (bool?)null), new HarmonyMethod(methodInfo3, 0, (string[])null, (string[])null, (bool?)null), (HarmonyMethod)null, (HarmonyMethod)null);
				MethodInfo methodInfo4 = AccessTools.DeclaredMethod(typeof(ItemContextHandler), "SetButtonColor", new Type[3]
				{
					typeof(RichTextElement),
					typeof(RichTextElement),
					typeof(bool)
				}, (Type[])null);
				if (methodInfo4 != null)
				{
					MethodInfo methodInfo5 = AccessTools.DeclaredMethod(typeof(VanillaToggleAppearance), "BeforeSetButtonColor", (Type[])null, (Type[])null);
					harmony.Patch((MethodBase)methodInfo4, new HarmonyMethod(methodInfo5, 0, (string[])null, (string[])null, (bool?)null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				}
			}
		}
		catch (Exception arg)
		{
			Debug.LogWarning((object)string.Format("[{0}] Could not hook the game's Toggle button: {1}", "sfi.storageappearance", arg));
		}
	}

	private static void BeforeTriggerButton(RichTextElement __0, RichTextElement ___buttonToggle, bool ___canToggle, GameItem ___currentItem, GameGridInventory ___currentInventory, out (GameItemElement Item, bool AppearanceOnly) __state)
	{
		__state = default((GameItemElement, bool));
		if (SkinCatalog.Active && __0 != null && __0 == ___buttonToggle && ___currentInventory == null)
		{
			GameItemElement val = (GameItemElement)(object)((___currentItem is GameItemElement) ? ___currentItem : null);
			if (val != null)
			{
				__state = (Item: val, AppearanceOnly: !___canToggle);
			}
		}
	}

	private static void BeforeSetButtonColor(RichTextElement __0, ref bool __2, RichTextElement ___buttonToggle, bool ___canToggle, GameItem ___currentItem, GameGridInventory ___currentInventory)
	{
		if (!(__2 || ___canToggle) && __0 != null && __0 == ___buttonToggle && ___currentInventory == null)
		{
			GameItemElement val = (GameItemElement)(object)((___currentItem is GameItemElement) ? ___currentItem : null);
			if (val != null)
			{
				__2 = CanOpenAppearance(val);
			}
		}
	}

	private static bool CanOpenAppearance(GameItemElement item)
	{
		if (item != null && SkinCatalog.IsAvailable(item))
		{
			return !GeneralHelper.IsDisplayOnly((GameItem)(object)item);
		}
		return false;
	}

	private static void AfterTriggerButton(ItemContextHandler __instance, GameItem ___currentItem, (GameItemElement Item, bool AppearanceOnly) __state)
	{
		var (val, _) = __state;
		if (val == null)
		{
			return;
		}
		try
		{
			if (CanOpenAppearance(val))
			{
				AppearanceWindow.Open(val);
				if (__state.AppearanceOnly && (object)___currentItem == val && AppearanceWindow.IsShowing(val))
				{
					__instance.Stop(false);
				}
			}
		}
		catch (Exception arg)
		{
			Debug.LogWarning((object)string.Format("[{0}] Could not open Appearance from Toggle: {1}", "sfi.storageappearance", arg));
		}
	}
}
