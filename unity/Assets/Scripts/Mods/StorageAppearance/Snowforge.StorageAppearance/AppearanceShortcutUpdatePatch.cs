using HarmonyLib;
using UnityEngine;

namespace Snowforge.StorageAppearance;

[HarmonyPatch(typeof(CustomUIManager), "Update")]
internal static class AppearanceShortcutUpdatePatch
{
	private static void Postfix(CustomUIManager __instance)
	{
		if (!((Object)(object)__instance != (Object)(object)CustomUIManager.Instance))
		{
			AppearanceShortcut.PollCapture();
			AppearanceShortcut.OpenHovered();
		}
	}
}
