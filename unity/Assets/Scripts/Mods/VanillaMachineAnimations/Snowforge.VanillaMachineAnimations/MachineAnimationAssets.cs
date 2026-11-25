using System.Collections.Generic;
using UnityEngine;

namespace Snowforge.VanillaMachineAnimations;

internal static class MachineAnimationAssets
{
	private static readonly Dictionary<(string Sheet, Vector2 Pivot, float PixelsPerUnit), MachineAnimation> Clips = new Dictionary<(string, Vector2, float), MachineAnimation>();

	internal static readonly HashSet<Sprite> OwnedFrames = new HashSet<Sprite>();

	private static LoadedMod loadedMod;

	internal static void OnAssetsLoaded(LoadedMod mod)
	{
		if (mod?.Manifest?.ID == "sfi.vanillamachineanimations")
		{
			loadedMod = mod;
		}
	}

	internal static string GetSheetName(MachineDefinition machine, GameItem item, HydroponicAppearance plant)
	{
		if (machine.Id == "hydroponic")
		{
			return plant?.GetSheet(item);
		}
		if (machine.Id == "fridge")
		{
			string text = FridgeAppearance.SheetFor(FridgeAppearance.Get(item));
			if (text != null)
			{
				return text;
			}
		}
		if (!(machine.Id == "water_purifier") || !(item.spritePath == "purifier"))
		{
			return machine.Asset;
		}
		return machine.Asset + "_empty";
	}

	internal static MachineAnimation Get(string sheetName, Sprite vanilla)
	{
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c2: Unknown result type (might be due to invalid IL or missing references)
		bool flag = FridgeAppearance.IsSheet(sheetName);
		string text;
		if (flag)
		{
			text = "vanilla__fridge_running";
		}
		else
		{
			string text2 = ((sheetName == "vanilla__purifier_running_empty") ? "vanilla__purifier_running" : ((!(sheetName == "vanilla__recharger_animation_top")) ? sheetName : "vanilla__recharger_animation"));
			text = text2;
		}
		string key = text;
		if (sheetName != null && !((Object)(object)vanilla == (Object)null) && AnimationData.Clips.TryGetValue(key, out (int, int, int[]) value))
		{
			Rect rect = vanilla.rect;
			if (rect.width == (float)value.Item1)
			{
				rect = vanilla.rect;
				if (rect.height == (float)value.Item2)
				{
					Vector2 val = default(Vector2);
					val = new Vector2(vanilla.pivot.x / (float)value.Item1, vanilla.pivot.y / (float)value.Item2);
					(string, Vector2, float) key2 = (sheetName, val, vanilla.pixelsPerUnit);
					if (Clips.TryGetValue(key2, out var value2))
					{
						return value2;
					}
					if (loadedMod == null)
					{
						loadedMod = ModLoader.Mods.Find((LoadedMod mod) => mod.Manifest.ID == "sfi.vanillamachineanimations");
					}
					if (loadedMod == null || !loadedMod.Sprites.TryGetValue(sheetName + "__frames", out var value3) || (Object)(object)value3 == (Object)null)
					{
						return null;
					}
					Texture2D texture = value3.texture;
					int num;
					if (!flag)
					{
						(num, _, _) = value;
					}
					else
					{
						num = 192;
					}
					int num2 = num;
					int num3 = (flag ? 192 : value.Item2);
					int num4 = (value.Item3.Length + 8 - 1) / 8;
					if ((Object)(object)texture == (Object)null || ((Texture)texture).width != num2 * 8 || ((Texture)texture).height != num4 * num3)
					{
						return null;
					}
					if (flag)
					{
						((Texture)texture).filterMode = (FilterMode)0;
					}
					value2 = new MachineAnimation(texture, num2, num3, val, vanilla.pixelsPerUnit * (float)num2 / (float)value.Item1, value.Item3);
					Clips.Add(key2, value2);
					return value2;
				}
			}
		}
		return null;
	}

	internal static MachineRotationClips GetRotations(string sheetName, Sprite vanilla)
	{
		return new MachineRotationClips(Get(sheetName + "_rotation_ccw", vanilla), Get(sheetName + "_rotation_cw", vanilla));
	}

	internal static void Reset()
	{
		foreach (MachineAnimation value in Clips.Values)
		{
			value.Release();
		}
		Clips.Clear();
		OwnedFrames.Clear();
		loadedMod = null;
	}
}
