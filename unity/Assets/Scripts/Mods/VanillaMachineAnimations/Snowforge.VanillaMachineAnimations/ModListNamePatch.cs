using HarmonyLib;
using TMPro;
using UnityEngine;

namespace Snowforge.VanillaMachineAnimations;

[HarmonyPatch(typeof(ModElement), "Init")]
internal static class ModListNamePatch
{
	private static void Prefix(string __0, ref string __1)
	{
		if (__0 == "sfi.vanillamachineanimations")
		{
			__1 = VanillaMachineAnimationsMod.Text("mod_name", __1);
		}
	}

	private static void Postfix(string __0, TextMeshProUGUI ___modNameTMP)
	{
		if (!(__0 != "sfi.vanillamachineanimations") && !((Object)(object)___modNameTMP == (Object)null))
		{
			((TMP_Text)___modNameTMP).enableWordWrapping = false;
			if (!((TMP_Text)___modNameTMP).enableAutoSizing)
			{
				((TMP_Text)___modNameTMP).fontSizeMax = ((TMP_Text)___modNameTMP).fontSize;
				((TMP_Text)___modNameTMP).enableAutoSizing = true;
			}
		}
	}
}
