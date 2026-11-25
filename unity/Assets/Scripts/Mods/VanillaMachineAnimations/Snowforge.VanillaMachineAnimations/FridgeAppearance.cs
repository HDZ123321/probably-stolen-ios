using System;
using System.Collections.Generic;
using UnityEngine;

namespace Snowforge.VanillaMachineAnimations;

internal static class FridgeAppearance
{
	private const string Tag = "sfi.vanillamachineanimations.fridge_appearance";

	private const string Prefix = "vanilla__fridge_glass_";

	internal const int TextureSize = 192;

	internal static readonly string[] Options = new string[6] { "original", "wine", "icecream", "beverages", "food", "assorted" };

	private static readonly Dictionary<(string, Vector2, float), Sprite> Sprites = new Dictionary<(string, Vector2, float), Sprite>();

	private static LoadedMod loadedMod;

	internal static bool IsValid(string id)
	{
		return Array.IndexOf(Options, id) >= 0;
	}

	internal static string Get(GameItem item)
	{
		if (item != null)
		{
			TagSystem state = item.state;
			TagState value = default(TagState);
			if (((state != null) ? new bool?(state.dict.TryGetValue("sfi.vanillamachineanimations.fridge_appearance", out value)) : ((bool?)null)) == true)
			{
				string text = ((value != null) ? value.GetString() : null);
				if (!IsValid(text))
				{
					return "original";
				}
				return text;
			}
		}
		return "original";
	}

	internal static string Label(string id)
	{
		string key = "fridge_" + id;
		return VanillaMachineAnimationsMod.Text(key, id switch
		{
			"wine" => "Wine bottles", 
			"icecream" => "Ice cream", 
			"beverages" => "Beverages", 
			"food" => "Food", 
			"assorted" => "Assorted", 
			_ => "Original", 
		});
	}

	internal static string SheetFor(string id)
	{
		if (!IsValid(id) || !(id != "original"))
		{
			return null;
		}
		return "vanilla__fridge_glass_" + id;
	}

	internal static bool IsSheet(string name)
	{
		if (name != null && name.StartsWith("vanilla__fridge_glass_", StringComparison.Ordinal))
		{
			return SheetFor(name.Substring("vanilla__fridge_glass_".Length)) == name;
		}
		return false;
	}

	internal static bool Save(GameItem item, string id)
	{
		if (((item != null) ? item.identifier : null) != "fridge" || item.state == null || !IsValid(id))
		{
			return false;
		}
		if (id == "original")
		{
			item.state.dict.Remove("sfi.vanillamachineanimations.fridge_appearance");
		}
		else
		{
			item.state.GetTag("sfi.vanillamachineanimations.fridge_appearance").SetEnabled(true).SetString(id);
		}
		return true;
	}

	internal static void Select(GameItemElement item, string id)
	{
		if (MachinePlayback.IsAvailable(item) && Save((GameItem)(object)item, id))
		{
			PlaybackMode mode = MachinePlayback.GetMode((GameItem)(object)item);
			MachinePlayback.SetMode(item, (mode != PlaybackMode.Original) ? mode : PlaybackMode.Auto);
		}
	}

	internal static Sprite Still(GameItem item, Sprite vanilla, string id = null)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		string text = SheetFor(id ?? Get(item));
		if (text != null && !((Object)(object)vanilla == (Object)null))
		{
			Rect rect = vanilla.rect;
			if (rect.width == 48f)
			{
				rect = vanilla.rect;
				if (rect.height == 48f)
				{
					Vector2 val = default(Vector2);
					val = new Vector2(vanilla.pivot.x / 48f, vanilla.pivot.y / 48f);
					(string, Vector2, float) key = (text, val, vanilla.pixelsPerUnit);
					if (Sprites.TryGetValue(key, out var value))
					{
						return value;
					}
					if (loadedMod == null)
					{
						loadedMod = ModLoader.Mods.Find((LoadedMod mod) => mod.Manifest.ID == "sfi.vanillamachineanimations");
					}
					if (loadedMod != null && loadedMod.Sprites.TryGetValue(text, out var value2) && !((Object)(object)value2 == (Object)null))
					{
						rect = value2.rect;
						if (rect.width == 192f)
						{
							rect = value2.rect;
							if (rect.height == 192f)
							{
								((Texture)value2.texture).filterMode = (FilterMode)0;
								value = Sprite.Create(value2.texture, value2.rect, val, vanilla.pixelsPerUnit * 4f, 0u, (SpriteMeshType)0);
								Sprites.Add(key, value);
								MachineAnimationAssets.OwnedFrames.Add(value);
								return value;
							}
						}
					}
					return vanilla;
				}
			}
		}
		return vanilla;
	}

	internal static void Reset()
	{
		foreach (Sprite value in Sprites.Values)
		{
			Object.Destroy((Object)(object)value);
		}
		Sprites.Clear();
		loadedMod = null;
	}
}
