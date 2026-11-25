using HarmonyLib;
using UnityEngine;

namespace Snowforge.StorageAppearance;

[HarmonyPatch(typeof(GameItemElement), "ResolveItemSprite")]
internal static class AppearanceSpritePatch
{
	private static void Postfix(GameItemElement __instance, ref Sprite __result)
	{
		if (TryResolveSprite(__instance, out var sprite))
		{
			__result = sprite;
		}
	}

	internal static bool TryResolveSprite(GameItemElement item, out Sprite sprite, bool optimized = false)
	{
		if (!SkinCatalog.TryGetCurrent((GameItem)(object)item, out var skin, out sprite))
		{
			MachineAnimations.Forget(item);
			return false;
		}
		MachineAnimation machineAnimation = SkinCatalog.AnimationFor(skin, (GameItem)(object)item, sprite);
		if (machineAnimation != null)
		{
			sprite = machineAnimation.FrameAt(MachineAnimations.Now);
			MachineAnimations.Track(item, machineAnimation, optimized);
		}
		else
		{
			MachineAnimations.Forget(item);
		}
		SkinCatalog.Track(item);
		return true;
	}
}
