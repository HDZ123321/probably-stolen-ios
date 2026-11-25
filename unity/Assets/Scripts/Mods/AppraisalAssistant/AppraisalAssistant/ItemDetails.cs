namespace AppraisalAssistant;

internal static class ItemDetails
{
	private static readonly string[][] NumberKeys = new string[3][]
	{
		new string[3] { "INJECTOR_INDICATOR", "INJECTOR_BODY", "INJECTOR_COLOR" },
		new string[4] { "CIGARETTE_LETTERING", "CIGARETTE_BOX", "CIGARETTE_SEAL", "CIGARETTE_LOGO" },
		new string[5] { "STAMP_LETTERING", "STAMP_LOGO", "STAMP_SEAL", "STAMP_AMOUNT", "STAMP_CHIP" }
	};

	internal static bool CanExplainValue(GameItem item)
	{
		if (item == null || Has(item, "MOD_ID_TAG"))
		{
			return false;
		}
		if ((!(item.identifier == "hand") || !Has(item, "HAND_TAG")) && (!(item.identifier == "ribwich") || !Has(item, "RIBWICH_TAG")))
		{
			if (item.identifier == "plasma_fuel")
			{
				return Has(item, "PLASMA_CELL_TAG");
			}
			return false;
		}
		return true;
	}

	internal static AppraisalValueBreakdown Calculate(GameItem item, int nativeValue)
	{
		if (!CanExplainValue(item))
		{
			return null;
		}
		if (item.identifier == "hand")
		{
			return AppraisalValueCalculator.Hand(Text(item, "HAND_MATERIAL"), Text(item, "HAND_INTERFACE"), Text(item, "HAND_CONDITION"), Text(item, "HAND_ADDON_ARMORED"), Text(item, "HAND_ADDON_BLADED"));
		}
		if (item.identifier == "plasma_fuel")
		{
			return AppraisalValueCalculator.Plasma(Text(item, "PLASMA_CASING_CONDITION_WEAR"), Text(item, "PLASMA_CASING_CONDITION_CRACK"), Text(item, "PLASMA_CASING_CONDITION_UNCOVERED"), Text(item, "PLASMA_CASING_CONDITION_REINFORCED"), Text(item, "PLASMA_COLOR"), Text(item, "PLASMA_SEAL"));
		}
		if (item.identifier == "ribwich")
		{
			int? num = Number(item, "RIBWICH_WRAP_TAG");
			if (!num.HasValue)
			{
				return null;
			}
			return AppraisalValueCalculator.Ribwich(num.Value, nativeValue, Number(item, "RIBWICH_MEAT_TAG"), Number(item, "RIBWICH_BUN_TAG"), Number(item, "RIBWICH_PICKLES_TAG"), Number(item, "RIBWICH_PRODUCTION_MONTH_TAG"), Number(item, "RIBWICH_PRODUCTION_YEAR_TAG"), Number(item, "RIBWICH_FACILITY_NUMBER_TAG"), Number(item, "RIBWICH_DAVRE_LOGO_TAG"), Number(item, "RIBWICH_RIBWICH_LOGO_TAG"), Number(item, "RIBWICH_PRODUCTION_TAG"), Number(item, "RIBWICH_FACILITY_TAG"));
		}
		return null;
	}

	internal static bool Has(GameItem item, string key)
	{
		TagState val = Entry(item, key);
		if (val != null)
		{
			return val.IsEnabled();
		}
		return false;
	}

	private static TagState Entry(GameItem item, string key)
	{
		if (item == null || item.modifiedState == null || item.modifiedState.dict == null || !item.modifiedState.dict.TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}

	private static string Text(GameItem item, string key)
	{
		TagState val = Entry(item, key);
		if (val == null)
		{
			return null;
		}
		return val.GetString();
	}

	private static int? Number(GameItem item, string key)
	{
		TagState val = Entry(item, key);
		if (val == null)
		{
			return null;
		}
		return val.GetInt();
	}

	internal static AuthenticityReadings Appearance(GameItem item, int type)
	{
		AuthenticityReadings authenticityReadings = new AuthenticityReadings();
		string[] array = NumberKeys[type];
		foreach (string key in array)
		{
			authenticityReadings.Numbers[key] = Number(item, key);
		}
		if (type == 0)
		{
			array = new string[3] { "INJECTOR_COMPANY", "INJECTOR_MODEL", "INJECTOR_SERIAL" };
			foreach (string key2 in array)
			{
				authenticityReadings.Text[key2] = Text(item, key2);
			}
		}
		return authenticityReadings;
	}
}
