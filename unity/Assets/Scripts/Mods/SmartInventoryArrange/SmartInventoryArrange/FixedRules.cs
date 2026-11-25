using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SmartInventoryArrange;

internal static class FixedRules
{
	internal sealed class Item
	{
		public string Id = "";

		public string Name = "";

		public string[] Types = Array.Empty<string>();

		public bool Window;

		internal bool MetadataKnown = true;

		internal bool SystemHost;

		internal bool SystemProtected
		{
			get
			{
				if (!SystemId(Id))
				{
					return SystemHost;
				}
				return true;
			}
		}

		internal bool Legacy
		{
			get
			{
				if (!Window && !(Id == "powerblock"))
				{
					return Enumerable.Contains(Types, "ENERGY_CELL");
				}
				return true;
			}
		}
	}

	internal static readonly string[] PresetItems = new string[5] { "backpack_large", "backpack_medium", "backpack_small", "fanny_pack", "satchel" };

	internal static readonly string[] DefaultTypes = new string[3] { "STORAGE", "MACHINE", "ENERGY_CELL" };

	internal static readonly Dictionary<string, Item> Items = new Dictionary<string, Item>(StringComparer.Ordinal);

	internal static readonly HashSet<string> Categories = new HashSet<string>(StringComparer.Ordinal);

	internal static readonly Dictionary<string, bool> Overrides = new Dictionary<string, bool>(StringComparer.Ordinal);

	private static readonly HashSet<string> Seeded = new HashSet<string>(StringComparer.Ordinal);

	private static readonly HashSet<string> Touched = new HashSet<string>(StringComparer.Ordinal);

	private static ConfigEntry<string>? _entry;

	private static ModConfig? _config;

	private static bool _readOnly;

	private static readonly Dictionary<string, string> _typeNames = new Dictionary<string, string>();

	private static string? _language;

	internal static int Revision { get; private set; }

	internal static bool Customized
	{
		get
		{
			if (Categories.SetEquals(DefaultTypes))
			{
				return !Same(Overrides, Defaults());
			}
			return true;
		}
	}

	internal static IEnumerable<string> AvailableTypes => TypeHelper.ALL_TYPES_LIST.Concat(Items.Values.SelectMany((Item i) => i.Types)).Concat(Categories).Distinct<string>(StringComparer.Ordinal);

	internal static bool SystemId(string id)
	{
		switch (id)
		{
		case "back_inv_save_bag":
		case "hidden_save_bag":
		case "save_bag":
		case "showcase_save_bag":
		case "sold_save_bag":
			return true;
		default:
			return false;
		}
	}

	private static void LanguageCache()
	{
		string localeCode = GameLanguage.LocaleCode;
		if (!(localeCode == _language))
		{
			_language = localeCode;
			_typeNames.Clear();
		}
	}

	internal static bool ByCategory(Item item)
	{
		return item.Types.Any(Categories.Contains);
	}

	internal static bool Effective(Item item)
	{
		if (!item.SystemProtected)
		{
			if (!Overrides.TryGetValue(item.Id, out var value))
			{
				return ByCategory(item);
			}
			return value;
		}
		return true;
	}

	private static Dictionary<string, bool> Defaults()
	{
		return PresetItems.ToDictionary<string, string, bool>((string id) => id, (string _) => true, StringComparer.Ordinal);
	}

	private static bool Same(Dictionary<string, bool> a, Dictionary<string, bool> b)
	{
		if (a.Count == b.Count)
		{
			return a.All<KeyValuePair<string, bool>>((KeyValuePair<string, bool> p) => b.TryGetValue(p.Key, out var value) && p.Value == value);
		}
		return false;
	}

	internal static void Initialize(ModConfig config)
	{
		ItemNameResolver.Reset();
		_typeNames.Clear();
		Items.Clear();
		Categories.Clear();
		Overrides.Clear();
		Seeded.Clear();
		Touched.Clear();
		Revision++;
		_config = config;
		_readOnly = false;
		using (Stream stream = typeof(FixedRules).Assembly.GetManifestResourceStream("SmartInventoryArrange.FixedRuleCatalog.json"))
		{
			if (stream != null)
			{
				using StreamReader streamReader = new StreamReader(stream);
				Item[] array = JsonConvert.DeserializeObject<Item[]>(streamReader.ReadToEnd()) ?? Array.Empty<Item>();
				foreach (Item item in array)
				{
					Items[item.Id] = item;
				}
			}
		}
		Categories.UnionWith(DefaultTypes);
		_entry = config.Define("PreserveFixedRules", "", "Arrangement", (Func<string>)(() => GameLanguage.Text("保留原位的物品", "Items kept in place")), (string[])null, (Func<string>)null, false);
		if (string.IsNullOrWhiteSpace(_entry.Value))
		{
			SeedDefaults();
			ItemNameResolver.RefreshCatalog();
			return;
		}
		try
		{
			Load(_entry.Value);
		}
		catch (Exception ex)
		{
			_readOnly = true;
			Categories.Clear();
			Categories.UnionWith(DefaultTypes);
			Overrides.Clear();
			Seeded.Clear();
			Touched.Clear();
			SeedDefaults();
			MonoLog.Warning("Fixed rules retained unreadable configuration: " + ex.Message);
		}
		ItemNameResolver.RefreshCatalog();
	}

	private static void SeedDefaults()
	{
		foreach (KeyValuePair<string, bool> item in Defaults())
		{
			Overrides[item.Key] = item.Value;
		}
		Seeded.UnionWith(Items.Keys);
	}

	internal static void Load(string json)
	{
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Invalid comparison between Unknown and I4
		JObject val = JObject.Parse(json);
		int? num = (int?)val["version"];
		if (num.HasValue)
		{
			int valueOrDefault = num.GetValueOrDefault();
			if (valueOrDefault > 3)
			{
				throw new InvalidOperationException("Newer fixed rule schema");
			}
		}
		JToken obj = val["categories"];
		JArray val2 = (JArray)(object)((obj is JArray) ? obj : null);
		if (val2 != null)
		{
			Categories.Clear();
			foreach (string item in ((JContainer)val2).Values<string>())
			{
				if (!string.IsNullOrWhiteSpace(item))
				{
					Categories.Add(item);
				}
			}
		}
		Overrides.Clear();
		Seeded.Clear();
		Touched.Clear();
		JToken obj2 = val["overrides"];
		JObject val3 = (JObject)(object)((obj2 is JObject) ? obj2 : null);
		if (val3 != null)
		{
			foreach (JProperty item2 in val3.Properties())
			{
				if ((int)item2.Value.Type == 9)
				{
					Overrides[item2.Name] = (bool)item2.Value;
				}
				else
				{
					string text = ((string)item2.Value) ?? "";
					bool flag;
					switch (text)
					{
					case "AlwaysFixed":
					case "固定":
					case "始终固定":
						flag = true;
						break;
					default:
						flag = false;
						break;
					}
					if (flag)
					{
						Overrides[item2.Name] = true;
					}
					else
					{
						switch (text)
						{
						case "AllowMove":
						case "允许移动":
						case "可移动":
							flag = true;
							break;
						default:
							flag = false;
							break;
						}
						if (flag)
						{
							Overrides[item2.Name] = false;
						}
						else if ((!(text == "FollowType") && !(text == "跟随类型")) || 1 == 0)
						{
							throw new InvalidOperationException("Unknown item override state");
						}
					}
				}
				Seeded.Add(item2.Name);
				if ((((int?)val["version"]) ?? 1) < 2)
				{
					Touched.Add(item2.Name);
				}
			}
		}
		JToken obj3 = val["touched"];
		JArray val4 = (JArray)(object)((obj3 is JArray) ? obj3 : null);
		if (val4 != null)
		{
			Touched.UnionWith(from s in ((JContainer)val4).Values<string>()
				where s != null
				select s);
		}
		JToken obj4 = val["seeded"];
		JArray val5 = (JArray)(object)((obj4 is JArray) ? obj4 : null);
		if (val5 != null)
		{
			Seeded.UnionWith(from s in ((JContainer)val5).Values<string>()
				where s != null
				select s);
		}
		if ((((int?)val["version"]) ?? 1) < 3)
		{
			string[] array = Overrides.Keys.Where((string id) => !Touched.Contains(id)).ToArray();
			foreach (string key in array)
			{
				Overrides.Remove(key);
			}
			array = PresetItems;
			foreach (string text2 in array)
			{
				if (!Touched.Contains(text2))
				{
					Overrides[text2] = true;
				}
			}
		}
		foreach (Item value in Items.Values)
		{
			Seed(value);
		}
	}

	private static void Seed(Item item)
	{
		if (Seeded.Add(item.Id) && Enumerable.Contains(PresetItems, item.Id) && !Touched.Contains(item.Id) && !Overrides.ContainsKey(item.Id))
		{
			Overrides[item.Id] = true;
		}
	}

	internal static void Observe(GameItem item)
	{
		if (_entry != null)
		{
			Item item2 = new Item
			{
				Id = item.identifier,
				Name = item.GetDisplayName(false),
				Types = (item.itemTypes?.ToArray() ?? Array.Empty<string>()),
				Window = (item.contentWindow != null),
				SystemHost = ExpandedStorageHost.Is(item)
			};
			Items[item2.Id] = item2;
			ItemNameResolver.Observe(item, item2.Name);
			Seed(item2);
		}
	}

	internal static bool PreserveGeometry(GameItem item)
	{
		string identifier = item.identifier;
		if (SystemId(identifier))
		{
			return true;
		}
		if (_entry == null)
		{
			if (!Enumerable.Contains(PresetItems, identifier))
			{
				return item.itemTypes?.Any(((IEnumerable<string>)DefaultTypes).Contains<string>) ?? false;
			}
			return true;
		}
		if (Overrides.TryGetValue(identifier, out var value))
		{
			return value;
		}
		if (!Enumerable.Contains(PresetItems, identifier) || Seeded.Contains(identifier) || Touched.Contains(identifier))
		{
			return item.itemTypes?.Any(Categories.Contains) ?? false;
		}
		return true;
	}

	internal static bool Preserve(GameItem item, bool hasWindow)
	{
		if (SystemId(item.identifier))
		{
			return true;
		}
		if (_entry == null)
		{
			if (!Enumerable.Contains(PresetItems, item.identifier))
			{
				return item.itemTypes?.Any(((IEnumerable<string>)DefaultTypes).Contains<string>) ?? false;
			}
			return true;
		}
		if (!Items.TryGetValue(item.identifier, out Item value) || !value.MetadataKnown || value.Window != hasWindow || !value.Types.SequenceEqual(item.itemTypes ?? new List<string>()))
		{
			Observe(item);
		}
		if (!Overrides.TryGetValue(item.identifier, out var value2))
		{
			return item.itemTypes?.Any(Categories.Contains) ?? false;
		}
		return value2;
	}

	internal static void RefreshCatalog()
	{
		ItemNameResolver.RefreshCatalog();
		foreach (OpenInventories.Target item in OpenInventories.Snapshot(null, requireSortable: false))
		{
			foreach (GameItem childItem in ((GameInventory)item.Inventory).childItems)
			{
				if (childItem != null)
				{
					Observe(childItem);
				}
			}
		}
	}

	internal static void ToggleCategory(string type)
	{
		if (_readOnly)
		{
			throw new InvalidOperationException("Reset unreadable fixed rules before editing");
		}
		if (!Categories.Remove(type))
		{
			Categories.Add(type);
		}
		Persist();
	}

	internal static void SetItem(Item item, bool value)
	{
		if (!item.SystemProtected)
		{
			if (!item.MetadataKnown)
			{
				throw new InvalidOperationException("Observe native item metadata before editing its rule.");
			}
			if (_readOnly)
			{
				throw new InvalidOperationException("Reset unreadable fixed rules before editing");
			}
			Seeded.Add(item.Id);
			Touched.Add(item.Id);
			Overrides[item.Id] = value;
			Persist();
		}
	}

	internal static void RemoveItem(Item item)
	{
		if (!item.SystemProtected)
		{
			if (_readOnly)
			{
				throw new InvalidOperationException("Reset unreadable fixed rules before editing");
			}
			Seeded.Add(item.Id);
			Touched.Add(item.Id);
			Overrides.Remove(item.Id);
			Persist();
		}
	}

	internal static void Reset()
	{
		_readOnly = false;
		Categories.Clear();
		Categories.UnionWith(DefaultTypes);
		Overrides.Clear();
		Seeded.Clear();
		Touched.Clear();
		SeedDefaults();
		Persist();
	}

	private static string Encode()
	{
		return JsonConvert.SerializeObject((object)new
		{
			version = 3,
			categories = Categories.OrderBy<string, string>((string s) => s, StringComparer.Ordinal).ToArray(),
			overrides = Overrides,
			touched = Touched.OrderBy<string, string>((string s) => s, StringComparer.Ordinal).ToArray(),
			seeded = Seeded.OrderBy<string, string>((string s) => s, StringComparer.Ordinal).ToArray()
		});
	}

	internal static void SaveInitial()
	{
		if (_readOnly || _entry == null || (!string.IsNullOrWhiteSpace(_entry.Value) && (int?)JObject.Parse(_entry.Value)["version"] == 3))
		{
			return;
		}
		try
		{
			_entry.Set(Encode());
			_config.Save();
		}
		catch (Exception ex)
		{
			MonoLog.Warning("Fixed rules initial save: " + ex.Message);
		}
	}

	private static void Persist()
	{
		Revision++;
		OpenInventoryBatch.Clear();
		SmartInsertController.Cancel("fixed-rules-changed");
		FixedPlacementController.Cancel();
		PostInsertArrange.Clear();
		SmartArrangeMod.Invalidate();
		_entry.Set(Encode());
		_config.Save();
	}

	internal static string TypeName(string type)
	{
		LanguageCache();
		if (!_typeNames.TryGetValue(type, out string value))
		{
			value = (_typeNames[type] = TypeHelper.GetTypeDisplayName(type));
		}
		return value;
	}

	internal static string Name(Item item)
	{
		return ItemNameResolver.Name(item);
	}

	internal static string L(string cn, string en, string ru)
	{
		if (!GameLanguage.Russian)
		{
			if (!GameLanguage.Chinese)
			{
				return en;
			}
			return cn;
		}
		return ru;
	}
}
