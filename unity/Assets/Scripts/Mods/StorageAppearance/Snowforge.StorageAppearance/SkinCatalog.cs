using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Snowforge.StorageAppearance;

internal static class SkinCatalog
{
	private const string StandardId = "storage_bay";

	private const string ExpandedId = "storage_bay_large";

	private const string MakeshiftStorageId = "makeshift_storage_bay";

	private const string GunsmithStorageId = "storage_bay_gun";

	private const string ChemistStorageId = "storage_bay_chem";

	private const string MachineId = "machine_bay";

	private const string ExpandedMachineId = "machine_bay_ext";

	internal const string HypertechId = "hypertech_bay";

	private const int HighResolutionSpriteSize = 96;

	private const string BrewingModId = "brewing_expansion";

	private const string BrewingMiniId = "be_xuxu_mini_storage";

	private const string BrewingMiniStem = "be_mini_storage";

	private const string BrewingCompactId = "be_compact_smuggler_bay";

	private const string SmugglerId = "smuggler_bay";

	private const string ImprovedSmugglerId = "smuggler_bay_mod";

	private const string ImprovedSmugglerSprite = "smuggler_bay_large";

	internal const string VanillaAtlas = "Items/items_ship";

	private const string SkinTag = "sfi.storageappearance.skin";

	private static readonly SkinStyle[] StorageStyles;

	private static readonly SkinStyle[] SmugglerStyles;

	private static readonly SkinStyle[] OutlineStyles;

	private static readonly SkinStyle[] MachineStyles;

	private static readonly SkinStyle[] HypertechStyles;

	private static readonly (string Id, string Label)[] Categories;

	private static readonly string[] SmugglerCategories;

	private static readonly (string Id, string Label)[] MachineCategories;

	private static readonly Dictionary<string, Skin> ByKey;

	private static readonly Dictionary<SkinStyle, List<Skin>> ByStyle;

	private static readonly (string Stem, SkinStyle[] Styles)[] AppearanceSources;

	private static readonly List<Skin> CustomSkins;

	private static readonly HashSet<GameItemElement> RenderedItems;

	private static readonly Dictionary<Sprite, Sprite> DisplaySizedSprites;

	private static LoadedMod loadedMod;

	internal static bool Active { get; set; }

	static SkinCatalog()
	{
		StorageStyles = new SkinStyle[2]
		{
			SkinStyle.Original,
			SkinStyle.Specialized
		};
		SmugglerStyles = new SkinStyle[3]
		{
			SkinStyle.Smuggler,
			SkinStyle.Original,
			SkinStyle.Specialized
		};
		OutlineStyles = new SkinStyle[1] { SkinStyle.Smuggler };
		MachineStyles = new SkinStyle[2]
		{
			SkinStyle.Machine,
			SkinStyle.MachineStatic
		};
		HypertechStyles = new SkinStyle[4]
		{
			SkinStyle.Original,
			SkinStyle.Specialized,
			SkinStyle.Machine,
			SkinStyle.MachineStatic
		};
		Categories = new(string, string)[32]
		{
			("food", "Food"),
			("medical", "Medical"),
			("materials", "Materials"),
			("household", "Household"),
			("substance", "Alcohol"),
			("weapon", "Weapons"),
			("water", "Water"),
			("tool", "Tools"),
			("module", "Modules"),
			("ammunition", "Ammunition"),
			("rat_cage", "Rat cage"),
			("fish", "Fish"),
			("plant", "Plants"),
			("luxury", "Luxury goods"),
			("keycard", "Keycards"),
			("chemicals", "Chemicals"),
			("grape", "Grapes"),
			("wine_cabinet", "Wine Cabinet"),
			("battery", "Battery"),
			("meat", "Meat"),
			("fish-meat", "Fish Meat"),
			("chemical-samples", "Chemical Samples"),
			("mushroom", "Mushroom"),
			("plant-2", "Plants · 2"),
			("cigarettes", "Cigarettes"),
			("fillerweed", "Fillerweed"),
			("contraband", "Contraband"),
			("documents", "Documents"),
			("miscellaneous", "Miscellaneous"),
			("intake", "Intake"),
			("outlet", "Outlet"),
			("sale-area", "Sale Area")
		};
		SmugglerCategories = new string[13]
		{
			"keycard", "weapon", "plant", "medical", "chemicals", "luxury", "substance", "module", "chemical-samples", "ammunition",
			"plant-2", "cigarettes", "contraband"
		};
		MachineCategories = new(string, string)[8]
		{
			("water-purification", "Water purification"),
			("manufacturing", "Manufacturing"),
			("chemistry", "Chemistry"),
			("hydroponics", "Hydroponics"),
			("husbandry", "Husbandry"),
			("brewing", "Brewing"),
			("power", "Power"),
			("fish-farming", "Fish farming")
		};
		ByKey = new Dictionary<string, Skin>(StringComparer.Ordinal);
		ByStyle = new Dictionary<SkinStyle, List<Skin>>();
		AppearanceSources = new(string, SkinStyle[])[9]
		{
			("storage_bay", StorageStyles),
			("storage_bay_large", StorageStyles),
			("hypertech_bay", StorageStyles),
			("smuggler_bay", OutlineStyles),
			("smuggler_bay_large", OutlineStyles),
			("be_mini_storage", StorageStyles),
			("be_compact_smuggler_bay", OutlineStyles),
			("machine_bay", MachineStyles),
			("machine_bay_ext", MachineStyles)
		};
		CustomSkins = new List<Skin>();
		RenderedItems = new HashSet<GameItemElement>();
		DisplaySizedSprites = new Dictionary<Sprite, Sprite>();
		Register(SkinStyle.Original, Categories);
		Register(SkinStyle.Specialized, Categories.Where(delegate((string Id, string Label) category)
		{
			bool flag;
			switch (category.Id)
			{
			case "documents":
			case "sale-area":
			case "intake":
			case "outlet":
			case "chemical-samples":
			case "plant-2":
			case "contraband":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			return !flag;
		}));
		Register(SkinStyle.Smuggler, SmugglerCategories.Select((string id) => Categories.First(((string Id, string Label) category) => category.Id == id)));
		Register(SkinStyle.Machine, MachineCategories);
		Register(SkinStyle.MachineStatic, MachineCategories);
		(string, SkinStyle[])[] appearanceSources = AppearanceSources;
		for (int num = 0; num < appearanceSources.Length; num++)
		{
			(string, SkinStyle[]) tuple = appearanceSources[num];
			string stem = tuple.Item1;
			SkinStyle[] item = tuple.Item2;
			foreach (SkinStyle key in item)
			{
				foreach (Skin item2 in ByStyle[key].Where((Skin skin2) => SupportsCategory(skin2, stem)))
				{
					Skin skin = item2.From(stem);
					ByKey.Add(skin.Key, skin);
					CustomSkins.Add(skin);
				}
			}
		}
	}

	private static void Register(SkinStyle style, IEnumerable<(string Id, string Label)> categories)
	{
		List<Skin> list = new List<Skin>();
		foreach (var category in categories)
		{
			Skin skin = new Skin(style, category.Id, category.Label);
			list.Add(skin);
			ByKey.Add(skin.Key, skin);
		}
		ByStyle.Add(style, list);
	}

	internal static IEnumerable<Skin> Skins(SkinStyle style, GameItem item)
	{
		string spriteStem = GetStyleSpriteStem(GetSpriteStem(item), style);
		return ByStyle[style].Where((Skin skin) => SupportsCategory(skin, spriteStem));
	}

	private static bool SupportsCategory(Skin skin, string stem)
	{
		bool flag = skin.Category != "wine_cabinet" || stem == "hypertech_bay";
		if (!flag)
		{
			bool flag2 = skin.Style == SkinStyle.Specialized;
			if (flag2)
			{
				bool flag3 = ((stem == "storage_bay" || stem == "storage_bay_large") ? true : false);
				flag2 = flag3;
			}
			flag = flag2;
		}
		return flag;
	}

	internal static IReadOnlyList<SkinStyle> Styles(GameItem item)
	{
		return StylesForStem(GetSpriteStem(item));
	}

	private static IReadOnlyList<SkinStyle> StylesForStem(string stem)
	{
		switch (stem)
		{
		case null:
			return Array.Empty<SkinStyle>();
		case "machine_bay":
		case "machine_bay_ext":
			return MachineStyles;
		case "hypertech_bay":
			return HypertechStyles;
		case "smuggler_bay":
		case "smuggler_bay_large":
			return SmugglerStyles;
		case "be_compact_smuggler_bay":
			return OutlineStyles;
		default:
			return StorageStyles;
		}
	}

	internal static IEnumerable<Skin> CompatibleSkins(GameItem item)
	{
		string stem = GetSpriteStem(item);
		if (stem == null)
		{
			return Enumerable.Empty<Skin>();
		}
		return CustomSkins.Where((Skin skin) => CanUseCustomSkin(skin, stem) && TryGetSprite(skin, item, out var _));
	}

	private static bool CanUseCustomSkin(Skin skin, string stem)
	{
		if (stem != null && GetPixelSize(skin.SourceStem) == GetPixelSize(stem))
		{
			if (StylesForStem(stem).Contains(skin.Style))
			{
				return GetStyleSpriteStem(stem, skin.Style) != skin.SourceStem;
			}
			return true;
		}
		return false;
	}

	internal static string SourceLabel(string stem)
	{
		return stem switch
		{
			"storage_bay" => StorageAppearanceMod.Text("source_storage", "Storage Bay"), 
			"storage_bay_large" => StorageAppearanceMod.Text("source_storage_large", "Expanded Storage Bay"), 
			"hypertech_bay" => StorageAppearanceMod.Text("source_hypertech", "Hypertech Storage Bay"), 
			"smuggler_bay" => StorageAppearanceMod.Text("source_smuggler", "Smuggler Bay"), 
			"smuggler_bay_large" => StorageAppearanceMod.Text("source_smuggler_large", "Improved Smuggler Bay"), 
			"be_mini_storage" => StorageAppearanceMod.Text("source_brewing_mini", "xuxu Mini Storage"), 
			"be_compact_smuggler_bay" => StorageAppearanceMod.Text("source_brewing_compact", "Forty-Seven’s Compact Stash"), 
			"machine_bay" => StorageAppearanceMod.Text("source_machine", "Machine Bay"), 
			"machine_bay_ext" => StorageAppearanceMod.Text("source_machine_ext", "Expanded Machine Bay"), 
			_ => string.Empty, 
		};
	}

	internal static bool IsBrewingMiniStorage(GameItem item)
	{
		bool flag = item != null && item.identifier == "be_xuxu_mini_storage" && item.spriteAtlasPath == "brewing_expansion";
		if (flag)
		{
			bool flag2;
			switch (item.spritePath)
			{
			case "be_mini_storage_1":
			case "be_mini_storage_2":
			case "be_mini_storage_3":
			case "be_mini_storage_4":
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = flag2;
		}
		return flag;
	}

	private static bool IsSmugglerStem(string stem)
	{
		if (!(stem == "smuggler_bay"))
		{
			return stem == "smuggler_bay_large";
		}
		return true;
	}

	private static string GetStyleSpriteStem(string stem, SkinStyle style)
	{
		if (style != SkinStyle.Original && style != SkinStyle.Specialized)
		{
			return stem;
		}
		if (!(stem == "smuggler_bay"))
		{
			if (stem == "smuggler_bay_large")
			{
				return "storage_bay_large";
			}
			return stem;
		}
		return "storage_bay";
	}

	private static string GetSpriteStem(GameItem item)
	{
		if (item == null)
		{
			return null;
		}
		string identifier = item.identifier;
		bool flag;
		switch (identifier)
		{
		case "storage_bay":
		case "storage_bay_large":
		case "machine_bay":
		case "machine_bay_ext":
		case "hypertech_bay":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return identifier;
		}
		string spriteAtlasPath = item.spriteAtlasPath;
		string text = item.spritePath;
		if (spriteAtlasPath == "Items/items_ship")
		{
			int num = text?.IndexOf('~') ?? (-1);
			if (num > 0)
			{
				text = text.Substring(0, num);
			}
		}
		if (identifier == "makeshift_storage_bay" && spriteAtlasPath == "Items/items_ship" && text == "storage_bay")
		{
			return "storage_bay";
		}
		flag = spriteAtlasPath == "Items/items_ship";
		if (flag)
		{
			bool flag2 = ((identifier == "storage_bay_gun" || identifier == "storage_bay_chem") ? true : false);
			flag = flag2;
		}
		if (flag && text == identifier)
		{
			return "storage_bay";
		}
		if (IsBrewingMiniStorage(item))
		{
			return "be_mini_storage";
		}
		if (identifier == "be_compact_smuggler_bay" && spriteAtlasPath == "brewing_expansion" && text == "be_compact_smuggler_bay")
		{
			return "be_compact_smuggler_bay";
		}
		if ((identifier == "smuggler_bay" || identifier == "smuggler_bay_mod") && spriteAtlasPath == "Items/items_ship" && IsSmugglerStem(text))
		{
			return text;
		}
		return null;
	}

	internal static bool IsAvailable(GameItemElement item)
	{
		if (Active && GetSpriteStem((GameItem)(object)item) != null)
		{
			return !item.IsDestroyed();
		}
		return false;
	}

	internal static void OnAssetsLoaded(LoadedMod mod)
	{
		if (mod.Manifest.ID == "sfi.storageappearance")
		{
			loadedMod = mod;
		}
	}

	internal static bool TryGetSprite(Skin skin, GameItem item, out Sprite sprite)
	{
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		sprite = null;
		string spriteStem = GetSpriteStem(item);
		if (!Active || spriteStem == null)
		{
			return false;
		}
		string stem = skin.SourceStem ?? GetStyleSpriteStem(spriteStem, skin.Style);
		bool num;
		if (skin.SourceStem == null)
		{
			if (!StylesForStem(spriteStem).Contains(skin.Style))
			{
				goto IL_005d;
			}
			num = SupportsCategory(skin, stem);
		}
		else
		{
			num = CanUseCustomSkin(skin, spriteStem);
		}
		if (num)
		{
			int pixelSize = GetPixelSize(spriteStem);
			int textureSize = GetTextureSize(skin, stem);
			if (loadedMod == null)
			{
				loadedMod = ModLoader.Mods.Find((LoadedMod mod) => mod.Manifest.ID == "sfi.storageappearance");
			}
			if (loadedMod != null && loadedMod.Sprites.TryGetValue(skin.SpriteName(stem), out var value) && !((Object)(object)value == (Object)null))
			{
				Rect rect = value.rect;
				if (rect.width == (float)textureSize)
				{
					rect = value.rect;
					if (rect.height == (float)textureSize)
					{
						sprite = ((textureSize == pixelSize) ? value : GetDisplaySizedSprite(value, pixelSize));
						return (Object)(object)sprite != (Object)null;
					}
				}
			}
			return false;
		}
		goto IL_005d;
		IL_005d:
		return false;
	}

	private static int GetTextureSize(Skin skin, string stem)
	{
		bool flag = stem == "hypertech_bay" && skin.Style.IsMachine;
		if (!flag)
		{
			bool flag2 = skin.Category == "miscellaneous";
			if (flag2)
			{
				bool flag3;
				switch (stem)
				{
				case "storage_bay":
				case "storage_bay_large":
				case "hypertech_bay":
					flag3 = true;
					break;
				default:
					flag3 = false;
					break;
				}
				flag2 = flag3;
			}
			flag = flag2;
		}
		if (!flag)
		{
			return GetPixelSize(stem);
		}
		return 96;
	}

	private static Sprite GetDisplaySizedSprite(Sprite source, int displaySize)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		if (!DisplaySizedSprites.TryGetValue(source, out var value))
		{
			Rect rect = source.rect;
			Vector2 val = default(Vector2);
			val = new Vector2(source.pivot.x / rect.width, source.pivot.y / rect.height);
			float num = source.pixelsPerUnit * rect.width / (float)displaySize;
			value = Sprite.Create(source.texture, rect, val, num, 0u, (SpriteMeshType)0);
			DisplaySizedSprites.Add(source, value);
		}
		return value;
	}

	internal static void ReleaseDisplaySizedSprites()
	{
		foreach (Sprite value in DisplaySizedSprites.Values)
		{
			Object.Destroy((Object)(object)value);
		}
		DisplaySizedSprites.Clear();
	}

	private static int GetPixelSize(string stem)
	{
		switch (stem)
		{
		case "be_mini_storage":
		case "be_compact_smuggler_bay":
			return 32;
		case "machine_bay":
		case "machine_bay_ext":
			return 64;
		default:
			return 48;
		}
	}

	internal static MachineAnimation AnimationFor(Skin skin, GameItem item, Sprite still)
	{
		if (skin.Style != SkinStyle.Machine)
		{
			return null;
		}
		return MachineAnimations.Get(loadedMod, skin.SpriteName(skin.SourceStem ?? GetSpriteStem(item)), still);
	}

	internal static bool TryGetCurrent(GameItem item, out Skin skin, out Sprite sprite)
	{
		skin = null;
		sprite = null;
		if (Active && ((item != null) ? item.state : null) != null && item.state.dict.TryGetValue("sfi.storageappearance.skin", out var value))
		{
			string text = ((value != null) ? value.GetString() : null);
			if (text != null && ByKey.TryGetValue(text, out skin))
			{
				return TryGetSprite(skin, item, out sprite);
			}
		}
		return false;
	}

	internal static void Apply(GameItemElement item, Skin skin)
	{
		if (IsAvailable(item) && TryGetSprite(skin, (GameItem)(object)item, out var _))
		{
			((GameItem)item).state.GetTag("sfi.storageappearance.skin").SetEnabled(true).SetString(skin.Key);
			item.ValidatePartialSprite();
		}
	}

	internal static void Restore(GameItemElement item)
	{
		if (IsAvailable(item))
		{
			TagSystem state = ((GameItem)item).state;
			if (state != null && state.dict.Remove("sfi.storageappearance.skin"))
			{
				item.ValidatePartialSprite();
				RenderedItems.Remove(item);
			}
		}
	}

	internal static bool HasSavedSkin(GameItemElement item)
	{
		if (Active)
		{
			TagSystem state = ((GameItem)item).state;
			if (state == null)
			{
				return false;
			}
			return state.dict.ContainsKey("sfi.storageappearance.skin");
		}
		return false;
	}

	internal static bool IsRendering(GameItemElement item)
	{
		return RenderedItems.Contains(item);
	}

	internal static void Track(GameItemElement item)
	{
		RenderedItems.Add(item);
	}

	internal static void ForgetDestroyedItems()
	{
		RenderedItems.RemoveWhere((GameItemElement item) => item.IsDestroyed());
	}

	internal static void ResetRendering()
	{
		foreach (GameItemElement renderedItem in RenderedItems)
		{
			if (!renderedItem.IsDestroyed())
			{
				renderedItem.ValidatePartialSprite();
			}
		}
		RenderedItems.Clear();
		loadedMod = null;
	}
}
