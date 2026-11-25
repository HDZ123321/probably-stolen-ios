using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace Snowforge.VanillaMachineAnimations;

internal static class VanillaToggleAppearance
{
	private const string SettingKey = "appearance_context_toggle";

	private const string PatchOwner = "sfi.vanillamachineanimations.context-toggle";

	private static readonly ConditionalWeakTable<ItemContextHandler, GameItemElement> AppearanceOnly = new ConditionalWeakTable<ItemContextHandler, GameItemElement>();

	private static ConfigEntry<bool> enabled;

	private static Harmony harmony;

	private static bool Enabled
	{
		get
		{
			if (VanillaMachineAnimationsMod.Active)
			{
				return enabled?.Value ?? false;
			}
			return false;
		}
	}

	internal static void RegisterSettings()
	{
		if (enabled == null)
		{
			enabled = ModHelper.GetConfig("sfi.vanillamachineanimations").Define("appearance_context_toggle", true, "General", (Func<string>)(() => VanillaMachineAnimationsMod.Text("context_toggle_enabled", "Open Appearance from right-click Toggle")), (Func<string>)(() => VanillaMachineAnimationsMod.Text("context_toggle_help", "Uses the game's Toggle button. The appearance shortcut is independent.")), false);
			enabled.OnChanged += delegate
			{
				RefreshPatches();
			};
		}
	}

	internal static void LocalizeSettings(CustomUIWindow window)
	{
		CustomUIElement val = window.Get("label_appearance_context_toggle");
		if ((Object)(object)val?.text != (Object)null)
		{
			ScriptFontSwap.Apply(val.text, val.GetText());
		}
	}

	internal static void RefreshPatches()
	{
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Expected O, but got Unknown
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Expected O, but got Unknown
		//IL_0105: Expected O, but got Unknown
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Expected O, but got Unknown
		if (!Enabled)
		{
			RemovePatches();
			return;
		}
		try
		{
			MethodInfo methodInfo = AccessTools.DeclaredMethod(typeof(ItemContextHandler), "UpdateConditions", Type.EmptyTypes, (Type[])null);
			MethodInfo methodInfo2 = AccessTools.DeclaredMethod(typeof(ItemContextHandler), "TriggerButton", new Type[1] { typeof(RichTextElement) }, (Type[])null);
			if (!(methodInfo == null) && !(methodInfo2 == null))
			{
				if (harmony == null)
				{
					harmony = new Harmony("sfi.vanillamachineanimations.context-toggle");
				}
				Patches patchInfo = Harmony.GetPatchInfo((MethodBase)methodInfo2);
				if (patchInfo == null || !patchInfo.Owners.Contains("sfi.vanillamachineanimations.context-toggle"))
				{
					MethodInfo methodInfo3 = AccessTools.DeclaredMethod(typeof(VanillaToggleAppearance), "BeforeTrigger", (Type[])null, (Type[])null);
					MethodInfo methodInfo4 = AccessTools.DeclaredMethod(typeof(VanillaToggleAppearance), "AfterTrigger", (Type[])null, (Type[])null);
					harmony.Patch((MethodBase)methodInfo2, new HarmonyMethod(methodInfo3, 800, (string[])null, (string[])null, (bool?)null), new HarmonyMethod(methodInfo4, 0, (string[])null, (string[])null, (bool?)null), (HarmonyMethod)null, (HarmonyMethod)null);
				}
				Patches patchInfo2 = Harmony.GetPatchInfo((MethodBase)methodInfo);
				if (patchInfo2 == null || !patchInfo2.Owners.Contains("sfi.vanillamachineanimations.context-toggle"))
				{
					MethodInfo methodInfo5 = AccessTools.DeclaredMethod(typeof(VanillaToggleAppearance), "AfterConditions", (Type[])null, (Type[])null);
					harmony.Patch((MethodBase)methodInfo, (HarmonyMethod)null, new HarmonyMethod(methodInfo5, 0, (string[])null, (string[])null, (bool?)null), (HarmonyMethod)null, (HarmonyMethod)null);
				}
			}
		}
		catch (Exception arg)
		{
			RemovePatches();
			Debug.LogWarning((object)string.Format("[{0}] Could not hook the game's Toggle button: {1}", "sfi.vanillamachineanimations", arg));
		}
	}

	private static void RemovePatches()
	{
		if (harmony == null)
		{
			return;
		}
		try
		{
			MethodBase[] array = harmony.GetPatchedMethods().ToArray();
			foreach (MethodBase methodBase in array)
			{
				harmony.Unpatch(methodBase, (HarmonyPatchType)0, "sfi.vanillamachineanimations.context-toggle");
			}
			harmony = null;
		}
		catch (Exception arg)
		{
			Debug.LogWarning((object)string.Format("[{0}] Could not unpatch the Toggle button: {1}", "sfi.vanillamachineanimations", arg));
		}
	}

	private static GameItemElement SupportedItem(GameItem item, GameGridInventory inventory)
	{
		if (Enabled && inventory == null)
		{
			GameItemElement val = (GameItemElement)(object)((item is GameItemElement) ? item : null);
			if (val != null && item.parentInventory != null)
			{
				try
				{
					return (MachinePlayback.IsAvailable(val) && (Object)(object)CustomUIManager.Instance != (Object)null) ? val : null;
				}
				catch (Exception arg)
				{
					Debug.LogWarning((object)string.Format("[{0}] Could not check Toggle availability: {1}", "sfi.vanillamachineanimations", arg));
					return null;
				}
			}
		}
		return null;
	}

	private static void AfterConditions(ItemContextHandler __instance, RichTextElement ___buttonToggle, GameItem ___currentItem, GameGridInventory ___currentInventory, ref bool ___canToggle)
	{
		AppearanceOnly.Remove(__instance);
		if (!___canToggle && !((Object)(object)((___buttonToggle != null) ? ___buttonToggle.handler : null) == (Object)null))
		{
			GameItemElement val = SupportedItem(___currentItem, ___currentInventory);
			if (val != null)
			{
				AppearanceOnly.Add(__instance, val);
				___canToggle = true;
			}
		}
	}

	private static bool BeforeTrigger(ItemContextHandler __instance, RichTextElement __0, RichTextElement ___buttonToggle, bool ___canToggle, GameItem ___currentItem, GameGridInventory ___currentInventory, out (GameItemElement Item, bool AppearanceOnly) __state)
	{
		__state = default((GameItemElement, bool));
		if (__0 == null || __0 != ___buttonToggle || !___canToggle)
		{
			return true;
		}
		GameItemElement value;
		bool flag = AppearanceOnly.TryGetValue(__instance, out value) && (object)value == ___currentItem;
		GameItemElement item = SupportedItem(___currentItem, ___currentInventory);
		__state = (Item: item, AppearanceOnly: flag);
		return !flag;
	}

	private static void AfterTrigger(ItemContextHandler __instance, (GameItemElement Item, bool AppearanceOnly) __state)
	{
		if (__state.Item == null && !__state.AppearanceOnly)
		{
			return;
		}
		try
		{
			if (__state.AppearanceOnly)
			{
				AppearanceOnly.Remove(__instance);
				((InputActionHandler)__instance).UpdateReset();
			}
			if (Enabled && MachinePlayback.IsAvailable(__state.Item) && !AnimationWindow.IsShowing(__state.Item))
			{
				AnimationWindow.Open(__state.Item);
			}
		}
		catch (Exception arg)
		{
			Debug.LogWarning((object)string.Format("[{0}] Could not open Appearance from Toggle: {1}", "sfi.vanillamachineanimations", arg));
		}
	}
}
