using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace Snowforge.StorageAppearance;

internal static class AdvancedOptimizationCompatibility
{
	[HarmonyPatch(typeof(GameItemElement), "ValidateSelect")]
	internal static class SelectionPatch
	{
		private static readonly Func<GameItem, bool> SpriteChanged = (Func<GameItem, bool>)(AccessTools.DeclaredPropertyGetter(typeof(GameItem), "spriteChanged")?.CreateDelegate(typeof(Func<GameItem, bool>)));

		private static void Prefix(GameItemElement __instance, out bool __state)
		{
			if (!SkinCatalog.HasSavedSkin(__instance))
			{
				goto IL_002c;
			}
			if (SkinCatalog.IsRendering(__instance))
			{
				Func<GameItem, bool> spriteChanged = SpriteChanged;
				if (spriteChanged == null || !spriteChanged((GameItem)(object)__instance))
				{
					goto IL_002c;
				}
			}
			int num = (UsesIndependentRenderer ? 1 : 0);
			goto IL_002d;
			IL_002d:
			__state = (byte)num != 0;
			return;
			IL_002c:
			num = 0;
			goto IL_002d;
		}

		private static void Postfix(GameItemElement __instance, bool __state)
		{
			if (__state && !__instance.IsDestroyed())
			{
				__instance.ValidatePartialSprite();
			}
		}
	}

	[HarmonyPatch(typeof(GameItemElement), "ValidatePartialSprite")]
	internal static class PartialSpritePatch
	{
		private static void Postfix(GameItemElement __instance, bool __runOriginal)
		{
			if (!__runOriginal && SkinCatalog.Active && UsesIndependentRenderer && AppearanceSpritePatch.TryResolveSprite(__instance, out var sprite, optimized: true))
			{
				__instance.ApplyAnimationFrame(sprite);
			}
		}
	}

	private const string ItemRuntimeOwner = "tinyblack.advancedgameplay.item-runtime";

	private static readonly MethodInfo ValidatePartialSprite = AccessTools.DeclaredMethod(typeof(GameItemElement), "ValidatePartialSprite", (Type[])null, (Type[])null);

	private static bool UsesIndependentRenderer => Harmony.GetPatchInfo((MethodBase)ValidatePartialSprite)?.Prefixes.Any((Patch patch) => patch.owner == "tinyblack.advancedgameplay.item-runtime") ?? false;
}
