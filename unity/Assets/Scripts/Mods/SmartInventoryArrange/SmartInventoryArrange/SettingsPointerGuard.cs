using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SmartInventoryArrange;

[HarmonyPatch]
internal static class SettingsPointerGuard
{
	[HarmonyPrepare]
	private static bool Prepare()
	{
		return StartupCompatibility.Prepare(CompatFeature.SettingsInput, typeof(SettingsPointerGuard));
	}

	[HarmonyCleanup]
	private static Exception? Cleanup(Exception? __exception, MethodBase? __originalMethod)
	{
		return StartupCompatibility.Cleanup(CompatFeature.SettingsInput, __exception, __originalMethod);
	}

	private static IEnumerable<MethodBase> TargetMethods()
	{
		HashSet<string> names = new HashSet<string>(new string[10] { "OnPointerClick", "OnPointerDoubleClick", "OnPointerDown", "OnPointerUp", "OnInitializePotentialDrag", "OnBeginDrag", "OnDrag", "OnEndDrag", "OnDrop", "OnScroll" }, StringComparer.Ordinal);
		return from m in typeof(TreeNodeRender).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public)
			where names.Contains(m.Name)
			select m;
	}

	private static bool Prefix(MethodBase __originalMethod)
	{
		try
		{
			if (!SmartArrangeMod.Lifecycle.Enabled || !Application.isFocused)
			{
				return true;
			}
			bool flag;
			switch (__originalMethod.Name)
			{
			case "OnPointerUp":
			case "OnDrag":
			case "OnEndDrag":
			case "OnDrop":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				ItemMouseDragHandler current = ItemMouseDragHandler.current;
				if (current == null || !current.IsDraggingItem)
				{
					ItemMultiSelectHandler current2 = ItemMultiSelectHandler.current;
					if (current2 == null || !current2.IsGroupDragging)
					{
						UnifiedSettingsGui? gui = SettingsRuntime.Gui;
						return (gui == null || !gui.BlocksPointerTail) && !OrientationIntro.BlocksPointerTail && !SettingsIntro.BlocksPointerTail && !ReleaseNotice.BlocksPointerTail;
					}
				}
				return true;
			}
			UnifiedSettingsGui? gui2 = SettingsRuntime.Gui;
			return (gui2 == null || !gui2.BlocksPointer) && !OrientationIntro.BlocksPointer && !SettingsIntro.BlocksPointer && !ReleaseNotice.BlocksPointer;
		}
		catch (Exception error)
		{
			InputRecovery.PatchFault("settings-pointer", error);
			return true;
		}
	}
}
