using System;

namespace SmartInventoryArrange;

public static class SemanticConditions
{
	private static readonly string[] RankValues0 = new string[6] { "INGOT_PURITY_PERFECT", "INGOT_PURITY_VERY_HIGH", "INGOT_PURITY_HIGH", "INGOT_PURITY_FAIR", "INGOT_PURITY_LOW", "INGOT_PURITY_VERY_LOW" };

	private static readonly string[] RankValues1 = new string[4] { "very_fresh", "fresh", "stale", "spoiled" };

	private static readonly string[] RankValues2 = new string[5] { "equipment_condition_new", "equipment_condition_excellent", "equipment_condition_good", "equipment_condition_fair", "equipment_condition_poor" };

	private static readonly string[] RankValues3 = new string[7] { "lab_pure", "pharma_grade", "near_pharma", "street_standard", "cut_product", "junk_grade", "starch_grade" };

	private static readonly string[] RankValues4 = new string[2] { "non_expired", "expired" };

	private static readonly string[] RankValues5 = new string[2] { "factory_sealed", "open_box" };

	private static readonly string[] RankValues6 = new string[2] { "rust_free", "rusted" };

	private static readonly string[] RankValues7 = new string[2] { "non_dented", "dented" };

	private static readonly string[] RankValues8 = new string[2] { "non_replica", "replica" };

	private static readonly string[] RankValues9 = new string[2] { "genuineCigarette", "counterfeitCigarette" };

	private static readonly string[] RankValues10 = new string[2] { "genuineStamp", "counterfeitStamp" };

	public static int? Rank(string category, string id)
	{
		switch (category)
		{
		case "CATEGORY_INGOT_PURITY":
			return Index(id, RankValues0);
		case "CATEGORY_FRESHNESS":
			return Index(id, RankValues1);
		case "CATEGORY_EQUIPMENT_CONDITION":
			return Index(id, RankValues2);
		case "CATEGORY_CHEMICAL_PURITY":
			return Index(id, RankValues3);
		case "CATEGORY_EXPIRED":
			return Index(id, RankValues4);
		case "CATEGORY_OPEN_BOX":
			return Index(id, RankValues5);
		case "CATEGORY_RUSTED":
			return Index(id, RankValues6);
		case "CATEGORY_DENTED":
			return Index(id, RankValues7);
		case "CATEGORY_REPLICA":
			return Index(id, RankValues8);
		case "CATEGORY_GENUINE_CIGARETTE":
			return Index(id, RankValues9);
		case "CATEGORY_GENUINE_STAMP":
			return Index(id, RankValues10);
		case "CATEGORY_GENUINE_INJECTOR":
		{
			int? result;
			bool flag;
			switch (id)
			{
			case "genuineInjector":
				result = 0;
				break;
			case "counterfeitInjector":
			case "expiredInjector":
			case "unusableInjector":
				flag = true;
				goto IL_0283;
			default:
				{
					flag = false;
					goto IL_0283;
				}
				IL_0283:
				result = (flag ? new int?(1) : ((int?)null));
				break;
			}
			return result;
		}
		default:
			return null;
		}
	}

	private static int? Index(string id, string[] values)
	{
		int num = Array.IndexOf(values, id);
		if (num >= 0)
		{
			return num;
		}
		return null;
	}

	public static bool Relevant(string category)
	{
		switch (category)
		{
		case "CATEGORY_WATER_PURITY":
		case "CATEGORY_WINE_QUALITY":
		case "CATEGORY_INGOT_PURITY":
		case "CATEGORY_EXPIRED":
		case "CATEGORY_REPLICA":
		case "CATEGORY_DENTED":
		case "CATEGORY_RUSTED":
		case "CATEGORY_FRESHNESS":
		case "CATEGORY_EQUIPMENT_CONDITION":
		case "CATEGORY_CHEMICAL_PURITY":
		case "CATEGORY_OPEN_BOX":
		case "CATEGORY_GENUINE_CIGARETTE":
		case "CATEGORY_GENUINE_STAMP":
		case "CATEGORY_GENUINE_INJECTOR":
			return true;
		default:
			return false;
		}
	}
}
