using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartInventoryArrange;

internal static class PostInsertScopes
{
	internal sealed record Definition(string Key, bool Container, Func<string> Name, bool DefaultOn = true);

	internal sealed record Leaf(string Key, string Scope, Func<GameGridInventory, GameItem?, bool> Matches);

	internal sealed record Match(Definition Definition, string Leaf);

	internal static readonly Definition[] Definitions = new Definition[14]
	{
		new Definition("inventory", Container: false, () => L("物品栏", "Inventory", "Инвентарь")),
		new Definition("counter", Container: false, () => LocHelper.GetLocalizedOrDefault("Hint", "negotiation_counter", "", Array.Empty<object>())),
		new Definition("showcase", Container: false, () => LocHelper.GetLocalizedOrDefault("Hint", "display_case", "", Array.Empty<object>()), DefaultOn: false),
		new Definition("trash", Container: false, () => LocHelper.GetLocalizedItem("item_trashcan_name", Array.Empty<object>())),
		new Definition("ground", Container: false, () => LocHelper.GetLocalizedUI("ui_afterhour_ground_title", Array.Empty<object>())),
		new Definition("other-place", Container: false, () => L("其他地点", "Other areas", "Прочие области")),
		new Definition("storage", Container: true, () => TypeHelper.GetTypeDisplayName("STORAGE")),
		new Definition("backpack", Container: true, () => LocHelper.GetLocalizedItem("item_expedition_box_label_backpack", Array.Empty<object>())),
		new Definition("crate", Container: true, () => TypeHelper.GetTypeDisplayName("SUPPLY_CRATE")),
		new Definition("toolbox", Container: true, () => LocHelper.GetLocalizedItem("item_toolbox_name", Array.Empty<object>())),
		new Definition("dossier", Container: true, () => LocHelper.GetLocalizedItem("item_dossier_name", Array.Empty<object>())),
		new Definition("fridge", Container: true, () => LocHelper.GetLocalizedItem("item_fridge_name", Array.Empty<object>())),
		new Definition("machine", Container: true, () => TypeHelper.GetTypeDisplayName("MACHINE")),
		new Definition("other-container", Container: true, () => L("其他容器", "Other containers", "Прочие контейнеры"))
	};

	internal static readonly Leaf[] Leaves = new Leaf[29]
	{
		new Leaf("main-inventory", "inventory", delegate(GameGridInventory g, GameItem? o)
		{
			EmporiumEntry instance = EmporiumEntry.Instance;
			return g == ((instance != null) ? instance.invElement : null);
		}),
		new Leaf("negotiation-counter", "counter", delegate(GameGridInventory g, GameItem? o)
		{
			EmporiumEntry instance = EmporiumEntry.Instance;
			return instance != null && (g == instance.frontInvinvElement || g == instance.backInvinvElement || g == instance.backInvinvElementCounter);
		}),
		new Leaf("native-showcase", "showcase", delegate(GameGridInventory g, GameItem? o)
		{
			EmporiumEntry instance = EmporiumEntry.Instance;
			return g == ((instance != null) ? instance.showcaseElement : null);
		}),
		new Leaf("shop-trash", "trash", delegate(GameGridInventory g, GameItem? o)
		{
			EmporiumEntry instance = EmporiumEntry.Instance;
			return g == ((instance != null) ? instance.trashcanInvElement : null) || ((o != null) ? o.identifier : null) == "trashcan";
		}),
		new Leaf("afterhour-ground", "ground", (GameGridInventory g, GameItem? o) => g == EmporiumEntry.Instance?.afterhourInventory),
		Items("native-storage", "storage", "makeshift_storage_bay", "storage_bay", "storage_bay_large", "storage_bay_gun", "storage_bay_chem", "machine_bay", "machine_bay_ext", "hypertech_bay", "smuggler_bay", "smuggler_bay_mod", "smuggler_bay_mini"),
		Items("backpacks", "backpack", "backpack_small", "backpack_medium", "backpack_medium_military", "backpack_large", "backpack_large_military", "kids_backpack", "kids_backpack_large"),
		Items("fanny-pack", "backpack", "fanny_pack"),
		Items("satchel", "backpack", "satchel"),
		Items("supply-crates", "crate", "sec_box", "evidence_box", "med_box", "eng_box", "service_box"),
		Items("toolbox", "toolbox", "toolbox"),
		Items("dossier", "dossier", "dossier"),
		Items("fridge", "fridge", "fridge"),
		Items("recharger", "machine", "recharger"),
		Items("agewell", "machine", "wine_rack"),
		Items("animal-cage", "machine", "animal_cage"),
		Items("aquaculture", "machine", "ras"),
		Items("feed-dispenser", "machine", "livestock_feed_dispenser"),
		Items("cleaner-robot", "machine", "vacuum_robot"),
		Items("water-tablet-bottle", "other-container", "water_tablet_container"),
		Items("water-test-kit", "other-container", "water_test_container"),
		Items("nutrient-bottle", "other-container", "nutrient_tablet_container"),
		Items("seed-packet", "other-container", "nutrifruit_seed_packet"),
		Items("beer-case", "other-container", "beerCase"),
		Items("handbook", "other-container", "tutorial_book"),
		Items("wine-bottle", "other-container", "wine_bottle"),
		new Leaf("machine-grids", "machine", (GameGridInventory g, GameItem? o) => o != null && o.itemTypes?.Any((string t) => (t == "MACHINE" || t == "MACHINERY") ? true : false) == true),
		new Leaf("other-item-storage", "other-container", (GameGridInventory g, GameItem? o) => o != null),
		new Leaf("other-place", "other-place", (GameGridInventory g, GameItem? o) => true)
	};

	private static readonly Dictionary<string, ConfigEntry<bool>> Entries = new Dictionary<string, ConfigEntry<bool>>(StringComparer.Ordinal);

	private static ConfigEntry<bool>? _wait;

	internal static bool Any => Definitions.Any((Definition d) => Enabled(d.Key));

	internal static bool AnyContainers => Definitions.Any((Definition d) => d.Container && Enabled(d.Key));

	internal static bool WaitForClose => _wait?.Value ?? false;

	internal static string WaitCaption => L("打开的容器，等关闭后再整理", "Wait until open containers are closed before arranging", "Сортировать открытые контейнеры после их закрытия");

	private static string L(string cn, string en, string ru)
	{
		return FixedRules.L(cn, en, ru);
	}

	private static Leaf Items(string key, string scope, params string[] ids)
	{
		return new Leaf(key, scope, (GameGridInventory grid, GameItem? owner) => owner != null && ids.Contains<string>(owner.identifier, StringComparer.Ordinal));
	}

	internal static bool Enabled(string key)
	{
		if (!Entries.TryGetValue(key, out ConfigEntry<bool> value))
		{
			return Definitions.First((Definition d) => d.Key == key).DefaultOn;
		}
		return value.Value;
	}

	internal static void Initialize(ModConfig config, bool legacyContainers, bool legacyInventory)
	{
		Entries.Clear();
		ConfigEntry<string> val = config.Define("ArrangeAfterInsertScopesVersion", "", "Arrangement", (Func<string>)(() => "ArrangeAfterInsertScopesVersion"), (string[])null, (Func<string>)null, false);
		bool flag = val.Value == "1";
		Definition[] definitions = Definitions;
		foreach (Definition definition in definitions)
		{
			bool flag2 = (flag ? definition.DefaultOn : (definition.DefaultOn && ((definition.Key == "inventory") ? legacyInventory : legacyContainers)));
			Entries[definition.Key] = config.Define("ArrangeAfterInsertScope_" + definition.Key, flag2, "Arrangement", definition.Name, (Func<string>)null, false);
		}
		_wait = config.Define("ArrangeAfterInsertWaitForClose", false, "Arrangement", (Func<string>)(() => WaitCaption), (Func<string>)null, false);
		if (flag)
		{
			return;
		}
		try
		{
			val.Set("1");
			config.Save();
		}
		catch (Exception ex)
		{
			MonoLog.Warning("Post-insert scope migration save failed: " + ex.Message);
		}
	}

	internal static Match Classify(GameGridInventory grid)
	{
		GameItem owner = ((GameInventory)grid).GetParentItem();
		Leaf leaf = Leaves.First((Leaf l) => l.Matches(grid, owner));
		return new Match(Definitions.First((Definition d) => d.Key == leaf.Scope), leaf.Key);
	}

	internal static bool Allows(GameGridInventory grid)
	{
		if (Enabled(Classify(grid).Definition.Key))
		{
			return !BatchInventoryPolicy.IsMachineModuleArea(grid);
		}
		return false;
	}

	internal static bool ShouldWait(GameGridInventory grid)
	{
		if (!WaitForClose || !Classify(grid).Definition.Container)
		{
			return false;
		}
		GameItem parentItem = ((GameInventory)grid).GetParentItem();
		if (parentItem != null)
		{
			PixelWindow contentWindow = parentItem.contentWindow;
			if (((contentWindow != null) ? new bool?(contentWindow.IsVisible()) : ((bool?)null)) == true)
			{
				return true;
			}
		}
		PixelWindow? obj = OpenInventories.VisibleInventoryWindow(grid);
		if (obj == null)
		{
			return false;
		}
		return obj.IsVisible();
	}

	internal static void Set(string key, bool value)
	{
		Entries[key].Set(value);
	}

	internal static void SetWait(bool value)
	{
		_wait.Set(value);
	}

	internal static void SetLegacyContainers(bool value)
	{
		foreach (Definition item in Definitions.Where(delegate(Definition d)
		{
			string key = d.Key;
			bool flag = ((key == "inventory" || key == "showcase") ? true : false);
			return !flag;
		}))
		{
			Set(item.Key, value);
		}
	}

	internal static void Reset()
	{
		Definition[] definitions = Definitions;
		foreach (Definition definition in definitions)
		{
			Set(definition.Key, definition.DefaultOn);
		}
		SetWait(value: false);
	}
}
