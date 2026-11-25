using System.Collections.Generic;
using HarmonyLib;

namespace Snowforge.VanillaMachineAnimations;

[HarmonyPatch(typeof(GameItemElement), "HandleInnateModSprite")]
internal static class InnateLayersPatch
{
	private static void Postfix(GameItemElement __instance, List<TreeNodeRender> ___innateSpriteMods, List<TreeNodeRender> ___innateFakeSpriteMods)
	{
		MachinePlayback.TrackInnateLayers(__instance, ___innateSpriteMods, ___innateFakeSpriteMods);
	}
}
