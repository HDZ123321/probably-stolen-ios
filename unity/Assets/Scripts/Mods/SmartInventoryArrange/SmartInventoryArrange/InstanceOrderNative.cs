using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SmartInventoryArrange.Core;

namespace SmartInventoryArrange;

internal static class InstanceOrderNative
{
	private readonly record struct Condition(string Category, string Id, int Custom);

	private static TagState? Tag(GameItem item, string key)
	{
		TagSystem state = item.state;
		Dictionary<string, TagState> dictionary = ((state != null) ? state.dict : null);
		if (dictionary != null && dictionary.ContainsKey(key))
		{
			return dictionary[key];
		}
		return null;
	}

	private static bool IsBrewingFruit(string id)
	{
		switch (id)
		{
		case "be_chili_fruit":
		case "be_lemon_fruit":
		case "be_wheat_fruit":
		case "be_bayberry_fruit":
		case "be_cucumber_fruit":
		case "be_wormwood_fruit":
		case "be_sichuan_pepper_fruit":
		case "be_stardust_berry_fruit":
		case "be_osmanthus_fruit":
		case "be_sugarcane_fruit":
		case "be_void_plum_fruit":
		case "be_rice_fruit":
		case "be_yellow_grape_fruit":
		case "be_lychee_fruit":
		case "be_jasmine_fruit":
		case "be_green_grape_fruit":
		case "be_jeanne_moreau_fruit":
			return true;
		default:
			return false;
		}
	}

	private static int? Int(GameItem item, string key)
	{
		return Tag(item, key)?.valueInt;
	}

	private static string Text(GameItem item, string key)
	{
		TagState? obj = Tag(item, key);
		return ((obj != null) ? obj.valueString : null) ?? "";
	}

	private static bool Has(GameItem item, string key)
	{
		return Tag(item, key)?.valueEnabled ?? false;
	}

	private static double? Double(GameItem item, string key)
	{
		TagState val = Tag(item, key);
		if (val == null)
		{
			return null;
		}
		if (!double.IsFinite(val.valueDouble))
		{
			return null;
		}
		return val.valueDouble;
	}

	private static long? Volume(GameItem item)
	{
		if (!Has(item, "LIQUID_CONTAINER_TAG") && !Has(item, "CHEM_ITEM_TAG"))
		{
			return null;
		}
		List<Liquid> liquids = Liquid.Liquids;
		if (liquids == null)
		{
			return null;
		}
		int?[] array = new int?[liquids.Count];
		for (int i = 0; i < array.Length; i++)
		{
			Liquid val = liquids[i];
			if (val != null && !string.IsNullOrEmpty(val.currentPart))
			{
				array[i] = Int(item, val.currentPart);
			}
		}
		return InstanceOrder.SumVolume(array);
	}

	private static int? SupplyBoxCount(GameItem item, string contentId)
	{
		NativeIdentity.AssertMainThread();
		PixelWindow contentWindow = item.contentWindow;
		if (contentWindow == null)
		{
			return null;
		}
		Stack<GraphNodeStorage> stack = new Stack<GraphNodeStorage>(contentWindow.children);
		HashSet<IntPtr> hashSet = new HashSet<IntPtr>();
		HashSet<IntPtr> hashSet2 = new HashSet<IntPtr>();
		bool flag = false;
		long num = 0L;
		while (stack.Count > 0)
		{
			GraphNodeStorage val = stack.Pop();
			if (val == null || !hashSet.Add(NativeIdentity.Of(val)))
			{
				continue;
			}
			if (val is GameItem)
			{
				return null;
			}
			GameInventory val2 = (GameInventory)(object)((val is GameInventory) ? val : null);
			if (val2 != null)
			{
				if (flag)
				{
					return null;
				}
				flag = true;
				foreach (GraphNodeStorage child in val2.children)
				{
					GameItem val3 = (GameItem)(object)((child is GameItem) ? child : null);
					if (val3 == null || val3.identifier != contentId || val3.unitCount <= 0 || !hashSet2.Add(NativeIdentity.Of(val3)))
					{
						return null;
					}
					if (!(contentId == "water_test_strip") || !Has(val3, "IS_SPENT"))
					{
						num += val3.unitCount;
						if (num > int.MaxValue)
						{
							return null;
						}
					}
				}
				continue;
			}
			foreach (GraphNodeStorage child2 in val.children)
			{
				if (child2 != null)
				{
					stack.Push(child2);
				}
			}
		}
		if (!flag)
		{
			return null;
		}
		return (int)num;
	}

	internal static string[] ReadTypeArray(GameItem item)
	{
		if (item.itemTypes == null)
		{
			return Array.Empty<string>();
		}
		int count = item.itemTypes.Count;
		if (count == 0)
		{
			return Array.Empty<string>();
		}
		string[] array = new string[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = item.itemTypes[i];
		}
		return array;
	}

	private static (bool Equipment, bool Energy, bool Food) ReadTypeFlags(GameItem item)
	{
		if (item.itemTypes == null)
		{
			return default((bool, bool, bool));
		}
		int count = item.itemTypes.Count;
		bool flag = false;
		bool flag2 = false;
		bool flag3 = false;
		for (int i = 0; i < count; i++)
		{
			string text = item.itemTypes[i];
			bool flag4 = flag;
			bool flag5;
			switch (text)
			{
			case "MODULE":
			case "WEAPON":
			case "FIREARM":
			case "MACHINE":
			case "STORAGE":
			case "MELEE_WEAPON":
			case "MACHINERY":
			case "BACKPACK":
				flag5 = true;
				break;
			default:
				flag5 = false;
				break;
			}
			flag = flag4 || flag5;
			flag2 |= text == "ENERGY_CELL";
			flag3 |= text == "FOOD";
		}
		return (Equipment: flag, Energy: flag2, Food: flag3);
	}

	private static CapturedCondition CopyCondition(CaptureValueScratch? scratch, string? id, string? cat, int custom, int compare, string? display)
	{
		if (scratch != null)
		{
			return scratch.Condition(id, cat, custom, compare, display);
		}
		return new CapturedCondition(id, cat, custom, compare, display);
	}

	private static void Features(GameItem item, List<Condition> observed, List<CapturedFeature> guard, CaptureValueScratch? scratch)
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Invalid comparison between Unknown and I4
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Expected I4, but got Unknown
		List<ItemFeature> itemFeatures = item.itemFeatures;
		if (itemFeatures != null)
		{
			for (int i = 0; i < itemFeatures.Count; i++)
			{
				ItemFeature val = itemFeatures[i];
				if (val == null)
				{
					continue;
				}
				string text = val.category ?? "";
				if ((int)val.featureType != 0 && (int)val.featureType != 2)
				{
					continue;
				}
				bool flag = SemanticConditions.Relevant(text);
				bool flag2 = val.isExposable && text != "CATEGORY_FREE";
				if (!flag && !flag2)
				{
					continue;
				}
				bool discovered = val.IsFeatureDiscovered();
				bool exposed = val.IsExposed();
				ItemCondition realCondition = val.realCondition;
				ItemCondition fakeCondition = val.fakeCondition;
				CaptureValueScratch.FeatureFields key = new CaptureValueScratch.FeatureFields(text, val.identifier, val.isDisabled, (int)val.featureType, val.useCondition, val.isExposable, discovered, exposed, (realCondition == null) ? null : CopyCondition(scratch, realCondition.identifier, realCondition.category, realCondition.customValue, realCondition.compareValue, realCondition.display), (fakeCondition == null) ? null : CopyCondition(scratch, fakeCondition.identifier, fakeCondition.category, fakeCondition.customValue, fakeCondition.compareValue, fakeCondition.display));
				guard.Add((scratch == null) ? key.Freeze() : scratch.Feature(key));
				if (!val.isDisabled)
				{
					if (flag && val.useCondition && realCondition != null)
					{
						observed.Add(new Condition(text, realCondition.identifier ?? "", realCondition.customValue));
					}
					else if (flag2)
					{
						observed.Add(new Condition(text, "", 0));
					}
				}
			}
		}
		observed.Sort(delegate(Condition x, Condition y)
		{
			int num = string.CompareOrdinal(x.Category, y.Category);
			if (num != 0)
			{
				return num;
			}
			num = string.CompareOrdinal(x.Id, y.Id);
			return (num == 0) ? x.Custom.CompareTo(y.Custom) : num;
		});
	}

	internal static InstanceOrderInfo Read(GameItem item, string stableId)
	{
		return ReadRaw(item, stableId).Materialize();
	}

	internal static CapturedOrder ReadRaw(GameItem item, string stableId, bool forCapture = false)
	{
		string text = InstanceOrder.SupplyBoxContentId(item.identifier);
		int? num = ((text == null) ? ((int?)null) : SupplyBoxCount(item, text));
		CaptureValueScratch scratch = CaptureValueScratch.Active;
		CaptureList<Condition> captureList = new CaptureList<Condition>(scratch != null);
		List<Condition> conditions;
		try
		{
			CaptureList<CapturedFeature> captureList2 = new CaptureList<CapturedFeature>(scratch != null);
			try
			{
				conditions = captureList.Values;
				List<CapturedFeature> values = captureList2.Values;
				Features(item, conditions, values, scratch);
				CapturedFeature[] features = ((scratch == null) ? values.ToArray() : scratch.Features(values));
				long? num2 = Volume(item);
				bool flag = Has(item, "LIQUID_CONTAINER_TAG");
				bool flag2 = StringComparer.Ordinal.Equals(item.identifier, "wine_bottle");
				int? num3 = (flag2 ? Int(item, "WINE_CONTAINER_STATE") : ((int?)null));
				bool? flag4;
				if (flag2)
				{
					bool? flag3;
					switch (num3)
					{
					case 0:
						flag3 = true;
						break;
					case 1:
					case 2:
						flag3 = false;
						break;
					default:
						flag3 = null;
						break;
					}
					flag4 = flag3;
				}
				else
				{
					flag4 = ((flag && num2.HasValue) ? new bool?(num2.Value == 0) : ((bool?)null));
				}
				bool? isEmpty = flag4;
				(bool, bool, bool) tuple = ReadTypeFlags(item);
				bool flag5 = tuple.Item1 || Has(item, "MODULE_TAG") || Has(item, "STANDARD_MACHINE_TAG") || Has(item, "machinery") || Has(item, "BACKPACK_TAG") || Has(item, "CONTAINER_TAG");
				bool flag6 = conditions.Exists((Condition c) => c.Category == "CATEGORY_WATER_PURITY");
				bool flag7 = Has(item, "CHEMICAL_PRODUCT_TAG") || conditions.Exists((Condition c) => c.Category == "CATEGORY_CHEMICAL_PURITY");
				string text2 = (flag2 ? "wine" : (flag5 ? "condition" : (flag7 ? "chemical" : ((flag && (flag6 || Int(item, "CHEMICAL_INTENT_TAG") == 1)) ? "water" : (flag ? "chemical" : ((Has(item, "power_source_item") || tuple.Item2 || Int(item, "power_source_item_energy").HasValue) ? "energy" : ((Has(item, "USE_COUNT_ITEM_TAG") || Int(item, "CURRENT_USE_COUNT_INT").HasValue) ? "uses" : ((Tag(item, "MAX_DURABILITY_TAG") != null || Int(item, "DURABILITY_TAG").HasValue) ? "durability" : ((conditions.Exists(delegate(Condition c)
				{
					if (c.Category == "CATEGORY_FRESHNESS")
					{
						string id = c.Id;
						if (!(id == "module_normale"))
						{
							return !(id == "module_stuck");
						}
						return false;
					}
					return false;
				}) || tuple.Item3) ? "food" : ((item.identifier == "metal_ingot" || Tag(item, "INGOT_PURITY_TAG") != null) ? "ingot" : "name"))))))))));
				string identifier = item.identifier;
				string currentName = item.GetDisplayName(true) ?? "";
				Condition condition = conditions.Find((Condition c) => c.Category == "CATEGORY_GENUINE_INJECTOR");
				int? expired = Rank("CATEGORY_EXPIRED");
				if (condition.Id == "expiredInjector")
				{
					expired = 1;
				}
				int? unavailable = ((condition.Id == "unusableInjector") ? new int?(1) : ((int?)null));
				if (text2 == "condition")
				{
					int? num4 = Int(item, "DURABILITY_TAG");
					if (num4.HasValue)
					{
						int valueOrDefault = num4.GetValueOrDefault();
						unavailable = ((valueOrDefault <= 0) ? 1 : 0);
					}
				}
				if (conditions.Exists((Condition c) => c.Id == "module_stuck"))
				{
					unavailable = 1;
				}
				else if (conditions.Exists((Condition c) => c.Id == "module_normale"))
				{
					unavailable = 0;
				}
				int? counterfeit = Rank("CATEGORY_GENUINE_CIGARETTE") ?? Rank("CATEGORY_GENUINE_STAMP") ?? Rank("CATEGORY_GENUINE_INJECTOR") ?? Rank("CATEGORY_REPLICA");
				int? qualityRank = null;
				string text3 = "appraisal-ignored:real-state";
				if (text != null)
				{
					text3 = text3 + ";supply-box-remaining-desc" + (num.HasValue ? "" : ";contents-unavailable");
				}
				switch (text2)
				{
				case "water":
				{
					long? num5 = Int(item, "CURRENT_PART_WATER");
					if (num5.HasValue && num2 > 0)
					{
						long num6 = Math.Clamp(num5.Value * 10000 / num2.Value, 0L, 10000L);
						qualityRank = WaterFeatureHelper.GetPurityArrayIndex((int)num6);
					}
					else if (num2 != 0)
					{
						text3 += ";missing-water-composition";
					}
					break;
				}
				case "chemical":
					qualityRank = Rank("CATEGORY_CHEMICAL_PURITY");
					break;
				case "ingot":
					qualityRank = Rank("CATEGORY_INGOT_PURITY") ?? SemanticConditions.Rank("CATEGORY_INGOT_PURITY", Text(item, "INGOT_PURITY_TAG"));
					break;
				}
				string text4 = Text(item, "ACTIVATE_INGREDIENT_TAG");
				int? num7 = Int(item, "CHEMICAL_INTENT_TAG");
				if (text2 == "food" && !Rank("CATEGORY_FRESHNESS").HasValue)
				{
					text3 += ";unmapped-freshness: native condition absent; no tag direction guessed";
				}
				bool flag8 = ((text2 == "chemical" || text2 == "water") ? true : false);
				string purpose = ((!flag8) ? "" : ((text4.Length > 0) ? text4 : (num7.HasValue ? num7.Value.ToString("D10", CultureInfo.InvariantCulture) : "")));
				return new CapturedOrder(new InstanceOrderInfo(stableId, identifier, currentName)
				{
					Profile = text2,
					IsUnidentified = false,
					IsEmpty = isEmpty,
					Purpose = purpose,
					WineState = num3,
					AgeDays = (flag2 ? Int(item, "AGE_INT") : ((int?)null)),
					FermentationRemaining = (flag2 ? Int(item, "FERMENTATION_TIME_REMAINING_INT") : ((int?)null)),
					VolumeUl = num2,
					RemainingUses = ((text != null) ? num : ((text2 == "uses") ? Int(item, "CURRENT_USE_COUNT_INT") : ((int?)null))),
					RemainingEnergy = ((text2 == "energy") ? Int(item, "power_source_item_energy") : ((int?)null)),
					Durability = ((text2 == "durability") ? Int(item, "DURABILITY_TAG") : ((int?)null)),
					Purity = ((text2 == "chemical") ? Double(item, "CHEMICAL_PRODUCT_PURITY_TAG") : ((double?)null)),
					QualityRank = qualityRank,
					BrewingFruitQuality = (IsBrewingFruit(item.identifier) ? Int(item, "BERRY_CONDITION_INT") : ((int?)null)),
					FreshnessRank = Rank("CATEGORY_FRESHNESS"),
					EquipmentRank = Rank("CATEGORY_EQUIPMENT_CONDITION"),
					Expired = expired,
					Unavailable = unavailable,
					Opened = Rank("CATEGORY_OPEN_BOX"),
					Rusted = Rank("CATEGORY_RUSTED"),
					Dented = Rank("CATEGORY_DENTED"),
					Counterfeit = counterfeit,
					Diagnostics = text3
				}, features);
			}
			finally
			{
				((IDisposable)captureList2/*cast due to constrained. prefix*/).Dispose();
			}
		}
		finally
		{
			((IDisposable)captureList/*cast due to constrained. prefix*/).Dispose();
		}
		int? Rank(string category)
		{
			if (!forCapture && scratch == null)
			{
				return RankLegacy(conditions, category);
			}
			return RankDetached(conditions, category);
		}
	}

	private static int? RankLegacy(List<Condition> conditions, string category)
	{
		Condition[] array = conditions.Where((Condition c) => c.Category == category).ToArray();
		if (array.Length == 0)
		{
			return null;
		}
		int?[] source = array.Select((Condition c) => SemanticConditions.Rank(c.Category, c.Id)).ToArray();
		if (!source.All((int? r) => r.HasValue))
		{
			return null;
		}
		return source.Max();
	}

	private static int? RankDetached(List<Condition> conditions, string category)
	{
		bool flag = false;
		int? result = null;
		foreach (Condition condition in conditions)
		{
			if (condition.Category != category)
			{
				continue;
			}
			int? num = SemanticConditions.Rank(condition.Category, condition.Id);
			if (num.HasValue)
			{
				int valueOrDefault = num.GetValueOrDefault();
				if (!result.HasValue || valueOrDefault > result.Value)
				{
					result = valueOrDefault;
				}
			}
			else
			{
				flag = true;
			}
		}
		if (!flag)
		{
			return result;
		}
		return null;
	}

	internal static ItemStateSnapshot CaptureState(GameItem item)
	{
		return CaptureRaw(item).Snapshot;
	}

	internal static CapturedNativeState CaptureRaw(GameItem item, bool forCapture = false)
	{
		CaptureValueScratch active = CaptureValueScratch.Active;
		CaptureList<StateTag> captureList = new CaptureList<StateTag>(active != null);
		try
		{
			List<StateTag> values = captureList.Values;
			TagSystem state = item.state;
			Dictionary<string, TagState> dictionary = ((state != null) ? state.dict : null);
			if (dictionary != null)
			{
				foreach (string key2 in dictionary.Keys)
				{
					TagState val = dictionary[key2];
					CaptureValueScratch.TagFields key = ((val == null) ? new CaptureValueScratch.TagFields(key2, Missing: true, null, Enabled: false, 0, 0L, 0, 0L, Bool: false, null) : new CaptureValueScratch.TagFields(key2, Missing: false, val.identifier, val.valueEnabled, val.valueInt, val.valueLong, BitConverter.SingleToInt32Bits(val.valueFloat), BitConverter.DoubleToInt64Bits(val.valueDouble), val.valueBool, val.valueString));
					values.Add((active == null) ? key.Freeze() : active.Tag(key));
				}
			}
			string prefix = $"{item.identifier}|{item.uniqueId}|{item.unitCount}|{item.state}";
			CapturedOrder order = ReadRaw(item, "", forCapture);
			values.Sort((StateTag a, StateTag b) => string.CompareOrdinal(a.Key, b.Key));
			return new CapturedNativeState(prefix, order, (active == null) ? values.ToArray() : active.Tags(values));
		}
		finally
		{
			((IDisposable)captureList/*cast due to constrained. prefix*/).Dispose();
		}
	}

	internal static string FingerprintSuffixFromRaw(GameItem item, NativeStateReuse reuse)
	{
		ItemStateSnapshot snapshot = reuse.Reuse(NativeIdentity.Of(item), CaptureRaw(item)).Snapshot;
		return "{\"order\":" + snapshot.OrderJson + ",\"stateIntegrity\":\"" + snapshot.Integrity + "\"}";
	}

	internal static string FingerprintSuffix(GameItem item, SnapshotStateReuse? reuse = null)
	{
		ItemStateSnapshot itemStateSnapshot = CaptureState(item);
		ItemStateSnapshot itemStateSnapshot2 = ((reuse == null) ? itemStateSnapshot : reuse.Reuse(NativeIdentity.Of(item), itemStateSnapshot));
		return "{\"order\":" + itemStateSnapshot2.OrderJson + ",\"stateIntegrity\":\"" + itemStateSnapshot2.Integrity + "\"}";
	}
}
